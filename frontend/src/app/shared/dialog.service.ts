import { Injectable, signal } from '@angular/core';

export interface DialogOptions {
  title: string;
  message?: string;
  confirmText?: string;
  cancelText?: string;
  danger?: boolean;
  /** Pide un texto (por ejemplo, el motivo de una cancelación). */
  input?: { label: string; placeholder?: string; minLength?: number; multiline?: boolean; type?: 'text' | 'password' };
}

export interface ActiveDialog extends DialogOptions {
  resolve: (value: string | boolean | null) => void;
}

/** Confirmaciones y preguntas cortas con el estilo de la app. */
@Injectable({ providedIn: 'root' })
export class DialogService {
  readonly active = signal<ActiveDialog | null>(null);

  confirm(options: Omit<DialogOptions, 'input'>): Promise<boolean> {
    return this.open(options).then((value) => value === true);
  }

  /** Devuelve el texto escrito, o null si se canceló. */
  prompt(options: DialogOptions & { input: NonNullable<DialogOptions['input']> }): Promise<string | null> {
    return this.open(options).then((value) => (typeof value === 'string' ? value : null));
  }

  close(value: string | boolean | null): void {
    const dialog = this.active();
    this.active.set(null);
    dialog?.resolve(value);
  }

  private open(options: DialogOptions): Promise<string | boolean | null> {
    this.active()?.resolve(null);
    return new Promise((resolve) => this.active.set({ ...options, resolve }));
  }
}
