import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api, fieldErrors } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { DrDatePipe, drToday } from '../../core/format';
import { safeReturnUrl } from '../../core/guards';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { SessionUser } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { FilePicker } from '../../shared/file-picker';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';

@Component({
  selector: 'app-verification',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, FilePicker, Icon, PageHead, TranslatePipe, DrDatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'verification.title' | t" back="/cuenta" />
      @if (auth.user(); as user) {
        @switch (state()) {
          @case ('verified') {
            <div class="notice success">
              <app-icon name="shield" />
              <div>
                <p class="bold">{{ 'verification.verified' | t }}</p>
                <p class="small">
                  {{
                    'verification.licenseUntil'
                      | t: { date: (user.driverLicenseExpiration | drDate) }
                  }}
                </p>
              </div>
            </div>
          }
          @case ('pending') {
            <div class="notice warning">
              <app-icon name="clock" />
              <div>
                <p class="bold">{{ 'verification.pending' | t }}</p>
                <p class="small">{{ 'verification.pendingText' | t }}</p>
              </div>
            </div>
          }
          @case ('rejected') {
            <div class="notice danger">
              <app-icon name="alert" />
              <div>
                <p class="bold">{{ 'verification.rejected' | t }}</p>
                @if (user.renterVerificationNotes) {
                  <p class="small">{{ user.renterVerificationNotes }}</p>
                }
              </div>
            </div>
          }
          @default {
            <p class="muted">{{ 'verification.intro' | t }}</p>
          }
        }

        @if (state() === 'none' || state() === 'rejected' || renewing()) {
          <form class="stack form" (ngSubmit)="submit()">
            <div class="field" [class.invalid]="errors()['driverLicenseNumber']">
              <label for="license">{{ 'verification.licenseNumber' | t }}</label>
              <input
                id="license"
                name="license"
                maxlength="30"
                autocomplete="off"
                [(ngModel)]="licenseNumber"
                required
              />
              @if (errors()['driverLicenseNumber']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
            <div class="field" [class.invalid]="errors()['driverLicenseExpiration']">
              <label for="exp">{{ 'verification.licenseExpiration' | t }}</label>
              <input
                id="exp"
                name="exp"
                type="date"
                [min]="today"
                [(ngModel)]="expiration"
                required
              />
              @if (errors()['driverLicenseExpiration']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
            <div class="field">
              <span class="label">{{ 'verification.idPhoto' | t }}</span>
              <app-file-picker [label]="'verification.idPhotoLabel' | t" [(file)]="identity" />
              @if (errors()['identityDocument']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
            <div class="field">
              <span class="label">{{ 'verification.licensePhoto' | t }}</span>
              <app-file-picker [label]="'verification.licensePhotoLabel' | t" [(file)]="license" />
              @if (errors()['driverLicense']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
            <div class="notice">
              <app-icon name="lock" /><span class="small">{{ 'verification.privacy' | t }}</span>
            </div>
            @if (!identity() || !license()) {
              <p class="tiny muted center">{{ 'verification.bothNeeded' | t }}</p>
            }
            <button type="submit" class="btn block" [disabled]="!canSubmit()">
              @if (busy()) {
                <span class="spinner"></span>
              }
              {{ 'verification.submit' | t }}
            </button>
          </form>
        } @else if (state() === 'verified') {
          <button type="button" class="btn secondary block renew" (click)="renewing.set(true)">
            {{ 'verification.update' | t }}
          </button>
        }
      }
    </div>
  `,
  styles: `
    .form {
      margin-top: 20px;
    }
    .renew {
      margin-top: 20px;
    }
  `,
})
export class VerificationPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly auth = inject(AuthService);
  readonly volver = input<string | undefined>();
  protected readonly today = drToday();

  protected licenseNumber = '';
  protected expiration = '';
  protected readonly identity = signal<File | null>(null);
  protected readonly license = signal<File | null>(null);
  protected readonly busy = signal(false);
  protected readonly renewing = signal(false);
  protected readonly errors = signal<Record<string, string>>({});

  protected readonly state = computed(() => {
    const user = this.auth.user();
    if (!user) return 'none';
    if (user.canRent) return 'verified';
    if (user.renterVerificationStatus === 'Rejected') return 'rejected';
    return user.renterDocumentsSubmitted ? 'pending' : 'none';
  });

  protected readonly canSubmit = computed(
    () => !this.busy() && !!this.identity() && !!this.license(),
  );

  constructor() {
    void this.auth.reloadUser().catch(() => undefined);
  }

  protected async submit(): Promise<void> {
    if (!this.licenseNumber.trim() || !this.expiration) {
      this.errors.set({
        ...(this.licenseNumber.trim()
          ? {}
          : { driverLicenseNumber: this.i18n.t('validation.required') }),
        ...(this.expiration ? {} : { driverLicenseExpiration: this.i18n.t('validation.required') }),
      });
      return;
    }

    const identity = this.identity();
    const license = this.license();
    if (!identity || !license) {
      return;
    }

    const form = new FormData();
    form.append('driverLicenseNumber', this.licenseNumber.trim());
    form.append('driverLicenseExpiration', this.expiration);
    form.append('identityDocument', identity, identity.name);
    form.append('driverLicense', license, license.name);

    this.busy.set(true);
    this.errors.set({});
    try {
      const user = await this.api.post<SessionUser>('api/me/renter-documents', form);
      this.auth.setUser(user);
      this.renewing.set(false);
      this.toast.success(this.i18n.t('verification.sent'));
      const back = this.volver();
      if (back) {
        await this.router.navigateByUrl(safeReturnUrl(back));
      }
    } catch (error) {
      this.errors.set(fieldErrors(error));
      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }
}
