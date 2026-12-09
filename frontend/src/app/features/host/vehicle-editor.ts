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
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api, fieldErrors } from '../../core/api';
import { BackService } from '../../core/back.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import {
  FUEL_TYPES,
  HostVehicle,
  TRANSMISSIONS,
  VEHICLE_CATEGORIES,
  VehicleCreateRequest,
} from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';
import { LoadError, PageHead } from '../../shared/ui';

export const PROVINCES = [
  'Azua',
  'Bahoruco',
  'Barahona',
  'Dajabón',
  'Distrito Nacional',
  'Duarte',
  'El Seibo',
  'Elías Piña',
  'Espaillat',
  'Hato Mayor',
  'Hermanas Mirabal',
  'Independencia',
  'La Altagracia',
  'La Romana',
  'La Vega',
  'María Trinidad Sánchez',
  'Monseñor Nouel',
  'Monte Cristi',
  'Monte Plata',
  'Pedernales',
  'Peravia',
  'Puerto Plata',
  'Samaná',
  'San Cristóbal',
  'San José de Ocoa',
  'San Juan',
  'San Pedro de Macorís',
  'Sánchez Ramírez',
  'Santiago',
  'Santiago Rodríguez',
  'Santo Domingo',
  'Valverde',
];

const STEP_FIELDS: Record<number, string[]> = {
  1: [
    'brand',
    'model',
    'year',
    'licensePlate',
    'color',
    'category',
    'transmission',
    'fuelType',
    'seats',
    'mileage',
    'estimatedCommercialValue',
  ],
  2: ['province', 'city', 'pickupAddress'],
  3: [
    'dailyRate',
    'weeklyDiscountPercent',
    'monthlyDiscountPercent',
    'dailyDistanceLimitKm',
    'extraKmPrice',
    'minTripDays',
    'maxTripDays',
    'advanceNoticeHours',
    'deliveryFee',
    'deliveryNotes',
  ],
  4: ['description'],
};

function emptyForm(): VehicleCreateRequest {
  return {
    brand: '',
    model: '',
    year: new Date().getFullYear(),
    licensePlate: '',
    color: '',
    category: 'Sedan',
    transmission: 'Automatic',
    fuelType: 'Gasoline',
    mileage: 0,
    dailyRate: 0,
    estimatedCommercialValue: 0,
    description: '',
    seats: 5,
    province: '',
    city: '',
    pickupAddress: '',
    instantBook: false,
    weeklyDiscountPercent: 0,
    monthlyDiscountPercent: 0,
    dailyDistanceLimitKm: null,
    extraKmPrice: null,
    minTripDays: 1,
    maxTripDays: 30,
    advanceNoticeHours: 2,
    offersDelivery: false,
    deliveryFee: null,
    deliveryNotes: '',
    smokingAllowed: false,
    petsAllowed: false,
    rideshareAllowed: false,
    airportDelivery: false,
  };
}

@Component({
  selector: 'app-vehicle-editor',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, LoadError, PageHead, TranslatePipe],
  templateUrl: './vehicle-editor.html',
  styles: `
    .steps {
      display: flex;
      gap: 6px;
      margin-bottom: 8px;
    }
    .steps span {
      flex: 1;
      height: 4px;
      border-radius: 2px;
      background: var(--surface-3);
    }
    .steps span.on {
      background: var(--brand);
    }
    .step-title {
      margin: 8px 0 16px;
    }
    .toggles {
      border-top: 1px solid var(--border);
    }
    .toggles .switch-row {
      border-bottom: 1px solid var(--border);
    }
    .nav-buttons {
      display: flex;
      gap: 12px;
      margin-top: 24px;
    }
    .nav-buttons .btn:last-child {
      flex: 1;
    }
    .sub {
      margin-left: 0;
      padding: 12px;
      border-radius: var(--radius);
      background: var(--surface-2);
      margin-bottom: 12px;
    }
  `,
})
export class VehicleEditorPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly categories = VEHICLE_CATEGORIES;
  protected readonly transmissions = TRANSMISSIONS;
  protected readonly fuels = FUEL_TYPES;
  protected readonly provinces = PROVINCES;
  protected readonly maxYear = new Date().getFullYear() + 1;

  /** Presente al editar; ausente al crear. */
  readonly id = input<string | undefined>();
  protected readonly isNew = computed(() => !this.id());
  protected readonly step = signal(1);
  protected readonly busy = signal(false);
  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly errors = signal<Record<string, string>>({});
  protected form: VehicleCreateRequest = emptyForm();
  protected kmLimited = false;

  constructor() {
    effect(() => {
      const id = this.id();
      if (id) {
        untracked(() => void this.load(Number(id)));
      }
    });

    // Atrás (flecha o botón de Android) vuelve al paso anterior sin perder lo escrito.
    const backs = inject(BackService);
    effect((onCleanup) => {
      if (this.step() > 1) {
        onCleanup(backs.push(() => this.back()));
      }
    });
  }

  protected retryLoad(): void {
    const id = this.id();
    if (id) {
      void this.load(Number(id));
    }
  }

  protected next(): void {
    const errors = this.validate(this.step());
    this.errors.set(errors);
    if (Object.keys(errors).length === 0) {
      this.step.update((s) => Math.min(4, s + 1));
      window.scrollTo({ top: 0 });
    }
  }

  protected back(): void {
    this.step.update((s) => Math.max(1, s - 1));
    window.scrollTo({ top: 0 });
  }

  protected async save(): Promise<void> {
    for (const step of [1, 2, 3, 4]) {
      const errors = this.validate(step);
      if (Object.keys(errors).length) {
        this.errors.set(errors);
        this.step.set(step);
        return;
      }
    }

    const body: VehicleCreateRequest = {
      ...this.form,
      brand: this.form.brand.trim(),
      model: this.form.model.trim(),
      color: this.form.color.trim(),
      licensePlate: this.form.licensePlate.trim().toUpperCase(),
      city: this.form.city?.trim() ?? '',
      pickupAddress: this.form.pickupAddress?.trim() ?? '',
      description: this.form.description?.trim() || null,
      dailyDistanceLimitKm: this.kmLimited ? this.form.dailyDistanceLimitKm : null,
      extraKmPrice: this.kmLimited ? this.form.extraKmPrice : null,
      deliveryFee: this.form.offersDelivery ? (this.form.deliveryFee ?? 0) : null,
      deliveryNotes: this.form.offersDelivery ? this.form.deliveryNotes?.trim() || null : null,
      airportDelivery: this.form.offersDelivery && this.form.airportDelivery,
    };

    this.busy.set(true);
    this.errors.set({});
    try {
      if (this.isNew()) {
        const created = await this.api.post<HostVehicle>('api/host/vehicles', body);
        this.toast.success(this.i18n.t('host.editor.created'));
        await this.router.navigate(['/anfitrion/vehiculos', created.id], {
          queryParams: { tab: 'fotos' },
          replaceUrl: true,
        });
      } else {
        const { licensePlate: _plate, ...update } = body;
        await this.api.put<HostVehicle>(`api/host/vehicles/${this.id()}`, update);
        this.toast.success(this.i18n.t('common.saved'));
        await this.router.navigate(['/anfitrion/vehiculos', this.id()], { replaceUrl: true });
      }
    } catch (error) {
      const fields = fieldErrors(error);
      this.errors.set(fields);
      const failedStep = [1, 2, 3, 4].find((s) => STEP_FIELDS[s].some((f) => fields[f]));
      if (failedStep) {
        this.step.set(failedStep);
      }

      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }

  private async load(id: number): Promise<void> {
    this.loading.set(true);
    this.loadError.set(null);
    try {
      const v = await this.api.get<HostVehicle>(`api/host/vehicles/${id}/edit`);
      const s = v.settings;
      this.form = {
        brand: v.brand,
        model: v.model,
        year: v.year,
        licensePlate: v.licensePlate,
        color: v.color,
        category: v.category,
        transmission: v.transmission,
        fuelType: v.fuelType,
        mileage: v.mileage,
        dailyRate: v.dailyRate,
        estimatedCommercialValue: v.estimatedCommercialValue,
        description: v.description ?? '',
        seats: v.seats,
        province: v.province ?? '',
        city: v.city ?? '',
        pickupAddress: v.pickupAddress ?? '',
        instantBook: s?.instantBook ?? false,
        weeklyDiscountPercent: s?.weeklyDiscountPercent ?? 0,
        monthlyDiscountPercent: s?.monthlyDiscountPercent ?? 0,
        dailyDistanceLimitKm: s?.dailyDistanceLimitKm ?? null,
        extraKmPrice: s?.extraKmPrice ?? null,
        minTripDays: s?.minTripDays ?? 1,
        maxTripDays: s?.maxTripDays ?? 30,
        advanceNoticeHours: s?.advanceNoticeHours ?? 2,
        offersDelivery: s?.offersDelivery ?? false,
        deliveryFee: s?.deliveryFee ?? null,
        deliveryNotes: s?.deliveryNotes ?? '',
        smokingAllowed: s?.smokingAllowed ?? false,
        petsAllowed: s?.petsAllowed ?? false,
        rideshareAllowed: s?.rideshareAllowed ?? false,
        airportDelivery: s?.airportDelivery ?? false,
      };
      this.kmLimited = this.form.dailyDistanceLimitKm !== null;
    } catch (error) {
      // Sin los datos reales no se muestra el formulario, para no guardar encima del vehículo.
      this.loadError.set(this.toast.messageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  private validate(step: number): Record<string, string> {
    const t = (key: string, params?: Record<string, number>) => this.i18n.t(key, params);
    const f = this.form;
    const e: Record<string, string> = {};
    const positive = (v: number | null | undefined) => typeof v === 'number' && v > 0;
    if (step === 1) {
      if (!f.brand.trim()) e['brand'] = t('validation.required');
      if (!f.model.trim()) e['model'] = t('validation.required');
      if (!f.year || f.year < 1980 || f.year > this.maxYear)
        e['year'] = t('validation.range', { min: 1980, max: this.maxYear });
      if (this.isNew() && f.licensePlate.trim().length < 5)
        e['licensePlate'] = t('validation.plate');
      if (!f.color.trim()) e['color'] = t('validation.required');
      if (!f.seats || f.seats < 1 || f.seats > 60)
        e['seats'] = t('validation.range', { min: 1, max: 60 });
      if (f.mileage === null || f.mileage < 0) e['mileage'] = t('validation.required');
      if (!positive(f.estimatedCommercialValue))
        e['estimatedCommercialValue'] = t('validation.positive');
    } else if (step === 2) {
      if (!f.province) e['province'] = t('validation.required');
      if (!f.city?.trim()) e['city'] = t('validation.required');
      if (!f.pickupAddress?.trim()) e['pickupAddress'] = t('validation.required');
    } else if (step === 3) {
      if (!positive(f.dailyRate)) e['dailyRate'] = t('validation.positive');
      if (f.weeklyDiscountPercent < 0 || f.weeklyDiscountPercent > 60)
        e['weeklyDiscountPercent'] = t('validation.range', { min: 0, max: 60 });
      if (f.monthlyDiscountPercent < 0 || f.monthlyDiscountPercent > 60)
        e['monthlyDiscountPercent'] = t('validation.range', { min: 0, max: 60 });
      if (this.kmLimited) {
        if (!f.dailyDistanceLimitKm || f.dailyDistanceLimitKm < 50 || f.dailyDistanceLimitKm > 2000)
          e['dailyDistanceLimitKm'] = t('validation.range', { min: 50, max: 2000 });
        if (!positive(f.extraKmPrice)) e['extraKmPrice'] = t('validation.positive');
      }

      if (!f.minTripDays || f.minTripDays < 1 || f.minTripDays > 90)
        e['minTripDays'] = t('validation.range', { min: 1, max: 90 });
      if (!f.maxTripDays || f.maxTripDays < f.minTripDays || f.maxTripDays > 90)
        e['maxTripDays'] = t('validation.range', { min: f.minTripDays || 1, max: 90 });
      if (f.advanceNoticeHours < 0 || f.advanceNoticeHours > 168)
        e['advanceNoticeHours'] = t('validation.range', { min: 0, max: 168 });
      if (f.offersDelivery && (f.deliveryFee === null || f.deliveryFee < 0))
        e['deliveryFee'] = t('validation.required');
    }

    return e;
  }
}
