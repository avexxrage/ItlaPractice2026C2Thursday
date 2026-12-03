import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { FavoritesService } from '../../core/favorites.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { VehicleCard as VehicleCardModel } from '../../core/models';
import { EmptyState, PageHead } from '../../shared/ui';
import { VehicleCard } from '../../shared/vehicle-card';

@Component({
  selector: 'app-favorites',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, VehicleCard, EmptyState, PageHead, TranslatePipe],
  template: `
    <div class="page">
      <app-page-head [title]="'nav.saved' | t" [back]="null" />
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else if (visible().length === 0) {
        <app-empty icon="heart" [title]="'favorites.empty' | t" [text]="'favorites.emptyText' | t">
          <a routerLink="/" class="btn">{{ 'favorites.explore' | t }}</a>
        </app-empty>
      } @else {
        <div class="grid">
          @for (v of visible(); track v.id) {
            <app-vehicle-card [vehicle]="v" />
          }
        </div>
      }
    </div>
  `,
  styles: `
    .grid { display: grid; gap: 24px 16px; grid-template-columns: 1fr; }
    @media (min-width: 600px) { .grid { grid-template-columns: 1fr 1fr; } }
    @media (min-width: 900px) { .grid { grid-template-columns: repeat(3, 1fr); } }
  `,
})
export class FavoritesPage {
  private readonly api = inject(Api);
  private readonly favorites = inject(FavoritesService);
  protected readonly loading = signal(true);
  private readonly items = signal<VehicleCardModel[]>([]);
  /** Al quitar un favorito desaparece de la lista sin recargar. */
  protected readonly visible = computed(() => this.items().filter((v) => this.favorites.ids().has(v.id)));

  constructor() {
    this.api
      .get<VehicleCardModel[]>('api/me/favorites')
      .then((items) => this.items.set(items))
      .catch(() => this.items.set([]))
      .finally(() => this.loading.set(false));
  }
}
