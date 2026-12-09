import { Pipe, PipeTransform, inject } from '@angular/core';
import { TranslateService } from './i18n/translate.service';

/** Zona horaria de la República Dominicana (UTC-4 todo el año, sin horario de verano). */
export const DR_TIME_ZONE = 'America/Santo_Domingo';
const DR_OFFSET_HOURS = 4;

/** Convierte fecha y hora locales de RD ("2026-12-05", "10:00") a ISO en UTC. */
export function drToUtcIso(date: string, time = '00:00'): string {
  const [y, m, d] = date.split('-').map(Number);
  const [hh, mm] = time.split(':').map(Number);
  return new Date(Date.UTC(y, m - 1, d, hh + DR_OFFSET_HOURS, mm)).toISOString();
}

/** Fecha (AAAA-MM-DD) y hora (HH:mm) en RD a partir de un ISO en UTC. */
export function utcToDrParts(iso: string): { date: string; time: string } {
  const shifted = new Date(Date.parse(iso) - DR_OFFSET_HOURS * 3600_000);
  const date = shifted.toISOString().slice(0, 10);
  const time = shifted.toISOString().slice(11, 16);
  return { date, time };
}

/** Hoy en RD como AAAA-MM-DD. */
export function drToday(): string {
  return utcToDrParts(new Date().toISOString()).date;
}

export function addDays(date: string, days: number): string {
  const [y, m, d] = date.split('-').map(Number);
  return new Date(Date.UTC(y, m - 1, d + days)).toISOString().slice(0, 10);
}

export function daysBetween(start: string, end: string): number {
  return Math.round(
    (Date.parse(`${end}T00:00:00Z`) - Date.parse(`${start}T00:00:00Z`)) / 86_400_000,
  );
}

export function formatMoney(value: number | null | undefined, locale = 'es-DO'): string {
  if (value === null || value === undefined) {
    return '—';
  }

  return (
    new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: 'DOP',
      currencyDisplay: 'symbol',
      maximumFractionDigits: value % 1 === 0 ? 0 : 2,
    })
      .format(value)
      // Mismo formato en español e inglés: "RD$3,500".
      .replace(/DOP\s*|RD\$\s*/, 'RD$')
  );
}

/** RD$ 3,500 */
@Pipe({ name: 'money', pure: false })
export class MoneyPipe implements PipeTransform {
  private readonly i18n = inject(TranslateService);

  transform(value: number | null | undefined): string {
    return formatMoney(value, this.i18n.locale());
  }
}

export type DateStyle = 'date' | 'short' | 'datetime' | 'time' | 'day' | 'month';

const DATE_OPTIONS: Record<DateStyle, Intl.DateTimeFormatOptions> = {
  date: { day: 'numeric', month: 'long', year: 'numeric' },
  short: { day: 'numeric', month: 'short' },
  datetime: { day: 'numeric', month: 'short', hour: 'numeric', minute: '2-digit' },
  time: { hour: 'numeric', minute: '2-digit' },
  day: { weekday: 'short', day: 'numeric', month: 'short' },
  month: { month: 'long', year: 'numeric' },
};

export function formatDate(
  value: string | null | undefined,
  style: DateStyle = 'date',
  locale = 'es-DO',
): string {
  if (!value) {
    return '—';
  }

  // Las fechas sin hora (AAAA-MM-DD) se muestran tal cual, sin cambio de zona.
  const dateOnly = /^\d{4}-\d{2}-\d{2}$/.test(value);
  const date = new Date(dateOnly ? `${value}T12:00:00Z` : value);
  if (Number.isNaN(date.getTime())) {
    return '—';
  }

  return new Intl.DateTimeFormat(locale, {
    ...DATE_OPTIONS[style],
    timeZone: dateOnly ? 'UTC' : DR_TIME_ZONE,
  }).format(date);
}

@Pipe({ name: 'drDate', pure: false })
export class DrDatePipe implements PipeTransform {
  private readonly i18n = inject(TranslateService);

  transform(value: string | null | undefined, style: DateStyle = 'date'): string {
    return formatDate(value, style, this.i18n.locale());
  }
}

/** "hace 5 min", "ayer"… */
@Pipe({ name: 'ago', pure: false })
export class AgoPipe implements PipeTransform {
  private readonly i18n = inject(TranslateService);

  transform(value: string | null | undefined): string {
    if (!value) {
      return '';
    }

    const seconds = Math.round((Date.parse(value) - Date.now()) / 1000);
    const format = new Intl.RelativeTimeFormat(this.i18n.locale(), { numeric: 'auto' });
    const abs = Math.abs(seconds);
    if (abs < 60) {
      return format.format(0, 'second');
    }

    if (abs < 3600) {
      return format.format(Math.round(seconds / 60), 'minute');
    }

    if (abs < 86_400) {
      return format.format(Math.round(seconds / 3600), 'hour');
    }

    if (abs < 7 * 86_400) {
      return format.format(Math.round(seconds / 86_400), 'day');
    }

    return formatDate(value, 'short', this.i18n.locale());
  }
}
