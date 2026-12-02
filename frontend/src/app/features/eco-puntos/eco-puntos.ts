import { afterNextRender, ChangeDetectionStrategy, Component, computed, effect, inject, Injector, input, signal, untracked } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { catchError, firstValueFrom, of } from 'rxjs';
import { INFO_MODO, infoNivel, type ConceptoPagoDto, type IniciarPagoRequest, type ModoDto } from '../../api/tipos';
import { CatalogoApi } from '../../core/api/catalogo.api';
import { CuentaApi } from '../../core/api/cuenta.api';
import { AvisosService } from '../../core/avisos.service';
import { ConfigService } from '../../core/config.service';
import { mensajeDe } from '../../core/http/problema';
import { SesionService } from '../../core/sesion.service';
import { SubidasService } from '../../core/subidas.service';
import { CopPipe, FechaPipe, NumeroPipe } from '../../shared/pipes';
import { Icono } from '../../shared/ui/icono';
import { MedallasLogros } from '../../shared/ui/medallas-logros';
import { Modal } from '../../shared/ui/modal';
import { abrirCheckoutWompi, esOrigenLocal, urlCheckoutWompi, urlRetornoPago } from './wompi';
import { HistorialEcoPuntos } from './historial-eco-puntos';
import { Invitar } from './invitar';

type ConceptoPlan = 'Premium' | 'Empresa' | 'PremiumAnual' | 'EmpresaAnual';
/** Plan al que pertenece un concepto de pago (el anual es el mismo plan por 365 días). */
const planDe = (c: ConceptoPagoDto | string | null | undefined): 'Premium' | 'Empresa' | null =>
  c === 'Premium' || c === 'PremiumAnual' ? 'Premium' : c === 'Empresa' || c === 'EmpresaAnual' ? 'Empresa' : null;
const esAnual = (c: ConceptoPagoDto | null | undefined) => c === 'PremiumAnual' || c === 'EmpresaAnual';

interface Servicio {
  concepto: Exclude<ConceptoPagoDto, 'Recarga' | 'PremiumAnual' | 'EmpresaAnual'>;
  titulo: string;
  descripcion: string;
  icono: string;
  precio: number;
  extra: string;
  beneficios: string[];
  destacado?: boolean;
}

@Component({
  imports: [FormsModule, RouterLink, Icono, Modal, CopPipe, NumeroPipe, FechaPipe, HistorialEcoPuntos, Invitar, MedallasLogros],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <!-- Encabezado con saldo -->
    <section class="relative overflow-hidden bg-gradient-to-br from-sol-300 via-sol-400 to-sol-500 text-bosque-950">
      <svg class="absolute -top-20 -right-20 size-96 text-white/20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width=".8" aria-hidden="true">
        <circle cx="8" cy="8" r="6" /><path d="M18.09 10.37A6 6 0 1 1 10.34 18" /><path d="M7 6h1v4" />
      </svg>
      <div class="contenedor relative grid grid-cols-1 gap-8 py-12 lg:grid-cols-[1.2fr_1fr] lg:items-center">
        <div>
          <p class="insignia bg-bosque-950/10 text-bosque-950"><app-icono nombre="destello" [tamano]="12" />Moneda de la comunidad</p>
          <h1 class="mt-4 text-4xl font-extrabold text-bosque-950 sm:text-5xl">Eco-Puntos</h1>
          <p class="mt-3 max-w-xl text-lg text-bosque-950/80">
            Gana puntos cada vez que un objeto encuentra un nuevo hogar y úsalos para obtener descuentos en los servicios de la plataforma.
          </p>
        </div>
        @if (sesion.autenticado()) {
          <div class="rounded-[1.75rem] bg-bosque-950 p-6 text-white shadow-elevada">
            <p class="text-sm text-bosque-200">Tu saldo</p>
            <p class="mt-1 flex items-center gap-2 font-display text-5xl font-extrabold text-sol-300">
              <app-icono nombre="moneda" [tamano]="40" />{{ resumen.value()?.saldo ?? sesion.usuario()?.saldoEcoPuntos | numero }}
            </p>
            <dl class="mt-5 grid grid-cols-3 gap-3 text-center text-xs">
              <div class="rounded-xl bg-white/5 p-3"><dt class="text-bosque-200">Reputación</dt><dd class="mt-1 text-lg font-bold">{{ (resumen.value()?.reputacion ?? 0).toFixed(1) }}</dd></div>
              <div class="rounded-xl bg-white/5 p-3"><dt class="text-bosque-200">Canjes libres hoy</dt><dd class="mt-1 text-lg font-bold">{{ resumen.value()?.transaccionesConPuntosRestantes ?? '–' }}</dd></div>
              <div class="rounded-xl bg-white/5 p-3"><dt class="text-bosque-200">Cuenta</dt><dd class="mt-1 text-lg font-bold">{{ resumen.value()?.tipoCuenta ?? '–' }}</dd></div>
            </dl>
            @if (resumen.value()?.nivel; as n) {
              @let actual = infoNivel(n.nombre);
              <div class="mt-3 rounded-xl bg-white/5 p-4">
                <div class="flex items-baseline justify-between gap-3">
                  <p class="flex items-center gap-2 font-display text-lg font-bold">
                    <span class="text-2xl" aria-hidden="true">{{ actual.emoji }}</span>Nivel {{ actual.etiqueta }}
                  </p>
                  <p class="text-xs text-bosque-200">{{ n.puntosParticipacion | numero }} puntos ganados participando</p>
                </div>
                @if (n.siguienteNivel) {
                  <div
                    class="mt-3 h-2 overflow-hidden rounded-full bg-white/10"
                    role="progressbar"
                    [attr.aria-valuenow]="n.progreso"
                    aria-valuemin="0"
                    aria-valuemax="100"
                    [attr.aria-label]="'Progreso hacia el nivel ' + infoNivel(n.siguienteNivel).etiqueta"
                  >
                    <div class="h-full rounded-full bg-sol-300 motion-safe:transition-[width] motion-safe:duration-700" [style.width.%]="n.progreso"></div>
                  </div>
                  <p class="mt-2 text-xs text-bosque-200">
                    Te faltan {{ (n.puntosSiguienteNivel ?? 0) - (n.puntosParticipacion ?? 0) | numero }} para
                    {{ infoNivel(n.siguienteNivel).emoji }} {{ infoNivel(n.siguienteNivel).etiqueta }}
                  </p>
                } @else {
                  <p class="mt-2 text-xs text-bosque-200">Llegaste al nivel más alto. Gracias por cuidar la comunidad.</p>
                }
              </div>
            }
            @if (resumen.value()?.planVigenteHasta) {
              <p class="mt-3 text-xs text-bosque-200">Plan vigente hasta el {{ resumen.value()?.planVigenteHasta | fecha }} · {{ resumen.value()?.destacadosGratisRestantes }} destacados gratis</p>
            }
          </div>
        } @else {
          <div class="rounded-[1.75rem] bg-white/70 p-6 backdrop-blur">
            <p class="font-display text-xl font-bold">Empieza con {{ politica()?.puntosBienvenida ?? 10 }} Eco-Puntos de regalo</p>
            <p class="mt-1 text-sm text-bosque-950/70">Crea tu cuenta gratis y recibe puntos de bienvenida.</p>
            <a routerLink="/registro" class="btn btn-lg mt-4 bg-bosque-950 text-white hover:bg-bosque-900">Crear mi cuenta</a>
          </div>
        }
      </div>
    </section>

    @if (sesion.autenticado() && sesion.correoVerificado()) {
      <app-historial-eco-puntos [saldo]="resumen.value()?.saldo ?? null" />
    }

    <!-- Cómo ganar -->
    <section class="contenedor mt-14" aria-labelledby="titulo-ganar">
      <h2 id="titulo-ganar" class="titulo-seccion">Cómo ganar puntos</h2>
      <p class="mt-1 text-tenue">Los puntos de un intercambio se acreditan cuando ambas partes confirman la entrega.</p>
      <div class="mt-6 grid grid-cols-2 gap-3 md:grid-cols-4">
        <div class="tarjeta p-5">
          <app-icono nombre="regalo" [tamano]="28" class="text-sol-500" />
          <p class="mt-3 font-display text-3xl font-extrabold">+{{ politica()?.puntosBienvenida ?? 10 }}</p>
          <p class="text-sm text-tenue">Al confirmar tu correo</p>
        </div>
        @for (g of politica()?.ganancias ?? []; track g.modo) {
          <div class="tarjeta p-5">
            <app-icono [nombre]="iconoModo(g.modo)" [tamano]="28" class="text-bosque-600 dark:text-bosque-300" />
            <p class="mt-3 font-display text-3xl font-extrabold">+{{ g.puntos }}</p>
            <p class="text-sm text-tenue">Por cada {{ etiquetaModo(g.modo) }} · +{{ g.reputacion }} reputación</p>
          </div>
        }
      </div>
      @if (politica()?.puntosVentaMercanciaNueva; as puntosMercancia) {
        <p class="mt-3 max-w-prose text-sm text-tenue">
          Comprar o vender un producto nuevo (que no es de segunda mano) suma {{ puntosMercancia }} {{ puntosMercancia === 1 ? 'Eco-Punto' : 'Eco-Puntos' }}, porque no se reutiliza nada.
        </p>
      }
      @if (otrasFormas().length) {
        <h3 class="mt-8 font-display text-lg font-bold">Más formas de ganar</h3>
        <ul class="mt-3 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          @for (f of otrasFormas(); track f.titulo) {
            <li class="tarjeta p-5">
              <app-icono [nombre]="f.icono" [tamano]="28" class="text-bosque-600 dark:text-bosque-300" />
              <p class="mt-3 font-display text-3xl font-extrabold">{{ f.puntos }}</p>
              <p class="text-sm font-semibold">{{ f.titulo }}</p>
              <p class="mt-1 text-sm text-tenue">{{ f.detalle }}</p>
            </li>
          }
        </ul>
      }
      @if (politica(); as p) {
        <p class="mt-4 text-sm text-tenue">
          Ganas puntos en hasta {{ p.maxTransaccionesConPuntosPorDia }} intercambios al día, y con una misma persona una vez cada
          {{ p.diasEntreTransaccionesConPuntosMismaPareja }} días (así nadie puede inflar sus puntos con cuentas de amigos).
          La reputación máxima es {{ p.reputacionMaxima }}. Los Eco-Puntos no se convierten en dinero.
        </p>
        <p class="mt-2 text-sm text-tenue">
          <strong class="text-tinta">Invita a alguien: +{{ p.puntosInvitacion ?? 20 }}</strong> para cada uno cuando complete su primer intercambio.
        </p>
      }
      @if (sesion.autenticado()) {
        <div class="mt-6"><app-invitar /></div>
      }
      <p class="mt-2 text-sm"><a routerLink="/impacto" class="enlace">Mira lo que la comunidad ya ha hecho circular</a></p>
    </section>

    <!-- Niveles -->
    @if (politica()?.niveles?.length) {
      <section class="contenedor mt-14" aria-labelledby="titulo-niveles">
        <h2 id="titulo-niveles" class="titulo-seccion">Niveles</h2>
        <p class="mt-1 max-w-2xl text-tenue">
          Subes de nivel con los puntos que ganas participando. Recargar no sube de nivel y gastar tus puntos nunca te baja.
          El nivel es un reconocimiento: se ve en tu perfil y junto a tu nombre.
        </p>
        <ol class="mt-6 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
          @for (nv of politica()!.niveles!; track nv.nombre) {
            @let info = infoNivel(nv.nombre);
            @let esMio = resumen.value()?.nivel?.nombre === nv.nombre;
            <li
              class="tarjeta p-5"
              [class.ring-2]="esMio"
              [class.ring-bosque-500]="esMio"
              [attr.aria-current]="esMio ? 'step' : null"
            >
              <span class="text-3xl" aria-hidden="true">{{ info.emoji }}</span>
              <p class="mt-2 font-display text-lg font-bold">{{ info.etiqueta }}</p>
              <p class="text-sm text-tenue">{{ nv.puntosMinimos ? 'Desde ' + (nv.puntosMinimos | numero) + ' puntos' : 'Al empezar' }}</p>
              @if (esMio) {
                <p class="mt-2 text-xs font-semibold text-bosque-700 dark:text-bosque-300">Tu nivel</p>
              }
            </li>
          }
        </ol>
      </section>
    }

    <!-- Logros: solo reconocimiento; el perfil público muestra los obtenidos -->
    @if (logros.value()?.length) {
      <section id="logros" class="contenedor mt-14 scroll-mt-24" aria-labelledby="titulo-logros">
        <h2 id="titulo-logros" class="titulo-seccion">Tus logros</h2>
        <p class="mt-1 max-w-2xl text-tenue">
          Llevas {{ logrosObtenidos() }} de {{ logros.value()!.length }}. Los que consigues aparecen en tu perfil. Son un
          reconocimiento: no dan puntos ni descuentos, y solo cuentan los intercambios que te dieron Eco-Puntos.
        </p>
        <div class="mt-6"><app-medallas-logros [logros]="logros.value()" [progreso]="true" /></div>
      </section>
    }

    <!-- Usar puntos: impulsar -->
    <section class="contenedor mt-14" aria-labelledby="titulo-impulsar">
      <div class="tarjeta grid grid-cols-1 gap-6 p-6 sm:p-8 md:grid-cols-[auto_1fr] md:items-center">
        <span class="grid size-16 place-items-center rounded-2xl bg-sol-100 text-sol-600 dark:bg-sol-500/15"><app-icono nombre="cohete" [tamano]="32" /></span>
        <div>
          <h2 id="titulo-impulsar" class="titulo-seccion">Impulsa tus publicaciones con puntos</h2>
          <p class="mt-2 text-tenue">
            Por <strong>{{ politica()?.puntosImpulsar ?? 20 }} Eco-Puntos</strong> tu publicación vuelve al primer lugar de «Más recientes», justo después de las destacadas.
            Puedes hacerlo una vez cada {{ politica()?.horasEntreImpulsos ?? 24 }} horas por publicación, desde
            <a routerLink="/mis-publicaciones" class="enlace">Mis publicaciones</a>.
          </p>
        </div>
      </div>
    </section>

    <!-- Servicios -->
    <section class="contenedor mt-16" aria-labelledby="titulo-servicios">
      <h2 id="titulo-servicios" class="titulo-seccion">Servicios y planes</h2>
      <p class="mt-1 text-tenue">
        Publicar, intercambiar y donar es gratis: el plan Individual permite {{ politica()?.maxPublicacionesIndividual ?? 50 }} publicaciones activas.
        Tus Eco-Puntos valen {{ politica()?.copPorEcoPunto ?? 100 | cop }} cada uno en destacar y verificar: tú eliges cuántos usar al pagar.
      </p>
      @if (!ventas()) {
        <div id="lanzamiento" class="mt-5 scroll-mt-24 rounded-2xl border border-bosque-200 bg-bosque-50 p-4 text-sm dark:border-bosque-700/50 dark:bg-bosque-900/40" role="note">
          <p class="flex items-center gap-2 font-semibold text-bosque-800 dark:text-bosque-100">
            <app-icono nombre="regalo" [tamano]="18" />Durante el lanzamiento no cobramos dinero
          </p>
          <p class="mt-1 text-tenue">
            Los pagos en pesos y las recargas están pausados. Puedes destacar pagando el total con tus Eco-Puntos, verificar tu cuenta
            sin costo (el equipo revisa tu documento) y probar Premium gratis. Te avisaremos antes de activar los planes de pago.
          </p>
        </div>
      }
      @if (config.pagosDePrueba() && ventas()) {
        <div id="pagos-de-prueba" class="mt-5 scroll-mt-24 rounded-2xl border border-cielo-100 bg-cielo-50 p-4 text-sm dark:border-cielo-700/40 dark:bg-cielo-700/20" role="note">
          <p class="flex items-center gap-2 font-semibold text-cielo-700 dark:text-cielo-100">
            <app-icono nombre="info" [tamano]="18" />Pagos en modo de prueba: no se cobra dinero real
          </p>
          <p class="mt-1 text-tenue">
            Esta es una versión de demostración. Puedes comprar planes, verificaciones y recargas para conocer el flujo completo; los
            beneficios que obtengas son de prueba y se borrarán antes del lanzamiento. En el pago de Wompi usa estos datos:
          </p>
          <ul class="mt-2 space-y-1">
            <li>Tarjeta <strong>aprobada</strong>: <code>4242 4242 4242 4242</code>, cualquier fecha futura y cualquier CVC.</li>
            <li>Tarjeta <strong>rechazada</strong>: <code>4111 1111 1111 1111</code>, para ver qué pasa si un pago falla.</li>
          </ul>
        </div>
      }
      <div class="mt-6 grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
        @for (s of servicios(); track s.concepto) {
          @if (s.concepto === 'Destacar' || s.concepto === 'Verificar') {
          <article class="tarjeta relative flex flex-col p-6" [class.ring-2]="s.destacado" [class.ring-sol-400]="s.destacado">
            @if (s.destacado) {
              <span class="absolute -top-3 left-6 insignia bg-sol-400 text-bosque-950 shadow">Más popular</span>
            }
            <span class="grid size-12 place-items-center rounded-2xl bg-bosque-50 text-bosque-700 dark:bg-bosque-900 dark:text-bosque-200"><app-icono [nombre]="s.icono" [tamano]="24" /></span>
            <h3 class="mt-4 text-lg font-bold">{{ s.titulo }}</h3>
            <p class="mt-1 text-sm text-tenue">{{ s.descripcion }}</p>
            <p class="mt-4 font-display text-3xl font-extrabold" data-precio-servicio>
              @if (s.concepto === 'Verificar' && !ventas()) {
                Gratis<span class="text-sm font-medium text-tenue"> durante el lanzamiento</span>
              } @else {
                {{ s.precio | cop }}<span class="text-sm font-medium text-tenue">{{ s.extra }}</span>
              }
            </p>
            <ul class="mt-4 flex-1 space-y-2 text-sm">
              @for (b of s.beneficios; track b) {
                <li class="flex gap-2"><app-icono nombre="check" [tamano]="16" class="mt-0.5 shrink-0 text-bosque-600" />{{ b }}</li>
              }
            </ul>
            @if (planBloqueado(s.concepto); as otro) {
              <button type="button" class="btn btn-secundario mt-6 w-full" disabled aria-describedby="plan-bloqueado">Elegir plan</button>
              <p id="plan-bloqueado" class="mt-2 text-xs text-tenue">Tienes el plan {{ otro }} vigente hasta el {{ resumen.value()?.planVigenteHasta | fecha }}: podrás cambiar cuando venza.</p>
            } @else {
              <button type="button" class="btn mt-6 w-full" [class]="s.destacado ? 'btn-sol' : 'btn-primario'" (click)="abrirCompra(s.concepto)">
                {{ s.concepto === 'Destacar' ? (destacadosGratis() > 0 ? 'Usar un destacado gratis' : 'Destacar una publicación') : s.concepto === 'Verificar' ? 'Verificar mi cuenta' : planActual() === s.concepto ? 'Renovar plan' : 'Elegir plan' }}
              </button>
            }
          </article>
          }
        }
        <article class="tarjeta flex flex-col bg-gradient-to-br from-sol-50 to-superficie p-6 dark:from-sol-500/10">
          <span class="grid size-12 place-items-center rounded-2xl bg-sol-100 text-sol-700 dark:bg-sol-500/20 dark:text-sol-100"><app-icono nombre="corona" [tamano]="24" /></span>
          <h3 class="mt-4 text-lg font-bold">Premium y Negocio</h3>
          <p class="mt-1 flex-1 text-sm text-tenue">
            Destacados gratis cada 30 días, descuentos, más publicaciones y estadísticas.
            @if (resumen.value()?.pruebaPremiumDisponible) {
              <strong class="block pt-2 text-tinta">Prueba Premium {{ politica()?.diasPruebaPremium ?? 7 }} días gratis, sin tarjeta.</strong>
            }
          </p>
          <a routerLink="/planes" class="btn btn-sol mt-6 w-full">{{ planActual() ? 'Ver o renovar mi plan' : 'Ver planes' }}</a>
        </article>
      </div>
      @if (ventas()) {
      <p class="mt-4 text-xs text-tenue">
        Precios en pesos colombianos{{ politica()?.preciosIncluyenIva ? ', IVA (' + politica()?.ivaPorcentaje + ' %) incluido' : '' }}. Cada pago genera factura electrónica a
        "consumidor final"; si la quieres a tu nombre o al de tu empresa,
        <a routerLink="/cuenta/facturacion" [queryParams]="{ datos: 1 }" class="enlace">agrega tu cédula o NIT</a>. Los planes no se renuevan solos: te avisamos
        {{ politica()?.diasRecordatorioVencimiento ?? 3 }} días antes de que venzan y, si renuevas antes, los días se suman sin perder tus destacados gratis.
        Si el plan vence, tus publicaciones siguen activas, pero no puedes crear nuevas por encima del límite del plan Individual, y dejas de tener
        el descuento, la gráfica diaria, el nombre comercial y los destacados gratis. Tienes derecho de retracto dentro de los 5 días hábiles siguientes a la compra
        (<a routerLink="/cuenta/soporte" [queryParams]="{ tipo: 'Retracto' }" class="enlace">solicitarlo</a>).
      </p>
      }
    </section>

    <!-- Recargar (pausado durante el lanzamiento sin cobro) -->
    @if (ventas()) {
    <section class="contenedor mt-16" aria-labelledby="titulo-recarga">
      <div class="tarjeta grid grid-cols-1 gap-6 p-6 sm:p-8 lg:grid-cols-2 lg:items-center">
        <div>
          <h2 id="titulo-recarga" class="titulo-seccion">Recarga Eco-Puntos</h2>
          <p class="mt-2 text-tenue">
            {{ politica()?.copPorEcoPunto ?? 100 | cop }} = 1 Eco-Punto. Úsalos para impulsar tus publicaciones ({{ politica()?.puntosImpulsar ?? 20 }} puntos cada vez)
            o para alcanzar un escalón de descuento. El pago se procesa de forma segura con Wompi (tarjeta, PSE, Nequi o Bancolombia, según los medios activos).
          </p>
        </div>
        <form class="space-y-4" (ngSubmit)="recargar()">
          @if (paquetes().length) {
            <div role="radiogroup" aria-label="Paquete de recarga" class="grid grid-cols-1 gap-3 sm:grid-cols-3">
              @for (q of paquetes(); track q.montoCop; let i = $index) {
                <button type="button" role="radio" class="relative rounded-2xl border-2 p-4 text-left transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sol-400 motion-reduce:transition-none"
                  [class]="paqueteElegido()?.montoCop === q.montoCop ? 'border-bosque-500 bg-bosque-50/60 dark:bg-bosque-900/30' : 'border-borde hover:border-bosque-300'"
                  [attr.aria-checked]="paqueteElegido()?.montoCop === q.montoCop" [attr.tabindex]="paqueteElegido()?.montoCop === q.montoCop || (!paqueteElegido() && i === 0) ? 0 : -1"
                  (click)="elegirPaquete(q.montoCop ?? 0)" (keydown)="teclaPaquete($event, i)">
                  @if (q.montoCop === masElegido()) {
                    <span class="absolute -top-2.5 right-3 insignia bg-sol-400 text-bosque-950 shadow">Más elegido</span>
                  }
                  <span class="block font-display text-2xl font-extrabold">{{ q.montoCop | cop }}</span>
                  <span class="mt-1 block text-sm text-tenue">{{ q.puntos | numero }} Eco-Puntos + {{ q.bono | numero }} de bono</span>
                </button>
              }
            </div>
          }
          <div class="campo">
            <label for="monto" class="etiqueta">Otro monto en pesos <span class="font-normal text-tenue">· Sin bono</span></label>
            <input id="monto" name="monto" type="number" inputmode="numeric" class="entrada text-lg" [min]="politica()?.recargaMinimaCop ?? 0" [max]="politica()?.recargaMaximaCop ?? 0" step="100" [(ngModel)]="montoRecarga" />
            <p class="ayuda">
              Entre {{ politica()?.recargaMinimaCop | cop }} y {{ politica()?.recargaMaximaCop | cop }} · recibes
              <strong class="text-sol-600 dark:text-sol-300">{{ puntosRecarga() | numero }}@if (bonoRecarga() > 0) { + {{ bonoRecarga() | numero }} de bono } Eco-Puntos</strong>
            </p>
          </div>
          <button type="submit" class="btn btn-sol btn-lg w-full sm:w-auto" [disabled]="!montoValido() || pagando()"><app-icono nombre="billetera" [tamano]="18" />Recargar {{ montoRecarga() ?? 0 | cop }}</button>
        </form>
      </div>
    </section>
    }

    <!-- Confirmar compra -->
    <app-modal [(abierto)]="compraAbierta" [titulo]="tituloCompra()" subtitulo="Revisa el detalle antes de pagar.">
      <div class="space-y-5">
        @if (conceptoCompra() === 'Destacar') {
          <div class="campo">
            <label for="pub-destacar" class="etiqueta">¿Qué publicación quieres destacar?</label>
            <select id="pub-destacar" class="entrada" [(ngModel)]="publicacionId">
              <option value="">Elige una publicación disponible</option>
              @for (p of disponibles(); track p.id) {
                <option [value]="p.id">{{ p.titulo }}</option>
              }
            </select>
            @if (!disponibles().length) {
              <p class="ayuda">No tienes publicaciones disponibles. <a routerLink="/publicar" class="enlace">Publica algo</a>.</p>
            }
          </div>
          @if (usaGratis()) {
            <p class="flex items-start gap-2 rounded-2xl bg-bosque-50 p-4 text-sm dark:bg-bosque-900/40">
              <app-icono nombre="regalo" [tamano]="18" class="mt-0.5 shrink-0 text-bosque-700 dark:text-bosque-300" />
              <span>
                Te {{ destacadosGratis() === 1 ? 'queda 1 destacado gratis' : 'quedan ' + destacadosGratis() + ' destacados gratis' }} de tu plan: no pagas nada.
                @if (resumen.value()?.proximaRecargaDestacadosUtc; as proxima) {
                  <span class="block text-tenue">El cupo se repone el {{ proxima | fecha }}.</span>
                }
              </span>
            </p>
          }
        }
        @if (conceptoCompra() === 'Verificar') {
          <div class="campo">
            <span class="etiqueta">Documento de identidad</span>
            @if (config.subidasHabilitadas()) {
              <label class="flex cursor-pointer items-center gap-3 rounded-2xl border-2 border-dashed border-borde p-4 hover:border-bosque-300">
                <app-icono [nombre]="documentoUrl() ? 'checkCirculo' : 'subir'" [class]="documentoUrl() ? 'text-bosque-600' : 'text-tenue'" />
                <span class="text-sm">{{ subiendoDocumento() ? 'Subiendo…' : documentoUrl() ? 'Documento cargado. Toca para cambiarlo.' : 'Sube una foto o PDF de tu cédula' }}</span>
                <input type="file" class="sr-only" accept="application/pdf,image/jpeg,image/png,image/webp" (change)="subirDocumento($event)" />
              </label>
              <p class="ayuda">
                Es un dato sensible y entregarlo es voluntario: solo lo ve el equipo de moderación para verificar tu identidad y se
                elimina al resolver la solicitud. <a routerLink="/privacidad" fragment="seccion-4" class="enlace" target="_blank">Cómo lo tratamos<span class="sr-only"> (abre otra pestaña)</span></a>
              </p>
            } @else {
              <p class="rounded-xl bg-sol-50 p-3 text-sm dark:bg-sol-500/10">La carga de documentos no está disponible en este momento.</p>
            }
          </div>
        }

        @if (conceptoCompra() === 'Recarga') {
          <dl class="space-y-2 rounded-2xl bg-superficie-2 p-4 text-sm">
            <div class="flex justify-between">
              <dt>Eco-Puntos que recibes</dt>
              <dd>
                @if (bonoRecarga() > 0) {
                  {{ puntosRecarga() | numero }} + {{ bonoRecarga() | numero }} de bono = {{ puntosRecarga() + bonoRecarga() | numero }}
                } @else {
                  {{ puntosRecarga() | numero }}
                }
              </dd>
            </div>
            @if (politica()?.preciosIncluyenIva) {
              <div class="flex justify-between text-tenue"><dt>IVA incluido</dt><dd>{{ ivaDe(montoRecarga() ?? 0) | cop }}</dd></div>
            }
            <div class="flex justify-between border-t border-borde pt-2 text-base font-bold"><dt>Total</dt><dd>{{ montoRecarga() | cop }}</dd></div>
          </dl>
        } @else if (esPlan() && !ventas()) {
          <p class="rounded-2xl bg-bosque-50 p-4 text-sm dark:bg-bosque-900/40">
            Durante el lanzamiento los planes de pago están pausados. Mientras tanto puedes
            <a routerLink="/planes" class="enlace">probar Premium gratis</a>.
          </p>
        } @else if (esPlan()) {
          <dl class="space-y-2 rounded-2xl bg-superficie-2 p-4 text-sm">
            <div class="flex justify-between"><dt>{{ tituloCompra() }} · {{ duracionPlan() }} días</dt><dd>{{ precioPlan() | cop }}</dd></div>
            @if (politica()?.preciosIncluyenIva) {
              <div class="flex justify-between text-tenue"><dt>IVA incluido</dt><dd>{{ ivaDe(precioPlan()) | cop }}</dd></div>
            }
            <div class="flex justify-between border-t border-borde pt-2 text-base font-bold"><dt>Total</dt><dd>{{ precioPlan() | cop }}</dd></div>
          </dl>
          @if (planActual() === planDe(conceptoCompra())) {
            <p class="text-sm text-tenue">Tu plan vence el {{ resumen.value()?.planVigenteHasta | fecha }}: los {{ duracionPlan() }} días se suman a partir de esa fecha.</p>
          }
        } @else if (usaGratis()) {
        } @else if (verificacionGratis()) {
          <p class="rounded-2xl border border-bosque-200 bg-bosque-50 p-4 text-sm dark:border-bosque-700/50 dark:bg-bosque-900/40" data-verificacion-gratis>
            <strong>Sin costo durante el lanzamiento.</strong> No pagas ni usas Eco-Puntos: el equipo revisa tu documento y te avisa el resultado.
          </p>
        } @else if (cotizacion.value(); as c) {
          <fieldset class="space-y-3 rounded-2xl border border-borde p-4">
            <legend class="px-1 text-sm font-semibold">Usar mis Eco-Puntos <span class="font-normal text-tenue">· tienes {{ c.saldoEcoPuntos | numero }} · 1 punto = {{ copPorPunto() | cop }}</span></legend>
            @if (limiteParcial() > 0 || puedeCubrirTodo()) {
              @if (ventas() && !cubreTodo() && limiteParcial() > 0) {
                <label for="puntos-usar" class="flex items-center justify-between text-sm">
                  <span>Puntos a usar</span><strong class="tabular-nums">{{ puntosAUsar() | numero }}</strong>
                </label>
                <input id="puntos-usar" type="range" class="w-full accent-bosque-600" min="0" [max]="limiteParcial()" step="1"
                  [value]="puntosAUsar()" (input)="puntosAUsar.set(+$any($event.target).value)"
                  [attr.aria-valuetext]="puntosAUsar() + ' puntos, pagas ' + (totalConPuntos() | cop)" />
              }
              <div class="flex flex-wrap gap-2">
                @if (puedeCubrirTodo()) {
                  <button type="button" class="btn btn-sm" [class]="cubreTodo() ? 'btn-sol' : 'btn-secundario'" [attr.aria-pressed]="cubreTodo()"
                    (click)="puntosAUsar.set(cubreTodo() ? 0 : c.puntosParaCubrirTodo ?? 0)">
                    <app-icono nombre="moneda" [tamano]="16" />Pagar todo con {{ c.puntosParaCubrirTodo | numero }} Eco-Puntos
                  </button>
                }
                @if (puntosAUsar() > 0) {
                  <button type="button" class="btn btn-fantasma btn-sm" (click)="puntosAUsar.set(0)">No usar puntos</button>
                }
              </div>
              @if (!puedeCubrirTodo() && ventas()) {
                <p class="text-xs text-tenue">Con {{ c.puntosParaCubrirTodo | numero }} Eco-Puntos lo pagas completo. Si usas una parte, quedan al menos {{ politica()?.minimoCobroCop | cop }} por pagar.</p>
              }
            } @else if (ventas()) {
              <p class="text-sm text-tenue">Aún no tienes Eco-Puntos suficientes. Los ganas al completar intercambios o con una recarga.</p>
            }
            @if (!ventas() && !puedeCubrirTodo()) {
              <p class="text-sm text-tenue">
                Durante el lanzamiento solo se paga con Eco-Puntos: necesitas {{ c.puntosParaCubrirTodo | numero }} y tienes {{ c.saldoEcoPuntos | numero }}.
                Los ganas al completar intercambios.
              </p>
            }
          </fieldset>
          <dl class="space-y-2 rounded-2xl bg-superficie-2 p-4 text-sm">
            <div class="flex justify-between"><dt>Precio</dt><dd>{{ c.precioBaseCop | cop }}</dd></div>
            @if (c.descuentoPorcentaje) {
              <div class="flex justify-between text-bosque-700 dark:text-bosque-300">
                <dt>Descuento de tu plan ({{ c.descuentoPorcentaje }}%)</dt>
                <dd>−{{ (c.precioBaseCop ?? 0) - (c.precioConPlanCop ?? 0) | cop }}</dd>
              </div>
            }
            @if (puntosAUsar() > 0) {
              <div class="flex justify-between text-bosque-700 dark:text-bosque-300">
                <dt>{{ puntosAUsar() | numero }} Eco-Puntos</dt>
                <dd>−{{ (c.precioConPlanCop ?? 0) - totalConPuntos() | cop }}</dd>
              </div>
            }
            @if (totalConPuntos() > 0 && politica()?.preciosIncluyenIva) {
              <div class="flex justify-between text-tenue"><dt>IVA incluido</dt><dd>{{ ivaDe(totalConPuntos()) | cop }}</dd></div>
            }
            <div class="flex justify-between border-t border-borde pt-2 text-base font-bold"><dt>Total</dt><dd>{{ totalConPuntos() | cop }}</dd></div>
          </dl>
          @if (cubreTodo()) {
            <p class="text-sm text-tenue">Se paga del todo con Eco-Puntos: se aplica al instante, sin pasarela ni factura (no hay cobro en pesos).</p>
          }
        } @else if (cotizacion.isLoading()) {
          <div class="esqueleto h-28"></div>
        }
        <!-- Factura: se elige en cada pago y queda registrado (evidencia ante reclamos) -->
        <fieldset class="space-y-2" [hidden]="usaGratis() || cubreTodo() || verificacionGratis()">
          <legend class="etiqueta">¿A nombre de quién emitimos la factura electrónica?</legend>
          <label class="flex cursor-pointer items-start gap-3 rounded-2xl border-2 p-3 transition"
            [class]="facturaANombre() === true ? 'border-bosque-500 bg-bosque-50/60 dark:bg-bosque-900/30' : 'border-borde hover:border-bosque-300'">
            <input type="radio" name="factura" class="mt-1" [checked]="facturaANombre() === true" (change)="facturaANombre.set(true)" />
            <span class="min-w-0 text-sm">
              <strong class="block">A mi nombre</strong>
              @if (datosFactura.value()?.completos) {
                <span class="block break-words text-tenue">{{ datosFactura.value()?.nombre }} · {{ datosFactura.value()?.tipoDocumento }} {{ datosFactura.value()?.documento }}</span>
                <a routerLink="/cuenta/facturacion" [queryParams]="{ datos: 1 }" class="enlace text-xs">Revisar mis datos</a>
              } @else {
                <span class="block text-tenue">Necesitas tus datos completos: documento, nombre, correo, dirección y municipio (los exige la DIAN).</span>
              }
            </span>
          </label>
          @if (facturaANombre() === true && !datosFactura.value()?.completos && !datosFactura.isLoading()) {
            <p class="rounded-xl bg-sol-50 p-3 text-sm dark:bg-sol-500/10">
              Aún no tienes tus datos de facturación completos.
              <a routerLink="/cuenta/facturacion" [queryParams]="{ datos: 1 }" class="enlace">Completarlos ahora</a> y vuelve a esta compra.
            </p>
          }
          <label class="flex cursor-pointer items-start gap-3 rounded-2xl border-2 p-3 transition"
            [class]="facturaANombre() === false ? 'border-bosque-500 bg-bosque-50/60 dark:bg-bosque-900/30' : 'border-borde hover:border-bosque-300'">
            <input type="radio" name="factura" class="mt-1" [checked]="facturaANombre() === false" (change)="facturaANombre.set(false)" />
            <span class="text-sm"><strong class="block">Consumidor final</strong><span class="text-tenue">La factura sale sin tu nombre ni tu documento.</span></span>
          </label>
          @if (facturaANombre() === false) {
            <label class="flex items-start gap-2 px-1 text-sm">
              <input type="checkbox" class="mt-1" [checked]="aceptoConsumidorFinal()" (change)="aceptoConsumidorFinal.set($any($event.target).checked)" />
              <span>Entiendo y acepto que la factura se emita a <strong>consumidor final</strong>. Esta elección queda registrada con la fecha y la hora.</span>
            </label>
          }
        </fieldset>
        <p class="text-xs text-tenue" [hidden]="usaGratis() || cubreTodo() || verificacionGratis()">
          Al pagar aceptas los <a routerLink="/terminos" class="enlace" target="_blank">términos<span class="sr-only"> (abre otra pestaña)</span></a>.
          Tienes 5 días hábiles para retractarte si el servicio aún no ha comenzado
          (<a routerLink="/terminos" fragment="retracto" class="enlace" target="_blank">retracto y reversión<span class="sr-only"> (abre otra pestaña)</span></a>).
        </p>
        @if (errorCompra()) {
          <p class="error-campo" role="alert">{{ errorCompra() }}</p>
        }
      </div>
      <div pie class="flex justify-end gap-2 border-t border-borde p-4">
        <button type="button" class="btn btn-fantasma" (click)="compraAbierta.set(false)">Cancelar</button>
        @if (usaGratis()) {
          <button type="button" class="btn btn-sol" [disabled]="!publicacionId() || pagando()" (click)="destacarGratis()">
            <app-icono nombre="destello" [tamano]="16" />{{ pagando() ? 'Destacando…' : 'Destacar gratis' }}
          </button>
        } @else {
          <button type="button" class="btn btn-primario" [disabled]="!compraLista() || pagando()" (click)="pagar()">
            @if (verificacionGratis()) {
              <app-icono nombre="verificado" [tamano]="16" />{{ pagando() ? 'Enviando…' : 'Enviar a revisión' }}
            } @else if (cubreTodo()) {
              <app-icono nombre="moneda" [tamano]="16" />{{ pagando() ? 'Aplicando…' : 'Usar ' + puntosAUsar() + ' Eco-Puntos' }}
            } @else {
              <app-icono nombre="candado" [tamano]="16" />{{ pagando() ? 'Procesando…' : 'Ir a pagar' }}
            }
          </button>
        }
      </div>
    </app-modal>
  `,
})
export default class EcoPuntos {
  private readonly api = inject(CuentaApi);
  private readonly catalogo = inject(CatalogoApi);
  private readonly subidas = inject(SubidasService);
  private readonly avisos = inject(AvisosService);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  protected readonly sesion = inject(SesionService);
  protected readonly config = inject(ConfigService);
  /** false = lanzamiento sin cobro: sin recargas ni pagos en pesos; Destacar y Verificar solo con Eco-Puntos al 100 %. */
  protected readonly ventas = this.config.ventasHabilitadas;

  /** `?destacar=<id>` llega desde el detalle de una publicación propia. */
  readonly destacar = input<string>();
  /** `?plan=Premium|Empresa` llega desde la página de planes: abre la compra de ese plan. */
  readonly plan = input<string>();
  /** `?periodo=anual` (con `?plan=`): la compra es del plan anual. */
  readonly periodo = input<string>();
  protected readonly planDe = planDe;
  protected readonly infoNivel = infoNivel;

  protected readonly politica = toSignal(this.api.politica$.pipe(catchError(() => of(null))));
  /** Formas de ganar además de los intercambios, leídas en vivo de la política (si el servidor no las trae, no se muestran). */
  protected readonly otrasFormas = computed(() => {
    const p = this.politica();
    if (!p) return [];
    const formas = [
      {
        icono: 'usuario', puntos: `+${p.puntosPerfilCompleto ?? 0}`, titulo: 'Perfil completo', valor: p.puntosPerfilCompleto,
        detalle: 'Una vez: con tu foto, tu correo confirmado y tu localidad.',
      },
      {
        icono: 'paquete', puntos: `+${p.puntosPrimeraPublicacion ?? 0}`, titulo: 'Tu primera publicación', valor: p.puntosPrimeraPublicacion,
        detalle: `Una vez: cuando lleva ${p.horasPrimeraPublicacionActiva ?? 24} h publicada o cuando la intercambias, lo que pase primero.`,
      },
      {
        icono: 'estrella', puntos: `+${p.puntosCalificacionCincoEstrellas ?? 0} / +${p.puntosCalificacionCuatroEstrellas ?? 0}`,
        titulo: 'Te califican con 5★ / 4★', valor: p.puntosCalificacionCincoEstrellas,
        detalle: `Por intercambios completados: una por persona cada ${p.diasEntreCalificacionesMismaPareja ?? 30} días y hasta ${p.maxTransaccionesConPuntosPorDia} al día.`,
      },
      {
        icono: 'escudo', puntos: `+${p.puntosDenunciaConfirmada ?? 0}`, titulo: 'Denuncia confirmada', valor: p.puntosDenunciaConfirmada,
        detalle: `Si un moderador confirma tu denuncia (hasta ${p.maxDenunciasRecompensadasPorCiclo ?? 3} cada ${p.diasCicloDenuncias ?? 30} días). Nadie sabe que fuiste tú.`,
      },
    ];
    return formas.filter((f) => (f.valor ?? 0) > 0);
  });
  protected readonly resumen = rxResource({
    params: () => (this.sesion.autenticado() ? true : undefined),
    stream: () => this.api.resumenPuntos(),
  });
  protected readonly logros = rxResource({
    params: () => (this.sesion.autenticado() ? true : undefined),
    stream: () => this.api.logros(),
  });
  protected readonly logrosObtenidos = computed(() => (this.logros.value() ?? []).filter((l) => l.obtenido).length);
  private readonly mias = rxResource({
    params: () => (this.sesion.autenticado() && this.conceptoCompra() === 'Destacar' ? true : undefined),
    stream: () => this.catalogo.mias(),
  });
  protected readonly disponibles = computed(() => (this.mias.value() ?? []).filter((p) => p.estado === 'Disponible' && !p.destacada));

  protected readonly servicios = computed<Servicio[]>(() => {
    const p = this.politica();
    const enPuntos = (puntos?: number) =>
      this.ventas() ? `Págalo con ${puntos ?? 0} Eco-Puntos o combínalos con pesos` : `Págalo con ${puntos ?? 0} Eco-Puntos`;
    return [
      {
        concepto: 'Destacar',
        titulo: 'Destacar publicación',
        descripcion: 'Aparece primero en el catálogo y llega a más vecinos.',
        icono: 'destello',
        precio: p?.precioDestacarCop ?? 5000,
        extra: '',
        beneficios: [
          `Primera en el catálogo durante ${p?.duracionDestacadoDias ?? 7} días, con cualquier orden`,
          'Primera en «Cerca de mí» y en tu perfil, con pin especial en el mapa',
          'En la vitrina de destacadas de tu zona',
          enPuntos(p?.puntosDestacar),
        ],
      },
      {
        concepto: 'Verificar',
        titulo: 'Cuenta verificada',
        descripcion: 'Muestra la insignia de verificación y genera más confianza.',
        icono: 'verificado',
        precio: p?.precioVerificarCop ?? 20000,
        extra: ' pago único',
        beneficios: [
          'Insignia visible en tu perfil y en tus publicaciones',
          'Apareces en el filtro de verificados',
          this.ventas() ? enPuntos(p?.puntosVerificar) : 'Sin costo: el equipo revisa tu documento',
        ],
      },
      {
        concepto: 'Premium',
        titulo: 'Premium',
        descripcion: 'Para quienes intercambian seguido.',
        icono: 'corona',
        precio: p?.precioPremiumCop ?? 15000,
        extra: ' / mes',
        beneficios: [
          `${p?.destacadosGratisPremium ?? 3} destacados gratis cada ${p?.diasCicloDestacadosGratis || 30} días (no se acumulan)`,
          `${p?.descuentoPremiumPorcentaje ?? 15}% de descuento adicional en destacar y verificar`,
          `Hasta ${p?.maxPublicacionesPremium ?? 150} publicaciones activas`,
          'Gráfica diaria de vistas de tus publicaciones',
          'Insignia Premium en tu perfil',
        ],
        destacado: true,
      },
      {
        concepto: 'Empresa',
        titulo: 'Negocio',
        descripcion: 'Para tiendas de segunda mano, reparadores, fundaciones y emprendimientos circulares.',
        icono: 'edificio',
        precio: p?.precioEmpresaCop ?? 50000,
        extra: ' / mes',
        beneficios: [
          `${p?.destacadosGratisEmpresa ?? 10} destacados gratis cada ${p?.diasCicloDestacadosGratis || 30} días (no se acumulan)`,
          `${p?.descuentoEmpresaPorcentaje ?? 20}% de descuento adicional en destacar y verificar`,
          `Hasta ${p?.maxPublicacionesEmpresa ?? 1000} publicaciones activas`,
          'Vitrina pública, nombre comercial y sello «Negocio verificado» cuando revisamos tu NIT',
          'Vende sin el límite de artículos para cuentas sin verificar',
          'Gráfica diaria de vistas y factura a nombre de tu empresa',
        ],
      },
    ];
  });

  protected readonly planActual = computed(() => {
    return planDe(this.resumen.value()?.tipoCuenta);
  });
  /** Con un plan vigente no se puede tomar el otro hasta que venza (regla del backend): se explica en vez de fallar al pagar. */
  protected planBloqueado(concepto: ConceptoPagoDto): string | null {
    const actual = this.planActual();
    const plan = planDe(concepto);
    return actual && plan && plan !== actual ? actual : null;
  }
  protected readonly destacadosGratis = computed(() => this.resumen.value()?.destacadosGratisRestantes ?? 0);
  protected readonly usaGratis = computed(() => this.conceptoCompra() === 'Destacar' && this.destacadosGratis() > 0);
  /** Lanzamiento sin cobro: verificar la cuenta no cuesta nada; el control es la revisión manual del documento. */
  protected readonly verificacionGratis = computed(() => this.conceptoCompra() === 'Verificar' && !this.ventas());

  /** Eco-Puntos que la persona eligió usar en Destacar o Verificar (nunca se canjean solos). */
  protected readonly puntosAUsar = signal(0);
  protected readonly copPorPunto = computed(() => this.politica()?.copPorEcoPunto ?? 100);
  /** Uso parcial: deja al menos el cobro mínimo de la pasarela. */
  protected readonly limiteParcial = computed(() => {
    const c = this.cotizacion.value();
    if (!c) return 0;
    const maxParcial = Math.max(0, Math.floor(((c.precioConPlanCop ?? 0) - (this.politica()?.minimoCobroCop ?? 0)) / this.copPorPunto()));
    return Math.min(c.saldoEcoPuntos ?? 0, maxParcial);
  });
  protected readonly puedeCubrirTodo = computed(() => {
    const c = this.cotizacion.value();
    return !!c && (c.saldoEcoPuntos ?? 0) >= (c.puntosParaCubrirTodo ?? Infinity);
  });
  protected readonly cubreTodo = computed(() => {
    const c = this.cotizacion.value();
    return !!c && this.puntosAUsar() > 0 && this.puntosAUsar() === c.puntosParaCubrirTodo;
  });
  protected readonly totalConPuntos = computed(() => {
    const c = this.cotizacion.value();
    if (!c) return 0;
    return this.cubreTodo() ? 0 : Math.max(0, (c.precioConPlanCop ?? 0) - this.puntosAUsar() * this.copPorPunto());
  });
  protected readonly esPlan = computed(() => planDe(this.conceptoCompra()) !== null);
  protected readonly precioPlan = computed(() => {
    const p = this.politica();
    const c = this.conceptoCompra();
    if (c === 'EmpresaAnual') return p?.precioEmpresaAnualCop ?? 500000;
    if (c === 'PremiumAnual') return p?.precioPremiumAnualCop ?? 150000;
    return c === 'Empresa' ? (p?.precioEmpresaCop ?? 50000) : (p?.precioPremiumCop ?? 15000);
  });
  /** Días que dura lo que se está comprando: 365 en el anual, 30 en el mensual. */
  protected readonly duracionPlan = computed(() =>
    esAnual(this.conceptoCompra()) ? (this.politica()?.duracionSuscripcionAnualDias ?? 365) : (this.politica()?.duracionSuscripcionDias ?? 30),
  );

  /** Parte del precio que corresponde al IVA (los precios lo incluyen). */
  protected ivaDe(total: number): number {
    const iva = this.politica()?.ivaPorcentaje ?? 0;
    return iva > 0 ? total - Math.round((total / (1 + iva / 100)) * 100) / 100 : 0;
  }

  // Recarga
  protected readonly montoRecarga = signal<number | null>(20000);
  protected readonly paquetes = computed(() => this.politica()?.paquetesRecarga ?? []);
  /** El bono solo se da si el monto es exactamente el de un paquete. */
  protected readonly paqueteElegido = computed(() => this.paquetes().find((q) => q.montoCop === this.montoRecarga()) ?? null);
  protected readonly bonoRecarga = computed(() => this.paqueteElegido()?.bono ?? 0);
  /** El paquete del medio es el recomendado. */
  protected readonly masElegido = computed(() => {
    const q = this.paquetes();
    return q.length >= 3 ? q[Math.floor(q.length / 2)].montoCop : null;
  });
  protected elegirPaquete(monto: number): void {
    this.montoRecarga.set(monto);
  }
  protected teclaPaquete(e: KeyboardEvent, i: number): void {
    const n = this.paquetes().length;
    const paso = e.key === 'ArrowRight' || e.key === 'ArrowDown' ? 1 : e.key === 'ArrowLeft' || e.key === 'ArrowUp' ? -1 : 0;
    if (!paso || !n) return;
    e.preventDefault();
    const j = (i + paso + n) % n;
    this.elegirPaquete(this.paquetes()[j].montoCop ?? 0);
    const grupo = (e.currentTarget as HTMLElement).parentElement;
    (grupo?.children[j] as HTMLElement | undefined)?.focus();
  }
  protected readonly puntosRecarga = computed(() => Math.floor((this.montoRecarga() ?? 0) / (this.politica()?.copPorEcoPunto ?? 100)));
  protected readonly montoValido = computed(() => {
    const m = this.montoRecarga() ?? 0;
    const p = this.politica();
    return !!p && m >= (p.recargaMinimaCop ?? 0) && m <= (p.recargaMaximaCop ?? Infinity);
  });

  // Compra
  protected readonly compraAbierta = signal(false);
  protected readonly conceptoCompra = signal<ConceptoPagoDto | null>(null);
  /** Elección de factura de ESTE pago (null = aún no elige; obligatoria antes de pagar). */
  protected readonly facturaANombre = signal<boolean | null>(null);
  protected readonly aceptoConsumidorFinal = signal(false);
  protected readonly datosFactura = rxResource({
    params: () => (this.compraAbierta() && this.sesion.autenticado() ? true : undefined),
    stream: () => this.api.datosFacturacion(),
  });
  protected readonly facturaLista = computed(() =>
    this.facturaANombre() === true ? !!this.datosFactura.value()?.completos : this.facturaANombre() === false && this.aceptoConsumidorFinal(),
  );
  protected readonly publicacionId = signal('');
  protected readonly documentoUrl = signal<string | null>(null);
  protected readonly subiendoDocumento = signal(false);
  protected readonly pagando = signal(false);
  protected readonly errorCompra = signal<string | null>(null);
  protected readonly tituloCompra = computed(() => {
    const c = this.conceptoCompra();
    if (c === 'Recarga') return 'Recarga de Eco-Puntos';
    const plan = planDe(c);
    if (plan && esAnual(c)) return `${plan} anual`;
    return this.servicios().find((s) => s.concepto === c)?.titulo ?? '';
  });
  /** Solo Destacar y Verificar tienen descuento por Eco-Puntos (los planes tienen precio fijo). */
  protected readonly cotizacion = rxResource({
    params: () => {
      const c = this.conceptoCompra();
      return this.compraAbierta() && (c === 'Destacar' || c === 'Verificar') ? c : undefined;
    },
    stream: ({ params }) => this.api.cotizacion(params),
  });
  protected readonly compraLista = computed(() => {
    if (this.verificacionGratis()) return !!this.documentoUrl();
    if (!this.ventas() && !this.cubreTodo()) return false; // lanzamiento sin cobro: solo lo que cubren los Eco-Puntos
    if (!this.facturaLista() && !this.cubreTodo()) return false;
    switch (this.conceptoCompra()) {
      case 'Destacar':
        return !!this.publicacionId();
      case 'Verificar':
        return !!this.documentoUrl();
      case 'Recarga':
        return this.montoValido();
      default:
        return !!this.conceptoCompra();
    }
  });

  constructor() {
    effect(() => {
      const id = this.destacar();
      if (id && this.sesion.autenticado()) {
        untracked(() => {
          this.publicacionId.set(id);
          this.abrirCompra('Destacar');
        });
      }
    });
    effect(() => {
      const plan = this.plan();
      const anual = this.periodo() === 'anual';
      if ((plan === 'Premium' || plan === 'Empresa') && this.sesion.autenticado()) untracked(() => this.abrirCompra(anual ? (`${plan}Anual` as ConceptoPlan) : plan));
    });
    // "/eco-puntos#logros" (desde el perfil): la sección llega después de navegar, así que el router no alcanza a bajar
    effect(() => {
      if (this.logros.value()?.length && location.hash === '#logros') {
        afterNextRender(() => document.getElementById('logros')?.scrollIntoView(), { injector: this.injector });
      }
    });
  }

  protected iconoModo(m?: string): string {
    return INFO_MODO[m as ModoDto]?.icono ?? 'hoja';
  }

  protected etiquetaModo(m?: string): string {
    return (INFO_MODO[m as ModoDto]?.etiqueta ?? m ?? '').toLowerCase();
  }

  protected abrirCompra(concepto: Exclude<ConceptoPagoDto, 'Recarga'>): void {
    if (!this.exigirSesion()) return;
    this.conceptoCompra.set(concepto);
    this.errorCompra.set(null);
    this.puntosAUsar.set(0);
    if (concepto !== 'Destacar') this.publicacionId.set(this.destacar() ?? '');
    this.prepararFactura();
    this.compraAbierta.set(true);
  }

  /** Cada pago pide la elección de nuevo (nada queda marcado por defecto: es una decisión expresa). */
  private prepararFactura(): void {
    this.facturaANombre.set(null);
    this.aceptoConsumidorFinal.set(false);
  }

  protected async subirDocumento(e: Event): Promise<void> {
    const input = e.target as HTMLInputElement;
    const archivo = input.files?.[0];
    input.value = '';
    if (!archivo) return;
    const invalido = this.subidas.validar(archivo, 'Documento');
    if (invalido) {
      this.errorCompra.set(invalido);
      return;
    }
    this.subiendoDocumento.set(true);
    this.errorCompra.set(null);
    try {
      this.documentoUrl.set(await this.subidas.subirTodo(archivo, 'Documento'));
    } catch (err) {
      this.errorCompra.set(mensajeDe(err));
    } finally {
      this.subiendoDocumento.set(false);
    }
  }

  protected async pagar(): Promise<void> {
    const concepto = this.conceptoCompra();
    if (!concepto || !this.compraLista()) return; // con todo en puntos no hay factura que elegir
    await this.iniciar({
      concepto,
      publicacionId: concepto === 'Destacar' ? this.publicacionId() : null,
      puntosAUsar: concepto === 'Destacar' || (concepto === 'Verificar' && !this.verificacionGratis()) ? this.puntosAUsar() : 0,
      documentoUrl: concepto === 'Verificar' ? this.documentoUrl() : null,
      montoRecargaCop: concepto === 'Recarga' ? this.montoRecarga() : null,
      facturaANombre: this.facturaANombre() === true, // con todo en puntos no hay factura: el backend no la pide
      aceptoConsumidorFinal: this.facturaANombre() === false && this.aceptoConsumidorFinal(),
    });
  }

  /** Destacado incluido en el plan: no pasa por el pago ni genera factura. */
  protected async destacarGratis(): Promise<void> {
    const id = this.publicacionId();
    if (!id) return;
    this.pagando.set(true);
    this.errorCompra.set(null);
    try {
      await firstValueFrom(this.catalogo.destacarGratis(id));
      this.compraAbierta.set(false);
      this.resumen.reload();
      this.sesion.recargarUsuario();
      this.avisos.exito('Publicación destacada', 'Aparece primero durante los próximos días.');
    } catch (e) {
      this.errorCompra.set(mensajeDe(e));
    } finally {
      this.pagando.set(false);
    }
  }

  protected recargar(): void {
    if (!this.exigirSesion() || !this.montoValido()) return;
    this.conceptoCompra.set('Recarga');
    this.errorCompra.set(null);
    this.prepararFactura();
    this.compraAbierta.set(true);
  }

  private async iniciar(r: IniciarPagoRequest): Promise<void> {
    this.pagando.set(true);
    this.errorCompra.set(null);
    // En localhost Wompi no acepta volver a la app: se paga en otra pestaña. Se abre AHORA (dentro del clic)
    // para que el navegador no la bloquee como ventana emergente.
    const pestana = esOrigenLocal() ? window.open('', '_blank') : null;
    try {
      const pago = await firstValueFrom(this.api.iniciarPago(r));
      this.compraAbierta.set(false);
      if (pago.aplicadoConPuntos) {
        pestana?.close();
        this.resumen.reload();
        this.sesion.recargarUsuario();
        this.avisos.puntos(
          pago.concepto === 'Destacar' ? '¡Publicación destacada!' : 'Verificación enviada',
          (r.puntosAUsar ?? 0) > 0
            ? `Usaste ${r.puntosAUsar} Eco-Puntos. ${pago.concepto === 'Destacar' ? 'Ya aparece primero.' : 'El equipo revisará tu documento.'}`
            : 'Sin costo: el equipo revisará tu documento y te avisará el resultado.',
        );
      } else if (pago.proveedor === 'Wompi' && pago.llavePublica) {
        if (esOrigenLocal()) {
          const url = urlCheckoutWompi(pago, null);
          if (pestana) pestana.location.href = url;
          else window.open(url, '_blank');
          this.avisos.info('Completa el pago en la pestaña de Wompi', 'Esta página se actualiza sola cuando Wompi lo apruebe.');
          await this.router.navigate(['/pagos', pago.referencia]);
        } else {
          abrirCheckoutWompi(pago, urlRetornoPago(pago.referencia ?? ''));
        }
      } else {
        pestana?.close();
        // Pasarela simulada (solo en desarrollo: el backend no arranca con ella en producción).
        await this.router.navigate(['/pagos', pago.referencia], { queryParams: { simulado: 1 } });
      }
    } catch (e) {
      pestana?.close();
      if (this.compraAbierta()) this.errorCompra.set(mensajeDe(e));
      else this.avisos.error(mensajeDe(e));
    } finally {
      this.pagando.set(false);
    }
  }

  private exigirSesion(): boolean {
    if (this.sesion.autenticado()) return true;
    void this.router.navigate(['/ingresar'], { queryParams: { volver: '/eco-puntos' } });
    return false;
  }
}
