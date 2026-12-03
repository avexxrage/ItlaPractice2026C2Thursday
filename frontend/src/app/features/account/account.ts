import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { Lang, TranslateService } from '../../core/i18n/translate.service';
import { DialogService } from '../../shared/dialog.service';
import { Icon } from '../../shared/icon';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-account',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Icon, TranslatePipe],
  template: `
    <div class="page narrow">
      @if (auth.user(); as user) {
        <header class="me">
          <div class="avatar" aria-hidden="true">{{ initials() }}</div>
          <div class="grow">
            <h1>{{ user.firstName }} {{ user.lastName }}</h1>
            <p class="muted small ellipsis">{{ user.email }}</p>
          </div>
        </header>

        @if (user.role !== 'Admin') {
          <a class="verify card tap" routerLink="/cuenta/verificacion">
            <app-icon name="shield" [size]="24" [class]="verifyTone()" />
            <div class="grow">
              <p class="bold">{{ 'account.verifyTitle' | t }}</p>
              <p class="small muted">{{ verifyText() | t }}</p>
            </div>
            <app-icon name="chevron-right" class="faint" />
          </a>
        }

        <section class="section">
          <h2 class="section-title small muted">{{ 'account.section' | t }}</h2>
          <nav class="list">
            <a class="list-item" routerLink="/cuenta/perfil"><app-icon name="user" /><span class="grow">{{ 'account.profile' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            <a class="list-item" routerLink="/cuenta/seguridad"><app-icon name="lock" /><span class="grow">{{ 'account.security' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            <a class="list-item" routerLink="/favoritos"><app-icon name="heart" /><span class="grow">{{ 'nav.saved' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            <button type="button" class="list-item" (click)="switchLang()"><app-icon name="globe" /><span class="grow">{{ 'account.language' | t }}</span><span class="muted">{{ 'account.langName' | t }}</span></button>
          </nav>
        </section>

        <section class="section">
          <h2 class="section-title small muted">{{ 'account.hostSection' | t }}</h2>
          <nav class="list">
            @if (user.host) {
              <a class="list-item" routerLink="/anfitrion"><app-icon name="grid" /><span class="grow">{{ 'account.hostPanel' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            } @else {
              <a class="list-item" routerLink="/anfitrion/empezar"><app-icon name="car" /><span class="grow">{{ 'account.becomeHost' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            }
            @if (user.role === 'Admin') {
              <a class="list-item" routerLink="/admin"><app-icon name="shield" /><span class="grow">{{ 'nav.admin' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            }
          </nav>
        </section>

        <section class="section">
          <h2 class="section-title small muted">{{ 'account.help' | t }}</h2>
          <nav class="list">
            <a class="list-item" [href]="'mailto:' + supportEmail"><app-icon name="mail" /><span class="grow">{{ 'account.contact' | t }}</span><app-icon name="external" class="chev" [size]="16" /></a>
            <a class="list-item" routerLink="/legal/terminos"><app-icon name="file" /><span class="grow">{{ 'legal.terms' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            <a class="list-item" routerLink="/legal/privacidad"><app-icon name="lock" /><span class="grow">{{ 'legal.privacy' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
          </nav>
        </section>

        <section class="section stack">
          <button type="button" class="btn secondary block" (click)="logout()"><app-icon name="logout" [size]="18" />{{ 'account.logout' | t }}</button>
          <a class="btn ghost block danger-text" routerLink="/cuenta/eliminar">{{ 'account.delete' | t }}</a>
        </section>
      } @else {
        <header class="guest">
          <h1>{{ 'account.guestTitle' | t }}</h1>
          <p class="muted">{{ 'account.guestText' | t }}</p>
          <a class="btn block" routerLink="/entrar">{{ 'auth.login' | t }}</a>
          <a class="btn secondary block" routerLink="/registro">{{ 'auth.createAccount' | t }}</a>
        </header>
        <section class="section">
          <nav class="list">
            <button type="button" class="list-item" (click)="switchLang()"><app-icon name="globe" /><span class="grow">{{ 'account.language' | t }}</span><span class="muted">{{ 'account.langName' | t }}</span></button>
            <a class="list-item" routerLink="/anfitrion/empezar"><app-icon name="car" /><span class="grow">{{ 'account.becomeHost' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            <a class="list-item" [href]="'mailto:' + supportEmail"><app-icon name="mail" /><span class="grow">{{ 'account.contact' | t }}</span><app-icon name="external" class="chev" [size]="16" /></a>
            <a class="list-item" routerLink="/legal/terminos"><app-icon name="file" /><span class="grow">{{ 'legal.terms' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
            <a class="list-item" routerLink="/legal/privacidad"><app-icon name="lock" /><span class="grow">{{ 'legal.privacy' | t }}</span><app-icon name="chevron-right" class="chev" /></a>
          </nav>
        </section>
      }
      <p class="center tiny faint version">{{ appName }} · v1.0.0</p>
    </div>
  `,
  styles: `
    .me { display: flex; align-items: center; gap: 14px; margin-bottom: 20px; }
    .me h1 { font-size: 1.35rem; }
    .avatar { width: 60px; height: 60px; border-radius: 50%; background: var(--brand); color: var(--on-brand); display: grid; place-items: center; font-weight: 750; font-size: 1.3rem; flex-shrink: 0; }
    .verify { display: flex; align-items: center; gap: 12px; color: inherit; }
    .ok { color: var(--success); }
    .pending { color: var(--warning); }
    .bad { color: var(--danger); }
    .none { color: var(--text-3); }
    .section-title { text-transform: uppercase; letter-spacing: .05em; font-size: .75rem; margin-bottom: 8px; }
    .list-item app-icon:first-child { color: var(--text-2); }
    .guest { display: flex; flex-direction: column; gap: 12px; margin: 12px 0 8px; }
    .danger-text { color: var(--danger); }
    .version { margin-top: 24px; }
  `,
})
export class AccountPage {
  protected readonly auth = inject(AuthService);
  private readonly i18n = inject(TranslateService);
  private readonly dialog = inject(DialogService);
  protected readonly appName = environment.appName;
  protected readonly supportEmail = environment.supportEmail;

  protected readonly initials = computed(() => {
    const user = this.auth.user();
    return user ? `${user.firstName.charAt(0)}${user.lastName.charAt(0)}`.toUpperCase() : '';
  });

  protected readonly verifyTone = computed(() => {
    const user = this.auth.user();
    if (!user) return 'none';
    if (user.canRent) return 'ok';
    if (user.renterVerificationStatus === 'Rejected') return 'bad';
    return user.renterDocumentsSubmitted ? 'pending' : 'none';
  });

  protected readonly verifyText = computed(() => {
    switch (this.verifyTone()) {
      case 'ok':
        return 'account.verifyOk';
      case 'bad':
        return 'account.verifyRejected';
      case 'pending':
        return 'account.verifyPending';
      default:
        return 'account.verifyNone';
    }
  });

  protected switchLang(): void {
    const next: Lang = this.i18n.lang() === 'es' ? 'en' : 'es';
    void this.i18n.setLang(next);
  }

  protected async logout(): Promise<void> {
    const ok = await this.dialog.confirm({ title: this.i18n.t('account.logoutConfirm'), confirmText: this.i18n.t('account.logout') });
    if (ok) {
      await this.auth.logout();
    }
  }
}
