import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { Api } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { safeReturnUrl } from '../../core/guards';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { SessionUser } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';

@Component({
  selector: 'app-verify-email',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, PageHead, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="''" [back]="null" />
      @if (auth.user(); as user) {
        <div class="intro">
          <span class="circle"><app-icon name="mail" [size]="28" /></span>
          <h1>{{ 'verify.title' | t }}</h1>
          <p class="muted">{{ 'verify.text' | t: { email: user.email } }}</p>
        </div>
        <form class="stack" (ngSubmit)="confirm()">
          <div class="field">
            <label for="code">{{ 'verify.code' | t }}</label>
            <input
              id="code"
              name="code"
              class="code"
              inputmode="numeric"
              autocomplete="one-time-code"
              maxlength="6"
              pattern="[0-9]*"
              [ngModel]="code()"
              (ngModelChange)="setCode($event)"
            />
          </div>
          @if (error()) {
            <p class="form-error" role="alert">{{ error() }}</p>
          }
          <button type="submit" class="btn block" [disabled]="busy() || code().length !== 6">
            @if (busy()) {
              <span class="spinner"></span>
            }
            {{ 'verify.confirm' | t }}
          </button>
          <button
            type="button"
            class="btn ghost block"
            [disabled]="cooldown() > 0 || resending()"
            (click)="resend()"
          >
            @if (cooldown() > 0) {
              {{ 'verify.resendIn' | t: { seconds: cooldown() } }}
            } @else {
              {{ 'verify.resend' | t }}
            }
          </button>
          <p class="muted small center">{{ 'verify.spam' | t }}</p>
          <button type="button" class="link-btn small center" (click)="auth.logout()">
            {{ 'verify.otherAccount' | t }}
          </button>
        </form>
      } @else {
        <div class="intro">
          <h1>{{ 'verify.title' | t }}</h1>
          <p class="muted">{{ 'verify.loginFirst' | t }}</p>
          <button type="button" class="btn" (click)="goLogin()">{{ 'auth.login' | t }}</button>
        </div>
      }
    </div>
  `,
  styles: `
    .intro {
      display: flex;
      flex-direction: column;
      gap: 10px;
      margin-bottom: 24px;
    }
    .circle {
      width: 64px;
      height: 64px;
      border-radius: 50%;
      background: var(--brand-soft);
      color: var(--brand);
      display: grid;
      place-items: center;
    }
    .code {
      font-size: 1.6rem !important;
      letter-spacing: 0.5em;
      text-align: center;
      font-weight: 700;
    }
    .center {
      align-self: center;
    }
  `,
})
export class VerifyEmailPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly auth = inject(AuthService);
  readonly volver = input<string | undefined>();

  protected readonly code = signal('');
  protected readonly busy = signal(false);
  protected readonly resending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly cooldown = signal(0);
  private timer: ReturnType<typeof setInterval> | null = null;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.stopTimer());
    const user = this.auth.user();
    if (user && user.status !== 'PendingVerification') {
      void this.router.navigateByUrl(safeReturnUrl(this.volver()), { replaceUrl: true });
    }

    // Recién registrado, el código acaba de enviarse: se espera un minuto antes de pedir otro.
    // Si vuelve más tarde, puede pedir uno nuevo de inmediato (el anterior pudo vencer).
    if (inject(ActivatedRoute).snapshot.queryParamMap.has('enviado')) {
      this.startCooldown(60);
    }
  }

  protected async confirm(): Promise<void> {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    try {
      const user = await this.api.post<SessionUser>('api/auth/confirm-email', {
        code: this.code(),
      });
      this.auth.setUser(user);
      this.toast.success(this.i18n.t('verify.done'));
      await this.router.navigateByUrl(safeReturnUrl(this.volver()), { replaceUrl: true });
    } catch (error) {
      this.error.set(this.toast.messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  protected setCode(value: string): void {
    this.code.set((value ?? '').replace(/\D/g, '').slice(0, 6));
  }

  protected async resend(): Promise<void> {
    this.resending.set(true);
    try {
      await this.api.post('api/auth/resend-code');
      this.toast.info(this.i18n.t('verify.sent'));
      this.startCooldown(60);
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.resending.set(false);
    }
  }

  protected goLogin(): void {
    void this.router.navigate(['/entrar'], { queryParams: { volver: '/verificar-correo' } });
  }

  private startCooldown(seconds: number): void {
    this.stopTimer();
    this.cooldown.set(seconds);
    this.timer = setInterval(() => {
      const next = this.cooldown() - 1;
      this.cooldown.set(Math.max(0, next));
      if (next <= 0) {
        this.stopTimer();
      }
    }, 1000);
  }

  private stopTimer(): void {
    if (this.timer) {
      clearInterval(this.timer);
      this.timer = null;
    }
  }
}
