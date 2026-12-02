using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Negocio.Comun;
using TruekeBogotaSolidario.Negocio.Dtos;

namespace TruekeBogotaSolidario.Negocio.Servicios;

internal static class Mapeos
{
    /// <summary>"María Fernanda Pérez Gómez" → "María F." (nunca se expone el nombre completo públicamente).</summary>
    public static string NombrePublico(string nombreCompleto)
    {
        var partes = nombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return partes.Length switch
        {
            0 => "Usuario",
            1 => partes[0],
            _ => $"{partes[0]} {char.ToUpperInvariant(partes[1][0])}."
        };
    }

    public static string TipoCuentaEfectivo(Usuario u, DateTime ahora) => u.PlanEfectivo(ahora).ToString();

    /// <summary>El nombre comercial solo se muestra mientras el plan Empresa esté vigente.</summary>
    private static string? NombreComercialVisible(Usuario u, DateTime ahora) => u.EmpresaVigente(ahora) ? u.NombreComercial : null;

    /// <summary>Sello "Empresa con NIT registrado": plan Empresa vigente con NIT guardado (el número no viaja).</summary>
    private static bool NitRegistrado(Usuario u, DateTime ahora) => u.EmpresaVigente(ahora) && !string.IsNullOrEmpty(u.Nit);

    public static PerfilPublicoDto APerfilPublico(Usuario u, DateTime ahora)
        => new(u.Id, NombrePublico(u.NombreCompleto), u.Localidad, u.Reputacion, u.EsVerificado, TipoCuentaEfectivo(u, ahora),
            u.CalificacionPromedio, u.CalificacionesTotal, Divipola.NombreCompleto(u.MunicipioCodigo), NombreComercialVisible(u, ahora),
            FotoVisible(u), NitRegistrado(u, ahora), NivelVisible(u), FundacionVisible(u), u.NegocioVerificado(ahora));

    /// <summary>A los demás solo se muestra el nombre del nivel (nunca el saldo ni los puntos); cuentas eliminadas o suspendidas quedan en Semilla.</summary>
    private static string NivelVisible(Usuario u)
        => (u.EstaEliminado || u.EstaSuspendido ? NivelEcoPuntos.Semilla : u.Nivel).ToString();

    /// <summary>Nivel propio con su progreso hacia el siguiente.</summary>
    public static NivelEcoPuntosDto ANivelDto(Usuario u)
    {
        var puntos = u.PuntosParticipacion;
        var nivel = PoliticaEcoPuntos.NivelPara(puntos);
        var minimo = PoliticaEcoPuntos.Niveles.First(n => n.Nivel == nivel).PuntosMinimos;
        var siguiente = PoliticaEcoPuntos.PuntosSiguienteNivel(puntos);
        var progreso = siguiente is { } s ? (int)Math.Floor(100m * (puntos - minimo) / (s - minimo)) : 100;
        return new NivelEcoPuntosDto(nivel.ToString(), puntos, minimo,
            siguiente is { } sig ? PoliticaEcoPuntos.NivelPara(sig).ToString() : null, siguiente, Math.Clamp(progreso, 0, 100));
    }

    /// <summary>Insignia "Fundación verificada" (razón social): nunca en cuentas eliminadas o suspendidas.</summary>
    public static string? FundacionVisible(Usuario u) => u.EstaEliminado || u.EstaSuspendido ? null : u.NombreFundacion;

    /// <summary>
    /// Día en que se registró (fecha de Colombia, UTC-5), sin la hora exacta: se envía a las 12:00 UTC para que el día
    /// no cambie al mostrarlo en cualquier zona horaria del continente.
    /// </summary>
    public static DateTime DiaDeRegistro(Usuario u)
    {
        var bogota = u.FechaRegistro.AddHours(-5);
        return new DateTime(bogota.Year, bogota.Month, bogota.Day, 12, 0, 0, DateTimeKind.Utc);
    }

    /// <summary>Lo que ven los demás: nunca una foto en revisión o rechazada. Cuentas eliminadas o suspendidas no muestran foto.</summary>
    public static string? FotoVisible(Usuario u) => u.EstaEliminado || u.EstaSuspendido ? null : u.FotoPublicaUrl;

    public static PerfilUsuarioDto APerfilUsuario(Usuario u, int publicacionesActivas, SenalesConfianzaDto confianza, DateTime ahora)
        => new(u.Id, NombrePublico(u.NombreCompleto), u.Localidad, u.Reputacion, u.EsVerificado, TipoCuentaEfectivo(u, ahora),
            DiaDeRegistro(u),
            u.TotalTruekesCompletados, u.TotalComprasRealizadas, u.TotalDonacionesRealizadas,
            u.CalificacionPromedio, u.CalificacionesTotal, publicacionesActivas, Divipola.NombreCompleto(u.MunicipioCodigo),
            NombreComercialVisible(u, ahora), FotoVisible(u), confianza, NitRegistrado(u, ahora),
            NitRegistrado(u, ahora) && u.MostrarNit ? u.Nit : null, Nivel: NivelVisible(u), NombreFundacion: FundacionVisible(u),
            NegocioVerificado: u.NegocioVerificado(ahora));

    public static UsuarioDto AUsuarioDto(Usuario u, DateTime ahora)
    {
        var planVigente = u.PlanPagoVigente(ahora);
        return new UsuarioDto(u.Id, u.NombreCompleto, u.Localidad, u.Correo, u.Rol.ToString(), TipoCuentaEfectivo(u, ahora),
            planVigente ? u.FechaVencimientoSuscripcion : null, u.EsVerificado, u.EstadoVerificacion.ToString(),
            u.SaldoEcoPuntos, u.Reputacion, u.TotalTruekesCompletados, u.TotalComprasRealizadas, u.TotalDonacionesRealizadas,
            u.DestacadosGratisDisponibles(ahora),
            u.CorreoVerificado, u.TieneClave, u.GoogleSub is not null, u.DosFactoresActivo, u.CodigosRecuperacionRestantes,
            u.MunicipioCodigo, Divipola.NombreCompleto(u.MunicipioCodigo), u.NombreComercial, u.Nit, u.TieneDatosFacturacion, u.FotoUrl,
            u.MostrarNit, u.FechaNacimiento, u.NombreRealPendiente, u.PoliticaDatosVersion, u.TerminosVersion, u.MenorDetectado, u.RegistroOferenteCompleto,
            u.LocalidadPendiente, u.EstadoFoto.ToString(), u.MotivoRechazoFoto,
            u.EstadoFoto == EstadoFotoPerfil.Rechazada ? u.PlazoCambioFotoUtc : null, u.TieneFotoValida(ahora),
            u.DescripcionNegocio, u.HorarioNegocio, u.NegocioVerificado(ahora), u.NovedadesPendiente);
    }

    public static CategoriaDto ACategoriaDto(Categoria c) => new(c.Id, c.NombreCategoria, c.Descripcion);

    /// <summary>
    /// Coordenadas exactas solo para dueño, moderadores y el solicitante con solicitud aceptada; al resto ~1 km de imprecisión.
    /// <paramref name="vistas"/> (rendimiento) y el próximo impulso solo se envían al dueño.
    /// </summary>
    public static PublicacionDto APublicacionDto(Publicacion p, Guid? actorId, bool veExacto, bool veModeracion, DateTime ahora,
        bool esFavorita = false, int? vistas = null, int interesados = 0, bool yaSolicite = false)
    {
        var esMia = actorId.HasValue && p.PropietarioId == actorId.Value;
        double? lat = p.Latitud, lon = p.Longitud;
        var aproximadas = false;
        if (lat.HasValue && lon.HasValue && !veExacto)
        {
            lat = Geo.Aproximar(lat.Value);
            lon = Geo.Aproximar(lon.Value);
            aproximadas = true;
        }
        var vigente = p.EstaDestacadaVigente(ahora);
        var verMotivo = esMia || veModeracion;
        return new PublicacionDto(p.Id, p.Titulo, p.Descripcion, ACategoriaDto(p.Categoria!), p.Modo.ToString(), p.PrecioReferenciaCop,
            p.Localidad, lat, lon, aproximadas, p.Imagenes.OrderBy(i => i.Orden).Select(i => i.Url).ToList(), p.Estado.ToString(),
            p.FechaPublicacion, p.FechaEdicion, vigente,
            vigente ? p.DestacadaHasta : null, APerfilPublico(p.Propietario!, ahora), esMia, esFavorita, p.EstaOculta && verMotivo,
            verMotivo ? p.MotivoOcultamiento : null,
            p.Condicion.ToString(), p.DetalleCondicion, p.MunicipioCodigo, Divipola.NombreCompleto(p.MunicipioCodigo), p.DepartamentoCodigo,
            esMia ? vistas ?? 0 : null, esMia ? p.ProximoImpulsoPosible : null,
            p.Estado == EstadoPublicacionEnum.Disponible ? interesados : 0, yaSolicite, p.AceptaTrueke,
            verMotivo ? p.EstadoModeracion.ToString() : null, verMotivo ? p.MotivoRechazo : null, p.PesoEstimadoKg, p.Material?.ToString(),
            esMia ? p.CampanaId : null, esMia ? p.DisponibilidadPedidaUtc : null, p.EsMercanciaNueva,
            p.UnidadesDisponibles, p.TieneExistencias ? p.UnidadesVendidas : null, p.TieneExistencias && esMia ? p.UnidadesApartadas : null);
    }

    public static DatosFacturacionDto ADatosFacturacion(Usuario u)
        => new(u.TieneDatosFacturacion, u.FacturacionTipoDocumento?.ToString(), u.FacturacionDocumento, u.FacturacionNombre,
            u.FacturacionCorreo, u.FacturacionDireccion, u.FacturacionMunicipioCodigo,
            u.FacturacionMunicipioCodigo is null ? null : Divipola.NombreCompleto(u.FacturacionMunicipioCodigo));

    public static FacturaDto AFacturaDto(Factura f)
        => new(f.Id, f.Referencia, f.Concepto.ToString(), f.Descripcion, f.FechaUtc, f.TotalCop, f.BaseCop, f.IvaCop, f.IvaPorcentaje,
            f.Estado.ToString(), f.NumeroDian, f.Cufe, f.FechaEmisionUtc, f.CompradorNombre, f.CompradorDocumento, f.ElegidaANombre, f.FechaEleccionUtc);

    public static FacturaAdminDto AFacturaAdminDto(Factura f)
        => new(f.Id, f.Referencia, f.UsuarioId, f.Concepto.ToString(), f.Descripcion, f.FechaUtc, f.TotalCop, f.BaseCop, f.IvaCop,
            f.IvaPorcentaje, f.Estado.ToString(), f.NumeroDian, f.Cufe, f.FechaEmisionUtc, f.CompradorTipoDocumento?.ToString(),
            f.CompradorDocumento, f.CompradorNombre, f.CompradorCorreo, f.CompradorDireccion,
            f.CompradorMunicipioCodigo is null ? null : Divipola.NombreCompleto(f.CompradorMunicipioCodigo), f.RequiereNotaCredito, f.NotaInterna,
            f.ElegidaANombre, f.FechaEleccionUtc, f.ReemplazaAId, f.ReemplazadaPorId, f.CorregidaPorId, f.FechaCorreccionUtc, f.MotivoCorreccion);

    public static PqrDto APqrDto(Pqr p)
        => new(p.Id, p.Radicado, p.Tipo.ToString(), p.Asunto, p.Descripcion, p.PagoReferencia, p.Estado.ToString(), p.FechaUtc,
            p.FechaLimiteUtc, p.Respuesta, p.FechaRespuestaUtc);

    /// <summary>Texto que aparece en la factura para cada concepto.</summary>
    public static string DescripcionConcepto(ConceptoPago c) => c switch
    {
        ConceptoPago.Destacar => $"Publicación destacada por {PoliticaEcoPuntos.DuracionDestacadoDias} días",
        ConceptoPago.Verificar => "Verificación de identidad de la cuenta",
        ConceptoPago.Premium => $"Plan Premium ({PoliticaEcoPuntos.DuracionSuscripcionDias} días)",
        ConceptoPago.Empresa => $"Plan Negocio ({PoliticaEcoPuntos.DuracionSuscripcionDias} días)",
        ConceptoPago.PremiumAnual => $"Plan Premium anual ({PoliticaEcoPuntos.DuracionSuscripcionAnualDias} días)",
        ConceptoPago.EmpresaAnual => $"Plan Negocio anual ({PoliticaEcoPuntos.DuracionSuscripcionAnualDias} días)",
        ConceptoPago.Recarga => "Recarga de Eco-Puntos (crédito de servicios en la plataforma)",
        _ => c.ToString()
    };
}
