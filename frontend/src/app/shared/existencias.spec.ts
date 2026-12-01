import type { PublicacionDto, SolicitudDto } from '../api/tipos';
import { conExistencias, precioBloqueado, puedeActivarExistencias, puedeAjustar, puedeRebajar, resumenExistencias, textoUnidades, textoVendidas, textoVenta, totalVenta } from './existencias';

const venta = (p: Partial<PublicacionDto> = {}) =>
  ({ esMia: true, modo: 'Compra', esMercanciaNueva: true, condicion: 'Nuevo', estado: 'Disponible', interesados: 0, ...p }) as PublicacionDto;

describe('existencias', () => {
  it('cuenta las unidades en singular y plural', () => {
    expect(textoUnidades(1)).toBe('1 unidad');
    expect(textoUnidades(12)).toBe('12 unidades');
    expect(textoUnidades(0)).toBe('0 unidades');
    expect(textoUnidades(null)).toBe('0 unidades');
  });

  it('el total es el precio por unidad por las unidades (al menos una)', () => {
    expect(totalVenta(10_000, 5)).toBe(50_000);
    expect(totalVenta(10_000, 0)).toBe(10_000);
    expect(totalVenta(null, 3)).toBe(0);
  });

  it('un objeto único no vende por unidades', () => {
    expect(conExistencias(venta())).toBe(false);
    expect(conExistencias(venta({ unidadesDisponibles: 0 }))).toBe(true); // agotada también vende por unidades
    expect(resumenExistencias(venta())).toBe('');
    expect(textoVendidas(venta())).toBe('');
  });

  it('resume lo que queda y lo vendido', () => {
    expect(resumenExistencias(venta({ unidadesDisponibles: 15, unidadesVendidas: 5 }))).toBe('Quedan 15 · 5 vendidas');
    expect(resumenExistencias(venta({ unidadesDisponibles: 1, unidadesVendidas: 1 }))).toBe('Queda 1 · 1 vendida');
    expect(resumenExistencias(venta({ unidadesDisponibles: 0, unidadesVendidas: 8 }))).toBe('Agotado · 8 vendidas');
    expect(resumenExistencias(venta({ unidadesDisponibles: 20, unidadesVendidas: 0 }))).toBe('Quedan 20');
  });

  it('el contador público aparece desde la primera venta', () => {
    expect(textoVendidas(venta({ unidadesDisponibles: 20, unidadesVendidas: 0 }))).toBe('');
    expect(textoVendidas(venta({ unidadesDisponibles: 19, unidadesVendidas: 1 }))).toBe('1 unidad vendida');
    expect(textoVendidas(venta({ unidadesDisponibles: 10, unidadesVendidas: 35 }))).toBe('35 unidades vendidas');
  });

  it('solo se activan las unidades de una venta de mercancía nueva propia, disponible y sin interesados', () => {
    expect(puedeActivarExistencias(venta())).toBe(true);
    expect(puedeActivarExistencias(venta({ esMia: false }))).toBe(false);
    expect(puedeActivarExistencias(venta({ modo: 'Trueke' }))).toBe(false);
    expect(puedeActivarExistencias(venta({ esMercanciaNueva: false }))).toBe(false);
    expect(puedeActivarExistencias(venta({ condicion: 'Usado' }))).toBe(false);
    expect(puedeActivarExistencias(venta({ unidadesDisponibles: 5 }))).toBe(false); // ya las tiene
    expect(puedeActivarExistencias(venta({ estado: 'EnNegociacion' }))).toBe(false);
    expect(puedeActivarExistencias(venta({ interesados: 2 }))).toBe(false);
    expect(puedeActivarExistencias(null)).toBe(false);
  });

  it('el vendedor puede dar un precio por cantidad solo mientras responde una solicitud de varias unidades', () => {
    const s = { soyDuenio: true, publicacionConExistencias: true, estado: 'Pendiente', meTocaResponder: true, cantidad: 5 } as SolicitudDto;
    expect(puedeRebajar(s)).toBe(true);
    expect(puedeRebajar({ ...s, cantidad: 1 })).toBe(false);
    expect(puedeRebajar({ ...s, soyDuenio: false })).toBe(false);
    expect(puedeRebajar({ ...s, meTocaResponder: false })).toBe(false);
    expect(puedeRebajar({ ...s, estado: 'Aceptada' })).toBe(false); // aceptada ya no se cambia en esta versión
    expect(puedeRebajar({ ...s, publicacionConExistencias: false })).toBe(false);
  });
});

describe('ajuste de una venta aceptada', () => {
  const aceptada = { estado: 'Aceptada', publicacionConExistencias: true, ajustesRestantes: 3, ajusteEnCurso: false } as SolicitudDto;

  it('escribe la venta como unidades por precio igual al total', () => {
    expect(textoVenta(3, 9_000)).toMatch(/^3 unidades × \$\s?9\.000 = \$\s?27\.000$/);
    expect(textoVenta(1, 10_000)).toMatch(/^1 unidad × \$\s?10\.000 = \$\s?10\.000$/);
  });

  it('se puede ajustar una venta aceptada con unidades, sin otro ajuste en curso y con intentos', () => {
    expect(puedeAjustar(aceptada)).toBe(true);
    expect(puedeAjustar({ ...aceptada, ajusteEnCurso: true })).toBe(false);
    expect(puedeAjustar({ ...aceptada, ajustesRestantes: 0 })).toBe(false);
    expect(puedeAjustar({ ...aceptada, estado: 'Pendiente' })).toBe(false);
    expect(puedeAjustar({ ...aceptada, publicacionConExistencias: false })).toBe(false);
  });

  it('el precio se bloquea cuando alguna de las partes ya confirmó la entrega', () => {
    expect(precioBloqueado({})).toBe(false);
    expect(precioBloqueado({ confirmadaPorDuenio: true })).toBe(true);
    expect(precioBloqueado({ confirmadaPorSolicitante: true })).toBe(true);
  });
});
