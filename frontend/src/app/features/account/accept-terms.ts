import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { safeReturnUrl } from '../../core/guards';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { LegalService } from '../../core/legal.service';
import { LegalDocument, SessionUser } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';
import { Markdown } from '../../shared/markdown';
import { LoadError } from '../../shared/ui';

/** Se muestra cuando cambian los Términos o la Política: hay que aceptarlos para seguir. */
@Component({
  selector: 'app-accept-terms',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, LoadError, Markdown, TranslatePipe],
  template: `
    <div class="page narrow">
      <div class="intro">
        <span class="circle"><app-icon name="file" [size]="26" /></span>
        <h1>{{ 'terms.updatedTitle' | t }}</h1>
        <p class="muted">{{ 'terms.updatedText' | t }}</p>
      </div>
      @if (terms() && privacy()) {
        <div class="tabs" role="tablist">
          <button
            type="button"
            class="tab"
            role="tab"
            [class.on]="tab() === 'terms'"
            [attr.aria-selected]="tab() === 'terms'"
            (click)="tab.set('terms')"
          >
            {{ 'legal.terms' | t }}
          </button>
          <button
            type="button"
            class="tab"
            role="tab"
            [class.on]="tab() === 'privacy'"
            [attr.aria-selected]="tab() === 'privacy'"
            (click)="tab.set('privacy')"
          >
            {{ 'legal.privacy' | t }}
          </button>
        </div>
        <div class="doc card">
          <app-markdown [source]="(tab() === 'terms' ? terms() : privacy())!.content" />
        </div>
        <label class="check accept">
          <input type="checkbox" [(ngModel)]="accept" name="accept" />
          <span>{{ 'terms.acceptBoth' | t }}</span>
        </label>
        <button type="button" class="btn block" [disabled]="!accept || busy()" (click)="submit()">
          @if (busy()) {
            <span class="spinner"></span>
          }
          {{ 'terms.continue' | t }}
        </button>
        <button type="button" class="btn ghost block" (click)="auth.logout()">
          {{ 'account.logout' | t }}
        </button>
      } @else if (loadError(); as message) {
        <app-load-error [message]="message" (retry)="load()" />
        <button type="button" class="btn ghost block" (click)="auth.logout()">
          {{ 'account.logout' | t }}
        </button>
      } @else {
        <div class="center-load"><span class="spinner"></span></div>
      }
    </div>
  `,
  styles: `
    .intro {
      display: flex;
      flex-direction: column;
      gap: 10px;
      margin-bottom: 16px;
    }
    .circle {
      width: 56px;
      height: 56px;
      border-radius: 50%;
      background: var(--brand-soft);
      color: var(--brand);
      display: grid;
      place-items: center;
    }
    .doc {
      max-height: 46vh;
      overflow-y: auto;
    }
    .accept {
      margin: 16px 0;
    }
    .btn.ghost {
      margin-top: 8px;
    }
  `,
})
export class AcceptTermsPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly legal = inject(LegalService);
  protected readonly auth = inject(AuthService);
  readonly volver = input<string | undefined>();

  protected readonly terms = signal<LegalDocument | null>(null);
  protected readonly privacy = signal<LegalDocument | null>(null);
  protected readonly tab = signal<'terms' | 'privacy'>('terms');
  protected readonly busy = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected accept = false;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.legal
      .versions()
      .then(({ terms, privacy }) => {
        this.terms.set(terms);
        this.privacy.set(privacy);
      })
      .catch((error) => this.loadError.set(this.toast.messageOf(error)));
  }

  protected async submit(): Promise<void> {
    const terms = this.terms();
    const privacy = this.privacy();
    if (!terms || !privacy) {
      return;
    }

    this.busy.set(true);
    try {
      const user = await this.api.post<SessionUser>('api/me/terms', {
        accept: true,
        termsVersion: terms.version,
        privacyVersion: privacy.version,
      });
      this.auth.setUser(user);
      await this.router.navigateByUrl(safeReturnUrl(this.volver()), { replaceUrl: true });
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }
}
