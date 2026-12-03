import { Injectable, computed, signal } from '@angular/core';
import { Preferences } from '@capacitor/preferences';
import { EN } from './en';
import { ES } from './es';

export type Lang = 'es' | 'en';

type Dictionary = { [key: string]: string | Dictionary };

const DICTIONARIES: Record<Lang, Dictionary> = { es: ES, en: EN };
const STORAGE_KEY = 'lang';

/** Traducciones en tiempo de ejecución (español por defecto, inglés para turistas y diáspora). */
@Injectable({ providedIn: 'root' })
export class TranslateService {
  readonly lang = signal<Lang>('es');
  readonly locale = computed(() => (this.lang() === 'es' ? 'es-DO' : 'en-US'));

  async init(): Promise<void> {
    let saved: string | null = null;
    try {
      saved = (await Preferences.get({ key: STORAGE_KEY })).value;
    } catch {
      saved = null;
    }

    if (saved === 'es' || saved === 'en') {
      this.apply(saved);
      return;
    }

    const browser = typeof navigator !== 'undefined' ? navigator.language?.toLowerCase() ?? '' : '';
    this.apply(browser.startsWith('en') ? 'en' : 'es');
  }

  async setLang(lang: Lang): Promise<void> {
    this.apply(lang);
    try {
      await Preferences.set({ key: STORAGE_KEY, value: lang });
    } catch {
      // Sin almacenamiento disponible: el idioma solo dura esta sesión.
    }
  }

  /** Devuelve el texto para la clave ("seccion.clave"), reemplazando {param}. */
  t(key: string, params?: Record<string, string | number | null | undefined>): string {
    const value = lookup(DICTIONARIES[this.lang()], key) ?? lookup(ES, key) ?? key;
    if (!params) {
      return value;
    }

    return value.replace(/\{(\w+)\}/g, (match, name: string) => {
      const param = params[name];
      return param === null || param === undefined ? '' : String(param);
    });
  }

  has(key: string): boolean {
    return lookup(DICTIONARIES[this.lang()], key) !== undefined;
  }

  private apply(lang: Lang): void {
    this.lang.set(lang);
    if (typeof document !== 'undefined') {
      document.documentElement.lang = lang;
    }
  }
}

export function lookup(dictionary: Dictionary, key: string): string | undefined {
  let node: string | Dictionary | undefined = dictionary;
  for (const part of key.split('.')) {
    if (node === undefined || typeof node === 'string') {
      return undefined;
    }

    node = node[part];
  }

  return typeof node === 'string' ? node : undefined;
}
