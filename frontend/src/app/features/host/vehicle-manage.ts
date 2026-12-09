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
import { Api } from '../../core/api';
import { DrDatePipe, MoneyPipe, addDays, drToUtcIso, drToday } from '../../core/format';
import { limitUploads, prepareUploads } from '../../core/images';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import {
  AvailabilityBlock,
  DOCUMENT_TYPES,
  DocumentType,
  HostVehicle,
  VehicleDetail,
  VehicleDocument,
  VehiclePhoto,
} from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { FileImage, openPrivateFile } from '../../shared/file-image';
import { FilePicker } from '../../shared/file-picker';
import { Icon } from '../../shared/icon';
import { RangeCalendar } from '../../shared/range-calendar';
import { PageHead, Sheet, StatusBadge } from '../../shared/ui';

type Tab = 'resumen' | 'fotos' | 'documentos' | 'disponibilidad';
const MAX_PHOTOS = 10;

@Component({
  selector: 'app-vehicle-manage',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    FileImage,
    FilePicker,
    Icon,
    RangeCalendar,
    PageHead,
    Sheet,
    StatusBadge,
    TranslatePipe,
    MoneyPipe,
    DrDatePipe,
  ],
  templateUrl: './vehicle-manage.html',
  styleUrl: './vehicle-manage.scss',
})
export class VehicleManagePage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);
  protected readonly documentTypes = DOCUMENT_TYPES;
  protected readonly maxPhotos = MAX_PHOTOS;
  protected readonly today = drToday();

  readonly id = input.required<string>();
  readonly tab = input<string | undefined>();

  protected readonly current = signal<Tab>('resumen');
  protected readonly vehicle = signal<HostVehicle | null>(null);
  protected readonly photos = signal<VehiclePhoto[]>([]);
  protected readonly documents = signal<VehicleDocument[]>([]);
  protected readonly blocks = signal<AvailabilityBlock[]>([]);
  protected readonly working = signal(false);
  protected readonly uploading = signal(false);

  protected readonly docOpen = signal(false);
  protected readonly docFile = signal<File | null>(null);
  protected doc = { type: 'Registration' as DocumentType, number: '', expiration: '' };

  protected readonly blockOpen = signal(false);
  protected readonly blockStart = signal<string | null>(null);
  protected readonly blockEnd = signal<string | null>(null);
  protected blockNotes = '';

  protected readonly title = computed(() => {
    const v = this.vehicle();
    return v ? `${v.brand} ${v.model} ${v.year}` : '';
  });

  protected readonly checklist = computed(() => {
    const v = this.vehicle();
    return {
      location: !!(v?.province && v.city && v.pickupAddress),
      photos: this.photos().length > 0,
      documents:
        this.documents().some((d) => d.documentType === 'Registration') &&
        this.documents().some((d) => d.documentType === 'Insurance'),
    };
  });

  constructor() {
    effect(() => {
      const tab = this.tab();
      if (
        tab === 'fotos' ||
        tab === 'documentos' ||
        tab === 'disponibilidad' ||
        tab === 'resumen'
      ) {
        untracked(() => this.current.set(tab));
      }
    });

    effect(() => {
      const id = Number(this.id());
      untracked(() => void this.load(id));
    });
  }

  protected select(tab: Tab): void {
    this.current.set(tab);
    void this.router.navigate([], { queryParams: { tab }, replaceUrl: true });
  }

  // ---------- Estado ----------

  protected async setStatus(action: 'publish' | 'pause' | 'maintenance'): Promise<void> {
    this.working.set(true);
    try {
      this.vehicle.set(
        await this.api.post<HostVehicle>(`api/host/vehicles/${this.id()}/${action}`),
      );
      this.toast.success(this.i18n.t(`host.manage.${action}Done`));
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.working.set(false);
    }
  }

  protected async remove(): Promise<void> {
    const ok = await this.dialog.confirm({
      title: this.i18n.t('host.manage.deleteTitle'),
      message: this.i18n.t('host.manage.deleteText'),
      confirmText: this.i18n.t('common.delete'),
      danger: true,
    });
    if (!ok) return;
    try {
      await this.api.delete(`api/host/vehicles/${this.id()}`);
      this.toast.success(this.i18n.t('host.manage.deleted'));
      await this.router.navigateByUrl('/anfitrion/vehiculos', { replaceUrl: true });
    } catch (error) {
      this.toast.error(error);
    }
  }

  // ---------- Fotos ----------

  protected async addPhotos(event: Event): Promise<void> {
    const inputEl = event.target as HTMLInputElement;
    const room = MAX_PHOTOS - this.photos().length;
    const {
      accepted: files,
      tooLarge,
      overLimit,
    } = limitUploads(await prepareUploads(inputEl.files), room);
    inputEl.value = '';
    if (tooLarge) this.toast.info(this.i18n.t('upload.tooLarge'));
    if (overLimit) this.toast.info(this.i18n.t('upload.maxPhotos', { max: MAX_PHOTOS }));
    if (!files.length) return;

    const form = new FormData();
    for (const file of files) {
      form.append('photos', file, file.name);
    }

    this.uploading.set(true);
    try {
      this.photos.set(
        await this.api.post<VehiclePhoto[]>(`api/host/vehicles/${this.id()}/photos`, form),
      );
      await this.refreshVehicle();
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.uploading.set(false);
    }
  }

  protected async setCover(photo: VehiclePhoto): Promise<void> {
    try {
      this.photos.set(
        await this.api.post<VehiclePhoto[]>(
          `api/host/vehicles/${this.id()}/photos/${photo.id}/cover`,
        ),
      );
      await this.refreshVehicle();
    } catch (error) {
      this.toast.error(error);
    }
  }

  protected async removePhoto(photo: VehiclePhoto): Promise<void> {
    const ok = await this.dialog.confirm({
      title: this.i18n.t('host.manage.removePhoto'),
      confirmText: this.i18n.t('common.delete'),
      danger: true,
    });
    if (!ok) return;
    try {
      this.photos.set(
        await this.api.delete<VehiclePhoto[]>(`api/host/vehicles/${this.id()}/photos/${photo.id}`),
      );
      await this.refreshVehicle();
    } catch (error) {
      this.toast.error(error);
    }
  }

  // ---------- Documentos ----------

  protected openDocument(): void {
    this.doc = { type: 'Registration', number: '', expiration: '' };
    this.docFile.set(null);
    this.docOpen.set(true);
  }

  protected async saveDocument(): Promise<void> {
    const file = this.docFile();
    if (!file || !this.doc.expiration) return;
    const form = new FormData();
    form.append('documentType', this.doc.type);
    if (this.doc.number.trim()) form.append('documentNumber', this.doc.number.trim());
    form.append('expirationDate', drToUtcIso(this.doc.expiration, '12:00'));
    form.append('file', file, file.name);
    this.working.set(true);
    try {
      await this.api.post<VehicleDocument>(`api/host/vehicles/${this.id()}/documents`, form);
      this.documents.set(
        await this.api.get<VehicleDocument[]>(`api/host/vehicles/${this.id()}/documents`),
      );
      this.docOpen.set(false);
      this.toast.success(this.i18n.t('host.manage.documentSent'));
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.working.set(false);
    }
  }

  protected async viewDocument(doc: VehicleDocument): Promise<void> {
    if (doc.fileReference) {
      await openPrivateFile(this.api, doc.fileReference).catch((error) => this.toast.error(error));
    }
  }

  protected async removeDocument(doc: VehicleDocument): Promise<void> {
    const ok = await this.dialog.confirm({
      title: this.i18n.t('host.manage.removeDocument'),
      confirmText: this.i18n.t('common.delete'),
      danger: true,
    });
    if (!ok) return;
    try {
      await this.api.delete(`api/host/vehicles/${this.id()}/documents/${doc.id}`);
      this.documents.update((list) => list.filter((d) => d.id !== doc.id));
    } catch (error) {
      this.toast.error(error);
    }
  }

  // ---------- Bloqueos ----------

  /** Los bloqueos se guardan con fin exclusivo; se muestra el último día bloqueado. */
  protected lastBlockedDay(endDate: string): string {
    return new Date(Date.parse(endDate) - 1).toISOString();
  }

  protected openBlock(): void {
    this.blockStart.set(null);
    this.blockEnd.set(null);
    this.blockNotes = '';
    this.blockOpen.set(true);
  }

  protected async saveBlock(): Promise<void> {
    const start = this.blockStart();
    if (!start) return;
    // El último día elegido también queda bloqueado (fin exclusivo al día siguiente).
    const end = addDays(this.blockEnd() ?? start, 1);
    this.working.set(true);
    try {
      await this.api.post<AvailabilityBlock>(`api/host/vehicles/${this.id()}/blocks`, {
        startDate: drToUtcIso(start),
        endDate: drToUtcIso(end),
        notes: this.blockNotes.trim() || null,
      });
      this.blocks.set(
        (await this.api.get<AvailabilityBlock[]>(`api/host/vehicles/${this.id()}/blocks`)).filter(
          (b) => !b.isAvailable,
        ),
      );
      this.blockOpen.set(false);
      this.toast.success(this.i18n.t('host.manage.blockSaved'));
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.working.set(false);
    }
  }

  protected async removeBlock(block: AvailabilityBlock): Promise<void> {
    try {
      await this.api.delete(`api/host/vehicles/${this.id()}/blocks/${block.id}`);
      this.blocks.update((list) => list.filter((b) => b.id !== block.id));
    } catch (error) {
      this.toast.error(error);
    }
  }

  private async load(id: number): Promise<void> {
    try {
      const [vehicle, detail, documents, blocks] = await Promise.all([
        this.api.get<HostVehicle>(`api/host/vehicles/${id}/edit`),
        this.api.get<VehicleDetail>(`api/host/vehicles/${id}`),
        this.api.get<VehicleDocument[]>(`api/host/vehicles/${id}/documents`),
        this.api.get<AvailabilityBlock[]>(`api/host/vehicles/${id}/blocks`),
      ]);
      this.vehicle.set(vehicle);
      this.photos.set(detail.photos);
      this.documents.set(documents);
      this.blocks.set(blocks.filter((b) => !b.isAvailable));
    } catch (error) {
      this.toast.error(error);
      await this.router.navigateByUrl('/anfitrion/vehiculos', { replaceUrl: true });
    }
  }

  private async refreshVehicle(): Promise<void> {
    this.vehicle.set(await this.api.get<HostVehicle>(`api/host/vehicles/${this.id()}/edit`));
  }
}
