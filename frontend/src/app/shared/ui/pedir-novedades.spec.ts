import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CuentaApi } from '../../core/api/cuenta.api';
import { AvisosService } from '../../core/avisos.service';
import { SesionService } from '../../core/sesion.service';
import { CLAVE_NOVEDADES_APLAZADA, DIAS_APLAZAR_NOVEDADES, PedirNovedades } from './pedir-novedades';

describe('PedirNovedades', () => {
  beforeEach(() => localStorage.removeItem(CLAVE_NOVEDADES_APLAZADA));

  async function crear(opts: { pendiente?: boolean; autenticado?: boolean; verificado?: boolean; legal?: boolean; falla?: boolean } = {}) {
    const { pendiente = true, autenticado = true, verificado = true, legal = false, falla = false } = opts;
    const usuario = signal<{ novedadesPendiente: boolean } | null>(autenticado ? { novedadesPendiente: pendiente } : null);
    const api = {
      responderNovedades: vi.fn().mockReturnValue(falla ? throwError(() => new Error('red')) : of({ novedadesPendiente: false })),
    };
    const sesion = {
      autenticado: signal(autenticado),
      usuario,
      correoVerificado: signal(verificado),
      mayoriaEdadConfirmada: signal(true),
      legalPendiente: signal(legal),
      actualizarUsuario: vi.fn((u: { novedadesPendiente: boolean }) => usuario.set(u)),
    };
    const avisos = { exito: vi.fn(), error: vi.fn() };
    TestBed.configureTestingModule({
      imports: [PedirNovedades],
      providers: [provideRouter([]), { provide: CuentaApi, useValue: api }, { provide: SesionService, useValue: sesion }, { provide: AvisosService, useValue: avisos }],
    });
    const f = TestBed.createComponent(PedirNovedades);
    f.detectChanges();
    await f.whenStable();
    return { f, el: f.nativeElement as HTMLElement, api, sesion, avisos };
  }

  const boton = (el: HTMLElement, texto: string) => [...el.querySelectorAll('button')].find((b) => b.textContent?.includes(texto))!;
  const refrescar = async (f: { detectChanges(): void; whenStable(): Promise<unknown> }) => {
    await f.whenStable();
    f.detectChanges();
  };

  it('sale a quien aún no decide, con las tres opciones', async () => {
    const { el } = await crear();
    expect(el.textContent).toContain('¿Quieres recibir novedades de Trueke?');
    expect(el.textContent).toContain('recordatorio amable');
    expect(el.querySelectorAll('button').length).toBe(3);
  });

  it('no sale sin sesión, sin pendiente, sin correo verificado o con lo legal pendiente', async () => {
    for (const opts of [{ autenticado: false }, { pendiente: false }, { verificado: false }, { legal: true }]) {
      TestBed.resetTestingModule();
      expect((await crear(opts)).el.textContent?.trim()).toBe('');
    }
  });

  it('«Sí, quiero recibirlas» guarda el consentimiento y quita la franja', async () => {
    const { f, el, api, sesion, avisos } = await crear();
    boton(el, 'Sí, quiero recibirlas').click();
    await refrescar(f);
    expect(api.responderNovedades).toHaveBeenCalledWith(true);
    expect(sesion.actualizarUsuario).toHaveBeenCalled();
    expect(avisos.exito).toHaveBeenCalled();
    expect(el.textContent?.trim()).toBe('');
  });

  it('«No, gracias» responde que no y quita la franja', async () => {
    const { f, el, api } = await crear();
    boton(el, 'No, gracias').click();
    await refrescar(f);
    expect(api.responderNovedades).toHaveBeenCalledWith(false);
    expect(el.textContent?.trim()).toBe('');
  });

  it('si falla el guardado avisa y la franja sigue para reintentar', async () => {
    const { f, el, avisos } = await crear({ falla: true });
    boton(el, 'No, gracias').click();
    await refrescar(f);
    expect(avisos.error).toHaveBeenCalled();
    expect(el.textContent).toContain('¿Quieres recibir novedades de Trueke?');
    expect(boton(el, 'No, gracias').disabled).toBe(false);
  });

  it('«Más tarde» la oculta sin llamar a la API y se recuerda en el dispositivo', async () => {
    const { f, el, api } = await crear();
    boton(el, 'Más tarde').click();
    await refrescar(f);
    expect(api.responderNovedades).not.toHaveBeenCalled();
    expect(el.textContent?.trim()).toBe('');
    expect(localStorage.getItem(CLAVE_NOVEDADES_APLAZADA)).not.toBeNull();

    // Antes de los 7 días no vuelve; pasados los 7 días, sí
    TestBed.resetTestingModule();
    expect((await crear()).el.textContent?.trim()).toBe('');
    localStorage.setItem(CLAVE_NOVEDADES_APLAZADA, String(Date.now() - (DIAS_APLAZAR_NOVEDADES + 1) * 86_400_000));
    TestBed.resetTestingModule();
    expect((await crear()).el.textContent).toContain('¿Quieres recibir novedades de Trueke?');
  });
});
