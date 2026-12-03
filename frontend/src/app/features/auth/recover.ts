import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { ToastService } from '../../core/toast.service';
import { PageHead } from '../../shared/ui';
import { PASSWORD_RULE } from './register';

@Component({
  selector: 'app-recover',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, PageHead, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'recover.title' | t" back="/entrar" />
      @if (step() === 1) {
        <form class="stack" (ngSubmit)="send()">
          <p class="muted">{{ 'recover.text' | t }}</p>
          <div class="field">
            <label for="email">{{ 'auth.email' | t }}</label>
            <input id="email" name="email" type="email" inputmode="email" autocomplete="email" [(ngModel)]="email" required />
          </div>
          @if (error()) {
            <p class="form-error" role="alert">{{ error() }}</p>
          }
          <button type="submit" class="btn block" [disabled]="busy() || !email">
            @if (busy()) {
              <span class="spinner"></span>
            }
            {{ 'recover.send' | t }}
          </button>
        </form>
      } @else {
        <form class="stack" (ngSubmit)="reset()">
          <p class="muted">{{ 'recover.codeSent' | t: { email: email } }}</p>
          <div class="field">
            <label for="code">{{ 'verify.code' | t }}</label>
            <input id="code" name="code" inputmode="numeric" autocomplete="one-time-code" maxlength="6" [(ngModel)]="code" required />
          </div>
          <div class="field">
            <label for="password">{{ 'recover.newPassword' | t }}</label>
            <input id="password" name="password" type="password" autocomplete="new-password" maxlength="128" [(ngModel)]="password" required />
            <span class="hint">{{ 'auth.passwordRule' | t }}</span>
          </div>
          @if (error()) {
            <p class="form-error" role="alert">{{ error() }}</p>
          }
          <button type="submit" class="btn block" [disabled]="busy() || code.length !== 6 || !password">
            @if (busy()) {
              <span class="spinner"></span>
            }
            {{ 'recover.save' | t }}
          </button>
          <button type="button" class="btn ghost block" (click)="step.set(1)">{{ 'recover.resend' | t }}</button>
        </form>
      }
    </div>
  `,
})
export class RecoverPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);

  protected email = '';
  protected code = '';
  protected password = '';
  protected readonly step = signal(1);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async send(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.post('api/auth/forgot-password', { email: this.email.trim() });
      this.step.set(2);
    } catch (error) {
      this.error.set(this.toast.messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  protected async reset(): Promise<void> {
    if (!PASSWORD_RULE.test(this.password)) {
      this.error.set(this.i18n.t('auth.passwordRule'));
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    try {
      await this.api.post('api/auth/reset-password', { email: this.email.trim(), code: this.code.trim(), newPassword: this.password });
      this.toast.success(this.i18n.t('recover.done'));
      await this.router.navigate(['/entrar'], { replaceUrl: true });
    } catch (error) {
      this.error.set(this.toast.messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
