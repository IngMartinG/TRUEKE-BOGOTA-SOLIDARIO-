import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { CrearPublicacionRequest } from '../../api/tipos';
import { CatalogoApi } from '../../core/api/catalogo.api';
import { EmpresasApi } from '../../core/api/empresas.api';
import { FundacionesApi } from '../../core/api/fundaciones.api';
import { AvisosService } from '../../core/avisos.service';
import { ConfigService } from '../../core/config.service';
import { SesionService } from '../../core/sesion.service';
import { SubidasService } from '../../core/subidas.service';
import Publicar from './publicar';

const NECESIDAD = '3f2b8c1e-5a4d-4e6f-9b7a-1c2d3e4f5a6b';

/** Lo que la prueba toca del componente (miembros protegidos). */
interface Interno {
  form: { patchValue(v: object): void };
  paso: { set(v: number): void };
  pasoMaximo: { set(v: number): void };
  publicar(): Promise<void>;
}

async function montar(entradas: Record<string, string>, usuario: object = {}, formulario: object = { origenNuevo: 'sinUsar' }) {
  const crear = vi.fn((_: CrearPublicacionRequest) => of({ id: 'p1' }));
  const avisos = { exito: vi.fn(), error: vi.fn(), info: vi.fn() };
  TestBed.configureTestingModule({
    imports: [Publicar],
    providers: [
      provideRouter([]),
      { provide: CatalogoApi, useValue: { categorias$: of([{ id: 1, nombre: 'Libros' }]), objetosTipicos$: of([]), crear } },
      { provide: FundacionesApi, useValue: { listado$: of([]) } },
      { provide: EmpresasApi, useValue: { campanasActivas: () => of([]) } },
      { provide: AvisosService, useValue: avisos },
      { provide: SubidasService, useValue: {} },
      { provide: ConfigService, useValue: { maxImagenes: signal(5), tamanoMaximo: signal(5 * 1024 * 1024) } },
      { provide: SesionService, useValue: { usuario: signal({ id: 'u1', municipioCodigo: '11001', localidad: 'Bosa', ...usuario }) } },
    ],
  });
  localStorage.clear();
  const fixture = TestBed.createComponent(Publicar);
  for (const [k, v] of Object.entries(entradas)) fixture.componentRef.setInput(k, v);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  const c = fixture.componentInstance as unknown as Interno;
  c.form.patchValue({ condicion: 'Nuevo', descripcion: 'Veinte cuadernos sin usar' });
  fixture.detectChanges(); // el origen se pide al elegir "Nuevo"
  c.form.patchValue(formulario);
  return { fixture, c, crear, avisos, el: fixture.nativeElement as HTMLElement };
}

describe('Origen de lo nuevo', () => {
  const entradas = { modo: 'Trueke', titulo: 'Medias nuevas', categoria: '1' };

  it('una persona que dice que lo tenía sin usar no lo publica como mercancía', async () => {
    const { c, crear } = await montar(entradas, {}, { origenNuevo: 'sinUsar' });
    await c.publicar();
    expect(crear.mock.calls[0]![0].esMercanciaNueva).toBe(false);
  });

  it('mercancía nueva para vender se envía como mercancía', async () => {
    const { c, crear } = await montar(entradas, {}, { origenNuevo: 'mercancia' });
    await c.publicar();
    expect(crear.mock.calls[0]![0].esMercanciaNueva).toBe(true);
  });

  it('un negocio con el plan vigente publica lo nuevo como mercancía sin elegir', async () => {
    const vence = new Date(Date.now() + 86_400_000).toISOString();
    const { c, crear } = await montar(entradas, { tipoCuenta: 'Empresa', planVigenteHasta: vence }, {});
    await c.publicar();
    expect(crear.mock.calls[0]![0].esMercanciaNueva).toBe(true);
  });

  it('lo usado nunca se envía como mercancía', async () => {
    const { c, crear } = await montar(entradas, {}, { condicion: 'Usado', origenNuevo: 'mercancia' });
    await c.publicar();
    expect(crear.mock.calls[0]![0].esMercanciaNueva).toBe(false);
  });
});

describe('Higiene solo nueva', () => {
  const entradas = { modo: 'Trueke', titulo: 'Medias de lana', categoria: '1' };
  const esperar = () => new Promise((r) => setTimeout(r, 400)); // el título se observa con un pequeño retraso

  it('avisa y no envía ropa interior, medias o trajes de baño que no son nuevos', async () => {
    const { fixture, c, crear, el } = await montar(entradas, {}, { condicion: 'Usado', origenNuevo: null });
    c.pasoMaximo.set(1);
    c.paso.set(1); // el estado del producto se elige en el paso 1
    await esperar();
    fixture.detectChanges();
    expect(el.querySelector('[data-aviso-higiene]')?.textContent).toContain('solo se publican como «Nuevo»');

    await c.publicar();
    expect(crear).not.toHaveBeenCalled();
  });

  it('con estado Nuevo no avisa y se envía', async () => {
    const { fixture, c, crear, el } = await montar(entradas, {}, { origenNuevo: 'mercancia' });
    c.pasoMaximo.set(1);
    c.paso.set(1);
    await esperar();
    fixture.detectChanges();
    expect(el.querySelector('[data-aviso-higiene]')).toBeNull();

    await c.publicar();
    expect(crear).toHaveBeenCalledTimes(1);
  });
});

describe('Publicar desde «Tengo esto»', () => {
  const desdeFundacion = { modo: 'Donacion', titulo: 'Cuadernos cuadriculados', categoria: '1', necesidad: NECESIDAD };

  it('avisa que la fundación se enterará y envía la necesidad al crear la donación', async () => {
    const { fixture, c, crear, avisos, el } = await montar(desdeFundacion);
    c.pasoMaximo.set(4);
    c.paso.set(4);
    fixture.detectChanges();
    expect(el.querySelector('[data-aviso-fundacion]')?.textContent).toContain('Le avisaremos a la fundación');

    await c.publicar();
    const cuerpo = crear.mock.calls[0]![0];
    expect(cuerpo.modo).toBe('Donacion');
    expect(cuerpo.titulo).toBe('Cuadernos cuadriculados');
    expect(cuerpo.paraNecesidadId).toBe(NECESIDAD);
    expect(avisos.exito).toHaveBeenCalledWith('¡Tu publicación ya está visible!', 'Le avisamos a la fundación para que pueda pedírtela.');
  });

  it('si la persona cambia a otro modo, no se envía la necesidad', async () => {
    const { c, crear } = await montar(desdeFundacion);
    c.form.patchValue({ modo: 'Trueke' });
    await c.publicar();
    expect(crear.mock.calls[0]![0].paraNecesidadId).toBeUndefined();
  });

  it('ignora una necesidad que no es un identificador válido', async () => {
    const { c, crear } = await montar({ ...desdeFundacion, necesidad: 'no-es-un-guid' });
    await c.publicar();
    expect(crear.mock.calls[0]![0].paraNecesidadId).toBeUndefined();
  });
});

describe('Unidades de una venta nueva', () => {
  const entradas = { modo: 'Compra', titulo: 'Camisetas de algodón', categoria: '1' };
  const venta = { modo: 'Compra', origenNuevo: 'mercancia', precioReferenciaCop: 10_000 };
  const unidades = (el: HTMLElement) => el.querySelector('[data-bloque-unidades]');
  const mostrarDetalles = (fixture: { detectChanges(): void }, c: Interno) => {
    c.pasoMaximo.set(1);
    c.paso.set(1);
    fixture.detectChanges();
  };

  it('en una venta de mercancía nueva la opción es visible, junto al precio, y «Solo una» viene marcada', async () => {
    const { fixture, c, el } = await montar(entradas, {}, venta);
    fixture.detectChanges();
    mostrarDetalles(fixture, c);
    expect(unidades(el)?.textContent).toContain('¿Cuántas unidades vas a vender?');
    expect(unidades(el)?.textContent).toContain('Solo una');
    expect(unidades(el)?.textContent).toContain('Tengo varias');
    const marcada = el.querySelector<HTMLInputElement>('input[formcontrolname="variasUnidades"]:checked');
    expect(marcada?.closest('label')?.textContent).toContain('Solo una');
    expect(el.querySelector('label[for="precio"]')?.textContent).toContain('Precio de venta');
    expect(el.querySelector('#unidades')).toBeNull(); // el campo de cantidad solo aparece al elegir «varias»
  });

  it('una sola unidad no manda unidades', async () => {
    const { c, crear } = await montar(entradas, {}, venta);
    await c.publicar();
    expect(crear.mock.calls[0]![0].unidades).toBeUndefined();
  });

  it('con «varias» pide la cantidad, el precio pasa a ser por unidad y se envían las unidades', async () => {
    const { fixture, c, crear, el } = await montar(entradas, {}, { ...venta, variasUnidades: true, unidades: 20 });
    fixture.detectChanges();
    mostrarDetalles(fixture, c);
    expect(el.querySelector('#unidades')).toBeTruthy();
    expect(el.querySelector('label[for="precio"]')?.textContent).toContain('Precio por unidad');
    await c.publicar();
    expect(crear.mock.calls[0]![0].unidades).toBe(20);
    expect(crear.mock.calls[0]![0].precioReferenciaCop).toBe(10_000);
  });

  it('con «varias» y sin cantidad no se publica', async () => {
    const { fixture, c, crear } = await montar(entradas, {}, { ...venta, variasUnidades: true, unidades: null });
    fixture.detectChanges();
    await c.publicar();
    expect(crear).not.toHaveBeenCalled();
  });

  it('un negocio con el plan vigente también elige cuántas unidades vende', async () => {
    const vence = new Date(Date.now() + 86_400_000).toISOString();
    const { fixture, c, el } = await montar(entradas, { tipoCuenta: 'Empresa', planVigenteHasta: vence }, { modo: 'Compra', precioReferenciaCop: 10_000 });
    fixture.detectChanges();
    mostrarDetalles(fixture, c);
    expect(unidades(el)).toBeTruthy();
  });

  it('en lo usado, en un trueke o en algo que ya tenía sin usar no hay unidades', async () => {
    for (const formulario of [
      { ...venta, condicion: 'Usado', origenNuevo: null },
      { ...venta, modo: 'Trueke' },
      { ...venta, origenNuevo: 'sinUsar' },
    ]) {
      TestBed.resetTestingModule();
      const { fixture, c, el, crear } = await montar(entradas, {}, formulario);
      fixture.detectChanges();
      mostrarDetalles(fixture, c);
      expect(unidades(el)).toBeNull();
      await c.publicar();
      expect(crear.mock.calls[0]?.[0].unidades).toBeUndefined();
    }
  });

  it('la revisión final repite lo elegido', async () => {
    const { fixture, c, el } = await montar(entradas, {}, { ...venta, variasUnidades: true, unidades: 20 });
    fixture.detectChanges();
    c.pasoMaximo.set(4);
    c.paso.set(4);
    fixture.detectChanges();
    expect(el.querySelector('[data-resumen-unidades]')?.textContent).toContain('20 unidades');
    expect(el.textContent).toContain('Precio por unidad');
  });
});

describe('Eco-Puntos que promete la revisión final', () => {
  const entradas = { modo: 'Compra', titulo: 'Camisetas de algodón', categoria: '1' };
  async function revision(formulario: object) {
    const { fixture, c, el } = await montar(entradas, {}, { precioReferenciaCop: 10_000, ...formulario });
    fixture.detectChanges();
    c.pasoMaximo.set(4);
    c.paso.set(4);
    fixture.detectChanges();
    return (el.querySelector('[data-puntos]')?.textContent ?? '').replace(/\s+/g, ' ');
  }

  it('una venta de mercancía nueva promete 1 Eco-Punto, con las unidades que lleve', async () => {
    const texto = await revision({ modo: 'Compra', origenNuevo: 'mercancia' });
    expect(texto).toContain('Cuando completes esta venta');
    expect(texto).toContain('+1 Eco-Puntos');
    expect(texto).toContain('sin importar cuántas unidades lleve');
    TestBed.resetTestingModule();
    expect(await revision({ modo: 'Compra', origenNuevo: 'mercancia', variasUnidades: true, unidades: 20 })).toContain('+1 Eco-Puntos');
  });

  it('una compra de segunda mano promete 5 y un trueke con mercancía nueva, 10', async () => {
    expect(await revision({ modo: 'Compra', condicion: 'Usado', origenNuevo: null })).toContain('+5 Eco-Puntos');
    TestBed.resetTestingModule();
    const trueke = await revision({ modo: 'Trueke', origenNuevo: 'mercancia' });
    expect(trueke).toContain('Cuando completes este trueke');
    expect(trueke).toContain('+10 Eco-Puntos');
    expect(trueke).not.toContain('sin importar cuántas unidades');
  });
});
