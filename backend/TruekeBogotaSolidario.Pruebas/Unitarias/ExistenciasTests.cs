using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Entidades;
using TruekeBogotaSolidario.Negocio.Comun;
using TruekeBogotaSolidario.Negocio.Dtos;
using TruekeBogotaSolidario.Negocio.Servicios;
using TruekeBogotaSolidario.Pruebas.Infraestructura;

namespace TruekeBogotaSolidario.Pruebas.Unitarias;

/// <summary>
/// Publicaciones con existencias: una venta de mercancía nueva con varias unidades sigue en el catálogo mientras queden, cada
/// venta aceptada aparta las suyas, el contador solo suma lo que las dos partes confirmaron y el precio por unidad es del vendedor.
/// </summary>
public class ExistenciasTests
{
    private const decimal Precio = 10_000;

    private static async Task<PublicacionDto> PublicarVentaAsync(EntornoNegocio e, Guid duenio, int? unidades, string titulo = "Camiseta de algodón",
        bool aceptaTrueke = false)
    {
        var pub = await e.EnScopeAsync<IPublicacionService, PublicacionDto>(s => s.CrearAsync(duenio, new CrearPublicacionRequest
        {
            Titulo = titulo, Descripcion = "Talla M, color azul", CategoriaId = 1, Modo = ModoDto.Compra, PrecioReferenciaCop = Precio,
            Condicion = CondicionDto.Nuevo, Localidad = "Kennedy", EsMercanciaNueva = true, AceptaTrueke = aceptaTrueke
        }));
        return unidades is { } u ? await ConfigurarAsync(e, duenio, pub.Id, new ConfigurarExistenciasRequest { Unidades = u }) : pub;
    }

    private static Task<PublicacionDto> ConfigurarAsync(EntornoNegocio e, Guid duenio, Guid pub, ConfigurarExistenciasRequest r)
        => e.EnScopeAsync<IPublicacionService, PublicacionDto>(s => s.ConfigurarExistenciasAsync(duenio, pub, r));

    private static Task<PublicacionDto> VerAsync(EntornoNegocio e, Guid? actor, Guid pub)
        => e.EnScopeAsync<IPublicacionService, PublicacionDto>(s => s.ObtenerAsync(actor, pub));

    private static Task<SolicitudDto> PedirAsync(EntornoNegocio e, Guid comprador, Guid pub, int? cantidad = null, decimal? precio = null)
        => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.CrearAsync(comprador, new CrearSolicitudRequest
        {
            PublicacionId = pub, Mensaje = "La quiero", Cantidad = cantidad, PrecioPropuestoCop = precio
        }));

    private static Task<SolicitudDto> AceptarAsync(EntornoNegocio e, Guid actor, Guid sol)
        => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.AceptarAsync(actor, sol));

    private static async Task EntregarAsync(EntornoNegocio e, Guid duenio, Guid comprador, Guid sol)
    {
        await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(duenio, sol));
        await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(comprador, sol));
    }

    private static Task<SolicitudDto> SolicitudAsync(EntornoNegocio e, Guid actor, Guid id)
        => e.EnScopeAsync<ISolicitudService, SolicitudDto>(async s =>
            (await s.ListarEnviadasAsync(actor)).Concat(await s.ListarRecibidasAsync(actor)).Single(x => x.Id == id));

    private static Task<int> SaldoAsync(EntornoNegocio e, Guid id)
        => e.EnScopeAsync<IEcoPuntosService, int>(async s => (await s.ResumenAsync(id)).Saldo);

    private static async Task<List<Guid>> CatalogoAsync(EntornoNegocio e)
        => (await e.EnScopeAsync<IPublicacionService, PaginaDto<PublicacionDto>>(s => s.ListarAsync(null, new FiltroPublicacionesRequest())))
            .Items.Select(p => p.Id).ToList();

    private static async Task<(Guid Duenio, Guid A, Guid B)> TresAsync(EntornoNegocio e, string sufijo)
        => ((await e.RegistrarAsync("vende" + sufijo)).Usuario.Id, (await e.RegistrarAsync("compraA" + sufijo)).Usuario.Id,
            (await e.RegistrarAsync("compraB" + sufijo)).Usuario.Id);

    // ---------- Ciclo de las unidades ----------

    [Fact]
    public async Task Vender_varias_unidades_aparta_vende_y_la_publicacion_sigue_en_el_catalogo()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, "ciclo");
        var pub = await PublicarVentaAsync(e, duenio, 20);
        Assert.Equal(20, pub.UnidadesDisponibles);
        Assert.Equal(0, pub.UnidadesVendidas);

        var sol = await PedirAsync(e, a, pub.Id, cantidad: 5);
        Assert.Equal(5, sol.Cantidad);
        Assert.True(sol.PublicacionConExistencias);
        await AceptarAsync(e, duenio, sol.Id);

        var tras = await VerAsync(e, duenio, pub.Id);
        Assert.Equal("Disponible", tras.Estado);
        Assert.Equal((15, 5, 0), (tras.UnidadesDisponibles, tras.UnidadesApartadas, tras.UnidadesVendidas));
        Assert.Contains(pub.Id, await CatalogoAsync(e)); // sigue a la vista
        Assert.Null((await VerAsync(e, a, pub.Id)).UnidadesApartadas); // las apartadas solo las ve el dueño

        await EntregarAsync(e, duenio, a, sol.Id);
        var vendida = await VerAsync(e, duenio, pub.Id);
        Assert.Equal((15, 0, 5), (vendida.UnidadesDisponibles, vendida.UnidadesApartadas, vendida.UnidadesVendidas));
        Assert.Equal("Disponible", vendida.Estado);

        // Otra persona compra 3: da lo de UNA venta de mercancía nueva, no 3 veces (con otra pareja, para que cuente).
        var saldoAntes = await SaldoAsync(e, duenio);
        var otra = await PedirAsync(e, b, pub.Id, cantidad: 3);
        await AceptarAsync(e, duenio, otra.Id);
        await EntregarAsync(e, duenio, b, otra.Id);
        Assert.Equal(saldoAntes + PoliticaEcoPuntos.PuntosVentaMercanciaNueva, await SaldoAsync(e, duenio));
        Assert.Equal(8, (await VerAsync(e, null, pub.Id)).UnidadesVendidas);

        // La primera persona puede volver a comprar: su solicitud anterior ya se completó.
        var tercera = await PedirAsync(e, a, pub.Id, cantidad: 2);
        await AceptarAsync(e, duenio, tercera.Id);
        await EntregarAsync(e, duenio, a, tercera.Id);
        Assert.Equal(10, (await VerAsync(e, null, pub.Id)).UnidadesVendidas);
    }

    [Fact]
    public async Task La_ultima_unidad_agota_la_publicacion_y_la_siguiente_solicitud_queda_en_espera()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, "agota");
        var pub = await PublicarVentaAsync(e, duenio, 1);
        var solA = await PedirAsync(e, a, pub.Id);
        var solB = await PedirAsync(e, b, pub.Id); // ambas pidieron mientras había una unidad

        await AceptarAsync(e, duenio, solA.Id);

        Assert.Equal("Agotada", (await VerAsync(e, duenio, pub.Id)).Estado);
        Assert.DoesNotContain(pub.Id, await CatalogoAsync(e));
        Assert.Equal("Agotada", (await VerAsync(e, null, pub.Id)).Estado); // quien tenga el enlace ve que está agotada
        Assert.True((await SolicitudAsync(e, b, solB.Id)).EnEspera);
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => AceptarAsync(e, duenio, solB.Id));
        var c = (await e.RegistrarAsync("compraC")).Usuario.Id;
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => PedirAsync(e, c, pub.Id));
    }

    [Fact]
    public async Task Reponer_unidades_de_una_agotada_la_devuelve_al_catalogo_y_con_cero_se_agota()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, _) = await TresAsync(e, "repone");
        var pub = await PublicarVentaAsync(e, duenio, 1);
        await AceptarAsync(e, duenio, (await PedirAsync(e, a, pub.Id)).Id);
        Assert.Equal("Agotada", (await VerAsync(e, duenio, pub.Id)).Estado);

        var repuesta = await ConfigurarAsync(e, duenio, pub.Id, new ConfigurarExistenciasRequest { Unidades = 4 });
        Assert.Equal("Disponible", repuesta.Estado);
        Assert.Equal((4, 1), (repuesta.UnidadesDisponibles, repuesta.UnidadesApartadas)); // la apartada sigue siendo de su venta
        Assert.Contains(pub.Id, await CatalogoAsync(e));

        var agotada = await ConfigurarAsync(e, duenio, pub.Id, new ConfigurarExistenciasRequest { Unidades = 0 });
        Assert.Equal("Agotada", agotada.Estado);
    }

    [Fact]
    public async Task Si_la_venta_no_se_concreta_las_unidades_vuelven_y_la_publicacion_regresa_al_catalogo()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, "noconcreta");
        var pub = await PublicarVentaAsync(e, duenio, 1);
        var solA = await PedirAsync(e, a, pub.Id);
        var solB = await PedirAsync(e, b, pub.Id);
        await AceptarAsync(e, duenio, solA.Id);
        Assert.Equal("Agotada", (await VerAsync(e, duenio, pub.Id)).Estado);

        await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.MarcarNoConcretadaAsync(a, solA.Id, "No pude ir"));

        var tras = await VerAsync(e, duenio, pub.Id);
        Assert.Equal(("Disponible", 1, 0, 0), (tras.Estado, tras.UnidadesDisponibles, tras.UnidadesApartadas, tras.UnidadesVendidas));
        Assert.Contains(pub.Id, await CatalogoAsync(e));
        Assert.False((await SolicitudAsync(e, b, solB.Id)).EnEspera); // la que esperaba ya puede ser elegida
    }

    [Fact]
    public async Task Con_una_sola_confirmacion_el_cierre_automatico_descarta_las_unidades_sin_contarlas_como_vendidas()
    {
        var reloj = new RelojFalso();
        using var e = new EntornoNegocio(reloj: reloj);
        var (duenio, a, _) = await TresAsync(e, "cierre");
        var pub = await PublicarVentaAsync(e, duenio, 10);
        var sol = await PedirAsync(e, a, pub.Id, cantidad: 4);
        await AceptarAsync(e, duenio, sol.Id);
        await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(duenio, sol.Id));

        reloj.Avanzar(TimeSpan.FromDays(8));
        await e.EnScopeAsync<ISolicitudService>(s => s.CerrarAutomaticamenteAsync(sol.Id));

        var tras = await VerAsync(e, duenio, pub.Id);
        Assert.Equal((6, 0, 0), (tras.UnidadesDisponibles, tras.UnidadesApartadas, tras.UnidadesVendidas));
        Assert.Equal("Completada", (await SolicitudAsync(e, a, sol.Id)).Estado);
    }

    // ---------- Cantidades ----------

    [Fact]
    public async Task No_se_pide_mas_de_lo_disponible_ni_varias_unidades_de_un_objeto_unico()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, _) = await TresAsync(e, "cantidad");
        var conStock = await PublicarVentaAsync(e, duenio, 5);
        var unico = await PublicarVentaAsync(e, duenio, null, "Chaqueta nueva");

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => PedirAsync(e, a, conStock.Id, cantidad: 6));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => PedirAsync(e, a, unico.Id, cantidad: 2));
        Assert.Equal(1, (await PedirAsync(e, a, unico.Id, cantidad: 1)).Cantidad);
    }

    [Fact]
    public async Task Aceptar_mas_de_lo_que_queda_falla_sin_rechazar_la_solicitud_y_se_puede_contraofertar_con_menos()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, "mas");
        var pub = await PublicarVentaAsync(e, duenio, 5);
        var solA = await PedirAsync(e, a, pub.Id, cantidad: 4);
        var solB = await PedirAsync(e, b, pub.Id, cantidad: 3);
        await AceptarAsync(e, duenio, solA.Id); // quedan 1

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => AceptarAsync(e, duenio, solB.Id));
        Assert.Equal("Pendiente", (await SolicitudAsync(e, b, solB.Id)).Estado);

        var contra = await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ContraofertarAsync(duenio, solB.Id, new ContraofertaRequest { Cantidad = 1 }));
        Assert.Equal(1, contra.Cantidad);
        await AceptarAsync(e, b, solB.Id);
        Assert.Equal("Agotada", (await VerAsync(e, duenio, pub.Id)).Estado);
    }

    [Fact]
    public async Task Completar_una_venta_no_rechaza_las_demas_solicitudes_pendientes()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, "pendientes");
        var pub = await PublicarVentaAsync(e, duenio, 10);
        var solA = await PedirAsync(e, a, pub.Id, cantidad: 2);
        var solB = await PedirAsync(e, b, pub.Id, cantidad: 2);

        await AceptarAsync(e, duenio, solA.Id);
        Assert.False((await SolicitudAsync(e, b, solB.Id)).EnEspera); // quedan unidades: nadie espera
        await EntregarAsync(e, duenio, a, solA.Id);

        Assert.Equal("Pendiente", (await SolicitudAsync(e, b, solB.Id)).Estado);
    }

    // ---------- Precio ----------

    [Fact]
    public async Task El_precio_es_el_publicado_por_unidad_y_cambiarlo_no_altera_las_solicitudes_existentes()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, "precio");
        var pub = await PublicarVentaAsync(e, duenio, 10);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => PedirAsync(e, a, pub.Id, cantidad: 2, precio: 8_000)); // el comprador no fija el precio
        var solA = await PedirAsync(e, a, pub.Id, cantidad: 2);
        Assert.Equal(Precio, solA.PrecioPropuestoCop);

        var nueva = await ConfigurarAsync(e, duenio, pub.Id, new ConfigurarExistenciasRequest { PrecioUnitarioCop = 12_000 });
        Assert.Equal(12_000, nueva.PrecioReferenciaCop);
        Assert.Equal(10, nueva.UnidadesDisponibles); // solo cambió el precio

        Assert.Equal(Precio, (await SolicitudAsync(e, a, solA.Id)).PrecioPropuestoCop);
        Assert.Equal(12_000, (await PedirAsync(e, b, pub.Id)).PrecioPropuestoCop);
    }

    [Fact]
    public async Task Solo_el_vendedor_cambia_el_precio_por_unidad_y_quien_compra_solo_las_unidades()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, _) = await TresAsync(e, "contra");
        var pub = await PublicarVentaAsync(e, duenio, 20);
        var sol = await PedirAsync(e, a, pub.Id, cantidad: 10);

        // Rebaja por cantidad: la propone el vendedor y le toca responder al comprador.
        var rebaja = await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ContraofertarAsync(duenio, sol.Id, new ContraofertaRequest { PrecioPropuestoCop = 9_000 }));
        Assert.Equal(9_000, rebaja.PrecioPropuestoCop);
        Assert.Equal(10, rebaja.Cantidad);
        Assert.Equal(Precio, rebaja.PrecioPublicadoCop); // el precio de la publicación no cambia

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ContraofertarAsync(a, sol.Id, new ContraofertaRequest { PrecioPropuestoCop = 8_000 })));
        var menos = await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ContraofertarAsync(a, sol.Id, new ContraofertaRequest { Cantidad = 6 }));
        Assert.Equal((9_000m, 6), (menos.PrecioPropuestoCop, menos.Cantidad)); // la rebaja se conserva

        await AceptarAsync(e, duenio, sol.Id);
        var tras = await VerAsync(e, duenio, pub.Id);
        Assert.Equal((14, 6), (tras.UnidadesDisponibles, tras.UnidadesApartadas));
        Assert.Equal(9_000, (await SolicitudAsync(e, a, sol.Id)).PrecioPropuestoCop);
    }

    // ---------- Reglas de la publicación ----------

    [Fact]
    public async Task Las_existencias_exigen_una_venta_de_mercancia_nueva_sin_solicitudes_en_curso()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, _) = await TresAsync(e, "reglas");
        var conSolicitud = await PublicarVentaAsync(e, duenio, null, "Bolso nuevo");
        await PedirAsync(e, a, conSolicitud.Id);
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ConfigurarAsync(e, duenio, conSolicitud.Id, new ConfigurarExistenciasRequest { Unidades = 5 }));

        var usada = await e.EnScopeAsync<IPublicacionService, PublicacionDto>(s => s.CrearAsync(duenio, new CrearPublicacionRequest
        {
            Titulo = "Bicicleta usada", Descripcion = "En buen estado", CategoriaId = 1, Modo = ModoDto.Compra, PrecioReferenciaCop = 90_000,
            Condicion = CondicionDto.Usado, Localidad = "Kennedy"
        }));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ConfigurarAsync(e, duenio, usada.Id, new ConfigurarExistenciasRequest { Unidades = 5 }));

        // Sin campos, o el precio de un objeto único (se cambia al editar), tampoco.
        var unico = await PublicarVentaAsync(e, duenio, null, "Gorra nueva");
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ConfigurarAsync(e, duenio, unico.Id, new ConfigurarExistenciasRequest()));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ConfigurarAsync(e, duenio, unico.Id, new ConfigurarExistenciasRequest { PrecioUnitarioCop = 5_000 }));
        // Y solo su dueño.
        await Assert.ThrowsAsync<NoEncontradoException>(() => ConfigurarAsync(e, a, unico.Id, new ConfigurarExistenciasRequest { Unidades = 3 }));
    }

    [Fact]
    public async Task Sin_identidad_verificada_las_unidades_en_venta_no_pasan_del_tope()
    {
        using var e = new EntornoNegocio();
        var duenio = (await e.RegistrarAsync("tope")).Usuario.Id;
        var tope = PoliticaEcoPuntos.MaxUnidadesEnVentaSinIdentificar;
        Assert.Equal(20, tope);

        var pub = await PublicarVentaAsync(e, duenio, null);
        var otra = await PublicarVentaAsync(e, duenio, null, "Medias nuevas"); // cuenta 1 unidad

        // Con la otra publicación (1 unidad), esta puede llegar hasta 19.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ConfigurarAsync(e, duenio, pub.Id, new ConfigurarExistenciasRequest { Unidades = tope }));
        Assert.Equal(tope - 1, (await ConfigurarAsync(e, duenio, pub.Id, new ConfigurarExistenciasRequest { Unidades = tope - 1 })).UnidadesDisponibles);

        // Repartir las unidades en otra publicación tampoco evita el tope: se cuenta por cuenta.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ConfigurarAsync(e, duenio, otra.Id, new ConfigurarExistenciasRequest { Unidades = 2 }));
        Assert.Equal(1, (await ConfigurarAsync(e, duenio, otra.Id, new ConfigurarExistenciasRequest { Unidades = 1 })).UnidadesDisponibles);
        // Ni publicar otra más estando en el tope.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => PublicarVentaAsync(e, duenio, null, "Gorra nueva"));

        await e.VerificarIdentidadAsync(duenio);
        Assert.Equal(500, (await ConfigurarAsync(e, duenio, pub.Id, new ConfigurarExistenciasRequest { Unidades = 500 })).UnidadesDisponibles);
    }

    [Fact]
    public async Task Una_publicacion_con_existencias_no_se_ofrece_a_cambio_en_un_trueke()
    {
        using var e = new EntornoNegocio();
        var tienda = (await e.RegistrarAsync("tiendaTrueke")).Usuario.Id;
        var persona = (await e.RegistrarAsync("personaTrueke")).Usuario.Id;
        var conStock = await PublicarVentaAsync(e, tienda, 5, "Camisetas nuevas");
        var truekeable = await e.EnScopeAsync<IPublicacionService, PublicacionDto>(s => s.CrearAsync(persona, new CrearPublicacionRequest
        {
            Titulo = "Guitarra usada", Descripcion = "Suena muy bien", CategoriaId = 1, Modo = ModoDto.Trueke, Condicion = CondicionDto.Usado, Localidad = "Kennedy"
        }));

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.CrearAsync(tienda, new CrearSolicitudRequest
        {
            PublicacionId = truekeable.Id, Mensaje = "Te ofrezco camisetas", PublicacionesOfrecidasIds = [conStock.Id]
        })));
    }

    [Fact]
    public async Task Publicar_una_venta_de_mercancia_nueva_con_unidades_las_activa_en_un_solo_paso()
    {
        using var e = new EntornoNegocio();
        var duenio = (await e.RegistrarAsync("creaUnidades")).Usuario.Id;

        CrearPublicacionRequest Peticion(CondicionDto condicion, bool mercancia, int? unidades, string titulo)
            => new()
            {
                Titulo = titulo, Descripcion = "Talla M, color azul", CategoriaId = 1, Modo = ModoDto.Compra, PrecioReferenciaCop = Precio,
                Condicion = condicion, Localidad = "Kennedy", EsMercanciaNueva = mercancia, Unidades = unidades
            };
        Task<PublicacionDto> Crear(CrearPublicacionRequest r) => e.EnScopeAsync<IPublicacionService, PublicacionDto>(s => s.CrearAsync(duenio, r));

        var conUnidades = await Crear(Peticion(CondicionDto.Nuevo, true, 12, "Camisetas nuevas"));
        Assert.Equal((12, 0, 0), (conUnidades.UnidadesDisponibles, conUnidades.UnidadesApartadas, conUnidades.UnidadesVendidas));
        Assert.Equal("Disponible", conUnidades.Estado);
        Assert.Null((await Crear(Peticion(CondicionDto.Nuevo, true, null, "Gorra nueva"))).UnidadesDisponibles); // sin unidades, objeto único

        // Con unidades, solo una venta de mercancía nueva; lo demás se rechaza completo (no queda una publicación a medias).
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => Crear(Peticion(CondicionDto.Usado, false, 3, "Bicicleta usada")));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => Crear(Peticion(CondicionDto.Nuevo, false, 3, "Regalo sin usar")));
        Assert.DoesNotContain("Bicicleta usada", (await e.EnScopeAsync<IPublicacionService, IReadOnlyList<PublicacionDto>>(s => s.ListarMiasAsync(duenio))).Select(p => p.Titulo));

        // Sin identidad verificada rige el mismo tope de unidades: ya tiene 13 (12 + 1), solo caben 7 más.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => Crear(Peticion(CondicionDto.Nuevo, true, 8, "Medias nuevas")));
        Assert.Equal(7, (await Crear(Peticion(CondicionDto.Nuevo, true, 7, "Medias nuevas"))).UnidadesDisponibles);
    }

    // ---------- Ajuste de la venta ya aceptada ----------

    private static Task<SolicitudDto> ProponerAjusteAsync(EntornoNegocio e, Guid actor, Guid sol, int? cantidad = null, decimal? precio = null)
        => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ProponerAjusteAsync(actor, sol, new AjusteRequest { Cantidad = cantidad, PrecioPropuestoCop = precio }));

    private static Task<SolicitudDto> ResponderAjusteAsync(EntornoNegocio e, Guid actor, Guid sol, bool aceptar)
        => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ResponderAjusteAsync(actor, sol, aceptar));

    private static Task<SolicitudDto> RetirarAjusteAsync(EntornoNegocio e, Guid actor, Guid sol)
        => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.RetirarAjusteAsync(actor, sol));

    /// <summary>Venta aceptada de 5 unidades a $10.000 sobre una publicación de 20 (quedan 15 libres y 5 apartadas).</summary>
    private static async Task<(EntornoNegocio E, Guid Duenio, Guid Comprador, Guid Otro, Guid Pub, Guid Sol)> VentaAceptadaAsync(string sufijo, int unidades = 20, int cantidad = 5)
    {
        var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, sufijo);
        var pub = await PublicarVentaAsync(e, duenio, unidades);
        var sol = await PedirAsync(e, a, pub.Id, cantidad: cantidad);
        await AceptarAsync(e, duenio, sol.Id);
        return (e, duenio, a, b, pub.Id, sol.Id);
    }

    [Fact]
    public async Task El_vendedor_baja_el_precio_de_una_venta_aceptada_y_rige_cuando_el_comprador_lo_acepta()
    {
        var (e, duenio, comprador, _, pub, sol) = await VentaAceptadaAsync("ajPrecio");
        using var _e = e;

        var propuesta = await ProponerAjusteAsync(e, duenio, sol, precio: 9_000);
        Assert.True(propuesta.AjusteEnCurso);
        Assert.True(propuesta.AjustePropuestoPorMi);
        Assert.Equal(9_000, propuesta.AjustePrecioCop);
        Assert.Equal(Precio, propuesta.PrecioPropuestoCop); // hasta que respondan, nada cambia
        var paraElComprador = await SolicitudAsync(e, comprador, sol);
        Assert.True(paraElComprador.AjusteEnCurso);
        Assert.False(paraElComprador.AjustePropuestoPorMi);

        var aceptada = await ResponderAjusteAsync(e, comprador, sol, aceptar: true);
        Assert.False(aceptada.AjusteEnCurso);
        Assert.Equal((9_000m, 5), (aceptada.PrecioPropuestoCop, aceptada.Cantidad));
        var publicada = await VerAsync(e, duenio, pub);
        Assert.Equal((15, 5), (publicada.UnidadesDisponibles, publicada.UnidadesApartadas)); // solo cambió el precio
        Assert.Equal(Precio, publicada.PrecioReferenciaCop); // el de la publicación no se toca
    }

    [Fact]
    public async Task Bajar_las_unidades_de_una_venta_aceptada_devuelve_las_sobrantes_y_se_venden_las_acordadas()
    {
        var (e, duenio, comprador, _, pub, sol) = await VentaAceptadaAsync("ajBaja");
        using var _e = e;

        await ProponerAjusteAsync(e, comprador, sol, cantidad: 3); // solo entregaron 3
        await ResponderAjusteAsync(e, duenio, sol, aceptar: true);

        var tras = await VerAsync(e, duenio, pub);
        Assert.Equal((17, 3, 0), (tras.UnidadesDisponibles, tras.UnidadesApartadas, tras.UnidadesVendidas));
        await EntregarAsync(e, duenio, comprador, sol);
        var vendida = await VerAsync(e, duenio, pub);
        Assert.Equal((17, 0, 3), (vendida.UnidadesDisponibles, vendida.UnidadesApartadas, vendida.UnidadesVendidas));
    }

    [Fact]
    public async Task Subir_las_unidades_exige_que_haya_libres_y_las_aparta_al_aceptar()
    {
        var (e, duenio, comprador, _, pub, sol) = await VentaAceptadaAsync("ajSube", unidades: 8);
        using var _e = e; // quedan 3 libres y 5 apartadas

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, comprador, sol, cantidad: 9)); // solo caben hasta 8
        await ProponerAjusteAsync(e, comprador, sol, cantidad: 8);
        await ResponderAjusteAsync(e, duenio, sol, aceptar: true);

        var tras = await VerAsync(e, duenio, pub);
        Assert.Equal((0, 8), (tras.UnidadesDisponibles, tras.UnidadesApartadas));
        Assert.Equal("Agotada", tras.Estado); // se llevó las últimas
    }

    [Fact]
    public async Task Si_otra_venta_se_llevo_las_unidades_mientras_tanto_aceptar_el_ajuste_falla_y_no_cambia_nada()
    {
        var (e, duenio, comprador, otro, pub, sol) = await VentaAceptadaAsync("ajCarrera", unidades: 8); // 3 libres
        using var _e = e;
        await ProponerAjusteAsync(e, comprador, sol, cantidad: 8); // pide 3 más
        var solOtro = await PedirAsync(e, otro, pub, cantidad: 3);
        await AceptarAsync(e, duenio, solOtro.Id); // se las lleva y no quedan libres

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ResponderAjusteAsync(e, duenio, sol, aceptar: true));
        var tras = await SolicitudAsync(e, comprador, sol);
        Assert.Equal(5, tras.Cantidad);
        Assert.True(tras.AjusteEnCurso); // sigue esperando: se puede rechazar o retirar
        await ResponderAjusteAsync(e, duenio, sol, aceptar: false);
        Assert.False((await SolicitudAsync(e, comprador, sol)).AjusteEnCurso);
    }

    [Fact]
    public async Task Con_un_ajuste_sin_responder_no_se_puede_confirmar_la_entrega()
    {
        var (e, duenio, comprador, _, _, sol) = await VentaAceptadaAsync("ajBloquea");
        using var _e = e;
        await ProponerAjusteAsync(e, comprador, sol, cantidad: 4);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(duenio, sol)));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(comprador, sol)));
        // Una vez respondido, sí.
        await ResponderAjusteAsync(e, duenio, sol, aceptar: false);
        await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(duenio, sol));
    }

    [Fact]
    public async Task Aceptar_un_ajuste_borra_las_confirmaciones_de_entrega_y_rechazarlo_las_conserva()
    {
        var (e, duenio, comprador, _, _, sol) = await VentaAceptadaAsync("ajConfirma");
        using var _e = e;
        await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(duenio, sol)); // Ana ya confirmó 5

        // El comprador dice que fueron 3: si se rechaza, la confirmación de Ana sigue.
        await ProponerAjusteAsync(e, comprador, sol, cantidad: 3);
        var rechazado = await ResponderAjusteAsync(e, duenio, sol, aceptar: false);
        Assert.True(rechazado.ConfirmadaPorDuenio);

        // Si se acepta, Ana tiene que confirmar de nuevo: lo que confirmó era de otra cantidad.
        await ProponerAjusteAsync(e, comprador, sol, cantidad: 3);
        var aceptado = await ResponderAjusteAsync(e, duenio, sol, aceptar: true);
        Assert.False(aceptado.ConfirmadaPorDuenio);
        Assert.False(aceptado.ConfirmadaPorSolicitante);
        Assert.Equal(3, aceptado.Cantidad);
    }

    [Fact]
    public async Task Las_reglas_de_quien_puede_proponer_y_responder_un_ajuste()
    {
        var (e, duenio, comprador, otro, _, sol) = await VentaAceptadaAsync("ajReglas");
        using var _e = e;

        // El comprador no cambia el precio por unidad.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, comprador, sol, precio: 8_000));
        // Un ajuste vacío, o igual al acuerdo, no vale.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, duenio, sol));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, duenio, sol, cantidad: 5));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, duenio, sol, precio: Precio));
        // Un tercero no existe para esta venta.
        await Assert.ThrowsAsync<NoEncontradoException>(() => ProponerAjusteAsync(e, otro, sol, cantidad: 2));

        await ProponerAjusteAsync(e, duenio, sol, cantidad: 4);
        // Quien propuso no se responde a sí mismo ni propone otro mientras espera; sí puede retirarlo.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ResponderAjusteAsync(e, duenio, sol, aceptar: true));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, duenio, sol, cantidad: 3));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => RetirarAjusteAsync(e, comprador, sol)); // solo quien lo propuso
        Assert.False((await RetirarAjusteAsync(e, duenio, sol)).AjusteEnCurso);
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ResponderAjusteAsync(e, comprador, sol, aceptar: true)); // ya no hay ajuste
    }

    [Fact]
    public async Task Con_una_entrega_confirmada_el_precio_ya_no_se_cambia_pero_las_unidades_si()
    {
        var (e, duenio, comprador, _, _, sol) = await VentaAceptadaAsync("ajTope");
        using var _e = e;
        await e.EnScopeAsync<ISolicitudService, SolicitudDto>(s => s.ConfirmarEntregaAsync(comprador, sol));

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, duenio, sol, precio: 9_000));
        Assert.True((await ProponerAjusteAsync(e, duenio, sol, cantidad: 4)).AjusteEnCurso);
    }

    [Fact]
    public async Task Hay_como_maximo_tres_ajustes_por_venta()
    {
        var (e, duenio, comprador, _, _, sol) = await VentaAceptadaAsync("ajMax");
        using var _e = e;
        for (var i = 0; i < Solicitud.MaxAjustes; i++)
        {
            await ProponerAjusteAsync(e, comprador, sol, cantidad: 4 - i);
            await ResponderAjusteAsync(e, duenio, sol, aceptar: i % 2 == 0); // aceptados y rechazados cuentan igual
        }
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, comprador, sol, cantidad: 1));
        Assert.Equal(0, (await SolicitudAsync(e, duenio, sol)).AjustesRestantes);
    }

    [Fact]
    public async Task Solo_se_ajusta_una_venta_aceptada_de_una_publicacion_con_unidades()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, _) = await TresAsync(e, "ajSolo");
        var unico = await PublicarVentaAsync(e, duenio, null, "Chaqueta nueva");
        var conStock = await PublicarVentaAsync(e, duenio, 10, "Medias nuevas");
        var solUnico = await PedirAsync(e, a, unico.Id);
        var solStock = await PedirAsync(e, a, conStock.Id, cantidad: 3);

        await AceptarAsync(e, duenio, solUnico.Id);
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, duenio, solUnico.Id, precio: 9_000)); // objeto único
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => ProponerAjusteAsync(e, duenio, solStock.Id, cantidad: 2)); // todavía pendiente
    }

    [Fact]
    public async Task Bajar_las_unidades_de_una_publicacion_agotada_la_devuelve_al_catalogo_y_avisa_a_quien_esperaba()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, b) = await TresAsync(e, "ajAgotada");
        var pub = await PublicarVentaAsync(e, duenio, 5);
        var solB = await PedirAsync(e, b, pub.Id, cantidad: 2); // pidió mientras había unidades
        var solA = await PedirAsync(e, a, pub.Id, cantidad: 5);
        await AceptarAsync(e, duenio, solA.Id); // se lleva las 5
        Assert.Equal("Agotada", (await VerAsync(e, duenio, pub.Id)).Estado);
        Assert.True((await SolicitudAsync(e, b, solB.Id)).EnEspera);

        await ProponerAjusteAsync(e, a, solA.Id, cantidad: 3);
        await ResponderAjusteAsync(e, duenio, solA.Id, aceptar: true);

        var tras = await VerAsync(e, duenio, pub.Id);
        Assert.Equal(("Disponible", 2, 3), (tras.Estado, tras.UnidadesDisponibles, tras.UnidadesApartadas));
        Assert.Contains(pub.Id, await CatalogoAsync(e));
        Assert.False((await SolicitudAsync(e, b, solB.Id)).EnEspera); // ya la puede aceptar
    }

    [Fact]
    public async Task La_solicitud_dice_si_la_publicacion_es_mercancia_nueva_para_prometer_los_puntos_correctos()
    {
        using var e = new EntornoNegocio();
        var (duenio, a, _) = await TresAsync(e, "puntos");
        var nueva = await PublicarVentaAsync(e, duenio, null, "Bolso nuevo"); // mercancía nueva, objeto único
        var usada = await e.EnScopeAsync<IPublicacionService, PublicacionDto>(s => s.CrearAsync(duenio, new CrearPublicacionRequest
        {
            Titulo = "Bicicleta usada", Descripcion = "En buen estado", CategoriaId = 1, Modo = ModoDto.Compra, PrecioReferenciaCop = 90_000,
            Condicion = CondicionDto.Usado, Localidad = "Kennedy"
        }));
        var solNueva = await PedirAsync(e, a, nueva.Id);
        var solUsada = await PedirAsync(e, a, usada.Id);

        Assert.True((await SolicitudAsync(e, a, solNueva.Id)).PublicacionEsMercanciaNueva);
        Assert.False((await SolicitudAsync(e, a, solUsada.Id)).PublicacionEsMercanciaNueva);
    }

    // ---------- Entidad ----------

    private static Publicacion NuevaVenta(string titulo = "Camiseta de algodón", bool mercancia = true, int unidades = 10)
    {
        var categoria = new Categoria(1, "Ropa", "Ropa y accesorios");
        var p = new Publicacion(Guid.NewGuid(), new DatosPublicacion(titulo, "Talla M, color azul", categoria, ModoTransaccion.Compra,
            CondicionProducto.Nuevo, null, Divipola.CodigoBogota, "Suba", 10_000, null, null, null, EsMercanciaNueva: mercancia));
        if (unidades > 0) p.ActivarExistencias(unidades);
        return p;
    }

    [Fact]
    public void Las_unidades_se_apartan_se_venden_y_se_devuelven_sin_pasarse()
    {
        var p = NuevaVenta(unidades: 5);

        p.ApartarUnidades(3);
        Assert.Equal((2, 3, 0), (p.UnidadesDisponibles, p.UnidadesApartadas, p.UnidadesVendidas));
        Assert.Equal(5, p.UnidadesEnVenta);
        Assert.Throws<ReglaDeNegocioException>(() => p.ApartarUnidades(3)); // solo quedan 2
        Assert.Throws<ReglaDeNegocioException>(() => p.VenderUnidades(4));  // solo hay 3 apartadas
        Assert.Throws<ReglaDeNegocioException>(() => p.DevolverUnidades(4));

        p.VenderUnidades(1);
        p.DevolverUnidades(1);
        p.DescartarUnidadesApartadas(1);
        Assert.Equal((3, 0, 1), (p.UnidadesDisponibles, p.UnidadesApartadas, p.UnidadesVendidas));
        Assert.Equal(EstadoPublicacionEnum.Disponible, p.Estado);
    }

    [Fact]
    public void Un_objeto_unico_no_admite_existencias_y_uno_con_existencias_no_se_reserva_completo()
    {
        var usada = new Publicacion(Guid.NewGuid(), new DatosPublicacion("Bicicleta", "En buen estado", new Categoria(2, "Deportes", "Deporte"), ModoTransaccion.Compra,
            CondicionProducto.Usado, null, Divipola.CodigoBogota, "Suba", 90_000, null, null, null));
        Assert.Throws<ReglaDeNegocioException>(() => usada.ActivarExistencias(3));
        Assert.Throws<ReglaDeNegocioException>(() => NuevaVenta(mercancia: false).ActivarExistencias(3)); // nuevo, pero no mercancía

        var conStock = NuevaVenta();
        Assert.Throws<ReglaDeNegocioException>(() => conStock.MarcarEnNegociacion());
        Assert.Throws<ReglaDeNegocioException>(() => conStock.ConfirmarIntercambio());
        Assert.Throws<ReglaDeNegocioException>(() => conStock.ActivarExistencias(5)); // ya las tiene
        Assert.Throws<ReglaDeNegocioException>(() => NuevaVenta(unidades: 0).ActivarExistencias(10_000)); // tope de la publicación
    }

    [Fact]
    public void Con_ventas_confirmadas_el_producto_ya_no_cambia_de_titulo_ni_de_categoria()
    {
        var p = NuevaVenta();
        p.ApartarUnidades(2);
        p.VenderUnidades(2);

        DatosPublicacion Datos(string titulo, Categoria categoria, ModoTransaccion modo = ModoTransaccion.Compra, bool mercancia = true)
            => new(titulo, "Talla M, color azul", categoria, modo, CondicionProducto.Nuevo, null, Divipola.CodigoBogota, "Suba",
                modo == ModoTransaccion.Compra ? 11_000 : null, null, null, null, EsMercanciaNueva: mercancia);
        var misma = p.Categoria!;

        Assert.Throws<ReglaDeNegocioException>(() => p.Editar(Datos("Zapatos de cuero", misma), DateTime.UtcNow));
        Assert.Throws<ReglaDeNegocioException>(() => p.Editar(Datos(p.Titulo, new Categoria(99, "Hogar", "Hogar")), DateTime.UtcNow));
        Assert.Throws<ReglaDeNegocioException>(() => p.Editar(Datos(p.Titulo, misma, ModoTransaccion.Donacion), DateTime.UtcNow));
        Assert.Throws<ReglaDeNegocioException>(() => p.Editar(Datos(p.Titulo, misma, mercancia: false), DateTime.UtcNow));

        p.Editar(Datos(p.Titulo, misma), DateTime.UtcNow); // lo demás sí se puede ajustar
        Assert.Equal(11_000, p.PrecioReferenciaCop);
    }

    [Fact]
    public void Agotar_y_reponer_mueven_el_estado_y_una_cancelada_no_se_toca()
    {
        var p = NuevaVenta(unidades: 2);
        p.ApartarUnidades(2);
        Assert.Equal(EstadoPublicacionEnum.Agotada, p.Estado);
        p.DevolverUnidades(1);
        Assert.Equal(EstadoPublicacionEnum.Disponible, p.Estado);
        p.FijarUnidades(0);
        Assert.Equal(EstadoPublicacionEnum.Agotada, p.Estado);
        p.FijarUnidades(7);
        Assert.Equal(EstadoPublicacionEnum.Disponible, p.Estado);

        p.Cancelar("Ya no la vendo");
        Assert.Throws<ReglaDeNegocioException>(() => p.FijarUnidades(3));
        Assert.Throws<ReglaDeNegocioException>(() => p.CambiarPrecio(5_000));
    }

    private static Solicitud VentaAceptada(int cantidad = 5)
    {
        var s = new Solicitud(Guid.NewGuid(), Guid.NewGuid(), ModoTransaccion.Compra, "La quiero", precioPropuestoCop: 10_000, cantidad: cantidad);
        s.Aceptar(esDuenio: true, DateTime.UtcNow);
        return s;
    }

    [Fact]
    public void Un_ajuste_no_cambia_nada_hasta_que_se_acepta_y_entonces_aplica_unidades_y_precio()
    {
        var s = VentaAceptada();
        s.ProponerAjuste(esDuenio: true, cantidad: 4, precioUnitarioCop: 9_000);
        Assert.Equal((5, 10_000m), (s.Cantidad, s.PrecioPropuestoCop));
        Assert.True(s.TieneAjusteEnCurso);

        s.AceptarAjuste(actorEsDuenio: false);
        Assert.Equal((4, 9_000m), (s.Cantidad, s.PrecioPropuestoCop));
        Assert.False(s.TieneAjusteEnCurso);
        Assert.Equal(1, s.Ajustes);
    }

    [Fact]
    public void Un_ajuste_con_el_mismo_precio_solo_cambia_las_unidades()
    {
        var s = VentaAceptada();
        s.ProponerAjuste(esDuenio: true, cantidad: 3, precioUnitarioCop: 10_000);
        Assert.Null(s.AjustePrecioCop);
        s.AceptarAjuste(actorEsDuenio: false);
        Assert.Equal((3, 10_000m), (s.Cantidad, s.PrecioPropuestoCop));
    }

    [Fact]
    public void Un_ajuste_solo_cabe_en_una_venta_aceptada_y_con_montos_validos()
    {
        var pendiente = new Solicitud(Guid.NewGuid(), Guid.NewGuid(), ModoTransaccion.Compra, "La quiero", precioPropuestoCop: 10_000, cantidad: 5);
        Assert.Throws<ReglaDeNegocioException>(() => pendiente.ProponerAjuste(true, 4, null));

        var s = VentaAceptada();
        Assert.Throws<ReglaDeNegocioException>(() => s.ProponerAjuste(true, 0, null));
        Assert.Throws<ReglaDeNegocioException>(() => s.ProponerAjuste(true, 10_000, null));
        Assert.Throws<ReglaDeNegocioException>(() => s.ProponerAjuste(true, 5, 0));
        Assert.Throws<ReglaDeNegocioException>(() => s.ProponerAjuste(true, 5, 9_000.5m));
        Assert.Throws<ReglaDeNegocioException>(() => s.ProponerAjuste(true, 5, 2_000_000_000));
        Assert.Throws<ReglaDeNegocioException>(() => s.ProponerAjuste(false, 5, 9_000)); // el comprador no cambia el precio
    }
}

