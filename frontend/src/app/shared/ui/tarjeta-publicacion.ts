import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { infoOrigen, type PublicacionDto } from '../../api/tipos';
import { FavoritosService } from '../../core/favoritos.service';
import { conExistencias, resumenExistencias } from '../existencias';
import { CopPipe, HacePipe } from '../pipes';
import { Icono } from './icono';
import { ImagenPublicacion } from './imagen-publicacion';
import { InsigniaFundacion } from './insignia-fundacion';
import { InsigniaModo } from './insignia-modo';

@Component({
  selector: 'app-tarjeta-publicacion',
  imports: [RouterLink, Icono, ImagenPublicacion, InsigniaFundacion, InsigniaModo, CopPipe, HacePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    @let p = publicacion();
    <article class="group tarjeta-interactiva relative flex h-full flex-col overflow-hidden">
      <a [routerLink]="['/publicacion', p.id]" class="absolute inset-0 z-10" [attr.aria-label]="'Ver ' + p.titulo"></a>
      <div class="@container relative aspect-[4/3]">
        <app-imagen-publicacion
          class="size-full"
          [src]="p.imagenes?.[0]"
          [miniatura]="true"
          [alt]="p.titulo ?? ''"
          [modo]="p.modo"
          [categoriaId]="p.categoria?.id"
          claseImagen="group-hover:scale-105"
        />
        <div class="insignias-tarjeta absolute right-12 flex flex-wrap items-start gap-1.5 pointer-coarse:right-14">
          <app-insignia-modo [modo]="p.modo" class="shadow-sm" />
          @if (origen().tipo === 'mercancia') {
            <span class="insignia-agua shadow-sm"><app-icono nombre="etiqueta" [tamano]="12" />Producto nuevo</span>
          }
          @if (p.aceptaTrueke) {
            <span class="insignia-trueke shadow-sm"><app-icono nombre="repeat" [tamano]="12" [grosor]="2.5" />Acepta trueke</span>
          }
          @if (p.destacada) {
            <span class="insignia-sol shadow-sm"><app-icono nombre="destello" [tamano]="12" />Destacada</span>
          }
        </div>
        @if (!p.esMia) {
          <button
            type="button"
            class="absolute top-2.5 right-2.5 z-20 grid size-9 place-items-center pointer-coarse:size-11 rounded-full bg-white/90 shadow-md backdrop-blur transition hover:scale-110 dark:bg-bosque-950/80"
            [class]="favorita() ? 'text-tierra-600 dark:text-tierra-500' : 'text-tenue'"
            [attr.aria-pressed]="favorita()"
            [attr.aria-label]="favorita() ? 'Quitar de favoritos' : 'Guardar en favoritos'"
            (click)="favoritos.alternar(p.id!, favorita())"
          >
            <app-icono nombre="heart" [tamano]="18" [relleno]="favorita()" />
          </button>
        }
        @if (p.estado && p.estado !== 'Disponible') {
          <span class="absolute right-3 bottom-3 insignia bg-bosque-950/80 text-white backdrop-blur">
            {{ p.estado === 'EnNegociacion' ? 'Reservada' : p.estado === 'Intercambiada' ? 'Intercambiada' : p.estado === 'Agotada' ? 'Agotado' : 'No disponible' }}
          </span>
        } @else if ((p.interesados ?? 0) > 0) {
          <span class="absolute right-3 bottom-3 insignia bg-bosque-950/80 text-white backdrop-blur">
            <app-icono nombre="usuarios" [tamano]="12" />{{ p.interesados }} {{ p.interesados === 1 ? 'interesada' : 'interesadas' }}
          </span>
        }
      </div>
      <div class="flex flex-1 flex-col gap-2 p-4">
        <p class="flex items-center justify-between gap-2 text-xs font-medium text-tenue">
          <span class="truncate">{{ p.categoria?.nombre }}</span>
          @if (origen().tipo !== 'mercancia') {
            <!-- La mercancía nueva ya lleva su insignia sobre la foto: no se repite aquí -->
            <span class="shrink-0 rounded-full bg-superficie-2 px-2 py-0.5 text-xs font-semibold">{{ origen().etiqueta }}</span>
          }
        </p>
        <h3 class="line-clamp-2 font-display text-base leading-snug font-bold group-hover:text-bosque-700 dark:group-hover:text-bosque-300">
          {{ p.titulo }}
        </h3>
        @if (p.propietario?.nombreFundacion; as fundacion) {
          <p class="-mt-1 flex min-w-0 items-center gap-1 text-xs font-semibold text-tierra-700 dark:text-tierra-400">
            <app-insignia-fundacion [compacta]="true" /><span class="truncate">{{ fundacion }}</span>
          </p>
        } @else if (p.propietario?.nombreComercial; as tienda) {
          <p class="-mt-1 flex min-w-0 items-center gap-1 text-xs font-semibold text-tenue">
            <app-icono nombre="edificio" [tamano]="12" class="shrink-0" /><span class="truncate">{{ tienda }}</span>
            @if (p.propietario.negocioVerificado) {
              <app-icono nombre="verificado" [tamano]="12" class="shrink-0 text-bosque-700 dark:text-bosque-300" />
              <span class="sr-only">Negocio verificado</span>
            }
          </p>
        } @else if (p.propietario?.verificado) {
          <p class="-mt-1 flex items-center gap-1 text-xs font-semibold text-agua-700 dark:text-agua-100">
            <app-icono nombre="verificado" [tamano]="12" />Identidad verificada
          </p>
        }
        <!-- El precio va en su propia línea: en celular, con dos tarjetas por fila, la fecha al lado lo dejaba sin espacio -->
        <div class="mt-auto pt-2">
          @if (p.modo === 'Compra' && p.precioReferenciaCop) {
            <p class="font-display text-lg font-extrabold whitespace-nowrap text-cielo-700 dark:text-cielo-100">
              {{ p.precioReferenciaCop | cop }}@if (conStock()) {<span class="ml-1 text-xs font-semibold text-tenue">por unidad</span>}
            </p>
            @if (resumen()) {
              <p class="text-xs font-semibold text-bosque-700 dark:text-bosque-300" data-existencias>{{ resumen() }}</p>
            }
          } @else if (p.modo === 'Donacion') {
            <p class="font-display text-lg font-extrabold text-tierra-600 dark:text-tierra-500">Gratis</p>
          } @else {
            <p class="font-display text-sm font-bold text-bosque-700 dark:text-bosque-300">
              <span class="whitespace-nowrap">Para trueke</span>@if (p.precioReferenciaCop) {<span class="font-medium whitespace-nowrap text-tenue"> · ref. {{ p.precioReferenciaCop | cop }}</span>}
            </p>
          }
          <!-- Si la ubicación y la fecha no caben en una línea, la fecha baja a la siguiente -->
          <div class="mt-0.5 flex flex-wrap items-center justify-between gap-x-2 gap-y-0.5 text-xs text-tenue">
            <p class="flex min-w-0 items-center gap-1">
              <app-icono nombre="pin" [tamano]="12" class="shrink-0" />
              <span class="truncate">{{ p.localidad }}@if (ciudad()) { · {{ ciudad() }}}@if (distanciaKm() !== null) { · {{ distanciaKm()! < 1 ? '< 1' : distanciaKm()!.toFixed(1) }} km}</span>
            </p>
            <span class="shrink-0">{{ p.fechaPublicacion | hace }}</span>
          </div>
        </div>
      </div>
    </article>
  `,
})
export class TarjetaPublicacion {
  readonly publicacion = input.required<PublicacionDto>();
  readonly distanciaKm = input<number | null>(null);
  protected readonly favoritos = inject(FavoritosService);
  protected readonly favorita = computed(() =>
    this.favoritos.esFavorita(this.publicacion().id, this.publicacion().esFavorita),
  );
  protected readonly origen = computed(() => infoOrigen(this.publicacion()));
  protected readonly conStock = computed(() => conExistencias(this.publicacion()));
  /** "Quedan 15 · 5 vendidas" (vacío si es un objeto único). */
  protected readonly resumen = computed(() => resumenExistencias(this.publicacion()));
  /** "Medellín, Antioquia" → "Medellín"; "Bogotá, D.C." → "Bogotá". */
  protected readonly ciudad = computed(() => (this.publicacion().municipio ?? '').split(',')[0]?.trim() ?? '');
}

@Component({
  selector: 'app-tarjeta-esqueleto',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block', 'aria-hidden': 'true' },
  template: `
    <div class="tarjeta overflow-hidden">
      <div class="esqueleto aspect-[4/3] rounded-none"></div>
      <div class="space-y-3 p-4">
        <div class="esqueleto h-3 w-1/3"></div>
        <div class="esqueleto h-4 w-4/5"></div>
        <div class="esqueleto h-4 w-1/2"></div>
      </div>
    </div>
  `,
})
export class TarjetaEsqueleto {}
