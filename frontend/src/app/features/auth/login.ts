import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { safeReturnUrl } from '../../core/guards';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ToastService } from '../../core/toast.service';
import { Brand } from '../../shared/brand';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Icon, PageHead, TranslatePipe, Brand],
  template: `
    <div class="page narrow">
      <app-page-head [title]="''" back="/" />
      <div class="intro">
        <app-brand class="logo" [word]="false" />
        <h1>{{ 'auth.welcome' | t: { app: appName } }}</h1>
        <p class="muted">{{ 'auth.loginSubtitle' | t }}</p>
      </div>

      <form class="stack" (ngSubmit)="submit()" #form="ngForm" novalidate>
        <div class="field">
          <label for="email">{{ 'auth.email' | t }}</label>
          <input
            id="email"
            name="email"
            type="email"
            inputmode="email"
            autocomplete="email"
            required
            [(ngModel)]="email"
          />
        </div>
        <div class="field">
          <label for="password">{{ 'auth.password' | t }}</label>
          <div class="password">
            <input
              id="password"
              name="password"
              [type]="showPassword() ? 'text' : 'password'"
              autocomplete="current-password"
              required
              [(ngModel)]="password"
            />
            <button
              type="button"
              class="icon-btn"
              (click)="showPassword.set(!showPassword())"
              [attr.aria-label]="'auth.showPassword' | t"
            >
              <app-icon [name]="showPassword() ? 'eye' : 'lock'" [size]="18" />
            </button>
          </div>
        </div>
        @if (error()) {
          <p class="form-error" role="alert">{{ error() }}</p>
        }
        <button type="submit" class="btn block" [disabled]="busy() || !email || !password">
          @if (busy()) {
            <span class="spinner"></span>
          }
          {{ 'auth.login' | t }}
        </button>
        <a routerLink="/recuperar" class="center small">{{ 'auth.forgot' | t }}</a>
      </form>

      <hr class="divider" />
      <p class="center">
        {{ 'auth.noAccount' | t }}
        <a routerLink="/registro" [queryParams]="{ volver: volver() }" class="bold">{{
          'auth.createAccount' | t
        }}</a>
      </p>
    </div>
  `,
  styles: `
    .intro {
      display: flex;
      flex-direction: column;
      gap: 8px;
      margin: 8px 0 24px;
    }
    .logo {
      font-size: 42px;
      margin-bottom: 8px;
    }
    .password {
      position: relative;
    }
    .password input {
      padding-right: 48px !important;
    }
    .password .icon-btn {
      position: absolute;
      right: 4px;
      top: 4px;
    }
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  protected readonly appName = environment.appName;
  readonly volver = input<string | undefined>();

  protected email = '';
  protected password = '';
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly showPassword = signal(false);

  protected async submit(): Promise<void> {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    try {
      const user = await this.auth.login(this.email.trim(), this.password);
      const target = safeReturnUrl(this.volver(), user.role === 'Admin' ? '/admin' : '/');
      if (user.status === 'PendingVerification') {
        await this.router.navigate(['/verificar-correo'], {
          queryParams: { volver: target },
          replaceUrl: true,
        });
      } else if (user.mustAcceptTerms) {
        await this.router.navigate(['/cuenta/terminos'], {
          queryParams: { volver: target },
          replaceUrl: true,
        });
      } else {
        await this.router.navigateByUrl(target, { replaceUrl: true });
      }
    } catch (error) {
      this.error.set(this.toast.messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
