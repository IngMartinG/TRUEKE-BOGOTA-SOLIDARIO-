import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { LegalPublicoDto } from '../../api/tipos';
import { ConfigService } from '../../core/config.service';
import Terminos from './terminos';

function montar() {
  const legal = signal({ versionTerminos: '2026-12-01', fechaVigenciaTerminos: '2026-12-01', versionPoliticaDatos: '2026-10-31', fechaVigencia: '2026-10-31' } as LegalPublicoDto);
  TestBed.configureTestingModule({ imports: [Terminos], providers: [provideRouter([]), { provide: ConfigService, useValue: { legal } }] });
  const fixture = TestBed.createComponent(Terminos);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('Términos de uso', () => {
  it('muestra la versión vigente', () => {
    const el = montar();
    expect(el.textContent).toContain('2026-12-01');
  });

  it('las anclas que usan otras pantallas llevan a la sección correcta, aunque se agreguen secciones', () => {
    const el = montar();
    const titulo = (id: string) => el.querySelector(`#${id} h2`)?.textContent ?? '';
    expect(titulo('prohibidas')).toContain('Publicaciones prohibidas'); // «lista de prohibidos» al publicar
    expect(titulo('retracto')).toContain('Retracto y reversión del pago'); // enlace de Eco-Puntos
    expect(titulo('conducta')).toContain('Conducta, moderación y debido proceso'); // «Reglas de conducta» del chat
    expect(titulo('varias-unidades')).toContain('Varias unidades de un mismo producto');
    // Las secciones sin ancla propia siguen con su número.
    expect(el.querySelector('#seccion-1 h2')?.textContent).toContain('Quién presta el servicio');
  });

  it('explica las varias unidades: precio por unidad, ajustes, contador informativo y el tope de 20', () => {
    const texto = montar().querySelector('#varias-unidades')?.textContent ?? '';
    expect(texto).toContain('el precio publicado es entonces el de cada unidad');
    expect(texto).toContain('la plataforma no verifica inventarios');
    expect(texto).toContain('solo el vendedor puede cambiar el precio de esa venta');
    expect(texto).toContain('hasta 3 ajustes por venta');
    expect(texto).toContain('las dos partes deben confirmar la entrega de nuevo');
    expect(texto).toContain('es informativo');
    expect(texto).toContain('no es una certificación');
    expect(texto).toContain('hasta 20 unidades a la venta al mismo tiempo');
    expect(texto).toContain('el pago se hace directamente entre las partes');
  });

  it('el límite de vendedor habitual dice 5 artículos o 20 unidades, y las unidades no dan puntos de más', () => {
    const el = montar();
    expect(el.querySelector('#seccion-2')?.textContent).toContain('más de 5 artículos a la venta al mismo tiempo, o más de 20 unidades en total');
    expect(el.textContent).toContain('cuenta como un solo intercambio: da los puntos de una venta, no los de cada unidad');
  });
});
