using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TruekeBogotaSolidario.Datos.Contexto;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Negocio.Correo;
using TruekeBogotaSolidario.Negocio.Servicios;
using TruekeBogotaSolidario.Pruebas.Infraestructura;

namespace TruekeBogotaSolidario.Pruebas.Integracion;

/// <summary>
/// "Te extrañamos": secuencia de 4 correos (7, 30, 60 y 90 días sin entrar), tope, bono de regreso de una sola vez, consentimiento
/// (Ley 1581) y baja de un clic sin sesión.
/// </summary>
public partial class ReactivacionTests : IClassFixture<FabricaApi>
{
    private readonly RelojFalso _reloj = new();
    private readonly WebApplicationFactory<Program> _f;
    private readonly WebApplicationFactory<Program> _fConsentimiento;

    public ReactivacionTests(FabricaApi fabrica)
    {
        WebApplicationFactory<Program> Con(bool soloConNovedades) => fabrica.WithWebHostBuilder(b =>
        {
            b.UseSetting("Reactivacion:Habilitada", "true");
            b.UseSetting("Reactivacion:SoloConNovedades", soloConNovedades ? "true" : "false");
            b.UseSetting("Reactivacion:MaximoPorEjecucion", "100");
            b.UseSetting("Urls:Api", "https://api.trueke.test");
            b.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<TimeProvider>(_reloj)));
        });
        _f = Con(soloConNovedades: false);
        _fConsentimiento = Con(soloConNovedades: true);
    }

    [GeneratedRegex(@"baja-correos\?u=([0-9a-f]{32})&t=([A-Za-z0-9_-]+)")]
    private static partial Regex EnlaceDeBaja();

    private static async Task EnviarAsync(WebApplicationFactory<Program> f)
    {
        using var scope = f.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IReactivacionService>().EnviarAsync();
    }

    private static IReadOnlyList<MensajeCorreo> Reactivacion(WebApplicationFactory<Program> f, string correo)
        => Api.Correos(f).Para(correo).Where(m => m.Texto.Contains("baja-correos?u=", StringComparison.Ordinal)).ToList();

    private static async Task<Usuario> UsuarioAsync(WebApplicationFactory<Program> f, Guid id)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TruekeDbContext>();
        return await db.Usuarios.AsNoTracking().Include(u => u.MovimientosEcoPuntos).SingleAsync(u => u.Id == id);
    }

    [Fact]
    public async Task Llegan_cuatro_correos_a_los_7_30_60_y_90_dias_y_despues_ninguno_mas()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "inactivoSecuencia");

        _reloj.Avanzar(TimeSpan.FromDays(6));
        await EnviarAsync(_f);
        Assert.Empty(Reactivacion(_f, s.Usuario.Correo)); // antes de los 7 días no se escribe

        _reloj.Avanzar(TimeSpan.FromDays(2));
        await EnviarAsync(_f);
        var primero = Assert.Single(Reactivacion(_f, s.Usuario.Correo));
        Assert.Contains("tu comunidad sigue en movimiento", primero.Asunto);
        Assert.Matches("Hace [78] días", primero.Texto); // el reloj falso arranca unos milisegundos antes del registro: 8 días menos un instante
        await EnviarAsync(_f);
        Assert.Single(Reactivacion(_f, s.Usuario.Correo)); // en la misma revisión (o la siguiente hora) no se repite

        _reloj.Avanzar(TimeSpan.FromDays(25)); // día 33
        await EnviarAsync(_f);
        Assert.Equal("Esto pasó en Bogotá mientras no estabas", Reactivacion(_f, s.Usuario.Correo)[1].Asunto);

        _reloj.Avanzar(TimeSpan.FromDays(33)); // día 66
        await EnviarAsync(_f);
        var tercero = Reactivacion(_f, s.Usuario.Correo)[2];
        Assert.Contains($"te regalamos {Datos.Common.PoliticaEcoPuntos.PuntosBonoRegreso} Eco-Puntos por volver", tercero.Asunto);

        _reloj.Avanzar(TimeSpan.FromDays(34)); // día 100
        await EnviarAsync(_f);
        var cuarto = Reactivacion(_f, s.Usuario.Correo)[3];
        Assert.Contains("¿Seguimos en contacto", cuarto.Asunto);
        Assert.Contains("último recordatorio", cuarto.Texto);

        _reloj.Avanzar(TimeSpan.FromDays(400)); // el tope: nunca un quinto
        await EnviarAsync(_f);
        Assert.Equal(4, Reactivacion(_f, s.Usuario.Correo).Count);
    }

    [Fact]
    public async Task Cada_correo_trae_el_enlace_de_baja_y_las_cabeceras_de_un_clic()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "inactivoCabeceras");
        _reloj.Avanzar(TimeSpan.FromDays(8));
        await EnviarAsync(_f);

        var m = Assert.Single(Reactivacion(_f, s.Usuario.Correo));
        var enlace = EnlaceDeBaja().Match(m.Texto);
        Assert.True(enlace.Success);
        Assert.Equal(s.Usuario.Id, Guid.ParseExact(enlace.Groups[1].Value, "N"));
        Assert.Contains("Dejar de recibir estos recordatorios", m.Html);
        Assert.StartsWith($"https://api.trueke.test/api/v1/auth/baja-recordatorios?u={s.Usuario.Id:N}&t=", m.EnlaceBaja);
    }

    [Fact]
    public async Task Volver_a_entrar_reinicia_la_secuencia_y_el_bono_de_regreso_se_da_una_sola_vez()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "regresaDosVeces");
        var token = s.Token; // se usa el de ahora: el login de abajo se emite con el reloj falso (adelantado)
        var cliente = Api.ConToken(_f, token);

        // Recibe los tres primeros (el tercero promete el bono) y vuelve
        foreach (var dias in new[] { 8, 25, 33 }) { _reloj.Avanzar(TimeSpan.FromDays(dias)); await EnviarAsync(_f); }
        Assert.Equal(3, Reactivacion(_f, s.Usuario.Correo).Count);
        var antes = (await UsuarioAsync(_f, s.Usuario.Id)).SaldoEcoPuntos;
        var login = await _f.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { correo = s.Usuario.Correo, clave = Api.ClaveValida });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var u = await UsuarioAsync(_f, s.Usuario.Id);
        Assert.Equal(antes + Datos.Common.PoliticaEcoPuntos.PuntosBonoRegreso, u.SaldoEcoPuntos);
        Assert.Contains(u.MovimientosEcoPuntos, m => m.Concepto == ConceptoEcoPuntos.BonoRegreso);
        Assert.Equal(0, u.ReactivacionEnviados); // la secuencia vuelve a empezar
        Assert.True(u.BonoRegresoOtorgado);
        var avisos = (await cliente.GetFromJsonAsync<JsonElement>("/api/v1/notificaciones")).GetProperty("items").EnumerateArray()
            .Count(n => n.GetProperty("mensaje").GetString()!.Contains("de vuelta"));
        Assert.Equal(1, avisos);

        // Se va otra vez: el tercer correo ya no promete puntos y volver no los repite
        foreach (var dias in new[] { 8, 25, 33 }) { _reloj.Avanzar(TimeSpan.FromDays(dias)); await EnviarAsync(_f); }
        var segundoTercero = Reactivacion(_f, s.Usuario.Correo)[5];
        Assert.DoesNotContain("regalamos", segundoTercero.Asunto);
        Assert.DoesNotContain("acreditamos", segundoTercero.Texto);
        (await _f.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { correo = s.Usuario.Correo, clave = Api.ClaveValida })).EnsureSuccessStatusCode();
        Assert.Equal(u.SaldoEcoPuntos, (await UsuarioAsync(_f, s.Usuario.Id)).SaldoEcoPuntos);
    }

    [Fact]
    public async Task Quien_vuelve_antes_del_tercer_correo_no_recibe_el_bono()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "regresaPronto");
        _reloj.Avanzar(TimeSpan.FromDays(8));
        await EnviarAsync(_f);
        var antes = (await UsuarioAsync(_f, s.Usuario.Id)).SaldoEcoPuntos;
        (await _f.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { correo = s.Usuario.Correo, clave = Api.ClaveValida })).EnsureSuccessStatusCode();
        var u = await UsuarioAsync(_f, s.Usuario.Id);
        Assert.Equal(antes, u.SaldoEcoPuntos);
        Assert.False(u.BonoRegresoOtorgado);
        Assert.Equal(0, u.ReactivacionEnviados);
    }

    [Fact]
    public async Task Sin_consentimiento_de_novedades_no_se_envia_y_al_darlo_si()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "sinConsentimiento");
        _reloj.Avanzar(TimeSpan.FromDays(8));
        await EnviarAsync(_fConsentimiento);
        Assert.Empty(Reactivacion(_f, s.Usuario.Correo));

        var r = await Api.ConToken(_f, s.Token).PutAsJsonAsync("/api/v1/usuarios/yo/preferencias-avisos",
            new { intercambios = true, mensajes = true, planes = true, novedades = true, resumenSemanal = false });
        r.EnsureSuccessStatusCode();
        await EnviarAsync(_fConsentimiento);
        Assert.Single(Reactivacion(_f, s.Usuario.Correo));
    }

    [Fact]
    public async Task La_baja_de_un_clic_funciona_sin_sesion_y_se_puede_volver_a_activar()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "seDaDeBaja");
        _reloj.Avanzar(TimeSpan.FromDays(8));
        await EnviarAsync(_f);
        var enlace = EnlaceDeBaja().Match(Assert.Single(Reactivacion(_f, s.Usuario.Correo)).Texto);
        var (u, t) = (enlace.Groups[1].Value, enlace.Groups[2].Value);
        var anonimo = _f.CreateClient();

        // Firma falsa, o de otra cuenta: 400 y no cambia nada
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.PostAsync($"/api/v1/auth/baja-recordatorios?u={u}&t={t}x", null)).StatusCode);
        var otra = await Api.RegistrarSesionSinFotoAsync(_f, "otraPersona");
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.PostAsync($"/api/v1/auth/baja-recordatorios?u={otra.Usuario.Id:N}&t={t}", null)).StatusCode);
        Assert.True((await UsuarioAsync(_f, otra.Usuario.Id)).AvisosReactivacion);

        // Con la firma correcta: 204, también al repetirlo (el POST de un clic de Gmail puede llegar dos veces)
        Assert.Equal(HttpStatusCode.NoContent, (await anonimo.PostAsync($"/api/v1/auth/baja-recordatorios?u={u}&t={t}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await anonimo.PostAsync($"/api/v1/auth/baja-recordatorios?u={u}&t={t}", null)).StatusCode);
        Assert.False((await UsuarioAsync(_f, s.Usuario.Id)).AvisosReactivacion);

        _reloj.Avanzar(TimeSpan.FromDays(30));
        await EnviarAsync(_f);
        Assert.Single(Reactivacion(_f, s.Usuario.Correo)); // ya no llega el siguiente

        // Cuenta → Avisos lo muestra apagado y permite encenderlo de nuevo
        var cliente = Api.ConToken(_f, s.Token);
        Assert.False((await cliente.GetFromJsonAsync<JsonElement>("/api/v1/usuarios/yo/preferencias-avisos")).GetProperty("recordatorios").GetBoolean());
        var r = await cliente.PutAsJsonAsync("/api/v1/usuarios/yo/preferencias-avisos",
            new { intercambios = true, mensajes = true, planes = true, novedades = false, resumenSemanal = false, recordatorios = true });
        Assert.True((await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recordatorios").GetBoolean());
        await EnviarAsync(_f);
        Assert.Equal(2, Reactivacion(_f, s.Usuario.Correo).Count);
    }

    [Fact]
    public async Task No_se_escribe_a_cuentas_sin_el_correo_verificado()
    {
        var correo = $"sinVerificar-{Guid.NewGuid():N}@trueke.test";
        var r = await _f.CreateClient().PostAsJsonAsync("/api/v1/auth/registrar", new
        {
            nombreCompleto = "Sin Verificar", localidad = "Chapinero", correo, clave = Api.ClaveValida,
            fechaNacimiento = Api.FechaNacimientoAdulta, aceptoPoliticaDatos = true, aceptoTerminos = true
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        _reloj.Avanzar(TimeSpan.FromDays(100));
        await EnviarAsync(_f);
        Assert.Empty(Reactivacion(_f, correo));
    }

    [Fact]
    public async Task Apagada_por_configuracion_no_envia_nada()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "apagada");
        _reloj.Avanzar(TimeSpan.FromDays(100));
        using var apagada = _f.WithWebHostBuilder(b => b.UseSetting("Reactivacion:Habilitada", "false"));
        await EnviarAsync(apagada);
        Assert.Empty(Reactivacion(_f, s.Usuario.Correo));
    }
}
