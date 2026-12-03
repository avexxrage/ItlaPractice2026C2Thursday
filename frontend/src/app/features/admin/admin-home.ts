import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { AdminStats } from '../../core/models';
import { Icon } from '../../shared/icon';

@Component({
  selector: 'app-admin-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon, TranslatePipe],
  template: `
    <div class="page">
      <header class="page-head"><h1>{{ 'admin.title' | t }}</h1></header>
      @if (stats(); as s) {
        <section class="tiles">
          <a class="tile card tap" routerLink="/admin/verificaciones" [class.hot]="s.pendingRenterVerifications > 0">
            <app-icon name="user" /><span class="value">{{ s.pendingRenterVerifications }}</span><span class="small muted">{{ 'admin.renterVerifications' | t }}</span>
          </a>
          <a class="tile card tap" routerLink="/admin/anfitriones" [class.hot]="s.pendingProviders + s.pendingCompanies > 0">
            <app-icon name="building" /><span class="value">{{ s.pendingProviders + s.pendingCompanies }}</span><span class="small muted">{{ 'admin.hosts' | t }}</span>
          </a>
          <a class="tile card tap" routerLink="/admin/documentos" [class.hot]="s.pendingVehicleDocuments > 0">
            <app-icon name="file" /><span class="value">{{ s.pendingVehicleDocuments }}</span><span class="small muted">{{ 'admin.documents' | t }}</span>
          </a>
          <a class="tile card tap" routerLink="/admin/reclamaciones" [class.hot]="s.openDamageClaims > 0">
            <app-icon name="flag" /><span class="value">{{ s.openDamageClaims }}</span><span class="small muted">{{ 'admin.claims' | t }}</span>
          </a>
        </section>
        <section class="section">
          <h2>{{ 'admin.platform' | t }}</h2>
          <div class="card">
            <div class="kv"><span>{{ 'admin.users' | t }}</span><span>{{ s.users }}</span></div>
            <div class="kv"><span>{{ 'admin.published' | t }}</span><span>{{ s.publishedVehicles }}</span></div>
            <div class="kv"><span>{{ 'admin.activeReservations' | t }}</span><span>{{ s.activeReservations }}</span></div>
            <div class="kv"><span>{{ 'admin.pendingReservations' | t }}</span><span>{{ s.pendingReservations }}</span></div>
          </div>
          <a class="btn secondary block users" routerLink="/admin/usuarios"><app-icon name="users" [size]="18" />{{ 'admin.manageUsers' | t }}</a>
        </section>
      } @else {
        <div class="center-load"><span class="spinner"></span></div>
      }
    </div>
  `,
  styles: `
    .tiles { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
    @media (min-width: 720px) { .tiles { grid-template-columns: repeat(4, 1fr); } }
    .tile { display: flex; flex-direction: column; gap: 4px; color: inherit; }
    .tile app-icon { color: var(--brand); }
    .tile .value { font-size: 1.7rem; font-weight: 750; }
    .tile.hot { border-color: var(--accent); background: var(--accent-soft); }
    .users { margin-top: 16px; }
  `,
})
export class AdminHomePage {
  private readonly api = inject(Api);
  protected readonly stats = signal<AdminStats | null>(null);

  constructor() {
    this.api.get<AdminStats>('api/admin/stats').then((s) => this.stats.set(s)).catch(() => undefined);
  }
}
