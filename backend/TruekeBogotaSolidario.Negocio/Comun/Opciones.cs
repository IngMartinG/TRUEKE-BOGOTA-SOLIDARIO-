using System.ComponentModel.DataAnnotations;

namespace TruekeBogotaSolidario.Negocio.Comun;

public sealed class JwtOpciones
{
    public const string Seccion = "Jwt";
    [Required, MinLength(1)] public string Issuer { get; set; } = "";
    [Required, MinLength(1)] public string Audience { get; set; } = "";
    /// <summary>Mínimo 32 caracteres (256 bits). Nunca se versiona: variable de entorno / Key Vault.</summary>
    [Required, MinLength(32)] public string Key { get; set; } = "";
    /// <summary>Vida del token de acceso. Corta a propósito: la sesión se mantiene con el refresco (cookie HttpOnly).</summary>
    [Range(5, 1440)] public int Minutos { get; set; } = 15;
}

public sealed class SeguridadOpciones
{
    public const string Seccion = "Seguridad";
    [Range(3, 20)] public int MaxIntentosLogin { get; set; } = 5;
    [Range(1, 1440)] public int MinutosBloqueo { get; set; } = 15;
    /// <summary>Cuánto se cachea la validación de sesión (versión de seguridad). Es también el retraso máximo de revocación entre instancias.</summary>
    [Range(0, 3600)] public int SegundosCacheSesion { get; set; } = 30;
    /// <summary>Vida de cada token de refresco (se renueva con cada uso).</summary>
    [Range(1, 90)] public int DiasRefresco { get; set; } = 14;
    /// <summary>Vida máxima absoluta de una sesión aunque se siga usando: luego hay que volver a iniciar sesión.</summary>
    [Range(1, 365)] public int DiasMaximosSesion { get; set; } = 30;
    /// <summary>Si un token recién reemplazado se reusa dentro de esta ventana (dos pestañas refrescando a la vez) se responde 409 sin revocar la familia.</summary>
    [Range(0, 120)] public int SegundosGraciaRefresco { get; set; } = 30;
    /// <summary>Llave AES-256 (32 bytes en base64) para cifrar los secretos de 2FA. Secreto: solo por variable de entorno / Key Vault.</summary>
    public string ClaveCifrado { get; set; } = "";
    /// <summary>Administradores y SuperUsuarios solo pueden usar funciones de administración con una sesión iniciada con 2FA.</summary>
    public bool ExigirDosFactoresModeradores { get; set; } = true;
    /// <summary>Dominios de correo adicionales que no se aceptan al registrarse (además de la lista de correos desechables).</summary>
    public List<string> DominiosCorreoBloqueados { get; set; } = new();
}

public sealed class FacturacionOpciones
{
    public const string Seccion = "Facturacion";
    /// <summary>
    /// "Manual": cada pago aprobado deja una factura "Pendiente"; el equipo la emite en el sistema de facturación
    /// (portal gratuito de la DIAN o un proveedor tecnológico) y registra número y CUFE en el panel. "Simulado" (solo
    /// desarrollo) las marca como emitidas con datos ficticios; el arranque lo rechaza en Producción.
    /// </summary>
    public string Modo { get; set; } = "Manual";
    /// <summary>false si la empresa NO es responsable de IVA (p. ej. régimen simple sin IVA): las facturas salen con IVA 0.</summary>
    public bool ResponsableIva { get; set; } = true;
    [Range(typeof(decimal), "0", "100")] public decimal IvaPorcentaje { get; set; } = 19m;
    public bool EsSimulado => string.Equals(Modo, "Simulado", StringComparison.OrdinalIgnoreCase);
    public decimal IvaEfectivo => ResponsableIva ? IvaPorcentaje : 0m;
}

public sealed class WompiOpciones
{
    public string BaseUrl { get; set; } = "https://production.wompi.co/v1";
    public string LlavePublica { get; set; } = "";
    public string LlavePrivada { get; set; } = "";
    public string SecretoIntegridad { get; set; } = "";
    public string SecretoEventos { get; set; } = "";
}

public sealed class PagosOpciones
{
    public const string Seccion = "Pagos";
    /// <summary>"Wompi" (real) o "Simulado" (solo desarrollo/pruebas; el arranque lo rechaza en Producción).</summary>
    public string Proveedor { get; set; } = "Wompi";
    [Range(5, 1440)] public int MinutosParaExpirarPendientes { get; set; } = 60;
    [Range(10, 3600)] public int SegundosEntreReconciliaciones { get; set; } = 120;
    public WompiOpciones Wompi { get; set; } = new();
    /// <summary>
    /// false = lanzamiento sin cobro: no se inicia ningún pago con dinero (planes, destacar, verificar ni recargas). Lo que
    /// se cubre al 100 % con Eco-Puntos sigue funcionando, y los pagos ya iniciados terminan su curso (webhook y conciliación).
    /// </summary>
    public bool VentasHabilitadas { get; set; } = true;
    public bool EsSimulado => string.Equals(Proveedor, "Simulado", StringComparison.OrdinalIgnoreCase);
    /// <summary>
    /// Los pagos no mueven dinero real: pasarela simulada, ambiente sandbox de Wompi o llaves de prueba. El front lo avisa
    /// para que nadie confunda una demostración con un cobro (ni un beneficio obtenido con tarjeta de prueba con un error).
    /// </summary>
    public bool EsDePrueba => EsSimulado
        || Wompi.BaseUrl.Contains("sandbox", StringComparison.OrdinalIgnoreCase)
        || Wompi.LlavePublica.StartsWith("pub_test_", StringComparison.Ordinal);
}

public sealed class DonacionesOpciones
{
    public const string Seccion = "Donaciones";
    /// <summary>
    /// Enlace externo (https) para aportes con tarjeta: link de pago de Wompi. Vacío = no se ofrece la tarjeta.
    /// Un aporte no da Eco-Puntos ni beneficios, y no es deducible de impuestos.
    /// </summary>
    public string Url { get; set; } = "";
    public bool UrlValida => Url.Length == 0
        || (Uri.TryCreate(Url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps);

    /// <summary>
    /// Llave Bre-B para aportes desde Nequi o cualquier banco, sin comisión (se recomienda la alfanumérica, @…, para no
    /// publicar un celular o una cédula). Vacío = no se ofrece. Sin enlace ni llave, el front no muestra "Apoya el proyecto".
    /// </summary>
    public string LlaveBreB { get; set; } = "";
    public bool LlaveBreBValida => LlaveBreB.Length == 0
        || (LlaveBreB.Trim().Length is >= 3 and <= 64 && LlaveBreB.Trim().All(c => char.IsAsciiLetterOrDigit(c) || c is '@' or '.' or '_' or '-' or '+'));
}

public sealed class UrlsOpciones
{
    public const string Seccion = "Urls";
    /// <summary>URL base del front Angular: los enlaces de los correos apuntan aquí (https obligatorio en Producción).</summary>
    public string Frontend { get; set; } = "http://localhost:4200";
    /// <summary>
    /// URL pública de esta API (p. ej. https://trueke-api.onrender.com). Opcional: la usan los enlaces para compartir
    /// (og:image debe ser absoluta). Vacía = se toma del request (con X-Forwarded-Proto de un proxy confiable).
    /// </summary>
    public string Api { get; set; } = "";
    /// <summary>Hosts https permitidos para imágenes de publicaciones (p. ej. tuproyecto.supabase.co). Vacío = cualquier https.</summary>
    public List<string> HostsPermitidosImagenes { get; set; } = new();
    /// <summary>Hosts https permitidos para documentos de verificación de identidad.</summary>
    public List<string> HostsPermitidosDocumentos { get; set; } = new();
}

/// <summary>
/// Correos para quien dejó de entrar (7, 30, 60 y 90 días; ver PoliticaReactivacion). Apagado por defecto: se enciende con
/// Reactivacion__Habilitada=true cuando el dueño lo decide.
/// </summary>
public sealed class ReactivacionOpciones
{
    public const string Seccion = "Reactivacion";
    public bool Habilitada { get; set; }
    /// <summary>
    /// true (por defecto) = solo a quien dio su consentimiento expreso para novedades (Ley 1581). Ponerlo en false amplía el envío
    /// a todas las cuentas verificadas: hazlo solo cuando la política de datos ya informe este uso y exista el aviso a las cuentas actuales.
    /// </summary>
    public bool SoloConNovedades { get; set; } = true;
    /// <summary>Tope de correos por revisión (cada hora): cuida el límite diario de Brevo, que comparte con los correos de seguridad.</summary>
    [Range(1, 100)] public int MaximoPorEjecucion { get; set; } = 10;
}

public sealed class LegalOpciones
{
    public const string Seccion = "Legal";
    /// <summary>
    /// Versión vigente de la política de tratamiento de datos. Al cambiarla, quien aceptó una anterior debe aceptarla de
    /// nuevo antes de seguir (403 "terminos_desactualizados").
    /// </summary>
    [Required, StringLength(20, MinimumLength = 1)] public string VersionPoliticaDatos { get; set; } = "2026-10-31";
    /// <summary>Versión vigente de los términos de uso (mismo mecanismo que la política).</summary>
    [Required, StringLength(20, MinimumLength = 1)] public string VersionTerminos { get; set; } = "2026-12-01";
    /// <summary>Desde cuándo rigen las versiones vigentes ("yyyy-MM-dd"); se muestra en las páginas legales.</summary>
    [Required, RegularExpression(@"^\d{4}-\d{2}-\d{2}$")] public string FechaVigencia { get; set; } = "2026-10-31";
    /// <summary>Desde cuándo rige la versión vigente de los términos (cambian más seguido que la política de datos).</summary>
    [Required, RegularExpression(@"^\d{4}-\d{2}-\d{2}$")] public string FechaVigenciaTerminos { get; set; } = "2026-12-01";

    // Responsable del tratamiento (Ley 1581, art. 17; Decreto 1377, art. 13). El repositorio es público: estos datos se
    // configuran por variables de entorno (Legal__ResponsableNombre…) y en producción la API no arranca sin ellos. Hoy es
    // una persona natural; cuando exista la sociedad (SAS) se cambian por su razón social, NIT y dirección, sin tocar código.
    /// <summary>Nombre de la persona natural (o razón social) responsable del tratamiento y prestadora del servicio.</summary>
    [StringLength(150)] public string? ResponsableNombre { get; set; }
    /// <summary>Documento del responsable (cédula o NIT). Opcional: si se configura, se muestra en la política y los términos.</summary>
    [StringLength(30)] public string? ResponsableDocumento { get; set; }
    /// <summary>Dirección de notificación y ciudad del responsable (por ejemplo, "Calle 1 # 2-3, Bogotá D.C., Colombia").</summary>
    [StringLength(200)] public string? Domicilio { get; set; }
    /// <summary>Correo de atención al usuario (PQR) que se muestra en los términos y en los correos. Vacío = no se muestra.</summary>
    public string? CorreoContacto { get; set; }
    /// <summary>Teléfono de contacto (obligatorio en producción; puede ser una línea o un WhatsApp de la plataforma).</summary>
    [StringLength(30)] public string? Telefono { get; set; }

    /// <summary>Los datos mínimos para identificar al responsable en la política y los términos (Decreto 1377, art. 13).</summary>
    public bool ResponsableCompleto => !string.IsNullOrWhiteSpace(ResponsableNombre) && !string.IsNullOrWhiteSpace(Domicilio)
        && !string.IsNullOrWhiteSpace(CorreoContacto) && !string.IsNullOrWhiteSpace(Telefono);

    public bool CorreoContactoValido => string.IsNullOrWhiteSpace(CorreoContacto)
        || (CorreoContacto.Length <= 160 && CorreoContacto.IndexOf('@') > 0 && CorreoContacto.IndexOf('@') == CorreoContacto.LastIndexOf('@'));
}

public static class Limites
{
    public const int MaxSolicitudesPendientesPorUsuario = 10;
    public const int MaxPqrPorDia = 5;
    /// <summary>Retracto (Ley 1480, art. 47): 5 días hábiles desde la compra.</summary>
    public const int DiasHabilesRetracto = 5;
    /// <summary>Una misma persona (o IP) solo suma una vista por publicación en esta ventana.</summary>
    public static readonly TimeSpan VentanaVistaUnica = TimeSpan.FromHours(6);
    public const int MaxPagosPendientesPorHora = 5;
    public const int MaxComentariosPorHora = 20;
    /// <summary>Si solo una parte confirmó la entrega, el intercambio se cierra pasados estos días (sin puntos, reputación ni impacto).</summary>
    public const int DiasCierreConUnaConfirmacion = 7;
    /// <summary>Si nadie confirmó la entrega, el acuerdo se da por no concretado pasados estos días.</summary>
    public const int DiasCierreSinConfirmacion = 30;
    /// <summary>A quien no ha confirmado la entrega se le recuerda pasados estos días desde que se aceptó.</summary>
    public const int DiasRecordatorioEntrega = 3;
    /// <summary>Segundo recordatorio: este tiempo antes del cierre automático.</summary>
    public static readonly TimeSpan AnticipacionRecordatorioCierre = TimeSpan.FromDays(1);
}
