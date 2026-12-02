import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ETIQUETA_ESTADO_SOLICITUD, infoOrigen, INFO_MODO, PUNTOS_VENTA_MERCANCIA_NUEVA, type ModoDto, type SolicitudDto } from '../../api/tipos';
import { precioBloqueado, puedeAjustar, puedeRebajar, textoUnidades, textoVenta, totalVenta } from '../../shared/existencias';
import { cop, CopPipe, FechaPipe, HacePipe } from '../../shared/pipes';
import { Avatar } from '../../shared/ui/avatar';
import { Estrellas } from '../../shared/ui/estrellas';
import { Icono } from '../../shared/ui/icono';
import { ImagenPublicacion } from '../../shared/ui/imagen-publicacion';
import { InsigniaModo } from '../../shared/ui/insignia-modo';

export type AccionSolicitud = 'aceptar' | 'contraofertar' | 'rechazar' | 'cancelar' | 'confirmar' | 'noConcretada' | 'calificar' | 'evidencias'
  | 'ajustar' | 'aceptarAjuste' | 'rechazarAjuste' | 'retirarAjuste';

@Component({
  selector: 'app-tarjeta-solicitud',
  imports: [RouterLink, Avatar, Icono, ImagenPublicacion, InsigniaModo, Estrellas, HacePipe, FechaPipe, CopPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let s = solicitud();
    <article class="tarjeta overflow-hidden">
      <header class="flex flex-wrap items-center justify-between gap-3 border-b border-borde px-5 py-3">
        <div class="flex min-w-0 items-center gap-2">
          <app-insignia-modo [modo]="s.modo" />
          <a [routerLink]="['/publicacion', s.publicacionId]" class="truncate font-display font-bold hover:underline">{{ s.publicacionTitulo }}</a>
        </div>
        <span [class]="estado().clase">{{ estado().texto }}</span>
      </header>

      <div class="grid grid-cols-1 gap-5 p-5 md:grid-cols-[1fr_auto]">
        <div class="min-w-0">
          <a [routerLink]="['/usuarios', otra()?.id]" class="inline-flex items-center gap-3">
            <app-avatar [nombre]="otra()?.nombre" [foto]="otra()?.fotoUrl" [tamano]="44" [verificado]="!!otra()?.verificado" />
            <span>
              <span class="block text-xs text-tenue">{{ s.soyDuenio ? 'Solicitado por' : 'Publicado por' }}</span>
              <span class="block font-semibold">{{ otra()?.nombre }}</span>
              @if (otra()?.calificacionPromedio) {
                <span class="flex items-center gap-1 text-xs text-tenue"><app-estrellas [valor]="otra()!.calificacionPromedio!" [tamano]="11" />({{ otra()?.totalCalificaciones }})</span>
              }
            </span>
          </a>
          <blockquote class="mt-4 rounded-2xl rounded-tl-sm bg-superficie-2 p-3 text-sm break-words whitespace-pre-line">{{ s.mensaje }}</blockquote>
          @if (s.ofrecidas?.length) {
            <p class="mt-3 text-xs font-semibold text-bosque-700 dark:text-bosque-200">{{ s.soyDuenio ? 'Te ofrece a cambio' : 'Ofreces a cambio' }}</p>
            <ul class="mt-1.5 grid gap-2">
              @for (o of s.ofrecidas; track o.id) {
                <li>
                  <a [routerLink]="['/publicacion', o.id]" class="flex items-center gap-3 rounded-2xl border-2 border-bosque-200 p-2 transition hover:border-bosque-400 dark:border-bosque-800"
                    [attr.aria-label]="(s.soyDuenio ? 'Te ofrece: ' : 'Ofreces: ') + o.titulo">
                    <app-imagen-publicacion class="size-12 shrink-0 rounded-xl" [src]="o.foto" [miniatura]="true" modo="Trueke" />
                    <span class="min-w-0">
                      <span class="block truncate font-semibold">{{ o.titulo }}</span>
                      <span class="block text-xs text-tenue">{{ origen(o) }}</span>
                    </span>
                    <app-icono nombre="derecha" [tamano]="16" class="ml-auto shrink-0 text-tenue" />
                  </a>
                </li>
              }
            </ul>
          }
          @if (s.modo === 'Trueke' && s.complementoCop) {
            <p class="mt-2 rounded-xl bg-sol-50 px-3 py-2 text-sm dark:bg-sol-500/10">
              <span class="font-semibold">Dinero para completar: <span class="tabular-nums">{{ s.complementoCop | cop }}</span></span>
              <span class="block">{{ textoComplemento() }}</span>
              <span class="block text-xs text-tenue">Se paga entre ustedes; Trueke no recibe ni guarda este dinero.</span>
            </p>
          }
          @if (s.modo === 'Trueke' && s.publicacionAceptaTrueke && s.precioPublicadoCop) {
            <p class="mt-2 text-xs text-tenue">Es una venta en {{ s.precioPublicadoCop | cop }} que también acepta trueke.</p>
          }
          @if (s.publicacionConExistencias && s.modo === 'Trueke') {
            <p class="mt-2 text-sm font-semibold" data-unidades-trueke>A cambio de {{ unidades(s.cantidad) }}.</p>
          }
          @if (s.modo === 'Compra' && s.publicacionConExistencias && s.precioPropuestoCop) {
            <div class="mt-3 rounded-2xl bg-superficie-2 p-3 text-sm" data-venta-unidades>
              <p class="text-tenue">{{ s.estado === 'Pendiente' ? (s.soyDuenio ? 'Te piden' : 'Pides') : 'Venta acordada' }}</p>
              <p class="font-display text-lg font-extrabold tabular-nums">{{ unidades(s.cantidad) }} × {{ s.precioPropuestoCop | cop }} = {{ total() | cop }}</p>
              @if (s.precioPublicadoCop && s.precioPublicadoCop !== s.precioPropuestoCop) {
                <p class="text-xs text-tenue">Hoy la publicación está en {{ s.precioPublicadoCop | cop }} por unidad.</p>
              }
            </div>
          } @else if (s.modo === 'Compra' && (s.precioPropuestoCop || s.precioPublicadoCop)) {
            <p class="mt-3 flex flex-wrap items-baseline gap-x-2 text-sm">
              <span class="text-tenue">{{ s.estado === 'Pendiente' ? 'Precio propuesto' : 'Precio acordado' }}</span>
              <span class="font-display text-xl font-extrabold tabular-nums">{{ s.precioPropuestoCop ?? s.precioPublicadoCop | cop }}</span>
              @if (s.precioPropuestoCop && s.precioPublicadoCop) {
                <span class="text-xs text-tenue line-through">{{ s.precioPublicadoCop | cop }}</span>
              }
            </p>
          }
          @if (negociacion(); as n) {
            <p class="mt-3 flex items-start gap-2 rounded-xl px-3 py-2 text-sm" [class]="n.meToca ? 'bg-sol-50 dark:bg-sol-500/10' : 'bg-superficie-2'">
              <app-icono [nombre]="n.meToca ? 'alerta' : 'reloj'" [tamano]="16" class="mt-0.5 shrink-0" [class]="n.meToca ? 'text-sol-600 dark:text-sol-300' : 'text-tenue'" />
              <span>{{ n.texto }}</span>
            </p>
          }
          <p class="mt-2 text-xs text-tenue">Enviada {{ s.fechaSolicitud | hace }}</p>
          @if (s.motivoRechazo) {
            <p class="mt-3 text-sm"><span class="font-semibold">Motivo:</span> {{ s.motivoRechazo }}</p>
          }
        </div>

        <!-- Línea de tiempo: en celular, los círculos y el texto de la etapa actual; desde sm, cada etapa con su texto -->
        <div class="md:w-56">
          <ol class="flex gap-4 text-xs md:flex-col md:gap-3" aria-label="Progreso del intercambio">
            @for (h of hitos(); track h.texto) {
              <li class="flex items-center gap-2" [class]="h.hecho ? 'text-tinta' : 'text-tenue'">
                <span class="grid size-6 shrink-0 place-items-center rounded-full" [class]="h.hecho ? 'bg-bosque-600 text-white' : 'border-2 border-borde'">
                  @if (h.hecho) {
                    <app-icono nombre="check" [tamano]="12" [grosor]="3" />
                  }
                </span>
                <span class="sr-only font-medium sm:not-sr-only">{{ h.texto }}{{ h.hecho ? '' : ' (pendiente)' }}</span>
              </li>
            }
          </ol>
          <p class="mt-2 text-xs font-medium sm:hidden" aria-hidden="true">Paso {{ pasoActual().numero }} de {{ hitos().length }} · {{ pasoActual().texto }}</p>
        </div>
      </div>

      @if (s.enEspera) {
        <div class="mx-5 mb-4 flex gap-2 rounded-2xl bg-sol-50 p-4 text-sm dark:bg-sol-500/10">
          <app-icono nombre="reloj" [tamano]="18" class="mt-0.5 shrink-0 text-sol-600 dark:text-sol-300" />
          <p>
            @if (s.publicacionConExistencias) {
              @if (s.soyDuenio) {
                Se agotaron las unidades por ahora. Esta solicitud espera: si repones unidades o se libera una venta, podrás aceptarla.
              } @else {
                <strong>Estás en lista de espera.</strong> Se agotaron las unidades por ahora; si el vendedor repone o se libera una venta, podrá elegirte. Puedes seguir conversando o retirar tu solicitud.
              }
            } @else if (s.soyDuenio) {
              Estás concretando esta publicación con otra persona. Si no se concreta, volverá al catálogo y podrás elegir a {{ otra()?.nombre }}.
            } @else {
              <strong>Estás en lista de espera.</strong> El dueño está concretando con otra persona; si no se da, podrá elegirte. Puedes seguir conversando o retirar tu solicitud.
            }
          </p>
        </div>
      } @else if (s.estado === 'Pendiente' && s.soyDuenio && s.meTocaResponder) {
        <p class="mx-5 mb-4 text-xs text-tenue">
          @if (s.publicacionConExistencias) {
            @if (rebajable()) {
              <strong class="text-tinta" data-ayuda-rebaja>¿Quieres dar un precio por cantidad? Cámbialo ahora, antes de aceptar.</strong>
              El comprador debe aceptar el cambio. El precio de tu publicación no cambia.
            }
            Al aceptar, se apartan {{ unidades(s.cantidad) }} para esta persona y la publicación sigue a la venta mientras queden unidades.
          } @else {
            Al aceptar, la publicación se reserva para esta persona y sale del catálogo. Si hay más interesados, quedan en lista de espera por si no se concreta.
          }
        </p>
      }

      @if (s.estado === 'Aceptada') {
        <div class="mx-5 mb-4 rounded-2xl bg-agua-50 p-4 text-sm dark:bg-agua-700/20">
          <p class="font-semibold text-agua-700 dark:text-agua-100">
            Coordinen la entrega por el chat y confirmen cuando {{ s.publicacionConExistencias && (s.cantidad ?? 1) > 1 ? 'las ' + unidades(s.cantidad) + ' cambien' : 'el objeto cambie' }} de manos.
          </p>
          <div class="mt-2 flex flex-wrap gap-x-5 gap-y-1 text-xs">
            <span class="flex items-center gap-1"><app-icono [nombre]="miConfirmacion() ? 'checkCirculo' : 'reloj'" [tamano]="14" />Tú: {{ miConfirmacion() ? 'confirmaste' : 'pendiente' }}</span>
            <span class="flex items-center gap-1"><app-icono [nombre]="suConfirmacion() ? 'checkCirculo' : 'reloj'" [tamano]="14" />{{ otra()?.nombre }}: {{ suConfirmacion() ? 'confirmó' : 'pendiente' }}</span>
          </div>
          @if (s.cierreAutomaticoUtc) {
            <p class="mt-2 text-xs text-tenue">Se cerrará automáticamente el {{ s.cierreAutomaticoUtc | fecha: true }} si nadie reporta un problema.</p>
          }
        </div>
      }

      @if (s.estado === 'Aceptada' && s.publicacionConExistencias) {
        @if (s.ajusteEnCurso) {
          <div class="mx-5 mb-4 rounded-2xl border-2 border-sol-300 bg-sol-50 p-4 text-sm dark:border-sol-500/40 dark:bg-sol-500/10" role="status" data-ajuste>
            <p class="font-semibold">{{ s.ajustePropuestoPorMi ? 'Propusiste ajustar la venta' : (otra()?.nombre ?? 'La otra persona') + ' propone ajustar la venta' }}</p>
            <p class="mt-1 font-display text-lg font-extrabold tabular-nums">{{ ajusteTexto() }}</p>
            <p class="text-xs text-tenue">Ahora: {{ ventaActual() }}.</p>
            <p class="mt-2 text-xs">
              @if (s.ajustePropuestoPorMi) {
                Esperando su respuesta. Hasta entonces no se puede confirmar la entrega.
              } @else {
                Acéptalo o recházalo. Hasta que respondas no se puede confirmar la entrega, y si lo aceptas las dos partes confirman la entrega de nuevo.
              }
            </p>
          </div>
        } @else if (s.ajustesRestantes) {
          <p class="mx-5 mb-4 text-xs text-tenue" data-ayuda-ajuste>{{ ayudaAjuste() }}</p>
        }
      }

      @if (acciones().length || s.conversacionId) {
        <footer class="flex flex-wrap justify-end gap-2 border-t border-borde bg-superficie-2/40 px-5 py-3">
          @if (s.conversacionId) {
            <a [routerLink]="['/mensajes', s.conversacionId]" class="btn btn-secundario btn-sm"><app-icono nombre="mensaje" [tamano]="14" />Abrir chat</a>
          }
          @for (a of acciones(); track a.accion) {
            <button type="button" class="btn btn-sm" [class]="a.clase" [disabled]="ocupado()" (click)="accion.emit(a.accion)">
              <app-icono [nombre]="a.icono" [tamano]="14" />{{ a.texto }}
            </button>
          }
        </footer>
      }
    </article>
  `,
})
export class TarjetaSolicitud {
  readonly solicitud = input.required<SolicitudDto>();
  readonly ocupado = input(false);
  readonly accion = output<AccionSolicitud>();
  protected readonly origen = (o: { condicion?: string | null; esMercanciaNueva?: boolean | null }) => infoOrigen(o).etiqueta;

  protected readonly unidades = textoUnidades;
  /** "5 unidades × $10.000 = $50.000": la venta como está acordada hoy. */
  protected readonly ventaActual = computed(() => textoVenta(this.solicitud().cantidad, this.solicitud().precioPropuestoCop));
  /** Lo que quedaría si se acepta el ajuste en curso (el precio es el mismo si el ajuste no lo cambia). */
  protected readonly ajusteTexto = computed(() => {
    const s = this.solicitud();
    return textoVenta(s.ajusteCantidad, s.ajustePrecioCop ?? s.precioPropuestoCop);
  });
  /** Cuándo y cómo se ajusta una venta aceptada: el precio solo hasta que alguien confirme la entrega. */
  protected readonly ayudaAjuste = computed(() => {
    const s = this.solicitud();
    if (!s.soyDuenio) return 'Si las unidades entregadas no son las acordadas, usa «Ajustar la venta» antes de confirmar la entrega.';
    return precioBloqueado(s)
      ? 'Con «Ajustar la venta» puedes cambiar las unidades. El precio ya no se puede cambiar: alguien confirmó la entrega.'
      : 'Con «Ajustar la venta» puedes cambiar las unidades y el precio hasta que alguien confirme la entrega. La otra persona debe aceptarlo.';
  });
  protected readonly total = computed(() => totalVenta(this.solicitud().precioPropuestoCop, this.solicitud().cantidad));
  /** El vendedor puede dar un precio por cantidad a esta venta (de varias unidades, mientras se negocia). */
  protected readonly rebajable = computed(() => puedeRebajar(this.solicitud()));
  protected readonly otra = computed(() => (this.solicitud().soyDuenio ? this.solicitud().solicitante : this.solicitud().propietario));
  /** Quién le paga a quién el dinero que completa el trueke (el sentido se guarda respecto de quien solicita). */
  protected readonly textoComplemento = computed(() => {
    const s = this.solicitud();
    const otra = this.otra()?.nombre ?? 'La otra persona';
    const loPagoYo = s.soyDuenio ? s.complementoLoPagaSolicitante === false : !!s.complementoLoPagaSolicitante;
    return loPagoYo ? `Tú le pagas a ${otra}.` : `${otra} te paga a ti.`;
  });
  protected readonly estado = computed(() =>
    this.solicitud().enEspera
      ? { texto: 'En lista de espera', clase: 'insignia-sol' }
      : (ETIQUETA_ESTADO_SOLICITUD[this.solicitud().estado ?? ''] ?? { texto: this.solicitud().estado ?? '', clase: 'insignia-neutra' }),
  );
  protected readonly miConfirmacion = computed(() =>
    this.solicitud().soyDuenio ? !!this.solicitud().confirmadaPorDuenio : !!this.solicitud().confirmadaPorSolicitante,
  );
  protected readonly suConfirmacion = computed(() =>
    this.solicitud().soyDuenio ? !!this.solicitud().confirmadaPorSolicitante : !!this.solicitud().confirmadaPorDuenio,
  );

  /** Una venta de mercancía nueva (con o sin varias unidades) da 1 Eco-Punto, no los 5 de una compra de segunda mano. */
  private readonly puntos = computed(() => {
    const s = this.solicitud();
    const esVentaDeMercancia = s.modo === 'Compra' && (s.publicacionEsMercanciaNueva || s.publicacionConExistencias);
    return esVentaDeMercancia ? PUNTOS_VENTA_MERCANCIA_NUEVA : (INFO_MODO[s.modo as ModoDto]?.puntos ?? 0);
  });

  protected readonly hitos = computed(() => {
    const e = this.solicitud().estado;
    const aceptada = e === 'Aceptada' || e === 'Completada';
    return [
      { texto: 'Solicitud enviada', hecho: true },
      { texto: 'Aceptada', hecho: aceptada },
      { texto: 'Entrega confirmada', hecho: e === 'Completada' || (aceptada && this.miConfirmacion() && this.suConfirmacion()) },
      { texto: `+${this.puntos()} Eco-Puntos`, hecho: e === 'Completada' },
    ];
  });

  /** La última etapa cumplida, para el resumen corto del celular. */
  protected readonly pasoActual = computed(() => {
    const h = this.hitos();
    const n = h.filter((x) => x.hecho).length;
    return { numero: n, texto: h[n - 1]?.texto ?? '' };
  });

  /** Quién debe responder mientras se negocia (no aplica en lista de espera: ahí nadie puede aceptar todavía). */
  protected readonly negociacion = computed(() => {
    const s = this.solicitud();
    if (s.estado !== 'Pendiente' || s.enEspera) return null;
    const n = s.contraofertas ?? 0;
    const ronda = n > 0 ? ` (contraoferta ${n} de ${n + (s.contraofertasRestantes ?? 0)})` : '';
    const nombre = this.otra()?.nombre ?? 'la otra persona';
    if (!s.meTocaResponder) return { meToca: false, texto: `Esperando la respuesta de ${nombre}${ronda}.` };
    if (n === 0) return null; // la primera propuesta al dueño ya se explica con el aviso de aceptar
    return {
      meToca: true,
      texto: `${nombre} te hizo una contraoferta${ronda}. Acéptala${s.contraofertasRestantes ? ', contraoferta' : ''} o retírate.`,
    };
  });

  protected readonly acciones = computed(() => {
    const s = this.solicitud();
    const lista: { accion: AccionSolicitud; texto: string; icono: string; clase: string }[] = [];
    if (s.estado === 'Pendiente') {
      lista.push(s.soyDuenio
        ? { accion: 'rechazar', texto: 'Rechazar', icono: 'x', clase: 'btn-fantasma' }
        : { accion: 'cancelar', texto: 'Retirar solicitud', icono: 'x', clase: 'btn-fantasma' });
      // Mientras se concreta con otra persona no se puede elegir a una segunda ni negociar.
      if (s.meTocaResponder && !s.enEspera) {
        // Con existencias: el vendedor ve "Aceptar por $X" y "Cambiar precio para esta venta" con el mismo peso (son dos decisiones
        // igual de válidas); quien compra solo puede cambiar las unidades.
        const porUnidades = !!s.publicacionConExistencias && s.modo === 'Compra';
        if (s.modo !== 'Donacion' && s.contraofertasRestantes)
          lista.push({
            accion: 'contraofertar', icono: 'repeat',
            texto: porUnidades ? (s.soyDuenio ? 'Cambiar precio para esta venta' : 'Cambiar unidades') : 'Contraofertar',
            clase: porUnidades && s.soyDuenio ? 'btn-primario' : 'btn-secundario',
          });
        lista.push(s.soyDuenio
          ? { accion: 'aceptar', texto: porUnidades ? `Aceptar por ${cop(this.total())}` : s.publicacionConExistencias ? 'Aceptar y apartar' : 'Aceptar y reservar', icono: 'check', clase: 'btn-primario' }
          : { accion: 'aceptar', texto: 'Aceptar contraoferta', icono: 'check', clase: 'btn-primario' });
      }
    }
    // Un ajuste de la venta en curso lo responde quien NO lo propuso (o lo retira quien lo propuso); mientras tanto no se confirma.
    if (s.estado === 'Aceptada' && s.ajusteEnCurso) {
      if (s.ajustePropuestoPorMi) lista.push({ accion: 'retirarAjuste', texto: 'Retirar mi ajuste', icono: 'x', clase: 'btn-fantasma' });
      else {
        lista.push({ accion: 'rechazarAjuste', texto: 'Rechazar ajuste', icono: 'x', clase: 'btn-fantasma' });
        lista.push({ accion: 'aceptarAjuste', texto: 'Aceptar ajuste', icono: 'check', clase: 'btn-primario' });
      }
    }
    if (puedeAjustar(s)) lista.push({ accion: 'ajustar', texto: 'Ajustar la venta', icono: 'repeat', clase: 'btn-secundario' });
    // Quien ya confirmó no puede desdecirse; quien no ha confirmado puede indicar que no se concretó.
    if (s.estado === 'Aceptada' && !this.miConfirmacion()) {
      lista.push({ accion: 'noConcretada', texto: 'No se concretó', icono: 'alerta', clase: 'btn-fantasma' });
      if (!s.ajusteEnCurso) lista.push({ accion: 'confirmar', texto: 'Confirmar entrega', icono: 'apreton', clase: 'btn-primario' });
    }
    if (s.evidencias) lista.push({ accion: 'evidencias', texto: s.evidencias === 1 ? 'Foto de la entrega' : `Fotos de la entrega (${s.evidencias})`, icono: 'camara', clase: 'btn-fantasma' });
    if (s.puedoCalificar) lista.push({ accion: 'calificar', texto: 'Calificar', icono: 'estrella', clase: 'btn-sol' });
    return lista;
  });
}
