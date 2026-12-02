import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import type { PoliticaEcoPuntosDto } from '../../api/tipos';
import { CuentaApi } from '../../core/api/cuenta.api';
import { SesionService } from '../../core/sesion.service';
import ComoFunciona from './como-funciona';

function montar(politica: Partial<PoliticaEcoPuntosDto>) {
  TestBed.configureTestingModule({
    imports: [ComoFunciona],
    providers: [
      provideRouter([]),
      { provide: CuentaApi, useValue: { politica$: of(politica) } },
      { provide: SesionService, useValue: { autenticado: () => false } },
    ],
  });
  const fixture = TestBed.createComponent(ComoFunciona);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('Cómo funciona: Eco-Puntos de cada modo', () => {
  it('aclara que un producto nuevo da menos que una compra de segunda mano, solo en Compra y venta', () => {
    const el = montar({ puntosVentaMercanciaNueva: 1 });
    const notas = [...el.querySelectorAll('[data-puntos-nuevo]')];
    expect(notas).toHaveLength(1);
    expect(notas[0]!.textContent).toContain('Si es un producto nuevo, ganas 1');
    expect(notas[0]!.closest('.tarjeta')?.textContent).toContain('Compra y venta');
  });

  it('usa el valor vigente de la política', () => {
    expect(montar({ puntosVentaMercanciaNueva: 2 }).querySelector('[data-puntos-nuevo]')?.textContent).toContain('ganas 2');
  });
});
