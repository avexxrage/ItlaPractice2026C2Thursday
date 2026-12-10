import { Injectable, signal } from '@angular/core';

export interface Toast { texto: string; tipo: 'ok' | 'error'; }

/** Mensajes breves de confirmación ("Reserva creada") que se muestran abajo a la derecha. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly actual = signal<Toast | null>(null);
  private timer?: ReturnType<typeof setTimeout>;

  ok(texto: string) { this.mostrar({ texto, tipo: 'ok' }); }
  error(texto: string) { this.mostrar({ texto, tipo: 'error' }); }

  private mostrar(t: Toast) {
    clearTimeout(this.timer);
    this.actual.set(t);
    this.timer = setTimeout(() => this.actual.set(null), t.tipo === 'error' ? 7000 : 3500);
  }
}
