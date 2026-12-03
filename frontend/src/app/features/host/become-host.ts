import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api, fieldErrors } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { CompanyCreateRequest, SessionUser } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';

@Component({
  selector: 'app-become-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Icon, PageHead, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'host.start.title' | t" back="/cuenta" />

      @if (auth.user()?.host) {
        <div class="notice success"><app-icon name="check" /><span>{{ 'host.start.already' | t }}</span></div>
        <a class="btn block go" routerLink="/anfitrion">{{ 'account.hostPanel' | t }}</a>
      } @else if (mode() === 'choose') {
        <p class="muted">{{ 'host.start.intro' | t }}</p>
        <ul class="benefits">
          <li><app-icon name="money" /><span>{{ 'host.start.benefit1' | t }}</span></li>
          <li><app-icon name="shield" /><span>{{ 'host.start.benefit2' | t }}</span></li>
          <li><app-icon name="calendar" /><span>{{ 'host.start.benefit3' | t }}</span></li>
        </ul>
        <div class="options">
          <button type="button" class="option card tap" (click)="startIndividual()" [disabled]="busy()">
            <app-icon name="user" [size]="28" />
            <div class="grow">
              <h3>{{ 'host.start.individual' | t }}</h3>
              <p class="small muted">{{ 'host.start.individualText' | t }}</p>
            </div>
            <app-icon name="chevron-right" class="faint" />
          </button>
          <button type="button" class="option card tap" (click)="mode.set('company')">
            <app-icon name="building" [size]="28" />
            <div class="grow">
              <h3>{{ 'host.start.company' | t }}</h3>
              <p class="small muted">{{ 'host.start.companyText' | t }}</p>
            </div>
            <app-icon name="chevron-right" class="faint" />
          </button>
        </div>
        @if (needsDocs()) {
          <div class="notice warning docs">
            <app-icon name="alert" />
            <div class="stack-s">
              <span>{{ 'host.start.needDocs' | t }}</span>
              <a class="btn small" routerLink="/cuenta/verificacion" [queryParams]="{ volver: '/anfitrion/empezar' }">{{ 'checkout.verifyNow' | t }}</a>
            </div>
          </div>
        }
      } @else {
        <form class="stack" (ngSubmit)="submitCompany()">
          <p class="muted">{{ 'host.start.companyIntro' | t }}</p>
          @for (f of companyFields; track f.key) {
            <div class="field" [class.invalid]="errors()[f.key]">
              <label [for]="f.key">{{ 'company.' + f.key | t }}</label>
              <input [id]="f.key" [name]="f.key" [type]="f.type" [attr.inputmode]="f.mode" [attr.maxlength]="f.max" [(ngModel)]="company[f.key]" required />
              @if (errors()[f.key]; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
          }
          <p class="tiny muted">{{ 'host.start.companyNote' | t }}</p>
          <button type="submit" class="btn block" [disabled]="busy()">
            @if (busy()) {
              <span class="spinner"></span>
            }
            {{ 'host.start.registerCompany' | t }}
          </button>
          <button type="button" class="btn ghost block" (click)="mode.set('choose')">{{ 'common.back' | t }}</button>
        </form>
      }
    </div>
  `,
  styles: `
    .benefits { list-style: none; padding: 0; margin: 20px 0; display: flex; flex-direction: column; gap: 12px; }
    .benefits li { display: flex; gap: 12px; align-items: flex-start; }
    .benefits app-icon { color: var(--brand); }
    .options { display: flex; flex-direction: column; gap: 12px; }
    .option { display: flex; align-items: center; gap: 14px; text-align: left; width: 100%; color: inherit; }
    .option > app-icon:first-child { color: var(--brand); }
    .docs, .go { margin-top: 16px; }
  `,
})
export class BecomeHostPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly auth = inject(AuthService);

  protected readonly mode = signal<'choose' | 'company'>('choose');
  protected readonly busy = signal(false);
  protected readonly needsDocs = signal(false);
  protected readonly errors = signal<Record<string, string>>({});
  protected company: CompanyCreateRequest = { tradeName: '', rnc: '', commercialRegistry: '', contactEmail: '', contactPhone: '', address: '' };
  protected readonly companyFields: { key: keyof CompanyCreateRequest; type: string; mode: string | null; max: number }[] = [
    { key: 'tradeName', type: 'text', mode: null, max: 150 },
    { key: 'rnc', type: 'text', mode: 'numeric', max: 13 },
    { key: 'commercialRegistry', type: 'text', mode: null, max: 30 },
    { key: 'contactEmail', type: 'email', mode: 'email', max: 150 },
    { key: 'contactPhone', type: 'tel', mode: 'tel', max: 20 },
    { key: 'address', type: 'text', mode: null, max: 250 },
  ];

  protected async startIndividual(): Promise<void> {
    const user = this.auth.user();
    if (user && !user.renterDocumentsSubmitted) {
      this.needsDocs.set(true);
      return;
    }

    await this.finish(() => this.api.post<SessionUser>('api/me/host'));
  }

  protected async submitCompany(): Promise<void> {
    this.errors.set({});
    const trimmed = Object.fromEntries(Object.entries(this.company).map(([k, v]) => [k, String(v).trim()])) as unknown as CompanyCreateRequest;
    await this.finish(() => this.api.post<SessionUser>('api/me/company', trimmed));
  }

  private async finish(call: () => Promise<SessionUser>): Promise<void> {
    this.busy.set(true);
    try {
      const user = await call();
      this.auth.setUser(user);
      this.toast.success(this.i18n.t('host.start.welcome'));
      await this.router.navigateByUrl('/anfitrion', { replaceUrl: true });
    } catch (error) {
      this.errors.set(fieldErrors(error));
      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }
}
