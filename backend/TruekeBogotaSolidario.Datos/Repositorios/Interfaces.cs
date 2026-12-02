using TruekeBogotaSolidario.Datos.Entidades;

namespace TruekeBogotaSolidario.Datos.Repositorios;

public enum OrdenPublicaciones { Recientes = 1, PrecioAsc = 2, PrecioDesc = 3 }

public class FiltroPublicaciones
{
    public int? CategoriaId { get; set; }
    public ModoTransaccion? Modo { get; set; }
    public CondicionProducto? Condicion { get; set; }
    /// <summary>true = solo mercancía nueva; false = solo segunda mano (todo lo demás); null = todo.</summary>
    public bool? EsMercanciaNueva { get; set; }
    public string? DepartamentoCodigo { get; set; }
    public string? MunicipioCodigo { get; set; }
    public string? Localidad { get; set; }
    public string? Texto { get; set; }
    public decimal? PrecioMin { get; set; }
    public decimal? PrecioMax { get; set; }
    public bool SoloVerificados { get; set; }
    /// <summary>Alertas de búsquedas guardadas: publicadas en (desde, hasta] y que no sean de esa persona.</summary>
    public DateTime? PublicadasDesde { get; set; }
    public DateTime? PublicadasHasta { get; set; }
    public Guid? ExcluirPropietarioId { get; set; }
    /// <summary>Solo las de esta cuenta (vitrina de un negocio).</summary>
    public Guid? PropietarioId { get; set; }
    public OrdenPublicaciones Orden { get; set; } = OrdenPublicaciones.Recientes;
    public int Pagina { get; set; } = 1;
    public int Tamano { get; set; } = 20;
}

/// <summary>
/// Unidad de trabajo: los repositorios solo agregan/consultan; TODOS los cambios de una operación
/// de negocio se confirman juntos en una única transacción (todo o nada).
/// Lanza ConflictoDeConcurrenciaException si otro proceso modificó los mismos registros.
/// </summary>
public interface IUnidadDeTrabajo
{
    Task GuardarCambiosAsync();
    /// <summary>Ejecuta varios guardados como una sola transacción (todo o nada), p. ej. cuando el orden de escritura importa.</summary>
    Task EnTransaccionAsync(Func<Task> trabajo);
}

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorIdAsync(Guid id);
    Task<Usuario?> ObtenerPorCorreoAsync(string correoNormalizado);
    Task<Usuario?> ObtenerPorGoogleSubAsync(string googleSub);
    Task<bool> ExisteCorreoAsync(string correoNormalizado);
    /// <summary>Busca por la forma canónica del correo (sin alias "+…" ni puntos de Gmail).</summary>
    Task<Usuario?> ObtenerPorCorreoCanonicoAsync(string correoCanonico);
    Task<bool> ExisteCorreoCanonicoAsync(string correoCanonico);
    Task<Usuario?> ObtenerPorCodigoInvitacionAsync(string codigo);
    Task<bool> ExisteCodigoInvitacionAsync(string codigo);
    /// <summary>Personas invitadas por <paramref name="invitadorId"/> cuya invitación ya se recompensó (desde la fecha, o todas si es null).</summary>
    Task<int> ContarInvitacionesRecompensadasAsync(Guid invitadorId, DateTime? desdeUtc);
    /// <summary>Administradores y SuperUsuarios activos (para alertas internas).</summary>
    Task<IReadOnlyList<Guid>> ListarIdsModeradoresAsync();
    /// <summary>Cuentas con el plan Negocio vigente y nombre comercial, activas: las verificadas primero y luego por nombre (sin tracking).</summary>
    Task<IReadOnlyList<Usuario>> ListarNegociosAsync(DateTime ahoraUtc, int maximo);
    /// <summary>Negocios vigentes con NIT registrado que un moderador aún no revisa, los más antiguos primero (sin tracking).</summary>
    Task<IReadOnlyList<Usuario>> ListarNegociosPorVerificarAsync(DateTime ahoraUtc, int maximo);
    /// <summary>SuperUsuarios activos (revisan las fundaciones).</summary>
    Task<IReadOnlyList<Guid>> ListarIdsSuperUsuariosAsync();
    /// <summary>Con tracking: planes pagos que vencen entre las fechas y a los que aún no se les envió recordatorio.</summary>
    Task<IReadOnlyList<Usuario>> ListarPlanesPorVencerAsync(DateTime desdeUtc, DateTime hastaUtc, int maximo);
    /// <summary>Con seguimiento: activaron el resumen semanal, tienen el correo verificado y no lo recibieron desde la fecha.</summary>
    Task<IReadOnlyList<Usuario>> ListarParaResumenSemanalAsync(DateTime enviadoAntesDeUtc, DateTime ahoraUtc, int maximo);
    /// <summary>
    /// Con seguimiento: cuentas con el correo verificado (ni eliminadas, ni suspendidas, ni de menores) a las que ya les toca el
    /// siguiente correo de reactivación según los días sin entrar (<c>PoliticaReactivacion</c>). Con <paramref name="soloConNovedades"/>,
    /// solo las que dieron su consentimiento expreso para novedades.
    /// </summary>
    Task<IReadOnlyList<Usuario>> ListarParaReactivacionAsync(DateTime ahoraUtc, bool soloConNovedades, int maximo);
    /// <summary>
    /// Cuentas activas (ni eliminadas ni suspendidas) a las que les falta recibir un bono de una sola vez que ya ganaron: perfil
    /// completo, o una publicación activa (visible, disponible o en negociación) desde <paramref name="publicadaHastaUtc"/> o antes.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListarConBonosPendientesAsync(DateTime publicadaHastaUtc, DateTime ahoraUtc, int maximo);
    Task<(int Premium, int Empresa)> ContarPlanesVigentesAsync(DateTime ahoraUtc);
    Task<IReadOnlyList<Usuario>> ObtenerPorVerificacionAsync(EstadoVerificacion estado);
    /// <summary>Cuentas activas con foto en ese estado, las más antiguas primero; con <paramref name="revisadasAntesDe"/>, solo las que nunca se intentaron revisar o se intentaron antes de esa fecha. Con seguimiento: el llamador las actualiza.</summary>
    Task<IReadOnlyList<Usuario>> ListarPorEstadoFotoAsync(EstadoFotoPerfil estado, int maximo, DateTime? revisadasAntesDe = null);
    Task<int> ContarPorEstadoFotoAsync(EstadoFotoPerfil estado);
    Task<int> ContarPorRolAsync(RolUsuarioEnum rol);
    /// <summary>Búsqueda para administración por nombre o correo (contiene). Más recientes primero.</summary>
    Task<(IReadOnlyList<Usuario> Items, int Total)> BuscarAsync(string? texto, bool soloSuspendidos, int pagina, int tamano, bool soloMenorDetectado = false);
    /// <summary>Consulta ligera (sin tracking) para validar sesiones JWT. Null si el usuario no existe.</summary>
    Task<int?> ObtenerVersionSeguridadAsync(Guid id);
    void Agregar(Usuario usuario);
}

public interface ICategoriaRepository
{
    Task<Categoria?> ObtenerPorIdAsync(int id);
    Task<IReadOnlyList<Categoria>> ListarAsync();
}

public interface IPublicacionRepository
{
    /// <summary>Incluye Categoria y Propietario.</summary>
    Task<Publicacion?> ObtenerPorIdAsync(Guid id);
    /// <summary>Visibles = Disponibles, no ocultas y de dueños no suspendidos. Destacadas vigentes primero (orden Recientes).</summary>
    Task<(IReadOnlyList<Publicacion> Items, int Total)> ListarVisiblesAsync(FiltroPublicaciones filtro, DateTime ahoraUtc);
    /// <summary>Títulos de publicaciones visibles cuyo título contiene todos los términos (para autocompletar), sin repetir.</summary>
    Task<IReadOnlyList<string>> SugerirTitulosAsync(string texto, int maximo, DateTime ahoraUtc);
    /// <summary>Visibles con coordenadas dentro del rectángulo indicado. Máximo <paramref name="maximo"/>.</summary>
    Task<IReadOnlyList<Publicacion>> ListarVisiblesEnAreaAsync(double minLat, double maxLat, double minLon, double maxLon,
        int? categoriaId, ModoTransaccion? modo, int maximo, DateTime ahoraUtc);
    /// <summary>Visibles SIN punto de entrega en los municipios indicados (se ubican por su localidad o municipio).</summary>
    Task<IReadOnlyList<Publicacion>> ListarVisiblesSinPuntoEnMunicipiosAsync(IReadOnlyCollection<string> municipios,
        int? categoriaId, ModoTransaccion? modo, int maximo, DateTime ahoraUtc);
    /// <summary>Visibles de un propietario (su perfil público).</summary>
    Task<(IReadOnlyList<Publicacion> Items, int Total)> ListarVisiblesDePropietarioAsync(Guid propietarioId, int pagina, int tamano, DateTime ahoraUtc);
    /// <summary>Visibles, en el orden de <paramref name="ids"/> no garantizado (favoritos).</summary>
    Task<IReadOnlyList<Publicacion>> ListarPorIdsAsync(IReadOnlyCollection<Guid> ids);
    Task<IReadOnlyList<Publicacion>> ListarPorPropietarioAsync(Guid propietarioId);
    Task<int> ContarActivasPorUsuarioAsync(Guid usuarioId);
    /// <summary>Publicaciones de venta (modo Compra) disponibles o en negociación del usuario, sin contar <paramref name="excepto"/>.</summary>
    Task<int> ContarVentasActivasAsync(Guid usuarioId, Guid? excepto = null);
    /// <summary>Unidades en venta de la cuenta: un objeto único cuenta 1; con existencias, las libres más las apartadas.</summary>
    Task<int> ContarUnidadesEnVentaAsync(Guid usuarioId, Guid? excepto = null);
    /// <summary>Destacadas vigentes y visibles, en orden aleatorio (vitrina del catálogo).</summary>
    Task<IReadOnlyList<Publicacion>> ListarDestacadasAsync(string? departamentoCodigo, string? municipioCodigo, int? categoriaId, int maximo, DateTime ahoraUtc);
    /// <summary>Disponibles o en negociación del usuario, CON tracking (para cancelarlas).</summary>
    Task<IReadOnlyList<Publicacion>> ListarActivasParaActualizarAsync(Guid propietarioId);
    /// <summary>La publicación más antigua del usuario que sigue activa (visible, disponible o en negociación) desde la fecha o antes.</summary>
    Task<Publicacion?> PrimeraActivaDesdeAsync(Guid propietarioId, DateTime publicadaHastaUtc);
    /// <summary>Cuántas publicaciones visibles en el catálogo tiene cada cuenta.</summary>
    Task<IReadOnlyDictionary<Guid, int>> ContarVisiblesPorPropietarioAsync(IReadOnlyCollection<Guid> propietarioIds, DateTime ahoraUtc);
    /// <summary>Cuántas de sus publicaciones (en cualquier estado) entraron al catálogo: las primeras siempre se revisan.</summary>
    Task<int> ContarAprobadasDePropietarioAsync(Guid propietarioId);
    /// <summary>Fila de revisión previa, sin seguimiento: primero las de más riesgo y luego las que llevan más tiempo esperando.</summary>
    Task<IReadOnlyList<Publicacion>> ListarPendientesModeracionAsync(int maximo);
    Task<int> ContarPendientesModeracionAsync();
    /// <summary>
    /// Con seguimiento y su dueño: disponibles, sin pregunta pendiente y sin actividad desde la fecha (ni publicada, impulsada,
    /// editada o confirmada, ni con solicitudes nuevas). Solo las de dueños activos.
    /// </summary>
    Task<IReadOnlyList<Publicacion>> ListarSinActividadAsync(DateTime sinActividadDesdeUtc, DateTime ahoraUtc, int maximo);
    /// <summary>Con seguimiento y su dueño: disponibles a las que se les preguntó antes de la fecha y nadie respondió.</summary>
    Task<IReadOnlyList<Publicacion>> ListarParaPausarAsync(DateTime preguntadasAntesDeUtc, int maximo);
    void Agregar(Publicacion publicacion);
}

public interface ISolicitudRepository
{
    /// <summary>Incluye Publicacion (con su dueño), Solicitante y los objetos ofrecidos.</summary>
    Task<Solicitud?> ObtenerPorIdAsync(Guid id);
    Task<IReadOnlyList<Solicitud>> ListarPorSolicitanteAsync(Guid solicitanteId);
    Task<IReadOnlyList<Solicitud>> ListarRecibidasAsync(Guid propietarioId);
    /// <summary>
    /// Solicitudes Pendientes (y Aceptada si <paramref name="incluirAceptada"/>) de la publicación, con tracking. Varias personas
    /// pueden estar interesadas a la vez; las pendientes mientras otra está aceptada forman la lista de espera.
    /// </summary>
    Task<IReadOnlyList<Solicitud>> ListarEnCursoPorPublicacionAsync(Guid publicacionId, bool incluirAceptada);
    /// <summary>Truekes en curso (Pendientes, y Aceptada si se pide) donde esa publicación se OFRECE a cambio. Con tracking e incluye la publicación pedida.</summary>
    Task<IReadOnlyList<Solicitud>> ListarEnCursoQueOfrecenAsync(Guid publicacionId, bool incluirAceptada);
    /// <summary>Esa publicación se le ofreció a ese usuario en un trueke pendiente, aceptado o completado (puede ver su detalle).</summary>
    Task<bool> SeLeOfrecioAsync(Guid publicacionOfrecidaId, Guid duenioPedidaId);
    /// <summary>Cuántas solicitudes Pendientes tiene cada publicación (las que no tienen, no aparecen).</summary>
    Task<IReadOnlyDictionary<Guid, int>> ContarPendientesPorPublicacionAsync(IReadOnlyCollection<Guid> publicacionIds);
    /// <summary>El usuario ya tiene una solicitud Pendiente o Aceptada para la publicación.</summary>
    Task<bool> ExisteEnCursoAsync(Guid publicacionId, Guid solicitanteId);
    /// <summary>
    /// Señales de confianza del perfil desde <paramref name="desdeUtc"/>: intercambios completados y no concretados en los que
    /// participó (como dueño o solicitante) y, de las solicitudes que recibió y aceptó, cuántas horas tardó en aceptarlas.
    /// </summary>
    Task<(int Completados, int NoConcretados, IReadOnlyList<double> HorasRespuesta)> ConfianzaAsync(Guid usuarioId, DateTime desdeUtc);
    Task<int> ContarPendientesPorSolicitanteAsync(Guid solicitanteId);
    /// <summary>Aceptada o Completada: el solicitante puede ver las coordenadas exactas.</summary>
    Task<bool> ExisteAceptadaAsync(Guid publicacionId, Guid solicitanteId);
    /// <summary>
    /// Aceptadas que deben cerrarse solas: con UNA confirmación y aceptadas antes de <paramref name="limiteConConfirmacion"/>
    /// (se completan), o SIN confirmaciones y aceptadas antes de <paramref name="limiteSinConfirmacion"/> (no concretadas).
    /// </summary>
    Task<IReadOnlyList<Guid>> ListarParaCierreAutomaticoAsync(DateTime limiteConConfirmacion, DateTime limiteSinConfirmacion, int maximo);
    /// <summary>
    /// Aceptadas sin las dos confirmaciones que ya deben recibir un recordatorio: el de entrega (aceptadas antes de
    /// <paramref name="limiteEntrega"/>) o el de cierre (a un día del cierre automático, con o sin una confirmación).
    /// </summary>
    Task<IReadOnlyList<Guid>> ListarParaRecordatorioAsync(DateTime limiteEntrega, DateTime limiteCierreConConfirmacion,
        DateTime limiteCierreSinConfirmacion, int maximo);
    /// <summary>En curso (Pendientes o Aceptadas) enviadas o recibidas por el usuario, CON tracking e incluyendo la Publicacion.</summary>
    Task<IReadOnlyList<Solicitud>> ListarPendientesDelUsuarioAsync(Guid usuarioId);
    /// <summary>Total de solicitudes que ha recibido la publicación (interés), en cualquier estado.</summary>
    Task<int> ContarPorPublicacionAsync(Guid publicacionId);
    /// <summary>Solicitudes que recibieron las publicaciones de esta cuenta desde la fecha (contactos).</summary>
    Task<int> ContarRecibidasDesdeAsync(Guid propietarioId, DateTime desdeUtc);
    void Agregar(Solicitud solicitud);
}

/// <summary>Historial de Eco-Puntos (los movimientos los crea Usuario; aquí solo se leen).</summary>
public interface IMovimientoEcoPuntosRepository
{
    Task<(IReadOnlyList<MovimientoEcoPuntos> Items, int Total)> ListarPorUsuarioAsync(Guid usuarioId, int pagina, int tamano);
    /// <summary>Puntos movidos por un concepto y una referencia (p. ej. el bono que dio una recarga).</summary>
    Task<int> SumarAsync(Guid usuarioId, ConceptoEcoPuntos concepto, Guid referenciaId);
    /// <summary>Veces que el usuario ganó puntos por ese concepto desde la fecha (topes por día o por mes).</summary>
    Task<int> ContarGanadosDesdeAsync(Guid usuarioId, ConceptoEcoPuntos concepto, DateTime desdeUtc);
}

/// <summary>
/// Totales de intercambios completados para la página de impacto. Nunca incluye datos de personas.
/// PorCategoria: intercambios por categoría de lo entregado (para estimar kilos y CO₂).
/// </summary>
public sealed record ImpactoLocalidad(string MunicipioCodigo, string Localidad, int Intercambios);

/// <summary>Filtros del panel de impacto (null = sin filtro).</summary>
public sealed record FiltroImpacto(DateTime? DesdeUtc = null, ModoTransaccion? Modo = null, string? MunicipioCodigo = null, string? Localidad = null);
public sealed record ImpactoMaterial(MaterialObjeto Material, int Objetos, decimal Kg, decimal KgCo2);
/// <param name="Intercambios">Intercambios completados (un trueke con objetos es uno solo); Objetos cuenta cada objeto entregado.</param>
/// <param name="KgDeclarados">Parte de los kilos que declaró quien publicó (el resto es el peso típico de la categoría).</param>
public sealed record TotalesImpacto(int Objetos, int Intercambios, int Truekes, int Compras, int Donaciones, int Personas,
    decimal Kg, decimal KgCo2, decimal KgDeclarados, IReadOnlyList<ImpactoMaterial> PorMaterial);

/// <summary>Registros de impacto (inmutables) y factores por material.</summary>
public interface IImpactoRepository
{
    Task<IReadOnlyList<FactorImpacto>> ListarFactoresAsync();
    /// <summary>Con seguimiento, para editarlo.</summary>
    Task<FactorImpacto?> ObtenerFactorAsync(MaterialObjeto material);
    Task<TotalesImpacto> TotalesAsync(FiltroImpacto filtro);
    /// <summary>Localidades con al menos <paramref name="minimo"/> intercambios desde la fecha, de más a menos activas.</summary>
    Task<IReadOnlyList<ImpactoLocalidad>> LocalidadesAsync(DateTime? desdeUtc, int minimo, int maximo);
    /// <summary>Lo que una persona entregó o recibió.</summary>
    Task<(int Objetos, decimal Kg, decimal KgCo2)> DeUsuarioAsync(Guid usuarioId);
    void Agregar(RegistroImpacto registro);
    /// <summary>Para los logros: donaciones que entregó para una necesidad de fundación y objetos que entregó ligados a una campaña.</summary>
    Task<(int DonacionesANecesidad, int EntregasDeCampana)> LogrosAsync(Guid usuarioId);
    Task<IReadOnlyList<MetaComunitaria>> ListarMetasAsync();
    /// <summary>Con seguimiento, para editarla o quitarla.</summary>
    Task<MetaComunitaria?> ObtenerMetaAsync(Guid id);
    Task<MetaComunitaria?> MetaDeLocalidadAsync(string municipioCodigo, string localidad);
    void AgregarMeta(MetaComunitaria meta);
    void QuitarMeta(MetaComunitaria meta);
}

public interface ITransaccionRepository
{
    /// <summary>Transacciones desde <paramref name="desdeUtc"/> en las que ESTE usuario recibió puntos (tope anti-farmeo).</summary>
    Task<int> ContarDesdeAsync(Guid usuarioId, DateTime desdeUtc);
    /// <summary>Intercambios completados desde la fecha en los que participó (entregó o recibió), con o sin puntos.</summary>
    Task<int> ContarCompletadosDesdeAsync(Guid usuarioId, DateTime desdeUtc);
    /// <summary>Intercambios por modo en los que ESTE usuario recibió puntos (logros: lo que el anti-farmeo dejó contar).</summary>
    Task<(int Truekes, int Compras, int Donaciones)> ContarConPuntosPorModoAsync(Guid usuarioId);
    /// <summary>¿Estas dos personas ya completaron, desde la fecha, un intercambio que otorgó puntos (en cualquier sentido)?</summary>
    Task<bool> ExisteConPuntosEntreDesdeAsync(Guid usuarioA, Guid usuarioB, DateTime desdeUtc);
    Task<IReadOnlyList<Transaccion>> ListarPorUsuarioAsync(Guid usuarioId);
    void Agregar(Transaccion transaccion);
}

public interface IPagoRepository
{
    Task<Pago?> ObtenerPorReferenciaAsync(string referencia);
    Task<Pago?> ObtenerUltimoAprobadoAsync(Guid usuarioId, ConceptoPago concepto);
    Task<int> ContarPendientesAsync(Guid usuarioId, DateTime desdeUtc);
    /// <summary>Evita pagar dos veces lo mismo (mismo concepto y, si aplica, misma publicación).</summary>
    Task<bool> ExistePendienteAsync(Guid usuarioId, ConceptoPago concepto, Guid? publicacionId);
    Task<IReadOnlyList<Pago>> ListarPendientesAnterioresAAsync(DateTime limiteUtc, int maximo);
    Task<IReadOnlyList<Pago>> ListarPorUsuarioAsync(Guid usuarioId, int maximo);
    /// <summary>Para administración (p. ej. RequiereRevision). Más antiguos primero.</summary>
    Task<(IReadOnlyList<Pago> Items, int Total)> ListarPorEstadoAsync(EstadoPago estado, int pagina, int tamano);
    /// <summary>Ingresos agrupados por mes, concepto y estado (aprobados y reembolsados) entre las fechas de resolución.</summary>
    Task<IReadOnlyList<ResumenIngresos>> ResumirIngresosAsync(DateTime desdeUtc, DateTime hastaUtc);
    /// <summary>Pagos aprobados o reembolsados resueltos entre las fechas (exportación contable), más antiguos primero.</summary>
    Task<IReadOnlyList<Pago>> ListarCobradosAsync(DateTime desdeUtc, DateTime hastaUtc, int maximo);
    void Agregar(Pago pago);
}

/// <summary>Lo que espera a un moderador, por categoría (insignias del panel, avisos y correo resumen).</summary>
public sealed record ConteoPendientesModeracion(int Publicaciones, int Denuncias, int Apelaciones, int Fotos, int Verificaciones,
    int Negocios, int Pqr, int Pagos, int Facturas, int Menores, int Fundaciones, int Empresas, int MensajesMarcados);

public interface IPendientesModeracionRepository
{
    /// <summary>Cuenta con los mismos filtros que las filas del panel (las denuncias, agrupadas por contenido denunciado).</summary>
    Task<ConteoPendientesModeracion> ContarAsync(DateTime ahoraUtc);
}

public sealed record ResumenIngresos(int Anio, int Mes, ConceptoPago Concepto, EstadoPago Estado, int Cantidad, long TotalCop);

public interface IFacturaRepository
{
    Task<Factura?> ObtenerAsync(Guid id);
    Task<Factura?> ObtenerPorPagoAsync(Guid pagoId);
    Task<IReadOnlyList<Factura>> ListarPorUsuarioAsync(Guid usuarioId, int maximo);
    /// <summary>Más antiguas primero (cola de emisión).</summary>
    Task<(IReadOnlyList<Factura> Items, int Total)> ListarPorEstadoAsync(EstadoFactura estado, int pagina, int tamano);
    Task<IReadOnlyList<Factura>> ListarPorPagosAsync(IReadOnlyCollection<Guid> pagoIds);
    void Agregar(Factura factura);
}

public interface IPqrRepository
{
    Task<Pqr?> ObtenerAsync(Guid id);
    Task<IReadOnlyList<Pqr>> ListarPorUsuarioAsync(Guid usuarioId, int maximo);
    /// <summary>Las de plazo más próximo primero. "Abierta" incluye las que están en trámite (pendientes de respuesta).</summary>
    Task<(IReadOnlyList<Pqr> Items, int Total)> ListarPorEstadoAsync(EstadoPqr estado, int pagina, int tamano);
    Task<bool> ExisteAbiertaParaPagoAsync(string pagoReferencia);
    Task<int> ContarDelUsuarioDesdeAsync(Guid usuarioId, DateTime desdeUtc);
    /// <summary>Canal público: cuántas radicó ese correo desde la fecha (límite diario por correo).</summary>
    Task<int> ContarPublicasDelCorreoDesdeAsync(string correo, DateTime desdeUtc);
    Task<Pqr?> ObtenerPorRadicadoAsync(string radicado);
    void Agregar(Pqr pqr);
}

public interface IEstadisticaRepository
{
    /// <summary>Suma (y guarda) vistas por publicación y día. Seguro con varias instancias de la API a la vez.</summary>
    Task SumarVistasAsync(IReadOnlyCollection<(Guid PublicacionId, DateTime Dia, int Vistas)> vistas);
    Task<IReadOnlyList<EstadisticaPublicacionDiaria>> SerieAsync(Guid publicacionId, DateTime desdeUtc);
    Task<IReadOnlyDictionary<Guid, int>> TotalesAsync(IReadOnlyCollection<Guid> publicacionIds);
    /// <summary>Vistas por publicación y día desde la fecha (para el panel de toda la cuenta).</summary>
    Task<IReadOnlyList<EstadisticaPublicacionDiaria>> SerieDeAsync(IReadOnlyCollection<Guid> publicacionIds, DateTime desdeUtc);
}

/// <summary>Usado por el health check de readiness.</summary>
public interface ISaludBaseDatos
{
    Task<bool> PuedeConectarAsync(CancellationToken ct);
}

public interface IAuditoriaRepository
{
    void Agregar(AuditoriaEvento evento);
}

public interface ISesionRefreshRepository
{
    Task<SesionRefresh?> ObtenerPorHashAsync(string tokenHash);
    /// <summary>Revoca (sin guardar) todos los tokens vigentes de la familia.</summary>
    Task RevocarFamiliaAsync(Guid familiaId, DateTime ahoraUtc);
    /// <summary>Revoca (sin guardar) todos los tokens vigentes del usuario: cierre de sesión global.</summary>
    Task RevocarTodasDelUsuarioAsync(Guid usuarioId, DateTime ahoraUtc);
    /// <summary>Elimina (y guarda) hasta <paramref name="maximo"/> tokens vencidos o revocados antes de la fecha. Devuelve cuántos.</summary>
    Task<int> PurgarAsync(DateTime antesDeUtc, int maximo);
    void Agregar(SesionRefresh sesion);
}

public interface ITokenUsoUnicoRepository
{
    Task<TokenUsoUnico?> ObtenerPorHashAsync(string tokenHash, PropositoToken proposito);
    /// <summary>Consume (sin guardar) los tokens vigentes de ese propósito: solo el último enlace enviado sirve.</summary>
    Task InvalidarVigentesAsync(Guid usuarioId, PropositoToken proposito, DateTime ahoraUtc);
    Task<int> ContarDesdeAsync(Guid usuarioId, PropositoToken proposito, DateTime desdeUtc);
    Task<int> PurgarAsync(DateTime antesDeUtc, int maximo);
    void Agregar(TokenUsoUnico token);
}

public interface INotificacionRepository
{
    Task<Notificacion?> ObtenerAsync(Guid id, Guid usuarioId);
    Task<(IReadOnlyList<Notificacion> Items, int Total)> ListarAsync(Guid usuarioId, bool soloNoLeidas, int pagina, int tamano);
    Task<IReadOnlyList<Notificacion>> ListarTodasAsync(Guid usuarioId, int maximo);
    Task<int> ContarNoLeidasAsync(Guid usuarioId);
    /// <summary>Marca (sin guardar) hasta 1000 notificaciones no leídas.</summary>
    Task MarcarTodasLeidasAsync(Guid usuarioId, DateTime ahoraUtc);
    Task<int> PurgarLeidasAsync(DateTime leidasAntesDeUtc, int maximo);
    /// <summary>¿El usuario recibió desde esa fecha una notificación de ese tipo sobre alguna publicación de ese propietario?</summary>
    Task<bool> ExisteSobrePublicacionDeAsync(Guid usuarioId, string tipo, Guid propietarioId, DateTime desdeUtc);
    void Agregar(Notificacion notificacion);
}

public interface IConversacionRepository
{
    /// <summary>Incluye Solicitud (con Publicacion), Duenio y Solicitante.</summary>
    Task<Conversacion?> ObtenerAsync(Guid id);
    Task<IReadOnlyDictionary<Guid, Guid>> IdsPorSolicitudAsync(IReadOnlyCollection<Guid> solicitudIds);
    /// <summary>Del usuario (como dueño o solicitante), más recientes primero. Incluye Solicitud/Publicacion y participantes.</summary>
    Task<IReadOnlyList<Conversacion>> ListarDeUsuarioAsync(Guid usuarioId, int maximo);
    /// <summary>Mensajes NO leídos que otros enviaron al usuario, por conversación.</summary>
    Task<IReadOnlyDictionary<Guid, int>> ContarNoLeidosAsync(Guid usuarioId, IReadOnlyCollection<Guid> conversacionIds);
    Task<IReadOnlyDictionary<Guid, Mensaje>> UltimosMensajesAsync(IReadOnlyCollection<Guid> conversacionIds);
    /// <summary>Más recientes primero, anteriores a <paramref name="antesDeUtc"/> si se indica.</summary>
    Task<IReadOnlyList<Mensaje>> ListarMensajesAsync(Guid conversacionId, DateTime? antesDeUtc, int tamano);
    /// <summary>Marca (sin guardar) como leídos los mensajes que recibió <paramref name="lectorId"/>. Devuelve la fecha del más reciente marcado.</summary>
    Task<DateTime?> MarcarLeidosAsync(Guid conversacionId, Guid lectorId, DateTime ahoraUtc);
    /// <summary>
    /// Marca (sin guardar) como entregados los mensajes que recibió <paramref name="receptorId"/> (de una conversación o de todas las suyas).
    /// Devuelve, por conversación, el autor y la fecha del mensaje más reciente marcado.
    /// </summary>
    Task<IReadOnlyList<(Guid ConversacionId, Guid AutorId, DateTime HastaUtc)>> MarcarEntregadosAsync(Guid receptorId, Guid? conversacionId, DateTime ahoraUtc);
    /// <summary>Incluye la Conversacion.</summary>
    Task<Mensaje?> ObtenerMensajeAsync(Guid id);
    Task<int> ContarMensajesDelAutorDesdeAsync(Guid autorId, DateTime desdeUtc);
    Task<int> ContarFotosDelAutorDesdeAsync(Guid autorId, DateTime desdeUtc);
    Task<IReadOnlyList<Mensaje>> ListarMensajesDelAutorAsync(Guid autorId, int maximo);
    /// <summary>¿Ya hay un mensaje marcado en la conversación desde esa fecha? (para no repetir el aviso a moderación).</summary>
    Task<bool> ExisteMarcadoDesdeAsync(Guid conversacionId, DateTime desdeUtc);
    /// <summary>Marcados sin revisar (ni ocultos), los más antiguos primero. Incluye la Conversacion (sin tracking).</summary>
    Task<IReadOnlyList<Mensaje>> ListarMarcadosPendientesAsync(int maximo);
    /// <summary>Hasta <paramref name="cuantos"/> mensajes antes y después del indicado (incluido), en orden cronológico (sin tracking).</summary>
    Task<IReadOnlyList<Mensaje>> ContextoAsync(Mensaje mensaje, int cuantos);
    void Agregar(Conversacion conversacion);
    void AgregarMensaje(Mensaje mensaje);
}

public interface IBloqueoRepository
{
    Task<Bloqueo?> ObtenerAsync(Guid bloqueadorId, Guid bloqueadoId);
    /// <summary>true si cualquiera de los dos bloqueó al otro.</summary>
    Task<bool> ExisteEntreAsync(Guid a, Guid b);
    /// <summary>Personas con las que el usuario tiene un bloqueo en cualquier dirección.</summary>
    Task<IReadOnlySet<Guid>> RelacionadosAsync(Guid usuarioId);
    /// <summary>A quiénes bloqueó el usuario (incluye al bloqueado), más recientes primero.</summary>
    Task<IReadOnlyList<Bloqueo>> ListarDeAsync(Guid bloqueadorId);
    void Agregar(Bloqueo bloqueo);
    void Quitar(Bloqueo bloqueo);
}

public interface IDenunciaRepository
{
    Task<Denuncia?> ObtenerAsync(Guid id);
    Task<bool> ExisteAsync(Guid denuncianteId, TipoObjetoDenuncia tipo, Guid objetivoId);
    /// <summary>Denuncias sobre el contenido, en cualquier estado.</summary>
    Task<int> ContarSobreObjetivoAsync(TipoObjetoDenuncia tipo, Guid objetivoId);
    Task<int> ContarDelDenuncianteDesdeAsync(Guid denuncianteId, DateTime desdeUtc);
    /// <summary>Más antiguas primero (cola de moderación).</summary>
    Task<IReadOnlyList<Denuncia>> ListarPorEstadoAsync(EstadoDenuncia estado, int maximo);
    /// <summary>Pendientes sobre el mismo objetivo (con tracking): se resuelven juntas.</summary>
    Task<IReadOnlyList<Denuncia>> PendientesDelObjetivoAsync(TipoObjetoDenuncia tipo, Guid objetivoId);
    Task<IReadOnlyList<Denuncia>> ListarDelDenuncianteAsync(Guid denuncianteId, int maximo);
    /// <summary>Denuncias procedentes (Resuelta) contra el usuario, más recientes primero.</summary>
    Task<IReadOnlyList<Denuncia>> ListarRecibidasAsync(Guid denunciadoId, int maximo);
    Task<IReadOnlyList<Denuncia>> DeResolucionAsync(Guid resolucionId);
    /// <summary>Decisiones de moderación (no denuncias sueltas) que ocultaron contenido de esta persona desde la fecha.</summary>
    Task<int> ContarConfirmadasContraAsync(Guid denunciadoId, DateTime desdeUtc);
    void Agregar(Denuncia denuncia);

    // ---- Apelaciones (descargos de la persona denunciada)
    Task<Apelacion?> ObtenerApelacionAsync(Guid id);
    Task<bool> ExisteApelacionAsync(Guid resolucionId);
    Task<IReadOnlyDictionary<Guid, Apelacion>> ApelacionesDeResolucionesAsync(IReadOnlyCollection<Guid> resolucionIds);
    /// <summary>Más antiguas primero (cola de moderación).</summary>
    Task<IReadOnlyList<Apelacion>> ListarApelacionesAsync(EstadoApelacion estado, int maximo);
    Task<IReadOnlyList<Apelacion>> ListarApelacionesDelUsuarioAsync(Guid usuarioId, int maximo);
    void AgregarApelacion(Apelacion apelacion);
}

public interface IBusquedaGuardadaRepository
{
    /// <summary>Más recientes primero.</summary>
    Task<IReadOnlyList<BusquedaGuardada>> DeUsuarioAsync(Guid usuarioId);
    Task<BusquedaGuardada?> ObtenerAsync(Guid id);
    /// <summary>Con alertas activas y de cuentas activas, las revisadas hace más tiempo primero (con tracking).</summary>
    Task<IReadOnlyList<BusquedaGuardada>> ListarParaAlertasAsync(DateTime revisadasAntesDeUtc, int maximo);
    void Agregar(BusquedaGuardada b);
    void Quitar(BusquedaGuardada b);
}

public interface IDeseoRepository
{
    /// <summary>Con tracking, más recientes primero.</summary>
    Task<IReadOnlyList<Deseo>> DeUsuarioAsync(Guid usuarioId);
    Task<Deseo?> ObtenerAsync(Guid id);
    /// <summary>Públicos y no ocultos de esas personas (sin tracking): los que ven las demás.</summary>
    Task<IReadOnlyList<Deseo>> VisiblesDeUsuariosAsync(IReadOnlyCollection<Guid> usuarioIds);
    /// <summary>Con avisos activos y de cuentas activas, los revisados hace más tiempo primero (con tracking).</summary>
    Task<IReadOnlyList<Deseo>> ListarParaAvisosAsync(DateTime revisadosAntesDeUtc, int maximo);
    void Agregar(Deseo d);
    void Quitar(Deseo d);
}

public interface IFundacionRepository
{
    /// <summary>Con tracking.</summary>
    Task<Fundacion?> DeUsuarioAsync(Guid usuarioId);
    /// <summary>Por estado, las más antiguas primero (sin tracking).</summary>
    Task<IReadOnlyList<Fundacion>> PorEstadoAsync(EstadoFundacion estado, int maximo);
    /// <summary>¿Otra cuenta ya tiene ese NIT pendiente o aprobado?</summary>
    Task<bool> NitEnUsoAsync(string nit, Guid excluirUsuarioId);
    /// <summary>Aprobadas de cuentas activas (ni suspendidas ni eliminadas), con su cuenta, por nombre (sin tracking).</summary>
    Task<IReadOnlyList<(Fundacion Fundacion, Usuario Usuario)>> ListarVisiblesAsync(int maximo);
    /// <summary>Con tracking: las abiertas (urgentes primero, luego las más recientes) y al final las cubiertas.</summary>
    Task<IReadOnlyList<NecesidadFundacion>> NecesidadesAsync(Guid fundacionId);
    /// <summary>Las que siguen abiertas (sin cubrir) de estas fundaciones, sin tracking.</summary>
    Task<IReadOnlyList<NecesidadFundacion>> NecesidadesAbiertasAsync(IReadOnlyCollection<Guid> fundacionIds);
    /// <summary>Con tracking, para sumarle lo recibido; null si la fundación la borró.</summary>
    Task<(NecesidadFundacion Necesidad, Fundacion Fundacion)?> NecesidadParaActualizarAsync(Guid necesidadId);
    /// <summary>La necesidad con la fundación que la publicó (sin tracking); null si ya no existe.</summary>
    Task<(NecesidadFundacion Necesidad, Fundacion Fundacion)?> NecesidadConFundacionAsync(Guid necesidadId);
    void Agregar(Fundacion f);
    void Quitar(Fundacion f);
    void AgregarNecesidad(NecesidadFundacion n);
    void QuitarNecesidad(NecesidadFundacion n);
}

/// <summary>Lo que va a un informe: el registro inmutable y si alguna de las partes adjuntó foto de la entrega.</summary>
public sealed record RegistroParaInforme(RegistroImpacto Registro, bool ConEvidencia);
/// <summary>Avance de una campaña: publicaciones ligadas y lo que ya se entregó.</summary>
public sealed record AvanceCampana(Guid CampanaId, int Publicaciones, int Objetos, decimal Kg, decimal KgCo2);
/// <summary>Un informe sin su contenido (para listarlos).</summary>
public sealed record InformeResumen(Guid Id, Guid EmpresaId, Guid? CampanaId, DateOnly Desde, DateOnly Hasta, DateTime EmitidoUtc,
    string Versiones, string Huella);

public interface IEmpresaRepository
{
    /// <summary>Con tracking.</summary>
    Task<Empresa?> ObtenerAsync(Guid empresaId);
    /// <summary>La membresía activa de la cuenta con su empresa (con tracking); null si no pertenece a ninguna.</summary>
    Task<(MiembroEmpresa Miembro, Empresa Empresa)?> MembresiaAsync(Guid usuarioId);
    /// <summary>Miembros activos e invitaciones (con tracking): primero los Admin, luego por fecha.</summary>
    Task<IReadOnlyList<MiembroEmpresa>> MiembrosAsync(Guid empresaId);
    /// <summary>Con tracking; null si el código no existe.</summary>
    Task<MiembroEmpresa?> InvitacionPorCodigoAsync(string codigoHash);
    /// <summary>¿Otra empresa ya tiene ese NIT pendiente o aprobado?</summary>
    Task<bool> NitEnUsoAsync(string nit, Guid excluirEmpresaId);
    /// <summary>Por estado (null = todas), las más antiguas primero (sin tracking).</summary>
    Task<IReadOnlyList<Empresa>> PorEstadoAsync(EstadoEmpresa? estado, int maximo);
    /// <summary>Más recientes primero (sin tracking).</summary>
    Task<IReadOnlyList<Campana>> CampanasAsync(Guid empresaId);
    /// <summary>Con tracking.</summary>
    Task<Campana?> CampanaAsync(Guid campanaId);
    Task<IReadOnlyDictionary<Guid, AvanceCampana>> AvanceCampanasAsync(Guid empresaId);
    /// <summary>
    /// Registros de impacto de las campañas de la empresa (o de una sola) con fecha en [desde, hasta), por fecha. Sin tracking.
    /// </summary>
    Task<IReadOnlyList<RegistroParaInforme>> RegistrosParaInformeAsync(Guid empresaId, Guid? campanaId, DateTime desdeUtc, DateTime hastaUtc);
    Task<IReadOnlyList<InformeResumen>> InformesAsync(Guid empresaId);
    /// <summary>Sin tracking (es inmutable).</summary>
    Task<InformeImpacto?> InformeAsync(Guid informeId);
    void Agregar(Empresa e);
    void AgregarMiembro(MiembroEmpresa m);
    void QuitarMiembro(MiembroEmpresa m);
    void AgregarCampana(Campana c);
    void AgregarInforme(InformeImpacto i);
}

public interface IEvidenciaEntregaRepository
{
    Task<IReadOnlyList<EvidenciaEntrega>> DeSolicitudAsync(Guid solicitudId);
    /// <summary>Cuántas fotos tiene cada solicitud (solo las que tienen alguna).</summary>
    Task<IReadOnlyDictionary<Guid, int>> ContarAsync(IReadOnlyCollection<Guid> solicitudIds);
    void Agregar(EvidenciaEntrega e);
}

public interface ISuscripcionPushRepository
{
    Task<SuscripcionPush?> PorEndpointAsync(string endpoint);
    /// <summary>De la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<SuscripcionPush>> DeUsuarioAsync(Guid usuarioId);
    void Agregar(SuscripcionPush s);
    void Quitar(SuscripcionPush s);
    /// <summary>Borra (y guarda) las suscripciones con esos Id: las que el servicio de push dio por vencidas.</summary>
    Task EliminarAsync(IReadOnlyCollection<Guid> ids);
}

public interface IFavoritoRepository
{
    Task<Favorito?> ObtenerAsync(Guid usuarioId, Guid publicacionId);
    /// <summary>De la lista dada, cuáles son favoritas del usuario (para marcar el catálogo).</summary>
    Task<IReadOnlySet<Guid>> FiltrarFavoritasAsync(Guid usuarioId, IReadOnlyCollection<Guid> publicacionIds);
    /// <summary>Ids de las favoritas, más recientes primero.</summary>
    Task<(IReadOnlyList<Guid> Ids, int Total)> ListarAsync(Guid usuarioId, int pagina, int tamano);
    Task<int> ContarAsync(Guid usuarioId);
    /// <summary>Cuántas personas guardaron alguna de estas publicaciones (suma por publicación).</summary>
    Task<int> ContarDePublicacionesAsync(IReadOnlyCollection<Guid> publicacionIds);
    /// <summary>Cuántas personas guardaron la publicación.</summary>
    Task<int> ContarPorPublicacionAsync(Guid publicacionId);
    void Agregar(Favorito favorito);
    void Quitar(Favorito favorito);
}

public interface ICalificacionRepository
{
    Task<Calificacion?> ObtenerAsync(Guid id);
    Task<bool> ExisteAsync(Guid solicitudId, Guid autorId);
    /// <summary>De las solicitudes dadas, cuáles ya calificó el autor.</summary>
    Task<IReadOnlySet<Guid>> SolicitudesCalificadasPorAsync(Guid autorId, IReadOnlyCollection<Guid> solicitudIds);
    /// <summary>Recibidas por el usuario, más recientes primero; incluye Autor.</summary>
    Task<(IReadOnlyList<Calificacion> Items, int Total)> ListarRecibidasAsync(Guid calificadoId, int pagina, int tamano);
    Task<IReadOnlyList<Calificacion>> ListarDelAutorAsync(Guid autorId, int maximo);
    /// <summary>Cuántas calificaciones (que cuentan en el promedio) tiene de 1, 2, 3, 4 y 5 estrellas (índices 0 a 4).</summary>
    Task<IReadOnlyList<int>> DistribucionAsync(Guid calificadoId);
    /// <summary>¿El autor ya dejó a esa persona, desde la fecha, una calificación que cuenta en el promedio?</summary>
    Task<bool> ExisteContadaEntreDesdeAsync(Guid autorId, Guid calificadoId, DateTime desdeUtc);
    void Agregar(Calificacion calificacion);
}

public interface IComentarioRepository
{
    Task<Comentario?> ObtenerPorIdAsync(Guid id);
    /// <summary>
    /// Incluye Autor. Más recientes primero. Si <paramref name="incluirOcultos"/> es false, no se devuelven los ocultos
    /// ni los de autores suspendidos.
    /// </summary>
    Task<(IReadOnlyList<Comentario> Items, int Total)> ListarPorPublicacionAsync(Guid publicacionId, bool incluirOcultos, int pagina, int tamano, DateTime ahoraUtc);
    Task<int> ContarDelAutorDesdeAsync(Guid autorId, DateTime desdeUtc);
    /// <summary>CON tracking (exportación y ocultamiento al eliminar la cuenta).</summary>
    Task<IReadOnlyList<Comentario>> ListarDelAutorAsync(Guid autorId, int maximo);
    void Agregar(Comentario comentario);
}
