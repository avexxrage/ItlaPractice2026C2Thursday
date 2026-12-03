import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, fieldErrors } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { DrDatePipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { SessionUser } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { PageHead } from '../../shared/ui';

@Component({
  selector: 'app-profile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, PageHead, TranslatePipe, DrDatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'account.profile' | t" back="/cuenta" />
      @if (auth.user(); as user) {
        <form class="stack" (ngSubmit)="save()">
          <div class="grid-2">
            <div class="field" [class.invalid]="errors()['firstName']">
              <label for="first">{{ 'auth.firstName' | t }}</label>
              <input id="first" name="first" maxlength="80" [(ngModel)]="form.firstName" required />
              @if (errors()['firstName']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
            <div class="field" [class.invalid]="errors()['lastName']">
              <label for="last">{{ 'auth.lastName' | t }}</label>
              <input id="last" name="last" maxlength="80" [(ngModel)]="form.lastName" required />
              @if (errors()['lastName']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
          </div>
          <div class="field" [class.invalid]="errors()['phoneNumber']">
            <label for="phone">{{ 'auth.phone' | t }}</label>
            <input id="phone" name="phone" type="tel" inputmode="tel" maxlength="20" [(ngModel)]="form.phoneNumber" required />
            @if (errors()['phoneNumber']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="card flat stack-s">
            <div class="kv"><span>{{ 'auth.email' | t }}</span><span>{{ user.email }}</span></div>
            <div class="kv"><span>{{ 'auth.dateOfBirth' | t }}</span><span>{{ user.dateOfBirth | drDate }}</span></div>
            <p class="tiny muted">{{ 'profile.lockedFields' | t }}</p>
          </div>
          <button type="submit" class="btn block" [disabled]="busy()">
            @if (busy()) {
              <span class="spinner"></span>
            }
            {{ 'common.save' | t }}
          </button>
        </form>
      }
    </div>
  `,
})
export class ProfilePage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly auth = inject(AuthService);
  protected readonly busy = signal(false);
  protected readonly errors = signal<Record<string, string>>({});
  protected form = {
    firstName: this.auth.user()?.firstName ?? '',
    lastName: this.auth.user()?.lastName ?? '',
    phoneNumber: this.auth.user()?.phoneNumber ?? '',
  };

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.errors.set({});
    try {
      const user = await this.api.put<SessionUser>('api/me/profile', {
        firstName: this.form.firstName.trim(),
        lastName: this.form.lastName.trim(),
        phoneNumber: this.form.phoneNumber.trim(),
      });
      this.auth.setUser(user);
      this.toast.success(this.i18n.t('common.saved'));
    } catch (error) {
      this.errors.set(fieldErrors(error));
      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }
}
