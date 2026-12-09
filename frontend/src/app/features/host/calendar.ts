import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import { addDays, drToUtcIso, drToday } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { FleetCalendarEntry, FleetCalendarRow } from '../../core/models';
import { Icon } from '../../shared/icon';
import { EmptyState, LoadError, PageHead } from '../../shared/ui';

const DAYS = 14;
const DAY_WIDTH = 48;

/** Calendario de la flota: qué vehículo está ocupado cada día. */
@Component({
  selector: 'app-host-calendar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, EmptyState, LoadError, PageHead, TranslatePipe],
  template: `
    <div class="page">
      <app-page-head [title]="'host.nav.calendar' | t" back="/anfitrion" />
      <div class="controls row">
        <button
          type="button"
          class="icon-btn"
          (click)="shift(-7)"
          [attr.aria-label]="'calendar.previous' | t"
        >
          <app-icon name="chevron-left" />
        </button>
        <button type="button" class="btn secondary small" (click)="goToday()">
          {{ 'calendar.today' | t }}
        </button>
        <button
          type="button"
          class="icon-btn"
          (click)="shift(7)"
          [attr.aria-label]="'calendar.next' | t"
        >
          <app-icon name="chevron-right" />
        </button>
        <span class="grow"></span>
        <span class="legend small"
          ><i class="sw Confirmed"></i>{{ 'status.reservation.Confirmed' | t }}</span
        >
        <span class="legend small"
          ><i class="sw Pending"></i>{{ 'status.reservation.Pending' | t }}</span
        >
        <span class="legend small"
          ><i class="sw Blocked"></i>{{ 'host.calendar.blocked' | t }}</span
        >
      </div>

      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else if (failed()) {
        <app-load-error (retry)="load()" />
      } @else if (rows().length === 0) {
        <app-empty icon="calendar" [title]="'host.calendar.empty' | t" />
      } @else {
        <div class="board">
          <div class="names">
            <div class="corner"></div>
            @for (row of rows(); track row.vehicleId) {
              <div class="name">
                <p class="small bold ellipsis">{{ row.vehicleTitle }}</p>
                <p class="tiny muted">{{ row.licensePlate }}</p>
              </div>
            }
          </div>
          <div class="timeline">
            <div class="days" [style.width.px]="width">
              @for (d of days(); track d.date) {
                <div class="day" [class.today]="d.date === today" [class.weekend]="d.weekend">
                  <span class="tiny">{{ d.weekday }}</span>
                  <span class="bold">{{ d.label }}</span>
                </div>
              }
            </div>
            @for (row of rows(); track row.vehicleId) {
              <div class="lane" [style.width.px]="width">
                @for (e of row.entries; track $index) {
                  @if (bar(e); as b) {
                    <button
                      type="button"
                      class="bar {{ e.kind }}"
                      [style.left.px]="b.left"
                      [style.width.px]="b.width"
                      [title]="e.label ?? ''"
                      (click)="open(e)"
                    >
                      <span class="tiny ellipsis">{{
                        e.label ?? ('host.calendar.blocked' | t)
                      }}</span>
                    </button>
                  }
                }
              </div>
            }
          </div>
        </div>
      }
    </div>
  `,
  styles: `
    .controls {
      margin-bottom: 12px;
      flex-wrap: wrap;
    }
    .legend {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      color: var(--text-2);
    }
    .sw {
      width: 12px;
      height: 12px;
      border-radius: 3px;
      display: inline-block;
    }
    .board {
      display: flex;
      border: 1px solid var(--border);
      border-radius: var(--radius-l);
      overflow: hidden;
      background: var(--surface);
    }
    .names {
      width: 132px;
      flex-shrink: 0;
      border-right: 1px solid var(--border);
    }
    .corner {
      height: 52px;
      border-bottom: 1px solid var(--border);
    }
    .name {
      height: 56px;
      padding: 8px 10px;
      border-bottom: 1px solid var(--border);
      display: flex;
      flex-direction: column;
      justify-content: center;
    }
    .timeline {
      overflow-x: auto;
      flex: 1;
    }
    .days {
      display: flex;
      height: 52px;
      border-bottom: 1px solid var(--border);
    }
    .day {
      width: 48px;
      flex-shrink: 0;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      border-right: 1px solid var(--border);
      text-transform: capitalize;
    }
    .day.weekend {
      background: var(--surface-2);
    }
    .day.today {
      color: var(--brand);
    }
    .lane {
      position: relative;
      height: 56px;
      border-bottom: 1px solid var(--border);
      background-image: repeating-linear-gradient(
        90deg,
        transparent 0 47px,
        var(--border) 47px 48px
      );
    }
    .bar {
      position: absolute;
      top: 10px;
      height: 36px;
      border-radius: 8px;
      border: 0;
      padding: 0 8px;
      color: var(--on-strong);
      text-align: left;
      overflow: hidden;
      cursor: pointer;
      display: flex;
      align-items: center;
    }
    .Confirmed,
    .Active {
      background: var(--brand);
    }
    .Pending {
      background: var(--warning);
    }
    .Completed {
      background: var(--text-3);
    }
    .Blocked {
      background: repeating-linear-gradient(45deg, #6b7570 0 6px, #87918c 6px 12px);
    }
  `,
})
export class HostCalendarPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly i18n = inject(TranslateService);
  protected readonly today = drToday();
  protected readonly width = DAYS * DAY_WIDTH;
  protected readonly from = signal(addDays(drToday(), -1));
  protected readonly rows = signal<FleetCalendarRow[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);

  protected readonly days = computed(() => {
    const weekday = new Intl.DateTimeFormat(this.i18n.locale(), {
      weekday: 'short',
      timeZone: 'UTC',
    });
    return Array.from({ length: DAYS }, (_, i) => {
      const date = addDays(this.from(), i);
      const utc = new Date(`${date}T12:00:00Z`);
      return {
        date,
        label: Number(date.slice(8)),
        weekday: weekday.format(utc),
        weekend: utc.getUTCDay() === 0 || utc.getUTCDay() === 6,
      };
    });
  });

  private readonly fromMs = computed(() => Date.parse(drToUtcIso(this.from())));

  constructor() {
    void this.load();
  }

  protected goToday(): void {
    this.from.set(addDays(this.today, -1));
    void this.load();
  }

  protected shift(days: number): void {
    this.from.set(addDays(this.from(), days));
    void this.load();
  }

  protected bar(entry: FleetCalendarEntry): { left: number; width: number } | null {
    const start = Math.max(Date.parse(entry.startDate), this.fromMs());
    const end = Math.min(Date.parse(entry.endDate), this.fromMs() + DAYS * 86_400_000);
    if (end <= start) return null;
    const left = ((start - this.fromMs()) / 86_400_000) * DAY_WIDTH;
    const width = Math.max(18, ((end - start) / 86_400_000) * DAY_WIDTH - 2);
    return { left: left + 1, width };
  }

  protected open(entry: FleetCalendarEntry): void {
    if (entry.reservationId) {
      void this.router.navigate(['/anfitrion/reservas', entry.reservationId]);
    }
  }

  protected async load(): Promise<void> {
    this.loading.set(true);
    this.failed.set(false);
    try {
      const from = drToUtcIso(this.from());
      const to = drToUtcIso(addDays(this.from(), DAYS));
      this.rows.set(await this.api.get<FleetCalendarRow[]>('api/host/calendar', { from, to }));
    } catch {
      this.failed.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}
