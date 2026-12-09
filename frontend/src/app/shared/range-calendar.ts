import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  input,
  model,
  signal,
} from '@angular/core';
import { addDays, drToUtcIso, drToday } from '../core/format';
import { TranslateService } from '../core/i18n/translate.service';
import { TranslatePipe } from '../core/i18n/translate.pipe';
import { BusyRange } from '../core/models';
import { Icon } from './icon';

interface Day {
  date: string;
  label: number;
  disabled: boolean;
  /** Ocupado todo el día. */
  busy: boolean;
  /** Ocupado solo una parte del día (por ejemplo, una entrega a las 10:00): se puede elegir. */
  partial: boolean;
  ariaLabel: string;
  inRange: boolean;
  isStart: boolean;
  isEnd: boolean;
  today: boolean;
}

/** Calendario para elegir un rango de días; muestra los días ocupados. */
@Component({
  selector: 'app-range-calendar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, TranslatePipe],
  template: `
    <div class="head">
      <button
        type="button"
        class="icon-btn"
        (click)="shift(-1)"
        [disabled]="!canGoBack()"
        [attr.aria-label]="'calendar.previous' | t"
      >
        <app-icon name="chevron-left" />
      </button>
      <strong class="month">{{ monthLabel() }}</strong>
      <button
        type="button"
        class="icon-btn"
        (click)="shift(1)"
        [attr.aria-label]="'calendar.next' | t"
      >
        <app-icon name="chevron-right" />
      </button>
    </div>
    <div class="grid weekdays" aria-hidden="true">
      @for (w of weekdays(); track $index) {
        <span>{{ w }}</span>
      }
    </div>
    <div class="grid">
      @for (d of days(); track $index) {
        @if (d) {
          <button
            type="button"
            class="day"
            [class.busy]="d.busy"
            [class.partial]="d.partial"
            [class.range]="d.inRange"
            [class.start]="d.isStart"
            [class.end]="d.isEnd"
            [class.today]="d.today"
            [disabled]="d.disabled || d.busy"
            [attr.aria-pressed]="d.isStart || d.isEnd"
            [attr.aria-label]="d.ariaLabel"
            (click)="pick(d.date)"
          >
            {{ d.label }}
          </button>
        } @else {
          <span></span>
        }
      }
    </div>
    <div class="legend small muted">
      <span><i class="dot busy"></i>{{ 'calendar.busy' | t }}</span>
      <span><i class="dot sel"></i>{{ 'calendar.selected' | t }}</span>
      @if (hasPartial()) {
        <span><i class="bar"></i>{{ 'calendar.partial' | t }}</span>
      }
    </div>
  `,
  styles: `
    :host {
      display: block;
    }
    .head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 8px;
    }
    .month {
      display: inline-block;
    }
    /* Solo la primera letra: "Diciembre de 2026", no "Diciembre De 2026". */
    .month::first-letter {
      text-transform: uppercase;
    }
    .grid {
      display: grid;
      grid-template-columns: repeat(7, 1fr);
      row-gap: 4px;
    }
    .weekdays span {
      text-align: center;
      font-size: 0.75rem;
      color: var(--text-3);
      padding: 4px 0;
      text-transform: uppercase;
    }
    .day {
      aspect-ratio: 1;
      max-height: 46px;
      border: 0;
      background: transparent;
      color: var(--text);
      font-weight: 550;
      cursor: pointer;
      border-radius: 0;
      position: relative;
    }
    .day:disabled {
      color: var(--text-3);
      cursor: default;
      opacity: 0.45;
    }
    .day.busy {
      text-decoration: line-through;
      opacity: 0.5;
    }
    .day.partial::after {
      content: '';
      position: absolute;
      left: 30%;
      right: 30%;
      bottom: 6px;
      height: 3px;
      border-radius: 2px;
      background: var(--warning);
    }
    .day.start.partial::after,
    .day.end.partial::after {
      background: var(--on-brand);
    }
    .day.today {
      font-weight: 800;
    }
    .day.range {
      background: var(--brand-soft);
    }
    .day.start,
    .day.end {
      background: var(--brand);
      color: var(--on-brand);
      opacity: 1;
    }
    .day.start {
      border-radius: 50% 0 0 50%;
    }
    .day.end {
      border-radius: 0 50% 50% 0;
    }
    .day.start.end {
      border-radius: 50%;
    }
    .legend {
      display: flex;
      gap: 16px;
      margin-top: 10px;
    }
    .dot {
      display: inline-block;
      width: 10px;
      height: 10px;
      border-radius: 50%;
      margin-right: 6px;
      vertical-align: -1px;
    }
    .dot.busy {
      background: var(--surface-3);
    }
    .dot.sel {
      background: var(--brand);
    }
    .bar {
      display: inline-block;
      width: 12px;
      height: 3px;
      border-radius: 2px;
      background: var(--warning);
      margin-right: 6px;
      vertical-align: 3px;
    }
  `,
})
export class RangeCalendar implements OnInit {
  private readonly i18n = inject(TranslateService);
  readonly busy = input<BusyRange[]>([]);
  readonly minDate = input<string>(drToday());
  readonly start = model<string | null>(null);
  readonly end = model<string | null>(null);
  /** Primer día del mes visible (AAAA-MM-01). */
  protected readonly month = signal(drToday().slice(0, 8) + '01');

  protected readonly canGoBack = computed(() => this.month() > this.minDate().slice(0, 8) + '01');

  protected readonly monthLabel = computed(() => {
    const date = new Date(`${this.month()}T12:00:00Z`);
    return new Intl.DateTimeFormat(this.i18n.locale(), {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }).format(date);
  });

  protected readonly weekdays = computed(() => {
    const format = new Intl.DateTimeFormat(this.i18n.locale(), {
      weekday: 'narrow',
      timeZone: 'UTC',
    });
    // 2024-01-01 fue lunes.
    return Array.from({ length: 7 }, (_, i) => format.format(new Date(Date.UTC(2024, 0, 1 + i))));
  });

  private readonly busyRanges = computed(() =>
    this.busy().map((r) => [Date.parse(r.startDate), Date.parse(r.endDate)] as const),
  );

  private readonly dayFormat = computed(
    () =>
      new Intl.DateTimeFormat(this.i18n.locale(), {
        weekday: 'long',
        day: 'numeric',
        month: 'long',
        timeZone: 'UTC',
      }),
  );

  protected readonly hasPartial = computed(() => this.days().some((d) => d?.partial));

  /** Abre en el mes de las fechas ya elegidas. */
  ngOnInit(): void {
    const start = this.start();
    if (start && start.slice(0, 8) + '01' > this.month()) {
      this.month.set(start.slice(0, 8) + '01');
    }
  }

  protected readonly days = computed<(Day | null)[]>(() => {
    const first = this.month();
    const [y, m] = first.split('-').map(Number);
    const daysInMonth = new Date(Date.UTC(y, m, 0)).getUTCDate();
    const firstWeekday = (new Date(Date.UTC(y, m - 1, 1)).getUTCDay() + 6) % 7;
    const today = drToday();
    const min = this.minDate();
    const start = this.start();
    const end = this.end();
    const result: (Day | null)[] = Array.from({ length: firstWeekday }, () => null);

    for (let day = 1; day <= daysInMonth; day++) {
      const date = `${first.slice(0, 8)}${String(day).padStart(2, '0')}`;
      const busy = this.isFullyBusy(date);
      const partial = !busy && this.isBusy(date);
      const name = this.dayFormat().format(new Date(`${date}T12:00:00Z`));
      result.push({
        date,
        label: day,
        disabled: date < min,
        busy,
        partial,
        ariaLabel: busy
          ? `${name}, ${this.i18n.t('calendar.busy')}`
          : partial
            ? `${name}, ${this.i18n.t('calendar.partial')}`
            : name,
        inRange: !!start && !!end && date > start && date < end,
        isStart: date === start,
        isEnd: date === end || (date === start && !end),
        today: date === today,
      });
    }

    return result;
  });

  protected shift(months: number): void {
    const [y, m] = this.month().split('-').map(Number);
    const next = new Date(Date.UTC(y, m - 1 + months, 1)).toISOString().slice(0, 10);
    this.month.set(next);
  }

  protected pick(date: string): void {
    const start = this.start();
    const end = this.end();
    if (!start || end || date <= start) {
      this.start.set(date);
      this.end.set(null);
      return;
    }

    // No se puede cruzar un día ocupado: se empieza de nuevo desde el día elegido.
    for (let d = addDays(start, 1); d < date; d = addDays(d, 1)) {
      if (this.isBusy(d)) {
        this.start.set(date);
        this.end.set(null);
        return;
      }
    }

    this.end.set(date);
  }

  /** Alguna reserva toca el día (aunque sea unas horas). */
  private isBusy(date: string): boolean {
    const from = Date.parse(drToUtcIso(date));
    const to = Date.parse(drToUtcIso(addDays(date, 1)));
    return this.busyRanges().some(([s, e]) => s < to && from < e);
  }

  /** El día entero está ocupado (de 00:00 a 24:00, hora de RD). */
  private isFullyBusy(date: string): boolean {
    const from = Date.parse(drToUtcIso(date));
    const to = Date.parse(drToUtcIso(addDays(date, 1)));
    return this.busyRanges().some(([s, e]) => s <= from && e >= to);
  }
}
