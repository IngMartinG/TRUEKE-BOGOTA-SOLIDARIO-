import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { catchError, debounceTime, firstValueFrom, of } from 'rxjs';
import {
  CENTRO_LOCALIDAD,
  CODIGO_BOGOTA,
  CONDICIONES,
  iconoCategoria,
  infoCondicion,
  INFO_MODO,
  LOCALIDADES,
  PUNTOS_VENTA_MERCANCIA_NUEVA,
  MATERIALES,
  MODOS,
  nombreMaterial,
  type CondicionDto,
  type MaterialDto,
  type CrearPublicacionRequest,
  type ModoDto,
  type MunicipioDto,
} from '../../api/tipos';
import { CatalogoApi } from '../../core/api/catalogo.api';
import { EmpresasApi } from '../../core/api/empresas.api';
import { FundacionesApi } from '../../core/api/fundaciones.api';
import { AvisosService } from '../../core/avisos.service';
import { ConfigService } from '../../core/config.service';
import { erroresDeCampos, mensajeDe } from '../../core/http/problema';
import { SesionService } from '../../core/sesion.service';
import { SubidasService } from '../../core/subidas.service';
import { MAX_UNIDADES, textoUnidades } from '../../shared/existencias';
import { esArticuloDeHigiene, MENSAJE_HIGIENE } from '../../shared/higiene';
import { comprimirImagen, urlPublica } from '../../shared/imagenes';
import { CopPipe, HacePipe } from '../../shared/pipes';
import { aplicarErroresServidor, ErrorCampo } from '../../shared/ui/error-campo';
import { CampoAccesible } from '../../shared/ui/campo-accesible';
import { Icono } from '../../shared/ui/icono';
import { ImagenPublicacion } from '../../shared/ui/imagen-publicacion';
import { InsigniaModo } from '../../shared/ui/insignia-modo';
import { Mapa } from '../../shared/ui/mapa';
import { SelectorMunicipio } from '../../shared/ui/selector-municipio';
import { Volver } from '../../shared/ui/volver';
import { desplazamiento } from '../../shared/movimiento';
import { textoSeguro } from '../../shared/validadores';

/** Lo que se guarda del formulario de publicar para retomarlo después (en este navegador). */
interface Borrador {
  v: 1;
  fecha: string;
  valores: Partial<Record<string, unknown>> & { titulo?: string; descripcion?: string; municipioCodigo?: string };
  fotos: string[];
  ubicacion: [number, number] | null;
  pasoMaximo: number;
}

interface Foto {
  clave: string;
  vista: string;
  url?: string;
  progreso: number;
  error?: string;
  local?: boolean;
}

const PASOS = ['Modo', 'Detalles', 'Fotos', 'Ubicación', 'Revisar'] as const;
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
/** Minúsculas y sin tildes, para comparar el título con lo que piden las fundaciones. */
const sinTildes = (t: string) => t.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();

@Component({
  imports: [Volver, ReactiveFormsModule, RouterLink, Icono, ErrorCampo, CampoAccesible, Mapa, InsigniaModo, ImagenPublicacion, CopPipe, HacePipe, SelectorMunicipio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="contenedor max-w-3xl py-6 sm:py-10">
      <div class="mb-3 flex items-center justify-between gap-4">
        <app-volver [respaldo]="id() ? '/publicacion/' + id() : '/mis-publicaciones'" />
        <a [routerLink]="id() ? ['/publicacion', id()] : '/mis-publicaciones'" class="btn btn-fantasma btn-sm">Cancelar</a>
      </div>
      <h1 class="text-3xl font-extrabold">{{ id() ? 'Editar publicación' : 'Publica algo' }}</h1>
      <p class="mt-1 text-tenue">{{ id() ? 'Actualiza la información de tu publicación.' : 'En cinco pasos sencillos tu objeto estará visible para personas de todo el país.' }}</p>

      <!-- Indicador de pasos -->
      <ol class="mt-8 grid grid-cols-5 gap-2" aria-label="Pasos">
        @for (nombre of pasos; track nombre; let i = $index) {
          <li>
            <button type="button" class="group w-full text-left" [disabled]="i > pasoMaximo()" (click)="irA(i)" [attr.aria-label]="'Paso ' + (i + 1) + ': ' + nombre" [attr.aria-current]="i === paso() ? 'step' : null">
              <span class="block h-1.5 rounded-full transition-all" [class]="i <= paso() ? 'bg-bosque-500' : 'bg-borde'"></span>
              <span class="mt-2 hidden text-xs font-semibold sm:block" [class]="i === paso() ? 'text-tinta' : 'text-tenue'">{{ i + 1 }}. {{ nombre }}</span>
            </button>
          </li>
        }
      </ol>
      <p class="mt-2 text-sm font-semibold sm:hidden">Paso {{ paso() + 1 }} de {{ pasos.length }}: {{ pasos[paso()] }}</p>

      @if (borradorPendiente(); as b) {
        <div class="mt-6 flex flex-col gap-3 rounded-2xl border border-bosque-200 bg-bosque-50 p-4 sm:flex-row sm:items-center sm:justify-between dark:border-bosque-800 dark:bg-bosque-950/50" role="status">
          <p class="text-sm">
            <strong>Tienes un borrador sin publicar</strong>{{ b.valores.titulo ? ': «' + b.valores.titulo + '»' : '' }}, guardado {{ b.fecha | hace }}.
          </p>
          <div class="flex shrink-0 gap-2">
            <button type="button" class="btn btn-fantasma btn-sm" (click)="descartarBorrador()">Empezar de cero</button>
            <button type="button" class="btn btn-primario btn-sm" (click)="retomarBorrador(b)">Retomar</button>
          </div>
        </div>
      }

      @if (cargandoEdicion()) {
        <div class="mt-8 space-y-4"><div class="esqueleto h-40"></div><div class="esqueleto h-12"></div></div>
      } @else {
        <form #formulario [formGroup]="form" (ngSubmit)="publicar()" class="mt-8" novalidate>
          @switch (paso()) {
            <!-- ========== 1. MODO ========== -->
            @case (0) {
              <fieldset class="animate-aparecer">
                <legend class="text-xl font-bold" data-titulo-paso>¿Qué quieres hacer con tu objeto?</legend>
                <div class="mt-5 grid gap-3">
                  @for (m of modos; track m) {
                    <label class="group flex cursor-pointer items-center gap-4 rounded-tarjeta border-2 bg-superficie p-5 transition"
                      [class]="modoActual() === m ? bordeModo[m] : 'border-borde hover:border-bosque-200'">
                      <input type="radio" class="sr-only" formControlName="modo" [value]="m" />
                      <span class="grid size-14 shrink-0 place-items-center rounded-2xl text-white shadow-lg transition group-hover:scale-105" [class]="solidoModo[m]">
                        <app-icono [nombre]="info[m].icono" [tamano]="26" />
                      </span>
                      <span class="flex-1">
                        <span class="block font-display text-lg font-bold">{{ info[m].etiqueta }}</span>
                        <span class="block text-sm text-tenue">{{ info[m].descripcion }}</span>
                      </span>
                      <span class="grid size-6 shrink-0 place-items-center rounded-full border-2 transition"
                        [class]="modoActual() === m ? 'border-bosque-600 bg-bosque-600 text-white' : 'border-borde'">
                        @if (modoActual() === m) {
                          <app-icono nombre="check" [tamano]="14" [grosor]="3" />
                        }
                      </span>
                    </label>
                  }
                </div>
                @if (modoActual() === 'Compra') {
                  <label class="mt-4 flex cursor-pointer items-start gap-3 rounded-2xl border-2 border-borde p-4 transition hover:border-bosque-200 animate-aparecer">
                    <input type="checkbox" class="casilla mt-0.5" formControlName="aceptaTrueke" aria-describedby="acepta-trueke-ayuda" />
                    <span>
                      <span class="block font-semibold">También acepto trueke</span>
                      <span id="acepta-trueke-ayuda" class="block text-sm text-tenue">
                        Quien esté interesado podrá pagar el precio o proponerte hasta 3 objetos suyos a cambio. Tú decides qué aceptar.
                      </span>
                    </span>
                  </label>
                }
                @if (modoActual() === 'Compra' && !sesion.usuario()?.registroOferente) {
                  <p class="mt-4 flex items-start gap-2 rounded-xl bg-cielo-50 p-3 text-sm text-cielo-700 dark:bg-cielo-700/20 dark:text-cielo-100" role="status">
                    <app-icono nombre="info" [tamano]="18" class="mt-0.5 shrink-0" />
                    <span>
                      Para vender, la ley pide registrar una sola vez tu documento, tu dirección y tu teléfono. Nadie de la comunidad los ve.
                      <a routerLink="/cuenta/vendedor" [queryParams]="{ volver: '/publicar' }" class="enlace font-semibold">Hacer el registro</a>
                    </span>
                  </p>
                }
              </fieldset>
            }

            <!-- ========== 2. DETALLES ========== -->
            @case (1) {
              <div class="animate-aparecer space-y-6">
                <h2 class="sr-only" data-titulo-paso>Paso 2: detalles del objeto</h2>
                <div class="campo">
                  <label class="etiqueta" for="titulo">Título</label>
                  <input id="titulo" class="entrada text-base" formControlName="titulo" maxlength="120" placeholder="Ej: Bicicleta de ruta talla M, poco uso" aria-describedby="titulo-error" />
                  <div class="flex justify-between">
                    <app-error-campo [control]="form.controls.titulo" etiqueta="El título" idError="titulo-error" />
                    <span class="ml-auto ayuda">{{ form.controls.titulo.value.length }}/120</span>
                  </div>
                </div>

                <fieldset aria-describedby="categoria-error">
                  <legend class="etiqueta mb-2">Categoría</legend>
                  <div class="grid grid-cols-2 gap-2 sm:grid-cols-4">
                    @for (c of categorias(); track c.id) {
                      <label class="flex cursor-pointer flex-col items-center gap-2 rounded-2xl border-2 p-3 text-center text-xs font-semibold transition"
                        [class]="categoriaActual() === c.id ? 'border-bosque-500 bg-bosque-50 text-bosque-800 dark:bg-bosque-900/50 dark:text-bosque-100' : 'border-borde hover:border-bosque-200'">
                        <input type="radio" class="sr-only" formControlName="categoriaId" [value]="c.id" />
                        <app-icono [nombre]="iconoCategoria(c.id)" [tamano]="24" [grosor]="1.7" />{{ c.nombre }}
                      </label>
                    }
                  </div>
                  <app-error-campo [control]="form.controls.categoriaId" etiqueta="La categoría" idError="categoria-error" />
                </fieldset>

                <fieldset aria-describedby="condicion-ayuda condicion-error">
                  <legend class="etiqueta mb-1">¿En qué estado está?</legend>
                  <p id="condicion-ayuda" class="ayuda mb-2">Sé honesto: un estado claro evita reclamos y genera confianza.</p>
                  <div class="grid grid-cols-1 gap-2 sm:grid-cols-2">
                    @for (c of condiciones; track c.valor) {
                      <label class="flex cursor-pointer items-start gap-3 rounded-2xl border-2 p-3 transition"
                        [class]="condicionActual() === c.valor ? 'border-bosque-500 bg-bosque-50 dark:bg-bosque-900/50' : 'border-borde hover:border-bosque-200'">
                        <input type="radio" class="sr-only" formControlName="condicion" [value]="c.valor" />
                        <span class="mt-0.5 grid size-5 shrink-0 place-items-center rounded-full border-2 transition"
                          [class]="condicionActual() === c.valor ? 'border-bosque-600 bg-bosque-600 text-white' : 'border-borde'">
                          @if (condicionActual() === c.valor) {
                            <app-icono nombre="check" [tamano]="12" [grosor]="3" />
                          }
                        </span>
                        <span>
                          <span class="block text-sm font-semibold">{{ c.etiqueta }}</span>
                          <span class="block text-xs text-tenue">{{ c.descripcion }}</span>
                        </span>
                      </label>
                    }
                  </div>
                  <app-error-campo [control]="form.controls.condicion" etiqueta="El estado del producto" idError="condicion-error" />
                  @if (higieneSinNuevo()) {
                    <p class="mt-2 rounded-xl bg-tierra-50 p-3 text-sm text-tierra-700 dark:bg-tierra-700/20 dark:text-tierra-100" role="alert" data-aviso-higiene>{{ mensajeHigiene }}</p>
                  }
                </fieldset>

                @if (condicionActual() === 'Nuevo') {
                  <fieldset class="animate-aparecer" aria-describedby="origen-ayuda origen-error">
                    <legend class="etiqueta mb-1">¿Es mercancía nueva o algo que ya tenías?</legend>
                    @if (esNegocio()) {
                      <p id="origen-ayuda" class="rounded-2xl border-2 border-agua-100 bg-agua-100/40 p-3 text-sm dark:border-agua-700/40 dark:bg-agua-700/10">
                        <strong>Se publica como «Producto nuevo».</strong> Con el plan Negocio, lo nuevo siempre es mercancía: se ve claro que no es de segunda mano y no suma al impacto ambiental.
                      </p>
                    } @else {
                      <p id="origen-ayuda" class="ayuda mb-2">Así quien lo vea sabrá que no es de segunda mano. La mercancía nueva no suma kilos al impacto ambiental.</p>
                      <div class="grid grid-cols-1 gap-2 sm:grid-cols-2">
                        @for (o of origenesNuevo; track o.valor) {
                          <label class="flex cursor-pointer items-start gap-3 rounded-2xl border-2 p-3 transition"
                            [class]="origenActual() === o.valor ? 'border-bosque-500 bg-bosque-50 dark:bg-bosque-900/50' : 'border-borde hover:border-bosque-200'">
                            <input type="radio" class="sr-only" formControlName="origenNuevo" [value]="o.valor" />
                            <span class="mt-0.5 grid size-5 shrink-0 place-items-center rounded-full border-2 transition"
                              [class]="origenActual() === o.valor ? 'border-bosque-600 bg-bosque-600 text-white' : 'border-borde'">
                              @if (origenActual() === o.valor) {
                                <app-icono nombre="check" [tamano]="12" [grosor]="3" />
                              }
                            </span>
                            <span>
                              <span class="block text-sm font-semibold">{{ o.etiqueta }}</span>
                              <span class="block text-xs text-tenue">{{ o.descripcion }}</span>
                            </span>
                          </label>
                        }
                      </div>
                      <app-error-campo [control]="form.controls.origenNuevo" etiqueta="El origen del producto" idError="origen-error" />
                    }
                  </fieldset>
                }

                @if (requiereDetalle()) {
                  <div class="campo animate-aparecer">
                    <label class="etiqueta" for="detalle-condicion">
                      {{ condicionActual() === 'Reparado' ? '¿Qué se reparó y quién lo hizo?' : condicionActual() === 'ParaRepuestos' ? '¿Qué falla y qué piezas sirven?' : '¿Qué detalles tiene?' }}
                    </label>
                    <textarea id="detalle-condicion" class="entrada min-h-24" formControlName="detalleCondicion" maxlength="300"
                      placeholder="Ej: rayón en la tapa trasera; batería cambiada en servicio técnico en 2025; no enciende pero la pantalla sirve." aria-describedby="detalle-condicion-error"></textarea>
                    <div class="flex justify-between">
                      <app-error-campo [control]="form.controls.detalleCondicion" etiqueta="La descripción del estado" idError="detalle-condicion-error" />
                      <span class="ml-auto ayuda">{{ form.controls.detalleCondicion.value.length }}/300</span>
                    </div>
                  </div>
                }

                <div class="campo">
                  <label class="etiqueta" for="descripcion">Descripción</label>
                  <textarea id="descripcion" class="entrada min-h-36" formControlName="descripcion" maxlength="2000"
                    placeholder="Cuenta el estado, medidas, tiempo de uso y cualquier detalle útil. Mientras más claro, más rápido encuentra dueño." aria-describedby="descripcion-error"></textarea>
                  <div class="flex justify-between">
                    <app-error-campo [control]="form.controls.descripcion" etiqueta="La descripción" idError="descripcion-error" />
                    <span class="ml-auto ayuda">{{ form.controls.descripcion.value.length }}/2000</span>
                  </div>
                </div>

                @if (ofreceUnidades() && !id()) {
                  <fieldset class="animate-aparecer rounded-tarjeta border-2 border-cielo-600 bg-cielo-50/60 p-4 dark:bg-cielo-700/20" aria-describedby="unidades-ayuda unidades-error" data-bloque-unidades>
                    <legend class="px-1 font-display text-lg font-bold">¿Cuántas unidades vas a vender?</legend>
                    <p id="unidades-ayuda" class="ayuda mb-3">
                      Si solo tienes una, la publicación se cierra al venderla. Si tienes varias iguales, sigue a la venta mientras te queden.
                    </p>
                    <div class="grid grid-cols-1 gap-2 sm:grid-cols-2">
                      @for (o of opcionesUnidades; track o.etiqueta) {
                        <label class="flex cursor-pointer items-start gap-3 rounded-2xl border-2 bg-superficie p-3 transition has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-bosque-500"
                          [class]="variasActual() === o.valor ? 'border-bosque-500 bg-bosque-50 dark:bg-bosque-900/50' : 'border-borde hover:border-bosque-200'">
                          <input type="radio" class="sr-only" formControlName="variasUnidades" [value]="o.valor" />
                          <span class="mt-0.5 grid size-5 shrink-0 place-items-center rounded-full border-2 transition"
                            [class]="variasActual() === o.valor ? 'border-bosque-600 bg-bosque-600 text-white' : 'border-borde'">
                            @if (variasActual() === o.valor) {
                              <app-icono nombre="check" [tamano]="12" [grosor]="3" />
                            }
                          </span>
                          <span>
                            <span class="block text-sm font-semibold">{{ o.etiqueta }}</span>
                            <span class="block text-xs text-tenue">{{ o.descripcion }}</span>
                          </span>
                        </label>
                      }
                    </div>
                    @if (variasActual()) {
                      <div class="campo mt-4 animate-aparecer">
                        <label class="etiqueta" for="unidades">¿Cuántas unidades tienes?</label>
                        <input id="unidades" type="number" inputmode="numeric" min="1" [max]="maxUnidades" step="1" class="entrada text-base sm:max-w-48" formControlName="unidades"
                          placeholder="Ej: 20" aria-describedby="unidades-aviso unidades-error" />
                        <p id="unidades-aviso" class="ayuda">
                          Quien compre elige cuántas quiere. Si no estás verificado, puedes tener hasta 20 unidades a la venta; verifica tu identidad para vender más.
                        </p>
                        <app-error-campo [control]="form.controls.unidades" etiqueta="Las unidades" idError="unidades-error" />
                      </div>
                    }
                  </fieldset>
                }

                @if (id() && unidadesAlEditar() !== null) {
                  <p class="flex items-start gap-2 rounded-xl bg-cielo-50 p-3 text-sm text-cielo-700 dark:bg-cielo-700/20 dark:text-cielo-100" role="status" data-aviso-unidades>
                    <app-icono nombre="info" [tamano]="18" class="mt-0.5 shrink-0" />
                    <span>
                      Esta publicación vende {{ textoUnidades(unidadesAlEditar()) }}. Para reponerlas o cambiar el precio por unidad usa
                      «Unidades y precio» en la publicación.
                    </span>
                  </p>
                }

                @if (modoActual() !== 'Donacion') {
                  <div class="campo">
                    <label class="etiqueta" for="precio">{{ modoActual() === 'Compra' ? (porUnidad() ? 'Precio por unidad' : 'Precio de venta') : 'Valor de referencia (opcional)' }}</label>
                    <div class="relative">
                      <span class="pointer-events-none absolute top-1/2 left-4 -translate-y-1/2 font-semibold text-tenue">$</span>
                      <input id="precio" type="number" inputmode="numeric" min="0" step="1000" class="entrada pl-8 text-base" formControlName="precioReferenciaCop"
                        placeholder="0" aria-describedby="precio-ayuda precio-error" />
                    </div>
                    <p id="precio-ayuda" class="ayuda">
                      @if (modoActual() !== 'Compra') {
                        Ayuda a valorar el trueke; no es obligatorio.
                      } @else if (porUnidad()) {
                        En pesos colombianos, por cada unidad. Quien compre verá el total según las unidades que pida. El pago se acuerda directamente entre ustedes.
                      } @else {
                        En pesos colombianos. El pago se acuerda directamente entre ustedes.
                      }
                    </p>
                    <app-error-campo [control]="form.controls.precioReferenciaCop" etiqueta="El precio" idError="precio-error" />
                  </div>
                }

                <fieldset class="rounded-2xl border border-borde p-4">
                  <legend class="px-1 text-sm font-semibold">Peso y material <span class="font-normal text-tenue">(opcional)</span></legend>
                  <p class="ayuda" id="peso-ayuda">
                    Sirve para calcular cuántos kilos dejan de ir a la basura. Si no lo sabes, usamos el peso típico de la categoría.
                  </p>
                  @if (tipicos().length) {
                    <div class="campo mt-3">
                      <label class="etiqueta" for="objeto-tipico">Se parece a…</label>
                      <select id="objeto-tipico" class="entrada" (change)="usarTipico($any($event.target).value)">
                        <option value="">Elige un objeto común para llenar el peso</option>
                        @for (o of tipicos(); track o.nombre) {
                          <option [value]="o.nombre">{{ o.nombre }} · ≈ {{ o.kg }} kg</option>
                        }
                      </select>
                    </div>
                  }
                  <div class="mt-3 grid gap-3 sm:grid-cols-2">
                    <div class="campo">
                      <label class="etiqueta" for="peso">Peso aproximado (kg)</label>
                      <input id="peso" type="number" inputmode="decimal" min="0.05" max="500" step="0.1" class="entrada" formControlName="pesoEstimadoKg"
                        placeholder="Ej: una silla pesa unos 8" aria-describedby="peso-ayuda peso-error" />
                      <app-error-campo [control]="form.controls.pesoEstimadoKg" etiqueta="El peso" idError="peso-error" />
                    </div>
                    <div class="campo">
                      <label class="etiqueta" for="material">Material principal</label>
                      <select id="material" class="entrada" formControlName="material">
                        <option [ngValue]="null">No lo sé</option>
                        @for (m of materiales; track m.valor) {
                          <option [ngValue]="m.valor">{{ m.etiqueta }}</option>
                        }
                      </select>
                    </div>
                  </div>
                </fieldset>

                @if (campanas().length || form.controls.campanaId.value) {
                  <div class="campo">
                    <label class="etiqueta" for="campana">Campaña de tu empresa <span class="font-normal text-tenue">(opcional)</span></label>
                    <select id="campana" class="entrada" formControlName="campanaId" aria-describedby="campana-ayuda">
                      <option [ngValue]="null">Ninguna</option>
                      @for (c of campanas(); track c.id) {
                        <option [ngValue]="c.id">{{ c.nombre }}</option>
                      }
                      @if (campanaTerminada()) {
                        <option [ngValue]="form.controls.campanaId.value">La campaña con que la publicaste</option>
                      }
                    </select>
                    <p id="campana-ayuda" class="ayuda">Cuando se entregue, su impacto entra en los informes de la campaña. Nadie más ve a qué campaña pertenece.</p>
                  </div>
                }
              </div>
            }

            <!-- ========== 3. FOTOS ========== -->
            @case (2) {
              <div class="animate-aparecer">
                <h2 class="text-xl font-bold" data-titulo-paso>Agrega fotos</h2>
                <p class="mt-1 text-sm text-tenue">Hasta {{ config.maxImagenes() }} fotos. La primera será la portada. Las publicaciones con fotos reciben muchas más solicitudes.</p>

                @if (!config.subidasHabilitadas()) {
                  <div class="mt-5 flex items-start gap-3 rounded-2xl bg-sol-50 p-4 text-sm dark:bg-sol-500/10">
                    <app-icono nombre="info" class="shrink-0 text-sol-600 dark:text-sol-300" />
                    <p>La subida de fotos no está disponible en este momento. Puedes publicar sin fotos y agregarlas después editando la publicación.</p>
                  </div>
                } @else {
                  <label
                    class="mt-5 flex cursor-pointer flex-col items-center justify-center rounded-tarjeta border-2 border-dashed p-8 text-center transition"
                    [class]="arrastrando() ? 'border-bosque-500 bg-bosque-50 dark:bg-bosque-900/40' : 'border-borde bg-superficie hover:border-bosque-300'"
                    [class.pointer-events-none]="fotos().length >= config.maxImagenes()"
                    [class.opacity-50]="fotos().length >= config.maxImagenes()"
                    (dragover)="$event.preventDefault(); arrastrando.set(true)"
                    (dragleave)="arrastrando.set(false)"
                    (drop)="soltar($event)"
                  >
                    <span class="grid size-14 place-items-center rounded-2xl bg-bosque-100 text-bosque-700 dark:bg-bosque-900 dark:text-bosque-200"><app-icono nombre="imagen" [tamano]="28" /></span>
                    <span class="mt-3 font-semibold pointer-coarse:hidden">Arrastra tus fotos aquí o <span class="text-bosque-700 underline dark:text-bosque-300">elígelas</span></span>
                    <span class="mt-3 hidden font-semibold pointer-coarse:inline">Elige fotos de tu <span class="text-bosque-700 underline dark:text-bosque-300">galería</span></span>
                    <span class="mt-1 text-xs text-tenue">JPG, PNG o WebP · las reducimos automáticamente</span>
                    <input type="file" class="sr-only" accept="image/jpeg,image/png,image/webp" multiple (change)="elegir($event)" [disabled]="fotos().length >= config.maxImagenes()" />
                  </label>
                  <!-- En celular y tableta: abre la cámara directamente (en PC "capture" se ignora, por eso no se muestra) -->
                  <label class="btn btn-secundario mt-3 hidden w-full cursor-pointer pointer-coarse:inline-flex"
                    [class.pointer-events-none]="fotos().length >= config.maxImagenes()"
                    [class.opacity-50]="fotos().length >= config.maxImagenes()">
                    <app-icono nombre="camara" [tamano]="18" />Tomar foto con la cámara
                    <input type="file" class="sr-only" accept="image/jpeg,image/png,image/webp" capture="environment" (change)="elegir($event)" [disabled]="fotos().length >= config.maxImagenes()" />
                  </label>
                }

                @if (fotos().length) {
                  <ul class="mt-5 grid grid-cols-3 gap-3 sm:grid-cols-5">
                    @for (f of fotos(); track f.clave; let i = $index) {
                      <li class="group relative aspect-square overflow-hidden rounded-2xl border-2" [class]="i === 0 ? 'border-bosque-500' : 'border-borde'">
                        <img [src]="f.vista" alt="" class="size-full object-cover" referrerpolicy="no-referrer" />
                        @if (i === 0) {
                          <span class="absolute top-1.5 left-1.5 insignia bg-bosque-600 text-white">Portada</span>
                        }
                        @if (f.progreso < 100 && !f.error) {
                          <div class="absolute inset-0 grid place-items-center bg-black/40">
                            <div class="h-1.5 w-3/4 overflow-hidden rounded-full bg-white/30"><div class="h-full bg-white transition-all" [style.width.%]="f.progreso"></div></div>
                          </div>
                        }
                        @if (f.error) {
                          <div class="absolute inset-0 grid place-items-center bg-tierra-700/80 p-2 text-center text-xs font-semibold text-white">{{ f.error }}</div>
                        }
                        <div class="absolute inset-x-1.5 bottom-1.5 flex justify-between opacity-100 transition sm:opacity-0 sm:group-hover:opacity-100 sm:group-focus-within:opacity-100">
                          @if (i > 0 && !f.error) {
                            <button type="button" class="grid size-8 place-items-center rounded-full bg-white/90 text-bosque-900 shadow pointer-coarse:size-11" (click)="hacerPortada(i)" aria-label="Usar como portada">
                              <app-icono nombre="estrella" [tamano]="14" />
                            </button>
                          } @else {
                            <span></span>
                          }
                          <button type="button" class="grid size-8 place-items-center rounded-full bg-white/90 text-tierra-600 shadow pointer-coarse:size-11" (click)="quitar(i)" aria-label="Quitar foto">
                            <app-icono nombre="basura" [tamano]="14" />
                          </button>
                        </div>
                      </li>
                    }
                  </ul>
                }
              </div>
            }

            <!-- ========== 4. UBICACIÓN ========== -->
            @case (3) {
              <div class="animate-aparecer space-y-5">
                <h2 class="sr-only" data-titulo-paso>Paso 4: ubicación</h2>
                <div>
                  <app-selector-municipio id="pub-ubicacion" formControlName="municipioCodigo" (cambio)="municipio.set($event)"
                    [invalido]="form.controls.municipioCodigo.invalid && form.controls.municipioCodigo.touched" />
                  <app-error-campo [control]="form.controls.municipioCodigo" etiqueta="El municipio" />
                </div>
                <div class="campo">
                  @if (esBogota()) {
                    <label class="etiqueta" for="localidad">Localidad</label>
                    <select id="localidad" class="entrada" formControlName="localidad" aria-describedby="localidad-error">
                      <option value="" disabled>Elige la localidad</option>
                      @for (l of localidades; track l) {
                        <option [value]="l">{{ l }}</option>
                      }
                    </select>
                  } @else {
                    <label class="etiqueta" for="localidad">Barrio, sector o vereda</label>
                    <input id="localidad" class="entrada" formControlName="localidad" maxlength="60" placeholder="Ej: El Poblado, Centro, vereda La Esperanza" aria-describedby="localidad-error" />
                  }
                  <app-error-campo [control]="form.controls.localidad" etiqueta="La localidad" idError="localidad-error" />
                </div>
                <div>
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <p class="etiqueta">Punto de entrega (opcional)</p>
                    <div class="flex gap-2">
                      <button type="button" class="btn btn-secundario btn-sm" (click)="usarMiUbicacion()"><app-icono nombre="mira" [tamano]="14" />Mi ubicación</button>
                      @if (ubicacion()) {
                        <button type="button" class="btn btn-fantasma btn-sm" (click)="ubicacion.set(null)">Quitar</button>
                      }
                    </div>
                  </div>
                  <p class="ayuda mt-1">Toca el mapa o arrastra el marcador. En público solo se muestra una zona aproximada; el punto exacto lo ve quien tenga una solicitud aceptada.</p>
                  <app-mapa class="mt-3 h-80 rounded-tarjeta border border-borde" [seleccion]="true" [ubicacion]="ubicacion()" [centro]="centroMapa()" [zoom]="14"
                    (ubicacionCambiada)="ubicacion.set($event)" etiqueta="Elige el punto de entrega" />
                </div>
              </div>
            }

            <!-- ========== 5. REVISAR ========== -->
            @case (4) {
              <div class="animate-aparecer">
                <h2 class="text-xl font-bold" data-titulo-paso>Así se verá tu publicación</h2>
                <div class="mt-5 grid grid-cols-1 gap-6 sm:grid-cols-[16rem_1fr]">
                  <div class="tarjeta overflow-hidden">
                    <app-imagen-publicacion class="aspect-[4/3]" [src]="vistasListas()[0]" [modo]="modoActual()" [categoriaId]="categoriaActual()" alt="Portada de tu publicación" />
                    <div class="p-4">
                      <app-insignia-modo [modo]="modoActual()" />
                      <p class="mt-2 font-display font-bold">{{ form.controls.titulo.value }}</p>
                      <p class="mt-1 text-sm text-tenue">{{ form.controls.localidad.value }} · {{ municipio()?.nombre }}</p>
                    </div>
                  </div>
                  <dl class="space-y-3 text-sm">
                    <div><dt class="text-tenue">Categoría</dt><dd class="font-semibold">{{ nombreCategoria() }}</dd></div>
                    <div>
                      <dt class="text-tenue">Estado</dt>
                      <dd class="font-semibold">{{ etiquetaCondicion() }}@if (requiereDetalle() && form.controls.detalleCondicion.value) {<span class="block font-normal text-tenue">{{ form.controls.detalleCondicion.value }}</span>}</dd>
                    </div>
                    <div><dt class="text-tenue">Ubicación</dt><dd class="font-semibold">{{ form.controls.localidad.value }}, {{ municipio()?.nombre }} ({{ municipio()?.departamento }})</dd></div>
                    @if (modoActual() !== 'Donacion' && form.controls.precioReferenciaCop.value) {
                      <div>
                        <dt class="text-tenue">{{ modoActual() === 'Compra' ? (unidadesElegidas() ? 'Precio por unidad' : 'Precio') : 'Valor de referencia' }}</dt>
                        <dd class="font-semibold">{{ form.controls.precioReferenciaCop.value | cop }}</dd>
                      </div>
                    }
                    @if (ofreceUnidades() && !id()) {
                      <div data-resumen-unidades>
                        <dt class="text-tenue">Unidades a la venta</dt>
                        <dd class="font-semibold">{{ unidadesElegidas() ? textoUnidades(unidadesElegidas()) : 'Solo una unidad' }}</dd>
                      </div>
                    }
                    @if (form.controls.pesoEstimadoKg.value || form.controls.material.value) {
                      <div><dt class="text-tenue">Peso y material</dt><dd class="font-semibold">
                        {{ form.controls.pesoEstimadoKg.value ? '≈ ' + form.controls.pesoEstimadoKg.value + ' kg' : 'Peso típico' }}{{ form.controls.material.value ? ' · ' + nombreMaterial(form.controls.material.value) : '' }}
                      </dd></div>
                    }
                    @if (modoActual() === 'Compra') {
                      <div><dt class="text-tenue">Trueke</dt><dd class="font-semibold">{{ form.controls.aceptaTrueke.value ? 'También lo aceptas' : 'Solo venta' }}</dd></div>
                    }
                    <div>
                      <dt class="text-tenue">Fotos</dt>
                      @if (vistasListas().length) {
                        <dd class="mt-1.5">
                          <ul class="flex flex-wrap gap-2" aria-label="Fotos que se publicarán">
                            @for (v of vistasListas(); track v; let i = $index) {
                              <li class="size-14 overflow-hidden rounded-xl border-2" [class]="i === 0 ? 'border-bosque-500' : 'border-borde'">
                                <img [src]="v" [alt]="i === 0 ? 'Foto 1 (portada)' : 'Foto ' + (i + 1)" class="size-full object-cover" referrerpolicy="no-referrer" />
                              </li>
                            }
                          </ul>
                        </dd>
                      } @else {
                        <dd class="font-semibold">Sin fotos. <button type="button" class="enlace font-normal" (click)="irA(2)">Agregar fotos</button></dd>
                      }
                    </div>
                    <div><dt class="text-tenue">Punto de entrega</dt><dd class="font-semibold">{{ ubicacion() ? 'Marcado en el mapa' : 'Solo localidad' }}</dd></div>
                    <div><dt class="text-tenue">Descripción</dt><dd class="line-clamp-4 whitespace-pre-line">{{ form.controls.descripcion.value }}</dd></div>
                  </dl>
                </div>
                <div class="mt-6 flex items-start gap-3 rounded-2xl bg-bosque-50 p-4 text-sm dark:bg-bosque-950/50">
                  <app-icono nombre="moneda" class="shrink-0 text-sol-500" />
                  <p data-puntos>
                    Cuando completes {{ objetoDelModo[modoActual()] }}, tú y la otra persona ganarán <strong>+{{ puntosAlCompletar() }} Eco-Puntos</strong>.
                    @if (ofreceUnidades()) {
                      Una venta de producto nuevo suma menos que una de segunda mano, sin importar cuántas unidades lleve.
                    }
                  </p>
                </div>
                @if (!necesidadDeRuta() && sugerencias().length) {
                  <fieldset class="mt-3 rounded-2xl border border-tierra-500/30 p-4" data-sugerencias-fundacion>
                    <legend class="px-1 text-sm font-semibold">¿La donas para una fundación que la necesita? <span class="font-normal text-tenue">(opcional)</span></legend>
                    <ul class="mt-2 space-y-2">
                      @for (s of sugerencias(); track s.necesidadId) {
                        <li>
                          <label class="flex cursor-pointer items-start gap-3 rounded-xl border p-3 text-sm transition"
                            [class]="necesidadElegida() === s.necesidadId ? 'border-tierra-500 bg-tierra-50 dark:bg-tierra-700/20' : 'border-borde hover:bg-superficie-2'">
                            <input type="checkbox" class="mt-0.5 accent-tierra-600" [checked]="necesidadElegida() === s.necesidadId"
                              (change)="necesidadElegida.set($any($event.target).checked ? s.necesidadId : null)" />
                            <span class="min-w-0">
                              <span class="block font-semibold break-words">{{ s.texto }}</span>
                              <span class="block text-xs text-tenue">{{ s.fundacion }} · {{ s.localidad }}@if (s.urgente) { · <strong class="text-sol-600 dark:text-sol-300">urgente</strong> }</span>
                            </span>
                          </label>
                        </li>
                      }
                    </ul>
                  </fieldset>
                }
                @if (paraNecesidad()) {
                  <div class="mt-3 flex items-start gap-3 rounded-2xl bg-tierra-50 p-4 text-sm dark:bg-tierra-700/20" data-aviso-fundacion>
                    <app-icono nombre="heart" class="shrink-0 text-tierra-600 dark:text-tierra-100" />
                    <p>Le avisaremos a la fundación para que pueda pedírtela. Tu publicación queda en el catálogo como cualquier otra.</p>
                  </div>
                }
                @if (error()) {
                  <p class="mt-4 rounded-xl bg-tierra-50 p-3 text-sm text-tierra-700 dark:bg-tierra-700/20 dark:text-tierra-100" role="alert">{{ error() }}</p>
                }
              </div>
            }
          }

          @if (paso() === pasos.length - 1) {
            <p class="mt-8 flex items-start gap-2 rounded-xl bg-superficie-2 p-3 text-sm text-tenue">
              <app-icono nombre="escudo" [tamano]="18" class="mt-0.5 shrink-0" />
              <span>
                Al publicar confirmas que el objeto es tuyo, es legal y no está en la
                <a routerLink="/terminos" fragment="prohibidas" class="enlace">lista de prohibidos</a>
                (armas, medicamentos, animales, alimentos perecederos, falsificaciones…).
              </span>
            </p>
          }

          <!-- Navegación -->
          <div class="sticky bottom-[calc(4rem+env(safe-area-inset-bottom))] z-10 mt-10 flex items-center justify-between gap-3 border-t border-borde bg-fondo/90 py-4 backdrop-blur lg:bottom-0">
            @if (paso() > 0) {
              <button type="button" class="btn btn-secundario" (click)="anterior()"><app-icono nombre="izquierda" [tamano]="16" />Atrás</button>
            } @else {
              <span></span>
            }
            @if (paso() < pasos.length - 1) {
              <button type="button" class="btn btn-primario btn-lg" (click)="siguiente()" [disabled]="subiendo()">
                Continuar <app-icono nombre="derecha" [tamano]="18" />
              </button>
            } @else {
              <button type="submit" class="btn btn-primario btn-lg" [disabled]="enviando() || subiendo()">
                <app-icono nombre="check" [tamano]="18" />{{ enviando() ? 'Guardando…' : id() ? 'Guardar cambios' : 'Publicar ahora' }}
              </button>
            }
          </div>
        </form>
      }
    </div>
  `,
})
export default class Publicar {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly api = inject(CatalogoApi);
  private readonly subidas = inject(SubidasService);
  private readonly avisos = inject(AvisosService);
  private readonly router = inject(Router);
  protected readonly sesion = inject(SesionService);
  protected readonly config = inject(ConfigService);
  private readonly fundacionesApi = inject(FundacionesApi);
  /** Campañas activas de la empresa de la cuenta (vacío si no pertenece a una). */
  protected readonly campanas = toSignal(inject(EmpresasApi).campanasActivas().pipe(catchError(() => of([]))), { initialValue: [] });
  /** Al editar: la publicación sigue en una campaña que ya terminó (se conserva si no se cambia). */
  protected readonly campanaTerminada = computed(() => {
    const id = this.campanaActual();
    return !!id && !this.campanas().some((c) => c.id === id);
  });

  /** Presente al editar (`/publicacion/:id/editar`). */
  readonly id = input<string>();
  /** Desde "Lo que necesitamos" de una fundación: ?modo=Donacion&titulo=…&categoria=… precargan una publicación nueva. */
  readonly modo = input<string>();
  readonly titulo = input<string>();
  readonly categoria = input<string>();
  /** …&fundacion=…&necesidad=…: al publicar la donación se le avisa a la fundación de esa necesidad (el backend comprueba el resto). */
  readonly necesidad = input<string>();

  protected readonly pasos = PASOS;
  protected readonly modos = MODOS;
  protected readonly info = INFO_MODO;
  protected readonly localidades = LOCALIDADES;
  protected readonly condiciones = CONDICIONES;
  protected readonly iconoCategoria = iconoCategoria;
  protected readonly bordeModo: Record<string, string> = {
    Trueke: 'border-bosque-500 bg-bosque-50/60 dark:bg-bosque-900/40',
    Compra: 'border-cielo-600 bg-cielo-50/60 dark:bg-cielo-700/20',
    Donacion: 'border-tierra-500 bg-tierra-50/60 dark:bg-tierra-700/20',
  };
  protected readonly solidoModo: Record<string, string> = { Trueke: 'bg-bosque-600', Compra: 'bg-cielo-600', Donacion: 'bg-tierra-600' };

  protected readonly paso = signal(0);
  protected readonly pasoMaximo = signal(0);
  protected readonly fotos = signal<Foto[]>([]);
  protected readonly arrastrando = signal(false);
  protected readonly ubicacion = signal<[number, number] | null>(null);
  protected readonly enviando = signal(false);
  protected readonly cargandoEdicion = signal(false);
  protected readonly error = signal<string | null>(null);
  /** Municipio elegido (con coordenadas para centrar el mapa). */
  protected readonly municipio = signal<MunicipioDto | null>(null);

  protected readonly form = this.fb.group({
    modo: this.fb.control<ModoDto>('Trueke'),
    titulo: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(120), textoSeguro()]],
    categoriaId: this.fb.control<number | null>(null, Validators.required),
    condicion: this.fb.control<CondicionDto | null>(null, Validators.required),
    detalleCondicion: ['', [Validators.maxLength(300), textoSeguro(true)]],
    /** Solo con estado Nuevo: mercancía para la venta o algo sin usar que ya tenía (un negocio siempre vende mercancía). */
    origenNuevo: this.fb.control<'mercancia' | 'sinUsar' | null>(null),
    descripcion: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(2000), textoSeguro(true)]],
    precioReferenciaCop: this.fb.control<number | null>(null, [Validators.min(0), Validators.max(1_000_000_000)]),
    aceptaTrueke: [false],
    /** Solo al crear una venta de mercancía nueva: false = una sola unidad (se cierra al venderla), true = varias. */
    variasUnidades: [false],
    unidades: this.fb.control<number | null>(null),
    pesoEstimadoKg: this.fb.control<number | null>(null, [Validators.min(0.05), Validators.max(500)]),
    material: this.fb.control<MaterialDto | null>(null),
    campanaId: this.fb.control<string | null>(null),
    municipioCodigo: [this.sesion.usuario()?.municipioCodigo ?? CODIGO_BOGOTA, [Validators.required, Validators.pattern(/^\d{5}$/)]],
    localidad: [this.sesion.usuario()?.localidad ?? '', [Validators.required, Validators.minLength(2), Validators.maxLength(60)]],
  });

  protected readonly categorias = toSignal(this.api.categorias$.pipe(catchError(() => of([]))), { initialValue: [] });
  protected readonly modoActual = toSignal(this.form.controls.modo.valueChanges, { initialValue: this.form.controls.modo.value });
  /** Llegó desde "Tengo esto" de una necesidad. */
  protected readonly necesidadDeRuta = computed(() => {
    const n = this.necesidad();
    return n && GUID.test(n) ? n : null;
  });
  /** Elegida entre las sugerencias del último paso. */
  protected readonly necesidadElegida = signal<string | null>(null);
  /** La necesidad de la fundación que cubre esta donación (solo al crear y solo en modo Donación). */
  protected readonly paraNecesidad = computed(() =>
    !this.id() && this.modoActual() === 'Donacion' ? (this.necesidadDeRuta() ?? this.necesidadElegida()) : null);
  private readonly fundaciones = toSignal(this.fundacionesApi.listado$.pipe(catchError(() => of([]))), { initialValue: [] });
  private readonly tituloActual = toSignal(this.form.controls.titulo.valueChanges.pipe(debounceTime(300)), { initialValue: '' });
  protected readonly mensajeHigiene = MENSAJE_HIGIENE;
  /** Ropa interior, medias o trajes de baño con un estado que no es «Nuevo»: el servidor no lo acepta, así que se avisa antes. */
  protected readonly higieneSinNuevo = computed(() => {
    const estado = this.condicionActual();
    return !!estado && estado !== 'Nuevo' && esArticuloDeHigiene(this.tituloActual());
  });
  /**
   * Necesidades abiertas que se parecen a lo que se dona: misma categoría o palabras del título en común (las urgentes pesan
   * un poco más). Solo al crear una donación y sin una necesidad elegida de antes.
   */
  protected readonly sugerencias = computed(() => {
    if (this.id() || this.modoActual() !== 'Donacion') return [];
    const yo = this.sesion.usuario()?.id;
    const palabras = sinTildes(this.tituloActual() ?? '').split(/[^a-z0-9ñ]+/).filter((p) => p.length >= 4);
    const cat = this.categoriaActual();
    return this.fundaciones()
      .filter((f) => f.id !== yo)
      .flatMap((f) => (f.abiertas ?? []).map((n) => {
        const texto = sinTildes(n.texto ?? '');
        const puntaje = palabras.filter((p) => texto.includes(p.replace(/s$/, ''))).length * 2 + (cat && n.categoriaId === cat ? 1 : 0)
          + (n.urgente ? 0.5 : 0);
        return { necesidadId: n.id!, texto: n.texto ?? '', urgente: !!n.urgente, fundacion: f.nombre ?? '', localidad: f.localidad ?? '', puntaje };
      }))
      .filter((s) => s.puntaje >= 1)
      .sort((a, b) => b.puntaje - a.puntaje)
      .slice(0, 3);
  });
  protected readonly materiales = MATERIALES;
  protected readonly nombreMaterial = nombreMaterial;
  private readonly objetosTipicos = toSignal(this.api.objetosTipicos$.pipe(catchError(() => of([]))), { initialValue: [] });
  protected readonly categoriaActual = toSignal(this.form.controls.categoriaId.valueChanges, { initialValue: null });
  /** Los de la categoría elegida primero; sin categoría, todos. */
  protected readonly tipicos = computed(() => {
    const todos = this.objetosTipicos();
    const cat = this.categoriaActual();
    const deLaCategoria = todos.filter((o) => o.categoriaId === cat);
    return deLaCategoria.length ? deLaCategoria : todos;
  });
  protected readonly condicionActual = toSignal(this.form.controls.condicion.valueChanges, { initialValue: null });
  protected readonly requiereDetalle = computed(() => infoCondicion(this.condicionActual()).requiereDetalle && !!this.condicionActual());
  protected readonly origenActual = toSignal(this.form.controls.origenNuevo.valueChanges, { initialValue: this.form.controls.origenNuevo.value });
  protected readonly origenesNuevo = [
    { valor: 'mercancia' as const, etiqueta: 'Mercancía nueva para vender', descripcion: 'De tienda o para revender. Se muestra como «Producto nuevo».' },
    { valor: 'sinUsar' as const, etiqueta: 'Lo tenía sin usar', descripcion: 'Un regalo o compra que nunca estrenaste. Cuenta como reutilización.' },
  ];
  /** Con el plan Negocio vigente, lo nuevo siempre es mercancía (el servidor lo aplica igual). */
  protected readonly esNegocio = computed(() => {
    const u = this.sesion.usuario();
    return u?.tipoCuenta === 'Empresa' && !!u.planVigenteHasta && new Date(u.planVigenteHasta).getTime() > Date.now();
  });
  private esMercancia(): boolean {
    return this.condicionActual() === 'Nuevo' && (this.esNegocio() || this.origenActual() === 'mercancia');
  }
  /** «este trueke», «esta venta», «esta donación»: para la frase de los Eco-Puntos de la revisión. */
  protected readonly objetoDelModo: Record<ModoDto, string> = { Trueke: 'este trueke', Compra: 'esta venta', Donacion: 'esta donación' };
  /** Una venta de mercancía nueva da 1 Eco-Punto (no los 5 de una compra de segunda mano); lo demás, lo de su modo. */
  protected readonly puntosAlCompletar = computed(() => (this.ofreceUnidades() ? PUNTOS_VENTA_MERCANCIA_NUEVA : INFO_MODO[this.modoActual()].puntos));
  protected readonly maxUnidades = MAX_UNIDADES;
  protected readonly textoUnidades = textoUnidades;
  protected readonly opcionesUnidades = [
    { valor: false, etiqueta: 'Solo una', descripcion: 'Cuando se venda, la publicación se cierra.' },
    { valor: true, etiqueta: 'Tengo varias', descripcion: 'Sigue publicada mientras te queden unidades y cuenta tus ventas.' },
  ] as const;
  protected readonly variasActual = toSignal(this.form.controls.variasUnidades.valueChanges, { initialValue: this.form.controls.variasUnidades.value });
  private readonly unidadesActual = toSignal(this.form.controls.unidades.valueChanges, { initialValue: this.form.controls.unidades.value });
  /** Es una venta de mercancía nueva: la única que puede tener varias unidades. */
  protected readonly ofreceUnidades = computed(
    () => this.modoActual() === 'Compra' && this.condicionActual() === 'Nuevo' && (this.esNegocio() || this.origenActual() === 'mercancia'),
  );
  /** Al editar: unidades libres de la publicación si vende por unidades (null = objeto único). */
  protected readonly unidadesAlEditar = signal<number | null>(null);
  /** El precio que se escribe es por unidad: al crear con "varias", o al editar una publicación con existencias. */
  protected readonly porUnidad = computed(() => (this.id() ? this.unidadesAlEditar() !== null : this.ofreceUnidades() && this.variasActual()));
  /** Unidades que se van a publicar (0 = una sola, sin existencias). */
  protected readonly unidadesElegidas = computed(() => (this.ofreceUnidades() && this.variasActual() ? (this.unidadesActual() ?? 0) : 0));
  protected readonly etiquetaCondicion = computed(() => {
    const c = this.condicionActual();
    if (!c) return '';
    if (c === 'Nuevo') return this.esNegocio() || this.origenActual() === 'mercancia' ? 'Producto nuevo (mercancía)' : 'Nuevo sin usar';
    return infoCondicion(c).etiqueta;
  });
  private readonly municipioActual = toSignal(this.form.controls.municipioCodigo.valueChanges, { initialValue: this.form.controls.municipioCodigo.value });
  /** Último municipio visto: si cambia por elección del usuario se limpia la localidad (no al cargar una edición). */
  private municipioPrevio = this.form.controls.municipioCodigo.value;
  protected readonly esBogota = computed(() => this.municipioActual() === CODIGO_BOGOTA);
  private readonly campanaActual = toSignal(this.form.controls.campanaId.valueChanges, { initialValue: this.form.controls.campanaId.value });
  private readonly localidadActual = toSignal(this.form.controls.localidad.valueChanges, { initialValue: this.form.controls.localidad.value });
  protected readonly nombreCategoria = computed(() => this.categorias().find((c) => c.id === this.categoriaActual())?.nombre ?? '');
  protected readonly centroMapa = computed<[number, number] | null>(() => {
    if (this.ubicacion()) return this.ubicacion();
    if (this.esBogota() && CENTRO_LOCALIDAD[this.localidadActual()]) return CENTRO_LOCALIDAD[this.localidadActual()]!;
    const m = this.municipio();
    return m?.latitud != null && m.longitud != null ? [m.latitud, m.longitud] : null;
  });
  protected readonly subiendo = computed(() => this.fotos().some((f) => f.progreso < 100 && !f.error));
  protected readonly fotosListas = computed(() => this.fotos().filter((f) => f.url && !f.error).map((f) => f.url!));
  /**
   * Lo que se muestra en la revisión: la vista local de cada foto ya subida. La URL de la subida apunta al bucket privado
   * (la foto se publica al guardar), así que con ella la vista previa caía en la ilustración y parecía que no había fotos.
   */
  protected readonly vistasListas = computed(() => this.fotos().filter((f) => f.url && !f.error).map((f) => f.vista));

  private readonly vistasLocales = new Set<string>();
  private readonly formulario = viewChild<ElementRef<HTMLFormElement>>('formulario');

  /** Borrador guardado en este navegador (por cuenta), pendiente de que la persona decida si lo retoma. */
  protected readonly borradorPendiente = signal<Borrador | null>(null);
  /** No se guarda nada mientras se decide qué hacer con un borrador anterior (para no pisarlo). */
  private guardarBorrador = false;
  private get claveBorrador(): string {
    return 'trueke.borrador-publicacion.' + (this.sesion.usuario()?.id ?? 'anonimo');
  }

  constructor() {
    inject(DestroyRef).onDestroy(() => this.vistasLocales.forEach((u) => URL.revokeObjectURL(u)));

    // El precio es obligatorio solo para Compra (regla del backend).
    effect(() => {
      const modo = this.modoActual();
      untracked(() => {
        const c = this.form.controls.precioReferenciaCop;
        c.setValidators(
          modo === 'Compra' ? [Validators.required, Validators.min(1), Validators.max(1_000_000_000)] : [Validators.min(0), Validators.max(1_000_000_000)],
        );
        if (modo === 'Donacion') c.setValue(null);
        c.updateValueAndValidity();
      });
    });

    // El detalle del estado es obligatorio para "con detalles", "reparado" y "para repuestos" (regla del backend).
    effect(() => {
      const requiere = this.requiereDetalle();
      untracked(() => {
        const c = this.form.controls.detalleCondicion;
        c.setValidators(requiere ? [Validators.required, Validators.minLength(5), Validators.maxLength(300), textoSeguro(true)] : [Validators.maxLength(300), textoSeguro(true)]);
        c.updateValueAndValidity();
      });
    });

    // El origen se pide solo con estado Nuevo y a quien no tiene plan Negocio (regla del backend).
    effect(() => {
      const pide = this.condicionActual() === 'Nuevo' && !this.esNegocio();
      untracked(() => {
        const c = this.form.controls.origenNuevo;
        c.setValidators(pide ? [Validators.required] : []);
        if (!pide) c.setValue(null, { emitEvent: false });
        c.updateValueAndValidity();
      });
    });

    // Las unidades solo existen en una venta de mercancía nueva; si eligió "varias", la cantidad es obligatoria.
    effect(() => {
      const aplica = this.ofreceUnidades();
      const varias = this.variasActual();
      untracked(() => {
        const c = this.form.controls.unidades;
        if (!aplica && this.form.controls.variasUnidades.value) this.form.controls.variasUnidades.setValue(false);
        const pide = aplica && varias;
        c.setValidators(pide ? [Validators.required, Validators.min(1), Validators.max(MAX_UNIDADES), Validators.pattern(/^\d+$/)] : []);
        if (!pide) c.setValue(null, { emitEvent: false });
        c.updateValueAndValidity();
      });
    });

    // Al cambiar de municipio, la localidad de Bogotá (lista) deja de aplicar y viceversa.
    effect(() => {
      const actual = this.municipioActual();
      untracked(() => {
        if (this.municipioPrevio && actual !== this.municipioPrevio) {
          this.form.controls.localidad.setValue('');
          this.ubicacion.set(null);
        }
        this.municipioPrevio = actual;
      });
    });

    effect(() => {
      const id = this.id();
      if (id) untracked(() => void this.cargarParaEditar(id));
    });

    // Borrador: solo al publicar algo nuevo. Se guarda (sin bloquear) cada vez que cambia algo.
    afterNextRender(() => {
      if (this.id()) return;
      const b = this.leerBorrador();
      if (b) this.borradorPendiente.set(b);
      else {
        this.precargar();
        this.guardarBorrador = true;
      }
    });
    this.form.valueChanges.pipe(debounceTime(600), takeUntilDestroyed()).subscribe(() => this.escribirBorrador());
    effect(() => {
      this.fotosListas();
      this.ubicacion();
      this.pasoMaximo();
      untracked(() => this.escribirBorrador());
    });
  }

  private leerBorrador(): Borrador | null {
    try {
      const b = JSON.parse(localStorage.getItem(this.claveBorrador) ?? 'null') as Borrador | null;
      // Un borrador vacío (sin título, descripción ni fotos) no vale la pena ofrecerlo
      return b?.v === 1 && (b.valores.titulo?.trim() || b.valores.descripcion?.trim() || b.fotos.length) ? b : null;
    } catch {
      return null;
    }
  }

  private escribirBorrador(): void {
    if (!this.guardarBorrador || this.id()) return;
    const b: Borrador = {
      v: 1,
      fecha: new Date().toISOString(),
      valores: this.form.getRawValue(),
      fotos: this.fotosListas(),
      ubicacion: this.ubicacion(),
      pasoMaximo: this.pasoMaximo(),
    };
    try {
      localStorage.setItem(this.claveBorrador, JSON.stringify(b));
    } catch {
      // Almacenamiento lleno o bloqueado: se sigue sin borrador.
    }
  }

  private borrarBorrador(): void {
    try {
      localStorage.removeItem(this.claveBorrador);
    } catch {
      // Sin acceso al almacenamiento: no hay nada que borrar.
    }
  }

  protected retomarBorrador(b: Borrador): void {
    this.municipioPrevio = b.valores.municipioCodigo ?? this.municipioPrevio;
    this.form.patchValue(b.valores);
    this.fotos.set(b.fotos.map((url) => ({ clave: url, vista: urlPublica(url), url, progreso: 100 })));
    this.ubicacion.set(b.ubicacion);
    this.pasoMaximo.set(b.pasoMaximo);
    this.borradorPendiente.set(null);
    this.guardarBorrador = true;
    this.paso.set(b.pasoMaximo);
    this.enfocarPaso();
  }

  protected descartarBorrador(): void {
    this.borrarBorrador();
    this.borradorPendiente.set(null);
    this.precargar();
    this.guardarBorrador = true;
  }

  /** Aplica lo que llega por la URL (solo valores válidos; nada se publica sin que la persona lo revise). */
  private precargar(): void {
    if (this.modo() === 'Donacion') this.form.controls.modo.setValue('Donacion');
    const titulo = this.titulo()?.trim().slice(0, 120);
    if (titulo) this.form.controls.titulo.setValue(titulo);
    const categoria = Number(this.categoria());
    if (Number.isInteger(categoria) && categoria > 0) this.form.controls.categoriaId.setValue(categoria);
  }

  /** Lleva el foco al título del paso nuevo (sin desplazar): el lector de pantalla anuncia dónde está la persona. */
  private enfocarPaso(): void {
    requestAnimationFrame(() => {
      const t = this.formulario()?.nativeElement.querySelector<HTMLElement>('[data-titulo-paso]');
      if (!t) return;
      t.setAttribute('tabindex', '-1');
      t.focus({ preventScroll: true });
    });
  }

  /** Si un paso no es válido, el foco va al primer campo con error. */
  private enfocarError(): void {
    requestAnimationFrame(() =>
      this.formulario()?.nativeElement.querySelector<HTMLElement>('input.ng-invalid, textarea.ng-invalid, select.ng-invalid, [aria-invalid="true"]')?.focus(),
    );
  }

  /** Llena el peso y el material con los de un objeto común (se pueden ajustar después). */
  protected usarTipico(nombre: string): void {
    const o = this.objetosTipicos().find((x) => x.nombre === nombre);
    if (!o) return;
    this.form.patchValue({ pesoEstimadoKg: o.kg ?? null, material: (o.material as MaterialDto) ?? null });
    this.form.controls.pesoEstimadoKg.markAsDirty();
  }

  private async cargarParaEditar(id: string): Promise<void> {
    this.cargandoEdicion.set(true);
    try {
      const p = await firstValueFrom(this.api.obtener(id));
      if (!p.esMia) {
        this.avisos.error('Solo puedes editar tus propias publicaciones.');
        await this.router.navigate(['/publicacion', id]);
        return;
      }
      this.form.patchValue({
        modo: (p.modo as ModoDto) ?? 'Trueke',
        titulo: p.titulo ?? '',
        categoriaId: p.categoria?.id ?? null,
        condicion: (p.condicion as CondicionDto) ?? null,
        detalleCondicion: p.detalleCondicion ?? '',
        origenNuevo: p.condicion === 'Nuevo' ? (p.esMercanciaNueva ? 'mercancia' : 'sinUsar') : null,
        descripcion: p.descripcion ?? '',
        precioReferenciaCop: p.precioReferenciaCop ?? null,
        aceptaTrueke: p.aceptaTrueke ?? false,
        pesoEstimadoKg: p.pesoEstimadoKg ?? null,
        material: (p.material as MaterialDto | null) ?? null,
        campanaId: p.campanaId ?? null,
        municipioCodigo: p.municipioCodigo ?? CODIGO_BOGOTA,
        localidad: p.localidad ?? '',
      });
      this.municipioPrevio = p.municipioCodigo ?? CODIGO_BOGOTA;
      this.unidadesAlEditar.set(p.unidadesDisponibles ?? null);
      this.fotos.set((p.imagenes ?? []).map((url) => ({ clave: url, vista: urlPublica(url), url, progreso: 100 })));
      if (p.latitud != null && p.longitud != null && !p.coordenadasAproximadas) this.ubicacion.set([p.latitud, p.longitud]);
      this.pasoMaximo.set(PASOS.length - 1);
      this.paso.set(1);
    } catch (e) {
      this.avisos.error(mensajeDe(e));
      await this.router.navigate(['/mis-publicaciones']);
    } finally {
      this.cargandoEdicion.set(false);
    }
  }

  protected irA(i: number): void {
    if (i <= this.pasoMaximo()) {
      this.paso.set(i);
      this.enfocarPaso();
    }
  }

  protected anterior(): void {
    this.paso.update((p) => Math.max(0, p - 1));
    this.enfocarPaso();
  }

  protected siguiente(): void {
    if (!this.pasoValido(this.paso())) {
      this.enfocarError();
      return;
    }
    const nuevo = Math.min(PASOS.length - 1, this.paso() + 1);
    this.paso.set(nuevo);
    this.pasoMaximo.update((m) => Math.max(m, nuevo));
    this.enfocarPaso();
    window.scrollTo({ top: 0, behavior: desplazamiento() });
  }

  private pasoValido(paso: number): boolean {
    const c = this.form.controls;
    const marcar = (...ctrls: (typeof c)[keyof typeof c][]) => {
      ctrls.forEach((x) => x.markAsTouched());
      return ctrls.every((x) => x.valid);
    };
    switch (paso) {
      case 1:
        return marcar(c.titulo, c.categoriaId, c.condicion, c.origenNuevo, c.detalleCondicion, c.descripcion, c.unidades, c.precioReferenciaCop) && !this.higieneSinNuevo();
      case 3:
        return marcar(c.municipioCodigo, c.localidad);
      default:
        return true;
    }
  }

  protected elegir(e: Event): void {
    const input = e.target as HTMLInputElement;
    void this.agregar(Array.from(input.files ?? []));
    input.value = '';
  }

  protected soltar(e: DragEvent): void {
    e.preventDefault();
    this.arrastrando.set(false);
    void this.agregar(Array.from(e.dataTransfer?.files ?? []));
  }

  private async agregar(archivos: File[]): Promise<void> {
    const libres = this.config.maxImagenes() - this.fotos().length;
    if (archivos.length > libres) this.avisos.info(`Solo caben ${libres} fotos más.`);
    for (const original of archivos.slice(0, Math.max(0, libres))) {
      const clave = crypto.randomUUID();
      const vista = URL.createObjectURL(original);
      this.vistasLocales.add(vista);
      this.fotos.update((l) => [...l, { clave, vista, progreso: 0, local: true }]);
      try {
        const archivo = await comprimirImagen(original);
        const invalido = this.subidas.validar(archivo);
        if (invalido) throw new Error(invalido);
        this.subidas.subir(archivo).subscribe({
          next: (p) => this.actualizarFoto(clave, { progreso: p.progreso, url: p.url }),
          error: (err) => this.actualizarFoto(clave, { error: mensajeDe(err) === 'Ocurrió un error inesperado.' ? 'No se pudo subir' : mensajeDe(err) }),
        });
      } catch (err) {
        this.actualizarFoto(clave, { error: (err as Error).message || 'Archivo no válido' });
      }
    }
  }

  private actualizarFoto(clave: string, cambios: Partial<Foto>): void {
    this.fotos.update((l) => l.map((f) => (f.clave === clave ? { ...f, ...cambios } : f)));
  }

  protected quitar(i: number): void {
    this.fotos.update((l) => l.filter((_, j) => j !== i));
  }

  protected hacerPortada(i: number): void {
    this.fotos.update((l) => [l[i]!, ...l.filter((_, j) => j !== i)]);
  }

  protected usarMiUbicacion(): void {
    navigator.geolocation?.getCurrentPosition(
      (pos) => this.ubicacion.set([Number(pos.coords.latitude.toFixed(6)), Number(pos.coords.longitude.toFixed(6))]),
      () => this.avisos.error('No pudimos obtener tu ubicación', 'Revisa los permisos del navegador o marca el punto en el mapa.'),
      { timeout: 10_000 },
    );
  }

  protected async publicar(): Promise<void> {
    for (const p of [1, 3]) {
      if (!this.pasoValido(p)) {
        this.paso.set(p);
        return;
      }
    }
    const v = this.form.getRawValue();
    const u = this.ubicacion();
    const cuerpo: CrearPublicacionRequest = {
      titulo: v.titulo.trim(),
      descripcion: v.descripcion.trim(),
      categoriaId: v.categoriaId ?? undefined,
      modo: v.modo,
      condicion: v.condicion!,
      detalleCondicion: this.requiereDetalle() || v.detalleCondicion.trim() ? v.detalleCondicion.trim() || null : null,
      esMercanciaNueva: this.esMercancia(),
      municipioCodigo: v.municipioCodigo,
      localidad: v.localidad.trim(),
      precioReferenciaCop: v.modo === 'Donacion' ? null : v.precioReferenciaCop || null,
      aceptaTrueke: v.modo === 'Compra' && v.aceptaTrueke,
      // Solo al crear: al editar, las unidades se reponen o corrigen desde «Unidades y precio».
      ...(!this.id() && this.unidadesElegidas() > 0 ? { unidades: this.unidadesElegidas() } : {}),
      pesoEstimadoKg: v.pesoEstimadoKg || null,
      material: v.material ?? undefined,
      campanaId: v.campanaId,
      latitud: u?.[0] ?? null,
      longitud: u?.[1] ?? null,
      imagenes: this.fotosListas(),
      ...(this.paraNecesidad() ? { paraNecesidadId: this.paraNecesidad() } : {}),
    };
    this.enviando.set(true);
    this.error.set(null);
    try {
      const id = this.id();
      const p = await firstValueFrom(id ? this.api.editar(id, cuerpo) : this.api.crear(cuerpo));
      if (!id) {
        this.guardarBorrador = false;
        this.borrarBorrador();
      }
      this.avisos.exito(
        id ? 'Cambios guardados' : '¡Tu publicación ya está visible!',
        id ? undefined : cuerpo.paraNecesidadId ? 'Le avisamos a la fundación para que pueda pedírtela.' : 'Te avisaremos cuando alguien la solicite.',
      );
      await this.router.navigate(['/publicacion', p.id]);
    } catch (e) {
      const errores = erroresDeCampos(e);
      if (aplicarErroresServidor(this.form.controls, errores)) {
        this.paso.set(errores['localidad'] || errores['municipioCodigo'] ? 3 : 1);
      } else {
        this.error.set(mensajeDe(e));
      }
    } finally {
      this.enviando.set(false);
    }
  }
}
