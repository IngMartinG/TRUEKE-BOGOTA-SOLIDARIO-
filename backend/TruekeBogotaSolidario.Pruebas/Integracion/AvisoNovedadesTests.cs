using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruekeBogotaSolidario.Datos.Contexto;
using TruekeBogotaSolidario.Pruebas.Infraestructura;

namespace TruekeBogotaSolidario.Pruebas.Integracion;

/// <summary>
/// Aviso dentro de la app «¿Quieres recibir novedades?»: sale a quien aún no decide, aceptar guarda el consentimiento con su fecha
/// y «no, gracias» no se vuelve a preguntar. Elegir la opción en Cuenta → Avisos también cuenta como respuesta.
/// </summary>
public class AvisoNovedadesTests : IClassFixture<FabricaApi>
{
    private readonly FabricaApi _f;
    public AvisoNovedadesTests(FabricaApi f) => _f = f;

    private static async Task<JsonElement> YoAsync(HttpClient c) => await c.GetFromJsonAsync<JsonElement>("/api/v1/usuarios/yo");

    private async Task<(DateTime? Acepta, DateTime? Respondida)> FechasAsync(Guid id)
    {
        using var scope = _f.Services.CreateScope();
        var u = await scope.ServiceProvider.GetRequiredService<TruekeDbContext>().Usuarios.AsNoTracking().SingleAsync(x => x.Id == id);
        return (u.AceptaNovedadesUtc, u.NovedadesRespondidaUtc);
    }

    [Fact]
    public async Task Una_cuenta_nueva_ve_el_aviso_y_al_aceptar_queda_el_consentimiento_con_fecha()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "aceptaNovedades");
        var c = Api.ConToken(_f, s.Token);
        Assert.True((await YoAsync(c)).GetProperty("novedadesPendiente").GetBoolean());
        Assert.Equal((null, null), await FechasAsync(s.Usuario.Id));

        var r = await c.PostAsJsonAsync("/api/v1/usuarios/yo/novedades", new { acepta = true });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.False((await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("novedadesPendiente").GetBoolean());
        Assert.True((await c.GetFromJsonAsync<JsonElement>("/api/v1/usuarios/yo/preferencias-avisos")).GetProperty("novedades").GetBoolean());
        var (acepta, respondida) = await FechasAsync(s.Usuario.Id);
        Assert.NotNull(acepta);
        Assert.NotNull(respondida);

        // Repetir la aceptación no cambia la fecha de la prueba
        await c.PostAsJsonAsync("/api/v1/usuarios/yo/novedades", new { acepta = true });
        Assert.Equal(acepta, (await FechasAsync(s.Usuario.Id)).Acepta);
    }

    [Fact]
    public async Task No_gracias_no_activa_nada_y_no_se_vuelve_a_preguntar()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "rechazaNovedades");
        var c = Api.ConToken(_f, s.Token);

        var r = await c.PostAsJsonAsync("/api/v1/usuarios/yo/novedades", new { acepta = false });
        Assert.False((await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("novedadesPendiente").GetBoolean());
        Assert.False((await c.GetFromJsonAsync<JsonElement>("/api/v1/usuarios/yo/preferencias-avisos")).GetProperty("novedades").GetBoolean());
        Assert.False((await YoAsync(c)).GetProperty("novedadesPendiente").GetBoolean());
        var (acepta, respondida) = await FechasAsync(s.Usuario.Id);
        Assert.Null(acepta);
        Assert.NotNull(respondida);
    }

    [Fact]
    public async Task Elegir_la_opcion_en_Cuenta_Avisos_tambien_cuenta_como_respuesta_y_retirarla_borra_la_fecha()
    {
        var s = await Api.RegistrarSesionSinFotoAsync(_f, "eligeEnAvisos");
        var c = Api.ConToken(_f, s.Token);
        Assert.True((await YoAsync(c)).GetProperty("novedadesPendiente").GetBoolean());

        (await c.PutAsJsonAsync("/api/v1/usuarios/yo/preferencias-avisos",
            new { intercambios = true, mensajes = true, planes = true, novedades = true, resumenSemanal = false })).EnsureSuccessStatusCode();
        Assert.False((await YoAsync(c)).GetProperty("novedadesPendiente").GetBoolean());
        Assert.NotNull((await FechasAsync(s.Usuario.Id)).Acepta);

        (await c.PutAsJsonAsync("/api/v1/usuarios/yo/preferencias-avisos",
            new { intercambios = true, mensajes = true, planes = true, novedades = false, resumenSemanal = false })).EnsureSuccessStatusCode();
        Assert.False((await YoAsync(c)).GetProperty("novedadesPendiente").GetBoolean()); // ya decidió: no se le vuelve a preguntar
        Assert.Null((await FechasAsync(s.Usuario.Id)).Acepta);
    }

    [Fact]
    public async Task Sin_sesion_no_se_puede_responder()
        => Assert.Equal(HttpStatusCode.Unauthorized,
            (await _f.CreateClient().PostAsJsonAsync("/api/v1/usuarios/yo/novedades", new { acepta = true })).StatusCode);
}
