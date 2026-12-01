import { ChangeDetectionStrategy, Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import type { ConfigurarExistenciasRequest, PublicacionDto } from '../../api/tipos';
import { CatalogoApi } from '../../core/api/catalogo.api';
import { AvisosService } from '../../core/avisos.service';
import { mensajeDe } from '../../core/http/problema';
import { conExistencias, MAX_UNIDADES, textoUnidades } from '../existencias';
import { CopPipe } from '../pipes';
import { Icono } from './icono';
import { Modal } from './modal';

/**
 * Unidades y precio por unidad de una venta de mercancía nueva (solo su dueño). Sirve para activar las unidades de un objeto
 * único, y para reponer o corregir las libres y cambiar el precio de una publicación que ya las tiene.
 */
@Component({
  selector: 'app-existencias-modal',
  imports: [FormsModule, Modal, Icono, CopPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal [(abierto)]="abierto" [titulo]="activando() ? 'Vender varias unidades' : 'Unidades y precio'" [subtitulo]="publicacion().titulo ?? ''">
      <form id="form-existencias" (ngSubmit)="guardar()" class="space-y-4">
        @if (activando()) {
          <p class="rounded-2xl bg-superficie-2 p-3 text-sm">
            Tu publicación seguirá a la venta mientras te queden unidades y mostrará cuántas has vendido.
            El precio de hoy ({{ publicacion().precioReferenciaCop | cop }}) pasa a ser <strong>por unidad</strong>.
          </p>
        } @else {
          <dl class="grid grid-cols-3 gap-3 text-center">
            <div class="rounded-xl bg-superficie-2 p-3">
              <dd class="font-display text-2xl font-extrabold tabular-nums">{{ publicacion().unidadesDisponibles ?? 0 }}</dd>
              <dt class="text-xs text-tenue">Disponibles</dt>
            </div>
            <div class="rounded-xl bg-superficie-2 p-3">
              <dd class="font-display text-2xl font-extrabold tabular-nums">{{ publicacion().unidadesApartadas ?? 0 }}</dd>
              <dt class="text-xs text-tenue">Apartadas</dt>
            </div>
            <div class="rounded-xl bg-superficie-2 p-3">
              <dd class="font-display text-2xl font-extrabold tabular-nums">{{ publicacion().unidadesVendidas ?? 0 }}</dd>
              <dt class="text-xs text-tenue">Vendidas</dt>
            </div>
          </dl>
          <p class="text-xs text-tenue">
            Apartadas: de ventas que ya aceptaste y todavía no entregas. Vendidas: entregas que confirmaron las dos partes.
          </p>
        }

        <div class="campo">
          <label for="unidades-existencias" class="etiqueta">{{ activando() ? '¿Cuántas unidades tienes?' : 'Unidades disponibles ahora' }}</label>
          <input id="unidades-existencias" name="unidades" type="number" inputmode="numeric" [min]="activando() ? 1 : 0" [max]="maximo" step="1" required class="entrada"
            [ngModel]="unidades()" (ngModelChange)="unidades.set($event)" aria-describedby="ayuda-unidades" />
          <p id="ayuda-unidades" class="ayuda">
            @if (activando()) {
              Cuenta solo las que vas a vender aquí.
            } @else {
              No cuenta las apartadas. Si vendiste por fuera, corrige el número. Con 0 queda agotada y sale del catálogo; vuelve cuando repongas.
            }
          </p>
        </div>

        @if (!activando()) {
          <div class="campo">
            <label for="precio-existencias" class="etiqueta">Precio por unidad</label>
            <div class="relative">
              <span class="pointer-events-none absolute inset-y-0 left-3 grid place-items-center text-tenue" aria-hidden="true">$</span>
              <input id="precio-existencias" name="precio" type="number" inputmode="numeric" min="1" step="1" required class="entrada pl-7"
                [ngModel]="precio()" (ngModelChange)="precio.set($event)" aria-describedby="ayuda-precio-existencias" />
            </div>
            <p id="ayuda-precio-existencias" class="ayuda">
              Solo aplica a las solicitudes que lleguen después: las que ya existen conservan su precio.
              Para dar una rebaja a una venta concreta, usa «Cambiar precio para esta venta» en Solicitudes.
            </p>
          </div>
        }

        @if (error()) {
          <p class="error-campo" role="alert">{{ error() }}</p>
        }
      </form>
      <div pie class="flex justify-end gap-2 border-t border-borde p-4">
        <button type="button" class="btn btn-fantasma" (click)="abierto.set(false)">Cancelar</button>
        <button type="submit" form="form-existencias" class="btn btn-primario" [disabled]="!hayCambios() || trabajando()">
          <app-icono nombre="check" [tamano]="16" />{{ trabajando() ? 'Guardando…' : activando() ? 'Activar unidades' : 'Guardar cambios' }}
        </button>
      </div>
    </app-modal>
  `,
})
export class ExistenciasModal {
  private readonly api = inject(CatalogoApi);
  private readonly avisos = inject(AvisosService);

  readonly publicacion = input.required<PublicacionDto>();
  readonly abierto = model(false);
  /** La publicación ya con los cambios guardados. */
  readonly guardado = output<PublicacionDto>();

  protected readonly maximo = MAX_UNIDADES;
  protected readonly unidades = signal<number | null>(null);
  protected readonly precio = signal<number | null>(null);
  protected readonly trabajando = signal(false);
  protected readonly error = signal<string | null>(null);
  /** Todavía es un objeto único: el diálogo activa las unidades en vez de corregirlas. */
  protected readonly activando = computed(() => !conExistencias(this.publicacion()));

  /** Hay algo distinto de lo que ya tiene la publicación y es válido. */
  protected readonly hayCambios = computed(() => {
    const p = this.publicacion();
    const u = this.unidades();
    const unidadesValidas = u !== null && Number.isInteger(u) && u >= (this.activando() ? 1 : 0) && u <= MAX_UNIDADES;
    if (this.activando()) return unidadesValidas;
    const precio = this.precio();
    const precioValido = precio !== null && Number.isFinite(precio) && precio >= 1;
    return unidadesValidas && precioValido && (u !== p.unidadesDisponibles || Math.round(precio!) !== p.precioReferenciaCop);
  });

  constructor() {
    // Al abrir, parte de lo que tiene la publicación.
    effect(() => {
      if (!this.abierto()) return;
      untracked(() => {
        const p = this.publicacion();
        this.unidades.set(this.activando() ? null : (p.unidadesDisponibles ?? 0));
        this.precio.set(p.precioReferenciaCop ?? null);
        this.error.set(null);
      });
    });
  }

  protected async guardar(): Promise<void> {
    const p = this.publicacion();
    if (!p.id || !this.hayCambios()) return;
    const cuerpo: ConfigurarExistenciasRequest = { unidades: this.unidades() };
    if (!this.activando() && Math.round(this.precio()!) !== p.precioReferenciaCop) cuerpo.precioUnitarioCop = Math.round(this.precio()!);
    // Si solo cambia el precio, no se mandan las unidades (así no pisa una venta aceptada mientras tanto).
    if (!this.activando() && this.unidades() === p.unidadesDisponibles) delete cuerpo.unidades;
    this.trabajando.set(true);
    this.error.set(null);
    try {
      const nueva = await firstValueFrom(this.api.configurarExistencias(p.id, cuerpo));
      this.abierto.set(false);
      this.avisos.exito(
        this.activando() ? 'Unidades activadas' : 'Cambios guardados',
        this.activando() ? `Tu publicación vende ${textoUnidades(nueva.unidadesDisponibles)}.` : undefined,
      );
      this.guardado.emit(nueva);
    } catch (e) {
      this.error.set(mensajeDe(e));
    } finally {
      this.trabajando.set(false);
    }
  }
}
