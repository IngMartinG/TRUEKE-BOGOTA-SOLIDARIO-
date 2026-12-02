using System.ComponentModel.DataAnnotations;
using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Negocio.Comun;

namespace TruekeBogotaSolidario.Negocio.Dtos;

// Enums propios de la capa de negocio (mismos valores numéricos que Datos). El usuario actuante NUNCA viaja en un request: sale del JWT.
public enum ModoDto { Trueke = 1, Compra = 2, Donacion = 3 }
public enum MaterialDto { Textil = 1, Electronica = 2, Electrodomestico = 3, Madera = 4, Papel = 5, Plastico = 6, Vidrio = 7, Metal = 8, Mixto = 9 }
/// <summary>Periodos del panel de impacto, en hora de Colombia: el mes, el trimestre o el año en curso.</summary>
public enum PeriodoImpactoDto { Todo = 0, Mes = 1, Trimestre = 2, Anio = 3 }
public enum RolDto { Cliente = 1, Administrador = 2, SuperUsuario = 3 }
public enum ConceptoPagoDto { Destacar = 1, Verificar = 2, Premium = 3, Empresa = 4, Recarga = 5, PremiumAnual = 6, EmpresaAnual = 7 }
/// <summary>Estado físico del objeto: Nuevo, ComoNuevo (usado pero impecable), Usado, UsadoConDetalles, Reparado, ParaRepuestos.</summary>
public enum CondicionDto { Nuevo = 1, ComoNuevo = 2, Usado = 3, UsadoConDetalles = 4, Reparado = 5, ParaRepuestos = 6 }
public enum TipoDocumentoFiscalDto { CC = 1, CE = 2, NIT = 3, Pasaporte = 4 }
public enum EstadoFacturaDto { Pendiente = 1, Emitida = 2, Anulada = 3, Reemplazada = 4 }
public enum TipoPqrDto { Peticion = 1, Queja = 2, Reclamo = 3, Sugerencia = 4, Retracto = 5, ReversionPago = 6, Consulta = 7 }
public enum EstadoPqrDto { Abierta = 1, Respondida = 2, EnTramite = 3 }

/// <summary>Formatos DIVIPOLA: departamento = 2 dígitos, municipio = 5 dígitos.</summary>
internal static class FormatosUbicacion
{
    public const string Departamento = "^[0-9]{2}$";
    public const string Municipio = "^[0-9]{5}$";
}

// ---------------- Requests ----------------
public sealed class RegistroRequest
{
    /// <summary>Nombre y apellido: solo letras, espacio, apóstrofo, guion y punto.</summary>
    [Required, StringLength(120, MinimumLength = 3), RegularExpression(FormatosTexto.NombreCompleto, ErrorMessage = FormatosTexto.MensajeNombreCompleto)]
    public string NombreCompleto { get; init; } = "";
    /// <summary>Barrio, localidad o sector: letras, dígitos, espacio y # - . °.</summary>
    [Required, StringLength(60, MinimumLength = 2), RegularExpression(FormatosTexto.Localidad, ErrorMessage = FormatosTexto.MensajeLocalidad)]
    public string Localidad { get; init; } = "";
    /// <summary>Código DIVIPOLA del municipio (GET /ubicaciones/...). Si se omite: Bogotá (11001).</summary>
    [RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }
    [Required, EmailAddress, MaxLength(160)] public string Correo { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 8)] public string Clave { get; init; } = "";
    /// <summary>"yyyy-MM-dd". La plataforma es solo para mayores de 18 años (se valida en el servidor).</summary>
    [Required(ErrorMessage = "Indica tu fecha de nacimiento.")] public DateOnly? FechaNacimiento { get; init; }
    /// <summary>Ley 1581 de 2012: autorización expresa para el tratamiento de datos personales.</summary>
    [Range(typeof(bool), "true", "true", ErrorMessage = "Debes aceptar la política de tratamiento de datos personales.")]
    public bool AceptoPoliticaDatos { get; init; }
    /// <summary>Aceptación de los términos de uso y declaración de ser mayor de 18 años (casilla separada de la autorización de datos).</summary>
    [Range(typeof(bool), "true", "true", ErrorMessage = "Debes aceptar los términos de uso y declarar que eres mayor de 18 años.")]
    public bool AceptoTerminos { get; init; }
    /// <summary>Token de Cloudflare Turnstile. Obligatorio cuando el captcha está habilitado.</summary>
    [MaxLength(2048)] public string? CaptchaToken { get; init; }
    /// <summary>Código de quien invitó (enlace /registro?invita=). Si no existe, la cuenta se crea igual, sin invitación.</summary>
    [RegularExpression(FormatosInvitacion.Codigo, ErrorMessage = "El código de invitación no es válido.")] public string? CodigoInvitacion { get; init; }
}

public static class FormatosPago
{
    /// <summary>"TRK-" seguido de letras y números (la referencia que genera la plataforma).</summary>
    public const string Referencia = "^ *[A-Za-z]{3}-[A-Za-z0-9]{1,96} *$";
}

public static class FormatosInvitacion
{
    public const string Codigo = "^[A-Za-z0-9]{6,12}$";
}

public sealed class GoogleLoginRequest
{
    /// <summary>ID token (JWT) que entrega Google Identity Services en el navegador.</summary>
    [Required, StringLength(4096, MinimumLength = 20)] public string IdToken { get; init; } = "";
    /// <summary>Obligatorio solo si la cuenta es nueva (Ley 1581).</summary>
    public bool AceptoPoliticaDatos { get; init; }
    /// <summary>Obligatorio solo si la cuenta es nueva: términos de uso y declaración de ser mayor de 18 años.</summary>
    public bool AceptoTerminos { get; init; }
    /// <summary>"yyyy-MM-dd". Obligatoria solo si la cuenta es nueva: la plataforma es para mayores de 18 años.</summary>
    public DateOnly? FechaNacimiento { get; init; }
    /// <summary>Solo si la cuenta tiene verificación en dos pasos: 6 dígitos de la app o un código de recuperación.</summary>
    [MaxLength(20)] public string? CodigoDosFactores { get; init; }
    /// <summary>Código de quien invitó: solo cuenta si con este ingreso se crea la cuenta.</summary>
    [RegularExpression(FormatosInvitacion.Codigo, ErrorMessage = "El código de invitación no es válido.")] public string? CodigoInvitacion { get; init; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress, MaxLength(160)] public string Correo { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 1)] public string Clave { get; init; } = "";
    /// <summary>Solo si la cuenta tiene verificación en dos pasos: 6 dígitos de la app o un código de recuperación.</summary>
    [MaxLength(20)] public string? CodigoDosFactores { get; init; }
    /// <summary>Token de Cloudflare Turnstile. Obligatorio cuando el captcha está habilitado.</summary>
    [MaxLength(2048)] public string? CaptchaToken { get; init; }
}

public sealed class CambiarClaveRequest
{
    /// <summary>Obligatoria si la cuenta ya tiene contraseña.</summary>
    [MaxLength(128)] public string? ClaveActual { get; init; }
    /// <summary>Cuentas solo de Google (crean su primera contraseña): ID token de Google recién obtenido.</summary>
    [StringLength(4096)] public string? GoogleIdToken { get; init; }
    [Required, StringLength(128, MinimumLength = 8)] public string ClaveNueva { get; init; } = "";
}

/// <summary>Volver a demostrar identidad: la contraseña, o (cuentas solo de Google) un ID token de Google recién obtenido.</summary>
public sealed class ConfirmarIdentidadRequest
{
    [MaxLength(128)] public string? Clave { get; init; }
    [StringLength(4096)] public string? GoogleIdToken { get; init; }
}

public sealed class TokenRequest
{
    [Required, StringLength(100, MinimumLength = 20)] public string Token { get; init; } = "";
}

public sealed class OlvideClaveRequest
{
    [Required, EmailAddress, MaxLength(160)] public string Correo { get; init; } = "";
    /// <summary>Token de Cloudflare Turnstile. Obligatorio cuando el captcha está habilitado.</summary>
    [MaxLength(2048)] public string? CaptchaToken { get; init; }
}

public sealed class RestablecerClaveRequest
{
    [Required, StringLength(100, MinimumLength = 20)] public string Token { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 8)] public string ClaveNueva { get; init; } = "";
}

/// <summary>Cuentas creadas antes de exigir la mayoría de edad: la registran una sola vez.</summary>
public sealed class FechaNacimientoRequest
{
    /// <summary>"yyyy-MM-dd".</summary>
    [Required(ErrorMessage = "Indica tu fecha de nacimiento.")] public DateOnly? FechaNacimiento { get; init; }
}

/// <summary>Aceptar de nuevo cuando cambian la política de datos o los términos (403 "terminos_desactualizados").</summary>
public sealed class AceptarLegalRequest
{
    [Range(typeof(bool), "true", "true", ErrorMessage = "Debes aceptar la política de tratamiento de datos personales.")]
    public bool AceptoPoliticaDatos { get; init; }
    [Range(typeof(bool), "true", "true", ErrorMessage = "Debes aceptar los términos de uso y declarar que eres mayor de 18 años.")]
    public bool AceptoTerminos { get; init; }
}

public sealed class ActualizarPerfilRequest
{
    [Required, StringLength(120, MinimumLength = 3), RegularExpression(FormatosTexto.NombreCompleto, ErrorMessage = FormatosTexto.MensajeNombreCompleto)]
    public string NombreCompleto { get; init; } = "";
    [Required, StringLength(60, MinimumLength = 2), RegularExpression(FormatosTexto.Localidad, ErrorMessage = FormatosTexto.MensajeLocalidad)]
    public string Localidad { get; init; } = "";
    /// <summary>Si se omite, se conserva el municipio actual.</summary>
    [RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }
}

/// <summary>Perfil de empresa (plan Empresa vigente): se muestra en las publicaciones y en el perfil público.</summary>
public sealed class PerfilEmpresaRequest
{
    [Required, StringLength(120, MinimumLength = 2), RegularExpression(FormatosTexto.NombreComercial, ErrorMessage = FormatosTexto.MensajeNombreComercial)]
    public string NombreComercial { get; init; } = "";
    /// <summary>Con o sin dígito de verificación: "900123456" o "900.123.456-7".</summary>
    [Required, StringLength(20, MinimumLength = 6), RegularExpression(FormatosTexto.Nit, ErrorMessage = FormatosTexto.MensajeNit)]
    public string Nit { get; init; } = "";
    /// <summary>Mostrar el número de NIT en el perfil público (si es persona natural, el NIT es su cédula). Por defecto no.</summary>
    public bool MostrarNit { get; init; }
    /// <summary>Vitrina: qué vende o hace el negocio (opcional).</summary>
    [StringLength(600)] public string? Descripcion { get; init; }
    /// <summary>Vitrina: horario de atención en texto libre, por ejemplo "Lunes a sábado, 9 a. m. a 6 p. m." (opcional).</summary>
    [StringLength(120)] public string? Horario { get; init; }
}

public sealed class DatosFacturacionRequest : IValidatableObject
{
    [EnumDataType(typeof(TipoDocumentoFiscalDto))] public TipoDocumentoFiscalDto TipoDocumento { get; init; } = TipoDocumentoFiscalDto.CC;
    /// <summary>Según el tipo: CC solo dígitos (5 a 10); CE y Pasaporte letras y dígitos (3 a 20); NIT dígitos con DV opcional.</summary>
    [Required, StringLength(20, MinimumLength = 3)] public string Documento { get; init; } = "";
    /// <summary>Nombre de la persona (solo letras) o, si el documento es NIT, razón social; como aparecerá en la factura.</summary>
    [Required, StringLength(150, MinimumLength = 3)] public string Nombre { get; init; } = "";
    [Required, EmailAddress, MaxLength(160)] public string Correo { get; init; } = "";
    /// <summary>Letras, dígitos, espacio y # - . , ° /.</summary>
    [Required(ErrorMessage = "La dirección es obligatoria para la factura."), StringLength(150, MinimumLength = 5),
     RegularExpression(FormatosTexto.Direccion, ErrorMessage = FormatosTexto.MensajeDireccion)]
    public string? Direccion { get; init; }
    [Required(ErrorMessage = "El municipio es obligatorio para la factura."), RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }

    /// <summary>El documento según su tipo (mismas reglas que la factura) y el nombre según sea persona o empresa.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(TipoDocumento)) yield break;
        if (!string.IsNullOrWhiteSpace(Documento))
        {
            string? error = null;
            try { DocumentosFiscales.Normalizar((TipoDocumentoFiscal)(int)TipoDocumento, Documento); }
            catch (ReglaDeNegocioException ex) { error = ex.Message; }
            if (error is not null) yield return new ValidationResult(error, new[] { nameof(Documento) });
        }
        if (string.IsNullOrWhiteSpace(Nombre)) yield break;
        if (TipoDocumento == TipoDocumentoFiscalDto.NIT && !FormatosTexto.EsNombreComercial(Nombre))
            yield return new ValidationResult(FormatosTexto.MensajeRazonSocial, new[] { nameof(Nombre) });
        else if (TipoDocumento != TipoDocumentoFiscalDto.NIT && !FormatosTexto.EsNombrePersona(Nombre))
            yield return new ValidationResult(FormatosTexto.MensajeNombrePersona, new[] { nameof(Nombre) });
    }
}

/// <summary>
/// Registro de oferentes (Ley 1480, art. 53): se pide una sola vez antes de la primera publicación en modo Compra.
/// Mismas reglas de documento y nombre que los datos de facturación.
/// </summary>
public sealed class DatosOferenteRequest : IValidatableObject
{
    [EnumDataType(typeof(TipoDocumentoFiscalDto))] public TipoDocumentoFiscalDto TipoDocumento { get; init; } = TipoDocumentoFiscalDto.CC;
    [Required(ErrorMessage = "Escribe el número de tu documento."), StringLength(20, MinimumLength = 3)] public string Documento { get; init; } = "";
    /// <summary>Nombre de la persona (solo letras) o, si el documento es NIT, razón social.</summary>
    [Required(ErrorMessage = "Escribe tu nombre como aparece en el documento."), StringLength(150, MinimumLength = 3)] public string Nombre { get; init; } = "";
    /// <summary>Dirección física donde recibir notificaciones.</summary>
    [Required(ErrorMessage = "Escribe tu dirección de notificaciones."), StringLength(150, MinimumLength = 5),
     RegularExpression(FormatosTexto.Direccion, ErrorMessage = FormatosTexto.MensajeDireccion)]
    public string Direccion { get; init; } = "";
    [Required(ErrorMessage = "Elige el municipio."), RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")]
    public string MunicipioCodigo { get; init; } = "";
    [Required(ErrorMessage = "Escribe tu teléfono."), StringLength(20, MinimumLength = 10),
     RegularExpression(FormatosTexto.Telefono, ErrorMessage = FormatosTexto.MensajeTelefono)]
    public string Telefono { get; init; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(TipoDocumento)) yield break;
        if (!string.IsNullOrWhiteSpace(Documento))
        {
            string? error = null;
            try { DocumentosFiscales.Normalizar((TipoDocumentoFiscal)(int)TipoDocumento, Documento); }
            catch (ReglaDeNegocioException ex) { error = ex.Message; }
            if (error is not null) yield return new ValidationResult(error, new[] { nameof(Documento) });
        }
        if (string.IsNullOrWhiteSpace(Nombre)) yield break;
        if (TipoDocumento == TipoDocumentoFiscalDto.NIT && !FormatosTexto.EsNombreComercial(Nombre))
            yield return new ValidationResult(FormatosTexto.MensajeRazonSocial, new[] { nameof(Nombre) });
        else if (TipoDocumento != TipoDocumentoFiscalDto.NIT && !FormatosTexto.EsNombrePersona(Nombre))
            yield return new ValidationResult(FormatosTexto.MensajeNombrePersona, new[] { nameof(Nombre) });
    }
}

/// <summary>El registro de oferente descifrado: solo para el titular y para la moderación con una PQRS vinculada.</summary>
public sealed record DatosOferenteDto(string TipoDocumento, string Nombre, string Documento, string Direccion, string MunicipioCodigo,
    string Municipio, string Telefono, DateTime RegistradoUtc);

/// <summary>Quien le vendió al autor de la PQRS en una compra completada (sin datos del registro: se piden aparte y quedan en la auditoría).</summary>
public sealed record VendedorDePqrDto(Guid UsuarioId, string Nombre, string Publicacion, DateTime FechaUtc, bool TieneRegistro);

public sealed class CrearPublicacionRequest
{
    [Required, StringLength(120, MinimumLength = 3), TextoLimpio] public string Titulo { get; init; } = "";
    [Required, StringLength(2000, MinimumLength = Publicacion.LongitudMinimaDescripcion), TextoLimpio(Multilinea = true)] public string Descripcion { get; init; } = "";
    [Range(1, int.MaxValue)] public int CategoriaId { get; init; }
    [EnumDataType(typeof(ModoDto))] public ModoDto Modo { get; init; }
    /// <summary>Obligatorio: en qué estado está el objeto.</summary>
    [Required(ErrorMessage = "Indica el estado del producto."), EnumDataType(typeof(CondicionDto))] public CondicionDto? Condicion { get; init; }
    /// <summary>Obligatorio para UsadoConDetalles, Reparado y ParaRepuestos: qué detalles tiene, qué se reparó, qué piezas sirven.</summary>
    [MaxLength(300)] public string? DetalleCondicion { get; init; }
    /// <summary>
    /// Solo con Condicion = Nuevo: true si es mercancía nueva para la venta (de tienda o para revender); false si es algo sin
    /// usar que la persona ya tenía. Con el plan Negocio vigente, lo nuevo siempre es mercancía. No es segunda mano.
    /// </summary>
    public bool EsMercanciaNueva { get; init; }
    /// <summary>Código DIVIPOLA del municipio. Si se omite, se usa el del perfil del usuario.</summary>
    [RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }
    /// <summary>Barrio, localidad o sector dentro del municipio.</summary>
    [Required, StringLength(60, MinimumLength = 2)] public string Localidad { get; init; } = "";
    [Range(0.01, 1_000_000_000)] public decimal? PrecioReferenciaCop { get; init; }
    [Range(-90, 90)] public double? Latitud { get; init; }
    [Range(-180, 180)] public double? Longitud { get; init; }
    /// <summary>Hasta 5 URLs obtenidas con POST /archivos/subidas. La primera es la foto principal. Al editar, reemplaza la lista completa.</summary>
    [MaxLength(5)] public List<string>? Imagenes { get; init; }
    /// <summary>Solo en Compra: la venta también acepta trueke (quien la pide puede ofrecer hasta 3 objetos suyos en lugar de pagar).</summary>
    public bool AceptaTrueke { get; init; }
    /// <summary>
    /// Solo al CREAR una venta (Compra) de mercancía nueva, y opcional: cuántas unidades tiene. Con ellas la publicación sigue en el
    /// catálogo mientras queden, y el precio es por unidad. Sin él es un objeto único. Al editar se ignora: las unidades se
    /// reponen o corrigen con PUT /publicaciones/{id}/existencias.
    /// </summary>
    [Range(1, 9_999)] public int? Unidades { get; init; }
    /// <summary>Opcional: peso aproximado en kg (entre 0,05 y 500). Sin él, el impacto usa el peso típico de la categoría.</summary>
    [Range(0.05, 500)] public decimal? PesoEstimadoKg { get; init; }
    /// <summary>Opcional: material principal. Sin él, el impacto usa el material típico de la categoría.</summary>
    [EnumDataType(typeof(MaterialDto))] public MaterialDto? Material { get; init; }
    /// <summary>
    /// Opcional, solo al crear una Donación desde "Tengo esto": la necesidad de una fundación verificada que cubre. Se le avisa a la
    /// fundación con un enlace a la publicación (como mucho un aviso por donante cada 24 h); la publicación es igual a cualquier otra.
    /// </summary>
    public Guid? ParaNecesidadId { get; init; }
    /// <summary>Opcional: campaña activa de la empresa a la que pertenece quien publica. Al editar, null la desliga.</summary>
    public Guid? CampanaId { get; init; }
}

public sealed class CancelarPublicacionRequest
{
    [MaxLength(300)] public string? Motivo { get; init; }
}

public sealed class MotivoRequest
{
    [Required, StringLength(300, MinimumLength = 3)] public string Motivo { get; init; } = "";
}

public sealed class CrearSolicitudRequest
{
    public Guid PublicacionId { get; init; }
    [Required, StringLength(500, MinimumLength = 1)] public string Mensaje { get; init; } = "";
    /// <summary>
    /// Solo en un Trueke (opcional) o en una venta que acepta trueke (con ellas, la solicitud es un trueke): hasta 3
    /// publicaciones propias y disponibles que se ofrecen a cambio.
    /// </summary>
    [MaxLength(3)] public List<Guid>? PublicacionesOfrecidasIds { get; init; }
    /// <summary>Compatibilidad con la versión anterior del front (un solo objeto): se suma a PublicacionesOfrecidasIds.</summary>
    public Guid? PublicacionOfrecidaId { get; init; }
    /// <summary>Solo en una Compra y opcional: el precio que se propone (sin él, vale el publicado).</summary>
    [Range(1, 1_000_000_000)] public decimal? PrecioPropuestoCop { get; init; }
    /// <summary>
    /// Solo en un trueke y opcional: dinero (pesos enteros) que se suma a los objetos ofrecidos (al menos uno) para completar el
    /// valor. Se paga entre las partes: la plataforma no lo recibe. Exige ComplementoLoPagaSolicitante.
    /// </summary>
    [Range(1, 1_000_000_000)] public decimal? ComplementoCop { get; init; }
    /// <summary>Con complemento: true si lo paga quien solicita (al dueño), false si lo paga el dueño (a quien solicita).</summary>
    public bool? ComplementoLoPagaSolicitante { get; init; }
    /// <summary>
    /// Solo en una publicación con existencias (opcional; sin él, 1): cuántas unidades se piden. En ellas el precio es el publicado
    /// por unidad, así que no se manda PrecioPropuestoCop.
    /// </summary>
    [Range(1, 9_999)] public int? Cantidad { get; init; }
}

/// <summary>
/// Contraoferta a la propuesta vigente: en una Compra, otro precio; en un Trueke, otros objetos de quien solicita (1 a 3).
/// En una venta que acepta trueke vale cualquiera de las dos (objetos o precio, no ambos): el modo de la solicitud cambia con ella.
/// </summary>
public sealed class ContraofertaRequest
{
    [MaxLength(3)] public List<Guid>? PublicacionesOfrecidasIds { get; init; }
    [Range(1, 1_000_000_000)] public decimal? PrecioPropuestoCop { get; init; }
    /// <summary>Trueke con dinero: lo puede proponer cualquiera de las dos partes (ver CrearSolicitudRequest).</summary>
    [Range(1, 1_000_000_000)] public decimal? ComplementoCop { get; init; }
    public bool? ComplementoLoPagaSolicitante { get; init; }
    /// <summary>
    /// Solo en una publicación con existencias: otras unidades (sin él, las mismas). El precio por unidad solo lo cambia el
    /// vendedor; quien compra solo puede cambiar la cantidad.
    /// </summary>
    [Range(1, 9_999)] public int? Cantidad { get; init; }
}

/// <summary>
/// Ajuste de una venta ya aceptada de una publicación con existencias. Cantidad es el TOTAL de unidades que quedaría; el precio
/// por unidad solo lo puede proponer el vendedor y solo mientras nadie haya confirmado la entrega. Al menos un campo.
/// </summary>
public sealed class AjusteRequest
{
    [Range(1, 9_999)] public int? Cantidad { get; init; }
    [Range(1, 1_000_000_000)] public decimal? PrecioPropuestoCop { get; init; }
}

public sealed class ResponderAjusteRequest
{
    /// <summary>true = acepta el ajuste (se aplica y se borran las confirmaciones de entrega); false = lo rechaza (todo sigue igual).</summary>
    public bool Aceptar { get; init; }
}

/// <summary>
/// Existencias y precio por unidad de una venta de mercancía nueva (solo su dueño). Al menos un campo. Unidades es el total de
/// unidades LIBRES (no cuenta las apartadas ni las vendidas): en un objeto único activa las existencias; con 0 queda agotada.
/// </summary>
public sealed class ConfigurarExistenciasRequest
{
    [Range(0, 9_999)] public int? Unidades { get; init; }
    [Range(1, 1_000_000_000)] public decimal? PrecioUnitarioCop { get; init; }
}

public sealed class RechazarSolicitudRequest
{
    [MaxLength(300)] public string? Motivo { get; init; }
}

public sealed class CambiarRolRequest
{
    [EnumDataType(typeof(RolDto))] public RolDto Rol { get; init; }
}

public sealed class IniciarPagoRequest
{
    [EnumDataType(typeof(ConceptoPagoDto))] public ConceptoPagoDto Concepto { get; init; }
    public Guid? PublicacionId { get; init; }
    [MaxLength(500)] public string? DocumentoUrl { get; init; }
    [Range(1, 10_000_000)] public int? MontoRecargaCop { get; init; }
    /// <summary>
    /// Obligatorio en cada pago: true = factura a mi nombre (exige los datos de facturación completos); false = consumidor
    /// final, que además exige <see cref="AceptoConsumidorFinal"/>. Queda registrado como evidencia de la elección.
    /// </summary>
    [Required(ErrorMessage = "Indica si quieres la factura a tu nombre o a consumidor final.")] public bool? FacturaANombre { get; init; }
    public bool AceptoConsumidorFinal { get; init; }
    /// <summary>Destacar y Verificar: cuántos Eco-Puntos usar (1 punto = 100 COP). 0 = no usar puntos; nunca se canjean solos.</summary>
    [Range(0, 1_000_000)] public int PuntosAUsar { get; init; }
}

public enum OrdenPublicacionesDto { Recientes = 1, PrecioAsc = 2, PrecioDesc = 3 }

/// <summary>SegundaMano = todo lo que no es mercancía nueva (incluye lo nuevo sin usar que alguien ya tenía).</summary>
public enum OrigenDto { SegundaMano = 1, MercanciaNueva = 2 }

public sealed class FiltroPublicacionesRequest
{
    public int? CategoriaId { get; init; }
    public ModoDto? Modo { get; init; }
    public CondicionDto? Condicion { get; init; }
    /// <summary>Solo segunda mano o solo mercancía nueva (sin él, todo).</summary>
    [EnumDataType(typeof(OrigenDto))] public OrigenDto? Origen { get; init; }
    [RegularExpression(FormatosUbicacion.Departamento, ErrorMessage = "El departamento no es válido.")] public string? DepartamentoCodigo { get; init; }
    [RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }
    [MaxLength(60)] public string? Localidad { get; init; }
    [MaxLength(100)] public string? Texto { get; init; }
    [Range(0, 1_000_000_000)] public decimal? PrecioMin { get; init; }
    [Range(0, 1_000_000_000)] public decimal? PrecioMax { get; init; }
    /// <summary>Solo publicaciones de cuentas con identidad verificada.</summary>
    public bool SoloVerificados { get; init; }
    /// <summary>Solo las de esta cuenta (vitrina de un negocio).</summary>
    public Guid? PropietarioId { get; init; }
    /// <summary>Recientes (destacadas primero), PrecioAsc o PrecioDesc. Para ordenar por cercanía usa /publicaciones/cercanas.</summary>
    [EnumDataType(typeof(OrdenPublicacionesDto))] public OrdenPublicacionesDto Orden { get; init; } = OrdenPublicacionesDto.Recientes;
    [Range(1, 10_000)] public int Pagina { get; init; } = 1;
    [Range(1, 50)] public int Tamano { get; init; } = 20;
}

/// <summary>Guardar la búsqueda actual del catálogo (mismos filtros), con o sin alertas.</summary>
public sealed class GuardarBusquedaRequest
{
    public int? CategoriaId { get; init; }
    public ModoDto? Modo { get; init; }
    public CondicionDto? Condicion { get; init; }
    [RegularExpression(FormatosUbicacion.Departamento, ErrorMessage = "El departamento no es válido.")] public string? DepartamentoCodigo { get; init; }
    [RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }
    [MaxLength(60)] public string? Localidad { get; init; }
    [MaxLength(100)] public string? Texto { get; init; }
    [Range(0, 1_000_000_000)] public decimal? PrecioMin { get; init; }
    [Range(0, 1_000_000_000)] public decimal? PrecioMax { get; init; }
    public bool SoloVerificados { get; init; }
    /// <summary>Segunda mano o mercancía nueva (sin él, ambos).</summary>
    [EnumDataType(typeof(OrigenDto))] public OrigenDto? Origen { get; init; }
    public bool Alertas { get; init; } = true;
}

public sealed class AlertasBusquedaRequest
{
    public bool Activas { get; init; }
}

/// <param name="Nombre">Resumen legible: "bicicleta · Trueke · Bogotá, D.C."</param>
public sealed record BusquedaGuardadaDto(Guid Id, string Nombre, string? Texto, int? CategoriaId, string? Modo, string? Condicion,
    string? DepartamentoCodigo, string? MunicipioCodigo, string? Localidad, decimal? PrecioMin, decimal? PrecioMax, bool SoloVerificados,
    bool AlertasActivas, DateTime FechaUtc, string? Origen = null);

/// <summary>Crear o editar un deseo de "Lo que busco".</summary>
public sealed class GuardarDeseoRequest
{
    [Required(ErrorMessage = "Cuenta lo que buscas."), StringLength(60, MinimumLength = 3, ErrorMessage = "Cuenta lo que buscas en 3 a 60 caracteres.")]
    public string Texto { get; init; } = "";
    public int? CategoriaId { get; init; }
    /// <summary>Se muestra en el perfil y permite encontrar truekes en los dos sentidos.</summary>
    public bool Publico { get; init; } = true;
    public bool Avisos { get; init; } = true;
}

public sealed record DeseoDto(Guid Id, string Texto, int? CategoriaId, string? Categoria, bool Publico, bool AvisosActivos, bool Oculto,
    string? MotivoOcultamiento, DateTime FechaUtc);

/// <param name="LoTienes">Quien mira el perfil tiene una publicación disponible que coincide (solo con sesión).</param>
public sealed record DeseoPublicoDto(Guid Id, string Texto, string? Categoria, bool LoTienes);

/// <summary>
/// Publicación de otra persona que coincide con uno de mis deseos. Mutua: es un trueke y esa persona busca (en público) algo que
/// tengo disponible; <paramref name="TuPublicacionId"/> es lo que le puedo ofrecer.
/// </summary>
public sealed record CoincidenciaDeseoDto(PublicacionDto Publicacion, string TuDeseo, bool Mutua, string? SuDeseo, Guid? TuPublicacionId,
    string? TuPublicacionTitulo);

/// <summary>Autocompletar del buscador del catálogo.</summary>
public sealed class SugerenciasRequest
{
    [MaxLength(100)] public string? Texto { get; init; }
    [Range(1, 10)] public int Max { get; init; } = 8;
}

public sealed class CercanasRequest
{
    [Required, Range(-90, 90)] public double? Lat { get; init; }
    [Required, Range(-180, 180)] public double? Lon { get; init; }
    [Range(0.1, 50)] public double RadioKm { get; init; } = 5;
    public int? CategoriaId { get; init; }
    public ModoDto? Modo { get; init; }
    public CondicionDto? Condicion { get; init; }
    /// <summary>Solo segunda mano o solo mercancía nueva (el mismo filtro del catálogo).</summary>
    [EnumDataType(typeof(OrigenDto))] public OrigenDto? Origen { get; init; }
    /// <summary>Solo publicaciones de cuentas con identidad verificada (el mismo filtro del catálogo).</summary>
    public bool SoloVerificados { get; init; }
    [Range(1, 50)] public int Max { get; init; } = 20;
}

/// <summary>Vitrina de publicaciones destacadas (orden aleatorio).</summary>
public sealed class DestacadasRequest
{
    [RegularExpression(FormatosUbicacion.Departamento, ErrorMessage = "El departamento no es válido.")] public string? DepartamentoCodigo { get; init; }
    [RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }
    public int? CategoriaId { get; init; }
    [Range(1, 12)] public int Max { get; init; } = 8;
}

public sealed class CrearPqrRequest
{
    [EnumDataType(typeof(TipoPqrDto))] public TipoPqrDto Tipo { get; init; } = TipoPqrDto.Peticion;
    [Required, StringLength(120, MinimumLength = 5), TextoLimpio] public string Asunto { get; init; } = "";
    [Required, StringLength(2000, MinimumLength = 10), TextoLimpio(Multilinea = true)] public string Descripcion { get; init; } = "";
    /// <summary>Obligatoria para Retracto y ReversionPago: referencia TRK-… del pago.</summary>
    [MaxLength(100), RegularExpression(FormatosPago.Referencia, ErrorMessage = "La referencia del pago tiene la forma TRK-… (letras y números).")]
    public string? PagoReferencia { get; init; }
}

/// <summary>PQRS pública: cualquier persona, sin cuenta, con su nombre y correo (autorizado por el dueño el 2026-10-18).</summary>
public sealed class CrearPqrPublicaRequest
{
    [Required, StringLength(120, MinimumLength = 3), RegularExpression(FormatosTexto.NombrePersona, ErrorMessage = FormatosTexto.MensajeNombrePersona)]
    public string Nombre { get; init; } = "";
    /// <summary>Allí llegan el radicado y la respuesta.</summary>
    [Required, EmailAddress, MaxLength(160)] public string Correo { get; init; } = "";
    /// <summary>Retracto y reversión del pago se piden desde la cuenta (sobre un pago propio).</summary>
    [EnumDataType(typeof(TipoPqrDto))] public TipoPqrDto Tipo { get; init; } = TipoPqrDto.Peticion;
    [Required, StringLength(120, MinimumLength = 5), TextoLimpio] public string Asunto { get; init; } = "";
    [Required, StringLength(2000, MinimumLength = 10), TextoLimpio(Multilinea = true)] public string Descripcion { get; init; } = "";
    /// <summary>Token de Cloudflare Turnstile. Obligatorio cuando el captcha está habilitado.</summary>
    [MaxLength(2048)] public string? CaptchaToken { get; init; }
}

/// <summary>Consultar el estado de una PQRS con su radicado y el correo con que se radicó (canal público).</summary>
public sealed class ConsultarPqrRequest
{
    [Required, RegularExpression(FormatosPqr.Radicado, ErrorMessage = "El radicado tiene la forma PQR-AAAAMMDD-XXXXXX.")]
    public string Radicado { get; init; } = "";
    [Required, EmailAddress, MaxLength(160)] public string Correo { get; init; } = "";
    [MaxLength(2048)] public string? CaptchaToken { get; init; }
}

public static class FormatosPqr
{
    public const string Radicado = "^ *[Pp][Qq][Rr]-[0-9]{8}-[0-9A-Fa-f]{6} *$";
}

public sealed class ResponderPqrRequest
{
    [Required, StringLength(2000, MinimumLength = 10)] public string Respuesta { get; init; } = "";
}

public sealed class FiltroPqrAdminRequest
{
    [EnumDataType(typeof(EstadoPqrDto))] public EstadoPqrDto Estado { get; init; } = EstadoPqrDto.Abierta;
    [Range(1, 10_000)] public int Pagina { get; init; } = 1;
    [Range(1, 50)] public int Tamano { get; init; } = 20;
}

public sealed class EmitirFacturaRequest
{
    /// <summary>Prefijo y consecutivo autorizados por la DIAN, p. ej. "FE-1024".</summary>
    [Required, StringLength(50, MinimumLength = 1)] public string NumeroDian { get; init; } = "";
    [Required, StringLength(120, MinimumLength = 10)] public string Cufe { get; init; } = "";
}

public sealed class FiltroFacturasAdminRequest
{
    [EnumDataType(typeof(EstadoFacturaDto))] public EstadoFacturaDto Estado { get; init; } = EstadoFacturaDto.Pendiente;
    [Range(1, 10_000)] public int Pagina { get; init; } = 1;
    [Range(1, 100)] public int Tamano { get; init; } = 20;
}

/// <summary>Rango de fechas UTC. Por defecto: los últimos 12 meses.</summary>
public sealed class RangoFechasRequest
{
    public DateTime? Desde { get; init; }
    public DateTime? Hasta { get; init; }
}

public sealed class CrearComentarioRequest
{
    [Required, StringLength(500, MinimumLength = 1), TextoLimpio(Multilinea = true)] public string Texto { get; init; } = "";
}

public sealed class PaginacionRequest
{
    [Range(1, 10_000)] public int Pagina { get; init; } = 1;
    [Range(1, 50)] public int Tamano { get; init; } = 20;
}

public sealed class EnviarMensajeRequest
{
    /// <summary>Obligatorio salvo que se envíe una foto (entonces es el pie de foto, opcional).</summary>
    [StringLength(1000)] public string Texto { get; init; } = "";
    /// <summary>Mensaje de la misma conversación al que se responde (opcional).</summary>
    public Guid? RespuestaAId { get; init; }
    /// <summary>urlArchivo de POST /archivos/subidas con tipo FotoChat, ya subido con PUT. Se limpia y queda privada.</summary>
    [StringLength(500)] public string? FotoUrl { get; init; }
}

public sealed class MensajesRequest
{
    /// <summary>Cursor: devuelve mensajes anteriores a esta fecha (para "cargar más").</summary>
    public DateTime? AntesDe { get; init; }
    [Range(1, 100)] public int Tamano { get; init; } = 30;
}

public enum TipoArchivoDto { Imagen = 1, Documento = 2, FotoChat = 3 }

public sealed class SolicitarSubidaRequest
{
    /// <summary>
    /// Imagen (publicaciones, bucket público), Documento (verificación de identidad, bucket PRIVADO) o FotoChat (foto para el
    /// chat: se limpia como una Imagen pero queda en un bucket PRIVADO y solo la ven las dos partes).
    /// </summary>
    [EnumDataType(typeof(TipoArchivoDto))] public TipoArchivoDto Tipo { get; init; } = TipoArchivoDto.Imagen;
    [Required, StringLength(50)] public string ContentType { get; init; } = "";
    [Range(1, 5 * 1024 * 1024)] public long TamanoBytes { get; init; }
}

public enum TipoDenunciaDto { Publicacion = 1, Comentario = 2, Mensaje = 3, Usuario = 4, Calificacion = 5, Deseo = 6 }
public enum MotivoDenunciaDto { Spam = 1, Fraude = 2, ContenidoInapropiado = 3, ArticuloProhibido = 4, Acoso = 5, Otro = 6, FotoPerfilNoValida = 7 }
public enum EstadoDenunciaDto { Pendiente = 1, Resuelta = 2, Descartada = 3 }
public enum AccionDenunciaDto { Descartar = 1, OcultarContenido = 2, MarcarRevisada = 3 }

public sealed class CrearDenunciaRequest
{
    [EnumDataType(typeof(TipoDenunciaDto))] public TipoDenunciaDto Tipo { get; init; }
    public Guid ObjetivoId { get; init; }
    [EnumDataType(typeof(MotivoDenunciaDto))] public MotivoDenunciaDto Motivo { get; init; }
    [MaxLength(500)] public string? Detalle { get; init; }
}

public sealed class FiltroDenunciasRequest
{
    [EnumDataType(typeof(EstadoDenunciaDto))] public EstadoDenunciaDto Estado { get; init; } = EstadoDenunciaDto.Pendiente;
}

public sealed class ResolverDenunciaRequest
{
    /// <summary>OcultarContenido: oculta la publicación, comentario o mensaje. MarcarRevisada: procedente sin ocultar (p. ej. denuncias a usuarios).</summary>
    [EnumDataType(typeof(AccionDenunciaDto))] public AccionDenunciaDto Accion { get; init; }
    [StringLength(300, MinimumLength = 3)] public string? Nota { get; init; }
}

public enum EstadoApelacionDto { Pendiente = 1, Aceptada = 2, Rechazada = 3 }

public sealed class CrearApelacionRequest
{
    /// <summary>La versión de la persona denunciada.</summary>
    [Required, StringLength(1000, MinimumLength = 20)] public string Texto { get; init; } = "";
}

public sealed class FiltroApelacionesRequest
{
    [EnumDataType(typeof(EstadoApelacionDto))] public EstadoApelacionDto Estado { get; init; } = EstadoApelacionDto.Pendiente;
}

public sealed class ResolverApelacionRequest
{
    /// <summary>true: se revierte la medida (el contenido vuelve a mostrarse). false: se mantiene.</summary>
    public bool Aceptar { get; init; }
    [Required, StringLength(300, MinimumLength = 3)] public string Nota { get; init; } = "";
}

/// <summary>Derecho de supresión (Ley 1581). Exige volver a demostrar identidad: la clave, o un ID token de Google si la cuenta no tiene clave.</summary>
public sealed class EliminarCuentaRequest
{
    [Required, RegularExpression("^ELIMINAR$", ErrorMessage = "Escribe ELIMINAR para confirmar.")]
    public string Confirmacion { get; init; } = "";
    [MaxLength(128)] public string? Clave { get; init; }
    [StringLength(4096)] public string? GoogleIdToken { get; init; }
}

// ---------------- Administración ----------------
/// <summary>Cómo se comprobó que la fecha de menor fue un error (queda en la auditoría).</summary>
public sealed class DescartarMenorRequest
{
    [Required, StringLength(300, MinimumLength = 3), TextoLimpio] public string Motivo { get; init; } = "";
}

public sealed class SuspenderUsuarioRequest
{
    [Required, StringLength(300, MinimumLength = 3)] public string Motivo { get; init; } = "";
    /// <summary>Días de suspensión; null = indefinida (hasta reactivar).</summary>
    [Range(1, 3650)] public int? Dias { get; init; }
}

public sealed class BuscarUsuariosRequest
{
    [MaxLength(100)] public string? Texto { get; init; }
    public bool SoloSuspendidos { get; init; }
    /// <summary>Solo las cuentas en revisión porque declararon una fecha de menor de edad.</summary>
    public bool SoloMenorDetectado { get; init; }
    [Range(1, 10_000)] public int Pagina { get; init; } = 1;
    [Range(1, 50)] public int Tamano { get; init; } = 20;
}

public enum EstadoPagoDto { Pendiente = 1, Aprobado = 2, Rechazado = 3, Expirado = 4, RequiereRevision = 5, Reembolsado = 6 }

public sealed class FiltroPagosAdminRequest
{
    [EnumDataType(typeof(EstadoPagoDto))] public EstadoPagoDto Estado { get; init; } = EstadoPagoDto.RequiereRevision;
    [Range(1, 10_000)] public int Pagina { get; init; } = 1;
    [Range(1, 50)] public int Tamano { get; init; } = 20;
}

public sealed class ReembolsoRequest
{
    /// <summary>Referencia o nota del reembolso hecho en el panel de Wompi.</summary>
    [Required, StringLength(300, MinimumLength = 3)] public string Nota { get; init; } = "";
}

public sealed class FiltroNotificacionesRequest
{
    public bool SoloNoLeidas { get; init; }
    [Range(1, 10_000)] public int Pagina { get; init; } = 1;
    [Range(1, 50)] public int Tamano { get; init; } = 20;
}

// ---------------- Responses ----------------
public sealed record UsuarioDto(Guid Id, string NombreCompleto, string Localidad, string Correo, string Rol, string TipoCuenta,
    DateTime? PlanVigenteHasta, bool Verificado, string EstadoVerificacion, int SaldoEcoPuntos, decimal Reputacion,
    int TruekesCompletados, int ComprasRealizadas, int DonacionesRealizadas, int DestacadosGratisRestantes,
    bool CorreoVerificado, bool TieneClave, bool VinculadoGoogle, bool DosFactoresActivo, int CodigosRecuperacionRestantes,
    string MunicipioCodigo, string Municipio, string? NombreComercial, string? Nit, bool TieneDatosFacturacion, string? FotoUrl = null,
    bool MostrarNit = false, DateOnly? FechaNacimiento = null, bool NombreRealPendiente = false,
    string? PoliticaDatosVersion = null, string? TerminosVersion = null, bool MenorDetectado = false, bool RegistroOferente = false,
    bool LocalidadPendiente = false, string EstadoFoto = "SinRevisar", string? MotivoRechazoFoto = null, DateTime? PlazoCambioFotoUtc = null,
    bool FotoValida = false, string? DescripcionNegocio = null, string? HorarioNegocio = null, bool NegocioVerificado = false,
    bool NovedadesPendiente = false);

public sealed class ResponderNovedadesRequest
{
    /// <summary>true = quiero recibir novedades y recordatorios por correo; false = no, gracias (no se vuelve a preguntar).</summary>
    public bool Acepta { get; init; }
}

public sealed record SesionDto(string Token, DateTime ExpiraUtc, UsuarioDto Usuario);

/// <summary>Para el código QR: el front genera el QR a partir de UriOtpauth (o el usuario teclea SecretoBase32 en la app).</summary>
public sealed record ConfiguracionDosFactoresDto(string SecretoBase32, string UriOtpauth);

/// <summary>Los códigos de recuperación se muestran UNA sola vez: el usuario debe guardarlos.</summary>
public sealed record ActivacionDosFactoresDto(IReadOnlyList<string> CodigosRecuperacion, SesionDto Sesion);

public sealed record CodigosRecuperacionDto(IReadOnlyList<string> CodigosRecuperacion);

public sealed class CodigoDosFactoresRequest
{
    /// <summary>6 dígitos de la app, o un código de recuperación (XXXX-XXXX).</summary>
    [Required, StringLength(20, MinimumLength = 6)] public string Codigo { get; init; } = "";
}

/// <summary>
/// Resultado interno de autenticarse. Presentacion devuelve SOLO <see cref="Sesion"/> en el JSON y guarda
/// <see cref="TokenRefresco"/> en una cookie HttpOnly: el refresco nunca es accesible desde JavaScript.
/// </summary>
public sealed record ResultadoAutenticacion(SesionDto Sesion, string TokenRefresco, DateTime TokenRefrescoExpiraUtc)
{
    /// <summary>true si el inicio de sesión creó la cuenta (Google): Presentacion responde 201.</summary>
    public bool CuentaCreada { get; init; }
}

/// <summary>
/// Datos públicos de una persona. Id permite abrir su perfil (GET /usuarios/{id}/perfil); no da acceso a nada:
/// toda acción usa el usuario del JWT. Nunca incluye correo, nombre completo ni ubicación exacta.
/// </summary>
/// <summary>
/// Municipio = "Medellín, Antioquia". NombreComercial solo para cuentas con plan Empresa vigente. NombreFundacion = razón social
/// mientras sea una fundación verificada (insignia "Fundación verificada"; null si no lo es).
/// </summary>
public sealed record PerfilPublicoDto(Guid Id, string Nombre, string Localidad, decimal Reputacion, bool Verificado, string TipoCuenta,
    decimal? CalificacionPromedio, int TotalCalificaciones, string Municipio, string? NombreComercial, string? FotoUrl = null,
    bool NitRegistrado = false, string Nivel = "Semilla", string? NombreFundacion = null, bool NegocioVerificado = false);

public sealed record PerfilUsuarioDto(Guid Id, string Nombre, string Localidad, decimal Reputacion, bool Verificado, string TipoCuenta,
    DateTime MiembroDesde, int TruekesCompletados, int ComprasRealizadas, int DonacionesRealizadas,
    decimal? CalificacionPromedio, int TotalCalificaciones, int PublicacionesActivas, string Municipio, string? NombreComercial,
    string? FotoUrl, SenalesConfianzaDto Confianza, bool NitRegistrado = false, string? Nit = null,
    IReadOnlyList<DeseoPublicoDto>? Deseos = null, string Nivel = "Semilla", IReadOnlyList<LogroDto>? Logros = null,
    ImpactoPersonalDto? Impacto = null, string? NombreFundacion = null, bool NegocioVerificado = false);

// ---------------- Negocios (plan Negocio, internamente TipoCuenta.Empresa) ----------------
/// <summary>Tarjeta del directorio público. Id = id de la cuenta (vitrina, perfil y publicaciones).</summary>
public sealed record NegocioResumenDto(Guid Id, string Nombre, string? FotoUrl, string Localidad, string Municipio, string? Descripcion,
    string? Horario, bool Verificado, int Publicaciones);
/// <summary>Vitrina pública. Nit solo si el negocio eligió mostrarlo. Nunca correo ni datos de facturación.</summary>
public sealed record NegocioPublicoDto(Guid Id, string Nombre, string? FotoUrl, string Localidad, string Municipio, string? Descripcion,
    string? Horario, bool Verificado, string? Nit, DateTime MiembroDesde, decimal? CalificacionPromedio, int TotalCalificaciones,
    int Publicaciones);
/// <summary>Para los moderadores: negocios con NIT registrado por revisar contra el RUES.</summary>
public sealed record NegocioPorVerificarDto(Guid UsuarioId, string NombreComercial, string Nit, string NombreCuenta, DateTime? PlanVigenteHasta);

/// <summary>Una publicación en el panel de la cuenta.</summary>
public sealed record PublicacionDestacadaDto(Guid Id, string Titulo, int Vistas);
/// <summary>
/// Rendimiento de toda la cuenta en los últimos 30 días (planes pagos): vistas, personas que la guardaron, solicitudes
/// recibidas (contactos), intercambios completados, serie diaria de vistas y las publicaciones más vistas.
/// </summary>
public sealed record EstadisticasCuentaDto(int Vistas30Dias, int VistasTotales, int Favoritos, int Solicitudes30Dias, int Intercambios30Dias,
    int PublicacionesActivas, IReadOnlyList<PuntoSerieDto> Serie, IReadOnlyList<PublicacionDestacadaDto> MasVistas);

/// <summary>
/// Una medalla del perfil (solo reconocimiento). Grado = "Bronce", "Plata" u "Oro" en los logros por modo (null en los demás).
/// Progreso/Meta = avance hacia el logro o hacia su siguiente grado. En el perfil público solo van los obtenidos.
/// </summary>
public sealed record LogroDto(string Clave, string Nombre, string Descripcion, string? Grado, bool Obtenido, int Progreso, int Meta);

/// <summary>
/// Lo que ayuda a confiar en alguien antes de intercambiar. Nunca expone datos privados: solo hechos verificables y agregados.
/// TasaConcrecion = % de intercambios aceptados que terminaron completados (último año; null si aún no tiene).
/// RespuestaHoras = mediana de horas en aceptar solicitudes recibidas (null si aún no tiene). Estrellas = conteo de 1 a 5.
/// </summary>
public sealed record SenalesConfianzaDto(bool CorreoVerificado, bool IdentidadVerificada, bool ConGoogle, bool DosFactores, bool EnLinea,
    int IntercambiosCompletados, int? TasaConcrecion, double? RespuestaHoras, IReadOnlyList<int> Estrellas);

/// <summary>Persona que bloqueaste (solo datos públicos).</summary>
public sealed record BloqueadoDto(PerfilPublicoDto Perfil, DateTime FechaUtc);

/// <summary>Avisos por correo opcionales. Los de seguridad, pagos, PQR y moderación siempre se envían.</summary>
public sealed record PreferenciasAvisosDto(bool Intercambios, bool Mensajes, bool Planes, bool Novedades, bool ResumenSemanal, bool Recordatorios = true);

public sealed class ActualizarPreferenciasAvisosRequest
{
    public bool Intercambios { get; init; }
    public bool Mensajes { get; init; }
    public bool Planes { get; init; }
    public bool Novedades { get; init; }
    /// <summary>Resumen semanal por correo (apagado por defecto).</summary>
    public bool ResumenSemanal { get; init; }
    /// <summary>"Te extrañamos": recordatorios si dejas de entrar (encendido por defecto; se apaga también desde el propio correo).</summary>
    public bool Recordatorios { get; init; } = true;
}

public sealed class CambiarFotoRequest
{
    /// <summary>urlArchivo devuelto por POST /archivos/subidas (tipo Imagen), ya subido con PUT.</summary>
    [Required, StringLength(500)] public string Url { get; init; } = "";
}

public sealed record CategoriaDto(int Id, string Nombre, string Descripcion);

public sealed record DepartamentoDto(string Codigo, string Nombre);

public sealed record MunicipioDto(string Codigo, string Nombre, string DepartamentoCodigo, string Departamento, double Latitud, double Longitud);

/// <summary>
/// Imagenes[0] es la foto principal. EsFavorita solo es true para el usuario autenticado que la guardó.
/// Vistas y ProximoImpulsoUtc solo llegan al dueño. Interesados = solicitudes pendientes (solo mientras está disponible; nunca quiénes son).
/// YaSolicite = quien consulta ya tiene una solicitud en curso para esta publicación (solo en el detalle).
/// </summary>
public sealed record PublicacionDto(Guid Id, string Titulo, string Descripcion, CategoriaDto Categoria, string Modo,
    decimal? PrecioReferenciaCop, string Localidad, double? Latitud, double? Longitud, bool CoordenadasAproximadas,
    IReadOnlyList<string> Imagenes, string Estado, DateTime FechaPublicacion, DateTime? FechaEdicion, bool Destacada, DateTime? DestacadaHasta,
    PerfilPublicoDto Propietario, bool EsMia, bool EsFavorita, bool Oculta, string? MotivoOcultamiento,
    string Condicion, string? DetalleCondicion, string MunicipioCodigo, string Municipio, string DepartamentoCodigo,
    int? Vistas, DateTime? ProximoImpulsoUtc, int Interesados, bool YaSolicite, bool AceptaTrueke,
    // Revisión previa: solo la ven el dueño y los moderadores (Aprobada, Pendiente o Rechazada, con lo que hay que corregir).
    string? Moderacion = null, string? MotivoRechazoModeracion = null,
    decimal? PesoEstimadoKg = null, string? Material = null,
    // Solo para el dueño: campaña de empresa a la que está ligada.
    Guid? CampanaId = null,
    // Solo para el dueño: cuándo se le preguntó si sigue disponible (se pausa si no responde en 7 días).
    DateTime? DisponibilidadPedidaUtc = null,
    // Producto nuevo ofrecido como mercancía (no es segunda mano).
    bool EsMercanciaNueva = false,
    // Existencias (solo mercancía nueva en venta; null = objeto único). Libres y vendidas son públicas; las apartadas, solo del dueño.
    // PrecioReferenciaCop es el precio POR UNIDAD.
    int? UnidadesDisponibles = null, int? UnidadesVendidas = null, int? UnidadesApartadas = null);

public sealed record PuntoSerieDto(DateTime Fecha, int Vistas);

/// <summary>
/// Rendimiento de una publicación (solo el dueño). La serie diaria de 30 días es un beneficio de los planes
/// Premium y Empresa (SerieDisponible = false en el plan Individual).
/// </summary>
public sealed record EstadisticasPublicacionDto(Guid PublicacionId, int VistasTotales, int VistasUltimos30Dias, int Favoritos,
    int Solicitudes, bool Destacada, DateTime? DestacadaHasta, bool SerieDisponible, IReadOnlyList<PuntoSerieDto> Serie);

/// <summary>DistanciaKm se calcula con las coordenadas que el usuario tiene permitido ver (aproximadas para terceros), redondeada a 0,1 km.</summary>
public sealed record PublicacionCercanaDto(PublicacionDto Publicacion, double DistanciaKm);

/// <summary>Oculto y MotivoOcultamiento solo tienen valor para moderadores (el público nunca recibe comentarios ocultos).</summary>
public sealed record ComentarioDto(Guid Id, Guid PublicacionId, PerfilPublicoDto Autor, string Texto, DateTime FechaUtc,
    bool EsMio, bool Oculto, string? MotivoOcultamiento);

/// <summary>Mensaje de chat. EsMio es relativo a quien lo recibe. Si fue ocultado por moderación, Texto trae un aviso.</summary>
/// <summary>
/// TieneFoto = el mensaje lleva foto. FotoUrl = URL firmada para verla (vence en una hora); null si está oculto o la foto
/// ya no existe (p. ej. su autor eliminó la cuenta): el front muestra "Foto no disponible".
/// </summary>
public sealed record MensajeChatDto(Guid Id, Guid ConversacionId, bool EsMio, string Texto, DateTime FechaUtc, bool Leido, bool Oculto,
    MensajeCitadoDto? RespuestaA = null, EstadoMensajeDto Estado = EstadoMensajeDto.Enviado, bool TieneFoto = false, string? FotoUrl = null,
    bool AvisoSeguridad = false);

/// <summary>✓ enviado · ✓✓ entregado (llegó al dispositivo) · ✓✓ de color leído.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<EstadoMensajeDto>))]
public enum EstadoMensajeDto { Enviado = 1, Entregado = 2, Leido = 3 }

/// <summary>Vista previa del mensaje al que se responde (texto recortado; si está oculto, trae el aviso).</summary>
public sealed record MensajeCitadoDto(Guid Id, bool EsMio, string Texto, bool Oculto);

/// <summary>Resumen de una conversación para la bandeja de chats.</summary>
public sealed record ConversacionDto(Guid Id, Guid SolicitudId, Guid PublicacionId, string PublicacionTitulo, string EstadoSolicitud,
    bool SoyDuenio, PerfilPublicoDto Contraparte, string? UltimoMensaje, DateTime UltimoMensajeUtc, int NoLeidos, bool Escribible,
    bool ContraparteEnLinea = false, bool YoBloquee = false);

/// <summary>
/// Autorización de subida directa a Supabase Storage (URL firmada): el navegador hace PUT del archivo a <see cref="UrlSubida"/> con
/// <see cref="Cabeceras"/> antes de <see cref="ExpiraUtc"/>, y luego envía <see cref="UrlArchivo"/> a la API.
/// </summary>
public sealed record SubidaArchivoDto(string UrlSubida, string UrlArchivo, string Metodo, IReadOnlyDictionary<string, string> Cabeceras, DateTime ExpiraUtc);

/// <summary>
/// Vista de administración (incluye el correo: solo la reciben moderadores). FotoUrl es la foto actual aunque esté en revisión
/// o rechazada, para que un moderador pueda rechazar una que no muestre a la persona.
/// </summary>
public sealed record UsuarioAdminDto(Guid Id, string NombreCompleto, string Correo, string Localidad, string Rol, DateTime FechaRegistro,
    bool CorreoVerificado, string EstadoVerificacion, bool Suspendido, DateTime? SuspendidoHasta, string? MotivoSuspension,
    bool DosFactoresActivo, decimal Reputacion, decimal? CalificacionPromedio, int TotalCalificaciones, DateTime? MenorDetectadoUtc = null,
    string? FotoUrl = null, string? EstadoFoto = null);

public sealed record PagoAdminDto(string Referencia, Guid UsuarioId, string Concepto, int MontoCop, int PuntosCanjeados, string Estado,
    DateTime FechaUtc, DateTime? FechaResolucionUtc, string? ProveedorTransaccionId, string? NotaInterna);

public sealed record DenunciaCreadaDto(Guid Id, string Estado, DateTime FechaUtc);

/// <summary>
/// Cola de moderación: denuncias agrupadas por objetivo. <see cref="DenunciaId"/> es la más antigua del grupo (resolverla
/// resuelve todas). VistaPrevia muestra lo denunciado SOLO al moderador; Detalles son los textos de los denunciantes.
/// </summary>
/// <summary>FotoUrl: si se denunció un mensaje con foto, URL firmada temporal para que el moderador la vea.</summary>
public sealed record DenunciaAgrupadaDto(Guid DenunciaId, string Tipo, Guid ObjetivoId, int Total, IReadOnlyList<string> Motivos,
    IReadOnlyList<string> Detalles, string? VistaPrevia, bool ObjetivoExiste, DateTime PrimeraUtc, DateTime UltimaUtc, string Estado,
    string? FotoUrl = null);

/// <summary>
/// Denuncia procedente contra el usuario (lo que el moderador decidió). Nunca revela quién denunció ni sus textos.
/// ApelableHastaUtc es null si ya no se puede apelar (venció el plazo o ya apeló).
/// </summary>
public sealed record DenunciaRecibidaDto(Guid ResolucionId, string Tipo, Guid ObjetivoId, IReadOnlyList<string> Motivos, string Accion,
    string? NotaModerador, string? VistaPrevia, DateTime FechaResolucionUtc, DateTime? ApelableHastaUtc, ApelacionDto? Apelacion);

public sealed record ApelacionDto(Guid Id, string Estado, string Texto, DateTime FechaUtc, string? Respuesta, DateTime? FechaRespuestaUtc);

/// <summary>Cola de apelaciones para moderación. PuedoResolver es false si quien la mira resolvió la denuncia original (y no es SuperUsuario).</summary>
public sealed record ApelacionAdminDto(Guid Id, Guid ResolucionId, string Tipo, Guid ObjetivoId, string AccionOriginal, IReadOnlyList<string> Motivos,
    IReadOnlyList<string> DetallesDenuncias, string? NotaOriginal, string? VistaPrevia, string Texto, DateTime FechaUtc, string Estado,
    string? NotaResolucion, bool PuedoResolver);

// ---------------- Exportación de datos personales (Ley 1581: derecho de acceso) ----------------
public sealed record ComentarioExportDto(Guid Id, Guid PublicacionId, string Texto, DateTime FechaUtc, bool Oculto);
public sealed record MensajeExportDto(Guid Id, Guid ConversacionId, string Texto, DateTime FechaUtc);
public sealed record TransaccionExportDto(Guid Id, Guid PublicacionId, string Modo, string MiRol, bool RecibiPuntos, DateTime FechaUtc);
public sealed record DenunciaExportDto(Guid Id, string Tipo, Guid ObjetivoId, string Motivo, string? Detalle, string Estado, DateTime FechaUtc);

public sealed record DatosPersonalesDto(DateTime GeneradoUtc, UsuarioDto Perfil, string? PoliticaDatosVersion, DateTime? FechaAceptacionPolitica,
    IReadOnlyList<PublicacionDto> Publicaciones, IReadOnlyList<SolicitudDto> SolicitudesEnviadas, IReadOnlyList<ComentarioExportDto> Comentarios,
    IReadOnlyList<MensajeExportDto> MensajesEnviados, IReadOnlyList<TransaccionExportDto> Transacciones, IReadOnlyList<PagoEstadoDto> Pagos,
    IReadOnlyList<NotificacionDto> Notificaciones, IReadOnlyList<DenunciaExportDto> DenunciasRealizadas,
    IReadOnlyList<CalificacionExportDto> CalificacionesRealizadas, IReadOnlyList<Guid> Favoritos,
    DatosFacturacionDto DatosFacturacion, IReadOnlyList<FacturaDto> Facturas, IReadOnlyList<PqrDto> Pqrs,
    IReadOnlyList<ApelacionDto> Apelaciones, PreferenciasAvisosDto? PreferenciasAvisos = null, IReadOnlyList<BloqueadoDto>? Bloqueados = null,
    IReadOnlyList<BusquedaGuardadaDto>? BusquedasGuardadas = null, IReadOnlyList<MovimientoEcoPuntosDto>? MovimientosEcoPuntos = null,
    IReadOnlyList<DeseoDto>? Deseos = null, DatosOferenteDto? RegistroOferente = null, MiFundacionDto? Fundacion = null);

public sealed record CalificacionExportDto(Guid Id, Guid SolicitudId, int Estrellas, string? Comentario, DateTime FechaUtc);

public sealed record PaginaDto<T>(IReadOnlyList<T> Items, int Total, int Pagina, int Tamano);

/// <summary>
/// Las partes se comunican por el chat (ConversacionId): la API nunca comparte correos entre usuarios.
/// Estado: Pendiente → Aceptada (coordinando la entrega) → Completada | NoConcretada; o Rechazada | Cancelada.
/// CierreAutomaticoUtc: si sigue Aceptada, cuándo se cerrará sola (completada si alguien confirmó; no concretada si nadie).
/// </summary>
/// <summary>
/// Ofrecidas = objetos de la propuesta vigente (trueke). PrecioPropuestoCop = precio de la propuesta vigente (compra; null =
/// el publicado, PrecioPublicadoCop). MeTocaResponder: soy quien puede aceptar o contraofertar ahora (solo si está pendiente).
/// Modo = el de la propuesta vigente (y del intercambio al completarse); PublicacionAceptaTrueke = es una venta que también
/// acepta trueke, así que la contraoferta puede ser de objetos o de precio.
/// </summary>
public sealed record SolicitudDto(Guid Id, Guid PublicacionId, string PublicacionTitulo, string Modo, PerfilPublicoDto Propietario,
    PerfilPublicoDto Solicitante, bool SoyDuenio, DateTime FechaSolicitud, string Mensaje, string Estado, string? MotivoRechazo,
    Guid? ConversacionId, DateTime? FechaAceptacionUtc, bool ConfirmadaPorDuenio, bool ConfirmadaPorSolicitante,
    DateTime? FechaCierreUtc, DateTime? CierreAutomaticoUtc, bool PuedoCalificar, bool EnEspera,
    IReadOnlyList<PublicacionResumenDto> Ofrecidas, decimal? PrecioPublicadoCop, decimal? PrecioPropuestoCop,
    bool MeTocaResponder, int Contraofertas, int ContraofertasRestantes, bool PublicacionAceptaTrueke,
    // Fotos de la entrega que adjuntaron las partes (se ven con GET /solicitudes/{id}/evidencias).
    int Evidencias = 0,
    // Trueke con dinero: monto que se suma a los objetos y quién lo paga (true = quien solicita, al dueño). Se paga entre las partes.
    decimal? ComplementoCop = null, bool? ComplementoLoPagaSolicitante = null,
    // Unidades de la propuesta vigente (1 salvo en una publicación con existencias; ahí el precio de la propuesta es por unidad).
    int Cantidad = 1, bool PublicacionConExistencias = false,
    // Ajuste de una venta ya aceptada: lo que propone una parte (unidades totales y/o precio por unidad) mientras la otra responde.
    bool AjusteEnCurso = false, int? AjusteCantidad = null, decimal? AjustePrecioCop = null, bool AjustePropuestoPorMi = false, int AjustesRestantes = 0,
    // La publicación es mercancía nueva: una venta suya da 1 Eco-Punto (no los 5 de una compra de segunda mano).
    bool PublicacionEsMercanciaNueva = false);

/// <summary>Lo que se ofrece a cambio en un trueke: datos que ya son públicos en el catálogo.</summary>
public sealed record PublicacionResumenDto(Guid Id, string Titulo, string? Foto, string Condicion, string Estado, bool EsMercanciaNueva = false);

public sealed class NoConcretadaRequest
{
    [Required, StringLength(300, MinimumLength = 3)] public string Motivo { get; init; } = "";
}

public sealed class CalificarRequest
{
    [Range(1, 5)] public int Estrellas { get; init; }
    [MaxLength(300)] public string? Comentario { get; init; }
}

/// <summary>Reseña pública. Comentario es null si la moderación lo ocultó (las estrellas siguen contando).</summary>
public sealed record CalificacionDto(Guid Id, PerfilPublicoDto Autor, int Estrellas, string? Comentario, DateTime FechaUtc);

/// <summary>Foto de perfil que el detector dejó en duda: la aprueba o la rechaza un moderador.</summary>
public sealed record FotoEnRevisionDto(Guid UsuarioId, string NombreCompleto, string FotoUrl, DateTime DesdeUtc);
/// <summary>La cola (hasta 100, las más antiguas primero), su total, cuántas fotos anteriores a la regla faltan por revisar y si el detector funciona en este servidor.</summary>
public sealed record FotosEnRevisionDto(IReadOnlyList<FotoEnRevisionDto> Items, int Total, int SinRevisar, bool DetectorDisponible);

/// <param name="FotoUrl">Foto de perfil, para compararla con la del documento.</param>
public sealed record VerificacionPendienteDto(Guid UsuarioId, string NombreCompleto, string Correo, string DocumentoUrl, DateTime FechaRegistro,
    string? FotoUrl = null);

/// <summary>Quien publica, con lo que ayuda a decidir (antigüedad e identidad).</summary>
public sealed record AutorEnRevisionDto(Guid Id, string NombreCompleto, string? FotoUrl, DateTime FechaRegistro, bool IdentidadVerificada);
/// <summary>Publicación que espera revisión previa, con las señales que la mandaron ahí.</summary>
public sealed record PublicacionEnRevisionDto(Guid Id, string Titulo, string Descripcion, string Condicion, string? DetalleCondicion,
    string Categoria, string Modo, decimal? PrecioReferenciaCop, bool AceptaTrueke, string Localidad, string Municipio,
    IReadOnlyList<string> Imagenes, AutorEnRevisionDto Autor, int PuntajeRiesgo, IReadOnlyList<string> Motivos, DateTime DesdeUtc,
    bool EsMercanciaNueva = false);
/// <summary>La fila (hasta 100: primero las de más riesgo y luego las más antiguas) y su total.</summary>
public sealed record PublicacionesEnRevisionDto(IReadOnlyList<PublicacionEnRevisionDto> Items, int Total);
/// <summary>
/// Cuántas cosas esperan a un moderador, por pestaña del panel (insignias y correo resumen). Fundaciones y empresas
/// las revisa solo el SuperUsuario: para un Administrador van en 0.
/// </summary>
public sealed record PendientesModeracionDto(int Publicaciones, int Denuncias, int Apelaciones, int Fotos, int Verificaciones,
    int Negocios, int Pqr, int Pagos, int Facturas, int Menores, int Fundaciones, int Empresas, int MensajesMarcados)
{
    public int Total => Publicaciones + Denuncias + Apelaciones + Fotos + Verificaciones + Negocios + Pqr + Pagos + Facturas + Menores
        + Fundaciones + Empresas + MensajesMarcados;

    internal static PendientesModeracionDto Desde(Datos.Repositorios.ConteoPendientesModeracion c, bool esSuperUsuario)
        => new(c.Publicaciones, c.Denuncias, c.Apelaciones, c.Fotos, c.Verificaciones, c.Negocios, c.Pqr, c.Pagos, c.Facturas, c.Menores,
            esSuperUsuario ? c.Fundaciones : 0, esSuperUsuario ? c.Empresas : 0, c.MensajesMarcados);

    internal string Firma() => $"{Publicaciones}|{Denuncias}|{Apelaciones}|{Fotos}|{Verificaciones}|{Negocios}|{Pqr}|{Pagos}|{Facturas}|{Menores}|{Fundaciones}|{Empresas}|{MensajesMarcados}";

    /// <summary>Una línea por categoría con pendientes (para el correo resumen).</summary>
    internal IEnumerable<string> Lineas()
    {
        (int N, string Uno, string Varios)[] filas =
        [
            (Publicaciones, "1 publicación por aprobar", "publicaciones por aprobar"),
            (Denuncias, "1 contenido denunciado", "contenidos denunciados"),
            (Apelaciones, "1 apelación de una decisión", "apelaciones de decisiones"),
            (Fotos, "1 foto de perfil por revisar", "fotos de perfil por revisar"),
            (Verificaciones, "1 verificación de identidad", "verificaciones de identidad"),
            (Negocios, "1 NIT de negocio por verificar", "NIT de negocios por verificar"),
            (Pqr, "1 PQRS abierta", "PQRS abiertas"),
            (Pagos, "1 pago que requiere revisión", "pagos que requieren revisión"),
            (Facturas, "1 factura por emitir", "facturas por emitir"),
            (Menores, "1 cuenta con posible menor de edad", "cuentas con posible menor de edad"),
            (Fundaciones, "1 fundación por verificar", "fundaciones por verificar"),
            (Empresas, "1 empresa por verificar", "empresas por verificar"),
            (MensajesMarcados, "1 mensaje del chat marcado por el filtro", "mensajes del chat marcados por el filtro"),
        ];
        return filas.Where(f => f.N > 0).Select(f => f.N == 1 ? $"• {f.Uno}" : $"• {f.N} {f.Varios}");
    }
}

/// <summary>Mensaje del chat que el filtro automático marcó y nadie ha revisado.</summary>
public sealed record MensajeMarcadoDto(Guid MensajeId, Guid ConversacionId, Guid AutorId, string Autor, string Texto, bool TieneFoto,
    string Motivo, DateTime MarcadoUtc);
public sealed record ParticipanteChatDto(Guid Id, string NombreCompleto);
/// <summary>Un mensaje del contexto. El moderador ve también el texto de los ocultos (con <c>Oculto</c> en true).</summary>
public sealed record MensajeContextoDto(Guid Id, Guid AutorId, string Texto, string? FotoUrl, DateTime FechaUtc, bool Oculto,
    string? MotivoRevision, bool EsElRevisado);
/// <summary>Los mensajes de alrededor de uno marcado o denunciado: solo se entregan para ese mensaje y quedan en la auditoría.</summary>
public sealed record ContextoChatDto(Guid MensajeId, Guid ConversacionId, string? Publicacion, IReadOnlyList<ParticipanteChatDto> Participantes,
    IReadOnlyList<MensajeContextoDto> Mensajes, bool MarcaPendiente, int Denuncias);

public enum AccionMensajeMarcadoDto { Descartar = 1, Ocultar = 2 }

public sealed class ResolverMensajeMarcadoRequest
{
    /// <summary>Descartar: la marca no era un problema. Ocultar: el mensaje deja de verse en el chat y su autor recibe un aviso.</summary>
    [EnumDataType(typeof(AccionMensajeMarcadoDto))] public AccionMensajeMarcadoDto Accion { get; init; }
    [StringLength(300, MinimumLength = 3)] public string? Nota { get; init; }
}

public sealed class AprobarPublicacionesRequest
{
    [Required, MinLength(1), MaxLength(50)] public List<Guid> Ids { get; init; } = [];
}

/// <summary>Un movimiento del historial de Eco-Puntos: Puntos es positivo si se ganaron y negativo si se gastaron.</summary>
public sealed record MovimientoEcoPuntosDto(Guid Id, string Concepto, int Puntos, string? Detalle, Guid? ReferenciaId, int SaldoResultante, DateTime FechaUtc);

/// <summary>Filtros del panel de impacto. La localidad debe ser una de <see cref="ImpactoDto.LocalidadesDisponibles"/>.</summary>
public sealed class FiltroImpactoRequest
{
    [EnumDataType(typeof(PeriodoImpactoDto))] public PeriodoImpactoDto Periodo { get; init; }
    [EnumDataType(typeof(ModoDto))] public ModoDto? Modo { get; init; }
    [RegularExpression(FormatosUbicacion.Municipio, ErrorMessage = "El municipio no es válido.")] public string? MunicipioCodigo { get; init; }
    [StringLength(60)] public string? Localidad { get; init; }
}

/// <summary>
/// Página de impacto (pública): objetos que cambiaron de manos en intercambios que ambas partes confirmaron. Sin datos de
/// personas. Kilos y CO₂ son estimaciones con la metodología <see cref="VersionMetodologia"/> (factores en Factores).
/// </summary>
/// <param name="ObjetosConNuevoHogar">Objetos entregados (un trueke con objetos suma cada uno).</param>
/// <param name="Truekes">Intercambios completados por modo (los de Compras y Donaciones igual).</param>
/// <param name="EsteMes">Intercambios del mes en curso con los mismos filtros de modo y localidad.</param>
/// <param name="KgDeclarados">Parte de los kilos que declaró quien publicó; el resto es el peso típico de la categoría.</param>
/// <param name="Reservado">El filtro por localidad tiene menos de 3 intercambios: no se muestra para no revelar quién participó.</param>
public sealed record ImpactoDto(int ObjetosConNuevoHogar, int Truekes, int Compras, int Donaciones, int PersonasQueIntercambiaron,
    int EsteMes, IReadOnlyList<ImpactoLocalidadDto> LocalidadesMasActivas, DateTime CalculadoUtc,
    decimal KgReutilizados, decimal KgCo2Evitado, decimal KgDeclarados, int Intercambios, bool Reservado, string VersionMetodologia,
    string Periodo, string? Modo, string? MunicipioCodigo, string? Localidad,
    IReadOnlyList<ImpactoMaterialDto> PorMaterial, IReadOnlyList<FactorImpactoDto> Factores, IReadOnlyList<PesoCategoriaDto> PesosPorCategoria,
    IReadOnlyList<ImpactoLocalidadDto> LocalidadesDisponibles, IReadOnlyList<MetaComunitariaDto>? Metas = null);

/// <summary>
/// Meta mensual de una localidad con su avance del mes en curso (hora de Colombia). Con menos de 3 intercambios en el mes,
/// el avance queda reservado (KgEsteMes y Porcentaje en null) para que no se pueda adivinar quién participó.
/// </summary>
public sealed record MetaComunitariaDto(Guid Id, string Localidad, string Municipio, string MunicipioCodigo, decimal MetaKg,
    decimal? KgEsteMes, int? Porcentaje, bool Reservado);

public sealed class GuardarMetaComunitariaRequest
{
    /// <summary>Una de LocalidadesDisponibles de /impacto (las que ya tienen al menos 3 intercambios).</summary>
    [Required, StringLength(60, MinimumLength = 2)] public string Localidad { get; init; } = "";
    [StringLength(5, MinimumLength = 5)] public string? MunicipioCodigo { get; init; }
    [Range(10, 100_000)] public decimal MetaKg { get; init; }
}
public sealed record ImpactoLocalidadDto(string Localidad, string Municipio, int Intercambios, string MunicipioCodigo = "");
public sealed record ImpactoMaterialDto(string Material, int Objetos, decimal Kg, decimal KgCo2);
/// <summary>kg de CO₂e evitados por kg reutilizado de un material, con su fuente y versión (se publica para que sea verificable).</summary>
public sealed record FactorImpactoDto(string Material, decimal KgCo2PorKg, string Fuente, string Version);
/// <summary>Peso y material que se asumen para un objeto de la categoría cuando quien publica no los declara.</summary>
public sealed record PesoCategoriaDto(string Categoria, decimal KgPorObjeto, string Material);
/// <summary>Ayuda al publicar: un objeto común con su peso y material.</summary>
public sealed record ObjetoTipicoDto(string Nombre, decimal Kg, string Material, int CategoriaId);

public sealed class ActualizarFactorImpactoRequest
{
    [Range(0, 100)] public decimal KgCo2PorKg { get; init; }
    [Required, StringLength(300, MinimumLength = 3)] public string Fuente { get; init; } = "";
    /// <summary>Versión nueva de la metodología (por ejemplo 2.1.0): los registros ya hechos conservan la anterior.</summary>
    [Required, RegularExpression(@"^\d{1,3}\.\d{1,3}\.\d{1,3}$", ErrorMessage = "La versión debe tener el formato 2.1.0.")] public string Version { get; init; } = "";
}

/// <summary>Impacto estimado de los intercambios completados de una persona (entregó o recibió). Solo totales.</summary>
public sealed record ImpactoPersonalDto(int Objetos, decimal KgReutilizados, decimal KgCo2Evitado);

public sealed record EcoPuntosResumenDto(int Saldo, decimal Reputacion, int TransaccionesConPuntosEnUltimas24h, int TransaccionesConPuntosRestantes,
    string TipoCuenta, DateTime? PlanVigenteHasta, int DestacadosGratisRestantes, int MaxPublicacionesActivas, int DescuentoPlanPorcentaje,
    DateTime? ProximaRecargaDestacadosUtc = null, bool PruebaPremiumDisponible = false, bool EnPruebaPremium = false,
    NivelEcoPuntosDto? Nivel = null);

/// <summary>
/// Nivel propio (solo lo ve su dueño): PuntosParticipacion es lo ganado participando, sin lo recargado.
/// SiguienteNivel y PuntosSiguienteNivel son null en el nivel más alto; Progreso va de 0 a 100 dentro del nivel actual.
/// </summary>
public sealed record NivelEcoPuntosDto(string Nombre, int PuntosParticipacion, int PuntosMinimosNivel, string? SiguienteNivel,
    int? PuntosSiguienteNivel, int Progreso);

/// <summary>Un nivel de la tabla pública: desde cuántos puntos ganados participando se alcanza.</summary>
public sealed record NivelPoliticaDto(string Nombre, int PuntosMinimos);

/// <summary>Los precios incluyen IVA: IvaIncluidoCop es la parte del total que corresponde al impuesto.</summary>
/// <summary>Precio de Destacar o Verificar. DescuentoPorcentaje es el del plan; los puntos los elige la persona.</summary>
public sealed record CotizacionDto(int PrecioBaseCop, int DescuentoPorcentaje, int PuntosACanjear, int TotalCop, decimal IvaIncluidoCop,
    int PrecioConPlanCop = 0, int PuntosMaximos = 0, int PuntosParaCubrirTodo = 0, int SaldoEcoPuntos = 0);

public sealed record DatosFacturacionDto(bool Completos, string? TipoDocumento, string? Documento, string? Nombre, string? Correo,
    string? Direccion, string? MunicipioCodigo, string? Municipio);

public sealed record FacturaDto(Guid Id, string Referencia, string Concepto, string Descripcion, DateTime FechaUtc, int TotalCop,
    decimal BaseCop, decimal IvaCop, decimal IvaPorcentaje, string Estado, string? NumeroDian, string? Cufe, DateTime? FechaEmisionUtc,
    string CompradorNombre, string CompradorDocumento, bool? ElegidaANombre, DateTime? FechaEleccionUtc);

/// <summary>Vista de administración: incluye los datos completos del comprador para emitir la factura.</summary>
public sealed record FacturaAdminDto(Guid Id, string Referencia, Guid UsuarioId, string Concepto, string Descripcion, DateTime FechaUtc,
    int TotalCop, decimal BaseCop, decimal IvaCop, decimal IvaPorcentaje, string Estado, string? NumeroDian, string? Cufe,
    DateTime? FechaEmisionUtc, string? CompradorTipoDocumento, string CompradorDocumento, string CompradorNombre, string CompradorCorreo,
    string? CompradorDireccion, string? CompradorMunicipio, bool RequiereNotaCredito, string? NotaInterna,
    bool? ElegidaANombre, DateTime? FechaEleccionUtc, Guid? ReemplazaAId, Guid? ReemplazadaPorId,
    Guid? CorregidaPorId, DateTime? FechaCorreccionUtc, string? MotivoCorreccion);

/// <summary>SuperUsuario: corrige el comprador (pendiente) o reemplaza la factura (emitida). El motivo queda en la auditoría.</summary>
public sealed class CorregirCompradorFacturaRequest
{
    [Required] public DatosFacturacionRequest Comprador { get; init; } = new();
    [Required, StringLength(300, MinimumLength = 10)] public string Motivo { get; init; } = "";
}

public sealed record PqrDto(Guid Id, string Radicado, string Tipo, string Asunto, string Descripcion, string? PagoReferencia, string Estado,
    DateTime FechaUtc, DateTime FechaLimiteUtc, string? Respuesta, DateTime? FechaRespuestaUtc);

public sealed record PqrAdminDto(Guid Id, string Radicado, string Tipo, string Asunto, string Descripcion, string? PagoReferencia, string Estado,
    DateTime FechaUtc, DateTime FechaLimiteUtc, bool Vencida, string? Respuesta, DateTime? FechaRespuestaUtc,
    Guid? UsuarioId, string NombreUsuario, string CorreoUsuario, bool Publica = false);

public sealed record IngresoMesDto(int Anio, int Mes, long AprobadoCop, long ReembolsadoCop, int Pagos);
public sealed record IngresoConceptoDto(string Concepto, long AprobadoCop, long ReembolsadoCop, int Pagos);

/// <summary>
/// Tablero de ingresos. NetoCop = aprobado - reembolsado. IngresoRecurrenteMensualCop = planes vigentes × precio mensual
/// (lo que entra cada mes si todos renuevan).
/// </summary>
public sealed record IngresosDto(DateTime Desde, DateTime Hasta, long AprobadoCop, long ReembolsadoCop, long NetoCop, int Pagos,
    int PremiumVigentes, int EmpresaVigentes, long IngresoRecurrenteMensualCop, int FacturasPendientes, int PqrAbiertas,
    IReadOnlyList<IngresoMesDto> PorMes, IReadOnlyList<IngresoConceptoDto> PorConcepto);

public sealed record PagoIniciadoDto(string Referencia, string Concepto, int MontoCop, long MontoEnCentavos, string Moneda,
    string Proveedor, string? LlavePublica, string? FirmaIntegridad, CotizacionDto? Cotizacion, DateTime ExpiraUtc,
    bool AplicadoConPuntos = false);

public sealed record PagoEstadoDto(string Referencia, string Concepto, int MontoCop, string Estado, DateTime FechaUtc, DateTime? FechaResolucionUtc);

public sealed record GananciaDto(string Modo, int Puntos, decimal Reputacion);
public sealed record PoliticaEcoPuntosDto(
    int PuntosBienvenida, IReadOnlyList<GananciaDto> Ganancias, int MaxTransaccionesConPuntosPorDia, decimal ReputacionMaxima,
    int PrecioDestacarCop, int DuracionDestacadoDias, int PuntosDestacar,
    int PrecioVerificarCop, int PuntosVerificar,
    int PrecioPremiumCop, int DestacadosGratisPremium, int DescuentoPremiumPorcentaje,
    int PrecioEmpresaCop, int DuracionSuscripcionDias,
    int CopPorEcoPunto, int RecargaMinimaCop, int RecargaMaximaCop,
    int PuntosImpulsar, int HorasEntreImpulsos, int DestacadosGratisEmpresa, int DescuentoEmpresaPorcentaje,
    int MaxPublicacionesIndividual, int MaxPublicacionesPremium, int MaxPublicacionesEmpresa, int MaxVentasActivasSinIdentificar,
    int DiasEntreTransaccionesConPuntosMismaPareja, bool PreciosIncluyenIva, decimal IvaPorcentaje,
    int DiasRecordatorioVencimiento = 0, int DiasCicloDestacadosGratis = 0, int MinimoCobroCop = 0,
    int DiasPruebaPremium = 0, int DestacadosGratisPruebaPremium = 0,
    int PrecioPremiumAnualCop = 0, int PrecioEmpresaAnualCop = 0, int DuracionSuscripcionAnualDias = 0,
    IReadOnlyList<PaqueteRecargaDto>? PaquetesRecarga = null,
    int PuntosInvitacion = 0, int MaxInvitacionesRecompensadasPorCiclo = 0, int DiasCicloInvitaciones = 0,
    IReadOnlyList<NivelPoliticaDto>? Niveles = null,
    int PuntosPrimeraPublicacion = 0, int HorasPrimeraPublicacionActiva = 0, int PuntosPerfilCompleto = 0,
    int PuntosCalificacionCincoEstrellas = 0, int PuntosCalificacionCuatroEstrellas = 0, int DiasEntreCalificacionesMismaPareja = 0,
    int PuntosDenunciaConfirmada = 0, int MaxDenunciasRecompensadasPorCiclo = 0, int DiasCicloDenuncias = 0,
    int PuntosVentaMercanciaNueva = 0);

/// <summary>Invita y ganan los dos: el código propio y cuántas invitaciones ya dieron puntos (sin datos de las personas invitadas).</summary>
public sealed record InvitacionDto(string Codigo, int Logradas, int RecompensadasEnCiclo, int MaxPorCiclo, int PuntosPorInvitacion, int DiasCiclo);

/// <summary>Paquete de recarga: pagas MontoCop y recibes Puntos + Bono.</summary>
public sealed record PaqueteRecargaDto(int MontoCop, int Puntos, int Bono);

// ---------- Asistente de ayuda con IA ----------
public enum RolTurnoAsistenteDto { Usuario = 1, Asistente = 2 }

/// <summary>Un turno anterior de la conversación (el historial vive en el navegador; el servidor no lo guarda).</summary>
public sealed class TurnoAsistenteRequest
{
    [EnumDataType(typeof(RolTurnoAsistenteDto))] public RolTurnoAsistenteDto Rol { get; init; }
    [Required, StringLength(1000, MinimumLength = 1)] public string Texto { get; init; } = "";
}

public sealed class PreguntaAsistenteRequest
{
    [Required, StringLength(500, MinimumLength = 2)] public string Pregunta { get; init; } = "";
    [MaxLength(10)] public IReadOnlyList<TurnoAsistenteRequest> Historial { get; init; } = [];
}

/// <summary>Ruta interna de la app (siempre de una lista permitida) para el botón de la respuesta.</summary>
public sealed record EnlaceAsistenteDto(string Texto, string Ruta);

/// <summary>Texto plano: el front nunca lo pinta como HTML.</summary>
public sealed record RespuestaAsistenteDto(string Texto, IReadOnlyList<EnlaceAsistenteDto> Enlaces);

// ---------------- Fundaciones verificadas ----------------
public enum EstadoFundacionDto { Pendiente = 1, Aprobada = 2, Rechazada = 3, Retirada = 4 }

/// <summary>
/// Solicitud de verificación de una fundación (entidad sin ánimo de lucro). CertificadoUrl = certificado de existencia y
/// representación legal de la Cámara de Comercio subido como Documento (bucket privado; se borra al decidir).
/// </summary>
public sealed class SolicitarFundacionRequest
{
    [Required, StringLength(150, MinimumLength = 3)] public string RazonSocial { get; init; } = "";
    [Required, StringLength(20, MinimumLength = 6)] public string Nit { get; init; } = "";
    [Required, StringLength(600, MinimumLength = 20)] public string Descripcion { get; init; } = "";
    /// <summary>Si el NIT se muestra en la página pública de la fundación.</summary>
    public bool MostrarNit { get; init; }
    [Required, StringLength(500)] public string CertificadoUrl { get; init; } = "";
    /// <summary>Declara que representa legalmente a la fundación o que su representante la autorizó.</summary>
    public bool DeclaroRepresentacion { get; init; }
}

public sealed class EditarFundacionRequest
{
    [Required, StringLength(600, MinimumLength = 20)] public string Descripcion { get; init; } = "";
    public bool MostrarNit { get; init; }
}

public sealed class GuardarNecesidadRequest
{
    [Required, StringLength(100, MinimumLength = 3)] public string Texto { get; init; } = "";
    [Range(1, int.MaxValue)] public int? CategoriaId { get; init; }
    /// <summary>Cantidad aproximada (opcional).</summary>
    [Range(1, 100_000)] public int? Cantidad { get; init; }
    public bool Urgente { get; init; }
    /// <summary>Al editar: corrige lo recibido (una donación puede traer varias unidades). Null = no cambia.</summary>
    [Range(0, 100_000)] public int? Recibidos { get; init; }
    /// <summary>Al editar: true = ya se cubrió; false = volver a abrirla; null = se cubre sola al llegar a la cantidad.</summary>
    public bool? Cubierta { get; init; }
}

/// <param name="Recibidos">Donaciones para esta necesidad que ya se entregaron a la fundación (o lo que la fundación corrigió).</param>
public sealed record NecesidadDto(Guid Id, string Texto, int? CategoriaId, string? Categoria, int? Cantidad, bool Urgente, DateTime FechaUtc,
    int Recibidos = 0, bool Cubierta = false);

/// <summary>SuperUsuario: marca (o quita) el Régimen Tributario Especial con la evidencia que revisó.</summary>
public sealed class RegimenFundacionRequest
{
    public bool Calificada { get; init; }
    [Required, StringLength(300, MinimumLength = 5)] public string Nota { get; init; } = "";
}

/// <summary>Lo que ve la propia cuenta. Motivo = por qué se rechazó o se retiró la verificación.</summary>
public sealed record MiFundacionDto(EstadoFundacionDto Estado, string RazonSocial, string Nit, string Descripcion, bool MostrarNit,
    string? Motivo, DateTime FechaSolicitudUtc, DateTime? FechaDecisionUtc, IReadOnlyList<NecesidadDto> Necesidades);

/// <summary>Tarjeta del listado público. Id = id de la cuenta (sirve también para su perfil y sus publicaciones).</summary>
/// <param name="RegimenTributarioEspecial">Calificada en el Régimen Tributario Especial (no implica que una donación sea deducible).</param>
/// <param name="Abiertas">Sus necesidades sin cubrir (para "Lo que piden las fundaciones").</param>
public sealed record FundacionResumenDto(Guid Id, string Nombre, string? FotoUrl, string Localidad, string Municipio, string Descripcion,
    int Necesidades, int NecesidadesUrgentes, bool RegimenTributarioEspecial = false, IReadOnlyList<NecesidadDto>? Abiertas = null,
    string MunicipioCodigo = "");

/// <summary>Página pública de una fundación verificada. Nit solo si la fundación eligió mostrarlo. Nunca correo ni datos de su representante.</summary>
public sealed record FundacionPublicaDto(Guid Id, string Nombre, string? FotoUrl, string Localidad, string Municipio, string Descripcion,
    string? Nit, DateTime VerificadaDesde, decimal? CalificacionPromedio, int TotalCalificaciones, IReadOnlyList<NecesidadDto> Necesidades,
    bool RegimenTributarioEspecial = false);

/// <summary>Para el SuperUsuario. CertificadoUrl = enlace de lectura que caduca en 5 minutos (solo en las pendientes).</summary>
public sealed record FundacionAdminDto(Guid UsuarioId, string NombreCuenta, string Correo, string RazonSocial, string Nit, string Descripcion,
    EstadoFundacionDto Estado, string? CertificadoUrl, string? Motivo, DateTime FechaSolicitudUtc, DateTime? FechaDecisionUtc,
    bool RegimenTributarioEspecial = false, string? NotaRegimen = null);

// ---------------- Empresas, campañas e informes de impacto ----------------
public enum EstadoEmpresaDto { Pendiente = 1, Aprobada = 2, Rechazada = 3, Retirada = 4 }
public enum RolMiembroEmpresaDto { Admin = 1, Miembro = 2 }

/// <summary>
/// Registro de una empresa (persona jurídica). CertificadoUrl = certificado de existencia y representación legal de la Cámara de
/// Comercio subido como Documento (bucket privado; se borra al decidir). No tiene costo en la plataforma: se acuerda por cotización.
/// </summary>
public sealed class SolicitarEmpresaRequest
{
    [Required, StringLength(150, MinimumLength = 3)] public string RazonSocial { get; init; } = "";
    [Required, StringLength(20, MinimumLength = 6)] public string Nit { get; init; } = "";
    [Required, StringLength(500)] public string CertificadoUrl { get; init; } = "";
    /// <summary>Declara que representa legalmente a la empresa o que su representante la autorizó.</summary>
    public bool DeclaroRepresentacion { get; init; }
}

public sealed class CrearInvitacionEmpresaRequest
{
    [EnumDataType(typeof(RolMiembroEmpresaDto))] public RolMiembroEmpresaDto Rol { get; init; } = RolMiembroEmpresaDto.Miembro;
}

public sealed class UnirseEmpresaRequest
{
    /// <summary>El código del enlace de invitación.</summary>
    [Required, StringLength(64, MinimumLength = 20), RegularExpression("^[A-Za-z0-9_-]+$")] public string Codigo { get; init; } = "";
}

public sealed class CambiarRolMiembroRequest
{
    [EnumDataType(typeof(RolMiembroEmpresaDto))] public RolMiembroEmpresaDto Rol { get; init; }
}

/// <summary>Fechas en días de Colombia (ambos incluidos), hasta 366 días.</summary>
public sealed class GuardarCampanaRequest
{
    [Required, StringLength(100, MinimumLength = 3)] public string Nombre { get; init; } = "";
    public DateOnly Inicio { get; init; }
    public DateOnly Fin { get; init; }
}

/// <summary>Administrador: informe de las campañas de la empresa (o de una) con entregas entre Desde y Hasta (días de Colombia, incluidos).</summary>
public sealed class EmitirInformeRequest
{
    public Guid? CampanaId { get; init; }
    public DateOnly Desde { get; init; }
    public DateOnly Hasta { get; init; }
}

/// <summary>Opcional: foto de la entrega (subida como FotoChat). Solo la ven las dos partes y la administración.</summary>
public sealed class ConfirmarEntregaRequest
{
    [StringLength(500)] public string? FotoEvidenciaUrl { get; init; }
}

public sealed record MiembroEmpresaDto(Guid Id, Guid UsuarioId, string Nombre, string? FotoUrl, RolMiembroEmpresaDto Rol, DateTime? FechaIngresoUtc, bool SoyYo);
/// <summary>Invitación sin usar. El código solo se ve una vez, al crearla.</summary>
public sealed record InvitacionEmpresaDto(Guid Id, RolMiembroEmpresaDto Rol, DateTime FechaUtc, DateTime? ExpiraUtc, bool Vencida);
/// <summary>Codigo = lo que va en el enlace /empresa/unirse?codigo=… (no se puede volver a consultar).</summary>
public sealed record InvitacionCreadaDto(Guid Id, string Codigo, RolMiembroEmpresaDto Rol, DateTime ExpiraUtc);
/// <param name="Objetos">Objetos ya entregados (con doble confirmación) de publicaciones ligadas a la campaña.</param>
public sealed record CampanaDto(Guid Id, string Nombre, DateOnly Inicio, DateOnly Fin, bool Activa, int Publicaciones, int Objetos, decimal Kg, decimal KgCo2);
public sealed record InformeImpactoDto(Guid Id, Guid? CampanaId, string? Campana, DateOnly Desde, DateOnly Hasta, DateTime EmitidoUtc,
    string Versiones, string Huella);

/// <summary>Lo que ve un miembro. Invitaciones solo para los Admin. Motivo = por qué se rechazó o se retiró la verificación.</summary>
public sealed record MiEmpresaDto(Guid Id, EstadoEmpresaDto Estado, string RazonSocial, string Nit, string? Motivo, DateTime FechaSolicitudUtc,
    DateTime? FechaDecisionUtc, RolMiembroEmpresaDto MiRol, IReadOnlyList<MiembroEmpresaDto> Miembros, IReadOnlyList<InvitacionEmpresaDto> Invitaciones,
    IReadOnlyList<CampanaDto> Campanas, IReadOnlyList<InformeImpactoDto> Informes);

/// <summary>
/// Para la administración. CertificadoUrl (enlace que caduca en 5 minutos) y el correo de quien la registró solo los ve el
/// SuperUsuario, que es quien verifica.
/// </summary>
public sealed record EmpresaAdminDto(Guid Id, string RazonSocial, string Nit, EstadoEmpresaDto Estado, string? CertificadoUrl, string? Motivo,
    DateTime FechaSolicitudUtc, DateTime? FechaDecisionUtc, string Solicitante, string? CorreoSolicitante, int Miembros);
public sealed record EmpresaAdminDetalleDto(EmpresaAdminDto Empresa, IReadOnlyList<CampanaDto> Campanas, IReadOnlyList<InformeImpactoDto> Informes);

/// <summary>Url firmada de corta vida. EsMia = la subió quien consulta.</summary>
public sealed record EvidenciaEntregaDto(Guid Id, string Url, bool EsMia, DateTime FechaUtc);
