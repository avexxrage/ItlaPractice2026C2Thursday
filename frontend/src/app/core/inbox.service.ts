import { Injectable, effect, inject, signal } from '@angular/core';
import { Api } from './api';
import { AuthService } from './auth.service';
import { InboxSummary } from './models';

/** Contador de notificaciones y mensajes sin leer (se actualiza cada minuto). */
@Injectable({ providedIn: 'root' })
export class InboxService {
  private readonly api = inject(Api);
  private readonly auth = inject(AuthService);
  private timer: ReturnType<typeof setInterval> | null = null;
  readonly summary = signal<InboxSummary>({ unreadNotifications: 0, unreadMessages: 0 });

  constructor() {
    effect(() => {
      const active = this.auth.user()?.status === 'Active';
      this.stop();
      if (active) {
        void this.refresh();
        this.timer = setInterval(() => {
          if (typeof document === 'undefined' || document.visibilityState === 'visible') {
            void this.refresh();
          }
        }, 60_000);
      } else {
        this.summary.set({ unreadNotifications: 0, unreadMessages: 0 });
      }
    });
  }

  async refresh(): Promise<void> {
    try {
      this.summary.set(await this.api.get<InboxSummary>('api/me/inbox'));
    } catch {
      // Se reintenta en la próxima vuelta.
    }
  }

  private stop(): void {
    if (this.timer) {
      clearInterval(this.timer);
      this.timer = null;
    }
  }
}
