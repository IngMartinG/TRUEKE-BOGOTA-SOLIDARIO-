using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Datos.Repositorios;
using TruekeBogotaSolidario.Negocio.Comun;
using TruekeBogotaSolidario.Negocio.Correo;

namespace TruekeBogotaSolidario.Negocio.Servicios;

/// <summary>
/// "Te extrañamos": una secuencia corta de correos (7, 30, 60 y 90 días sin entrar) para quien dejó de usar la plataforma. Cada
/// correo es distinto y trae datos reales (lo nuevo en su localidad, lo que busca, lo que ha logrado la comunidad, sus Eco-Puntos).
/// Después del último no se escribe más hasta que la persona vuelva. Lo llama el mantenimiento periódico.
/// </summary>
public interface IReactivacionService
{
    /// <summary>Envía el siguiente correo a quien ya le toca (como mucho <see cref="ReactivacionOpciones.MaximoPorEjecucion"/>). Devuelve cuántos.</summary>
    Task<int> EnviarAsync();
    /// <summary>Baja con un clic desde el enlace del correo (sin sesión). Idempotente; con una firma inválida responde 400.</summary>
    Task DarDeBajaAsync(Guid usuarioId, string? firma);
    /// <summary>Enlace de baja que va en los correos (página del front, que hace el POST a la API).</summary>
    string EnlaceBajaFront(Guid usuarioId);
}

public sealed class ReactivacionService : IReactivacionService
{
    private const string EnlaceInvalido = "El enlace de baja no es válido.";

    private readonly IUsuarioRepository _usuarios;
    private readonly IRetencionService _retencion;
    private readonly IImpactoService _impacto;
    private readonly IUnidadDeTrabajo _uow;
    private readonly ICorreoSaliente _correo;
    private readonly FirmaBajaRecordatorios _firma;
    private readonly ReactivacionOpciones _o;
    private readonly UrlsOpciones _urls;
    private readonly TimeProvider _reloj;
    private readonly ILogger<ReactivacionService> _log;

    public ReactivacionService(IUsuarioRepository usuarios, IRetencionService retencion, IImpactoService impacto, IUnidadDeTrabajo uow,
        ICorreoSaliente correo, FirmaBajaRecordatorios firma, IOptions<ReactivacionOpciones> o, IOptions<UrlsOpciones> urls,
        TimeProvider reloj, ILogger<ReactivacionService> log)
    {
        _usuarios = usuarios; _retencion = retencion; _impacto = impacto; _uow = uow; _correo = correo; _firma = firma;
        _o = o.Value; _urls = urls.Value; _reloj = reloj; _log = log;
    }

    private DateTime Ahora => _reloj.GetUtcNow().UtcDateTime;
    private string Frontend => _urls.Frontend.TrimEnd('/');

    public string EnlaceBajaFront(Guid usuarioId) => $"{Frontend}/baja-correos?u={usuarioId:N}&t={_firma.Firmar(usuarioId)}";

    /// <summary>Solo si la URL pública de la API está configurada: sin ella el correo lleva solo el enlace visible.</summary>
    private string? EnlaceBajaApi(Guid usuarioId)
        => string.IsNullOrWhiteSpace(_urls.Api) || !_urls.Api.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? null
            : $"{_urls.Api.TrimEnd('/')}/api/v1/auth/baja-recordatorios?u={usuarioId:N}&t={_firma.Firmar(usuarioId)}";

    public async Task DarDeBajaAsync(Guid usuarioId, string? firma)
    {
        if (!_firma.Verificar(usuarioId, firma)) throw new ReglaDeNegocioException(EnlaceInvalido);
        var u = await _usuarios.ObtenerPorIdAsync(usuarioId);
        if (u is null || !u.AvisosReactivacion) return; // idempotente: no revela si la cuenta existe
        u.DarDeBajaRecordatorios();
        await _uow.GuardarCambiosAsync();
        _log.LogInformation("Recordatorios de reactivación apagados por la persona {UsuarioId}", u.Id);
    }

    public async Task<int> EnviarAsync()
    {
        if (!_o.Habilitada) return 0;
        var ahora = Ahora;
        var usuarios = await _usuarios.ListarParaReactivacionAsync(ahora, _o.SoloConNovedades, _o.MaximoPorEjecucion);
        if (usuarios.Count == 0) return 0;

        // Primero se marca y se guarda: si algo falla después, el correo nunca se repite.
        var pendientes = usuarios.Select(u => (Usuario: u, Paso: u.ReactivacionEnviados, Dias: (int)(ahora - u.InactivaDesdeUtc).TotalDays)).ToList();
        foreach (var p in pendientes) p.Usuario.MarcarReactivacionEnviada(ahora);
        await _uow.GuardarCambiosAsync();

        var impacto = await ImpactoAsync();
        var enviados = 0;
        foreach (var (u, paso, dias) in pendientes)
        {
            try
            {
                var novedades = paso < 2 ? await _retencion.NovedadesParaAsync(u, ahora.AddDays(-30), ahora) : [];
                var mensaje = Redactar(u, paso, dias, novedades, impacto);
                _correo.Encolar(mensaje with { EnlaceBaja = EnlaceBajaApi(u.Id) });
                enviados++;
            }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "No se pudo armar el correo de reactivación de {UsuarioId}", u.Id);
            }
        }
        if (enviados > 0) _log.LogInformation("Correos de reactivación enviados: {Total}", enviados);
        return enviados;
    }

    private async Task<string?> ImpactoAsync()
    {
        try
        {
            var i = await _impacto.ObtenerAsync();
            if (i.ObjetosConNuevoHogar <= 0) return null;
            var co2 = i.KgCo2Evitado > 0 ? $" y evitado cerca de {Math.Round(i.KgCo2Evitado).ToString("N0", new CultureInfo("es-CO"))} kg de CO₂" : "";
            return $"Entre todos ya hemos dado un nuevo hogar a {i.ObjetosConNuevoHogar.ToString("N0", new CultureInfo("es-CO"))} objetos{co2}.";
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "No se pudo leer el impacto para el correo de reactivación");
            return null;
        }
    }

    /// <summary>El texto de cada correo de la secuencia. <paramref name="paso"/> es cuántos recibió antes: 0 = 7 días, 1 = 30, 2 = 60, 3 = 90.</summary>
    internal MensajeCorreo Redactar(Usuario u, int paso, int dias, IReadOnlyList<string> novedades, string? impacto)
    {
        var nombre = Mapeos.NombrePublico(u.NombreCompleto);
        var saludo = $"Hola {nombre}:";
        var puntos = u.SaldoEcoPuntos > 0 ? $"Tus {u.SaldoEcoPuntos.ToString("N0", new CultureInfo("es-CO"))} Eco-Puntos siguen guardados: no se vencen." : null;
        var boton = ("Ver qué hay cerca de ti", $"{Frontend}/explorar");
        const string pie = "Recibes este correo porque tienes una cuenta en Trueke Bogotá Solidario. Puedes elegir qué correos recibes en Cuenta → Avisos.";
        var baja = ("Dejar de recibir estos recordatorios", EnlaceBajaFront(u.Id));

        string asunto;
        var parrafos = new List<string>();
        switch (paso)
        {
            case 0:
                asunto = $"{nombre}, tu comunidad sigue en movimiento 🌱";
                parrafos.Add($"Hace {dias} días que no pasas por Trueke Bogotá Solidario, y en tu comunidad siguen pasando cosas buenas: cada objeto que cambia de manos es uno menos en la basura.");
                parrafos.AddRange(novedades);
                if (impacto is not null) parrafos.Add(impacto);
                if (puntos is not null) parrafos.Add(puntos);
                break;
            case 1:
                asunto = "Esto pasó en Bogotá mientras no estabas";
                parrafos.Add($"Llevas {dias} días sin entrar, y la economía circular de Bogotá no se detuvo.");
                if (impacto is not null) parrafos.Add(impacto);
                parrafos.AddRange(novedades);
                parrafos.Add("Un objeto que ya no usas puede ser justo lo que otra persona busca. Publicarlo toma un par de minutos y le ahorra un residuo a la ciudad.");
                if (puntos is not null) parrafos.Add(puntos);
                break;
            case 2:
                if (u.BonoRegresoOtorgado)
                {
                    asunto = $"{nombre}, tus Eco-Puntos te esperan";
                    parrafos.Add($"Han pasado {dias} días desde tu último ingreso. Tu cuenta sigue lista para cuando quieras volver.");
                }
                else
                {
                    asunto = $"{nombre}, te regalamos {PoliticaEcoPuntos.PuntosBonoRegreso} Eco-Puntos por volver";
                    parrafos.Add($"Han pasado {dias} días desde tu último ingreso y queremos darte la bienvenida de vuelta: al iniciar sesión te acreditamos {PoliticaEcoPuntos.PuntosBonoRegreso} Eco-Puntos.");
                    parrafos.Add("El regalo es de una sola vez por cuenta y llega solo al volver a iniciar sesión. Puedes usarlo, por ejemplo, para impulsar una publicación.");
                }
                if (puntos is not null) parrafos.Add(puntos);
                if (impacto is not null) parrafos.Add(impacto);
                break;
            default:
                asunto = $"¿Seguimos en contacto, {nombre}?";
                parrafos.Add($"Hace {dias} días que no te vemos por aquí, así que este es el último recordatorio: no te escribiremos más por este motivo.");
                parrafos.Add("Tu cuenta sigue activa y, cuando quieras volver, todo estará donde lo dejaste. Gracias por haber sido parte de esta comunidad.");
                if (puntos is not null) parrafos.Add(puntos);
                break;
        }
        return PlantillaCorreo.Crear(u.Correo, asunto, saludo, parrafos, boton, pie, baja);
    }
}
