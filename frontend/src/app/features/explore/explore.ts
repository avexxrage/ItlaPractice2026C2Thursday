import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { Api, statusOf } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { DrDatePipe, drToUtcIso, drToday } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import {
  FUEL_TYPES,
  FuelType,
  PagedResult,
  TRANSMISSIONS,
  TransmissionType,
  VEHICLE_CATEGORIES,
  VehicleCard as VehicleCardModel,
  VehicleCategory,
  VehicleSearchFilter,
  VehicleSortOption,
} from '../../core/models';
import { Icon } from '../../shared/icon';
import { RangeCalendar } from '../../shared/range-calendar';
import { Brand } from '../../shared/brand';
import { EmptyState, Sheet } from '../../shared/ui';
import { VehicleCard } from '../../shared/vehicle-card';

const SORTS: VehicleSortOption[] = [
  'Recommended',
  'PriceAscending',
  'PriceDescending',
  'TopRated',
  'Newest',
];
const PAGE_SIZE = 12;

/** Filtros que viven en la dirección (para volver atrás sin perder la búsqueda). */
interface Filters {
  q: string;
  provincia: string;
  categoria: VehicleCategory | '';
  desde: string;
  hasta: string;
  caja: TransmissionType | '';
  combustible: FuelType | '';
  asientos: number | null;
  min: number | null;
  max: number | null;
  instantanea: boolean;
  entrega: boolean;
  aeropuerto: boolean;
  plataformas: boolean;
  orden: VehicleSortOption;
}

function readFilters(params: Params): Filters {
  const num = (v: unknown) =>
    v === undefined || v === null || v === '' || Number.isNaN(Number(v)) ? null : Number(v);
  const flag = (v: unknown) => v === '1' || v === 'true';
  return {
    q: params['q'] ?? '',
    provincia: params['provincia'] ?? '',
    categoria: VEHICLE_CATEGORIES.includes(params['categoria']) ? params['categoria'] : '',
    desde: /^\d{4}-\d{2}-\d{2}$/.test(params['desde'] ?? '') ? params['desde'] : '',
    hasta: /^\d{4}-\d{2}-\d{2}$/.test(params['hasta'] ?? '') ? params['hasta'] : '',
    caja: TRANSMISSIONS.includes(params['caja']) ? params['caja'] : '',
    combustible: FUEL_TYPES.includes(params['combustible']) ? params['combustible'] : '',
    asientos: num(params['asientos']),
    min: num(params['min']),
    max: num(params['max']),
    instantanea: flag(params['instantanea']),
    entrega: flag(params['entrega']),
    aeropuerto: flag(params['aeropuerto']),
    plataformas: flag(params['plataformas']),
    orden: SORTS.includes(params['orden']) ? params['orden'] : 'Recommended',
  };
}

function toParams(filters: Filters): Params {
  const params: Params = {};
  for (const [key, value] of Object.entries(filters)) {
    if (
      value === '' ||
      value === null ||
      value === false ||
      (key === 'orden' && value === 'Recommended')
    ) {
      continue;
    }

    params[key] = value === true ? '1' : value;
  }

  return params;
}

@Component({
  selector: 'app-explore',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    Icon,
    Brand,
    VehicleCard,
    Sheet,
    RangeCalendar,
    EmptyState,
    TranslatePipe,
    DrDatePipe,
  ],
  templateUrl: './explore.html',
  styleUrl: './explore.scss',
})
export class ExplorePage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly auth = inject(AuthService);
  protected readonly categories = VEHICLE_CATEGORIES;
  protected readonly transmissions = TRANSMISSIONS;
  protected readonly fuels = FUEL_TYPES;
  protected readonly sorts = SORTS;
  protected readonly today = drToday();

  private readonly params = toSignal(this.route.queryParams, { initialValue: {} as Params });
  protected readonly filters = computed(() => readFilters(this.params()));

  protected readonly provinces = signal<string[]>([]);
  protected readonly items = signal<VehicleCardModel[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly loading = signal(true);
  protected readonly loadingMore = signal(false);
  protected readonly error = signal(false);

  protected readonly datesOpen = signal(false);
  protected readonly filtersOpen = signal(false);
  protected readonly draftStart = signal<string | null>(null);
  protected readonly draftEnd = signal<string | null>(null);
  protected draft: Filters = readFilters({});
  protected queryText = '';

  protected readonly hasMore = computed(() => this.items().length < this.total());
  protected readonly extraFilterCount = computed(() => {
    const f = this.filters();
    return [
      f.caja,
      f.combustible,
      f.asientos,
      f.min,
      f.max,
      f.orden !== 'Recommended' ? f.orden : '',
    ].filter((v) => v !== '' && v !== null).length;
  });

  /** Fechas para pasar al detalle del vehículo. */
  protected readonly dateQuery = computed(() => {
    const f = this.filters();
    return f.desde && f.hasta ? { desde: f.desde, hasta: f.hasta } : null;
  });

  constructor() {
    this.api
      .get<string[]>('api/vehicles/provinces')
      .then((list) => this.provinces.set(list))
      .catch(() => undefined);

    effect(() => {
      const filters = this.filters();
      untracked(() => {
        this.queryText = filters.q;
        void this.search(filters, 1);
      });
    });
  }

  protected update(changes: Partial<Filters>): void {
    const next = { ...this.filters(), ...changes };
    void this.router.navigate([], { queryParams: toParams(next), replaceUrl: true });
  }

  protected submitQuery(): void {
    this.update({ q: this.queryText.trim() });
  }

  protected toggle(key: 'instantanea' | 'entrega' | 'aeropuerto' | 'plataformas'): void {
    this.update({ [key]: !this.filters()[key] });
  }

  protected openDates(): void {
    this.draftStart.set(this.filters().desde || null);
    this.draftEnd.set(this.filters().hasta || null);
    this.datesOpen.set(true);
  }

  protected applyDates(): void {
    this.update({ desde: this.draftStart() ?? '', hasta: this.draftEnd() ?? '' });
    this.datesOpen.set(false);
  }

  protected clearDates(): void {
    this.draftStart.set(null);
    this.draftEnd.set(null);
    this.update({ desde: '', hasta: '' });
    this.datesOpen.set(false);
  }

  protected openFilters(): void {
    this.draft = { ...this.filters() };
    this.filtersOpen.set(true);
  }

  protected applyFilters(): void {
    const min = this.draft.min !== null && this.draft.min > 0 ? this.draft.min : null;
    const max = this.draft.max !== null && this.draft.max > 0 ? this.draft.max : null;
    this.update({ ...this.draft, min, max });
    this.filtersOpen.set(false);
  }

  protected resetFilters(): void {
    this.draft = {
      ...this.draft,
      caja: '',
      combustible: '',
      asientos: null,
      min: null,
      max: null,
      orden: 'Recommended',
    };
  }

  protected clearAll(): void {
    void this.router.navigate([], { queryParams: {}, replaceUrl: true });
  }

  protected async loadMore(): Promise<void> {
    await this.search(this.filters(), this.page() + 1);
  }

  protected retry(): void {
    void this.search(this.filters(), 1);
  }

  private async search(filters: Filters, page: number): Promise<void> {
    const first = page === 1;
    first ? this.loading.set(true) : this.loadingMore.set(true);
    this.error.set(false);

    const request: VehicleSearchFilter = {
      query: filters.q || undefined,
      province: filters.provincia || undefined,
      category: filters.categoria || undefined,
      transmission: filters.caja || undefined,
      fuelType: filters.combustible || undefined,
      minSeats: filters.asientos ?? undefined,
      minPrice: filters.min ?? undefined,
      maxPrice: filters.max ?? undefined,
      startDate: filters.desde && filters.hasta ? drToUtcIso(filters.desde, '10:00') : undefined,
      endDate: filters.desde && filters.hasta ? drToUtcIso(filters.hasta, '10:00') : undefined,
      instantBookOnly: filters.instantanea,
      deliveryOnly: filters.entrega,
      airportDeliveryOnly: filters.aeropuerto,
      rideshareOnly: filters.plataformas,
      sort: filters.orden,
      page,
      pageSize: PAGE_SIZE,
    };

    let stale = false;
    try {
      const result = await this.api.get<PagedResult<VehicleCardModel>>(
        'api/vehicles',
        request as Record<string, string | number | boolean | undefined>,
      );
      // Si los filtros cambiaron mientras cargaba, se descarta esta respuesta
      // (y no se quita el indicador de carga, que pertenece a la búsqueda nueva).
      if (filters !== this.filters()) {
        stale = true;
        return;
      }

      this.items.set(first ? result.items : [...this.items(), ...result.items]);
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      if (filters !== this.filters()) {
        stale = true;
        return;
      }

      if (first) {
        this.items.set([]);
        this.total.set(0);
      }

      this.error.set(statusOf(error) !== 400);
    } finally {
      if (!stale) {
        this.loading.set(false);
        this.loadingMore.set(false);
      }
    }
  }
}
