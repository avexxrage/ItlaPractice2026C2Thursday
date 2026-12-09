import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ReservationStatus, ReservationSummary } from '../../core/models';
import { EmptyState, PageHead, LoadError } from '../../shared/ui';
import { ReservationListView } from '../trips/trips';

const STATUSES: (ReservationStatus | 'all')[] = [
  'Pending',
  'Confirmed',
  'Active',
  'Completed',
  'Cancelled',
  'all',
];

@Component({
  selector: 'app-host-reservations',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [EmptyState, LoadError, PageHead, TranslatePipe, ReservationListView],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'host.nav.reservations' | t" back="/anfitrion" />
      <div class="chips status-chips">
        @for (s of statuses; track s) {
          <button type="button" class="chip" [class.on]="current() === s" (click)="select(s)">
            {{ (s === 'all' ? 'explore.all' : 'status.reservation.' + s) | t }}
            @if (counts()[s]; as n) {
              <span class="n">{{ n }}</span>
            }
          </button>
        }
      </div>
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else if (failed()) {
        <app-load-error (retry)="load()" />
      } @else if (visible().length === 0) {
        <app-empty icon="list" [title]="'host.reservations.empty' | t" />
      } @else {
        <app-reservation-list-view [items]="visible()" base="/anfitrion/reservas" />
      }
    </div>
  `,
  styles: `
    .status-chips {
      margin: 0 -16px 16px;
      padding: 0 16px;
    }
    .n {
      background: var(--surface-3);
      color: var(--text);
      border-radius: 9px;
      padding: 0 6px;
      font-size: 0.75rem;
    }
    .chip.on .n {
      background: var(--bg);
    }
  `,
})
export class HostReservationsPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly statuses = STATUSES;
  readonly estado = input<string | undefined>();
  protected readonly current = signal<ReservationStatus | 'all'>('Pending');
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  private readonly all = signal<ReservationSummary[]>([]);

  protected readonly counts = computed(() => {
    const result: Record<string, number> = {};
    for (const r of this.all()) {
      result[r.status] = (result[r.status] ?? 0) + 1;
    }

    return result;
  });

  protected readonly visible = computed(() => {
    const status = this.current();
    const list = status === 'all' ? this.all() : this.all().filter((r) => r.status === status);
    return [...list].sort((a, b) =>
      status === 'Completed' || status === 'Cancelled'
        ? b.startDate.localeCompare(a.startDate)
        : a.startDate.localeCompare(b.startDate),
    );
  });

  constructor() {
    effect(() => {
      const estado = this.estado();
      untracked(() => {
        if (estado && STATUSES.includes(estado as ReservationStatus)) {
          this.current.set(estado as ReservationStatus);
        }
      });
    });

    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failed.set(false);
    this.api
      .get<ReservationSummary[]>('api/host/reservations')
      .then((list) => {
        this.all.set(list);
        // Si no hay solicitudes pendientes, muestra las próximas.
        if (!this.estado() && !list.some((r) => r.status === 'Pending')) {
          this.current.set(list.some((r) => r.status === 'Confirmed') ? 'Confirmed' : 'all');
        }
      })
      .catch(() => this.failed.set(true))
      .finally(() => this.loading.set(false));
  }

  protected select(status: ReservationStatus | 'all'): void {
    this.current.set(status);
    void this.router.navigate([], { queryParams: { estado: status }, replaceUrl: true });
  }
}
