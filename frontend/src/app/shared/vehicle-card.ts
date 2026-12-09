import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FavoritesService } from '../core/favorites.service';
import { MoneyPipe } from '../core/format';
import { TranslatePipe } from '../core/i18n/translate.pipe';
import { VehicleCard as VehicleCardModel } from '../core/models';
import { FileImage } from './file-image';
import { Icon } from './icon';

@Component({
  selector: 'app-vehicle-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, FileImage, Icon, MoneyPipe, TranslatePipe],
  template: `
    @let v = vehicle();
    <a class="card-link" [routerLink]="['/vehiculos', v.id]" [queryParams]="query()">
      <div class="photo">
        <app-file-image [key]="v.coverPhoto" [alt]="v.brand + ' ' + v.model" />
        <div class="tags">
          @if (v.instantBook) {
            <span class="tag"><app-icon name="bolt" [size]="14" />{{ 'vehicle.instant' | t }}</span>
          }
          @if (v.airportDelivery) {
            <span class="tag"
              ><app-icon name="plane" [size]="14" />{{ 'vehicle.airport' | t }}</span
            >
          }
        </div>
      </div>
      <div class="body">
        <div class="row between">
          <h3 class="ellipsis">{{ v.brand }} {{ v.model }} {{ v.year }}</h3>
          @if (v.averageRating !== null) {
            <span class="rating small"
              ><app-icon name="star" [size]="14" [filled]="true" />{{ v.averageRating }}
              <span class="faint">({{ v.reviewCount }})</span></span
            >
          } @else {
            <span class="badge brand">{{ 'vehicle.new' | t }}</span>
          }
        </div>
        <p class="muted small ellipsis">
          {{ 'category.' + v.category | t }} · {{ 'transmission.' + v.transmission | t }} ·
          {{ 'vehicle.seatsN' | t: { count: v.seats } }}
        </p>
        <p class="muted small ellipsis">
          <app-icon name="pin" [size]="14" /> {{ v.city }}{{ v.city && v.province ? ', ' : ''
          }}{{ v.province }}
        </p>
        <div class="row between price-row">
          <p>
            <span class="price">{{ v.dailyRate | money }}</span>
            <span class="muted small">{{ 'vehicle.perDay' | t }}</span>
          </p>
          @if (v.weeklyDiscountPercent > 0) {
            <span class="badge success"
              >-{{ v.weeklyDiscountPercent }}% {{ 'vehicle.weekly' | t }}</span
            >
          }
        </div>
      </div>
    </a>
    <button
      type="button"
      class="fav"
      [class.on]="saved()"
      [attr.aria-label]="(saved() ? 'favorites.remove' : 'favorites.add') | t"
      [attr.aria-pressed]="saved()"
      (click)="favorites.toggle(v.id)"
    >
      <app-icon name="heart" [size]="20" [filled]="saved()" [stroke]="2" />
    </button>
  `,
  styles: `
    :host {
      display: block;
      position: relative;
    }
    .card-link {
      display: block;
      color: inherit;
    }
    .photo {
      position: relative;
      aspect-ratio: 4 / 3;
      border-radius: var(--radius-l);
      overflow: hidden;
    }
    .photo app-file-image {
      width: 100%;
      height: 100%;
    }
    .tags {
      position: absolute;
      left: 10px;
      top: 10px;
      display: flex;
      gap: 6px;
      flex-wrap: wrap;
    }
    .tag {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      background: rgba(255, 255, 255, 0.94);
      color: #17201c;
      font-size: 0.75rem;
      font-weight: 650;
      padding: 4px 8px;
      border-radius: 999px;
    }
    .body {
      padding: 10px 2px 0;
      display: flex;
      flex-direction: column;
      gap: 3px;
    }
    h3 {
      font-size: 1rem;
    }
    .price {
      font-weight: 750;
      font-size: 1.05rem;
    }
    .price-row {
      margin-top: 2px;
    }
    p app-icon {
      vertical-align: -2px;
    }
    .fav {
      position: absolute;
      top: 6px;
      right: 6px;
      width: 44px;
      height: 44px;
      border-radius: 50%;
      border: 0;
      display: grid;
      place-items: center;
      background: rgba(0, 0, 0, 0.28);
      color: #fff;
      cursor: pointer;
    }
    .fav.on {
      color: #ff4d6d;
      background: rgba(255, 255, 255, 0.95);
    }
  `,
})
export class VehicleCard {
  protected readonly favorites = inject(FavoritesService);
  readonly vehicle = input.required<VehicleCardModel>();
  /** Fechas de la búsqueda, para precargarlas en el detalle. */
  readonly query = input<Record<string, string> | null>(null);
  protected readonly saved = computed(() => this.favorites.ids().has(this.vehicle().id));
}
