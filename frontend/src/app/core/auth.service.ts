import { HttpBackend, HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Preferences } from '@capacitor/preferences';
import { firstValueFrom } from 'rxjs';
import { Api, apiUrl } from './api';
import { AuthResponse, RegisterRequest, SessionUser } from './models';

const REFRESH_KEY = 'session.refresh';

/**
 * Sesión del usuario. El token de acceso (30 min) vive solo en memoria;
 * el de renovación se guarda en el dispositivo y rota en cada uso.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  /** Cliente sin interceptores, para renovar la sesión sin bucles. */
  private readonly raw = new HttpClient(inject(HttpBackend));

  private accessToken: string | null = null;
  private accessExpiresAt = 0;
  private refreshing: Promise<boolean> | null = null;

  readonly user = signal<SessionUser | null>(null);
  readonly ready = signal(false);
  readonly isLoggedIn = computed(() => this.user() !== null);
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');
  readonly isHost = computed(() => this.user()?.host != null);
  readonly needsEmail = computed(() => this.user()?.status === 'PendingVerification');

  get token(): string | null {
    return this.accessToken;
  }

  /** Al abrir la app intenta recuperar la sesión guardada. */
  async init(): Promise<void> {
    try {
      const saved = await this.readRefreshToken();
      if (saved) {
        await this.refresh();
      }
    } finally {
      this.ready.set(true);
    }
  }

  async login(email: string, password: string): Promise<SessionUser> {
    const response = await this.api.post<AuthResponse>('api/auth/login', { email, password });
    await this.setSession(response);
    return response.user;
  }

  async register(request: RegisterRequest): Promise<SessionUser> {
    const response = await this.api.post<AuthResponse>('api/auth/register', request);
    await this.setSession(response);
    return response.user;
  }

  async logout(): Promise<void> {
    const refreshToken = await this.readRefreshToken();
    if (refreshToken) {
      try {
        await firstValueFrom(this.raw.post(apiUrl('api/auth/logout'), { refreshToken }));
      } catch {
        // Si falla, igual cerramos la sesión en el dispositivo.
      }
    }

    await this.clear();
    await this.router.navigateByUrl('/');
  }

  /** Cierra la sesión local sin llamar al servidor (por ejemplo, al eliminar la cuenta). */
  async clear(): Promise<void> {
    this.accessToken = null;
    this.accessExpiresAt = 0;
    this.user.set(null);
    await this.writeRefreshToken(null);
  }

  async changePassword(currentPassword: string, newPassword: string): Promise<void> {
    const refreshToken = (await this.readRefreshToken()) ?? '';
    const response = await this.api.post<AuthResponse>('api/auth/change-password', { currentPassword, newPassword, refreshToken });
    await this.setSession(response);
  }

  setUser(user: SessionUser): void {
    this.user.set(user);
  }

  async reloadUser(): Promise<SessionUser | null> {
    if (!this.isLoggedIn()) {
      return null;
    }

    const user = await this.api.get<SessionUser>('api/me');
    this.user.set(user);
    return user;
  }

  /** Token válido para la próxima petición; lo renueva si está por vencer. */
  async validToken(): Promise<string | null> {
    if (this.accessToken && Date.now() < this.accessExpiresAt - 30_000) {
      return this.accessToken;
    }

    if (!this.user() && !this.accessToken) {
      return null;
    }

    return (await this.refresh()) ? this.accessToken : null;
  }

  /** Renueva la sesión (una sola vez aunque varias peticiones lo pidan a la vez). */
  refresh(): Promise<boolean> {
    this.refreshing ??= this.doRefresh().finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  private async doRefresh(): Promise<boolean> {
    const refreshToken = await this.readRefreshToken();
    if (!refreshToken) {
      return false;
    }

    try {
      const response = await firstValueFrom(this.raw.post<AuthResponse>(apiUrl('api/auth/refresh'), { refreshToken }));
      await this.setSession(response);
      return true;
    } catch (error: unknown) {
      const status = (error as { status?: number })?.status ?? 0;
      // Sin conexión no borramos la sesión: se reintentará más tarde.
      if (status === 400 || status === 401 || status === 403) {
        await this.clear();
      }

      return false;
    }
  }

  private async setSession(response: AuthResponse): Promise<void> {
    this.accessToken = response.accessToken;
    this.accessExpiresAt = Date.parse(response.accessTokenExpiresAt) || Date.now() + 25 * 60_000;
    this.user.set(response.user);
    await this.writeRefreshToken(response.refreshToken);
  }

  private async readRefreshToken(): Promise<string | null> {
    try {
      return (await Preferences.get({ key: REFRESH_KEY })).value;
    } catch {
      return null;
    }
  }

  private async writeRefreshToken(value: string | null): Promise<void> {
    try {
      if (value) {
        await Preferences.set({ key: REFRESH_KEY, value });
      } else {
        await Preferences.remove({ key: REFRESH_KEY });
      }
    } catch {
      // Almacenamiento no disponible (modo privado del navegador).
    }
  }
}
