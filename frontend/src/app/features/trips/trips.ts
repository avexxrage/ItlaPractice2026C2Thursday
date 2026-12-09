import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { DrDatePipe, MoneyPipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ReservationSummary } from '../../core/models';
import { FileImage } from '../../shared/file-image';
import { EmptyState, PageHead, StatusBadge, LoadError } from '../../shared/ui';

export type Tab = 'upcoming' | 'past' | 'cancelled';

/** Lista de reservas, reutilizada por el panel del anfitrión. */
@Component({
  selector: 'app-reservation-list-view',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, FileImage, StatusBadge, TranslatePipe, DrDatePipe, MoneyPipe],
  template: `
    <div class="items">
      @for (r of items(); track r.id) {
        <a class="item card tap" [routerLink]="[base(), r.id]">
          <app-file-image class="thumb" [key]="r.coverPhoto" [alt]="r.vehicleTitle" />
          <div class="grow info">
            <div class="row between">
              <app-status kind="reservation" [value]="r.status" />
              <span class="tiny faint">#{{ r.id }}</span>
            </div>
            <h3 class="ellipsis">{{ r.vehicleTitle }}</h3>
            <p class="small muted">
              {{ r.startDate | drDate: 'short' }} – {{ r.endDate | drDate: 'short' }} ·
              {{ 'common.daysN' | t: { count: r.rentalDays } }}
            </p>
            <p class="small muted ellipsis">{{ r.counterpartName }} · {{ r.totalPrice | money }}</p>
          </div>
        </a>
      }
    </div>
  `,
  styles: `
    .items {
      display: flex;
      flex-direction: column;
      gap: 12px;
    }
    .item {
      display: flex;
      gap: 12px;
      padding: 10px;
      color: inherit;
    }
    .thumb {
      width: 104px;
      height: 88px;
      border-radius: var(--radius);
      flex-shrink: 0;
    }
    .info {
      display: flex;
      flex-direction: column;
      gap: 3px;
    }
  `,
})
export class ReservationListView {
  readonly items = input.required<ReservationSummary[]>();
  readonly base = input('/viajes');
}

@Component({
  selector: 'app-trips',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, EmptyState, LoadError, PageHead, TranslatePipe, ReservationListView],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'trips.title' | t" [back]="null" />
      <div class="tabs" role="tablist">
        <button
          type="button"
          class="tab"
          role="tab"
          [class.on]="tab() === 'upcoming'"
          [attr.aria-selected]="tab() === 'upcoming'"
          (click)="tab.set('upcoming')"
        >
          {{ 'trips.upcoming' | t }}
        </button>
        <button
          type="button"
          class="tab"
          role="tab"
          [class.on]="tab() === 'past'"
          [attr.aria-selected]="tab() === 'past'"
          (click)="tab.set('past')"
        >
          {{ 'trips.past' | t }}
        </button>
        <button
          type="button"
          class="tab"
          role="tab"
          [class.on]="tab() === 'cancelled'"
          [attr.aria-selected]="tab() === 'cancelled'"
          (click)="tab.set('cancelled')"
        >
          {{ 'trips.cancelled' | t }}
        </button>
      </div>
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else if (failed()) {
        <app-load-error (retry)="load()" />
      } @else if (visible().length === 0) {
        <app-empty icon="car" [title]="'trips.empty' | t" [text]="'trips.emptyText' | t">
          <a routerLink="/" class="btn">{{ 'favorites.explore' | t }}</a>
        </app-empty>
      } @else {
        <app-reservation-list-view [items]="visible()" base="/viajes" />
      }
    </div>
  `,
})
export class TripsPage {
  private readonly api = inject(Api);
  protected readonly tab = signal<Tab>('upcoming');
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  private readonly all = signal<ReservationSummary[]>([]);
  protected readonly visible = computed(() => filterByTab(this.all(), this.tab()));

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failed.set(false);
    this.api
      .get<ReservationSummary[]>('api/me/trips')
      .then((list) => this.all.set(list))
      .catch(() => this.failed.set(true))
      .finally(() => this.loading.set(false));
  }
}

export function filterByTab(list: ReservationSummary[], tab: Tab): ReservationSummary[] {
  if (tab === 'upcoming') {
    return list
      .filter((r) => r.status === 'Pending' || r.status === 'Confirmed' || r.status === 'Active')
      .sort((a, b) => a.startDate.localeCompare(b.startDate));
  }

  if (tab === 'past') {
    return list
      .filter((r) => r.status === 'Completed')
      .sort((a, b) => b.endDate.localeCompare(a.endDate));
  }

  return list
    .filter((r) => r.status === 'Cancelled')
    .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
}
