using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Datos.Repositorios;
using TruekeBogotaSolidario.Negocio.Comun;
using TruekeBogotaSolidario.Negocio.Correo;
using TruekeBogotaSolidario.Negocio.Archivos;
using TruekeBogotaSolidario.Negocio.Dtos;

namespace TruekeBogotaSolidario.Negocio.Servicios;

public interface IAuthService
{
    Task<ResultadoAutenticacion> RegistrarAsync(RegistroRequest r);
    Task<ResultadoAutenticacion> LoginAsync(LoginRequest r);
    /// <summary>Inicia sesión (o crea la cuenta) con un ID token de Google validado en el servidor. Emite NUESTRO JWT.</summary>
    Task<ResultadoAutenticacion> LoginGoogleAsync(GoogleLoginRequest r);
    /// <summary>Rota el token de refresco. Reusar uno ya reemplazado revoca toda la familia (posible robo).</summary>
    Task<ResultadoAutenticacion> RefrescarAsync(string? tokenRefresco);
    /// <summary>Cierra la sesión de ESTE dispositivo (revoca la familia del token de refresco). Nunca falla.</summary>
    Task CerrarSesionAsync(string? tokenRefresco);
    Task<UsuarioDto> ObtenerPerfilAsync(Guid actorId);
    Task<UsuarioDto> ActualizarPerfilAsync(Guid actorId, ActualizarPerfilRequest r);
    /// <summary>Cuentas anteriores a la regla de mayoría de edad: registran su fecha una sola vez. Luego hay que refrescar el token.</summary>
    Task<UsuarioDto> RegistrarFechaNacimientoAsync(Guid actorId, FechaNacimientoRequest r);
    /// <summary>Acepta las versiones vigentes de la política de datos y de los términos (cuando cambian).</summary>
    Task<UsuarioDto> AceptarLegalAsync(Guid actorId, AceptarLegalRequest r);
    /// <summary>Nombre comercial y NIT (solo con plan Empresa vigente).</summary>
    Task<UsuarioDto> ActualizarPerfilEmpresaAsync(Guid actorId, PerfilEmpresaRequest r);
    /// <summary>Revoca todas las sesiones y devuelve una nueva para el dispositivo actual.</summary>
    Task<ResultadoAutenticacion> CambiarClaveAsync(Guid actorId, CambiarClaveRequest r);
    /// <summary>Cierra la sesión en TODOS los dispositivos (invalida todos los tokens emitidos).</summary>
    Task CerrarSesionesAsync(Guid actorId);
}

public sealed class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarios;
    private readonly ISesionRefreshRepository _refrescos;
    private readonly IUnidadDeTrabajo _uow;
    private readonly EmisorSesiones _emisor;
    private readonly ISesionService _sesiones;
    private readonly SeguridadOpciones _seg;
    private readonly LegalOpciones _legal;
    private readonly CorreosCuenta _correos;
    private readonly ICorreoSaliente _salida;
    private readonly IValidadorGoogle _google;
    private readonly IVerificadorCaptcha _captcha;
    private readonly VerificadorDosFactores _dosFactores;
    private readonly TimeProvider _reloj;
    private readonly ILogger<AuthService> _log;
    private readonly ConfirmadorIdentidad _confirmador;

    public AuthService(IUsuarioRepository usuarios, ISesionRefreshRepository refrescos, IUnidadDeTrabajo uow, EmisorSesiones emisor,
        ISesionService sesiones, IOptions<SeguridadOpciones> seg, IOptions<LegalOpciones> legal, CorreosCuenta correos,
        ICorreoSaliente salida, IValidadorGoogle google, IVerificadorCaptcha captcha, VerificadorDosFactores dosFactores,
        TimeProvider reloj, ILogger<AuthService> log, IImportadorFotoPerfil importadorFoto, ISuscripcionPushRepository suscripcionesPush,
        ConfirmadorIdentidad confirmador, IPublicacionRepository publicaciones, INotificador notificador, IAvisosModeracion avisosModeracion)
    {
        _confirmador = confirmador; _publicaciones = publicaciones; _notificador = notificador; _avisosModeracion = avisosModeracion;
        _usuarios = usuarios; _refrescos = refrescos; _uow = uow; _emisor = emisor; _sesiones = sesiones; _seg = seg.Value;
        _legal = legal.Value; _correos = correos; _salida = salida; _google = google; _captcha = captcha; _dosFactores = dosFactores;
        _reloj = reloj; _log = log; _importadorFoto = importadorFoto; _suscripcionesPush = suscripcionesPush;
    }

    private readonly IImportadorFotoPerfil _importadorFoto;
    private readonly ISuscripcionPushRepository _suscripcionesPush;
    private readonly IPublicacionRepository _publicaciones;
    private readonly INotificador _notificador;
    private readonly IAvisosModeracion _avisosModeracion;

    /// <summary>Motivo con que se ocultan las publicaciones de una cuenta en revisión por mayoría de edad.</summary>
    public const string MotivoOcultamientoMenor = "Cuenta en revisión por mayoría de edad.";

    private DateTime Ahora => _reloj.GetUtcNow().UtcDateTime;

    public async Task<ResultadoAutenticacion> RegistrarAsync(RegistroRequest r)
    {
        await _captcha.ExigirAsync(r.CaptchaToken, AccionesCaptcha.Registro);
        var correo = Usuario.NormalizarCorreo(r.Correo);
        if (CorreosDesechables.EsDesechable(correo, _seg.DominiosCorreoBloqueados))
            throw new ReglaDeNegocioException("No aceptamos correos temporales o desechables. Usa tu correo personal.");
        // Alias del mismo buzón (yo+1@gmail.com, y.o@gmail.com) cuentan como el mismo correo: una persona, una cuenta.
        if (await _usuarios.ExisteCorreoCanonicoAsync(Usuario.CanonizarCorreo(correo)))
            throw new ReglaDeNegocioException("Ya existe una cuenta con ese correo.");

        // Los Eco-Puntos de bienvenida se entregan al confirmar el correo (no al registrarse).
        var usuario = new Usuario(r.NombreCompleto, r.Localidad, correo, r.Clave, r.MunicipioCodigo);
        // A un menor de edad no se le crea la cuenta (y su fecha no se guarda en ninguna parte).
        usuario.RegistrarFechaNacimiento(r.FechaNacimiento!.Value, Usuario.HoyEnColombia(Ahora));
        usuario.AceptarPoliticaDatos(_legal.VersionPoliticaDatos, Ahora);
        usuario.AceptarTerminos(_legal.VersionTerminos, Ahora);
        await RegistrarInvitadorAsync(usuario, r.CodigoInvitacion);
        _usuarios.Agregar(usuario);
        var sesion = _emisor.Emitir(usuario);
        var confirmacion = await _correos.PrepararVerificacionAsync(usuario);
        await _uow.GuardarCambiosAsync(); // el índice único del correo cubre el registro simultáneo
        _salida.Encolar(confirmacion);    // solo después de guardar: el enlace siempre corresponde a un token persistido
        _log.LogInformation("Usuario registrado {UsuarioId}", usuario.Id);
        return sesion;
    }

    public async Task<ResultadoAutenticacion> LoginAsync(LoginRequest r)
    {
        await _captcha.ExigirAsync(r.CaptchaToken, AccionesCaptcha.Login);
        var ahora = Ahora;
        var usuario = await _usuarios.ObtenerPorCorreoCanonicoAsync(Usuario.CanonizarCorreo(r.Correo));

        if (usuario is null)
        {
            PasswordHasher.VerificarSenuelo(r.Clave); // mismo costo de tiempo: no se puede enumerar correos
            throw new AutenticacionException();
        }

        if (usuario.EstaBloqueado(ahora))
        {
            PasswordHasher.VerificarSenuelo(r.Clave);
            _log.LogWarning("Intento de login sobre cuenta bloqueada {UsuarioId}", usuario.Id);
            throw new AutenticacionException(); // mensaje idéntico: no se revela que está bloqueada ni por cuánto tiempo
        }

        if (!usuario.VerificarClave(r.Clave))
        {
            usuario.RegistrarLoginFallido(_seg.MaxIntentosLogin, TimeSpan.FromMinutes(_seg.MinutosBloqueo), ahora);
            try { await _uow.GuardarCambiosAsync(); }
            catch (ConflictoDeConcurrenciaException) { /* otro intento simultáneo ya actualizó el contador */ }
            throw new AutenticacionException();
        }

        ExigirNoSuspendido(usuario, ahora); // tras validar la clave: a un tercero no se le revela nada
        var conDosFactores = await ExigirSegundoFactorAsync(usuario, r.CodigoDosFactores, ahora);
        usuario.RegistrarLoginExitoso();
        var bonoRegreso = usuario.RegistrarActividad(ahora);
        var sesion = _emisor.Emitir(usuario, conDosFactores: conDosFactores);
        await _uow.GuardarCambiosAsync();
        if (bonoRegreso) await AvisarBonoRegresoAsync(usuario.Id);
        return sesion;
    }

    private Task AvisarBonoRegresoAsync(Guid usuarioId)
        => _notificador.NotificarAsync(usuarioId, TiposNotificacion.EcoPuntosGanados,
            $"¡Qué bueno verte de vuelta! Te regalamos {PoliticaEcoPuntos.PuntosBonoRegreso} Eco-Puntos.");

    /// <summary>
    /// Si la cuenta tiene 2FA: sin código → 401 "2fa_requerido" (el front muestra el campo); código incorrecto → cuenta como
    /// intento fallido (mismo bloqueo que la clave: 5 intentos), así no se puede adivinar el código de 6 dígitos.
    /// </summary>
    private async Task<bool> ExigirSegundoFactorAsync(Usuario usuario, string? codigo, DateTime ahora)
    {
        if (!usuario.DosFactoresActivo) return false;
        if (string.IsNullOrWhiteSpace(codigo)) throw new DosFactoresRequeridoException();
        if (_dosFactores.Verificar(usuario, codigo)) return true;
        usuario.RegistrarLoginFallido(_seg.MaxIntentosLogin, TimeSpan.FromMinutes(_seg.MinutosBloqueo), ahora);
        try { await _uow.GuardarCambiosAsync(); }
        catch (ConflictoDeConcurrenciaException) { /* otro intento simultáneo ya actualizó el contador */ }
        throw new AutenticacionException("El código de verificación no es correcto o ya fue usado.");
    }

    private static void ExigirNoSuspendido(Usuario u, DateTime ahora)
    {
        if (!u.SuspensionVigente(ahora)) return;
        var hasta = u.SuspendidoHasta is { } h ? $" hasta el {h:yyyy-MM-dd}" : "";
        throw new AccesoDenegadoException($"Tu cuenta está suspendida{hasta}. Motivo: {u.MotivoSuspension}");
    }

    public async Task<ResultadoAutenticacion> LoginGoogleAsync(GoogleLoginRequest r)
    {
        if (!_google.Habilitado) throw new ReglaDeNegocioException("El inicio de sesión con Google no está habilitado.");
        var id = await _google.ValidarAsync(r.IdToken) ?? throw new AutenticacionException("No se pudo validar tu cuenta de Google.");
        if (!id.CorreoVerificado) throw new AutenticacionException("Tu cuenta de Google no tiene el correo verificado.");

        var ahora = Ahora;
        var creada = false;
        var usuario = await _usuarios.ObtenerPorGoogleSubAsync(id.Sub);
        var vincular = false;
        if (usuario is null)
        {
            usuario = await _usuarios.ObtenerPorCorreoCanonicoAsync(Usuario.CanonizarCorreo(id.Correo));
            if (usuario is not null)
            {
                // Vincula una cuenta existente con el mismo correo (Google ya demostró que el correo es de esta persona).
                if (usuario.GoogleSub is not null) throw new AutenticacionException("No se pudo validar tu cuenta de Google.");
                // El correo canónico quita el alias "+…" en cualquier dominio (anti-farmeo), pero fuera de Gmail "ana+x@dominio"
                // puede ser OTRO buzón: solo se vincula si es exactamente el mismo correo (en Gmail, el mismo buzón).
                if (!MismoBuzon(usuario.Correo, id.Correo)) throw new AutenticacionException("No se pudo validar tu cuenta de Google.");
                vincular = true;
            }
            else
            {
                if (!r.AceptoPoliticaDatos)
                    throw new ReglaDeNegocioException("Para crear tu cuenta debes aceptar la política de tratamiento de datos personales.");
                if (!r.AceptoTerminos)
                    throw new ReglaDeNegocioException("Para crear tu cuenta debes aceptar los términos de uso y declarar que eres mayor de 18 años.");
                if (r.FechaNacimiento is not { } nacimiento)
                    throw new ReglaDeNegocioException("Para crear tu cuenta indica tu fecha de nacimiento: la plataforma es solo para mayores de 18 años.");
                usuario = Usuario.CrearDesdeGoogle(id.Nombre ?? "", id.Correo, id.Sub, ahora); // correo verificado por Google: recibe el bono
                usuario.RegistrarFechaNacimiento(nacimiento, Usuario.HoyEnColombia(ahora));
                usuario.AceptarPoliticaDatos(_legal.VersionPoliticaDatos, ahora);
                usuario.AceptarTerminos(_legal.VersionTerminos, ahora);
                await RegistrarInvitadorAsync(usuario, r.CodigoInvitacion);
                _usuarios.Agregar(usuario);
                creada = true;
            }
        }
        if (usuario.EstaEliminado) throw new AutenticacionException("No se pudo validar tu cuenta de Google.");

        // Una cuenta con el correo SIN verificar pudo crearla un tercero para esperar a la víctima: su clave y su 2FA
        // (si la activó) son de ese tercero, así que no se le piden a quien demuestra con Google que el correo es suyo.
        var impostorPosible = vincular && !usuario.CorreoVerificado;
        if (!creada && !impostorPosible)
        {
            // Mismo bloqueo que el login con clave: sin esto, quien controle la cuenta de Google podría probar
            // códigos de 6 dígitos sin límite. El mensaje es idéntico: no revela que la cuenta está bloqueada.
            if (usuario.EstaBloqueado(ahora))
            {
                _log.LogWarning("Intento de login con Google sobre cuenta bloqueada {UsuarioId}", usuario.Id);
                throw new AutenticacionException();
            }
        }
        ExigirNoSuspendido(usuario, ahora);
        // El segundo factor se exige ANTES de vincular: un código incorrecto no deja la cuenta vinculada a ese Google.
        var conDosFactores = !impostorPosible && await ExigirSegundoFactorAsync(usuario, r.CodigoDosFactores, ahora);
        var avisosPuntos = new AvisosEcoPuntos(); // verificar el correo o importar la foto puede completar el perfil
        avisosPuntos.Observar(usuario);
        if (vincular)
        {
            if (impostorPosible)
            {
                usuario.QuitarClave();
                if (usuario.DosFactoresActivo || usuario.SecretoDosFactoresCifrado is not null) usuario.DesactivarDosFactores();
                await _refrescos.RevocarTodasDelUsuarioAsync(usuario.Id, ahora);
                _log.LogWarning("Clave y 2FA eliminados al vincular Google a una cuenta no verificada {UsuarioId}", usuario.Id);
            }
            usuario.VincularGoogle(id.Sub);
            usuario.MarcarCorreoVerificado(ahora);
        }
        // Sin foto propia, se trae la de Google (copiada y limpia). Si falla, la persona la sube a mano: el login sigue.
        // Solo si muestra un rostro (la revisa el mismo detector que las fotos subidas a mano).
        if (string.IsNullOrWhiteSpace(usuario.FotoUrl) && await _importadorFoto.ImportarAsync(usuario.Id, id.Foto) is { } foto)
            usuario.CambiarFoto(foto.Url, foto.Estado, ahora);

        usuario.RegistrarLoginExitoso();
        var bonoRegreso = usuario.RegistrarActividad(ahora);
        var sesion = _emisor.Emitir(usuario, conDosFactores: conDosFactores);
        await _uow.GuardarCambiosAsync(); // índices únicos de correo y GoogleSub cubren dos altas simultáneas
        _sesiones.Invalidar(usuario.Id);
        await avisosPuntos.EnviarAsync(_notificador);
        if (bonoRegreso) await AvisarBonoRegresoAsync(usuario.Id);
        if (creada) _log.LogInformation("Usuario registrado con Google {UsuarioId}", usuario.Id);
        return sesion with { CuentaCreada = creada };
    }

    /// <summary>Un código que no existe no impide crear la cuenta: solo no queda la invitación.</summary>
    private async Task RegistrarInvitadorAsync(Usuario nuevo, string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return;
        if (await _usuarios.ObtenerPorCodigoInvitacionAsync(CodigosInvitacion.Normalizar(codigo)) is { } invitador)
            nuevo.RegistrarInvitador(invitador);
    }

    internal static bool MismoBuzon(string correoCuenta, string correoGoogle)
    {
        var a = Usuario.NormalizarCorreo(correoCuenta);
        var b = Usuario.NormalizarCorreo(correoGoogle);
        if (a == b) return true;
        static bool EsGmail(string c) => c.EndsWith("@gmail.com", StringComparison.Ordinal) || c.EndsWith("@googlemail.com", StringComparison.Ordinal);
        return EsGmail(a) && EsGmail(b) && Usuario.CanonizarCorreo(a) == Usuario.CanonizarCorreo(b);
    }

    public async Task<ResultadoAutenticacion> RefrescarAsync(string? tokenRefresco)
    {
        const string expirada = "Tu sesión expiró. Inicia sesión de nuevo.";
        if (!TokensSeguros.FormatoValido(tokenRefresco)) throw new AutenticacionException(expirada);

        var ahora = Ahora;
        var actual = await _refrescos.ObtenerPorHashAsync(TokensSeguros.Hash(tokenRefresco!)) ?? throw new AutenticacionException(expirada);

        if (actual.ReemplazadoPorId is not null)
        {
            // Dos pestañas refrescando a la vez: el navegador ya recibió el token nuevo, basta con reintentar.
            if (actual.RevocadoUtc > ahora.AddSeconds(-_seg.SegundosGraciaRefresco))
                throw new ConflictoDeConcurrenciaException("La sesión se renovó en otra pestaña. Vuelve a intentarlo.");

            // Reuso de un token viejo: alguien más lo tiene. Se corta toda la sesión (también al atacante).
            await _refrescos.RevocarFamiliaAsync(actual.FamiliaId, ahora);
            await _uow.GuardarCambiosAsync();
            _log.LogWarning("Reuso de token de refresco detectado para {UsuarioId}: familia {FamiliaId} revocada", actual.UsuarioId, actual.FamiliaId);
            throw new AutenticacionException(expirada);
        }

        if (!actual.EstaActiva(ahora)) throw new AutenticacionException(expirada);

        var usuario = await _usuarios.ObtenerPorIdAsync(actual.UsuarioId);
        if (usuario is null || usuario.EstaEliminado || usuario.SuspensionVigente(ahora)) throw new AutenticacionException(expirada);
        var bonoRegreso = usuario.RegistrarActividad(ahora); // marca el último ingreso (como mucho cada 6 h)
        var sesion = _emisor.Emitir(usuario, actual);
        await _uow.GuardarCambiosAsync(); // RowVersion: dos refrescos simultáneos del mismo token → uno recibe 409
        if (bonoRegreso) await AvisarBonoRegresoAsync(usuario.Id);
        return sesion;
    }

    public async Task CerrarSesionAsync(string? tokenRefresco)
    {
        if (!TokensSeguros.FormatoValido(tokenRefresco)) return;
        var actual = await _refrescos.ObtenerPorHashAsync(TokensSeguros.Hash(tokenRefresco!));
        if (actual is null) return;
        await _refrescos.RevocarFamiliaAsync(actual.FamiliaId, Ahora);
        await _uow.GuardarCambiosAsync();
    }

    private async Task<Usuario> CargarAsync(Guid id)
        => await _usuarios.ObtenerPorIdAsync(id) ?? throw new AutenticacionException("Sesión no válida.");

    public async Task<UsuarioDto> ObtenerPerfilAsync(Guid actorId)
        => Mapeos.AUsuarioDto(await CargarAsync(actorId), Ahora);

    public async Task<UsuarioDto> ActualizarPerfilAsync(Guid actorId, ActualizarPerfilRequest r)
    {
        var u = await CargarAsync(actorId);
        var avisosPuntos = new AvisosEcoPuntos();
        avisosPuntos.Observar(u);
        u.ActualizarPerfil(r.NombreCompleto, r.Localidad, r.MunicipioCodigo); // puede completar el perfil (Eco-Puntos una sola vez)
        await _uow.GuardarCambiosAsync();
        await avisosPuntos.EnviarAsync(_notificador);
        return Mapeos.AUsuarioDto(u, Ahora);
    }

    public async Task<UsuarioDto> RegistrarFechaNacimientoAsync(Guid actorId, FechaNacimientoRequest r)
    {
        var u = await CargarAsync(actorId);
        if (u.MenorDetectado) throw new MenorDeEdadDetectadoException();
        var fecha = r.FechaNacimiento!.Value;
        if (!u.MayoriaEdadConfirmada && Usuario.EsFechaDeMenor(fecha, Usuario.HoyEnColombia(Ahora)))
        {
            await MarcarMenorDetectadoAsync(u);
            throw new MenorDeEdadDetectadoException();
        }
        u.RegistrarFechaNacimiento(fecha, Usuario.HoyEnColombia(Ahora));
        await _uow.GuardarCambiosAsync();
        _log.LogInformation("Mayoría de edad registrada {UsuarioId}", u.Id);
        return Mapeos.AUsuarioDto(u, Ahora);
    }

    /// <summary>
    /// La política dice que una cuenta de menor se suprime: aquí queda marcada (sin más intentos con otra fecha), sus
    /// publicaciones activas se ocultan y la moderación la revisa. La fecha declarada no se guarda (minimización).
    /// </summary>
    private async Task MarcarMenorDetectadoAsync(Usuario u)
    {
        u.MarcarMenorDetectado(Ahora);
        foreach (var p in await _publicaciones.ListarActivasParaActualizarAsync(u.Id))
            if (!p.EstaOculta) p.Ocultar(MotivoOcultamientoMenor);
        await _uow.GuardarCambiosAsync();
        _sesiones.Invalidar(u.Id);
        _log.LogWarning("Cuenta {UsuarioId} en revisión: declaró una fecha de menor de edad", u.Id);
        await _avisosModeracion.PendienteAsync(TiposNotificacion.MenorDetectado,
            "Una cuenta declaró una fecha de menor de edad: revísala en Usuarios.", u.Id, excluir: u.Id);
    }

    public async Task<UsuarioDto> AceptarLegalAsync(Guid actorId, AceptarLegalRequest r)
    {
        var u = await CargarAsync(actorId);
        u.AceptarPoliticaDatos(_legal.VersionPoliticaDatos, Ahora);
        u.AceptarTerminos(_legal.VersionTerminos, Ahora);
        await _uow.GuardarCambiosAsync();
        _log.LogInformation("Política {Politica} y términos {Terminos} aceptados {UsuarioId}", _legal.VersionPoliticaDatos, _legal.VersionTerminos, u.Id);
        return Mapeos.AUsuarioDto(u, Ahora);
    }

    public async Task<UsuarioDto> ActualizarPerfilEmpresaAsync(Guid actorId, PerfilEmpresaRequest r)
    {
        var u = await CargarAsync(actorId);
        var antes = (u.Nit, u.NombreComercial, u.NitVerificadoUtc, u.NitRechazadoUtc);
        u.ActualizarPerfilEmpresa(r.NombreComercial, r.Nit, r.MostrarNit, Ahora, r.Descripcion, r.Horario);
        await _uow.GuardarCambiosAsync();
        // Un NIT nuevo (o el mismo con otro nombre) vuelve a la fila del panel: se avisa solo si cambió algo que revisar.
        var porVerificar = u.Nit is not null && u.NitVerificadoUtc is null && u.NitRechazadoUtc is null;
        if (porVerificar && antes != (u.Nit, u.NombreComercial, u.NitVerificadoUtc, u.NitRechazadoUtc))
            await _avisosModeracion.PendienteAsync(TiposNotificacion.NegocioPorVerificar,
                $"El negocio \"{u.NombreComercial}\" registró su NIT: verifícalo en Negocios.", u.Id, excluir: u.Id);
        return Mapeos.AUsuarioDto(u, Ahora);
    }

    public async Task<ResultadoAutenticacion> CambiarClaveAsync(Guid actorId, CambiarClaveRequest r)
    {
        var u = await CargarAsync(actorId);
        // Contraseña actual (los fallos cuentan para el bloqueo) o, si la cuenta es solo de Google, un ID token reciente:
        // con un token de acceso robado no se puede crear ni cambiar la contraseña.
        await _confirmador.ExigirAsync(u, r.ClaveActual, r.GoogleIdToken);
        if (u.TieneClave && r.ClaveActual == r.ClaveNueva)
            throw new ReglaDeNegocioException("La nueva contraseña debe ser distinta de la actual.");
        u.EstablecerClave(r.ClaveNueva); // sube VersionSeguridad: todos los tokens de acceso anteriores quedan revocados
        await _refrescos.RevocarTodasDelUsuarioAsync(u.Id, Ahora);
        var sesion = _emisor.Emitir(u);
        await _uow.GuardarCambiosAsync();
        _sesiones.Invalidar(u.Id);
        _log.LogInformation("Contraseña cambiada {UsuarioId}", u.Id);
        return sesion;
    }

    public async Task CerrarSesionesAsync(Guid actorId)
    {
        var u = await CargarAsync(actorId);
        u.InvalidarSesiones();
        await _refrescos.RevocarTodasDelUsuarioAsync(u.Id, Ahora);
        // Un celular perdido tampoco debe seguir recibiendo avisos de la cuenta.
        foreach (var s in await _suscripcionesPush.DeUsuarioAsync(u.Id)) _suscripcionesPush.Quitar(s);
        await _uow.GuardarCambiosAsync();
        _sesiones.Invalidar(u.Id);
    }
}
