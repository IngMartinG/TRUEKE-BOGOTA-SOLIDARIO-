import type { PublicacionDto, SolicitudDto } from '../api/tipos';
import { cop } from './pipes';

/** Máximo de unidades de una publicación (el mismo del backend: Publicacion.MaxUnidades). */
export const MAX_UNIDADES = 9_999;

/** "1 unidad" / "12 unidades". */
export const textoUnidades = (n: number | null | undefined): string => `${n ?? 0} ${n === 1 ? 'unidad' : 'unidades'}`;

/** Total de una venta por unidades: precio por unidad × cantidad. */
export const totalVenta = (porUnidad: number | null | undefined, cantidad: number | null | undefined): number =>
  Math.round((porUnidad ?? 0) * Math.max(cantidad ?? 1, 1));

/** La publicación vende por unidades (tiene existencias): sigue en el catálogo mientras queden. */
export const conExistencias = (p: Pick<PublicacionDto, 'unidadesDisponibles'> | null | undefined): boolean =>
  p?.unidadesDisponibles != null;

/**
 * Un objeto único de venta de mercancía nueva, disponible y sin personas interesadas, puede pasar a tener existencias (el
 * servidor vuelve a comprobarlo, incluido que no haya solicitudes en curso).
 */
export const puedeActivarExistencias = (p: PublicacionDto | null | undefined): boolean =>
  !!p?.esMia && p.modo === 'Compra' && !!p.esMercanciaNueva && p.condicion === 'Nuevo' && !conExistencias(p) && p.estado === 'Disponible' && !p.interesados;

/** Línea corta para tarjetas y listas: "Quedan 15 · 5 vendidas" (vacía si no vende por unidades). */
export const resumenExistencias = (p: Pick<PublicacionDto, 'unidadesDisponibles' | 'unidadesVendidas'> | null | undefined): string => {
  if (!conExistencias(p)) return '';
  const libres = p!.unidadesDisponibles!;
  const vendidas = p!.unidadesVendidas ?? 0;
  const quedan = libres === 0 ? 'Agotado' : libres === 1 ? 'Queda 1' : `Quedan ${libres}`;
  return vendidas > 0 ? `${quedan} · ${vendidas} ${vendidas === 1 ? 'vendida' : 'vendidas'}` : quedan;
};

/** Texto del contador público de ventas ("12 unidades vendidas"); vacío si todavía no hay ninguna. */
export const textoVendidas = (p: Pick<PublicacionDto, 'unidadesDisponibles' | 'unidadesVendidas'> | null | undefined): string =>
  conExistencias(p) && (p!.unidadesVendidas ?? 0) > 0 ? `${textoUnidades(p!.unidadesVendidas)} ${p!.unidadesVendidas === 1 ? 'vendida' : 'vendidas'}` : '';

/** "3 unidades × $9.000 = $27.000". */
export const textoVenta = (cantidad: number | null | undefined, porUnidad: number | null | undefined): string =>
  `${textoUnidades(cantidad)} × ${cop(porUnidad)} = ${cop(totalVenta(porUnidad, cantidad))}`;

/** Se puede proponer un ajuste a esta venta: aceptada, de una publicación con unidades, sin otro ajuste en curso y con intentos. */
export const puedeAjustar = (s: SolicitudDto): boolean =>
  !!s.publicacionConExistencias && s.estado === 'Aceptada' && !s.ajusteEnCurso && (s.ajustesRestantes ?? 0) > 0;

/** Alguien ya confirmó la entrega: el precio por unidad ya no se puede cambiar (las unidades sí). */
export const precioBloqueado = (s: Pick<SolicitudDto, 'confirmadaPorDuenio' | 'confirmadaPorSolicitante'>): boolean =>
  !!s.confirmadaPorDuenio || !!s.confirmadaPorSolicitante;

/**
 * El vendedor puede cambiar el precio de esta venta mientras se negocia: la solicitud es de una publicación con existencias, de
 * varias unidades (donde una rebaja por cantidad tiene sentido) y le toca responder a él.
 */
export const puedeRebajar = (s: SolicitudDto): boolean =>
  !!s.soyDuenio && !!s.publicacionConExistencias && s.estado === 'Pendiente' && !!s.meTocaResponder && (s.cantidad ?? 1) > 1;
