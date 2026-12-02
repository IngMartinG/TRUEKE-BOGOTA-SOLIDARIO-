import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { CuentaApi } from '../../core/api/cuenta.api';
import { AvisosService } from '../../core/avisos.service';
import { SesionService } from '../../core/sesion.service';
import { Icono } from './icono';

export const CLAVE_NOVEDADES_APLAZADA = 'trueke.novedades.aplazada';
/** «Más tarde» lo vuelve a mostrar a los 7 días. */
export const DIAS_APLAZAR_NOVEDADES = 7;

/**
 * Franja que pregunta, una sola vez por cuenta, si quiere recibir novedades y recordatorios por correo. Es una pregunta libre:
 * nada depende de la respuesta y «No, gracias» no se vuelve a preguntar. Aceptar guarda el consentimiento con su fecha en la
 * cuenta (Ley 1581). Solo sale a quien ya confirmó el correo y completó lo legal; «Más tarde» la aplaza en este dispositivo.
 */
@Component({
  selector: 'app-pedir-novedades',
  imports: [Icono, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (visible()) {
      <section class="border-b border-bosque-200 bg-bosque-50 dark:border-bosque-800 dark:bg-bosque-950/40" aria-label="Novedades por correo">
        <div class="contenedor flex flex-wrap items-center justify-center gap-x-4 gap-y-2 py-3 text-center text-sm">
          <app-icono nombre="correo" [tamano]="18" class="text-bosque-700 dark:text-bosque-300" />
          <p class="max-w-2xl">
            <strong>¿Quieres recibir novedades de Trueke?</strong>
            Te escribiremos con mejoras, ideas para darle una segunda vida a tus cosas y un recordatorio amable si pasas un tiempo sin
            entrar. Puedes darte de baja cuando quieras.
            <a routerLink="/privacidad" class="enlace">Cómo tratamos tus datos</a>
          </p>
          <span class="flex flex-wrap justify-center gap-2">
            <button type="button" class="btn btn-primario btn-sm" [disabled]="enviando()" (click)="responder(true)">Sí, quiero recibirlas</button>
            <button type="button" class="btn btn-secundario btn-sm" [disabled]="enviando()" (click)="responder(false)">No, gracias</button>
            <button type="button" class="btn btn-fantasma btn-sm" [disabled]="enviando()" (click)="aplazar()">Más tarde</button>
          </span>
        </div>
      </section>
    }
  `,
})
export class PedirNovedades {
  private readonly api = inject(CuentaApi);
  private readonly sesion = inject(SesionService);
  private readonly avisos = inject(AvisosService);
  protected readonly enviando = signal(false);
  private readonly aplazada = signal(aplazadaAun());

  protected readonly visible = computed(
    () =>
      this.sesion.autenticado() &&
      this.sesion.usuario()?.novedadesPendiente === true &&
      this.sesion.correoVerificado() &&
      this.sesion.mayoriaEdadConfirmada() &&
      !this.sesion.legalPendiente() &&
      !this.aplazada(),
  );

  protected async responder(acepta: boolean): Promise<void> {
    this.enviando.set(true);
    try {
      this.sesion.actualizarUsuario(await firstValueFrom(this.api.responderNovedades(acepta)));
      this.avisos.exito(
        acepta ? '¡Gracias! Te escribiremos con novedades' : 'Listo, no te escribiremos novedades',
        'Puedes cambiarlo cuando quieras en Cuenta → Avisos.',
      );
    } catch {
      this.avisos.error('No pudimos guardar tu respuesta', 'Inténtalo de nuevo en unos minutos.');
    } finally {
      this.enviando.set(false);
    }
  }

  protected aplazar(): void {
    try {
      localStorage.setItem(CLAVE_NOVEDADES_APLAZADA, String(Date.now()));
    } catch {
      // Sin almacenamiento, solo se oculta hasta recargar la página.
    }
    this.aplazada.set(true);
  }
}

function aplazadaAun(): boolean {
  try {
    const desde = Number(localStorage.getItem(CLAVE_NOVEDADES_APLAZADA));
    return desde > 0 && Date.now() - desde < DIAS_APLAZAR_NOVEDADES * 86_400_000;
  } catch {
    return false;
  }
}
