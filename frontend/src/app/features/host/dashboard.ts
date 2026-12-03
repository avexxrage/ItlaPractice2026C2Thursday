import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { DrDatePipe, MoneyPipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { HostDashboard } from '../../core/models';
import { Icon } from '../../shared/icon';
import { EmptyState, StatusBadge } from '../../shared/ui';

@Component({
  selector: 'app-host-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon, EmptyState, StatusBadge, TranslatePipe, MoneyPipe, DrDatePipe],
  template: `
    <div class="page">
      <header class="page-head">
        <h1>{{ 'host.dashboard.title' | t }}</h1>
        <a class="btn small" routerLink="/anfitrion/vehiculos/nuevo"><app-icon name="plus" [size]="18" />{{ 'host.vehicles.add' | t }}</a>
      </header>

      @if (auth.user()?.host; as host) {
        @if (host.verificationStatus !== 'Verified') {
          <div class="notice" [class.warning]="host.verificationStatus === 'Pending'" [class.danger]="host.verificationStatus === 'Rejected'">
            <app-icon name="shield" />
            <span>{{ ('host.dashboard.verification' + host.verificationStatus) | t }}</span>
          </div>
        }
      }

      @if (data(); as d) {
        <section class="stats">
          <a class="stat card tap" routerLink="/anfitrion/reservas" [queryParams]="{ estado: 'Pending' }" [class.hot]="d.pendingRequests > 0">
            <span class="value">{{ d.pendingRequests }}</span><span class="label small">{{ 'host.dashboard.pending' | t }}</span>
          </a>
          <a class="stat card tap" routerLink="/anfitrion/reservas" [queryParams]="{ estado: 'Confirmed' }">
            <span class="value">{{ d.upcomingTrips }}</span><span class="label small">{{ 'host.dashboard.upcoming' | t }}</span>
          </a>
          <a class="stat card tap" routerLink="/anfitrion/reservas" [queryParams]="{ estado: 'Active' }">
            <span class="value">{{ d.activeTrips }}</span><span class="label small">{{ 'host.dashboard.active' | t }}</span>
          </a>
          <div class="stat card">
            <span class="value">{{ d.occupancyNext30Days }}%</span><span class="label small">{{ 'host.dashboard.occupancy' | t }}</span>
          </div>
        </section>

        <section class="section">
          <h2>{{ 'host.dashboard.earnings' | t }}</h2>
          <div class="earnings card">
            <div>
              <p class="small muted">{{ 'host.dashboard.thisMonth' | t }}</p>
              <p class="big">{{ d.earnings.earnedThisMonth | money }}</p>
            </div>
            <div class="grid-3">
              <div><p class="tiny muted">{{ 'host.dashboard.total' | t }}</p><p class="bold">{{ d.earnings.totalEarned | money }}</p></div>
              <div><p class="tiny muted">{{ 'host.dashboard.upcomingMoney' | t }}</p><p class="bold">{{ d.earnings.upcoming | money }}</p></div>
              <div><p class="tiny muted">{{ 'host.dashboard.trips' | t }}</p><p class="bold">{{ d.earnings.completedTrips }}</p></div>
            </div>
            <p class="tiny muted">{{ 'host.dashboard.earningsNote' | t }}</p>
          </div>
        </section>

        <section class="section">
          <h2>{{ 'host.dashboard.agenda' | t }}</h2>
          @if (d.agenda.length) {
            <div class="list">
              @for (a of d.agenda; track $index) {
                <a class="list-item" [routerLink]="['/anfitrion/reservas', a.reservationId]">
                  <span class="kind" [class.ret]="a.kind === 'return'"><app-icon [name]="a.kind === 'return' ? 'refresh' : 'car'" [size]="18" /></span>
                  <div class="grow">
                    <p class="bold">{{ (a.kind === 'return' ? 'host.dashboard.return' : 'host.dashboard.pickup') | t }} · {{ a.time | drDate: 'datetime' }}</p>
                    <p class="small muted ellipsis">{{ a.vehicleTitle }} · {{ a.renterName }}</p>
                  </div>
                  <app-status kind="reservation" [value]="a.status" />
                </a>
              }
            </div>
          } @else {
            <p class="muted">{{ 'host.dashboard.noAgenda' | t }}</p>
          }
        </section>

        <section class="section">
          <h2>{{ 'host.dashboard.manage' | t }}</h2>
          <nav class="list">
            <a class="list-item" routerLink="/anfitrion/vehiculos"><app-icon name="car" /><span class="grow">{{ 'host.nav.vehicles' | t }}</span><span class="muted small">{{ d.publishedVehicles }}/{{ d.totalVehicles }}</span><app-icon name="chevron-right" class="chev" /></a>
            <a class="list-item" routerLink="/anfitrion/reservas"><app-icon name="list" /><span class="grow">{{ 'host.nav.reservations' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            <a class="list-item" routerLink="/anfitrion/calendario"><app-icon name="calendar" /><span class="grow">{{ 'host.nav.calendar' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            @if (auth.user()?.host?.type === 'RentACarCompany') {
              <a class="list-item" routerLink="/anfitrion/equipo"><app-icon name="users" /><span class="grow">{{ 'host.nav.team' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
              <a class="list-item" routerLink="/anfitrion/empresa"><app-icon name="building" /><span class="grow">{{ 'host.nav.company' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            }
          </nav>
          @if (d.averageRating !== null) {
            <p class="muted small rating-line"><span class="rating"><app-icon name="star" [size]="14" [filled]="true" />{{ d.averageRating }}</span> · {{ 'vehicle.reviewsN' | t: { count: d.reviewCount } }}</p>
          }
        </section>

        @if (d.totalVehicles === 0) {
          <app-empty icon="car" [title]="'host.dashboard.firstVehicle' | t" [text]="'host.dashboard.firstVehicleText' | t">
            <a class="btn" routerLink="/anfitrion/vehiculos/nuevo">{{ 'host.vehicles.add' | t }}</a>
          </app-empty>
        }
      } @else if (failed()) {
        <app-empty icon="alert" [title]="'errors.loadTitle' | t">
          <button type="button" class="btn secondary" (click)="load()">{{ 'common.retry' | t }}</button>
        </app-empty>
      } @else {
        <div class="center-load"><span class="spinner"></span></div>
      }
    </div>
  `,
  styles: `
    .notice { margin-bottom: 16px; }
    .stats { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
    @media (min-width: 720px) { .stats { grid-template-columns: repeat(4, 1fr); } }
    .stat { display: flex; flex-direction: column; gap: 2px; color: inherit; }
    .stat .value { font-size: 1.7rem; font-weight: 750; }
    .stat .label { color: var(--text-2); }
    .stat.hot { border-color: var(--accent); background: var(--accent-soft); }
    .earnings { display: flex; flex-direction: column; gap: 14px; }
    .big { font-size: 1.8rem; font-weight: 750; }
    .grid-3 { display: grid; grid-template-columns: repeat(3, 1fr); gap: 8px; }
    .kind { width: 36px; height: 36px; border-radius: 50%; display: grid; place-items: center; background: var(--brand-soft); color: var(--brand); flex-shrink: 0; }
    .kind.ret { background: var(--info-soft); color: var(--info); }
    .rating-line { margin-top: 10px; }
  `,
})
export class HostDashboardPage {
  private readonly api = inject(Api);
  protected readonly auth = inject(AuthService);
  protected readonly data = signal<HostDashboard | null>(null);
  protected readonly failed = signal(false);

  constructor() {
    void this.load();
    void this.auth.reloadUser().catch(() => undefined);
  }

  protected async load(): Promise<void> {
    this.failed.set(false);
    try {
      this.data.set(await this.api.get<HostDashboard>('api/host/dashboard'));
    } catch {
      this.failed.set(true);
    }
  }
}
