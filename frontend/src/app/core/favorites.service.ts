import { Injectable, effect, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Api } from './api';
import { AuthService } from './auth.service';
import { ToastService } from './toast.service';

/** Vehículos guardados del usuario (se cargan al iniciar sesión). */
@Injectable({ providedIn: 'root' })
export class FavoritesService {
  private readonly api = inject(Api);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  readonly ids = signal<ReadonlySet<number>>(new Set());

  constructor() {
    effect(() => {
      const user = this.auth.user();
      if (user && user.status === 'Active') {
        this.api
          .get<number[]>('api/me/favorites/ids')
          .then((ids) => this.ids.set(new Set(ids)))
          .catch(() => undefined);
      } else {
        this.ids.set(new Set());
      }
    });
  }

  isSaved(id: number): boolean {
    return this.ids().has(id);
  }

  async toggle(id: number): Promise<void> {
    if (!this.auth.isLoggedIn()) {
      await this.router.navigate(['/entrar'], { queryParams: { volver: this.router.url } });
      return;
    }

    const before = this.ids();
    const next = new Set(before);
    if (next.has(id)) {
      next.delete(id);
    } else {
      next.add(id);
    }

    this.ids.set(next);
    try {
      const result = await this.api.post<{ saved: boolean }>(`api/me/favorites/${id}`);
      const synced = new Set(this.ids());
      if (result.saved) {
        synced.add(id);
      } else {
        synced.delete(id);
      }

      this.ids.set(synced);
    } catch (error) {
      this.ids.set(before);
      this.toast.error(error);
    }
  }
}
