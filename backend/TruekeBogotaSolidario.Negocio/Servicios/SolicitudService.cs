using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Datos.Repositorios;
using TruekeBogotaSolidario.Negocio.Archivos;
using TruekeBogotaSolidario.Negocio.Comun;
using TruekeBogotaSolidario.Negocio.Dtos;

namespace TruekeBogotaSolidario.Negocio.Servicios;

public interface ISolicitudService
{
    Task<SolicitudDto> CrearAsync(Guid actorId, CrearSolicitudRequest r);
    Task<IReadOnlyList<SolicitudDto>> ListarEnviadasAsync(Guid actorId);
    Task<IReadOnlyList<SolicitudDto>> ListarRecibidasAsync(Guid actorId);
    /// <summary>Quien debe responder acepta la propuesta vigente: queda "Aceptada" para coordinar la entrega por chat. Aún NO se otorgan puntos.</summary>
    Task<SolicitudDto> AceptarAsync(Guid actorId, Guid solicitudId);
    Task RechazarAsync(Guid actorId, Guid solicitudId, string? motivo);
    Task CancelarAsync(Guid actorId, Guid solicitudId);
    /// <summary>
    /// Cada parte confirma que la entrega ocurrió. Con ambas confirmaciones se completa y se otorgan los Eco-Puntos. Opcional: una
    /// foto de la entrega (subida como FotoChat), que solo ven las dos partes y la administración.
    /// </summary>
    Task<SolicitudDto> ConfirmarEntregaAsync(Guid actorId, Guid solicitudId, string? fotoEvidenciaUrl = null);
    /// <summary>Fotos de la entrega con URLs firmadas de corta vida: solo para las dos partes.</summary>
    Task<IReadOnlyList<EvidenciaEntregaDto>> EvidenciasAsync(Guid actorId, Guid solicitudId);
    /// <summary>Lo mismo para la moderación (Administrador): queda en la auditoría.</summary>
    Task<IReadOnlyList<EvidenciaEntregaDto>> EvidenciasAdminAsync(Guid actorId, Guid solicitudId);
    /// <summary>Cualquiera de las partes informa que el intercambio acordado no ocurrió: la publicación vuelve a estar disponible.</summary>
    Task<SolicitudDto> MarcarNoConcretadaAsync(Guid actorId, Guid solicitudId, string motivo);
    Task<CalificacionDto> CalificarAsync(Guid actorId, Guid solicitudId, CalificarRequest r);
    Task<PaginaDto<CalificacionDto>> ListarCalificacionesAsync(Guid usuarioId, int pagina, int tamano);
    /// <summary>Tarea en segundo plano: cierra las aceptadas que vencieron.</summary>
    Task<IReadOnlyList<Guid>> ListarParaCierreAutomaticoAsync(int maximo);
    Task CerrarAutomaticamenteAsync(Guid solicitudId);
    /// <summary>Tarea en segundo plano: aceptadas a las que les toca un recordatorio de entrega o de cierre.</summary>
    Task<IReadOnlyList<Guid>> ListarParaRecordatorioAsync(int maximo);
    /// <summary>Recuerda confirmar la entrega a quien aún no lo hizo (cada recordatorio sale una sola vez).</summary>
    Task RecordarEntregaAsync(Guid solicitudId);

    /// <summary>
    /// La publicación deja de estar disponible por fuera de un trueke (su dueño la retiró o moderación la ocultó): se cierran
    /// los truekes donde se OFRECÍA. Si estaba reservada como objeto ofrecido (y <paramref name="incluirAceptadas"/>), ese
    /// trueke queda no concretado y la otra publicación vuelve al catálogo. NO guarda: el llamador guarda todo junto y
    /// después envía los avisos devueltos.
    /// </summary>
    Task<AvisosDiferidos> RetirarOfertasAsync(Guid publicacionId, string motivo, bool incluirAceptadas);
    /// <summary>Un trueke aceptado no se concretó: los objetos ofrecidos (menos <paramref name="exceptoId"/>) vuelven al catálogo. NO guarda.</summary>
    Task<AvisosDiferidos> LiberarOfrecidasAsync(Solicitud noConcretada, Guid? exceptoId = null);
    /// <summary>
    /// Quien debe responder la propuesta vigente la reemplaza: otro precio (Compra) u otros objetos de quien solicita (Trueke).
    /// Pasa el turno a la otra parte; máximo <see cref="Solicitud.MaxContraofertas"/> por solicitud.
    /// </summary>
    Task<SolicitudDto> ContraofertarAsync(Guid actorId, Guid solicitudId, ContraofertaRequest r);
    /// <summary>
    /// Una parte propone cambiar las unidades (o, el vendedor, el precio por unidad) de una venta ya aceptada de una publicación
    /// con existencias. La otra parte decide; hasta entonces no se puede confirmar la entrega. Máximo 3 ajustes por solicitud.
    /// </summary>
    Task<SolicitudDto> ProponerAjusteAsync(Guid actorId, Guid solicitudId, AjusteRequest r);
    /// <summary>Quien NO propuso el ajuste lo acepta (se aplica) o lo rechaza (todo sigue igual).</summary>
    Task<SolicitudDto> ResponderAjusteAsync(Guid actorId, Guid solicitudId, bool aceptar);
    /// <summary>Quien propuso el ajuste lo retira antes de que le respondan.</summary>
    Task<SolicitudDto> RetirarAjusteAsync(Guid actorId, Guid solicitudId);
}

/// <summary>Avisos que se envían DESPUÉS de guardar (si el guardado falla, nadie recibe un aviso falso).</summary>
public sealed class AvisosDiferidos
{
    private readonly List<(Guid Usuario, string Tipo, string Mensaje, Guid Recurso)> _avisos = new();
    public void Agregar(Guid usuarioId, string tipo, string mensaje, Guid recursoId) => _avisos.Add((usuarioId, tipo, mensaje, recursoId));
    public void Agregar(AvisosDiferidos otros) => _avisos.AddRange(otros._avisos);
    public async Task EnviarAsync(INotificador notificador)
    {
        foreach (var a in _avisos) await notificador.NotificarAsync(a.Usuario, a.Tipo, a.Mensaje, a.Recurso);
    }
}

public sealed class SolicitudService : ISolicitudService
{
    private readonly ISolicitudRepository _solicitudes;
    private readonly IPublicacionRepository _pubs;
    private readonly IUsuarioRepository _usuarios;
    private readonly ITransaccionRepository _transacciones;
    private readonly ICalificacionRepository _calificaciones;
    private readonly IUnidadDeTrabajo _uow;
    private readonly TimeProvider _reloj;
    private readonly INotificador _notificador;
    private readonly IConversacionRepository _conversaciones;
    private readonly IBloqueoRepository _bloqueos;
    private readonly IMovimientoEcoPuntosRepository _movimientos;
    private readonly ILogger<SolicitudService> _log;
    private readonly IImpactoRepository _impacto;
    private readonly IFundacionRepository _fundaciones;
    private readonly IEvidenciaEntregaRepository _evidencias;
    private readonly IAlmacenArchivos _almacen;
    private readonly IAuditoriaRepository _auditoria;
    private readonly UrlsOpciones _urls;

    public SolicitudService(ISolicitudRepository solicitudes, IPublicacionRepository pubs, IUsuarioRepository usuarios,
        ITransaccionRepository transacciones, ICalificacionRepository calificaciones, IUnidadDeTrabajo uow, TimeProvider reloj,
        INotificador notificador, IConversacionRepository conversaciones, IBloqueoRepository bloqueos, IMovimientoEcoPuntosRepository movimientos,
        ILogger<SolicitudService> log, IImpactoRepository impacto, IFundacionRepository fundaciones, IEvidenciaEntregaRepository evidencias,
        IAlmacenArchivos almacen, IAuditoriaRepository auditoria, IOptions<UrlsOpciones> urls)
    {
        _impacto = impacto; _fundaciones = fundaciones; _evidencias = evidencias; _almacen = almacen; _auditoria = auditoria; _urls = urls.Value;
        _solicitudes = solicitudes; _pubs = pubs; _usuarios = usuarios; _transacciones = transacciones; _calificaciones = calificaciones;
        _uow = uow; _reloj = reloj; _notificador = notificador; _conversaciones = conversaciones; _bloqueos = bloqueos; _movimientos = movimientos; _log = log;
    }

    private DateTime Ahora => _reloj.GetUtcNow().UtcDateTime;

    private Task NotificarAsync(Guid usuarioId, string tipo, string mensaje, Guid recursoId)
        => _notificador.NotificarAsync(usuarioId, tipo, mensaje, recursoId);

    // ---------------- Crear / listar ----------------
    public async Task<SolicitudDto> CrearAsync(Guid actorId, CrearSolicitudRequest r)
    {
        var solicitante = await _usuarios.ObtenerPorIdAsync(actorId) ?? throw new AutenticacionException("Sesión no válida.");
        Guardas.ExigirCuentaCompleta(solicitante, Ahora);
        var ahora = Ahora;
        var pub = await _pubs.ObtenerPorIdAsync(r.PublicacionId);
        if (pub is null || !pub.EsVisible || pub.Propietario!.EstaEliminado || pub.Propietario.SuspensionVigente(ahora))
            throw new NoEncontradoException("Publicación no encontrada.");
        if (pub.PropietarioId == actorId) throw new ReglaDeNegocioException("No puedes solicitar tu propia publicación.");
        if (await _bloqueos.ExisteEntreAsync(actorId, pub.PropietarioId))
            throw new ReglaDeNegocioException("No puedes solicitar esta publicación.");
        if (pub.Estado == EstadoPublicacionEnum.EnNegociacion)
            throw new ReglaDeNegocioException("El dueño está concretando con otra persona. Guárdala en favoritos: si no se concreta, vuelve a estar disponible.");
        if (pub.Estado == EstadoPublicacionEnum.Agotada)
            throw new ReglaDeNegocioException("Se agotaron las unidades por ahora. Guárdala en favoritos: si el vendedor repone, vuelve a estar disponible.");
        if (pub.Estado != EstadoPublicacionEnum.Disponible) throw new ReglaDeNegocioException("La publicación ya no está disponible.");
        if (await _solicitudes.ExisteEnCursoAsync(pub.Id, actorId))
            throw new ReglaDeNegocioException("Ya enviaste una solicitud para esta publicación. Sigue la conversación en Mensajes.");
        if (await _solicitudes.ContarPendientesPorSolicitanteAsync(actorId) >= Limites.MaxSolicitudesPendientesPorUsuario)
            throw new ReglaDeNegocioException($"Tienes {Limites.MaxSolicitudesPendientesPorUsuario} solicitudes pendientes. Espera respuesta o cancela alguna.");

        // Unidades: solo una publicación con existencias admite más de una, y ahí el precio es el publicado (por unidad).
        var cantidad = r.Cantidad ?? 1;
        if (!pub.TieneExistencias && cantidad != 1) throw new ReglaDeNegocioException("Esta publicación es de una sola unidad.");
        if (pub.TieneExistencias)
        {
            if (r.PrecioPropuestoCop is not null)
                throw new ReglaDeNegocioException("En esta publicación el precio es el publicado, por unidad. Si quieres una rebaja, pídela por el chat: el vendedor puede cambiarlo.");
            if (cantidad > pub.UnidadesDisponibles)
                throw new ReglaDeNegocioException($"Solo quedan {pub.UnidadesDisponibles} unidades disponibles.");
        }

        var ids = (r.PublicacionesOfrecidasIds ?? new List<Guid>())
            .Concat(r.PublicacionOfrecidaId is { } una ? new[] { una } : Array.Empty<Guid>()).Distinct().ToList();
        var ofrecidas = await ValidarOfrecidasAsync(ids, pub, actorId);
        if (r.PrecioPropuestoCop is not null && pub.Modo != ModoTransaccion.Compra)
            throw new ReglaDeNegocioException("Solo en una compra se propone un precio.");
        if (r.PrecioPropuestoCop is not null && ofrecidas.Count > 0) throw new ReglaDeNegocioException(PrecioUObjetos);
        if (r.ComplementoCop is not null && ofrecidas.Count == 0) throw new ReglaDeNegocioException(ComplementoSinObjetos);
        // En una venta que también acepta trueke, ofrecer objetos convierte la solicitud en un trueke.
        var modo = ofrecidas.Count > 0 ? ModoTransaccion.Trueke : pub.Modo;
        // Con existencias la solicitud guarda siempre el precio por unidad de ese momento: cambiarlo después no la altera.
        var precio = pub.TieneExistencias ? (modo == ModoTransaccion.Compra ? pub.PrecioReferenciaCop : null)
            : r.PrecioPropuestoCop == pub.PrecioReferenciaCop ? null : r.PrecioPropuestoCop;

        // Varias personas pueden estar interesadas a la vez: la publicación sigue en el catálogo hasta que el dueño elija a una.
        // Los objetos ofrecidos también siguen disponibles (se pueden ofrecer en varios truekes) hasta que alguno se acepte.
        var solicitud = new Solicitud(pub.Id, actorId, modo, r.Mensaje, ofrecidas.Select(o => o.Id).ToList(), precio,
            r.ComplementoCop, r.ComplementoLoPagaSolicitante, cantidad);
        _solicitudes.Agregar(solicitud);

        // El chat nace con la solicitud; su mensaje es el primero de la conversación.
        var conversacion = new Conversacion(solicitud.Id, pub.Id, pub.PropietarioId, actorId, ahora);
        _conversaciones.Agregar(conversacion);
        _conversaciones.AgregarMensaje(new Mensaje(conversacion.Id, actorId, solicitud.Mensaje, ahora));
        await _uow.GuardarCambiosAsync();

        await NotificarAsync(pub.PropietarioId, TiposNotificacion.SolicitudNueva, ofrecidas.Count > 0
            ? $"Nueva propuesta de trueke para \"{pub.Titulo}\": te ofrecen {Titulos(ofrecidas)}{TextoComplemento(solicitud, destinatarioEsSolicitante: false)}."
            : pub.TieneExistencias && precio is { } unitario ? TextoVentaPorUnidades(pub, solicitud, unitario)
            : precio is { } p ? $"Nueva solicitud para \"{pub.Titulo}\": te ofrecen {Cop(p)}." : $"Nueva solicitud para \"{pub.Titulo}\".", solicitud.Id);
        return ADto(solicitud, pub, solicitante, actorId, conversacion.Id, puedoCalificar: false, ahora, ofrecidas, evidencias: 0);
    }

    /// <summary>Aviso al vendedor de una solicitud de una publicación con existencias; con varias unidades le recuerda que puede cambiar el precio.</summary>
    private static string TextoVentaPorUnidades(Publicacion pub, Solicitud s, decimal unitario)
        => s.Cantidad > 1
            ? $"Nueva solicitud para \"{pub.Titulo}\": {s.Cantidad} unidades a {Cop(unitario)} c/u = {Cop(unitario * s.Cantidad)}. Puedes aceptarla o cambiar el precio de esta venta."
            : $"Nueva solicitud para \"{pub.Titulo}\": 1 unidad a {Cop(unitario)}.";

    /// <summary>" por 5 unidades a $10.000 c/u (total $50.000)" o " por $30.000" ("" sin precio).</summary>
    private static string TextoPrecioAcordado(Solicitud s)
        => s.PrecioPropuestoCop is not { } p ? ""
            : s.Cantidad > 1 ? $" por {s.Cantidad} unidades a {Cop(p)} c/u (total {Cop(p * s.Cantidad)})"
            : $" por {Cop(p)}";

    private const string PrecioUObjetos = "Propón un precio u objetos a cambio, no las dos cosas.";
    private const string ComplementoSinObjetos = "Para sumar dinero ofrece al menos un objeto; sin objetos sería una compra.";

    /// <summary>
    /// " + $50.000 de tu parte" / " + $50.000 de su parte" según a quién se le avise ("" sin complemento). El dinero se paga
    /// entre las partes: el aviso solo informa la propuesta.
    /// </summary>
    private static string TextoComplemento(Solicitud s, bool destinatarioEsSolicitante)
        => s.ComplementoCop is { } c && s.ComplementoLoPagaSolicitante is { } loPagaSolicitante
            ? $" + {Cop(c)} {(loPagaSolicitante == destinatarioEsSolicitante ? "de tu parte" : "de su parte")}"
            : "";

    /// <summary>
    /// Lo que se ofrece en un trueke (o en una venta que también lo acepta): publicaciones de QUIEN SOLICITA, disponibles y
    /// visibles, hasta 3 (lista vacía = nada). En una contraoferta del dueño también son de quien solicita: elige cuáles prefiere.
    /// </summary>
    private async Task<IReadOnlyList<Publicacion>> ValidarOfrecidasAsync(IReadOnlyList<Guid> ids, Publicacion pedida, Guid solicitanteId)
    {
        if (ids.Count == 0) return Array.Empty<Publicacion>();
        if (!pedida.AdmiteTrueke)
            throw new ReglaDeNegocioException(pedida.Modo == ModoTransaccion.Compra
                ? "Esta venta no acepta trueke: propón un precio."
                : "Solo en un trueke se ofrecen objetos a cambio.");
        if (ids.Count > Solicitud.MaxObjetosOfrecidos)
            throw new ReglaDeNegocioException($"Puedes ofrecer hasta {Solicitud.MaxObjetosOfrecidos} objetos.");
        var lista = new List<Publicacion>();
        foreach (var id in ids.Distinct())
        {
            var o = await _pubs.ObtenerPorIdAsync(id);
            if (o is null || o.PropietarioId != solicitanteId) throw new NoEncontradoException("No encontramos uno de los objetos ofrecidos.");
            if (o.Id == pedida.Id || o.Estado != EstadoPublicacionEnum.Disponible || !o.EsVisible)
                throw new ReglaDeNegocioException($"\"{o.Titulo}\" no está disponible para ofrecerlo: debe estar publicado y sin reservar.");
            if (o.TieneExistencias)
                throw new ReglaDeNegocioException($"\"{o.Titulo}\" tiene varias unidades a la venta: no se puede ofrecer en un trueke.");
            lista.Add(o);
        }
        return lista;
    }

    private static string Titulos(IEnumerable<Publicacion> pubs) => string.Join(" + ", pubs.Select(p => $"\"{p.Titulo}\""));

    private static readonly System.Globalization.CultureInfo Colombia = System.Globalization.CultureInfo.GetCultureInfo("es-CO");
    private static string Cop(decimal valor) => "$" + valor.ToString("N0", Colombia);

    // ---------------- Contraofertas ----------------
    public async Task<SolicitudDto> ContraofertarAsync(Guid actorId, Guid solicitudId, ContraofertaRequest r)
    {
        var s = await CargarComoParticipanteAsync(actorId, solicitudId);
        var pub = s.Publicacion!;
        var esDuenio = pub.PropietarioId == actorId;
        var actor = esDuenio ? pub.Propietario! : s.Solicitante!;
        Guardas.ExigirCuentaCompleta(actor, Ahora);
        if (s.Estado != EstadoSolicitud.Pendiente) throw new ReglaDeNegocioException("Solo se negocia una solicitud pendiente.");
        if (pub.Estado != EstadoPublicacionEnum.Disponible)
            throw new ReglaDeNegocioException(pub.TieneExistencias
                ? "No quedan unidades disponibles por ahora: espera a que se repongan o se libere alguna."
                : "La publicación está reservada para otra persona: por ahora no se puede negociar.");

        var cantidad = r.Cantidad ?? s.Cantidad;
        if (!pub.TieneExistencias && cantidad != 1) throw new ReglaDeNegocioException("Esta publicación es de una sola unidad.");
        if (pub.TieneExistencias)
        {
            if (cantidad > pub.UnidadesDisponibles)
                throw new ReglaDeNegocioException($"Solo quedan {pub.UnidadesDisponibles} unidades disponibles.");
            // El precio por unidad es del vendedor: quien compra solo puede cambiar las unidades.
            if (!esDuenio && r.PrecioPropuestoCop is { } pideOtro && pideOtro != (s.PrecioPropuestoCop ?? pub.PrecioReferenciaCop))
                throw new ReglaDeNegocioException("Solo el vendedor puede cambiar el precio por unidad. Si quieres una rebaja, pídela por el chat.");
        }

        var ids = (r.PublicacionesOfrecidasIds ?? new List<Guid>()).Distinct().ToList();
        IReadOnlyList<Publicacion> ofrecidas = Array.Empty<Publicacion>();
        decimal? precio = null;
        string resumen;
        if (pub.Modo == ModoTransaccion.Donacion)
            throw new ReglaDeNegocioException("En una donación no hay contraofertas: acepta o conversa por el chat.");
        if (pub.Modo == ModoTransaccion.Compra && ids.Count > 0 && !pub.AceptaTrueke)
            throw new ReglaDeNegocioException("En una compra se propone un precio, no objetos.");
        if (r.PrecioPropuestoCop is not null && ids.Count > 0) throw new ReglaDeNegocioException(PrecioUObjetos);
        if (r.ComplementoCop is not null && ids.Count == 0) throw new ReglaDeNegocioException(ComplementoSinObjetos);
        if (r.ComplementoCop is not null && r.ComplementoLoPagaSolicitante is null) throw new ReglaDeNegocioException("Indica quién le paga a quién.");
        var complemento = r.ComplementoCop;
        var loPagaSolicitante = complemento is null ? null : r.ComplementoLoPagaSolicitante;

        // Objetos: un trueke, o una venta que también acepta trueke (la propuesta pasa a ser un trueke).
        var modo = pub.Modo == ModoTransaccion.Trueke || ids.Count > 0 ? ModoTransaccion.Trueke : ModoTransaccion.Compra;
        if (modo == ModoTransaccion.Trueke)
        {
            if (r.PrecioPropuestoCop is not null) throw new ReglaDeNegocioException("En un trueke se proponen objetos, no dinero.");
            if (ids.Count == 0) throw new ReglaDeNegocioException("Elige al menos un objeto para la contraoferta.");
            if (s.Modo == ModoTransaccion.Trueke && ids.ToHashSet().SetEquals(s.Ofrecidas.Select(o => o.PublicacionId))
                && complemento == s.ComplementoCop && loPagaSolicitante == s.ComplementoLoPagaSolicitante && cantidad == s.Cantidad)
                throw new ReglaDeNegocioException("Esa es la misma propuesta: si te sirve, acéptala.");
            ofrecidas = await ValidarOfrecidasAsync(ids, pub, s.SolicitanteId);
            // El texto del dinero se escribe desde quien recibe el aviso: "de tu parte" es la persona que lo lee.
            var dinero = complemento is { } c && loPagaSolicitante is { } paga
                ? $" + {Cop(c)} {(paga == !esDuenio ? "de su parte" : "de tu parte")}" : "";
            resumen = esDuenio ? $"prefiere {Titulos(ofrecidas)}{dinero} a cambio" : $"ahora ofrece {Titulos(ofrecidas)}{dinero}";
        }
        else
        {
            // Con existencias, quien compra puede cambiar solo las unidades: el precio por unidad sigue siendo el vigente.
            precio = r.PrecioPropuestoCop ?? (pub.TieneExistencias ? s.PrecioPropuestoCop ?? pub.PrecioReferenciaCop : null)
                ?? throw new ReglaDeNegocioException("Escribe el precio que propones.");
            if (s.Modo == ModoTransaccion.Compra && precio == (s.PrecioPropuestoCop ?? pub.PrecioReferenciaCop) && cantidad == s.Cantidad)
                throw new ReglaDeNegocioException(pub.TieneExistencias
                    ? "Es la misma propuesta (mismo precio y unidades): si te sirve, acéptala."
                    : "Ese es el mismo precio: si te sirve, acepta la propuesta.");
            // Si venían negociando objetos, ahora la propuesta es pagar.
            resumen = s.Modo == ModoTransaccion.Compra ? $"propone {Cop(precio.Value)}" : $"propone pagar {Cop(precio.Value)} en lugar del trueke";
            if (pub.TieneExistencias)
                resumen = esDuenio
                    ? $"cambió el precio a {Cop(precio.Value)} por unidad ({cantidad} {(cantidad == 1 ? "unidad" : "unidades")} = {Cop(precio.Value * cantidad)})"
                    : $"pide {cantidad} {(cantidad == 1 ? "unidad" : "unidades")} a {Cop(precio.Value)} c/u = {Cop(precio.Value * cantidad)}";
            else if (precio == pub.PrecioReferenciaCop) precio = null; // volver al publicado
        }

        s.Contraofertar(esDuenio, modo, ofrecidas.Select(o => o.Id).ToList(), precio, complemento, loPagaSolicitante, cantidad);
        await _uow.GuardarCambiosAsync();
        var otra = esDuenio ? s.SolicitanteId : pub.PropietarioId;
        var restantes = Solicitud.MaxContraofertas - s.Contraofertas;
        await NotificarAsync(otra, TiposNotificacion.SolicitudContraoferta,
            $"Contraoferta por \"{pub.Titulo}\": {Mapeos.NombrePublico(actor.NombreCompleto)} {resumen}. Acéptala, contraoferta o retírate"
            + (restantes > 0 ? "." : " (ya no quedan más contraofertas)."), s.Id);
        return await UnaAsync(actorId, s);
    }

    // ---------------- Ajuste de la venta aceptada ----------------
    /// <summary>"3 unidades a $9.000 c/u = $27.000" (o solo las unidades si no hay precio).</summary>
    private static string TextoAjuste(int cantidad, decimal? unitario)
        => unitario is { } p ? $"{UnidadesEnTexto(cantidad)} a {Cop(p)} c/u = {Cop(p * cantidad)}" : UnidadesEnTexto(cantidad);

    private static string UnidadesEnTexto(int n) => $"{n} {(n == 1 ? "unidad" : "unidades")}";

    private async Task<(Solicitud S, Publicacion Pub, bool EsDuenio)> CargarAjusteAsync(Guid actorId, Guid solicitudId)
    {
        var s = await CargarComoParticipanteAsync(actorId, solicitudId);
        var pub = s.Publicacion!;
        var esDuenio = pub.PropietarioId == actorId;
        Guardas.ExigirCuentaCompleta(esDuenio ? pub.Propietario! : s.Solicitante!, Ahora);
        if (!pub.TieneExistencias) throw new ReglaDeNegocioException("Solo se ajusta una venta de una publicación con unidades.");
        return (s, pub, esDuenio);
    }

    public async Task<SolicitudDto> ProponerAjusteAsync(Guid actorId, Guid solicitudId, AjusteRequest r)
    {
        var (s, pub, esDuenio) = await CargarAjusteAsync(actorId, solicitudId);
        if (r.Cantidad is null && r.PrecioPropuestoCop is null) throw new ReglaDeNegocioException("Indica las unidades o el precio por unidad.");
        var cantidad = r.Cantidad ?? s.Cantidad;
        // Subir las unidades exige que haya libres: se vuelve a comprobar al aceptar.
        if (cantidad > s.Cantidad && cantidad - s.Cantidad > pub.UnidadesDisponibles)
            throw new ReglaDeNegocioException($"Solo quedan {pub.UnidadesDisponibles} unidades libres: la venta puede subir hasta {s.Cantidad + pub.UnidadesDisponibles}.");
        s.ProponerAjuste(esDuenio, cantidad, r.PrecioPropuestoCop);
        await _uow.GuardarCambiosAsync();

        var otra = esDuenio ? s.SolicitanteId : pub.PropietarioId;
        var autor = Mapeos.NombrePublico((esDuenio ? pub.Propietario! : s.Solicitante!).NombreCompleto);
        await NotificarAsync(otra, TiposNotificacion.SolicitudAjuste,
            $"{autor} propone ajustar la venta de \"{pub.Titulo}\": {TextoAjuste(cantidad, s.AjustePrecioCop ?? s.PrecioPropuestoCop)} (antes {TextoAjuste(s.Cantidad, s.PrecioPropuestoCop)}). "
            + "Acéptalo o recházalo; hasta que respondas no se puede confirmar la entrega.", s.Id);
        return await UnaAsync(actorId, s);
    }

    public async Task<SolicitudDto> ResponderAjusteAsync(Guid actorId, Guid solicitudId, bool aceptar)
    {
        var (s, pub, esDuenio) = await CargarAjusteAsync(actorId, solicitudId);
        if (!s.TieneAjusteEnCurso) throw new ReglaDeNegocioException("No hay un ajuste esperando respuesta.");
        // Antes de tocar las unidades: quien propuso no se responde a sí mismo.
        if (s.AjustePropuestoPorDuenio == esDuenio)
            throw new ReglaDeNegocioException("Tu propuesta espera la respuesta de la otra persona. Puedes retirarla.");
        var propone = s.AjustePropuestoPorDuenio == true ? pub.PropietarioId : s.SolicitanteId;
        var avisos = new AvisosDiferidos();
        string resultado;
        if (!aceptar)
        {
            s.RechazarAjuste(esDuenio);
            resultado = "rechazó el ajuste: la venta sigue como estaba";
        }
        else
        {
            var nuevas = s.AjusteCantidad!.Value;
            var diferencia = nuevas - s.Cantidad;
            if (diferencia > 0)
            {
                if (pub.Estado != EstadoPublicacionEnum.Disponible || diferencia > pub.UnidadesDisponibles)
                    throw new ReglaDeNegocioException($"Ya no quedan tantas unidades libres (quedan {pub.UnidadesDisponibles}): rechaza el ajuste o pide otro con menos unidades.");
                pub.ApartarUnidades(diferencia);
                // Si se llevó las últimas, las demás solicitudes pendientes esperan (igual que al aceptar una venta).
                if (pub.Estado == EstadoPublicacionEnum.Agotada) await PonerEnEsperaAsync(pub, exceptoId: s.Id, avisos);
            }
            else if (diferencia < 0)
            {
                var estabaAgotada = pub.Estado == EstadoPublicacionEnum.Agotada;
                pub.DevolverUnidades(-diferencia);
                if (estabaAgotada) await AgregarAvisosListaDeEsperaAsync(pub, avisos);
            }
            var texto = TextoAjuste(nuevas, s.AjustePrecioCop ?? s.PrecioPropuestoCop);
            s.AceptarAjuste(esDuenio);
            resultado = $"aceptó el ajuste: la venta queda en {texto}. Confirmen la entrega de nuevo cuando ocurra";
        }
        await _uow.GuardarCambiosAsync();

        var quien = Mapeos.NombrePublico((esDuenio ? pub.Propietario! : s.Solicitante!).NombreCompleto);
        await NotificarAsync(propone, TiposNotificacion.SolicitudAjusteRespondido, $"{quien} {resultado} (\"{pub.Titulo}\").", s.Id);
        await avisos.EnviarAsync(_notificador);
        return await UnaAsync(actorId, s);
    }

    public async Task<SolicitudDto> RetirarAjusteAsync(Guid actorId, Guid solicitudId)
    {
        var (s, pub, esDuenio) = await CargarAjusteAsync(actorId, solicitudId);
        s.RetirarAjuste(esDuenio);
        await _uow.GuardarCambiosAsync();
        var otra = esDuenio ? s.SolicitanteId : pub.PropietarioId;
        var autor = Mapeos.NombrePublico((esDuenio ? pub.Propietario! : s.Solicitante!).NombreCompleto);
        await NotificarAsync(otra, TiposNotificacion.SolicitudAjusteRespondido, $"{autor} retiró el ajuste de la venta de \"{pub.Titulo}\": sigue como estaba.", s.Id);
        return await UnaAsync(actorId, s);
    }

    private async Task<IReadOnlyList<SolicitudDto>> MapearAsync(Guid actorId, IReadOnlyList<Solicitud> lista)
    {
        var ahora = Ahora;
        var ids = lista.Select(s => s.Id).ToList();
        var conversaciones = await _conversaciones.IdsPorSolicitudAsync(ids);
        var calificadas = await _calificaciones.SolicitudesCalificadasPorAsync(actorId, ids);
        var evidencias = await _evidencias.ContarAsync(ids);
        return lista.Select(s => ADto(s, s.Publicacion!, s.Solicitante!, actorId,
            conversaciones.TryGetValue(s.Id, out var c) ? c : null,
            PuedeCalificar(s, ahora) && !calificadas.Contains(s.Id), ahora, Ofrecidas(s), evidencias.GetValueOrDefault(s.Id))).ToList();
    }

    public async Task<IReadOnlyList<SolicitudDto>> ListarEnviadasAsync(Guid actorId)
        => await MapearAsync(actorId, await _solicitudes.ListarPorSolicitanteAsync(actorId));

    public async Task<IReadOnlyList<SolicitudDto>> ListarRecibidasAsync(Guid actorId)
        => await MapearAsync(actorId, await _solicitudes.ListarRecibidasAsync(actorId));

    private async Task<SolicitudDto> UnaAsync(Guid actorId, Solicitud s) => (await MapearAsync(actorId, new[] { s }))[0];

    /// <summary>Los objetos de la propuesta vigente, en el orden en que se eligieron (requiere Ofrecidas.Publicacion cargada).</summary>
    private static IReadOnlyList<Publicacion> Ofrecidas(Solicitud s)
        => s.Ofrecidas.OrderBy(o => o.Orden).Select(o => o.Publicacion).OfType<Publicacion>().ToList();

    // ---------------- Respuesta del dueño ----------------
    private async Task<Solicitud> CargarComoDuenioAsync(Guid actorId, Guid solicitudId)
    {
        var s = await _solicitudes.ObtenerPorIdAsync(solicitudId);
        if (s is null || s.Publicacion!.PropietarioId != actorId) throw new NoEncontradoException("Solicitud no encontrada.");
        return s;
    }

    private async Task<Solicitud> CargarComoParticipanteAsync(Guid actorId, Guid solicitudId)
    {
        var s = await _solicitudes.ObtenerPorIdAsync(solicitudId);
        if (s is null || (s.SolicitanteId != actorId && s.Publicacion!.PropietarioId != actorId))
            throw new NoEncontradoException("Solicitud no encontrada.");
        return s;
    }

    /// <summary>
    /// Acepta la propuesta vigente quien debe responderla: el dueño la solicitud (o la contraoferta de quien solicita), o
    /// quien solicita la contraoferta del dueño. En los dos casos el resultado es el mismo: el acuerdo queda Aceptado.
    /// </summary>
    public async Task<SolicitudDto> AceptarAsync(Guid actorId, Guid solicitudId)
    {
        var s = await CargarComoParticipanteAsync(actorId, solicitudId);
        var pub = s.Publicacion!;
        var esDuenio = pub.PropietarioId == actorId;
        Guardas.ExigirCuentaCompleta(pub.Propietario!, Ahora); // quien entrega también debe mostrar su cara (publicaciones anteriores a la regla)
        if (!esDuenio) Guardas.ExigirCuentaCompleta(s.Solicitante!, Ahora);
        if (pub.Estado == EstadoPublicacionEnum.EnNegociacion)
            throw new ReglaDeNegocioException(esDuenio
                ? "Ya elegiste a otra persona para esta publicación. Si no se concreta, podrás elegir a alguien de la lista de espera."
                : "El dueño está concretando con otra persona. Si no se concreta, podrás aceptar.");
        if (pub.TieneExistencias)
        {
            if (pub.Estado == EstadoPublicacionEnum.Agotada)
                throw new ReglaDeNegocioException("No quedan unidades disponibles. Si el vendedor repone o se libera una venta, podrás aceptar.");
            if (s.Cantidad > pub.UnidadesDisponibles)
                throw new ReglaDeNegocioException($"Solo quedan {pub.UnidadesDisponibles} unidades y la solicitud pide {s.Cantidad}: contraoferta con menos unidades.");
        }
        var ofrecidas = Ofrecidas(s);
        if (ofrecidas.FirstOrDefault(o => o.Estado != EstadoPublicacionEnum.Disponible || !o.EsVisible) is { } noDisponible)
            throw new ReglaDeNegocioException($"\"{noDisponible.Titulo}\" ya no está disponible. Contraoferta con otros objetos, retírate o conversen por el chat.");

        // Aceptar reserva la publicación y la saca del catálogo (con existencias, aparta las unidades de esta venta y la publicación
        // sigue mientras queden). RowVersion: dos aceptaciones simultáneas → una recibe 409 y nunca se aparta de más.
        s.Aceptar(esDuenio, Ahora);
        if (pub.TieneExistencias) pub.ApartarUnidades(s.Cantidad);
        else pub.MarcarEnNegociacion();
        var avisos = new AvisosDiferidos();
        var precio = TextoPrecioAcordado(s);
        if (esDuenio)
            avisos.Agregar(s.SolicitanteId, TiposNotificacion.SolicitudAceptada, ofrecidas.Count == 0
                ? $"¡Aceptaron tu solicitud para \"{pub.Titulo}\"{precio}! Coordinen la entrega por el chat y confírmala cuando ocurra."
                : $"¡Aceptaron tu trueke: {Titulos(ofrecidas)}{TextoComplemento(s, destinatarioEsSolicitante: true)} por \"{pub.Titulo}\"! Todos los objetos quedan reservados. Coordinen la entrega por el chat"
                  + (s.ComplementoCop is null ? "." : " y cómo se paga el dinero entre ustedes."), s.Id);
        else
            avisos.Agregar(pub.PropietarioId, TiposNotificacion.SolicitudAceptada,
                $"¡Aceptaron tu contraoferta por \"{pub.Titulo}\"{precio}! Queda reservada: coordinen la entrega por el chat.", s.Id);
        // Con existencias, las demás solicitudes solo esperan si esta venta se llevó las últimas unidades.
        if (!pub.TieneExistencias || pub.Estado == EstadoPublicacionEnum.Agotada) await PonerEnEsperaAsync(pub, exceptoId: s.Id, avisos);
        // Un objeto reservado ya no puede entregarse en otro trueke: se cierran las propuestas donde se ofrecía (una publicación
        // con existencias nunca se ofrece, así que no tiene ninguna).
        if (!pub.TieneExistencias) await CancelarOfertasPendientesAsync(pub.Id, s.Id, $"\"{pub.Titulo}\" quedó reservado en otro intercambio.", avisos);

        foreach (var ofrecida in ofrecidas)
        {
            // Los objetos ofrecidos también se reservan: salen del catálogo y quienes los pidieron quedan en lista de espera.
            ofrecida.MarcarEnNegociacion();
            await PonerEnEsperaAsync(ofrecida, exceptoId: null, avisos);
            await CancelarOfertasPendientesAsync(ofrecida.Id, s.Id, $"Ofreciste \"{ofrecida.Titulo}\" en otro trueke que ya fue aceptado.", avisos);
        }
        await _uow.GuardarCambiosAsync();
        await avisos.EnviarAsync(_notificador);
        return await UnaAsync(actorId, s);
    }

    /// <summary>Las solicitudes pendientes de una publicación que acaba de reservarse quedan en lista de espera (se avisa).</summary>
    private async Task PonerEnEsperaAsync(Publicacion pub, Guid? exceptoId, AvisosDiferidos avisos)
    {
        foreach (var otra in (await _solicitudes.ListarEnCursoPorPublicacionAsync(pub.Id, incluirAceptada: false)).Where(x => x.Id != exceptoId))
            avisos.Agregar(otra.SolicitanteId, TiposNotificacion.SolicitudEnEspera, pub.TieneExistencias
                ? $"Se agotaron las unidades de \"{pub.Titulo}\" por ahora. Tu solicitud queda en lista de espera: si el vendedor repone o se libera una venta, podrá elegirte."
                : $"El dueño de \"{pub.Titulo}\" está concretando con otra persona. Tu solicitud queda en lista de espera: si no se concreta, podrá elegirte.", otra.Id);
    }

    /// <summary>Cancela (con aviso a ambas partes) las propuestas PENDIENTES donde esa publicación se ofrecía a cambio.</summary>
    private async Task CancelarOfertasPendientesAsync(Guid publicacionId, Guid? exceptoId, string motivo, AvisosDiferidos avisos)
    {
        foreach (var o in (await _solicitudes.ListarEnCursoQueOfrecenAsync(publicacionId, incluirAceptada: false)).Where(x => x.Id != exceptoId))
        {
            o.Cancelar(motivo);
            avisos.Agregar(o.Publicacion!.PropietarioId, TiposNotificacion.SolicitudCancelada,
                $"Se retiró una propuesta de trueke para \"{o.Publicacion.Titulo}\": el objeto ofrecido ya no está disponible.", o.Id);
            avisos.Agregar(o.SolicitanteId, TiposNotificacion.SolicitudCancelada,
                $"Se retiró tu propuesta de trueke para \"{o.Publicacion.Titulo}\". {motivo}", o.Id);
        }
    }

    public async Task<AvisosDiferidos> RetirarOfertasAsync(Guid publicacionId, string motivo, bool incluirAceptadas)
    {
        var avisos = new AvisosDiferidos();
        await CancelarOfertasPendientesAsync(publicacionId, null, motivo, avisos);
        if (!incluirAceptadas) return avisos;
        foreach (var s in await _solicitudes.ListarEnCursoQueOfrecenAsync(publicacionId, incluirAceptada: true))
        {
            if (s.Estado != EstadoSolicitud.Aceptada) continue;
            // Ese objeto ofrecido ya no se entregará: el trueke no se concreta y lo pedido (y los demás objetos) vuelven al catálogo.
            s.MarcarNoConcretada(motivo, Ahora);
            avisos.Agregar(s.Publicacion!.PropietarioId, TiposNotificacion.IntercambioNoConcretado,
                $"El trueke por \"{s.Publicacion.Titulo}\" no se concretará: {motivo} "
                + (s.Publicacion.TieneExistencias ? "Las unidades de esa venta volvieron a tu publicación." : "Tu publicación volvió al catálogo."), s.Id);
            await SoltarReservaAsync(s, avisos);
            avisos.Agregar(await LiberarOfrecidasAsync(s, exceptoId: publicacionId));
        }
        return avisos;
    }

    public async Task<AvisosDiferidos> LiberarOfrecidasAsync(Solicitud noConcretada, Guid? exceptoId = null)
    {
        var avisos = new AvisosDiferidos();
        foreach (var ofrecida in Ofrecidas(noConcretada).Where(o => o.Id != exceptoId && o.Estado == EstadoPublicacionEnum.EnNegociacion))
        {
            ofrecida.VolverADisponible();
            await AgregarAvisosListaDeEsperaAsync(ofrecida, avisos);
        }
        return avisos;
    }

    public async Task RechazarAsync(Guid actorId, Guid solicitudId, string? motivo)
    {
        var s = await CargarComoDuenioAsync(actorId, solicitudId);
        s.Rechazar(motivo ?? ""); // solo pendientes: la publicación no cambia (sigue disponible o reservada para otra persona)
        await _uow.GuardarCambiosAsync();
        await NotificarAsync(s.SolicitanteId, TiposNotificacion.SolicitudRechazada, $"Tu solicitud para \"{s.Publicacion!.Titulo}\" fue rechazada.", s.Id);
    }

    public async Task CancelarAsync(Guid actorId, Guid solicitudId)
    {
        var s = await _solicitudes.ObtenerPorIdAsync(solicitudId);
        if (s is null || s.SolicitanteId != actorId) throw new NoEncontradoException("Solicitud no encontrada.");
        s.Cancelar(); // solo pendientes: la publicación no cambia
        await _uow.GuardarCambiosAsync();
        await NotificarAsync(s.Publicacion!.PropietarioId, TiposNotificacion.SolicitudCancelada, $"Se canceló una solicitud para \"{s.Publicacion.Titulo}\".", s.Id);
    }

    // ---------------- Entrega ----------------
    public async Task<SolicitudDto> ConfirmarEntregaAsync(Guid actorId, Guid solicitudId, string? fotoEvidenciaUrl = null)
    {
        var s = await CargarComoParticipanteAsync(actorId, solicitudId);
        var esDuenio = s.Publicacion!.PropietarioId == actorId;
        var ahora = Ahora;
        var ambas = s.ConfirmarEntrega(esDuenio, ahora);
        if (!string.IsNullOrWhiteSpace(fotoEvidenciaUrl))
        {
            // Lo último antes de guardar: valida, limpia (sin GPS ni metadatos) y copia la foto al bucket privado del chat
            var foto = fotoEvidenciaUrl.Trim();
            if (_almacen.Habilitado) foto = await _almacen.ValidarArchivoPropioAsync(foto, actorId, TipoArchivoDto.FotoChat);
            else ValidadorUrls.ExigirHostPermitido(foto, _urls.HostsPermitidosImagenes, "La foto");
            _evidencias.Agregar(new EvidenciaEntrega(s.Id, actorId, foto, ahora));
        }
        var otra = esDuenio ? s.SolicitanteId : s.Publicacion.PropietarioId;
        if (ambas)
        {
            await CompletarAsync(s, ahora);
        }
        else
        {
            await _uow.GuardarCambiosAsync();
            await NotificarAsync(otra, TiposNotificacion.EntregaConfirmada,
                $"La otra parte confirmó la entrega de \"{s.Publicacion.Titulo}\". Confírmala tú también para que los dos sumen Eco-Puntos o, si no se concretó, márcalo así (si no haces nada, se cerrará en {Limites.DiasCierreConUnaConfirmacion} días sin puntos para nadie).", s.Id);
        }
        return await UnaAsync(actorId, s);
    }

    public async Task<IReadOnlyList<EvidenciaEntregaDto>> EvidenciasAsync(Guid actorId, Guid solicitudId)
    {
        var s = await CargarComoParticipanteAsync(actorId, solicitudId);
        return await FirmarEvidenciasAsync(s.Id, actorId);
    }

    public async Task<IReadOnlyList<EvidenciaEntregaDto>> EvidenciasAdminAsync(Guid actorId, Guid solicitudId)
    {
        var actor = await _usuarios.ObtenerPorIdAsync(actorId) ?? throw new AutenticacionException("Sesión no válida.");
        if (actor.Rol < RolUsuarioEnum.Administrador) throw new AccesoDenegadoException();
        if (await _solicitudes.ObtenerPorIdAsync(solicitudId) is null) throw new NoEncontradoException("Solicitud no encontrada.");
        _auditoria.Agregar(new AuditoriaEvento(actorId, "EVIDENCIA_ENTREGA_CONSULTADA", "Solicitud", solicitudId, null, Ahora));
        await _uow.GuardarCambiosAsync();
        return await FirmarEvidenciasAsync(solicitudId, actorId);
    }

    private async Task<IReadOnlyList<EvidenciaEntregaDto>> FirmarEvidenciasAsync(Guid solicitudId, Guid actorId)
    {
        var lista = await _evidencias.DeSolicitudAsync(solicitudId);
        if (lista.Count == 0) return [];
        var firmadas = await _almacen.UrlsLecturaChatAsync(lista.Select(e => e.FotoUrl).ToList());
        return lista.Where(e => firmadas.ContainsKey(e.FotoUrl))
            .Select(e => new EvidenciaEntregaDto(e.Id, firmadas[e.FotoUrl], e.UsuarioId == actorId, e.FechaUtc)).ToList();
    }

    public async Task<SolicitudDto> MarcarNoConcretadaAsync(Guid actorId, Guid solicitudId, string motivo)
    {
        var s = await CargarComoParticipanteAsync(actorId, solicitudId);
        var esDuenio = s.Publicacion!.PropietarioId == actorId;
        // Solo quien YA confirmó la entrega no puede desdecirse. La otra parte sí puede indicar que no se concretó: si no,
        // una sola persona podía confirmar y dejar que el intercambio se completara solo (con puntos y reputación para ambos).
        if ((esDuenio ? s.ConfirmadaPorDuenioUtc : s.ConfirmadaPorSolicitanteUtc) is not null)
            throw new ReglaDeNegocioException("Ya confirmaste la entrega. Si hay un problema, repórtalo con una denuncia.");
        var otraConfirmo = (esDuenio ? s.ConfirmadaPorSolicitanteUtc : s.ConfirmadaPorDuenioUtc) is not null;
        s.MarcarNoConcretada(motivo, Ahora);
        var avisos = await LiberarPublicacionesAsync(s);
        var otra = esDuenio ? s.SolicitanteId : s.Publicacion.PropietarioId;
        await _uow.GuardarCambiosAsync();
        if (otraConfirmo) _log.LogInformation("Intercambio {SolicitudId} disputado: una parte confirmó y la otra no", s.Id);
        await NotificarAsync(otra, TiposNotificacion.IntercambioNoConcretado, otraConfirmo
            ? $"La otra parte indicó que el intercambio de \"{s.Publicacion.Titulo}\" no se concretó. Si no es así, repórtalo con una denuncia."
            : $"El intercambio de \"{s.Publicacion.Titulo}\" se marcó como no concretado.", s.Id);
        await avisos.EnviarAsync(_notificador);
        return await UnaAsync(actorId, s);
    }

    /// <summary>
    /// El intercambio aceptado no ocurrió: la publicación (y el objeto ofrecido, si era un trueke con objeto) vuelve al
    /// catálogo. Devuelve los avisos para las listas de espera, que se envían DESPUÉS de guardar.
    /// </summary>
    private async Task<AvisosDiferidos> LiberarPublicacionesAsync(Solicitud noConcretada)
    {
        var avisos = new AvisosDiferidos();
        await SoltarReservaAsync(noConcretada, avisos);
        avisos.Agregar(await LiberarOfrecidasAsync(noConcretada));
        return avisos;
    }

    /// <summary>
    /// Suelta lo que la venta aceptada tenía reservado: un objeto único vuelve a estar disponible; con existencias, sus unidades
    /// vuelven a estar libres. A la lista de espera solo se le avisa si la publicación regresó al catálogo (no si ya estaba en él).
    /// </summary>
    private async Task SoltarReservaAsync(Solicitud s, AvisosDiferidos avisos)
    {
        var pub = s.Publicacion!;
        var estabaAgotada = pub.Estado == EstadoPublicacionEnum.Agotada;
        pub.SoltarReserva(s.Cantidad);
        if (!pub.TieneExistencias || estabaAgotada) await AgregarAvisosListaDeEsperaAsync(pub, avisos);
    }

    private async Task AgregarAvisosListaDeEsperaAsync(Publicacion pub, AvisosDiferidos avisos)
    {
        var enEspera = await _solicitudes.ListarEnCursoPorPublicacionAsync(pub.Id, incluirAceptada: false);
        foreach (var s in enEspera)
            avisos.Agregar(s.SolicitanteId, TiposNotificacion.SolicitudDisponibleDeNuevo,
                $"\"{pub.Titulo}\" vuelve a estar disponible y tu solicitud sigue en pie: el dueño ahora puede elegirte.", s.Id);
        if (enEspera.Count > 0)
            avisos.Agregar(pub.PropietarioId, TiposNotificacion.SolicitudNueva,
                $"\"{pub.Titulo}\" volvió al catálogo. Tienes {enEspera.Count} {(enEspera.Count == 1 ? "persona" : "personas")} en lista de espera: puedes elegir a otra.", pub.Id);
    }

    /// <summary>
    /// Completa el intercambio: aquí (y solo aquí) se otorgan Eco-Puntos y reputación, con el tope anti-farmeo, y se registra el
    /// impacto. Si se cerró solo porque una parte no confirmó (<paramref name="ambasConfirmaron"/> = false), los objetos
    /// cambiaron de manos pero no suman puntos, reputación ni impacto: solo cuenta lo que confirman las dos partes.
    /// </summary>
    private async Task CompletarAsync(Solicitud s, DateTime ahora, bool ambasConfirmaron = true)
    {
        var pub = s.Publicacion!;
        var oferente = pub.Propietario ?? await _usuarios.ObtenerPorIdAsync(pub.PropietarioId) ?? throw new NoEncontradoException("Usuario no encontrado.");
        var receptor = s.Solicitante ?? await _usuarios.ObtenerPorIdAsync(s.SolicitanteId) ?? throw new NoEncontradoException("Usuario no encontrado.");

        // Anti-farmeo 1: máximo N transacciones con puntos por persona en una ventana de 24 h.
        var desde = ahora.AddHours(-24);
        var puntosOferente = await _transacciones.ContarDesdeAsync(oferente.Id, desde) < PoliticaEcoPuntos.MaxTransaccionesConPuntosPorDia;
        var puntosReceptor = await _transacciones.ContarDesdeAsync(receptor.Id, desde) < PoliticaEcoPuntos.MaxTransaccionesConPuntosPorDia;

        // Anti-farmeo 2: la misma pareja solo suma puntos y reputación una vez por ventana. Con dos cuentas propias
        // (o con un amigo) no se puede "fabricar" saldo para descuentos ni una reputación falsa para estafar.
        var parejaRepetida = await _transacciones.ExisteConPuntosEntreDesdeAsync(oferente.Id, receptor.Id,
            ahora.AddDays(-PoliticaEcoPuntos.DiasEntreTransaccionesConPuntosMismaPareja));
        if (parejaRepetida || !ambasConfirmaron)
        {
            puntosOferente = false;
            puntosReceptor = false;
        }

        // Estado de cada persona antes de sumar puntos, para avisar a quien suba de nivel (quien invitó se agrega al recompensarlo).
        var avisosPuntos = new AvisosEcoPuntos();
        avisosPuntos.Observar(oferente);
        avisosPuntos.Observar(receptor);
        s.Completar(ahora);
        // Con existencias la publicación sigue: solo las unidades pasan a vendidas (si las dos partes confirmaron) o se descartan.
        if (pub.TieneExistencias)
        {
            if (ambasConfirmaron) pub.VenderUnidades(s.Cantidad);
            else pub.DescartarUnidadesApartadas(s.Cantidad);
        }
        else pub.ConfirmarIntercambio();
        // Trueke con objetos: los ofrecidos también cambiaron de manos (es un solo intercambio: los puntos se suman una vez).
        var ofrecidas = Ofrecidas(s);
        foreach (var o in ofrecidas.Where(o => o.Estado == EstadoPublicacionEnum.EnNegociacion)) o.ConfirmarIntercambio();
        // Cuenta el modo en que se cerró: una venta que terminó en trueke suma como trueke.
        // Una compra de mercancía nueva no es reutilización: da 1 Eco-Punto y no cuenta para "Segunda mano" (ni suma impacto).
        var ventaMercancia = s.Modo == ModoTransaccion.Compra && pub.EsMercanciaNueva;
        oferente.RegistrarTransaccionCompletada(s.Modo, puntosOferente, s.Id, pub.Titulo, ventaMercancia);
        receptor.RegistrarTransaccionCompletada(s.Modo, puntosReceptor, s.Id, pub.Titulo, ventaMercancia);
        // Primera publicación: si una publicación propia cambió de manos (con puntos) antes de cumplir 24 h activa.
        if (puntosOferente) oferente.RecibirBonoPrimeraPublicacion(pub.Id, pub.Titulo);
        if (puntosReceptor && ofrecidas.Count > 0) receptor.RecibirBonoPrimeraPublicacion(ofrecidas[0].Id, ofrecidas[0].Titulo);
        var invitaciones = new List<(Guid Invitado, Guid? Invitador)>();
        foreach (var (invitado, otro, conPuntos) in new[] { (oferente, receptor, puntosOferente), (receptor, oferente, puntosReceptor) })
            if (await RecompensarInvitacionAsync(invitado, otro, conPuntos, s.Id, ahora, avisosPuntos) is { } recompensa)
                invitaciones.Add(recompensa);
        var transaccion = new Transaccion(pub.Id, s.Id, oferente.Id, receptor.Id, s.Modo, puntosOferente, puntosReceptor, ahora, ventaMercancia, s.Cantidad);
        _transacciones.Agregar(transaccion);
        if (ambasConfirmaron)
        {
            var factores = (await _impacto.ListarFactoresAsync()).ToDictionary(f => f.Material);
            foreach (var registro in ImpactoAmbiental.Registros(transaccion, pub, ofrecidas, factores)) _impacto.Agregar(registro);
            // Donación para una necesidad: si la recibió la propia fundación, suma a lo recibido (y se cubre al llegar a la cantidad).
            if (s.Modo == ModoTransaccion.Donacion && pub.NecesidadFundacionId is { } necesidadId
                && await _fundaciones.NecesidadParaActualizarAsync(necesidadId) is var (necesidad, fundacion)
                && fundacion.UsuarioId == receptor.Id && !necesidad.EstaCubierta)
                necesidad.RegistrarRecibido(ahora);
        }
        // Los objetos ya se entregaron: sus listas de espera se cierran (en el mismo guardado, todo o nada).
        var avisos = new AvisosDiferidos();
        // Una publicación con existencias sigue en pie: sus solicitudes pendientes no se rechazan.
        IEnumerable<Publicacion> entregadas = pub.TieneExistencias ? ofrecidas : ofrecidas.Prepend(pub);
        foreach (var entregada in entregadas)
        {
            foreach (var otra in await _solicitudes.ListarEnCursoPorPublicacionAsync(entregada.Id, incluirAceptada: false))
            {
                otra.Rechazar("El objeto ya se entregó a otra persona.");
                avisos.Agregar(otra.SolicitanteId, TiposNotificacion.SolicitudRechazada,
                    $"\"{entregada.Titulo}\" ya se entregó a otra persona. ¡Gracias por tu interés! Hay más publicaciones esperándote.", otra.Id);
            }
        }

        // Un solo SaveChanges = todo o nada. Con RowVersion, dos confirmaciones simultáneas no duplican puntos (la segunda recibe 409).
        await _uow.GuardarCambiosAsync();
        await avisos.EnviarAsync(_notificador);
        _log.LogInformation("Transacción completada {SolicitudId} modo {Modo}", s.Id, s.Modo);
        foreach (var id in new[] { oferente.Id, receptor.Id })
            await NotificarAsync(id, ambasConfirmaron ? TiposNotificacion.IntercambioCompletado : TiposNotificacion.IntercambioCerradoSinConfirmar,
                !ambasConfirmaron
                ? $"El intercambio de \"{pub.Titulo}\" se cerró porque solo una parte confirmó la entrega en {Limites.DiasCierreConUnaConfirmacion} días. Sin la confirmación de los dos no suma Eco-Puntos ni impacto."
                : parejaRepetida
                ? $"¡Intercambio de \"{pub.Titulo}\" completado! Como ya intercambiaron hace poco, este no suma Eco-Puntos (se suman una vez cada {PoliticaEcoPuntos.DiasEntreTransaccionesConPuntosMismaPareja} días por pareja)."
                : $"¡Intercambio de \"{pub.Titulo}\" completado! Ya puedes calificar a la otra persona.", s.Id);
        foreach (var (invitado, invitador) in invitaciones)
        {
            await NotificarAsync(invitado, TiposNotificacion.InvitacionRecompensada,
                $"¡Completaste tu primer intercambio! Ganaste {PoliticaEcoPuntos.PuntosInvitacion} Eco-Puntos por llegar con una invitación.", s.Id);
            if (invitador is { } id)
                await _notificador.NotificarAsync(id, TiposNotificacion.InvitacionRecompensada,
                    $"Una persona que invitaste completó su primer intercambio: ganaste {PoliticaEcoPuntos.PuntosInvitacion} Eco-Puntos.");
        }
        await avisosPuntos.EnviarAsync(_notificador);
    }

    /// <summary>
    /// Invita y ganan los dos: el primer intercambio VÁLIDO de la persona invitada da puntos a ambos. No cuenta un intercambio con
    /// quien la invitó ni uno que el anti-farmeo dejó sin puntos (se espera al siguiente). Quien invita gana como máximo
    /// N invitaciones por ciclo; pasado el tope, la persona invitada recibe lo suyo igual.
    /// </summary>
    /// <returns>A quién avisar, o null si este intercambio no cierra la invitación.</returns>
    private async Task<(Guid Invitado, Guid? Invitador)?> RecompensarInvitacionAsync(Usuario invitado, Usuario otro, bool conPuntos, Guid solicitudId,
        DateTime ahora, AvisosEcoPuntos avisosPuntos)
    {
        if (!invitado.EsperaRecompensaInvitacion || !conPuntos || otro.Id == invitado.InvitadoPorId) return null;
        var invitador = await _usuarios.ObtenerPorIdAsync(invitado.InvitadoPorId!.Value);
        var invitadorGana = invitador is { EstaEliminado: false }
            && await _usuarios.ContarInvitacionesRecompensadasAsync(invitador.Id, ahora.AddDays(-PoliticaEcoPuntos.DiasCicloInvitaciones))
                < PoliticaEcoPuntos.MaxInvitacionesRecompensadasPorCiclo;
        invitado.RecibirRecompensaInvitacion(ahora, solicitudId);
        if (!invitadorGana) return (invitado.Id, null);
        avisosPuntos.Observar(invitador!);
        invitador!.AcreditarEcoPuntos(PoliticaEcoPuntos.PuntosInvitacion, ConceptoEcoPuntos.Invitacion, null,
            "Una persona que invitaste completó su primer intercambio");
        return (invitado.Id, invitador.Id);
    }

    public async Task<IReadOnlyList<Guid>> ListarParaCierreAutomaticoAsync(int maximo)
    {
        var ahora = Ahora;
        return await _solicitudes.ListarParaCierreAutomaticoAsync(ahora.AddDays(-Limites.DiasCierreConUnaConfirmacion),
            ahora.AddDays(-Limites.DiasCierreSinConfirmacion), maximo);
    }

    public async Task CerrarAutomaticamenteAsync(Guid solicitudId)
    {
        var s = await _solicitudes.ObtenerPorIdAsync(solicitudId);
        if (s is null || s.Estado != EstadoSolicitud.Aceptada || s.FechaAceptacionUtc is null) return;
        var ahora = Ahora;
        var algunaConfirmacion = s.ConfirmadaPorDuenioUtc is not null || s.ConfirmadaPorSolicitanteUtc is not null;
        if (algunaConfirmacion && s.FechaAceptacionUtc < ahora.AddDays(-Limites.DiasCierreConUnaConfirmacion))
        {
            await CompletarAsync(s, ahora, ambasConfirmaron: false);
        }
        else if (!algunaConfirmacion && s.FechaAceptacionUtc < ahora.AddDays(-Limites.DiasCierreSinConfirmacion))
        {
            s.MarcarNoConcretada($"Nadie confirmó la entrega en {Limites.DiasCierreSinConfirmacion} días.", ahora);
            var avisos = await LiberarPublicacionesAsync(s);
            await _uow.GuardarCambiosAsync();
            foreach (var id in new[] { s.SolicitanteId, s.Publicacion!.PropietarioId })
                await NotificarAsync(id, TiposNotificacion.IntercambioNoConcretado,
                    $"El intercambio de \"{s.Publicacion.Titulo}\" se cerró sin confirmación de entrega.", s.Id);
            await avisos.EnviarAsync(_notificador);
        }
    }

    public async Task<IReadOnlyList<Guid>> ListarParaRecordatorioAsync(int maximo)
    {
        var ahora = Ahora;
        var antes = Limites.AnticipacionRecordatorioCierre;
        return await _solicitudes.ListarParaRecordatorioAsync(ahora.AddDays(-Limites.DiasRecordatorioEntrega),
            ahora.AddDays(-Limites.DiasCierreConUnaConfirmacion).Add(antes), ahora.AddDays(-Limites.DiasCierreSinConfirmacion).Add(antes), maximo);
    }

    public async Task RecordarEntregaAsync(Guid solicitudId)
    {
        var s = await _solicitudes.ObtenerPorIdAsync(solicitudId);
        if (s is null || s.Estado != EstadoSolicitud.Aceptada || s.FechaAceptacionUtc is not { } aceptada) return;
        var pendientes = new[] { (s.Publicacion!.PropietarioId, s.ConfirmadaPorDuenioUtc), (s.SolicitanteId, s.ConfirmadaPorSolicitanteUtc) }
            .Where(p => p.Item2 is null).Select(p => p.Item1).ToList();
        if (pendientes.Count == 0) return;
        var ahora = Ahora;
        var titulo = s.Publicacion.Titulo;
        var unaConfirmo = pendientes.Count == 1;
        var cierre = aceptada.AddDays(unaConfirmo ? Limites.DiasCierreConUnaConfirmacion : Limites.DiasCierreSinConfirmacion);
        string mensaje;
        if (s.RecordatorioCierreUtc is null && cierre - ahora <= Limites.AnticipacionRecordatorioCierre)
        {
            s.MarcarRecordatorioCierre(ahora);
            mensaje = unaConfirmo
                ? $"Mañana se cierra el intercambio de \"{titulo}\": la otra parte ya confirmó la entrega. Confírmala hoy para que los dos sumen Eco-Puntos o, si no se concretó, márcalo en Mis intercambios."
                : $"Mañana se cierra como no concretado el intercambio de \"{titulo}\" porque nadie confirmó la entrega. Si ya se hizo, confírmala hoy.";
        }
        else if (s.RecordatorioEntregaUtc is null && aceptada <= ahora.AddDays(-Limites.DiasRecordatorioEntrega))
        {
            s.MarcarRecordatorioEntrega(ahora);
            mensaje = $"¿Ya se hizo la entrega de \"{titulo}\"? Confírmala en Mis intercambios para cerrar el intercambio y sumar Eco-Puntos. Si no se concretó, también puedes indicarlo.";
        }
        else return;
        // Guardar antes de avisar: con RowVersion, dos procesos a la vez no envían el mismo recordatorio dos veces.
        await _uow.GuardarCambiosAsync();
        foreach (var id in pendientes) await NotificarAsync(id, TiposNotificacion.EntregaPendiente, mensaje, s.Id);
    }

    // ---------------- Calificaciones ----------------
    private static bool PuedeCalificar(Solicitud s, DateTime ahora)
        => s.Estado == EstadoSolicitud.Completada && s.FechaCierreUtc > ahora.AddDays(-Calificacion.DiasParaCalificar);

    public async Task<CalificacionDto> CalificarAsync(Guid actorId, Guid solicitudId, CalificarRequest r)
    {
        var s = await CargarComoParticipanteAsync(actorId, solicitudId);
        var ahora = Ahora;
        if (s.Estado != EstadoSolicitud.Completada) throw new ReglaDeNegocioException("Solo se califica un intercambio completado.");
        if (!PuedeCalificar(s, ahora)) throw new ReglaDeNegocioException($"El plazo para calificar ({Calificacion.DiasParaCalificar} días) ya venció.");
        if (await _calificaciones.ExisteAsync(s.Id, actorId)) throw new ConflictoDeConcurrenciaException("Ya calificaste este intercambio.");

        var autor = await _usuarios.ObtenerPorIdAsync(actorId) ?? throw new AutenticacionException("Sesión no válida.");
        var calificadoId = s.Publicacion!.PropietarioId == actorId ? s.SolicitanteId : s.Publicacion.PropietarioId;
        var calificado = await _usuarios.ObtenerPorIdAsync(calificadoId) ?? throw new NoEncontradoException("Usuario no encontrado.");

        // Solo la primera calificación a la misma persona en la ventana suma al promedio (anti-inflado de reputación).
        var cuenta = !await _calificaciones.ExisteContadaEntreDesdeAsync(actorId, calificadoId,
            ahora.AddDays(-PoliticaEcoPuntos.DiasEntreCalificacionesMismaPareja));
        var c = new Calificacion(s.Id, actorId, calificadoId, r.Estrellas, r.Comentario, ahora, cuenta);
        _calificaciones.Agregar(c);
        if (cuenta) calificado.RegistrarCalificacion(r.Estrellas);
        var avisosPuntos = new AvisosEcoPuntos();
        var puntos = await PuntosPorCalificacionAsync(calificado, cuenta, r.Estrellas, s.Id, ahora);
        if (puntos > 0)
        {
            avisosPuntos.Observar(calificado);
            calificado.AcreditarEcoPuntos(puntos, ConceptoEcoPuntos.CalificacionRecibida, s.Id, s.Publicacion.Titulo);
        }
        // Índice único (solicitud, autor) y RowVersion de quien recibe: un doble envío simultáneo → 409 y los puntos se suman una vez.
        await _uow.GuardarCambiosAsync();
        await NotificarAsync(calificadoId, TiposNotificacion.CalificacionRecibida, puntos > 0
            ? $"Recibiste una calificación de {r.Estrellas} estrellas y ganaste {puntos} Eco-Puntos."
            : $"Recibiste una calificación de {r.Estrellas} estrella(s).", s.Id);
        await avisosPuntos.EnviarAsync(_notificador);
        return new CalificacionDto(c.Id, Mapeos.APerfilPublico(autor, ahora), c.Estrellas, c.Comentario, c.FechaUtc);
    }

    /// <summary>
    /// Eco-Puntos por una calificación de 4★ o 5★ (la llamada viene de un intercambio completado). Anti-farmeo: solo si la
    /// calificación cuenta (una por pareja en la ventana), con tope diario y una sola vez por intercambio.
    /// </summary>
    private async Task<int> PuntosPorCalificacionAsync(Usuario calificado, bool cuenta, int estrellas, Guid solicitudId, DateTime ahora)
    {
        var puntos = PoliticaEcoPuntos.PuntosPorCalificacion(estrellas);
        if (puntos == 0 || !cuenta || calificado.EstaEliminado || calificado.SuspensionVigente(ahora)) return 0;
        if (await _movimientos.ContarGanadosDesdeAsync(calificado.Id, ConceptoEcoPuntos.CalificacionRecibida, ahora.AddHours(-24))
            >= PoliticaEcoPuntos.MaxTransaccionesConPuntosPorDia) return 0;
        return await _movimientos.SumarAsync(calificado.Id, ConceptoEcoPuntos.CalificacionRecibida, solicitudId) > 0 ? 0 : puntos;
    }

    public async Task<PaginaDto<CalificacionDto>> ListarCalificacionesAsync(Guid usuarioId, int pagina, int tamano)
    {
        var u = await _usuarios.ObtenerPorIdAsync(usuarioId);
        var ahora = Ahora;
        if (u is null || u.EstaEliminado || u.SuspensionVigente(ahora)) throw new NoEncontradoException("Usuario no encontrado.");
        var (items, total) = await _calificaciones.ListarRecibidasAsync(usuarioId, pagina, tamano);
        var dtos = items.Select(c => new CalificacionDto(c.Id, Mapeos.APerfilPublico(c.Autor!, ahora), c.Estrellas,
            c.ComentarioOculto ? null : c.Comentario, c.FechaUtc)).ToList();
        return new PaginaDto<CalificacionDto>(dtos, total, Math.Max(pagina, 1), Math.Clamp(tamano, 1, 50));
    }

    private static SolicitudDto ADto(Solicitud s, Publicacion pub, Usuario solicitante, Guid actorId, Guid? conversacionId, bool puedoCalificar,
        DateTime ahora, IReadOnlyList<Publicacion> ofrecidas, int evidencias)
    {
        var resumenes = ofrecidas.Select(o => new PublicacionResumenDto(o.Id, o.Titulo,
            o.Imagenes.OrderBy(i => i.Orden).Select(i => i.Url).FirstOrDefault(), o.Condicion.ToString(), o.Estado.ToString(), o.EsMercanciaNueva)).ToList();
        var soyDuenio = pub.PropietarioId == actorId;
        DateTime? cierre = null;
        if (s.Estado == EstadoSolicitud.Aceptada && s.FechaAceptacionUtc is { } aceptada)
            cierre = aceptada.AddDays(s.ConfirmadaPorDuenioUtc is not null || s.ConfirmadaPorSolicitanteUtc is not null
                ? Limites.DiasCierreConUnaConfirmacion : Limites.DiasCierreSinConfirmacion);
        return new(s.Id, pub.Id, pub.Titulo, s.Modo.ToString(), Mapeos.APerfilPublico(pub.Propietario!, ahora),
            Mapeos.APerfilPublico(solicitante, ahora), soyDuenio, s.FechaSolicitud, s.Mensaje, s.Estado.ToString(),
            s.MotivoRechazo, conversacionId, s.FechaAceptacionUtc, s.ConfirmadaPorDuenioUtc is not null, s.ConfirmadaPorSolicitanteUtc is not null,
            s.FechaCierreUtc, cierre, puedoCalificar,
            EnEspera: s.Estado == EstadoSolicitud.Pendiente && pub.Estado is EstadoPublicacionEnum.EnNegociacion or EstadoPublicacionEnum.Agotada, resumenes,
            pub.Modo == ModoTransaccion.Compra ? pub.PrecioReferenciaCop : null, s.PrecioPropuestoCop,
            MeTocaResponder: s.Estado == EstadoSolicitud.Pendiente && s.TurnoDuenio == soyDuenio, s.Contraofertas,
            Math.Max(0, Solicitud.MaxContraofertas - s.Contraofertas), pub.Modo == ModoTransaccion.Compra && pub.AceptaTrueke, evidencias,
            s.ComplementoCop, s.ComplementoLoPagaSolicitante, s.Cantidad, pub.TieneExistencias,
            s.TieneAjusteEnCurso, s.AjusteCantidad, s.AjustePrecioCop, s.TieneAjusteEnCurso && s.AjustePropuestoPorDuenio == soyDuenio,
            Math.Max(0, Solicitud.MaxAjustes - s.Ajustes), pub.EsMercanciaNueva);
    }
}
