import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Api } from '../../core/api';
import { DrDatePipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { PendingDocument } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { openPrivateFile } from '../../shared/file-image';
import { Icon } from '../../shared/icon';
import { EmptyState, LoadError, PageHead } from '../../shared/ui';

@Component({
  selector: 'app-admin-documents',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, EmptyState, LoadError, PageHead, TranslatePipe, DrDatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'admin.documents' | t" back="/admin" />
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else if (failed()) {
        <app-load-error (retry)="load()" />
      } @else {
        @for (d of items(); track d.id) {
          <article class="card stack-s item">
            <div class="row between">
              <h3>{{ 'documentType.' + d.documentType | t }}</h3>
              <span class="tiny faint">#{{ d.id }}</span>
            </div>
            <p class="small muted">{{ d.vehicleTitle }}</p>
            @if (d.documentNumber) {
              <div class="kv">
                <span>{{ 'host.manage.documentNumber' | t }}</span
                ><span>{{ d.documentNumber }}</span>
              </div>
            }
            <div class="kv">
              <span>{{ 'host.manage.expiration' | t }}</span
              ><span>{{ d.expirationDate | drDate }}</span>
            </div>
            @if (d.fileReference) {
              <button type="button" class="btn secondary small" (click)="view(d)">
                <app-icon name="eye" [size]="16" />{{ 'common.view' | t }}
              </button>
            }
            <div class="grid-2">
              <button
                type="button"
                class="btn danger-outline small"
                [disabled]="busyId() === d.id"
                (click)="reject(d)"
              >
                {{ 'admin.reject' | t }}
              </button>
              <button
                type="button"
                class="btn small"
                [disabled]="busyId() === d.id"
                (click)="approve(d)"
              >
                {{ 'admin.approve' | t }}
              </button>
            </div>
          </article>
        } @empty {
          <app-empty icon="check" [title]="'admin.nothingPending' | t" />
        }
      }
    </div>
  `,
  styles: `
    .item {
      margin-bottom: 12px;
    }
  `,
})
export class DocumentsPage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);
  protected readonly items = signal<PendingDocument[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly busyId = signal<number | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failed.set(false);
    this.api
      .get<PendingDocument[]>('api/admin/vehicle-documents')
      .then((list) => this.items.set(list))
      .catch(() => this.failed.set(true))
      .finally(() => this.loading.set(false));
  }

  protected view(d: PendingDocument): void {
    if (d.fileReference) {
      void openPrivateFile(this.api, d.fileReference).catch((e) => this.toast.error(e));
    }
  }

  protected async approve(d: PendingDocument): Promise<void> {
    await this.run(d, () => this.api.post(`api/admin/vehicle-documents/${d.id}/approve`));
  }

  protected async reject(d: PendingDocument): Promise<void> {
    const reason = await this.dialog.prompt({
      title: this.i18n.t('admin.rejectTitle'),
      danger: true,
      input: { label: this.i18n.t('admin.rejectReason'), minLength: 3, multiline: true },
    });
    if (reason === null) return;
    await this.run(d, () =>
      this.api.post(`api/admin/vehicle-documents/${d.id}/reject`, { reason }),
    );
  }

  private async run(d: PendingDocument, call: () => Promise<unknown>): Promise<void> {
    if (this.busyId() !== null) return;
    this.busyId.set(d.id);
    try {
      await call();
      this.items.update((list) => list.filter((x) => x.id !== d.id));
      this.toast.success(this.i18n.t('common.saved'));
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.busyId.set(null);
    }
  }
}
