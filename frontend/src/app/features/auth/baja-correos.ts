import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthApi } from '../../core/api/auth.api';
import { Icono } from '../../shared/ui/icono';

/**
 * Destino del enlace «Dejar de recibir estos recordatorios» del correo «te extrañamos». No necesita sesión: la firma del enlace
 * es la prueba. Pide un clic de confirmación (en vez de darse de baja al abrir la página) para que un antivirus o un
 * previsualizador de enlaces que lo abra por su cuenta no apague los avisos de nadie.
 */
@Component({
  imports: [RouterLink, Icono],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="contenedor flex min-h-[60vh] max-w-md flex-col items-center justify-center py-16 text-center">
      @switch (estado()) {
        @case ('ok') {
          <span class="grid size-20 place-items-center rounded-full bg-bosque-600 text-white shadow-elevada"><app-icono nombre="check" [tamano]="40" /></span>
          <h1 class="mt-6 text-2xl font-bold">Listo, no te escribiremos más</h1>
          <p class="mt-2 text-tenue">Apagamos los recordatorios por inactividad. Si cambias de opinión, puedes volver a activarlos en Cuenta → Avisos.</p>
          <a routerLink="/explorar" class="btn btn-secundario mt-8">Ir a Trueke</a>
        }
        @case ('invalido') {
          <span class="grid size-20 place-items-center rounded-full bg-tierra-100 text-tierra-600 dark:bg-tierra-700/30 dark:text-tierra-100"><app-icono nombre="alerta" [tamano]="36" /></span>
          <h1 class="mt-6 text-2xl font-bold">No pudimos darte de baja</h1>
          <p class="mt-2 text-tenue">{{ error() }}</p>
          <a routerLink="/cuenta/avisos" class="btn btn-primario mt-8">Elegir mis avisos</a>
        }
        @default {
          <span class="grid size-20 place-items-center rounded-full bg-bosque-100 text-bosque-700 dark:bg-bosque-700/30 dark:text-bosque-100"><app-icono nombre="correo" [tamano]="36" /></span>
          <h1 class="mt-6 text-2xl font-bold">¿Dejar de recibir estos recordatorios?</h1>
          <p class="mt-2 text-tenue">Son los correos que te enviamos si pasas un tiempo sin entrar. Seguirás recibiendo los avisos de seguridad, pagos y de tus intercambios.</p>
          <div class="mt-8 flex flex-wrap justify-center gap-3">
            <button type="button" class="btn btn-primario" [disabled]="estado() === 'enviando'" (click)="darseDeBaja()">
              {{ estado() === 'enviando' ? 'Guardando…' : 'Sí, dejar de recibirlos' }}
            </button>
            <a routerLink="/explorar" class="btn btn-secundario">No, mantenerlos</a>
          </div>
        }
      }
    </div>
  `,
})
export default class BajaCorreos implements OnInit {
  private readonly api = inject(AuthApi);
  private readonly ruta = inject(ActivatedRoute);
  private usuario = '';
  private firma = '';
  protected readonly estado = signal<'pregunta' | 'enviando' | 'ok' | 'invalido'>('pregunta');
  protected readonly error = signal('');

  ngOnInit(): void {
    const q = this.ruta.snapshot.queryParamMap;
    this.usuario = q.get('u') ?? '';
    this.firma = q.get('t') ?? '';
    history.replaceState(history.state, '', '/baja-correos'); // la firma no se queda en el historial
    if (!this.usuario || !this.firma) {
      this.error.set('El enlace está incompleto. Puedes elegir tus avisos en Cuenta → Avisos.');
      this.estado.set('invalido');
    }
  }

  protected async darseDeBaja(): Promise<void> {
    this.estado.set('enviando');
    try {
      await firstValueFrom(this.api.bajaRecordatorios(this.usuario, this.firma));
      this.estado.set('ok');
    } catch {
      this.error.set('El enlace no es válido. Puedes apagar los recordatorios en Cuenta → Avisos.');
      this.estado.set('invalido');
    }
  }
}
