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
import { Router, RouterLink } from '@angular/router';
import { Api, statusOf } from '../../core/api';
import { AgoPipe, DrDatePipe, MoneyPipe } from '../../core/format';
import { limitUploads, prepareUploads } from '../../core/images';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import {
  InspectionType,
  ReservationAction,
  ReservationView,
  VehicleInspection,
} from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { FileImage } from '../../shared/file-image';
import { Icon } from '../../shared/icon';
import {
  EmptyState,
  LoadError,
  LocalThumb,
  PageHead,
  Sheet,
  StarsInput,
  StatusBadge,
} from '../../shared/ui';

type SheetKind = 'inspection' | 'evidence' | 'deposit' | 'claim' | 'review' | null;

/** Detalle de una reserva para el cliente, el anfitrión o el equipo de administración. */
@Component({
  selector: 'app-reservation-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    FileImage,
    Icon,
    LocalThumb,
    PageHead,
    EmptyState,
    LoadError,
    Sheet,
    StarsInput,
    StatusBadge,
    TranslatePipe,
    MoneyPipe,
    DrDatePipe,
    AgoPipe,
  ],
  templateUrl: './reservation-detail.html',
  styleUrl: './reservation-detail.scss',
})
export class ReservationDetailPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);

  readonly id = input.required<string>();

  protected readonly r = signal<ReservationView | null>(null);
  protected readonly notFound = signal(false);
  protected readonly loadError = signal<string | null>(null);
  /** Acción cuyo formulario quedó a medias (para no borrarlo al reabrir la hoja). */
  private draftFor: ReservationAction | null = null;
  protected readonly working = signal(false);
  protected readonly sheet = signal<SheetKind>(null);

  // Formularios de las hojas.
  protected inspection = { mileage: null as number | null, fuel: 100, observations: '' };
  protected readonly inspectionPhotos = signal<File[]>([]);
  protected readonly evidencePhotos = signal<File[]>([]);
  protected evidenceDescription = '';
  protected evidenceInspectionId = 0;
  protected deposit = { amount: null as number | null, reference: '' };
  protected claim = { description: '', amount: null as number | null };
  protected readonly reviewStars = signal(0);
  protected reviewComment = '';

  protected readonly base = computed(() => {
    const url = this.router.url;
    if (url.startsWith('/anfitrion')) return '/anfitrion/reservas';
    if (url.startsWith('/admin')) return '/admin/reservas';
    return '/viajes';
  });

  protected readonly backLink = computed(() =>
    this.base() === '/admin/reservas' ? '/admin/reclamaciones' : this.base(),
  );

  protected readonly isHost = computed(() => this.r()?.role === 'host');
  protected readonly isRenter = computed(() => this.r()?.role === 'renter');
  protected readonly counterpart = computed(() => {
    const r = this.r();
    return r ? (r.role === 'renter' ? r.host : r.renter) : null;
  });

  protected readonly nextInspectionType = computed<InspectionType>(() =>
    this.r()?.inspections.some((i) => i.type === 'Delivery') ? 'Return' : 'Delivery',
  );

  protected readonly address = computed(() => {
    const r = this.r();
    if (!r) return null;
    return r.deliveryRequested ? r.deliveryAddress : r.pickupAddress;
  });

  protected readonly mapLink = computed(() => {
    const r = this.r();
    const address = this.address();
    if (!r || !address) return null;
    const query = [address, r.city, r.province, 'República Dominicana'].filter(Boolean).join(', ');
    return `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(query)}`;
  });

  /** Acciones principales en el orden en que conviene mostrarlas. */
  protected readonly primaryActions = computed<ReservationAction[]>(() => {
    const order: ReservationAction[] = [
      'accept',
      'registerDeposit',
      'deliveryInspection',
      'start',
      'returnInspection',
      'complete',
      'releaseDeposit',
      'review',
    ];
    const available = this.r()?.availableActions ?? [];
    return order.filter((a) => available.includes(a));
  });

  constructor() {
    effect(() => {
      const id = Number(this.id());
      untracked(() => void this.load(id));
    });
  }

  /** Enlace de WhatsApp; los números de RD de 10 dígitos llevan el código de país 1. */
  protected whatsapp(phone: string): string {
    const digits = phone.replace(/\D/g, '');
    return `https://wa.me/${digits.length === 10 ? '1' + digits : digits}`;
  }

  protected has(action: ReservationAction): boolean {
    return this.r()?.availableActions.includes(action) ?? false;
  }

  protected async load(id = Number(this.id())): Promise<void> {
    try {
      this.loadError.set(null);
      this.r.set(await this.api.get<ReservationView>(`api/reservations/${id}`));
      this.notFound.set(false);
    } catch (error) {
      if (statusOf(error) === 404 || statusOf(error) === 403) {
        this.notFound.set(true);
      } else if (this.r()) {
        this.toast.error(error);
      } else {
        this.loadError.set(this.toast.messageOf(error));
      }
    }
  }

  protected run(action: ReservationAction): void {
    switch (action) {
      case 'accept':
        void this.simple('accept', 'reservation.accepted');
        break;
      case 'start':
        void this.confirmThen('reservation.startConfirm', () =>
          this.simple('start', 'reservation.started'),
        );
        break;
      case 'complete':
        void this.confirmThen('reservation.completeConfirm', () =>
          this.simple('complete', 'reservation.completed'),
        );
        break;
      case 'releaseDeposit':
        void this.confirmThen('reservation.releaseConfirm', () =>
          this.simple('release-deposit', 'reservation.released'),
        );
        break;
      case 'registerDeposit':
        this.deposit = { amount: this.r()?.deposit?.calculatedAmount ?? null, reference: '' };
        this.sheet.set('deposit');
        break;
      case 'deliveryInspection':
      case 'returnInspection':
        // Si se cerró la hoja sin enviar, se conservan las fotos y los datos escritos.
        if (this.draftFor !== action) {
          this.inspection = { mileage: null, fuel: 100, observations: '' };
          this.inspectionPhotos.set([]);
          this.draftFor = action;
        }

        this.sheet.set('inspection');
        break;
      case 'claim':
        if (this.draftFor !== action) {
          this.claim = { description: '', amount: null };
          this.draftFor = action;
        }

        this.sheet.set('claim');
        break;
      case 'review':
        if (this.draftFor !== action) {
          this.reviewStars.set(0);
          this.reviewComment = '';
          this.draftFor = action;
        }

        this.sheet.set('review');
        break;
      case 'decline':
        void this.withReason('reservation.declineTitle', 'reservation.declineReason', (reason) =>
          this.hostPost('decline', { reason }, 'reservation.declined'),
        );
        break;
      case 'cancel':
        void this.cancel();
        break;
      case 'message':
        void this.router.navigate([this.base(), this.r()?.id, 'chat']);
        break;
      default:
        break;
    }
  }

  protected openEvidence(inspection: VehicleInspection): void {
    this.evidenceInspectionId = inspection.id;
    this.evidenceDescription = '';
    this.evidencePhotos.set([]);
    this.sheet.set('evidence');
  }

  protected async pickPhotos(event: Event, target: 'inspection' | 'evidence'): Promise<void> {
    const input = event.target as HTMLInputElement;
    const signalRef = target === 'inspection' ? this.inspectionPhotos : this.evidencePhotos;
    const { accepted, tooLarge, overLimit } = limitUploads(
      await prepareUploads(input.files),
      20 - signalRef().length,
    );
    input.value = '';
    if (tooLarge) this.toast.info(this.i18n.t('upload.tooLarge'));
    if (overLimit) this.toast.info(this.i18n.t('upload.maxPhotos', { max: 20 }));
    signalRef.set([...signalRef(), ...accepted]);
  }

  protected removePhoto(index: number, target: 'inspection' | 'evidence'): void {
    const signalRef = target === 'inspection' ? this.inspectionPhotos : this.evidencePhotos;
    signalRef.set(signalRef().filter((_, i) => i !== index));
  }

  protected async submitInspection(): Promise<void> {
    const r = this.r();
    if (!r || this.inspection.mileage === null || this.inspectionPhotos().length < 4) {
      return;
    }

    const form = new FormData();
    form.append('type', this.nextInspectionType());
    form.append('mileage', String(this.inspection.mileage));
    form.append('fuelLevelPercentage', String(this.inspection.fuel));
    if (this.inspection.observations.trim()) {
      form.append('observations', this.inspection.observations.trim());
    }

    for (const photo of this.inspectionPhotos()) {
      form.append('photos', photo, photo.name);
    }

    await this.submitWith(
      () => this.api.post<ReservationView>(`api/host/reservations/${r.id}/inspections`, form),
      'reservation.inspectionSaved',
    );
  }

  protected async submitEvidence(): Promise<void> {
    const r = this.r();
    if (!r || this.evidencePhotos().length === 0) {
      return;
    }

    const form = new FormData();
    for (const photo of this.evidencePhotos()) {
      form.append('photos', photo, photo.name);
    }

    if (this.evidenceDescription.trim()) {
      form.append('description', this.evidenceDescription.trim());
    }

    await this.submitWith(
      () =>
        this.api.post<ReservationView>(
          `api/reservations/${r.id}/inspections/${this.evidenceInspectionId}/evidence`,
          form,
        ),
      'reservation.evidenceSaved',
    );
  }

  protected async submitDeposit(): Promise<void> {
    const r = this.r();
    if (!r || !this.deposit.amount || !this.deposit.reference.trim()) {
      return;
    }

    await this.submitWith(
      () =>
        this.api.post<ReservationView>(`api/host/reservations/${r.id}/deposit`, {
          heldAmount: this.deposit.amount,
          reference: this.deposit.reference.trim(),
        }),
      'reservation.depositSaved',
    );
  }

  protected async submitClaim(): Promise<void> {
    const r = this.r();
    if (!r || this.claim.description.trim().length < 10 || !this.claim.amount) {
      return;
    }

    await this.submitWith(
      () =>
        this.api.post<ReservationView>(`api/host/reservations/${r.id}/claims`, {
          description: this.claim.description.trim(),
          claimedAmount: this.claim.amount,
        }),
      'reservation.claimSaved',
    );
  }

  protected async submitReview(): Promise<void> {
    const r = this.r();
    if (!r || this.reviewStars() < 1) {
      return;
    }

    const path =
      r.role === 'host'
        ? `api/host/reservations/${r.id}/review`
        : `api/reservations/${r.id}/review`;
    this.working.set(true);
    try {
      await this.api.post(path, {
        rating: this.reviewStars(),
        comment: this.reviewComment.trim() || null,
      });
      this.sheet.set(null);
      this.toast.success(this.i18n.t('reservation.reviewSaved'));
      await this.load();
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.working.set(false);
    }
  }

  private async cancel(): Promise<void> {
    const r = this.r();
    if (!r) return;
    const message =
      r.role === 'renter'
        ? this.i18n.t(r.freeCancellationNow ? 'reservation.cancelFree' : 'reservation.cancelLate')
        : this.i18n.t('reservation.cancelHost');
    const reason = await this.dialog.prompt({
      title: this.i18n.t('reservation.cancelTitle'),
      message,
      confirmText: this.i18n.t('reservation.cancelConfirm'),
      cancelText: this.i18n.t('common.back'),
      danger: true,
      input: { label: this.i18n.t('reservation.reason'), minLength: 3, multiline: true },
    });
    if (reason === null) return;

    const path =
      r.role === 'host'
        ? `api/host/reservations/${r.id}/cancel`
        : `api/reservations/${r.id}/cancel`;
    await this.submitWith(
      () => this.api.post<ReservationView>(path, { reason }),
      'reservation.cancelled',
    );
  }

  private async withReason(
    titleKey: string,
    labelKey: string,
    action: (reason: string) => Promise<void>,
  ): Promise<void> {
    const reason = await this.dialog.prompt({
      title: this.i18n.t(titleKey),
      danger: true,
      input: { label: this.i18n.t(labelKey), minLength: 3, multiline: true },
    });
    if (reason !== null) {
      await action(reason);
    }
  }

  private async confirmThen(key: string, action: () => Promise<void>): Promise<void> {
    if (await this.dialog.confirm({ title: this.i18n.t(key) })) {
      await action();
    }
  }

  private simple(path: string, successKey: string): Promise<void> {
    return this.hostPost(path, {}, successKey);
  }

  private hostPost(path: string, body: unknown, successKey: string): Promise<void> {
    const id = this.r()?.id;
    return this.submitWith(
      () => this.api.post<ReservationView>(`api/host/reservations/${id}/${path}`, body),
      successKey,
    );
  }

  private async submitWith(
    call: () => Promise<ReservationView>,
    successKey: string,
  ): Promise<void> {
    this.working.set(true);
    try {
      this.r.set(await call());
      this.sheet.set(null);
      this.draftFor = null;
      this.toast.success(this.i18n.t(successKey));
    } catch (error) {
      this.toast.error(error);
      await this.load();
    } finally {
      this.working.set(false);
    }
  }
}
