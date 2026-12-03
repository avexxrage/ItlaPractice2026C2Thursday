import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/auth.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { ToastService } from '../../core/toast.service';
import { PageHead } from '../../shared/ui';
import { PASSWORD_RULE } from '../auth/register';

@Component({
  selector: 'app-security',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, PageHead, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'account.security' | t" back="/cuenta" />
      <form class="stack" (ngSubmit)="save()">
        <h2>{{ 'security.changePassword' | t }}</h2>
        <div class="field">
          <label for="current">{{ 'security.current' | t }}</label>
          <input id="current" name="current" type="password" autocomplete="current-password" [(ngModel)]="current" required />
        </div>
        <div class="field">
          <label for="next">{{ 'recover.newPassword' | t }}</label>
          <input id="next" name="next" type="password" autocomplete="new-password" maxlength="128" [(ngModel)]="next" required />
          <span class="hint">{{ 'auth.passwordRule' | t }}</span>
        </div>
        <div class="field">
          <label for="repeat">{{ 'auth.repeatPassword' | t }}</label>
          <input id="repeat" name="repeat" type="password" autocomplete="new-password" maxlength="128" [(ngModel)]="repeat" required />
        </div>
        @if (error()) {
          <p class="form-error" role="alert">{{ error() }}</p>
        }
        <button type="submit" class="btn block" [disabled]="busy() || !current || !next">
          @if (busy()) {
            <span class="spinner"></span>
          }
          {{ 'security.save' | t }}
        </button>
        <p class="muted small">{{ 'security.note' | t }}</p>
      </form>
    </div>
  `,
})
export class SecurityPage {
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected current = '';
  protected next = '';
  protected repeat = '';
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async save(): Promise<void> {
    this.error.set(null);
    if (!PASSWORD_RULE.test(this.next)) {
      this.error.set(this.i18n.t('auth.passwordRule'));
      return;
    }

    if (this.next !== this.repeat) {
      this.error.set(this.i18n.t('validation.passwordsDiffer'));
      return;
    }

    this.busy.set(true);
    try {
      await this.auth.changePassword(this.current, this.next);
      this.current = this.next = this.repeat = '';
      this.toast.success(this.i18n.t('security.changed'));
    } catch (error) {
      this.error.set(this.toast.messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
