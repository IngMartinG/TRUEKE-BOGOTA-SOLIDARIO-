using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TruekeBogotaSolidario.Datos.Common;
using TruekeBogotaSolidario.Datos.Contexto;
using TruekeBogotaSolidario.Datos.Entidades;

namespace TruekeBogotaSolidario.Datos.Repositorios;

public sealed class UnidadDeTrabajo : IUnidadDeTrabajo
{
    private readonly TruekeDbContext _db;
    public UnidadDeTrabajo(TruekeDbContext db) => _db = db;

    public async Task GuardarCambiosAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflictoDeConcurrenciaException("El recurso fue modificado por otra operación. Vuelve a intentarlo.", ex);
        }
        catch (DbUpdateException ex)
        {
            // p. ej. correo duplicado por registro simultáneo (índice único)
            throw new ConflictoDeConcurrenciaException("No se pudo guardar por un conflicto con otro registro.", ex);
        }
    }

    public async Task EnTransaccionAsync(Func<Task> trabajo)
    {
        if (!_db.Database.IsRelational()) { await trabajo(); return; } // InMemory (desarrollo) no tiene transacciones
        // Con reintentos de PostgreSQL activos, la transacción debe ir dentro de la estrategia de ejecución.
        await _db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            await trabajo();
            await tx.CommitAsync();
        });
    }
}

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly TruekeDbContext _db;
    public UsuarioRepository(TruekeDbContext db) => _db = db;

    public Task<Usuario?> ObtenerPorIdAsync(Guid id) => _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
    public Task<Usuario?> ObtenerPorCorreoAsync(string correo) => _db.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);
    public Task<Usuario?> ObtenerPorGoogleSubAsync(string googleSub) => _db.Usuarios.FirstOrDefaultAsync(u => u.GoogleSub == googleSub);
    public Task<bool> ExisteCorreoAsync(string correo) => _db.Usuarios.AnyAsync(u => u.Correo == correo);
    public Task<Usuario?> ObtenerPorCorreoCanonicoAsync(string correoCanonico) => _db.Usuarios.FirstOrDefaultAsync(u => u.CorreoCanonico == correoCanonico);
    public Task<bool> ExisteCorreoCanonicoAsync(string correoCanonico) => _db.Usuarios.AnyAsync(u => u.CorreoCanonico == correoCanonico);
    public Task<Usuario?> ObtenerPorCodigoInvitacionAsync(string codigo) => _db.Usuarios.FirstOrDefaultAsync(u => u.CodigoInvitacion == codigo);
    public Task<bool> ExisteCodigoInvitacionAsync(string codigo) => _db.Usuarios.AnyAsync(u => u.CodigoInvitacion == codigo);
    public Task<int> ContarInvitacionesRecompensadasAsync(Guid invitadorId, DateTime? desdeUtc)
        => _db.Usuarios.CountAsync(u => u.InvitadoPorId == invitadorId && u.RecompensaInvitacionUtc != null
            && (desdeUtc == null || u.RecompensaInvitacionUtc >= desdeUtc));

    private IQueryable<Usuario> NegociosVigentes(DateTime ahoraUtc) => NegociosVigentes(_db, ahoraUtc);

    internal static IQueryable<Usuario> NegociosVigentes(TruekeDbContext db, DateTime ahoraUtc)
        => db.Usuarios.AsNoTracking().Where(u => u.TipoCuenta == TipoCuenta.Empresa && u.FechaVencimientoSuscripcion > ahoraUtc
            && u.NombreComercial != null && !u.EstaEliminado && !(u.EstaSuspendido && (u.SuspendidoHasta == null || u.SuspendidoHasta > ahoraUtc)));

    public async Task<IReadOnlyList<Usuario>> ListarNegociosAsync(DateTime ahoraUtc, int maximo)
        => await NegociosVigentes(ahoraUtc).OrderByDescending(u => u.NitVerificadoUtc != null).ThenBy(u => u.NombreComercial).ThenBy(u => u.Id)
            .Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<IReadOnlyList<Usuario>> ListarNegociosPorVerificarAsync(DateTime ahoraUtc, int maximo)
        => await NegociosPorVerificar(_db, ahoraUtc).OrderBy(u => u.FechaRegistro).Take(Math.Clamp(maximo, 1, 200)).ToListAsync();

    internal static IQueryable<Usuario> NegociosPorVerificar(TruekeDbContext db, DateTime ahoraUtc)
        => NegociosVigentes(db, ahoraUtc).Where(u => u.Nit != null && u.NitVerificadoUtc == null && u.NitRechazadoUtc == null);

    public async Task<IReadOnlyList<Guid>> ListarIdsModeradoresAsync()
        => await _db.Usuarios.AsNoTracking()
            .Where(u => (u.Rol == RolUsuarioEnum.Administrador || u.Rol == RolUsuarioEnum.SuperUsuario) && !u.EstaEliminado && !u.EstaSuspendido)
            .Select(u => u.Id).Take(100).ToListAsync();

    public async Task<IReadOnlyList<Guid>> ListarIdsSuperUsuariosAsync()
        => await _db.Usuarios.AsNoTracking()
            .Where(u => u.Rol == RolUsuarioEnum.SuperUsuario && !u.EstaEliminado && !u.EstaSuspendido)
            .Select(u => u.Id).Take(100).ToListAsync();

    public async Task<IReadOnlyList<Usuario>> ListarPlanesPorVencerAsync(DateTime desdeUtc, DateTime hastaUtc, int maximo)
        => await _db.Usuarios
            .Where(u => (u.TipoCuenta == TipoCuenta.Premium || u.TipoCuenta == TipoCuenta.Empresa) && !u.EstaEliminado
                        && u.FechaVencimientoSuscripcion > desdeUtc && u.FechaVencimientoSuscripcion <= hastaUtc
                        && (u.RecordatorioVencimientoPara == null || u.RecordatorioVencimientoPara != u.FechaVencimientoSuscripcion))
            .OrderBy(u => u.FechaVencimientoSuscripcion).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<IReadOnlyList<Usuario>> ListarParaResumenSemanalAsync(DateTime enviadoAntesDeUtc, DateTime ahoraUtc, int maximo)
        => await _db.Usuarios
            .Where(u => u.ResumenSemanal && u.CorreoVerificado && !u.EstaEliminado
                        && !(u.EstaSuspendido && (u.SuspendidoHasta == null || u.SuspendidoHasta > ahoraUtc))
                        && (u.ResumenSemanalEnviadoUtc == null || u.ResumenSemanalEnviadoUtc < enviadoAntesDeUtc))
            .OrderBy(u => u.ResumenSemanalEnviadoUtc).ThenBy(u => u.Id).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<IReadOnlyList<Usuario>> ListarParaReactivacionAsync(DateTime ahoraUtc, bool soloConNovedades, int maximo)
    {
        var d = PoliticaReactivacion.DiasPorCorreo; // 4 tramos fijos: cada uno con su propio umbral de inactividad
        var (c0, c1, c2, c3) = (ahoraUtc.AddDays(-d[0]), ahoraUtc.AddDays(-d[1]), ahoraUtc.AddDays(-d[2]), ahoraUtc.AddDays(-d[3]));
        var entreCorreos = ahoraUtc.AddDays(-PoliticaReactivacion.DiasMinimosEntreCorreos);
        return await _db.Usuarios
            .Where(u => u.AvisosReactivacion && u.CorreoVerificado && !u.EstaEliminado && u.MenorDetectadoUtc == null
                        && !(u.EstaSuspendido && (u.SuspendidoHasta == null || u.SuspendidoHasta > ahoraUtc))
                        && (!soloConNovedades || u.AceptaNovedades)
                        && (u.ReactivacionEnviadoUtc == null || u.ReactivacionEnviadoUtc <= entreCorreos)
                        && ((u.ReactivacionEnviados == 0 && (u.UltimaActividadUtc ?? u.FechaRegistro) <= c0)
                            || (u.ReactivacionEnviados == 1 && (u.UltimaActividadUtc ?? u.FechaRegistro) <= c1)
                            || (u.ReactivacionEnviados == 2 && (u.UltimaActividadUtc ?? u.FechaRegistro) <= c2)
                            || (u.ReactivacionEnviados == 3 && (u.UltimaActividadUtc ?? u.FechaRegistro) <= c3)))
            .OrderBy(u => u.UltimaActividadUtc ?? u.FechaRegistro).ThenBy(u => u.Id).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();
    }

    public async Task<IReadOnlyList<Guid>> ListarConBonosPendientesAsync(DateTime publicadaHastaUtc, DateTime ahoraUtc, int maximo)
        => await _db.Usuarios.AsNoTracking()
            .Where(u => !u.EstaEliminado && !(u.EstaSuspendido && (u.SuspendidoHasta == null || u.SuspendidoHasta > ahoraUtc))
                        && ((!u.BonoPerfilCompletoOtorgado && u.CorreoVerificado && u.FotoUrl != null
                             && u.Localidad != Usuario.LocalidadSinEspecificar && u.Localidad != "")
                            || (!u.BonoPrimeraPublicacionOtorgado && _db.Publicaciones.Any(p => p.PropietarioId == u.Id && !p.EstaOculta && p.EstadoModeracion == EstadoModeracion.Aprobada
                                && p.FechaPublicacion <= publicadaHastaUtc
                                && (p.Estado == EstadoPublicacionEnum.Disponible || p.Estado == EstadoPublicacionEnum.EnNegociacion
                                    || p.Estado == EstadoPublicacionEnum.Agotada)))))
            .OrderBy(u => u.FechaRegistro).Select(u => u.Id).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<(int Premium, int Empresa)> ContarPlanesVigentesAsync(DateTime ahoraUtc)
    {
        var conteos = await _db.Usuarios.AsNoTracking()
            .Where(u => (u.TipoCuenta == TipoCuenta.Premium || u.TipoCuenta == TipoCuenta.Empresa) && u.FechaVencimientoSuscripcion > ahoraUtc && !u.EstaEliminado)
            .GroupBy(u => u.TipoCuenta).Select(g => new { g.Key, Total = g.Count() }).ToListAsync();
        return (conteos.FirstOrDefault(c => c.Key == TipoCuenta.Premium)?.Total ?? 0, conteos.FirstOrDefault(c => c.Key == TipoCuenta.Empresa)?.Total ?? 0);
    }
    public async Task<IReadOnlyList<Usuario>> ObtenerPorVerificacionAsync(EstadoVerificacion estado)
        => await _db.Usuarios.AsNoTracking().Where(u => u.EstadoVerificacion == estado).OrderBy(u => u.FechaRegistro).Take(200).ToListAsync();
    public async Task<IReadOnlyList<Usuario>> ListarPorEstadoFotoAsync(EstadoFotoPerfil estado, int maximo, DateTime? revisadasAntesDe = null)
        => await _db.Usuarios.Where(u => u.EstadoFoto == estado && u.FotoUrl != null && !u.EstaEliminado
            && (revisadasAntesDe == null || u.FotoRevisadaUtc == null || u.FotoRevisadaUtc < revisadasAntesDe))
            .OrderBy(u => u.FechaRegistro).Take(maximo).ToListAsync();
    public Task<int> ContarPorEstadoFotoAsync(EstadoFotoPerfil estado)
        => _db.Usuarios.CountAsync(u => u.EstadoFoto == estado && u.FotoUrl != null && !u.EstaEliminado);
    public Task<int> ContarPorRolAsync(RolUsuarioEnum rol) => _db.Usuarios.CountAsync(u => u.Rol == rol);

    public async Task<(IReadOnlyList<Usuario> Items, int Total)> BuscarAsync(string? texto, bool soloSuspendidos, int pagina, int tamano, bool soloMenorDetectado = false)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = _db.Usuarios.AsNoTracking().Where(u => !u.EstaEliminado);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim().ToLowerInvariant();
            q = q.Where(u => u.Correo.Contains(t) || u.NombreCompleto.ToLower().Contains(t)); // el correo ya se guarda en minúsculas
        }
        if (soloSuspendidos) q = q.Where(u => u.EstaSuspendido);
        if (soloMenorDetectado) q = q.Where(u => u.MenorDetectadoUtc != null);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(u => u.FechaRegistro).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }
    public async Task<int?> ObtenerVersionSeguridadAsync(Guid id)
        => await _db.Usuarios.AsNoTracking().Where(u => u.Id == id).Select(u => (int?)u.VersionSeguridad).FirstOrDefaultAsync();
    public void Agregar(Usuario usuario) => _db.Usuarios.Add(usuario);
}

public sealed class CategoriaRepository : ICategoriaRepository
{
    private readonly TruekeDbContext _db;
    public CategoriaRepository(TruekeDbContext db) => _db = db;

    public Task<Categoria?> ObtenerPorIdAsync(int id) => _db.Categorias.FirstOrDefaultAsync(c => c.Id == id);
    public async Task<IReadOnlyList<Categoria>> ListarAsync() => await _db.Categorias.AsNoTracking().OrderBy(c => c.NombreCategoria).ToListAsync();
}

public sealed class PublicacionRepository : IPublicacionRepository
{
    private readonly TruekeDbContext _db;
    public PublicacionRepository(TruekeDbContext db) => _db = db;

    public Task<Publicacion?> ObtenerPorIdAsync(Guid id)
        => _db.Publicaciones.Include(p => p.Categoria).Include(p => p.Propietario).FirstOrDefaultAsync(p => p.Id == id);

    /// <summary>Disponibles, no ocultas, aprobadas (no esperan revisión) y cuyo dueño no está suspendido ni eliminado.</summary>
    private IQueryable<Publicacion> Visibles(DateTime ahoraUtc)
        => _db.Publicaciones.AsNoTracking().Include(p => p.Categoria).Include(p => p.Propietario)
            .Where(p => p.Estado == EstadoPublicacionEnum.Disponible && !p.EstaOculta && p.EstadoModeracion == EstadoModeracion.Aprobada
                        && !p.Propietario!.EstaEliminado
                        && !(p.Propietario.EstaSuspendido && (p.Propietario.SuspendidoHasta == null || p.Propietario.SuspendidoHasta > ahoraUtc)));

    /// <summary>"Trueke" incluye las ventas que también aceptan trueke: a ellas también se les pueden ofrecer objetos.</summary>
    private static IQueryable<Publicacion> ConModo(IQueryable<Publicacion> q, ModoTransaccion modo)
        => modo == ModoTransaccion.Trueke
            ? q.Where(p => p.Modo == ModoTransaccion.Trueke || (p.Modo == ModoTransaccion.Compra && p.AceptaTrueke))
            : q.Where(p => p.Modo == modo);

    public async Task<(IReadOnlyList<Publicacion> Items, int Total)> ListarVisiblesAsync(FiltroPublicaciones f, DateTime ahoraUtc)
    {
        var pagina = Math.Max(f.Pagina, 1);
        var tamano = Math.Clamp(f.Tamano, 1, 50);

        var q = Visibles(ahoraUtc);
        if (f.CategoriaId.HasValue) q = q.Where(p => p.CategoriaId == f.CategoriaId.Value);
        if (f.Modo.HasValue) q = ConModo(q, f.Modo.Value);
        if (f.Condicion.HasValue) q = q.Where(p => p.Condicion == f.Condicion.Value);
        if (f.EsMercanciaNueva.HasValue) { var mercancia = f.EsMercanciaNueva.Value; q = q.Where(p => p.EsMercanciaNueva == mercancia); }
        if (!string.IsNullOrWhiteSpace(f.DepartamentoCodigo)) { var dep = f.DepartamentoCodigo.Trim(); q = q.Where(p => p.DepartamentoCodigo == dep); }
        if (!string.IsNullOrWhiteSpace(f.MunicipioCodigo)) { var mpio = f.MunicipioCodigo.Trim(); q = q.Where(p => p.MunicipioCodigo == mpio); }
        if (!string.IsNullOrWhiteSpace(f.Localidad)) { var loc = f.Localidad.Trim(); q = q.Where(p => p.Localidad == loc); }
        var terminos = TextoBusqueda.Terminos(f.Texto);
        q = ConTerminos(q, terminos, p => p.TextoBusqueda);
        if (f.PrecioMin.HasValue) q = q.Where(p => p.PrecioReferenciaCop >= f.PrecioMin.Value);
        if (f.PrecioMax.HasValue) q = q.Where(p => p.PrecioReferenciaCop <= f.PrecioMax.Value);
        if (f.SoloVerificados) q = q.Where(p => p.Propietario!.EstadoVerificacion == EstadoVerificacion.Aprobada);
        if (f.PublicadasDesde.HasValue) q = q.Where(p => p.FechaPublicacion > f.PublicadasDesde.Value);
        if (f.PublicadasHasta.HasValue) q = q.Where(p => p.FechaPublicacion <= f.PublicadasHasta.Value);
        if (f.ExcluirPropietarioId.HasValue) q = q.Where(p => p.PropietarioId != f.ExcluirPropietarioId.Value);
        if (f.PropietarioId.HasValue) q = q.Where(p => p.PropietarioId == f.PropietarioId.Value);

        var total = await q.CountAsync();
        var ordenada = f.Orden switch
        {
            // sin precio (Trueke/Donación) al final en ambos sentidos
            // destacadas VIGENTES primero en cualquier orden (es lo que se paga); dentro de cada grupo, el orden elegido
            OrdenPublicaciones.PrecioAsc => q.OrderByDescending(p => p.DestacadaHasta != null && p.DestacadaHasta > ahoraUtc)
                .ThenBy(p => p.PrecioReferenciaCop == null).ThenBy(p => p.PrecioReferenciaCop).ThenByDescending(p => p.FechaPublicacion),
            OrdenPublicaciones.PrecioDesc => q.OrderByDescending(p => p.DestacadaHasta != null && p.DestacadaHasta > ahoraUtc)
                .ThenBy(p => p.PrecioReferenciaCop == null).ThenByDescending(p => p.PrecioReferenciaCop).ThenByDescending(p => p.FechaPublicacion),
            // con texto: primero las que tienen más términos en el TÍTULO; dentro de cada grupo, el orden de siempre
            _ => (terminos.Count > 0
                    ? q.OrderByDescending(CoincidenciasEnTitulo(terminos)).ThenByDescending(p => p.DestacadaHasta != null && p.DestacadaHasta > ahoraUtc)
                    : q.OrderByDescending(p => p.DestacadaHasta != null && p.DestacadaHasta > ahoraUtc)) // destacadas VIGENTES primero
                  .ThenByDescending(p => p.FechaRelevancia)                                              // luego las recién publicadas o impulsadas
        };
        var items = await ordenada.ThenBy(p => p.Id).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<string>> SugerirTitulosAsync(string texto, int maximo, DateTime ahoraUtc)
    {
        var terminos = TextoBusqueda.Terminos(texto);
        if (terminos.Count == 0) return Array.Empty<string>();
        var titulos = await ConTerminos(Visibles(ahoraUtc), terminos, p => p.TituloBusqueda)
            .OrderByDescending(p => p.FechaRelevancia)
            .Select(p => p.Titulo)
            .Take(maximo * 3) // se piden más para que, al quitar repetidos, alcancen
            .ToListAsync();
        return titulos.DistinctBy(t => TextoBusqueda.Normalizar(t)).Take(maximo).ToList();
    }

    /// <summary>
    /// Cada término debe estar al INICIO de alguna palabra (el texto normalizado empieza y termina con espacio).
    /// El LIKE de PostgreSQL trata '_', '%' y la barra invertida como especiales; los términos normalizados solo tienen letras y números.
    /// </summary>
    private static IQueryable<Publicacion> ConTerminos(IQueryable<Publicacion> q, IReadOnlyList<string> terminos,
        Expression<Func<Publicacion, string>> campo)
    {
        foreach (var t in terminos)
        {
            var conEspacio = " " + t;
            var contiene = Expression.Call(campo.Body, typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!,
                Expression.Constant(conEspacio));
            q = q.Where(Expression.Lambda<Func<Publicacion, bool>>(contiene, campo.Parameters));
        }
        return q;
    }

    /// <summary>p => (Titulo contiene t1 ? 1 : 0) + (… t2 ? 1 : 0) + …</summary>
    private static Expression<Func<Publicacion, int>> CoincidenciasEnTitulo(IReadOnlyList<string> terminos)
    {
        var p = Expression.Parameter(typeof(Publicacion), "p");
        var titulo = Expression.Property(p, nameof(Publicacion.TituloBusqueda));
        var contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
        Expression suma = Expression.Constant(0);
        foreach (var t in terminos)
            suma = Expression.Add(suma, Expression.Condition(Expression.Call(titulo, contains, Expression.Constant(" " + t)),
                Expression.Constant(1), Expression.Constant(0)));
        return Expression.Lambda<Func<Publicacion, int>>(suma, p);
    }

    public async Task<(IReadOnlyList<Publicacion> Items, int Total)> ListarVisiblesDePropietarioAsync(Guid propietarioId, int pagina, int tamano, DateTime ahoraUtc)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = Visibles(ahoraUtc).Where(p => p.PropietarioId == propietarioId);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(p => p.DestacadaHasta != null && p.DestacadaHasta > ahoraUtc) // destacadas primero
            .ThenByDescending(p => p.FechaPublicacion).ThenBy(p => p.Id).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Publicacion>> ListarPorIdsAsync(IReadOnlyCollection<Guid> ids)
        => await _db.Publicaciones.AsNoTracking().Include(p => p.Categoria).Include(p => p.Propietario)
            .Where(p => ids.Contains(p.Id)).ToListAsync();

    public async Task<IReadOnlyList<Publicacion>> ListarVisiblesEnAreaAsync(double minLat, double maxLat, double minLon, double maxLon,
        int? categoriaId, ModoTransaccion? modo, int maximo, DateTime ahoraUtc)
    {
        var q = Visibles(ahoraUtc)
            .Where(p => p.Latitud != null && p.Longitud != null
                        && p.Latitud >= minLat && p.Latitud <= maxLat && p.Longitud >= minLon && p.Longitud <= maxLon);
        if (categoriaId.HasValue) q = q.Where(p => p.CategoriaId == categoriaId.Value);
        if (modo.HasValue) q = ConModo(q, modo.Value);
        return await q.OrderByDescending(p => p.FechaPublicacion).Take(Math.Clamp(maximo, 1, 1000)).ToListAsync();
    }

    public async Task<IReadOnlyList<Publicacion>> ListarVisiblesSinPuntoEnMunicipiosAsync(IReadOnlyCollection<string> municipios,
        int? categoriaId, ModoTransaccion? modo, int maximo, DateTime ahoraUtc)
    {
        if (municipios.Count == 0) return [];
        var q = Visibles(ahoraUtc).Where(p => (p.Latitud == null || p.Longitud == null) && municipios.Contains(p.MunicipioCodigo));
        if (categoriaId.HasValue) q = q.Where(p => p.CategoriaId == categoriaId.Value);
        if (modo.HasValue) q = ConModo(q, modo.Value);
        return await q.OrderByDescending(p => p.FechaPublicacion).Take(Math.Clamp(maximo, 1, 1000)).ToListAsync();
    }

    public async Task<IReadOnlyList<Publicacion>> ListarPorPropietarioAsync(Guid propietarioId)
        => await _db.Publicaciones.AsNoTracking().Include(p => p.Categoria).Include(p => p.Propietario)
            .Where(p => p.PropietarioId == propietarioId).OrderByDescending(p => p.FechaPublicacion).Take(200).ToListAsync();

    // Las pausadas y las agotadas cuentan para los límites: el dueño las puede reactivar o reponer en cualquier momento.
    public Task<int> ContarActivasPorUsuarioAsync(Guid usuarioId)
        => _db.Publicaciones.CountAsync(p => p.PropietarioId == usuarioId
            && (p.Estado == EstadoPublicacionEnum.Disponible || p.Estado == EstadoPublicacionEnum.EnNegociacion
                || p.Estado == EstadoPublicacionEnum.Pausada || p.Estado == EstadoPublicacionEnum.Agotada));

    public Task<int> ContarVentasActivasAsync(Guid usuarioId, Guid? excepto = null)
        => _db.Publicaciones.CountAsync(p => p.PropietarioId == usuarioId && p.Modo == ModoTransaccion.Compra
            && (p.Estado == EstadoPublicacionEnum.Disponible || p.Estado == EstadoPublicacionEnum.EnNegociacion
                || p.Estado == EstadoPublicacionEnum.Pausada || p.Estado == EstadoPublicacionEnum.Agotada)
            && (excepto == null || p.Id != excepto));

    public async Task<int> ContarUnidadesEnVentaAsync(Guid usuarioId, Guid? excepto = null)
    {
        // Un objeto único cuenta 1; con existencias, las libres más las apartadas (lo vendido ya no está en venta).
        var ventas = _db.Publicaciones.AsNoTracking().Where(p => p.PropietarioId == usuarioId && p.Modo == ModoTransaccion.Compra
            && (p.Estado == EstadoPublicacionEnum.Disponible || p.Estado == EstadoPublicacionEnum.EnNegociacion
                || p.Estado == EstadoPublicacionEnum.Pausada || p.Estado == EstadoPublicacionEnum.Agotada)
            && (excepto == null || p.Id != excepto));
        var unicos = await ventas.CountAsync(p => p.UnidadesDisponibles == null);
        var conExistencias = await ventas.Where(p => p.UnidadesDisponibles != null).SumAsync(p => p.UnidadesDisponibles!.Value + p.UnidadesApartadas);
        return unicos + conExistencias;
    }

    public async Task<IReadOnlyList<Publicacion>> ListarDestacadasAsync(string? departamentoCodigo, string? municipioCodigo, int? categoriaId, int maximo, DateTime ahoraUtc)
    {
        var q = Visibles(ahoraUtc).Where(p => p.DestacadaHasta != null && p.DestacadaHasta > ahoraUtc);
        if (!string.IsNullOrWhiteSpace(departamentoCodigo)) { var dep = departamentoCodigo.Trim(); q = q.Where(p => p.DepartamentoCodigo == dep); }
        if (!string.IsNullOrWhiteSpace(municipioCodigo)) { var mpio = municipioCodigo.Trim(); q = q.Where(p => p.MunicipioCodigo == mpio); }
        if (categoriaId.HasValue) q = q.Where(p => p.CategoriaId == categoriaId.Value);
        // Aleatorio (gen_random_uuid() en PostgreSQL): todas las destacadas reciben exposición, no solo las más recientes.
        return await q.OrderBy(_ => Guid.NewGuid()).Take(Math.Clamp(maximo, 1, 24)).ToListAsync();
    }

    public async Task<IReadOnlyList<Publicacion>> ListarActivasParaActualizarAsync(Guid propietarioId)
        => await _db.Publicaciones.Where(p => p.PropietarioId == propietarioId
            && (p.Estado == EstadoPublicacionEnum.Disponible || p.Estado == EstadoPublicacionEnum.EnNegociacion
                || p.Estado == EstadoPublicacionEnum.Pausada || p.Estado == EstadoPublicacionEnum.Agotada)).ToListAsync();

    public Task<Publicacion?> PrimeraActivaDesdeAsync(Guid propietarioId, DateTime publicadaHastaUtc)
        => _db.Publicaciones.AsNoTracking()
            .Where(p => p.PropietarioId == propietarioId && !p.EstaOculta && p.EstadoModeracion == EstadoModeracion.Aprobada
                        && p.FechaPublicacion <= publicadaHastaUtc
                        && (p.Estado == EstadoPublicacionEnum.Disponible || p.Estado == EstadoPublicacionEnum.EnNegociacion
                            || p.Estado == EstadoPublicacionEnum.Agotada))
            .OrderBy(p => p.FechaPublicacion).FirstOrDefaultAsync();

    public Task<int> ContarAprobadasDePropietarioAsync(Guid propietarioId)
        => _db.Publicaciones.CountAsync(p => p.PropietarioId == propietarioId && p.EstadoModeracion == EstadoModeracion.Aprobada);

    /// <summary>Las que esperan revisión con su dueño activo: primero las de más riesgo y, a igual riesgo, las que llevan más tiempo.</summary>
    private IQueryable<Publicacion> PendientesDeModeracion() => PendientesDeModeracion(_db);

    internal static IQueryable<Publicacion> PendientesDeModeracion(TruekeDbContext db)
        => db.Publicaciones.Where(p => p.EstadoModeracion == EstadoModeracion.Pendiente && !p.EstaOculta
            && (p.Estado == EstadoPublicacionEnum.Disponible || p.Estado == EstadoPublicacionEnum.EnNegociacion
                || p.Estado == EstadoPublicacionEnum.Agotada)
            && !p.Propietario!.EstaEliminado);

    public async Task<IReadOnlyList<Publicacion>> ListarPendientesModeracionAsync(int maximo)
        => await PendientesDeModeracion().AsNoTracking().Include(p => p.Categoria).Include(p => p.Propietario)
            .OrderByDescending(p => p.PuntajeRiesgo).ThenBy(p => p.EnRevisionDesdeUtc).ThenBy(p => p.Id)
            .Take(Math.Clamp(maximo, 1, 200)).ToListAsync();

    public Task<int> ContarPendientesModeracionAsync() => PendientesDeModeracion().CountAsync();

    public async Task<IReadOnlyList<Publicacion>> ListarSinActividadAsync(DateTime sinActividadDesdeUtc, DateTime ahoraUtc, int maximo)
        => await _db.Publicaciones.Include(p => p.Propietario)
            .Where(p => p.Estado == EstadoPublicacionEnum.Disponible && p.DisponibilidadPedidaUtc == null && !p.EstaOculta
                        && p.EstadoModeracion == EstadoModeracion.Aprobada
                        && p.FechaRelevancia < sinActividadDesdeUtc
                        && (p.FechaEdicion == null || p.FechaEdicion < sinActividadDesdeUtc)
                        && (p.DisponibilidadConfirmadaUtc == null || p.DisponibilidadConfirmadaUtc < sinActividadDesdeUtc)
                        && !_db.Solicitudes.Any(s => s.PublicacionId == p.Id && (s.FechaSolicitud >= sinActividadDesdeUtc
                            || (s.FechaCierreUtc != null && s.FechaCierreUtc >= sinActividadDesdeUtc)))
                        && !p.Propietario!.EstaEliminado
                        && !(p.Propietario.EstaSuspendido && (p.Propietario.SuspendidoHasta == null || p.Propietario.SuspendidoHasta > ahoraUtc)))
            .OrderBy(p => p.FechaRelevancia).ThenBy(p => p.Id).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<IReadOnlyList<Publicacion>> ListarParaPausarAsync(DateTime preguntadasAntesDeUtc, int maximo)
        => await _db.Publicaciones.Include(p => p.Propietario)
            .Where(p => p.Estado == EstadoPublicacionEnum.Disponible && p.DisponibilidadPedidaUtc != null
                        && p.DisponibilidadPedidaUtc < preguntadasAntesDeUtc)
            .OrderBy(p => p.DisponibilidadPedidaUtc).ThenBy(p => p.Id).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<IReadOnlyDictionary<Guid, int>> ContarVisiblesPorPropietarioAsync(IReadOnlyCollection<Guid> propietarioIds, DateTime ahoraUtc)
        => propietarioIds.Count == 0 ? new Dictionary<Guid, int>() : await Visibles(ahoraUtc).Where(p => propietarioIds.Contains(p.PropietarioId))
            .GroupBy(p => p.PropietarioId).Select(g => new { g.Key, Total = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Total);

    public void Agregar(Publicacion publicacion) => _db.Publicaciones.Add(publicacion);
}

public sealed class SolicitudRepository : ISolicitudRepository
{
    private readonly TruekeDbContext _db;
    public SolicitudRepository(TruekeDbContext db) => _db = db;

    public Task<Solicitud?> ObtenerPorIdAsync(Guid id)
        => _db.Solicitudes.Include(s => s.Publicacion).ThenInclude(p => p!.Propietario).Include(s => s.Solicitante)
            .Include(s => s.Ofrecidas).ThenInclude(o => o.Publicacion).FirstOrDefaultAsync(s => s.Id == id);

    public async Task<IReadOnlyList<Solicitud>> ListarPorSolicitanteAsync(Guid solicitanteId)
        => await _db.Solicitudes.AsNoTracking().Include(s => s.Publicacion).ThenInclude(p => p!.Propietario).Include(s => s.Solicitante)
            .Include(s => s.Ofrecidas).ThenInclude(o => o.Publicacion)
            .Where(s => s.SolicitanteId == solicitanteId).OrderByDescending(s => s.FechaSolicitud).Take(200).ToListAsync();

    public async Task<IReadOnlyList<Solicitud>> ListarRecibidasAsync(Guid propietarioId)
        => await _db.Solicitudes.AsNoTracking().Include(s => s.Publicacion).ThenInclude(p => p!.Propietario).Include(s => s.Solicitante)
            .Include(s => s.Ofrecidas).ThenInclude(o => o.Publicacion)
            .Where(s => s.Publicacion!.PropietarioId == propietarioId).OrderByDescending(s => s.FechaSolicitud).Take(200).ToListAsync();

    public Task<bool> SeLeOfrecioAsync(Guid publicacionOfrecidaId, Guid duenioPedidaId)
        => _db.Solicitudes.AnyAsync(s => s.Ofrecidas.Any(o => o.PublicacionId == publicacionOfrecidaId) && s.Publicacion!.PropietarioId == duenioPedidaId
            && (s.Estado == EstadoSolicitud.Pendiente || s.Estado == EstadoSolicitud.Aceptada || s.Estado == EstadoSolicitud.Completada));

    public async Task<IReadOnlyList<Solicitud>> ListarEnCursoQueOfrecenAsync(Guid publicacionId, bool incluirAceptada)
        => await _db.Solicitudes.Include(s => s.Publicacion).Include(s => s.Ofrecidas).ThenInclude(o => o.Publicacion).Where(s => s.Ofrecidas.Any(o => o.PublicacionId == publicacionId)
            && (s.Estado == EstadoSolicitud.Pendiente || (incluirAceptada && s.Estado == EstadoSolicitud.Aceptada))).ToListAsync();

    public async Task<IReadOnlyList<Solicitud>> ListarEnCursoPorPublicacionAsync(Guid publicacionId, bool incluirAceptada)
        => await _db.Solicitudes.Include(s => s.Ofrecidas).ThenInclude(o => o.Publicacion).Where(s => s.PublicacionId == publicacionId
            && (s.Estado == EstadoSolicitud.Pendiente || (incluirAceptada && s.Estado == EstadoSolicitud.Aceptada))).ToListAsync();

    public async Task<IReadOnlyDictionary<Guid, int>> ContarPendientesPorPublicacionAsync(IReadOnlyCollection<Guid> publicacionIds)
    {
        if (publicacionIds.Count == 0) return new Dictionary<Guid, int>();
        return await _db.Solicitudes.AsNoTracking()
            .Where(s => publicacionIds.Contains(s.PublicacionId) && s.Estado == EstadoSolicitud.Pendiente)
            .GroupBy(s => s.PublicacionId).Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);
    }

    public Task<bool> ExisteEnCursoAsync(Guid publicacionId, Guid solicitanteId)
        => _db.Solicitudes.AnyAsync(s => s.PublicacionId == publicacionId && s.SolicitanteId == solicitanteId
            && (s.Estado == EstadoSolicitud.Pendiente || s.Estado == EstadoSolicitud.Aceptada));

    public async Task<(int Completados, int NoConcretados, IReadOnlyList<double> HorasRespuesta)> ConfianzaAsync(Guid usuarioId, DateTime desdeUtc)
    {
        var participadas = _db.Solicitudes.AsNoTracking()
            .Where(s => (s.SolicitanteId == usuarioId || s.Publicacion!.PropietarioId == usuarioId) && s.FechaSolicitud >= desdeUtc);
        var completados = await participadas.CountAsync(s => s.Estado == EstadoSolicitud.Completada);
        var noConcretados = await participadas.CountAsync(s => s.Estado == EstadoSolicitud.NoConcretada);
        var tiempos = await _db.Solicitudes.AsNoTracking()
            .Where(s => s.Publicacion!.PropietarioId == usuarioId && s.FechaSolicitud >= desdeUtc && s.FechaAceptacionUtc != null)
            .OrderByDescending(s => s.FechaSolicitud).Take(100)
            .Select(s => new { s.FechaSolicitud, Aceptada = s.FechaAceptacionUtc!.Value }).ToListAsync();
        return (completados, noConcretados, tiempos.Select(t => Math.Max(0, (t.Aceptada - t.FechaSolicitud).TotalHours)).ToList());
    }

    public Task<int> ContarPendientesPorSolicitanteAsync(Guid solicitanteId)
        => _db.Solicitudes.CountAsync(s => s.SolicitanteId == solicitanteId && s.Estado == EstadoSolicitud.Pendiente);

    public Task<bool> ExisteAceptadaAsync(Guid publicacionId, Guid solicitanteId)
        => _db.Solicitudes.AnyAsync(s => s.PublicacionId == publicacionId && s.SolicitanteId == solicitanteId
            && (s.Estado == EstadoSolicitud.Aceptada || s.Estado == EstadoSolicitud.Completada));

    public async Task<IReadOnlyList<Guid>> ListarParaCierreAutomaticoAsync(DateTime limiteConConfirmacion, DateTime limiteSinConfirmacion, int maximo)
        => await _db.Solicitudes.AsNoTracking()
            .Where(s => s.Estado == EstadoSolicitud.Aceptada && s.FechaAceptacionUtc != null
                && (((s.ConfirmadaPorDuenioUtc != null || s.ConfirmadaPorSolicitanteUtc != null) && s.FechaAceptacionUtc < limiteConConfirmacion)
                    || (s.ConfirmadaPorDuenioUtc == null && s.ConfirmadaPorSolicitanteUtc == null && s.FechaAceptacionUtc < limiteSinConfirmacion)))
            .OrderBy(s => s.FechaAceptacionUtc).Take(maximo).Select(s => s.Id).ToListAsync();

    public async Task<IReadOnlyList<Guid>> ListarParaRecordatorioAsync(DateTime limiteEntrega, DateTime limiteCierreConConfirmacion,
        DateTime limiteCierreSinConfirmacion, int maximo)
        => await _db.Solicitudes.AsNoTracking()
            .Where(s => s.Estado == EstadoSolicitud.Aceptada && s.FechaAceptacionUtc != null
                && (s.ConfirmadaPorDuenioUtc == null || s.ConfirmadaPorSolicitanteUtc == null)
                && ((s.RecordatorioEntregaUtc == null && s.FechaAceptacionUtc <= limiteEntrega)
                    || (s.RecordatorioCierreUtc == null
                        && (((s.ConfirmadaPorDuenioUtc != null || s.ConfirmadaPorSolicitanteUtc != null) && s.FechaAceptacionUtc <= limiteCierreConConfirmacion)
                            || (s.ConfirmadaPorDuenioUtc == null && s.ConfirmadaPorSolicitanteUtc == null && s.FechaAceptacionUtc <= limiteCierreSinConfirmacion)))))
            .OrderBy(s => s.FechaAceptacionUtc).Take(maximo).Select(s => s.Id).ToListAsync();

    public async Task<IReadOnlyList<Solicitud>> ListarPendientesDelUsuarioAsync(Guid usuarioId)
        => await _db.Solicitudes.Include(s => s.Publicacion)
            .Where(s => (s.Estado == EstadoSolicitud.Pendiente || s.Estado == EstadoSolicitud.Aceptada)
                        && (s.SolicitanteId == usuarioId || s.Publicacion!.PropietarioId == usuarioId))
            .ToListAsync();

    public Task<int> ContarPorPublicacionAsync(Guid publicacionId) => _db.Solicitudes.CountAsync(s => s.PublicacionId == publicacionId);

    public Task<int> ContarRecibidasDesdeAsync(Guid propietarioId, DateTime desdeUtc)
        => _db.Solicitudes.CountAsync(s => s.Publicacion!.PropietarioId == propietarioId && s.FechaSolicitud >= desdeUtc);

    public void Agregar(Solicitud solicitud) => _db.Solicitudes.Add(solicitud);
}

public sealed class MovimientoEcoPuntosRepository : IMovimientoEcoPuntosRepository
{
    private readonly TruekeDbContext _db;
    public MovimientoEcoPuntosRepository(TruekeDbContext db) => _db = db;

    public async Task<(IReadOnlyList<MovimientoEcoPuntos> Items, int Total)> ListarPorUsuarioAsync(Guid usuarioId, int pagina, int tamano)
    {
        var q = _db.MovimientosEcoPuntos.AsNoTracking().Where(m => m.UsuarioId == usuarioId);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(m => m.FechaUtc).ThenByDescending(m => m.Id)
            .Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public Task<int> SumarAsync(Guid usuarioId, ConceptoEcoPuntos concepto, Guid referenciaId)
        => _db.MovimientosEcoPuntos.Where(m => m.UsuarioId == usuarioId && m.Concepto == concepto && m.ReferenciaId == referenciaId)
            .SumAsync(m => m.Puntos);

    public Task<int> ContarGanadosDesdeAsync(Guid usuarioId, ConceptoEcoPuntos concepto, DateTime desdeUtc)
        => _db.MovimientosEcoPuntos.CountAsync(m => m.UsuarioId == usuarioId && m.Concepto == concepto && m.Puntos > 0 && m.FechaUtc >= desdeUtc);
}

public sealed class TransaccionRepository : ITransaccionRepository
{
    private readonly TruekeDbContext _db;
    public TransaccionRepository(TruekeDbContext db) => _db = db;

    public Task<int> ContarCompletadosDesdeAsync(Guid usuarioId, DateTime desdeUtc)
        => _db.Transacciones.CountAsync(t => t.FechaUtc >= desdeUtc && (t.OferenteId == usuarioId || t.ReceptorId == usuarioId));

    public Task<int> ContarDesdeAsync(Guid usuarioId, DateTime desdeUtc)
        => _db.Transacciones.CountAsync(t => t.FechaUtc >= desdeUtc
            && ((t.OferenteId == usuarioId && t.PuntosOtorgadosOferente) || (t.ReceptorId == usuarioId && t.PuntosOtorgadosReceptor)));

    public async Task<(int Truekes, int Compras, int Donaciones)> ContarConPuntosPorModoAsync(Guid usuarioId)
    {
        var porModo = await _db.Transacciones.AsNoTracking()
            .Where(t => (t.OferenteId == usuarioId && t.PuntosOtorgadosOferente) || (t.ReceptorId == usuarioId && t.PuntosOtorgadosReceptor))
            .Where(t => !t.VentaMercanciaNueva) // la mercancía nueva no es segunda mano: no cuenta para los logros por modo
            .GroupBy(t => t.Modo).Select(g => new { Modo = g.Key, Total = g.Count() }).ToListAsync();
        int Modo(ModoTransaccion m) => porModo.FirstOrDefault(x => x.Modo == m)?.Total ?? 0;
        return (Modo(ModoTransaccion.Trueke), Modo(ModoTransaccion.Compra), Modo(ModoTransaccion.Donacion));
    }

    public Task<bool> ExisteConPuntosEntreDesdeAsync(Guid usuarioA, Guid usuarioB, DateTime desdeUtc)
        => _db.Transacciones.AnyAsync(t => t.FechaUtc >= desdeUtc
            && ((t.OferenteId == usuarioA && t.ReceptorId == usuarioB) || (t.OferenteId == usuarioB && t.ReceptorId == usuarioA))
            && (t.PuntosOtorgadosOferente || t.PuntosOtorgadosReceptor));

    public async Task<IReadOnlyList<Transaccion>> ListarPorUsuarioAsync(Guid usuarioId)
        => await _db.Transacciones.AsNoTracking().Where(t => t.OferenteId == usuarioId || t.ReceptorId == usuarioId)
            .OrderByDescending(t => t.FechaUtc).Take(200).ToListAsync();

    public void Agregar(Transaccion transaccion) => _db.Transacciones.Add(transaccion);
}

public sealed class ImpactoRepository : IImpactoRepository
{
    private readonly TruekeDbContext _db;
    public ImpactoRepository(TruekeDbContext db) => _db = db;

    public async Task<IReadOnlyList<FactorImpacto>> ListarFactoresAsync()
        => await _db.FactoresImpacto.AsNoTracking().OrderBy(f => f.Material).ToListAsync();

    public Task<FactorImpacto?> ObtenerFactorAsync(MaterialObjeto material) => _db.FactoresImpacto.FirstOrDefaultAsync(f => f.Material == material);

    private IQueryable<RegistroImpacto> Filtrados(FiltroImpacto f)
    {
        var q = _db.RegistrosImpacto.AsNoTracking();
        if (f.DesdeUtc is { } desde) q = q.Where(r => r.FechaUtc >= desde);
        if (f.Modo is { } modo) q = q.Where(r => r.Modo == modo);
        if (f.MunicipioCodigo is { } mpio) q = q.Where(r => r.MunicipioCodigo == mpio);
        if (f.Localidad is { } loc) q = q.Where(r => r.Localidad == loc);
        return q;
    }

    public async Task<TotalesImpacto> TotalesAsync(FiltroImpacto filtro)
    {
        var q = Filtrados(filtro);
        var porMaterial = await q.GroupBy(r => r.Material)
            .Select(g => new ImpactoMaterial(g.Key, g.Count(), g.Sum(r => r.Kg), g.Sum(r => r.KgCo2))).ToListAsync();
        var porModo = await q.Select(r => new { r.TransaccionId, r.Modo }).Distinct()
            .GroupBy(x => x.Modo).Select(g => new { Modo = g.Key, Total = g.Count() }).ToListAsync();
        int Modo(ModoTransaccion m) => porModo.FirstOrDefault(x => x.Modo == m)?.Total ?? 0;
        var personas = await q.Select(r => r.OferenteId).Union(q.Select(r => r.ReceptorId)).CountAsync();
        var declarados = await q.Where(r => r.OrigenPeso == OrigenPeso.Declarado).SumAsync(r => (decimal?)r.Kg) ?? 0;
        return new TotalesImpacto(porMaterial.Sum(m => m.Objetos), porModo.Sum(m => m.Total), Modo(ModoTransaccion.Trueke),
            Modo(ModoTransaccion.Compra), Modo(ModoTransaccion.Donacion), personas, porMaterial.Sum(m => m.Kg), porMaterial.Sum(m => m.KgCo2),
            declarados, porMaterial.OrderByDescending(m => m.Kg).ToList());
    }

    public async Task<IReadOnlyList<ImpactoLocalidad>> LocalidadesAsync(DateTime? desdeUtc, int minimo, int maximo)
        => await Filtrados(new FiltroImpacto(desdeUtc))
            .Select(r => new { r.MunicipioCodigo, r.Localidad, r.TransaccionId }).Distinct()
            .GroupBy(x => new { x.MunicipioCodigo, x.Localidad })
            .Where(g => g.Count() >= minimo)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Localidad)
            .Select(g => new ImpactoLocalidad(g.Key.MunicipioCodigo, g.Key.Localidad, g.Count()))
            .Take(Math.Clamp(maximo, 1, 200)).ToListAsync();

    public async Task<(int Objetos, decimal Kg, decimal KgCo2)> DeUsuarioAsync(Guid usuarioId)
    {
        var t = await _db.RegistrosImpacto.AsNoTracking().Where(r => r.OferenteId == usuarioId || r.ReceptorId == usuarioId)
            .GroupBy(_ => 1).Select(g => new { Objetos = g.Count(), Kg = g.Sum(r => r.Kg), Co2 = g.Sum(r => r.KgCo2) }).FirstOrDefaultAsync();
        return t is null ? (0, 0, 0) : (t.Objetos, t.Kg, t.Co2);
    }

    public void Agregar(RegistroImpacto registro) => _db.RegistrosImpacto.Add(registro);

    public async Task<(int DonacionesANecesidad, int EntregasDeCampana)> LogrosAsync(Guid usuarioId)
    {
        var entregados = _db.RegistrosImpacto.AsNoTracking().Where(r => r.OferenteId == usuarioId);
        var necesidad = await entregados.CountAsync(r => r.Modo == ModoTransaccion.Donacion
            && _db.Publicaciones.Any(p => p.Id == r.PublicacionId && p.NecesidadFundacionId != null));
        var campana = await entregados.CountAsync(r => r.CampanaId != null);
        return (necesidad, campana);
    }

    public async Task<IReadOnlyList<MetaComunitaria>> ListarMetasAsync()
        => await _db.MetasComunitarias.AsNoTracking().OrderBy(m => m.Localidad).ThenBy(m => m.Id).ToListAsync();

    public Task<MetaComunitaria?> ObtenerMetaAsync(Guid id) => _db.MetasComunitarias.FirstOrDefaultAsync(m => m.Id == id);

    public Task<MetaComunitaria?> MetaDeLocalidadAsync(string municipioCodigo, string localidad)
        => _db.MetasComunitarias.FirstOrDefaultAsync(m => m.MunicipioCodigo == municipioCodigo && m.Localidad == localidad);

    public void AgregarMeta(MetaComunitaria meta) => _db.MetasComunitarias.Add(meta);
    public void QuitarMeta(MetaComunitaria meta) => _db.MetasComunitarias.Remove(meta);
}

public sealed class PagoRepository : IPagoRepository
{
    private readonly TruekeDbContext _db;
    public PagoRepository(TruekeDbContext db) => _db = db;

    public Task<Pago?> ObtenerPorReferenciaAsync(string referencia)
        => _db.Pagos.FirstOrDefaultAsync(p => p.Referencia == referencia);

    public Task<Pago?> ObtenerUltimoAprobadoAsync(Guid usuarioId, ConceptoPago concepto)
        => _db.Pagos.Where(p => p.UsuarioId == usuarioId && p.Concepto == concepto && p.Estado == EstadoPago.Aprobado)
            .OrderByDescending(p => p.FechaUtc).FirstOrDefaultAsync();

    public Task<int> ContarPendientesAsync(Guid usuarioId, DateTime desdeUtc)
        => _db.Pagos.CountAsync(p => p.UsuarioId == usuarioId && p.Estado == EstadoPago.Pendiente && p.FechaUtc >= desdeUtc);

    public Task<bool> ExistePendienteAsync(Guid usuarioId, ConceptoPago concepto, Guid? publicacionId)
        => _db.Pagos.AnyAsync(p => p.UsuarioId == usuarioId && p.Concepto == concepto && p.Estado == EstadoPago.Pendiente
            && (publicacionId == null || p.PublicacionId == publicacionId));

    public async Task<IReadOnlyList<Pago>> ListarPendientesAnterioresAAsync(DateTime limiteUtc, int maximo)
        => await _db.Pagos.Where(p => p.Estado == EstadoPago.Pendiente && p.FechaUtc < limiteUtc)
            .OrderBy(p => p.FechaUtc).Take(maximo).ToListAsync();

    public async Task<(IReadOnlyList<Pago> Items, int Total)> ListarPorEstadoAsync(EstadoPago estado, int pagina, int tamano)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = _db.Pagos.AsNoTracking().Where(p => p.Estado == estado);
        var total = await q.CountAsync();
        var items = await q.OrderBy(p => p.FechaUtc).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Pago>> ListarPorUsuarioAsync(Guid usuarioId, int maximo)
        => await _db.Pagos.AsNoTracking().Where(p => p.UsuarioId == usuarioId).OrderByDescending(p => p.FechaUtc).Take(maximo).ToListAsync();

    private IQueryable<Pago> Cobrados(DateTime desdeUtc, DateTime hastaUtc)
        => _db.Pagos.AsNoTracking().Where(p => (p.Estado == EstadoPago.Aprobado || p.Estado == EstadoPago.Reembolsado)
            && p.FechaResolucionUtc >= desdeUtc && p.FechaResolucionUtc < hastaUtc);

    public async Task<IReadOnlyList<ResumenIngresos>> ResumirIngresosAsync(DateTime desdeUtc, DateTime hastaUtc)
    {
        var grupos = await Cobrados(desdeUtc, hastaUtc)
            .GroupBy(p => new { p.FechaResolucionUtc!.Value.Year, p.FechaResolucionUtc.Value.Month, p.Concepto, p.Estado })
            .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Concepto, g.Key.Estado, Cantidad = g.Count(), Total = g.Sum(p => (long)p.MontoCop) })
            .ToListAsync();
        return grupos.Select(g => new ResumenIngresos(g.Year, g.Month, g.Concepto, g.Estado, g.Cantidad, g.Total))
            .OrderBy(r => r.Anio).ThenBy(r => r.Mes).ThenBy(r => r.Concepto).ToList();
    }

    public async Task<IReadOnlyList<Pago>> ListarCobradosAsync(DateTime desdeUtc, DateTime hastaUtc, int maximo)
        => await Cobrados(desdeUtc, hastaUtc).OrderBy(p => p.FechaResolucionUtc).Take(Math.Clamp(maximo, 1, 50_000)).ToListAsync();

    public void Agregar(Pago pago) => _db.Pagos.Add(pago);
}

public sealed class FacturaRepository : IFacturaRepository
{
    private readonly TruekeDbContext _db;
    public FacturaRepository(TruekeDbContext db) => _db = db;

    public Task<Factura?> ObtenerAsync(Guid id) => _db.Facturas.FirstOrDefaultAsync(f => f.Id == id);
    /// <summary>La factura VIGENTE (pendiente o emitida) del pago; las anuladas o reemplazadas son historial.</summary>
    public Task<Factura?> ObtenerPorPagoAsync(Guid pagoId)
        => _db.Facturas.FirstOrDefaultAsync(f => f.PagoId == pagoId && (f.Estado == EstadoFactura.Pendiente || f.Estado == EstadoFactura.Emitida));

    public async Task<IReadOnlyList<Factura>> ListarPorUsuarioAsync(Guid usuarioId, int maximo)
        => await _db.Facturas.AsNoTracking().Where(f => f.UsuarioId == usuarioId).OrderByDescending(f => f.FechaUtc).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<(IReadOnlyList<Factura> Items, int Total)> ListarPorEstadoAsync(EstadoFactura estado, int pagina, int tamano)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 100);
        var q = _db.Facturas.AsNoTracking().Where(f => f.Estado == estado);
        var total = await q.CountAsync();
        var items = await q.OrderBy(f => f.FechaUtc).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Factura>> ListarPorPagosAsync(IReadOnlyCollection<Guid> pagoIds)
        => await _db.Facturas.AsNoTracking().Where(f => pagoIds.Contains(f.PagoId)).ToListAsync();

    public void Agregar(Factura factura) => _db.Facturas.Add(factura);
}

public sealed class PqrRepository : IPqrRepository
{
    private readonly TruekeDbContext _db;
    public PqrRepository(TruekeDbContext db) => _db = db;

    public Task<Pqr?> ObtenerAsync(Guid id) => _db.Pqrs.FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<Pqr>> ListarPorUsuarioAsync(Guid usuarioId, int maximo)
        => await _db.Pqrs.AsNoTracking().Where(p => p.UsuarioId == usuarioId).OrderByDescending(p => p.FechaUtc).Take(Math.Clamp(maximo, 1, 200)).ToListAsync();

    public async Task<(IReadOnlyList<Pqr> Items, int Total)> ListarPorEstadoAsync(EstadoPqr estado, int pagina, int tamano)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = estado == EstadoPqr.Abierta
            ? _db.Pqrs.AsNoTracking().Where(p => p.Estado == EstadoPqr.Abierta || p.Estado == EstadoPqr.EnTramite)
            : _db.Pqrs.AsNoTracking().Where(p => p.Estado == estado);
        var total = await q.CountAsync();
        var items = await q.OrderBy(p => p.FechaLimiteUtc).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public Task<bool> ExisteAbiertaParaPagoAsync(string pagoReferencia)
        => _db.Pqrs.AnyAsync(p => p.PagoReferencia == pagoReferencia && (p.Estado == EstadoPqr.Abierta || p.Estado == EstadoPqr.EnTramite));

    public Task<int> ContarDelUsuarioDesdeAsync(Guid usuarioId, DateTime desdeUtc)
        => _db.Pqrs.CountAsync(p => p.UsuarioId == usuarioId && p.FechaUtc >= desdeUtc);

    public Task<int> ContarPublicasDelCorreoDesdeAsync(string correo, DateTime desdeUtc)
        => _db.Pqrs.CountAsync(p => p.UsuarioId == null && p.CorreoSolicitante == correo && p.FechaUtc >= desdeUtc);

    public Task<Pqr?> ObtenerPorRadicadoAsync(string radicado) => _db.Pqrs.AsNoTracking().FirstOrDefaultAsync(p => p.Radicado == radicado);

    public void Agregar(Pqr pqr) => _db.Pqrs.Add(pqr);
}

public sealed class EstadisticaRepository : IEstadisticaRepository
{
    private readonly TruekeDbContext _db;
    public EstadisticaRepository(TruekeDbContext db) => _db = db;

    public async Task SumarVistasAsync(IReadOnlyCollection<(Guid PublicacionId, DateTime Dia, int Vistas)> vistas)
    {
        foreach (var (pubId, dia, n) in vistas.Where(v => v.Vistas > 0))
        {
            var fecha = dia.Date;
            if (_db.Database.IsNpgsql())
            {
                // UPDATE atómico (Vistas = Vistas + n): varias instancias de la API pueden sumar a la vez sin perder conteos
                var filas = await _db.EstadisticasPublicaciones.Where(e => e.PublicacionId == pubId && e.Fecha == fecha)
                    .ExecuteUpdateAsync(s => s.SetProperty(e => e.Vistas, e => e.Vistas + n));
                if (filas > 0) continue;
                try
                {
                    _db.EstadisticasPublicaciones.Add(new EstadisticaPublicacionDiaria(pubId, fecha, n));
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    // Otra instancia insertó la fila del día al mismo tiempo: se suma sobre la existente.
                    _db.ChangeTracker.Clear();
                    await _db.EstadisticasPublicaciones.Where(e => e.PublicacionId == pubId && e.Fecha == fecha)
                        .ExecuteUpdateAsync(s => s.SetProperty(e => e.Vistas, e => e.Vistas + n));
                }
            }
            else
            {
                var fila = await _db.EstadisticasPublicaciones.FirstOrDefaultAsync(e => e.PublicacionId == pubId && e.Fecha == fecha);
                if (fila is null) _db.EstadisticasPublicaciones.Add(new EstadisticaPublicacionDiaria(pubId, fecha, n));
                else fila.Sumar(n);
                await _db.SaveChangesAsync();
            }
        }
    }

    public async Task<IReadOnlyList<EstadisticaPublicacionDiaria>> SerieAsync(Guid publicacionId, DateTime desdeUtc)
        => await _db.EstadisticasPublicaciones.AsNoTracking().Where(e => e.PublicacionId == publicacionId && e.Fecha >= desdeUtc.Date)
            .OrderBy(e => e.Fecha).ToListAsync();

    public async Task<IReadOnlyDictionary<Guid, int>> TotalesAsync(IReadOnlyCollection<Guid> publicacionIds)
        => await _db.EstadisticasPublicaciones.AsNoTracking().Where(e => publicacionIds.Contains(e.PublicacionId))
            .GroupBy(e => e.PublicacionId).Select(g => new { g.Key, Total = g.Sum(e => e.Vistas) })
            .ToDictionaryAsync(x => x.Key, x => x.Total);

    public async Task<IReadOnlyList<EstadisticaPublicacionDiaria>> SerieDeAsync(IReadOnlyCollection<Guid> publicacionIds, DateTime desdeUtc)
        => publicacionIds.Count == 0 ? [] : await _db.EstadisticasPublicaciones.AsNoTracking()
            .Where(e => publicacionIds.Contains(e.PublicacionId) && e.Fecha >= desdeUtc.Date).ToListAsync();
}

public sealed class SaludBaseDatos : ISaludBaseDatos
{
    private readonly TruekeDbContext _db;
    public SaludBaseDatos(TruekeDbContext db) => _db = db;
    public Task<bool> PuedeConectarAsync(CancellationToken ct) => _db.Database.CanConnectAsync(ct);
}

public sealed class SesionRefreshRepository : ISesionRefreshRepository
{
    private readonly TruekeDbContext _db;
    public SesionRefreshRepository(TruekeDbContext db) => _db = db;

    public Task<SesionRefresh?> ObtenerPorHashAsync(string tokenHash)
        => _db.SesionesRefresh.FirstOrDefaultAsync(s => s.TokenHash == tokenHash);

    public async Task RevocarFamiliaAsync(Guid familiaId, DateTime ahoraUtc)
    {
        foreach (var s in await _db.SesionesRefresh.Where(s => s.FamiliaId == familiaId && s.RevocadoUtc == null).ToListAsync())
            s.Revocar(ahoraUtc);
    }

    public async Task RevocarTodasDelUsuarioAsync(Guid usuarioId, DateTime ahoraUtc)
    {
        foreach (var s in await _db.SesionesRefresh.Where(s => s.UsuarioId == usuarioId && s.RevocadoUtc == null).ToListAsync())
            s.Revocar(ahoraUtc);
    }

    public async Task<int> PurgarAsync(DateTime antesDeUtc, int maximo)
    {
        var viejas = await _db.SesionesRefresh
            .Where(s => s.ExpiraUtc < antesDeUtc || (s.RevocadoUtc != null && s.RevocadoUtc < antesDeUtc))
            .OrderBy(s => s.ExpiraUtc).Take(maximo).ToListAsync();
        _db.SesionesRefresh.RemoveRange(viejas);
        await _db.SaveChangesAsync();
        return viejas.Count;
    }

    public void Agregar(SesionRefresh sesion) => _db.SesionesRefresh.Add(sesion);
}

public sealed class TokenUsoUnicoRepository : ITokenUsoUnicoRepository
{
    private readonly TruekeDbContext _db;
    public TokenUsoUnicoRepository(TruekeDbContext db) => _db = db;

    public Task<TokenUsoUnico?> ObtenerPorHashAsync(string tokenHash, PropositoToken proposito)
        => _db.TokensUsoUnico.FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.Proposito == proposito);

    public async Task InvalidarVigentesAsync(Guid usuarioId, PropositoToken proposito, DateTime ahoraUtc)
    {
        foreach (var t in await _db.TokensUsoUnico.Where(t => t.UsuarioId == usuarioId && t.Proposito == proposito && t.UsadoUtc == null).ToListAsync())
            t.Consumir(ahoraUtc);
    }

    public Task<int> ContarDesdeAsync(Guid usuarioId, PropositoToken proposito, DateTime desdeUtc)
        => _db.TokensUsoUnico.CountAsync(t => t.UsuarioId == usuarioId && t.Proposito == proposito && t.CreadoUtc >= desdeUtc);

    public async Task<int> PurgarAsync(DateTime antesDeUtc, int maximo)
    {
        var viejos = await _db.TokensUsoUnico.Where(t => t.ExpiraUtc < antesDeUtc).OrderBy(t => t.ExpiraUtc).Take(maximo).ToListAsync();
        _db.TokensUsoUnico.RemoveRange(viejos);
        await _db.SaveChangesAsync();
        return viejos.Count;
    }

    public void Agregar(TokenUsoUnico token) => _db.TokensUsoUnico.Add(token);
}

public sealed class NotificacionRepository : INotificacionRepository
{
    private readonly TruekeDbContext _db;
    public NotificacionRepository(TruekeDbContext db) => _db = db;

    public Task<Notificacion?> ObtenerAsync(Guid id, Guid usuarioId)
        => _db.Notificaciones.FirstOrDefaultAsync(n => n.Id == id && n.UsuarioId == usuarioId);

    public async Task<(IReadOnlyList<Notificacion> Items, int Total)> ListarAsync(Guid usuarioId, bool soloNoLeidas, int pagina, int tamano)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = _db.Notificaciones.AsNoTracking().Where(n => n.UsuarioId == usuarioId);
        if (soloNoLeidas) q = q.Where(n => n.LeidaUtc == null);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(n => n.FechaUtc).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Notificacion>> ListarTodasAsync(Guid usuarioId, int maximo)
        => await _db.Notificaciones.AsNoTracking().Where(n => n.UsuarioId == usuarioId).OrderByDescending(n => n.FechaUtc).Take(maximo).ToListAsync();

    public Task<int> ContarNoLeidasAsync(Guid usuarioId)
        => _db.Notificaciones.CountAsync(n => n.UsuarioId == usuarioId && n.LeidaUtc == null);

    public Task<bool> ExisteSobrePublicacionDeAsync(Guid usuarioId, string tipo, Guid propietarioId, DateTime desdeUtc)
        => _db.Notificaciones.AnyAsync(n => n.UsuarioId == usuarioId && n.Tipo == tipo && n.FechaUtc >= desdeUtc
            && _db.Publicaciones.Any(p => p.Id == n.RecursoId && p.PropietarioId == propietarioId));

    public async Task MarcarTodasLeidasAsync(Guid usuarioId, DateTime ahoraUtc)
    {
        foreach (var n in await _db.Notificaciones.Where(n => n.UsuarioId == usuarioId && n.LeidaUtc == null).Take(1000).ToListAsync())
            n.MarcarLeida(ahoraUtc);
    }

    public async Task<int> PurgarLeidasAsync(DateTime leidasAntesDeUtc, int maximo)
    {
        var viejas = await _db.Notificaciones.Where(n => n.LeidaUtc != null && n.LeidaUtc < leidasAntesDeUtc).Take(maximo).ToListAsync();
        _db.Notificaciones.RemoveRange(viejas);
        await _db.SaveChangesAsync();
        return viejas.Count;
    }

    public void Agregar(Notificacion notificacion) => _db.Notificaciones.Add(notificacion);
}

public sealed class ConversacionRepository : IConversacionRepository
{
    private readonly TruekeDbContext _db;
    public ConversacionRepository(TruekeDbContext db) => _db = db;

    private IQueryable<Conversacion> ConDetalle() => _db.Conversaciones
        .Include(c => c.Solicitud).ThenInclude(s => s!.Publicacion)
        .Include(c => c.Duenio).Include(c => c.Solicitante);

    public Task<Conversacion?> ObtenerAsync(Guid id) => ConDetalle().FirstOrDefaultAsync(c => c.Id == id);

    public async Task<IReadOnlyDictionary<Guid, Guid>> IdsPorSolicitudAsync(IReadOnlyCollection<Guid> solicitudIds)
        => await _db.Conversaciones.AsNoTracking().Where(c => solicitudIds.Contains(c.SolicitudId))
            .ToDictionaryAsync(c => c.SolicitudId, c => c.Id);

    public async Task<IReadOnlyList<Conversacion>> ListarDeUsuarioAsync(Guid usuarioId, int maximo)
        => await ConDetalle().AsNoTracking().Where(c => c.DuenioId == usuarioId || c.SolicitanteId == usuarioId)
            .OrderByDescending(c => c.UltimoMensajeUtc).Take(Math.Clamp(maximo, 1, 200)).ToListAsync();

    public async Task<IReadOnlyDictionary<Guid, int>> ContarNoLeidosAsync(Guid usuarioId, IReadOnlyCollection<Guid> conversacionIds)
        => await _db.Mensajes.AsNoTracking()
            .Where(m => conversacionIds.Contains(m.ConversacionId) && m.AutorId != usuarioId && m.LeidoUtc == null)
            .GroupBy(m => m.ConversacionId).Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);

    public async Task<IReadOnlyDictionary<Guid, Mensaje>> UltimosMensajesAsync(IReadOnlyCollection<Guid> conversacionIds)
    {
        var ultimos = await _db.Mensajes.AsNoTracking().Where(m => conversacionIds.Contains(m.ConversacionId))
            .GroupBy(m => m.ConversacionId)
            .Select(g => g.OrderByDescending(m => m.FechaUtc).First())
            .ToListAsync();
        return ultimos.ToDictionary(m => m.ConversacionId);
    }

    public async Task<IReadOnlyList<Mensaje>> ListarMensajesAsync(Guid conversacionId, DateTime? antesDeUtc, int tamano)
    {
        var q = _db.Mensajes.AsNoTracking().Include(m => m.RespuestaA).Where(m => m.ConversacionId == conversacionId);
        if (antesDeUtc.HasValue) q = q.Where(m => m.FechaUtc < antesDeUtc.Value);
        return await q.OrderByDescending(m => m.FechaUtc).Take(Math.Clamp(tamano, 1, 100)).ToListAsync();
    }

    public async Task<DateTime?> MarcarLeidosAsync(Guid conversacionId, Guid lectorId, DateTime ahoraUtc)
    {
        var pendientes = await _db.Mensajes.Where(m => m.ConversacionId == conversacionId && m.AutorId != lectorId && m.LeidoUtc == null)
            .Take(1000).ToListAsync();
        foreach (var m in pendientes) m.MarcarLeido(ahoraUtc);
        return pendientes.Count == 0 ? null : pendientes.Max(m => m.FechaUtc);
    }

    public async Task<IReadOnlyList<(Guid ConversacionId, Guid AutorId, DateTime HastaUtc)>> MarcarEntregadosAsync(Guid receptorId, Guid? conversacionId, DateTime ahoraUtc)
    {
        var mias = _db.Conversaciones.Where(c => c.DuenioId == receptorId || c.SolicitanteId == receptorId).Select(c => c.Id);
        var q = _db.Mensajes.Where(m => m.AutorId != receptorId && m.EntregadoUtc == null && mias.Contains(m.ConversacionId));
        if (conversacionId is { } id) q = q.Where(m => m.ConversacionId == id);
        var pendientes = await q.Take(1000).ToListAsync();
        foreach (var m in pendientes) m.MarcarEntregado(ahoraUtc);
        return pendientes.GroupBy(m => (m.ConversacionId, m.AutorId))
            .Select(g => (g.Key.ConversacionId, g.Key.AutorId, g.Max(m => m.FechaUtc))).ToList();
    }

    public Task<Mensaje?> ObtenerMensajeAsync(Guid id) => _db.Mensajes.Include(m => m.Conversacion).FirstOrDefaultAsync(m => m.Id == id);

    public Task<int> ContarMensajesDelAutorDesdeAsync(Guid autorId, DateTime desdeUtc)
        => _db.Mensajes.CountAsync(m => m.AutorId == autorId && m.FechaUtc >= desdeUtc);

    public Task<int> ContarFotosDelAutorDesdeAsync(Guid autorId, DateTime desdeUtc)
        => _db.Mensajes.CountAsync(m => m.AutorId == autorId && m.FechaUtc >= desdeUtc && m.FotoUrl != null);

    public async Task<IReadOnlyList<Mensaje>> ListarMensajesDelAutorAsync(Guid autorId, int maximo)
        => await _db.Mensajes.AsNoTracking().Where(m => m.AutorId == autorId).OrderByDescending(m => m.FechaUtc).Take(maximo).ToListAsync();

    public void Agregar(Conversacion conversacion) => _db.Conversaciones.Add(conversacion);
    public void AgregarMensaje(Mensaje mensaje) => _db.Mensajes.Add(mensaje);

    public Task<bool> ExisteMarcadoDesdeAsync(Guid conversacionId, DateTime desdeUtc)
        => _db.Mensajes.AnyAsync(m => m.ConversacionId == conversacionId && m.MarcadoUtc != null && m.MarcadoUtc >= desdeUtc);

    internal static IQueryable<Mensaje> MarcadosPendientes(TruekeDbContext db)
        => db.Mensajes.Where(m => m.MarcadoUtc != null && m.MarcaRevisadaUtc == null && !m.EstaOculto);

    public async Task<IReadOnlyList<Mensaje>> ListarMarcadosPendientesAsync(int maximo)
        => await MarcadosPendientes(_db).AsNoTracking().Include(m => m.Conversacion)
            .OrderBy(m => m.MarcadoUtc).ThenBy(m => m.Id).Take(Math.Clamp(maximo, 1, 200)).ToListAsync();

    public async Task<IReadOnlyList<Mensaje>> ContextoAsync(Mensaje mensaje, int cuantos)
    {
        var antes = await _db.Mensajes.AsNoTracking()
            .Where(m => m.ConversacionId == mensaje.ConversacionId && (m.FechaUtc < mensaje.FechaUtc || (m.FechaUtc == mensaje.FechaUtc && m.Id != mensaje.Id)))
            .OrderByDescending(m => m.FechaUtc).Take(cuantos).ToListAsync();
        var despues = await _db.Mensajes.AsNoTracking()
            .Where(m => m.ConversacionId == mensaje.ConversacionId && m.FechaUtc > mensaje.FechaUtc)
            .OrderBy(m => m.FechaUtc).Take(cuantos).ToListAsync();
        var propio = await _db.Mensajes.AsNoTracking().FirstAsync(m => m.Id == mensaje.Id);
        return antes.Append(propio).Concat(despues).OrderBy(m => m.FechaUtc).ThenBy(m => m.Id).ToList();
    }
}

public sealed class BloqueoRepository : IBloqueoRepository
{
    private readonly TruekeDbContext _db;
    public BloqueoRepository(TruekeDbContext db) => _db = db;

    public Task<Bloqueo?> ObtenerAsync(Guid bloqueadorId, Guid bloqueadoId)
        => _db.Bloqueos.FirstOrDefaultAsync(b => b.BloqueadorId == bloqueadorId && b.BloqueadoId == bloqueadoId);

    public Task<bool> ExisteEntreAsync(Guid a, Guid b)
        => _db.Bloqueos.AnyAsync(x => (x.BloqueadorId == a && x.BloqueadoId == b) || (x.BloqueadorId == b && x.BloqueadoId == a));

    public async Task<IReadOnlySet<Guid>> RelacionadosAsync(Guid usuarioId)
        => (await _db.Bloqueos.AsNoTracking().Where(x => x.BloqueadorId == usuarioId || x.BloqueadoId == usuarioId)
            .Select(x => x.BloqueadorId == usuarioId ? x.BloqueadoId : x.BloqueadorId).ToListAsync()).ToHashSet();

    public async Task<IReadOnlyList<Bloqueo>> ListarDeAsync(Guid bloqueadorId)
        => await _db.Bloqueos.AsNoTracking().Include(x => x.Bloqueado).Where(x => x.BloqueadorId == bloqueadorId)
            .OrderByDescending(x => x.FechaUtc).Take(500).ToListAsync();

    public void Agregar(Bloqueo bloqueo) => _db.Bloqueos.Add(bloqueo);
    public void Quitar(Bloqueo bloqueo) => _db.Bloqueos.Remove(bloqueo);
}

public sealed class DenunciaRepository : IDenunciaRepository
{
    private readonly TruekeDbContext _db;
    public DenunciaRepository(TruekeDbContext db) => _db = db;

    public Task<Denuncia?> ObtenerAsync(Guid id) => _db.Denuncias.FirstOrDefaultAsync(d => d.Id == id);

    public Task<bool> ExisteAsync(Guid denuncianteId, TipoObjetoDenuncia tipo, Guid objetivoId)
        => _db.Denuncias.AnyAsync(d => d.DenuncianteId == denuncianteId && d.Tipo == tipo && d.ObjetivoId == objetivoId);

    public Task<int> ContarSobreObjetivoAsync(TipoObjetoDenuncia tipo, Guid objetivoId)
        => _db.Denuncias.CountAsync(d => d.Tipo == tipo && d.ObjetivoId == objetivoId);

    public Task<int> ContarDelDenuncianteDesdeAsync(Guid denuncianteId, DateTime desdeUtc)
        => _db.Denuncias.CountAsync(d => d.DenuncianteId == denuncianteId && d.FechaUtc >= desdeUtc);

    public async Task<IReadOnlyList<Denuncia>> ListarPorEstadoAsync(EstadoDenuncia estado, int maximo)
        => await _db.Denuncias.AsNoTracking().Where(d => d.Estado == estado).OrderBy(d => d.FechaUtc).Take(Math.Clamp(maximo, 1, 1000)).ToListAsync();

    public async Task<IReadOnlyList<Denuncia>> PendientesDelObjetivoAsync(TipoObjetoDenuncia tipo, Guid objetivoId)
        => await _db.Denuncias.Where(d => d.Tipo == tipo && d.ObjetivoId == objetivoId && d.Estado == EstadoDenuncia.Pendiente).ToListAsync();

    public async Task<IReadOnlyList<Denuncia>> ListarDelDenuncianteAsync(Guid denuncianteId, int maximo)
        => await _db.Denuncias.AsNoTracking().Where(d => d.DenuncianteId == denuncianteId).OrderByDescending(d => d.FechaUtc).Take(maximo).ToListAsync();

    public async Task<IReadOnlyList<Denuncia>> ListarRecibidasAsync(Guid denunciadoId, int maximo)
        => await _db.Denuncias.AsNoTracking()
            .Where(d => d.DenunciadoId == denunciadoId && d.Estado == EstadoDenuncia.Resuelta && d.ResolucionId != null)
            .OrderByDescending(d => d.FechaResolucionUtc).Take(Math.Clamp(maximo, 1, 1000)).ToListAsync();

    public Task<int> ContarConfirmadasContraAsync(Guid denunciadoId, DateTime desdeUtc)
        => _db.Denuncias.Where(d => d.DenunciadoId == denunciadoId && d.Estado == EstadoDenuncia.Resuelta
                && d.Accion == AccionModeracion.OcultarContenido && d.FechaResolucionUtc >= desdeUtc)
            .Select(d => d.ResolucionId).Distinct().CountAsync();

    public async Task<IReadOnlyList<Denuncia>> DeResolucionAsync(Guid resolucionId)
        => await _db.Denuncias.AsNoTracking().Where(d => d.ResolucionId == resolucionId).OrderBy(d => d.FechaUtc).ToListAsync();

    public void Agregar(Denuncia denuncia) => _db.Denuncias.Add(denuncia);

    public Task<Apelacion?> ObtenerApelacionAsync(Guid id) => _db.Apelaciones.FirstOrDefaultAsync(a => a.Id == id);

    public Task<bool> ExisteApelacionAsync(Guid resolucionId) => _db.Apelaciones.AnyAsync(a => a.ResolucionId == resolucionId);

    public async Task<IReadOnlyDictionary<Guid, Apelacion>> ApelacionesDeResolucionesAsync(IReadOnlyCollection<Guid> resolucionIds)
        => await _db.Apelaciones.AsNoTracking().Where(a => resolucionIds.Contains(a.ResolucionId)).ToDictionaryAsync(a => a.ResolucionId);

    public async Task<IReadOnlyList<Apelacion>> ListarApelacionesAsync(EstadoApelacion estado, int maximo)
        => await _db.Apelaciones.AsNoTracking().Where(a => a.Estado == estado).OrderBy(a => a.FechaUtc).Take(Math.Clamp(maximo, 1, 500)).ToListAsync();

    public async Task<IReadOnlyList<Apelacion>> ListarApelacionesDelUsuarioAsync(Guid usuarioId, int maximo)
        => await _db.Apelaciones.AsNoTracking().Where(a => a.UsuarioId == usuarioId).OrderByDescending(a => a.FechaUtc).Take(maximo).ToListAsync();

    public void AgregarApelacion(Apelacion apelacion) => _db.Apelaciones.Add(apelacion);
}

public sealed class BusquedaGuardadaRepository : IBusquedaGuardadaRepository
{
    private readonly TruekeDbContext _db;
    public BusquedaGuardadaRepository(TruekeDbContext db) => _db = db;

    public async Task<IReadOnlyList<BusquedaGuardada>> DeUsuarioAsync(Guid usuarioId)
        => await _db.BusquedasGuardadas.Where(b => b.UsuarioId == usuarioId).OrderByDescending(b => b.FechaUtc).ToListAsync();

    public Task<BusquedaGuardada?> ObtenerAsync(Guid id) => _db.BusquedasGuardadas.FirstOrDefaultAsync(b => b.Id == id);

    public async Task<IReadOnlyList<BusquedaGuardada>> ListarParaAlertasAsync(DateTime revisadasAntesDeUtc, int maximo)
        => await _db.BusquedasGuardadas
            .Where(b => b.AlertasActivas && b.RevisadaHastaUtc < revisadasAntesDeUtc
                && _db.Usuarios.Any(u => u.Id == b.UsuarioId && !u.EstaEliminado && !u.EstaSuspendido))
            .OrderBy(b => b.RevisadaHastaUtc).Take(maximo).ToListAsync();

    public void Agregar(BusquedaGuardada b) => _db.BusquedasGuardadas.Add(b);
    public void Quitar(BusquedaGuardada b) => _db.BusquedasGuardadas.Remove(b);
}

public sealed class DeseoRepository : IDeseoRepository
{
    private readonly TruekeDbContext _db;
    public DeseoRepository(TruekeDbContext db) => _db = db;

    public async Task<IReadOnlyList<Deseo>> DeUsuarioAsync(Guid usuarioId)
        => await _db.Deseos.Where(d => d.UsuarioId == usuarioId).OrderByDescending(d => d.FechaUtc).ThenBy(d => d.Id).ToListAsync();

    public Task<Deseo?> ObtenerAsync(Guid id) => _db.Deseos.FirstOrDefaultAsync(d => d.Id == id);

    public async Task<IReadOnlyList<Deseo>> VisiblesDeUsuariosAsync(IReadOnlyCollection<Guid> usuarioIds)
        => usuarioIds.Count == 0 ? Array.Empty<Deseo>()
            : await _db.Deseos.AsNoTracking().Where(d => usuarioIds.Contains(d.UsuarioId) && d.Publico && !d.EstaOculto)
                .OrderByDescending(d => d.FechaUtc).ThenBy(d => d.Id).ToListAsync();

    public async Task<IReadOnlyList<Deseo>> ListarParaAvisosAsync(DateTime revisadosAntesDeUtc, int maximo)
        => await _db.Deseos
            .Where(d => d.AvisosActivos && d.RevisadoHastaUtc < revisadosAntesDeUtc
                && _db.Usuarios.Any(u => u.Id == d.UsuarioId && !u.EstaEliminado && !u.EstaSuspendido))
            .OrderBy(d => d.RevisadoHastaUtc).Take(maximo).ToListAsync();

    public void Agregar(Deseo d) => _db.Deseos.Add(d);
    public void Quitar(Deseo d) => _db.Deseos.Remove(d);
}

public sealed class FundacionRepository : IFundacionRepository
{
    private readonly TruekeDbContext _db;
    public FundacionRepository(TruekeDbContext db) => _db = db;

    public Task<Fundacion?> DeUsuarioAsync(Guid usuarioId) => _db.Fundaciones.FirstOrDefaultAsync(f => f.UsuarioId == usuarioId);

    public async Task<IReadOnlyList<Fundacion>> PorEstadoAsync(EstadoFundacion estado, int maximo)
        => await _db.Fundaciones.AsNoTracking().Where(f => f.Estado == estado)
            .OrderBy(f => f.FechaSolicitudUtc).ThenBy(f => f.Id).Take(maximo).ToListAsync();

    public Task<bool> NitEnUsoAsync(string nit, Guid excluirUsuarioId)
        => _db.Fundaciones.AnyAsync(f => f.Nit == nit && f.UsuarioId != excluirUsuarioId
            && (f.Estado == EstadoFundacion.Pendiente || f.Estado == EstadoFundacion.Aprobada));

    public async Task<IReadOnlyList<(Fundacion Fundacion, Usuario Usuario)>> ListarVisiblesAsync(int maximo)
        => (await _db.Fundaciones.AsNoTracking().Where(f => f.Estado == EstadoFundacion.Aprobada)
                .Join(_db.Usuarios.AsNoTracking().Where(u => !u.EstaEliminado && !u.EstaSuspendido),
                    f => f.UsuarioId, u => u.Id, (f, u) => new { f, u })
                .OrderBy(x => x.f.RazonSocial).ThenBy(x => x.f.Id).Take(maximo).ToListAsync())
            .Select(x => (x.f, x.u)).ToList();

    public async Task<IReadOnlyList<NecesidadFundacion>> NecesidadesAsync(Guid fundacionId)
        => await _db.NecesidadesFundacion.Where(n => n.FundacionId == fundacionId)
            .OrderBy(n => n.CubiertaUtc != null).ThenByDescending(n => n.Urgente).ThenByDescending(n => n.FechaUtc).ThenBy(n => n.Id).ToListAsync();

    public async Task<IReadOnlyList<NecesidadFundacion>> NecesidadesAbiertasAsync(IReadOnlyCollection<Guid> fundacionIds)
        => fundacionIds.Count == 0 ? [] : await _db.NecesidadesFundacion.AsNoTracking()
            .Where(n => fundacionIds.Contains(n.FundacionId) && n.CubiertaUtc == null)
            .OrderByDescending(n => n.Urgente).ThenByDescending(n => n.FechaUtc).ThenBy(n => n.Id).ToListAsync();

    public async Task<(NecesidadFundacion Necesidad, Fundacion Fundacion)?> NecesidadParaActualizarAsync(Guid necesidadId)
    {
        var x = await _db.NecesidadesFundacion.Where(n => n.Id == necesidadId)
            .Join(_db.Fundaciones, n => n.FundacionId, f => f.Id, (n, f) => new { n, f }).FirstOrDefaultAsync();
        return x is null ? null : (x.n, x.f);
    }

    public async Task<(NecesidadFundacion Necesidad, Fundacion Fundacion)?> NecesidadConFundacionAsync(Guid necesidadId)
    {
        var x = await _db.NecesidadesFundacion.AsNoTracking().Where(n => n.Id == necesidadId)
            .Join(_db.Fundaciones.AsNoTracking(), n => n.FundacionId, f => f.Id, (n, f) => new { n, f }).FirstOrDefaultAsync();
        return x is null ? null : (x.n, x.f);
    }

    public void Agregar(Fundacion f) => _db.Fundaciones.Add(f);
    public void Quitar(Fundacion f) => _db.Fundaciones.Remove(f);
    public void AgregarNecesidad(NecesidadFundacion n) => _db.NecesidadesFundacion.Add(n);
    public void QuitarNecesidad(NecesidadFundacion n) => _db.NecesidadesFundacion.Remove(n);
}

public sealed class EmpresaRepository : IEmpresaRepository
{
    private readonly TruekeDbContext _db;
    public EmpresaRepository(TruekeDbContext db) => _db = db;

    public Task<Empresa?> ObtenerAsync(Guid empresaId) => _db.Empresas.FirstOrDefaultAsync(e => e.Id == empresaId);

    public async Task<(MiembroEmpresa Miembro, Empresa Empresa)?> MembresiaAsync(Guid usuarioId)
    {
        var x = await _db.MiembrosEmpresa.Where(m => m.UsuarioId == usuarioId)
            .Join(_db.Empresas, m => m.EmpresaId, e => e.Id, (m, e) => new { m, e }).FirstOrDefaultAsync();
        return x is null ? null : (x.m, x.e);
    }

    public async Task<IReadOnlyList<MiembroEmpresa>> MiembrosAsync(Guid empresaId)
        => await _db.MiembrosEmpresa.Where(m => m.EmpresaId == empresaId)
            .OrderBy(m => m.UsuarioId == null).ThenBy(m => m.Rol).ThenBy(m => m.FechaInvitacionUtc).ThenBy(m => m.Id).ToListAsync();

    public Task<MiembroEmpresa?> InvitacionPorCodigoAsync(string codigoHash)
        => _db.MiembrosEmpresa.FirstOrDefaultAsync(m => m.CodigoHash == codigoHash);

    public Task<bool> NitEnUsoAsync(string nit, Guid excluirEmpresaId)
        => _db.Empresas.AnyAsync(e => e.Nit == nit && e.Id != excluirEmpresaId
            && (e.Estado == EstadoEmpresa.Pendiente || e.Estado == EstadoEmpresa.Aprobada));

    public async Task<IReadOnlyList<Empresa>> PorEstadoAsync(EstadoEmpresa? estado, int maximo)
        => await _db.Empresas.AsNoTracking().Where(e => estado == null || e.Estado == estado)
            .OrderBy(e => e.FechaSolicitudUtc).ThenBy(e => e.Id).Take(maximo).ToListAsync();

    public async Task<IReadOnlyList<Campana>> CampanasAsync(Guid empresaId)
        => await _db.Campanas.AsNoTracking().Where(c => c.EmpresaId == empresaId)
            .OrderByDescending(c => c.Inicio).ThenBy(c => c.Nombre).ThenBy(c => c.Id).ToListAsync();

    public Task<Campana?> CampanaAsync(Guid campanaId) => _db.Campanas.FirstOrDefaultAsync(c => c.Id == campanaId);

    public async Task<IReadOnlyDictionary<Guid, AvanceCampana>> AvanceCampanasAsync(Guid empresaId)
    {
        var ids = _db.Campanas.Where(c => c.EmpresaId == empresaId).Select(c => c.Id);
        var pubs = await _db.Publicaciones.AsNoTracking().Where(p => p.CampanaId != null && ids.Contains(p.CampanaId.Value)
                && p.Estado != EstadoPublicacionEnum.Cancelada)
            .GroupBy(p => p.CampanaId!.Value).Select(g => new { Id = g.Key, Total = g.Count() }).ToListAsync();
        var registros = await _db.RegistrosImpacto.AsNoTracking().Where(r => r.CampanaId != null && ids.Contains(r.CampanaId.Value))
            .GroupBy(r => r.CampanaId!.Value)
            .Select(g => new { Id = g.Key, Objetos = g.Count(), Kg = g.Sum(r => r.Kg), Co2 = g.Sum(r => r.KgCo2) }).ToListAsync();
        return pubs.Select(p => p.Id).Union(registros.Select(r => r.Id)).ToDictionary(id => id, id =>
        {
            var r = registros.FirstOrDefault(x => x.Id == id);
            return new AvanceCampana(id, pubs.FirstOrDefault(x => x.Id == id)?.Total ?? 0, r?.Objetos ?? 0, r?.Kg ?? 0, r?.Co2 ?? 0);
        });
    }

    public async Task<IReadOnlyList<RegistroParaInforme>> RegistrosParaInformeAsync(Guid empresaId, Guid? campanaId, DateTime desdeUtc, DateTime hastaUtc)
    {
        var campanas = _db.Campanas.Where(c => c.EmpresaId == empresaId && (campanaId == null || c.Id == campanaId)).Select(c => c.Id);
        var filas = await _db.RegistrosImpacto.AsNoTracking()
            .Where(r => r.CampanaId != null && campanas.Contains(r.CampanaId.Value) && r.FechaUtc >= desdeUtc && r.FechaUtc < hastaUtc)
            .Join(_db.Transacciones.AsNoTracking(), r => r.TransaccionId, t => t.Id, (r, t) => new
            {
                r,
                Evidencia = _db.EvidenciasEntrega.Any(e => e.SolicitudId == t.SolicitudId)
            })
            .OrderBy(x => x.r.FechaUtc).ThenBy(x => x.r.Id).ToListAsync();
        return filas.Select(x => new RegistroParaInforme(x.r, x.Evidencia)).ToList();
    }

    public async Task<IReadOnlyList<InformeResumen>> InformesAsync(Guid empresaId)
        => await _db.InformesImpacto.AsNoTracking().Where(i => i.EmpresaId == empresaId).OrderByDescending(i => i.EmitidoUtc)
            .Select(i => new InformeResumen(i.Id, i.EmpresaId, i.CampanaId, i.Desde, i.Hasta, i.EmitidoUtc, i.Versiones, i.Huella)).ToListAsync();

    public Task<InformeImpacto?> InformeAsync(Guid informeId) => _db.InformesImpacto.AsNoTracking().FirstOrDefaultAsync(i => i.Id == informeId);

    public void Agregar(Empresa e) => _db.Empresas.Add(e);
    public void AgregarMiembro(MiembroEmpresa m) => _db.MiembrosEmpresa.Add(m);
    public void QuitarMiembro(MiembroEmpresa m) => _db.MiembrosEmpresa.Remove(m);
    public void AgregarCampana(Campana c) => _db.Campanas.Add(c);
    public void AgregarInforme(InformeImpacto i) => _db.InformesImpacto.Add(i);
}

public sealed class EvidenciaEntregaRepository : IEvidenciaEntregaRepository
{
    private readonly TruekeDbContext _db;
    public EvidenciaEntregaRepository(TruekeDbContext db) => _db = db;

    public async Task<IReadOnlyList<EvidenciaEntrega>> DeSolicitudAsync(Guid solicitudId)
        => await _db.EvidenciasEntrega.AsNoTracking().Where(e => e.SolicitudId == solicitudId).OrderBy(e => e.FechaUtc).ToListAsync();

    public async Task<IReadOnlyDictionary<Guid, int>> ContarAsync(IReadOnlyCollection<Guid> solicitudIds)
        => solicitudIds.Count == 0 ? new Dictionary<Guid, int>() : await _db.EvidenciasEntrega.AsNoTracking()
            .Where(e => solicitudIds.Contains(e.SolicitudId)).GroupBy(e => e.SolicitudId)
            .Select(g => new { g.Key, Total = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Total);

    public void Agregar(EvidenciaEntrega e) => _db.EvidenciasEntrega.Add(e);
}

public sealed class SuscripcionPushRepository : ISuscripcionPushRepository
{
    private readonly TruekeDbContext _db;
    public SuscripcionPushRepository(TruekeDbContext db) => _db = db;

    public Task<SuscripcionPush?> PorEndpointAsync(string endpoint) => _db.SuscripcionesPush.FirstOrDefaultAsync(s => s.Endpoint == endpoint);

    public async Task<IReadOnlyList<SuscripcionPush>> DeUsuarioAsync(Guid usuarioId)
        => await _db.SuscripcionesPush.Where(s => s.UsuarioId == usuarioId).OrderByDescending(s => s.FechaUtc).ToListAsync();

    public void Agregar(SuscripcionPush s) => _db.SuscripcionesPush.Add(s);
    public void Quitar(SuscripcionPush s) => _db.SuscripcionesPush.Remove(s);

    public async Task EliminarAsync(IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0) return;
        _db.SuscripcionesPush.RemoveRange(await _db.SuscripcionesPush.Where(s => ids.Contains(s.Id)).ToListAsync());
        await _db.SaveChangesAsync();
    }
}

public sealed class FavoritoRepository : IFavoritoRepository
{
    private readonly TruekeDbContext _db;
    public FavoritoRepository(TruekeDbContext db) => _db = db;

    public Task<Favorito?> ObtenerAsync(Guid usuarioId, Guid publicacionId)
        => _db.Favoritos.FirstOrDefaultAsync(f => f.UsuarioId == usuarioId && f.PublicacionId == publicacionId);

    public async Task<IReadOnlySet<Guid>> FiltrarFavoritasAsync(Guid usuarioId, IReadOnlyCollection<Guid> publicacionIds)
        => (await _db.Favoritos.AsNoTracking().Where(f => f.UsuarioId == usuarioId && publicacionIds.Contains(f.PublicacionId))
            .Select(f => f.PublicacionId).ToListAsync()).ToHashSet();

    public async Task<(IReadOnlyList<Guid> Ids, int Total)> ListarAsync(Guid usuarioId, int pagina, int tamano)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = _db.Favoritos.AsNoTracking().Where(f => f.UsuarioId == usuarioId);
        var total = await q.CountAsync();
        var ids = await q.OrderByDescending(f => f.FechaUtc).Skip((pagina - 1) * tamano).Take(tamano).Select(f => f.PublicacionId).ToListAsync();
        return (ids, total);
    }

    public Task<int> ContarAsync(Guid usuarioId) => _db.Favoritos.CountAsync(f => f.UsuarioId == usuarioId);
    public Task<int> ContarPorPublicacionAsync(Guid publicacionId) => _db.Favoritos.CountAsync(f => f.PublicacionId == publicacionId);
    public Task<int> ContarDePublicacionesAsync(IReadOnlyCollection<Guid> publicacionIds)
        => publicacionIds.Count == 0 ? Task.FromResult(0) : _db.Favoritos.CountAsync(f => publicacionIds.Contains(f.PublicacionId));
    public void Agregar(Favorito favorito) => _db.Favoritos.Add(favorito);
    public void Quitar(Favorito favorito) => _db.Favoritos.Remove(favorito);
}

public sealed class CalificacionRepository : ICalificacionRepository
{
    private readonly TruekeDbContext _db;
    public CalificacionRepository(TruekeDbContext db) => _db = db;

    public Task<Calificacion?> ObtenerAsync(Guid id) => _db.Calificaciones.Include(c => c.Autor).FirstOrDefaultAsync(c => c.Id == id);

    public Task<bool> ExisteAsync(Guid solicitudId, Guid autorId)
        => _db.Calificaciones.AnyAsync(c => c.SolicitudId == solicitudId && c.AutorId == autorId);

    public async Task<IReadOnlySet<Guid>> SolicitudesCalificadasPorAsync(Guid autorId, IReadOnlyCollection<Guid> solicitudIds)
        => (await _db.Calificaciones.AsNoTracking().Where(c => c.AutorId == autorId && solicitudIds.Contains(c.SolicitudId))
            .Select(c => c.SolicitudId).ToListAsync()).ToHashSet();

    public async Task<(IReadOnlyList<Calificacion> Items, int Total)> ListarRecibidasAsync(Guid calificadoId, int pagina, int tamano)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = _db.Calificaciones.AsNoTracking().Include(c => c.Autor).Where(c => c.CalificadoId == calificadoId);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(c => c.FechaUtc).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Calificacion>> ListarDelAutorAsync(Guid autorId, int maximo)
        => await _db.Calificaciones.AsNoTracking().Where(c => c.AutorId == autorId).OrderByDescending(c => c.FechaUtc).Take(maximo).ToListAsync();

    public async Task<IReadOnlyList<int>> DistribucionAsync(Guid calificadoId)
    {
        var conteo = await _db.Calificaciones.AsNoTracking()
            .Where(c => c.CalificadoId == calificadoId && c.CuentaEnPromedio)
            .GroupBy(c => c.Estrellas).Select(g => new { Estrellas = g.Key, Total = g.Count() }).ToListAsync();
        return Enumerable.Range(1, 5).Select(e => conteo.FirstOrDefault(x => x.Estrellas == e)?.Total ?? 0).ToList();
    }

    public Task<bool> ExisteContadaEntreDesdeAsync(Guid autorId, Guid calificadoId, DateTime desdeUtc)
        => _db.Calificaciones.AnyAsync(c => c.AutorId == autorId && c.CalificadoId == calificadoId && c.CuentaEnPromedio && c.FechaUtc >= desdeUtc);

    public void Agregar(Calificacion calificacion) => _db.Calificaciones.Add(calificacion);
}

public sealed class ComentarioRepository : IComentarioRepository
{
    private readonly TruekeDbContext _db;
    public ComentarioRepository(TruekeDbContext db) => _db = db;

    public Task<Comentario?> ObtenerPorIdAsync(Guid id)
        => _db.Comentarios.Include(c => c.Autor).FirstOrDefaultAsync(c => c.Id == id);

    public async Task<(IReadOnlyList<Comentario> Items, int Total)> ListarPorPublicacionAsync(Guid publicacionId, bool incluirOcultos, int pagina, int tamano, DateTime ahoraUtc)
    {
        pagina = Math.Max(pagina, 1);
        tamano = Math.Clamp(tamano, 1, 50);
        var q = _db.Comentarios.AsNoTracking().Include(c => c.Autor).Where(c => c.PublicacionId == publicacionId);
        if (!incluirOcultos)
            q = q.Where(c => !c.EstaOculto
                && !(c.Autor!.EstaSuspendido && (c.Autor.SuspendidoHasta == null || c.Autor.SuspendidoHasta > ahoraUtc)));
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(c => c.FechaUtc).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync();
        return (items, total);
    }

    public Task<int> ContarDelAutorDesdeAsync(Guid autorId, DateTime desdeUtc)
        => _db.Comentarios.CountAsync(c => c.AutorId == autorId && c.FechaUtc >= desdeUtc);

    public async Task<IReadOnlyList<Comentario>> ListarDelAutorAsync(Guid autorId, int maximo)
        => await _db.Comentarios.Where(c => c.AutorId == autorId).OrderByDescending(c => c.FechaUtc).Take(maximo).ToListAsync();

    public void Agregar(Comentario comentario) => _db.Comentarios.Add(comentario);
}

public sealed class PendientesModeracionRepository : IPendientesModeracionRepository
{
    private readonly TruekeDbContext _db;
    public PendientesModeracionRepository(TruekeDbContext db) => _db = db;

    // Un mismo DbContext no admite consultas en paralelo: van una tras otra (son conteos con índice o tablas pequeñas).
    public async Task<ConteoPendientesModeracion> ContarAsync(DateTime ahoraUtc) => new(
        Publicaciones: await PublicacionRepository.PendientesDeModeracion(_db).CountAsync(),
        Denuncias: await _db.Denuncias.Where(d => d.Estado == EstadoDenuncia.Pendiente).Select(d => new { d.Tipo, d.ObjetivoId }).Distinct().CountAsync(),
        Apelaciones: await _db.Apelaciones.CountAsync(a => a.Estado == EstadoApelacion.Pendiente),
        Fotos: await _db.Usuarios.CountAsync(u => u.EstadoFoto == EstadoFotoPerfil.EnRevision && u.FotoUrl != null && !u.EstaEliminado),
        Verificaciones: await _db.Usuarios.CountAsync(u => u.EstadoVerificacion == EstadoVerificacion.Pendiente),
        Negocios: await UsuarioRepository.NegociosPorVerificar(_db, ahoraUtc).CountAsync(),
        Pqr: await _db.Pqrs.CountAsync(p => p.Estado == EstadoPqr.Abierta || p.Estado == EstadoPqr.EnTramite),
        Pagos: await _db.Pagos.CountAsync(p => p.Estado == EstadoPago.RequiereRevision),
        Facturas: await _db.Facturas.CountAsync(f => f.Estado == EstadoFactura.Pendiente),
        Menores: await _db.Usuarios.CountAsync(u => u.MenorDetectadoUtc != null && !u.EstaEliminado),
        Fundaciones: await _db.Fundaciones.CountAsync(f => f.Estado == EstadoFundacion.Pendiente),
        Empresas: await _db.Empresas.CountAsync(e => e.Estado == EstadoEmpresa.Pendiente),
        MensajesMarcados: await ConversacionRepository.MarcadosPendientes(_db).CountAsync());
}

public sealed class AuditoriaRepository : IAuditoriaRepository
{
    private readonly TruekeDbContext _db;
    public AuditoriaRepository(TruekeDbContext db) => _db = db;
    public void Agregar(AuditoriaEvento evento) => _db.Auditoria.Add(evento);
}
