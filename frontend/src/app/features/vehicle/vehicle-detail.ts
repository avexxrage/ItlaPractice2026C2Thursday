import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api, statusOf } from '../../core/api';
import { FavoritesService } from '../../core/favorites.service';
import { AgoPipe, DrDatePipe, MoneyPipe, drToUtcIso, drToday } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { BusyRange, PagedResult, QuoteResponse, Review, VehicleDetail } from '../../core/models';
import { FileImage } from '../../shared/file-image';
import { Icon } from '../../shared/icon';
import { RangeCalendar } from '../../shared/range-calendar';
import { EmptyState, PageHead, Sheet } from '../../shared/ui';

export const TIME_OPTIONS = Array.from({ length: 31 }, (_, i) => {
  const minutes = 6 * 60 + i * 30; // de 6:00 a 21:00
  return `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
});

@Component({
  selector: 'app-vehicle-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, FileImage, Icon, RangeCalendar, Sheet, EmptyState, PageHead, TranslatePipe, MoneyPipe, DrDatePipe, AgoPipe],
  templateUrl: './vehicle-detail.html',
  styleUrl: './vehicle-detail.scss',
})
export class VehicleDetailPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  protected readonly favorites = inject(FavoritesService);
  protected readonly times = TIME_OPTIONS;
  protected readonly today = drToday();

  readonly id = input.required<string>();
  /** Fechas que vienen de la búsqueda. */
  readonly desde = input<string | undefined>();
  readonly hasta = input<string | undefined>();

  protected readonly vehicle = signal<VehicleDetail | null>(null);
  protected readonly notFound = signal(false);
  protected readonly loadError = signal(false);
  protected readonly busy = signal<BusyRange[]>([]);
  protected readonly reviews = signal<Review[]>([]);
  protected readonly reviewTotal = signal(0);
  protected readonly reviewPage = signal(1);
  protected readonly photoIndex = signal(0);

  protected readonly start = signal<string | null>(null);
  protected readonly end = signal<string | null>(null);
  protected readonly pickupTime = signal('10:00');
  protected readonly returnTime = signal('10:00');
  protected readonly datesOpen = signal(false);
  protected readonly quote = signal<QuoteResponse | null>(null);
  protected readonly quoteError = signal<string | null>(null);
  protected readonly quoting = signal(false);

  protected readonly saved = computed(() => {
    const v = this.vehicle();
    return v ? this.favorites.ids().has(v.id) : false;
  });

  protected readonly title = computed(() => {
    const v = this.vehicle();
    return v ? `${v.brand} ${v.model} ${v.year}` : '';
  });

  constructor() {
    effect(() => {
      const id = Number(this.id());
      untracked(() => void this.load(id));
    });

    effect(() => {
      const desde = this.desde();
      const hasta = this.hasta();
      untracked(() => {
        if (desde && hasta && /^\d{4}-\d{2}-\d{2}$/.test(desde) && /^\d{4}-\d{2}-\d{2}$/.test(hasta) && desde >= this.today && hasta > desde) {
          this.start.set(desde);
          this.end.set(hasta);
        }
      });
    });

    // Cotiza cada vez que cambian las fechas u horas.
    effect(() => {
      const vehicle = this.vehicle();
      const start = this.start();
      const end = this.end();
      const pickup = this.pickupTime();
      const ret = this.returnTime();
      untracked(() => {
        if (vehicle && start && end) {
          void this.requestQuote(vehicle.id, drToUtcIso(start, pickup), drToUtcIso(end, ret));
        } else {
          this.quote.set(null);
          this.quoteError.set(null);
        }
      });
    });
  }

  protected onScroll(event: Event): void {
    const el = event.target as HTMLElement;
    this.photoIndex.set(Math.round(el.scrollLeft / Math.max(1, el.clientWidth)));
  }

  protected async moreReviews(): Promise<void> {
    const v = this.vehicle();
    if (!v) {
      return;
    }

    const next = this.reviewPage() + 1;
    const page = await this.api.get<PagedResult<Review>>(`api/vehicles/${v.id}/reviews`, { page: next, pageSize: 5 });
    this.reviews.set([...this.reviews(), ...page.items]);
    this.reviewPage.set(next);
  }

  protected continue(): void {
    const v = this.vehicle();
    const start = this.start();
    const end = this.end();
    if (!v || !start || !end) {
      this.datesOpen.set(true);
      return;
    }

    void this.router.navigate(['/reservar', v.id], {
      queryParams: { desde: start, hasta: end, recogida: this.pickupTime(), devolucion: this.returnTime() },
    });
  }

  protected share(): void {
    const url = window.location.href;
    if (navigator.share) {
      void navigator.share({ title: this.title(), url }).catch(() => undefined);
    } else {
      void navigator.clipboard?.writeText(url);
    }
  }

  private async load(id: number): Promise<void> {
    this.vehicle.set(null);
    this.notFound.set(false);
    this.loadError.set(false);
    if (!Number.isInteger(id) || id <= 0) {
      this.notFound.set(true);
      return;
    }

    try {
      const [vehicle, busy, reviews] = await Promise.all([
        this.api.get<VehicleDetail>(`api/vehicles/${id}`),
        this.api.get<BusyRange[]>(`api/vehicles/${id}/calendar`, { from: new Date().toISOString(), to: new Date(Date.now() + 180 * 86_400_000).toISOString() }),
        this.api.get<PagedResult<Review>>(`api/vehicles/${id}/reviews`, { page: 1, pageSize: 5 }),
      ]);
      this.vehicle.set(vehicle);
      this.busy.set(busy);
      this.reviews.set(reviews.items);
      this.reviewTotal.set(reviews.total);
      this.reviewPage.set(1);
    } catch (error) {
      if (statusOf(error) === 404) {
        this.notFound.set(true);
      } else {
        this.loadError.set(true);
      }
    }
  }

  protected retry(): void {
    void this.load(Number(this.id()));
  }

  private async requestQuote(id: number, start: string, end: string): Promise<void> {
    this.quoting.set(true);
    this.quoteError.set(null);
    try {
      const quote = await this.api.get<QuoteResponse>(`api/vehicles/${id}/quote`, { start, end, delivery: false });
      this.quote.set(quote);
      this.quoteError.set(quote.available ? null : quote.unavailableReason);
    } catch (error) {
      this.quote.set(null);
      const problem = (error as { error?: { detail?: string } })?.error;
      this.quoteError.set(problem?.detail ?? null);
    } finally {
      this.quoting.set(false);
    }
  }
}
