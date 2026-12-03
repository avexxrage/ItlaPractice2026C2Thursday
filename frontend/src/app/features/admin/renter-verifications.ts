import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Api } from '../../core/api';
import { DrDatePipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { RenterVerification } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { FileImage } from '../../shared/file-image';
import { EmptyState, PageHead } from '../../shared/ui';

@Component({
  selector: 'app-renter-verifications',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FileImage, EmptyState, PageHead, TranslatePipe, DrDatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'admin.renterVerifications' | t" back="/admin" />
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else {
        @for (v of items(); track v.userId) {
          <article class="card stack-s item">
            <div class="row between">
              <h3>{{ v.fullName }}</h3>
              <span class="tiny faint">{{ v.submittedAt | drDate: 'datetime' }}</span>
            </div>
            <p class="small muted">{{ v.email }} · {{ v.phoneNumber }}</p>
            <div class="kv"><span>{{ 'auth.idNumber' | t }}</span><span>{{ v.identificationNumber }}</span></div>
            <div class="kv"><span>{{ 'auth.dateOfBirth' | t }}</span><span>{{ v.dateOfBirth | drDate }}</span></div>
            <div class="kv"><span>{{ 'verification.licenseNumber' | t }}</span><span>{{ v.driverLicenseNumber }}</span></div>
            <div class="kv"><span>{{ 'verification.licenseExpiration' | t }}</span><span>{{ v.driverLicenseExpiration | drDate }}</span></div>
            <div class="docs">
              <figure>
                <app-file-image [key]="v.identityDocumentFile" [lazy]="false" />
                <figcaption class="tiny muted">{{ 'verification.idPhoto' | t }}</figcaption>
              </figure>
              <figure>
                <app-file-image [key]="v.driverLicenseFile" [lazy]="false" />
                <figcaption class="tiny muted">{{ 'verification.licensePhoto' | t }}</figcaption>
              </figure>
            </div>
            <div class="grid-2">
              <button type="button" class="btn danger-outline" (click)="reject(v)">{{ 'admin.reject' | t }}</button>
              <button type="button" class="btn" (click)="approve(v)">{{ 'admin.approve' | t }}</button>
            </div>
          </article>
        } @empty {
          <app-empty icon="check" [title]="'admin.nothingPending' | t" />
        }
      }
    </div>
  `,
  styles: `
    .item { margin-bottom: 16px; }
    .docs { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; margin: 8px 0; }
    figure { margin: 0; }
    figure app-file-image { aspect-ratio: 16 / 10; border-radius: var(--radius); }
  `,
})
export class RenterVerificationsPage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);
  protected readonly items = signal<RenterVerification[]>([]);
  protected readonly loading = signal(true);

  constructor() {
    this.api
      .get<RenterVerification[]>('api/admin/renter-verifications')
      .then((list) => this.items.set(list))
      .catch((error) => this.toast.error(error))
      .finally(() => this.loading.set(false));
  }

  protected async approve(v: RenterVerification): Promise<void> {
    if (!(await this.dialog.confirm({ title: this.i18n.t('admin.approveConfirm', { name: v.fullName }) }))) return;
    await this.done(v, () => this.api.post(`api/admin/renter-verifications/${v.userId}/approve`));
  }

  protected async reject(v: RenterVerification): Promise<void> {
    const reason = await this.dialog.prompt({
      title: this.i18n.t('admin.rejectTitle'),
      danger: true,
      input: { label: this.i18n.t('admin.rejectReason'), minLength: 3, multiline: true },
    });
    if (reason === null) return;
    await this.done(v, () => this.api.post(`api/admin/renter-verifications/${v.userId}/reject`, { reason }));
  }

  private async done(v: RenterVerification, call: () => Promise<unknown>): Promise<void> {
    try {
      await call();
      this.items.update((list) => list.filter((x) => x.userId !== v.userId));
      this.toast.success(this.i18n.t('common.saved'));
    } catch (error) {
      this.toast.error(error);
    }
  }
}
