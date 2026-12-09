import { Injectable, inject, signal } from '@angular/core';
import { problemOf, statusOf } from './api';
import { TranslateService } from './i18n/translate.service';

export interface Toast {
  id: number;
  kind: 'success' | 'error' | 'info';
  text: string;
}

/** Avisos breves en la parte inferior de la pantalla. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly i18n = inject(TranslateService);
  private nextId = 1;
  readonly toasts = signal<Toast[]>([]);

  success(text: string): void {
    this.show('success', text);
  }

  info(text: string): void {
    this.show('info', text);
  }

  error(error: unknown): void {
    this.show('error', this.messageOf(error));
  }

  dismiss(id: number): void {
    this.toasts.update((list) => list.filter((t) => t.id !== id));
  }

  /** Texto entendible para cualquier error del API o de la red. */
  messageOf(error: unknown): string {
    if (typeof error === 'string') {
      return error;
    }

    const status = statusOf(error);
    if (status === 0) {
      return this.i18n.t('errors.network');
    }

    const problem = problemOf(error);
    const firstField = problem?.errors
      ? Object.values(problem.errors).find((m) => m?.length)?.[0]
      : undefined;
    if (firstField) {
      return firstField;
    }

    if (problem?.detail) {
      return problem.detail;
    }

    if (status === 401) {
      return this.i18n.t('errors.sessionExpired');
    }

    if (status === 403) {
      return this.i18n.t('errors.forbidden');
    }

    if (status === 404) {
      return this.i18n.t('errors.notFound');
    }

    if (status === 429) {
      return this.i18n.t('errors.tooMany');
    }

    return this.i18n.t('errors.generic');
  }

  private show(kind: Toast['kind'], text: string): void {
    const id = this.nextId++;
    this.toasts.update((list) => [...list.slice(-2), { id, kind, text }]);
    setTimeout(() => this.dismiss(id), kind === 'error' ? 8000 : 4000);
  }
}
