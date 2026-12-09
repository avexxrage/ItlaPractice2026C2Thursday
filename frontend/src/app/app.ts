import { DOCUMENT, Location } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  afterNextRender,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  ActivatedRoute,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter, map } from 'rxjs';
import { environment } from '../environments/environment';
import { AuthService } from './core/auth.service';
import { BackService } from './core/back.service';
import { linkFieldErrors } from './core/field-a11y';
import { TranslatePipe } from './core/i18n/translate.pipe';
import { InboxService } from './core/inbox.service';
import { setupNative } from './core/native';
import { ToastService } from './core/toast.service';
import { Brand } from './shared/brand';
import { DialogHost } from './shared/dialog-host';
import { Icon } from './shared/icon';

interface NavItem {
  path: string;
  icon: string;
  label: string;
  exact?: boolean;
  badge?: number;
}

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon, TranslatePipe, DialogHost, Brand],
  template: `
    <header class="topbar">
      <div class="topbar-inner">
        <a routerLink="/" class="brand" [attr.aria-label]="appName"><app-brand /></a>
        <nav class="top-links">
          @for (item of items(); track item.path) {
            <a
              [routerLink]="item.path"
              routerLinkActive="on"
              [routerLinkActiveOptions]="{ exact: !!item.exact }"
            >
              {{ item.label | t }}
              @if (item.badge) {
                <span class="dot-count">{{ item.badge }}</span>
              }
            </a>
          }
        </nav>
      </div>
    </header>

    <main>
      <router-outlet />
    </main>

    @if (showNav()) {
      <nav class="bottom-nav" [attr.aria-label]="'nav.main' | t">
        @for (item of items(); track item.path) {
          <a
            [routerLink]="item.path"
            routerLinkActive="on"
            [routerLinkActiveOptions]="{ exact: !!item.exact }"
          >
            <span class="icon-wrap">
              <app-icon [name]="item.icon" [size]="24" />
              @if (item.badge) {
                <span class="dot-count">{{ item.badge > 9 ? '9+' : item.badge }}</span>
              }
            </span>
            <span class="label">{{ item.label | t }}</span>
          </a>
        }
      </nav>
    }

    <div class="toasts" aria-live="polite">
      @for (toast of toasts(); track toast.id) {
        <button
          type="button"
          class="toast {{ toast.kind }}"
          [attr.role]="toast.kind === 'error' ? 'alert' : null"
          (click)="toastService.dismiss(toast.id)"
        >
          <app-icon
            [name]="toast.kind === 'error' ? 'alert' : toast.kind === 'success' ? 'check' : 'info'"
            [size]="18"
          />
          <span>{{ toast.text }}</span>
        </button>
      }
    </div>

    <app-dialog-host />
  `,
  styleUrl: './app.scss',
})
export class App {
  private readonly auth = inject(AuthService);
  private readonly inbox = inject(InboxService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly toastService = inject(ToastService);
  protected readonly toasts = this.toastService.toasts;
  protected readonly appName = environment.appName;

  /** Algunas pantallas (entrar, reservar, chat) ocultan la barra inferior. */
  private readonly hideNav = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => {
        let child = this.route.firstChild;
        let hide = false;
        while (child) {
          hide = hide || child.snapshot.data['hideNav'] === true;
          child = child.firstChild;
        }

        return hide;
      }),
    ),
    { initialValue: false },
  );

  protected readonly showNav = computed(() => !this.hideNav());

  protected readonly items = computed<NavItem[]>(() => {
    const user = this.auth.user();
    const inbox = this.inbox.summary();
    const list: NavItem[] = [{ path: '/', icon: 'search', label: 'nav.explore', exact: true }];
    if (user?.role === 'Admin') {
      list.push({ path: '/admin', icon: 'shield', label: 'nav.admin' });
    }

    list.push({
      path: '/viajes',
      icon: 'car',
      label: 'nav.trips',
      badge: user ? inbox.unreadMessages : 0,
    });
    if (user?.host) {
      list.push({ path: '/anfitrion', icon: 'grid', label: 'nav.host' });
    } else if (user?.role !== 'Admin') {
      list.push({ path: '/favoritos', icon: 'heart', label: 'nav.saved' });
    }

    list.push({
      path: '/notificaciones',
      icon: 'bell',
      label: 'nav.inbox',
      badge: user ? inbox.unreadNotifications : 0,
    });
    list.push({ path: '/cuenta', icon: 'user', label: user ? 'nav.profile' : 'nav.login' });
    return list;
  });

  constructor() {
    const body = inject(DOCUMENT).body;
    afterNextRender(() => linkFieldErrors(body));
    void setupNative(this.router, inject(Location), inject(BackService), () => {
      void this.auth.ensureSession().then((ok) => {
        if (ok) void this.inbox.refresh();
      });
    });
  }
}
