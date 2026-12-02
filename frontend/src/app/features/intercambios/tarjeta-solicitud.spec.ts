import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { SolicitudDto } from '../../api/tipos';
import { TarjetaSolicitud } from './tarjeta-solicitud';

describe('TarjetaSolicitud (negociación)', () => {
  const base: SolicitudDto = {
    id: 's1',
    publicacionId: 'p1',
    publicacionTitulo: 'Bicicleta',
    modo: 'Trueke',
    estado: 'Pendiente',
    mensaje: 'Hola',
    fechaSolicitud: '2026-10-24T10:00:00Z',
    propietario: { id: 'u1', nombre: 'Ana' },
    solicitante: { id: 'u2', nombre: 'Beto' },
    ofrecidas: [],
    contraofertas: 0,
    contraofertasRestantes: 5,
  } as SolicitudDto;

  function crear(s: Partial<SolicitudDto>) {
    TestBed.configureTestingModule({ imports: [TarjetaSolicitud], providers: [provideRouter([])] });
    const f = TestBed.createComponent(TarjetaSolicitud);
    f.componentRef.setInput('solicitud', { ...base, ...s });
    f.detectChanges();
    return f.nativeElement as HTMLElement;
  }
  const botones = (el: HTMLElement) => [...el.querySelectorAll('footer button')].map((b) => b.textContent?.trim());

  it('al dueño con el turno le muestra rechazar, contraofertar y aceptar', () => {
    const el = crear({ soyDuenio: true, meTocaResponder: true });
    expect(botones(el)).toEqual(['Rechazar', 'Contraofertar', 'Aceptar y reservar']);
  });

  it('quien envió una contraoferta solo espera o se retira', () => {
    const el = crear({ soyDuenio: true, meTocaResponder: false, contraofertas: 1, contraofertasRestantes: 4 });
    expect(botones(el)).toEqual(['Rechazar']);
    expect(el.textContent).toContain('Esperando la respuesta de Beto (contraoferta 1 de 5)');
  });

  it('quien pidió acepta la contraoferta del dueño y ve el precio propuesto', () => {
    const el = crear({ modo: 'Compra', soyDuenio: false, meTocaResponder: true, contraofertas: 1, contraofertasRestantes: 4, precioPublicadoCop: 50000, precioPropuestoCop: 45000 });
    expect(botones(el)).toEqual(['Retirar solicitud', 'Contraofertar', 'Aceptar contraoferta']);
    expect(el.textContent).toContain('Ana te hizo una contraoferta');
    expect(el.textContent).toMatch(/45\.000/);
  });

  it('sin contraofertas restantes ni en una donación hay botón de contraofertar', () => {
    expect(botones(crear({ soyDuenio: false, meTocaResponder: true, contraofertas: 5, contraofertasRestantes: 0 }))).not.toContain('Contraofertar');
    TestBed.resetTestingModule();
    expect(botones(crear({ modo: 'Donacion', soyDuenio: true, meTocaResponder: true }))).toEqual(['Rechazar', 'Aceptar y reservar']);
  });

  it('en una venta que acepta trueke, la propuesta de objetos recuerda el precio publicado', () => {
    const el = crear({ soyDuenio: true, meTocaResponder: true, publicacionAceptaTrueke: true, precioPublicadoCop: 300000 });
    expect(el.textContent).toMatch(/venta en \$\s?300\.000 que también acepta trueke/);
    expect(botones(el)).toContain('Contraofertar');
  });

  it('muestra todos los objetos ofrecidos', () => {
    const el = crear({
      soyDuenio: true,
      meTocaResponder: true,
      ofrecidas: [
        { id: 'o1', titulo: 'Patineta', condicion: 'Usado' },
        { id: 'o2', titulo: 'Casco', condicion: 'Nuevo' },
      ],
    });
    expect([...el.querySelectorAll('a[aria-label^="Te ofrece:"]')].map((a) => a.getAttribute('aria-label'))).toEqual(['Te ofrece: Patineta', 'Te ofrece: Casco']);
  });

  it('en un trueke con dinero dice cuánto y quién le paga a quién, desde cada punto de vista', () => {
    const solicitantePaga = { complementoCop: 50000, complementoLoPagaSolicitante: true };
    const comoDuenio = crear({ soyDuenio: true, ...solicitantePaga }).textContent ?? '';
    expect(comoDuenio).toContain('Dinero para completar');
    expect(comoDuenio).toContain('Beto te paga a ti.');
    expect(comoDuenio).toContain('Trueke no recibe ni guarda este dinero');
    TestBed.resetTestingModule();
    const comoSolicitante = crear({ soyDuenio: false, ...solicitantePaga }).textContent ?? '';
    expect(comoSolicitante).toContain('Tú le pagas a Ana.');
    TestBed.resetTestingModule();
    expect(crear({ soyDuenio: false }).textContent).not.toContain('Dinero para completar');
  });
});

describe('TarjetaSolicitud (publicación con existencias)', () => {
  const venta: SolicitudDto = {
    id: 's1',
    publicacionId: 'p1',
    publicacionTitulo: 'Camisetas nuevas',
    modo: 'Compra',
    estado: 'Pendiente',
    mensaje: 'Las quiero',
    fechaSolicitud: '2026-12-01T10:00:00Z',
    propietario: { id: 'u1', nombre: 'Ana' },
    solicitante: { id: 'u2', nombre: 'Beto' },
    ofrecidas: [],
    contraofertas: 0,
    contraofertasRestantes: 5,
    publicacionConExistencias: true,
    cantidad: 5,
    precioPropuestoCop: 10000,
    precioPublicadoCop: 10000,
  } as SolicitudDto;

  function crear(s: Partial<SolicitudDto>) {
    TestBed.configureTestingModule({ imports: [TarjetaSolicitud], providers: [provideRouter([])] });
    const f = TestBed.createComponent(TarjetaSolicitud);
    f.componentRef.setInput('solicitud', { ...venta, ...s });
    f.detectChanges();
    return f.nativeElement as HTMLElement;
  }
  const botones = (el: HTMLElement) => [...el.querySelectorAll('footer button')].map((b) => b.textContent?.trim());

  it('muestra las unidades, el precio por unidad y el total', () => {
    const el = crear({ soyDuenio: true, meTocaResponder: true });
    expect(el.querySelector('[data-venta-unidades]')?.textContent).toMatch(/5 unidades × \$\s?10\.000 = \$\s?50\.000/);
  });

  it('al vendedor le ofrece aceptar por el total o cambiar el precio de esta venta, con el mismo peso', () => {
    const el = crear({ soyDuenio: true, meTocaResponder: true });
    expect(botones(el)[0]).toBe('Rechazar');
    expect(botones(el)[1]).toBe('Cambiar precio para esta venta');
    expect(botones(el)[2]).toMatch(/^Aceptar por \$\s?50\.000$/);
    const clases = [...el.querySelectorAll('footer button')].slice(1).map((b) => b.className);
    expect(clases.every((c) => c.includes('btn-primario'))).toBe(true);
  });

  it('con varias unidades recuerda que puede dar un precio por cantidad, y no con una sola', () => {
    expect(crear({ soyDuenio: true, meTocaResponder: true }).querySelector('[data-ayuda-rebaja]')?.textContent).toContain('precio por cantidad');
    TestBed.resetTestingModule();
    expect(crear({ soyDuenio: true, meTocaResponder: true, cantidad: 1, precioPropuestoCop: 10000 }).querySelector('[data-ayuda-rebaja]')).toBeNull();
  });

  it('quien compra solo puede cambiar las unidades, no el precio', () => {
    const el = crear({ soyDuenio: false, meTocaResponder: true, contraofertas: 1, contraofertasRestantes: 4, precioPropuestoCop: 9000 });
    expect(botones(el)).toEqual(['Retirar solicitud', 'Cambiar unidades', 'Aceptar contraoferta']);
    expect(el.querySelector('[data-venta-unidades]')?.textContent).toMatch(/5 unidades × \$\s?9\.000 = \$\s?45\.000/);
    expect(el.querySelector('[data-venta-unidades]')?.textContent).toMatch(/Hoy la publicación está en \$\s?10\.000 por unidad/);
  });

  it('si se agotaron las unidades, la solicitud espera y nadie puede aceptarla todavía', () => {
    const comoDuenio = crear({ soyDuenio: true, meTocaResponder: true, enEspera: true });
    expect(comoDuenio.textContent).toContain('Se agotaron las unidades por ahora');
    expect(botones(comoDuenio)).toEqual(['Rechazar']);
    TestBed.resetTestingModule();
    const comoComprador = crear({ soyDuenio: false, enEspera: true });
    expect(comoComprador.textContent).toContain('Estás en lista de espera');
    expect(comoComprador.textContent).toContain('si el vendedor repone');
  });

  it('la línea de tiempo promete 1 Eco-Punto: una venta de mercancía nueva no da los 5 de una compra común', () => {
    expect(crear({ soyDuenio: true }).textContent).toContain('+1 Eco-Puntos');
    TestBed.resetTestingModule();
    expect(crear({ soyDuenio: true, publicacionConExistencias: false }).textContent).toContain('+5 Eco-Puntos');
  });

  it('una vez aceptada, las dos partes confirman que se entregaron todas las unidades', () => {
    const el = crear({ estado: 'Aceptada', soyDuenio: true });
    expect(el.textContent).toContain('cuando las 5 unidades cambien de manos');
    expect(el.querySelector('[data-venta-unidades]')?.textContent).toContain('Venta acordada');
    expect(botones(el)).toContain('Confirmar entrega');
  });
});

describe('TarjetaSolicitud (ajuste de una venta aceptada)', () => {
  const aceptada: SolicitudDto = {
    id: 's1',
    publicacionId: 'p1',
    publicacionTitulo: 'Camisetas nuevas',
    modo: 'Compra',
    estado: 'Aceptada',
    mensaje: 'Las quiero',
    fechaSolicitud: '2026-12-01T10:00:00Z',
    propietario: { id: 'u1', nombre: 'Ana' },
    solicitante: { id: 'u2', nombre: 'Beto' },
    ofrecidas: [],
    publicacionConExistencias: true,
    cantidad: 5,
    precioPropuestoCop: 10000,
    ajustesRestantes: 3,
  } as SolicitudDto;

  function crear(s: Partial<SolicitudDto>) {
    TestBed.configureTestingModule({ imports: [TarjetaSolicitud], providers: [provideRouter([])] });
    const f = TestBed.createComponent(TarjetaSolicitud);
    f.componentRef.setInput('solicitud', { ...aceptada, ...s });
    f.detectChanges();
    return f.nativeElement as HTMLElement;
  }
  const botones = (el: HTMLElement) => [...el.querySelectorAll('footer button')].map((b) => b.textContent?.trim());

  it('una venta aceptada se puede ajustar antes de confirmar, y la ayuda dice hasta cuándo se cambia el precio', () => {
    const el = crear({ soyDuenio: true });
    expect(botones(el)).toEqual(['Ajustar la venta', 'No se concretó', 'Confirmar entrega']);
    expect(el.querySelector('[data-ayuda-ajuste]')?.textContent).toContain('hasta que alguien confirme la entrega');
  });

  it('con una entrega confirmada el vendedor ve que el precio ya no se cambia, pero las unidades sí', () => {
    const el = crear({ soyDuenio: true, confirmadaPorSolicitante: true });
    expect(botones(el)).toContain('Ajustar la venta');
    expect(el.querySelector('[data-ayuda-ajuste]')?.textContent).toContain('El precio ya no se puede cambiar');
  });

  it('quien compra recibe la pista de ajustar si las unidades entregadas no son las acordadas', () => {
    const el = crear({ soyDuenio: false });
    expect(el.querySelector('[data-ayuda-ajuste]')?.textContent).toContain('antes de confirmar la entrega');
  });

  it('quien propuso un ajuste lo ve esperando, puede retirarlo y no puede confirmar la entrega', () => {
    const el = crear({ soyDuenio: false, ajusteEnCurso: true, ajustePropuestoPorMi: true, ajusteCantidad: 3 });
    expect(el.querySelector('[data-ajuste]')?.textContent).toContain('Propusiste ajustar la venta');
    expect(el.querySelector('[data-ajuste]')?.textContent).toMatch(/3 unidades × \$\s?10\.000 = \$\s?30\.000/);
    expect(el.querySelector('[data-ajuste]')?.textContent).toMatch(/Ahora: 5 unidades × \$\s?10\.000 = \$\s?50\.000/);
    expect(botones(el)).toEqual(['Retirar mi ajuste', 'No se concretó']);
  });

  it('quien debe responder acepta o rechaza, y el precio nuevo se ve en el total', () => {
    const el = crear({ soyDuenio: false, ajusteEnCurso: true, ajustePropuestoPorMi: false, ajusteCantidad: 3, ajustePrecioCop: 9000 });
    expect(el.querySelector('[data-ajuste]')?.textContent).toContain('Ana propone ajustar la venta');
    expect(el.querySelector('[data-ajuste]')?.textContent).toMatch(/3 unidades × \$\s?9\.000 = \$\s?27\.000/);
    expect(botones(el)).toEqual(['Rechazar ajuste', 'Aceptar ajuste', 'No se concretó']);
  });

  it('sin ajustes restantes, o en un objeto único, no hay botón de ajustar', () => {
    expect(botones(crear({ soyDuenio: true, ajustesRestantes: 0 }))).not.toContain('Ajustar la venta');
    TestBed.resetTestingModule();
    expect(botones(crear({ soyDuenio: true, publicacionConExistencias: false }))).not.toContain('Ajustar la venta');
  });
});

describe('TarjetaSolicitud (Eco-Puntos de una venta)', () => {
  const venta: SolicitudDto = {
    id: 's1', publicacionId: 'p1', publicacionTitulo: 'Bolso', modo: 'Compra', estado: 'Pendiente', mensaje: 'Lo quiero',
    fechaSolicitud: '2026-12-02T10:00:00Z', propietario: { id: 'u1', nombre: 'Ana' }, solicitante: { id: 'u2', nombre: 'Beto' },
    ofrecidas: [], contraofertas: 0, contraofertasRestantes: 5, precioPropuestoCop: 50000,
  } as SolicitudDto;

  function crear(s: Partial<SolicitudDto>) {
    TestBed.configureTestingModule({ imports: [TarjetaSolicitud], providers: [provideRouter([])] });
    const f = TestBed.createComponent(TarjetaSolicitud);
    f.componentRef.setInput('solicitud', { ...venta, ...s });
    f.detectChanges();
    return f.nativeElement.textContent as string;
  }

  it('una venta de mercancía nueva de un solo objeto promete 1 Eco-Punto, no 5', () => {
    expect(crear({ publicacionEsMercanciaNueva: true })).toContain('+1 Eco-Puntos');
  });

  it('una compra de segunda mano sigue prometiendo 5, y un trueke con mercancía nueva sus 10', () => {
    expect(crear({ publicacionEsMercanciaNueva: false })).toContain('+5 Eco-Puntos');
    TestBed.resetTestingModule();
    expect(crear({ modo: 'Trueke', publicacionEsMercanciaNueva: true })).toContain('+10 Eco-Puntos');
  });
});
