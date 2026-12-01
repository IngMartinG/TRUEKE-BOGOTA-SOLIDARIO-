import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import type { ConfigurarExistenciasRequest, PublicacionDto } from '../../api/tipos';
import { CatalogoApi } from '../../core/api/catalogo.api';
import { AvisosService } from '../../core/avisos.service';
import { ExistenciasModal } from './existencias-modal';

/** Lo que la prueba toca del componente (miembros protegidos). */
interface Interno {
  unidades: { set(v: number | null): void };
  precio: { set(v: number | null): void };
  hayCambios(): boolean;
  activando(): boolean;
  guardar(): Promise<void>;
}

function montar(p: Partial<PublicacionDto>) {
  const original = { id: 'p1', titulo: 'Camisetas', precioReferenciaCop: 10_000, ...p } as PublicacionDto;
  const configurar = vi.fn((_: string, r: ConfigurarExistenciasRequest) => of({ ...original, unidadesDisponibles: r.unidades ?? original.unidadesDisponibles } as PublicacionDto));
  const avisos = { exito: vi.fn(), error: vi.fn() };
  TestBed.configureTestingModule({
    imports: [ExistenciasModal],
    providers: [{ provide: CatalogoApi, useValue: { configurarExistencias: configurar } }, { provide: AvisosService, useValue: avisos }],
  });
  const fixture = TestBed.createComponent(ExistenciasModal);
  fixture.componentRef.setInput('publicacion', original);
  fixture.detectChanges();
  const guardado = vi.fn();
  fixture.componentInstance.guardado.subscribe(guardado);
  return { c: fixture.componentInstance as unknown as Interno, configurar, avisos, guardado };
}

describe('ExistenciasModal', () => {
  it('en un objeto único activa las unidades: pide al menos una y manda solo las unidades', async () => {
    const { c, configurar, guardado } = montar({});
    expect(c.activando()).toBe(true);
    expect(c.hayCambios()).toBe(false); // sin número no hay nada que guardar
    c.unidades.set(0);
    expect(c.hayCambios()).toBe(false);
    c.unidades.set(20);
    expect(c.hayCambios()).toBe(true);

    await c.guardar();
    expect(configurar).toHaveBeenCalledWith('p1', { unidades: 20 });
    expect(guardado).toHaveBeenCalledOnce();
  });

  it('con unidades permite 0 (agotar) y solo guarda lo que cambió', async () => {
    const { c, configurar } = montar({ unidadesDisponibles: 5, unidadesVendidas: 2 });
    c.unidades.set(5);
    c.precio.set(10_000);
    expect(c.hayCambios()).toBe(false); // nada cambió

    c.unidades.set(0);
    expect(c.hayCambios()).toBe(true);
    await c.guardar();
    expect(configurar).toHaveBeenLastCalledWith('p1', { unidades: 0 }); // el precio igual no se manda
  });

  it('si solo cambia el precio no manda las unidades (para no pisar una venta aceptada mientras tanto)', async () => {
    const { c, configurar } = montar({ unidadesDisponibles: 5 });
    c.unidades.set(5);
    c.precio.set(12_000);
    await c.guardar();
    expect(configurar).toHaveBeenCalledWith('p1', { precioUnitarioCop: 12_000 });
  });

  it('rechaza unidades o precios que no valen antes de enviar', () => {
    const { c } = montar({ unidadesDisponibles: 5 });
    c.unidades.set(10_000); // pasa del máximo
    c.precio.set(10_000);
    expect(c.hayCambios()).toBe(false);
    c.unidades.set(2.5);
    expect(c.hayCambios()).toBe(false);
    c.unidades.set(3);
    c.precio.set(0);
    expect(c.hayCambios()).toBe(false);
    c.precio.set(9_000);
    expect(c.hayCambios()).toBe(true);
  });
});
