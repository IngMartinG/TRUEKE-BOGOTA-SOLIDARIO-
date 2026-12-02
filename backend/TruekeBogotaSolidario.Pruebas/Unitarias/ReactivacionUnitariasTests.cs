using Microsoft.Extensions.Options;
using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Negocio.Comun;

namespace TruekeBogotaSolidario.Pruebas.Unitarias;

public class ReactivacionUnitariasTests
{
    private static readonly DateTime Hoy = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    private static FirmaBajaRecordatorios Firma(string llave = "clave-de-pruebas-de-al-menos-32-caracteres-0123456789")
        => new(Options.Create(new JwtOpciones { Key = llave, Issuer = "i", Audience = "a" }));

    private static Usuario Persona() => new("Ana Prueba", "Chapinero", $"ana-{Guid.NewGuid():N}@trueke.test", "Clave12345");

    [Fact]
    public void La_firma_solo_vale_para_su_cuenta_y_no_se_puede_alterar()
    {
        var firma = Firma();
        var (ana, beto) = (Guid.NewGuid(), Guid.NewGuid());
        var t = firma.Firmar(ana);

        Assert.True(firma.Verificar(ana, t));
        Assert.False(firma.Verificar(beto, t));
        Assert.False(firma.Verificar(ana, t + "x"));
        Assert.False(firma.Verificar(ana, t[..^1]));
        Assert.False(firma.Verificar(ana, ""));
        Assert.False(firma.Verificar(ana, null));
        Assert.False(firma.Verificar(ana, new string('a', 500)));
        Assert.False(Firma("otra-clave-distinta-de-al-menos-32-caracteres-xyz").Verificar(ana, t)); // otra llave, otra firma
        Assert.Matches("^[A-Za-z0-9_-]+$", t); // segura para ir en una URL
    }

    [Fact]
    public void Los_tramos_son_crecientes_y_el_bono_se_promete_en_el_de_60_dias()
    {
        Assert.Equal(new[] { 7, 30, 60, 90 }, PoliticaReactivacion.DiasPorCorreo);
        Assert.Equal(PoliticaReactivacion.DiasPorCorreo, PoliticaReactivacion.DiasPorCorreo.OrderBy(d => d));
        Assert.Equal(60, PoliticaReactivacion.DiasPorCorreo[PoliticaReactivacion.CorreosConBono - 1]);
        Assert.False(PoliticaEcoPuntos.CuentaParaNivel(ConceptoEcoPuntos.BonoRegreso)); // regalar puntos no sube de nivel
    }

    [Fact]
    public void El_bono_solo_se_da_a_quien_recibio_el_tercer_correo_y_una_sola_vez()
    {
        var u = Persona();
        var saldo0 = u.SaldoEcoPuntos;

        u.MarcarReactivacionEnviada(Hoy);
        u.MarcarReactivacionEnviada(Hoy);
        Assert.False(u.RegistrarActividad(Hoy));            // con dos correos no hay bono
        Assert.Equal(0, u.ReactivacionEnviados);
        Assert.Null(u.ReactivacionEnviadoUtc);
        Assert.Equal(saldo0, u.SaldoEcoPuntos);

        for (var i = 0; i < PoliticaReactivacion.CorreosConBono; i++) u.MarcarReactivacionEnviada(Hoy);
        Assert.True(u.RegistrarActividad(Hoy));
        Assert.Equal(saldo0 + PoliticaEcoPuntos.PuntosBonoRegreso, u.SaldoEcoPuntos);
        Assert.Contains(u.MovimientosEcoPuntos, m => m.Concepto == ConceptoEcoPuntos.BonoRegreso && m.Puntos == PoliticaEcoPuntos.PuntosBonoRegreso);

        for (var i = 0; i < 4; i++) u.MarcarReactivacionEnviada(Hoy);
        Assert.False(u.RegistrarActividad(Hoy.AddDays(100)));  // la segunda vez ya no
        Assert.Equal(saldo0 + PoliticaEcoPuntos.PuntosBonoRegreso, u.SaldoEcoPuntos);
    }

    [Fact]
    public void El_ultimo_ingreso_se_actualiza_como_mucho_cada_pocas_horas()
    {
        var u = Persona();
        Assert.Equal(u.FechaRegistro, u.InactivaDesdeUtc); // sin registro de actividad cuenta desde que se creó

        u.RegistrarActividad(Hoy);
        Assert.Equal(Hoy, u.UltimaActividadUtc);
        u.RegistrarActividad(Hoy.AddHours(PoliticaReactivacion.HorasEntreActualizacionesDeActividad - 1));
        Assert.Equal(Hoy, u.UltimaActividadUtc);
        var despues = Hoy.AddHours(PoliticaReactivacion.HorasEntreActualizacionesDeActividad);
        u.RegistrarActividad(despues);
        Assert.Equal(despues, u.UltimaActividadUtc);
    }

    [Fact]
    public void Darse_de_baja_apaga_solo_los_recordatorios()
    {
        var u = Persona();
        Assert.True(u.AvisosReactivacion);
        u.DarDeBajaRecordatorios();
        Assert.False(u.AvisosReactivacion);
        Assert.True(u.AvisosCorreoIntercambios && u.AvisosCorreoMensajes && u.AvisosCorreoPlanes); // lo importante sigue llegando
    }
}
