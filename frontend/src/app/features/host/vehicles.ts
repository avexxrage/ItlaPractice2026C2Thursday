import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { MoneyPipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { HostVehicle } from '../../core/models';
import { FileImage } from '../../shared/file-image';
import { Icon } from '../../shared/icon';
import { EmptyState, PageHead, StatusBadge, LoadError } from '../../shared/ui';

@Component({
  selector: 'app-host-vehicles',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    FileImage,
    Icon,
    EmptyState,
    LoadError,
    PageHead,
    StatusBadge,
    TranslatePipe,
    MoneyPipe,
  ],
  template: `
    <div class="page">
      <app-page-head [title]="'host.nav.vehicles' | t" back="/anfitrion">
        <a class="btn small" routerLink="/anfitrion/vehiculos/nuevo"
          ><app-icon name="plus" [size]="18" />{{ 'host.vehicles.add' | t }}</a
        >
      </app-page-head>
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else if (failed()) {
        <app-load-error (retry)="load()" />
      } @else if (items().length === 0) {
        <app-empty
          icon="car"
          [title]="'host.dashboard.firstVehicle' | t"
          [text]="'host.dashboard.firstVehicleText' | t"
        >
          <a class="btn" routerLink="/anfitrion/vehiculos/nuevo">{{ 'host.vehicles.add' | t }}</a>
        </app-empty>
      } @else {
        <div class="grid">
          @for (v of items(); track v.id) {
            <a class="item card tap" [routerLink]="['/anfitrion/vehiculos', v.id]">
              <app-file-image class="thumb" [key]="v.coverPhoto" [alt]="v.brand" />
              <div class="grow info">
                <div class="row between">
                  <app-status kind="vehicle" [value]="v.status" />
                  <span class="tiny faint">{{ v.licensePlate }}</span>
                </div>
                <h3 class="ellipsis">{{ v.brand }} {{ v.model }} {{ v.year }}</h3>
                <p class="small muted">
                  {{ v.dailyRate | money }} {{ 'vehicle.perDay' | t }} ·
                  {{ 'host.vehicles.photosN' | t: { count: v.photoCount } }}
                </p>
                @if (v.status === 'Draft') {
                  <p class="tiny warn">{{ 'host.vehicles.draftHint' | t }}</p>
                }
              </div>
            </a>
          }
        </div>
      }
    </div>
  `,
  styles: `
    .grid {
      display: grid;
      gap: 12px;
    }
    @media (min-width: 720px) {
      .grid {
        grid-template-columns: 1fr 1fr;
      }
    }
    .item {
      display: flex;
      gap: 12px;
      padding: 10px;
      color: inherit;
    }
    .thumb {
      width: 110px;
      height: 88px;
      border-radius: var(--radius);
      flex-shrink: 0;
    }
    .info {
      display: flex;
      flex-direction: column;
      gap: 3px;
      min-width: 0;
    }
    .warn {
      color: var(--warning);
    }
  `,
})
export class HostVehiclesPage {
  private readonly api = inject(Api);
  protected readonly items = signal<HostVehicle[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failed.set(false);
    this.api
      .get<HostVehicle[]>('api/host/vehicles')
      .then((list) => this.items.set(list))
      .catch(() => this.failed.set(true))
      .finally(() => this.loading.set(false));
  }
}
