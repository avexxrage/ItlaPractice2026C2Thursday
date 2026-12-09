import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { fieldErrors } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { BackService } from '../../core/back.service';
import { addDays, drToday } from '../../core/format';
import { safeReturnUrl } from '../../core/guards';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { LegalKey, LegalService } from '../../core/legal.service';
import { LegalDocument } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Markdown } from '../../shared/markdown';
import { PageHead, Sheet } from '../../shared/ui';

export const PASSWORD_RULE = /^(?=.*[A-Za-z])(?=.*\d).{8,}$/;

@Component({
  selector: 'app-register',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, PageHead, Sheet, Markdown, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'auth.createAccount' | t" back="/entrar" />
      <div class="steps" aria-hidden="true">
        <span [class.on]="step() >= 1"></span>
        <span [class.on]="step() >= 2"></span>
      </div>

      @if (step() === 1) {
        <form class="stack" (ngSubmit)="next()" novalidate>
          <p class="muted">{{ 'auth.registerStep1' | t }}</p>
          <div class="grid-2">
            <div class="field" [class.invalid]="errors()['firstName']">
              <label for="first">{{ 'auth.firstName' | t }}</label>
              <input
                id="first"
                name="first"
                autocomplete="given-name"
                maxlength="80"
                [(ngModel)]="form.firstName"
                required
              />
              @if (errors()['firstName']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
            <div class="field" [class.invalid]="errors()['lastName']">
              <label for="last">{{ 'auth.lastName' | t }}</label>
              <input
                id="last"
                name="last"
                autocomplete="family-name"
                maxlength="80"
                [(ngModel)]="form.lastName"
                required
              />
              @if (errors()['lastName']; as e) {
                <span class="error">{{ e }}</span>
              }
            </div>
          </div>
          <div class="field" [class.invalid]="errors()['email']">
            <label for="email">{{ 'auth.email' | t }}</label>
            <input
              id="email"
              name="email"
              type="email"
              inputmode="email"
              autocomplete="email"
              maxlength="150"
              [(ngModel)]="form.email"
              required
            />
            @if (errors()['email']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="field" [class.invalid]="errors()['phoneNumber']">
            <label for="phone">{{ 'auth.phone' | t }}</label>
            <input
              id="phone"
              name="phone"
              type="tel"
              inputmode="tel"
              autocomplete="tel"
              maxlength="20"
              placeholder="809-555-0000"
              [(ngModel)]="form.phoneNumber"
              required
            />
            @if (errors()['phoneNumber']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="field" [class.invalid]="errors()['identificationNumber']">
            <label for="id">{{ 'auth.idNumber' | t }}</label>
            <input
              id="id"
              name="id"
              maxlength="20"
              autocomplete="off"
              [(ngModel)]="form.identificationNumber"
              required
            />
            <span class="hint">{{ 'auth.idHint' | t }}</span>
            @if (errors()['identificationNumber']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="field" [class.invalid]="errors()['dateOfBirth']">
            <label for="dob">{{ 'auth.dateOfBirth' | t }}</label>
            <input
              id="dob"
              name="dob"
              type="date"
              [max]="maxBirthDate"
              min="1900-01-01"
              [(ngModel)]="form.dateOfBirth"
              required
            />
            @if (errors()['dateOfBirth']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <button type="submit" class="btn block">{{ 'common.continue' | t }}</button>
        </form>
      } @else {
        <form class="stack" (ngSubmit)="submit()" novalidate>
          <p class="muted">{{ 'auth.registerStep2' | t }}</p>
          <div class="field" [class.invalid]="errors()['password']">
            <label for="password">{{ 'auth.password' | t }}</label>
            <input
              id="password"
              name="password"
              [type]="showPassword() ? 'text' : 'password'"
              autocomplete="new-password"
              maxlength="128"
              [(ngModel)]="form.password"
              required
            />
            <span class="hint">{{ 'auth.passwordRule' | t }}</span>
            @if (errors()['password']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="field">
            <label for="password2">{{ 'auth.repeatPassword' | t }}</label>
            <input
              id="password2"
              name="password2"
              [type]="showPassword() ? 'text' : 'password'"
              autocomplete="new-password"
              maxlength="128"
              [(ngModel)]="repeat"
              required
            />
          </div>
          <label class="check small">
            <input
              type="checkbox"
              [checked]="showPassword()"
              (change)="showPassword.set(!showPassword())"
            />
            {{ 'auth.showPassword' | t }}
          </label>

          <div class="terms card flat">
            <label class="check">
              <input type="checkbox" name="accept" [(ngModel)]="accept" />
              <span>
                {{ 'auth.acceptPrefix' | t }}
                <button type="button" class="link-btn" (click)="openLegal('terminos')">
                  {{ 'legal.terms' | t }}
                </button>
                {{ 'auth.acceptAnd' | t }}
                <button type="button" class="link-btn" (click)="openLegal('privacidad')">
                  {{ 'legal.privacy' | t }}</button>{{ 'auth.acceptSuffix' | t }}
              </span>
            </label>
            <p class="tiny muted">{{ 'auth.acceptNote' | t }}</p>
          </div>

          @if (error()) {
            <p class="form-error" role="alert">{{ error() }}</p>
          }

          <button type="submit" class="btn block" [disabled]="busy() || !accept">
            @if (busy()) {
              <span class="spinner"></span>
            }
            {{ 'auth.createAccount' | t }}
          </button>
          <button type="button" class="btn ghost block" (click)="step.set(1)">
            {{ 'common.back' | t }}
          </button>
        </form>
      }

      <hr class="divider" />
      <p class="center">
        {{ 'auth.haveAccount' | t }}
        <a routerLink="/entrar" [queryParams]="{ volver: volver() }" class="bold">{{
          'auth.login' | t
        }}</a>
      </p>
    </div>

    <app-sheet [open]="!!legal()" [title]="legal()?.title ?? ''" (closed)="legal.set(null)">
      @if (legal(); as doc) {
        <p class="tiny muted">
          {{ 'legal.version' | t: { version: doc.version, date: doc.effectiveDate } }}
        </p>
        <app-markdown [source]="doc.content" />
        <button type="button" class="btn block" (click)="legal.set(null)">
          {{ 'common.close' | t }}
        </button>
      }
    </app-sheet>
  `,
  styles: `
    .steps {
      display: flex;
      gap: 6px;
      margin-bottom: 16px;
    }
    .steps span {
      flex: 1;
      height: 4px;
      border-radius: 2px;
      background: var(--surface-3);
    }
    .steps span.on {
      background: var(--brand);
    }
    .terms {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }
    .terms .link-btn {
      display: inline;
    }
  `,
})
export class RegisterPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  private readonly legalService = inject(LegalService);
  readonly volver = input<string | undefined>();

  /** Mayor de 18 años para crear la cuenta. */
  protected readonly maxBirthDate = (() => {
    const today = drToday();
    return `${Number(today.slice(0, 4)) - 18}${today.slice(4)}`;
  })();

  protected readonly step = signal(1);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly errors = signal<Record<string, string>>({});
  protected readonly showPassword = signal(false);
  protected readonly legal = signal<LegalDocument | null>(null);
  protected readonly versions = signal<{ terms: string; privacy: string } | null>(null);
  protected readonly ready = computed(() => this.versions() !== null);

  protected form = {
    firstName: '',
    lastName: '',
    email: '',
    phoneNumber: '',
    identificationNumber: '',
    dateOfBirth: '',
    password: '',
  };
  protected repeat = '';
  protected accept = false;

  constructor() {
    void this.loadVersions();

    // Atrás (flecha o botón de Android) en el paso 2 vuelve al paso 1 sin borrar los datos.
    const backs = inject(BackService);
    effect((onCleanup) => {
      if (this.step() === 2) {
        onCleanup(backs.push(() => this.step.set(1)));
      }
    });
  }

  /** Versiones vigentes de los Términos y la Política (se guardan con la aceptación). */
  private async loadVersions(): Promise<{ terms: string; privacy: string } | null> {
    try {
      const { terms, privacy } = await this.legalService.versions();
      this.versions.set({ terms: terms.version, privacy: privacy.version });
      return this.versions();
    } catch (error) {
      this.error.set(this.toast.messageOf(error));
      return null;
    }
  }

  protected next(): void {
    const t = (key: string) => this.i18n.t(key);
    const errors: Record<string, string> = {};
    const f = this.form;
    if (!f.firstName.trim()) errors['firstName'] = t('validation.required');
    if (!f.lastName.trim()) errors['lastName'] = t('validation.required');
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(f.email.trim())) errors['email'] = t('validation.email');
    if (f.phoneNumber.replace(/\D/g, '').length < 7) errors['phoneNumber'] = t('validation.phone');
    if (f.identificationNumber.trim().length < 6)
      errors['identificationNumber'] = t('validation.idNumber');
    if (!f.dateOfBirth) {
      errors['dateOfBirth'] = t('validation.required');
    } else if (f.dateOfBirth > this.maxBirthDate) {
      errors['dateOfBirth'] = t('validation.adult');
    } else if (f.dateOfBirth < addDays(drToday(), -365 * 110)) {
      errors['dateOfBirth'] = t('validation.date');
    }

    this.errors.set(errors);
    if (Object.keys(errors).length === 0) {
      this.step.set(2);
      window.scrollTo({ top: 0 });
    }
  }

  protected async openLegal(key: LegalKey): Promise<void> {
    try {
      this.legal.set(await this.legalService.get(key));
    } catch (error) {
      this.toast.error(error);
    }
  }

  protected async submit(): Promise<void> {
    if (this.busy()) {
      return;
    }

    this.error.set(null);
    if (!PASSWORD_RULE.test(this.form.password)) {
      this.errors.set({ password: this.i18n.t('auth.passwordRule') });
      return;
    }

    if (this.form.password !== this.repeat) {
      this.errors.set({ password: this.i18n.t('validation.passwordsDiffer') });
      return;
    }

    if (!this.accept) {
      this.error.set(this.i18n.t('auth.mustAccept'));
      return;
    }

    this.busy.set(true);
    this.errors.set({});
    try {
      // Si no cargaron al abrir (sin conexión), se intenta otra vez ahora.
      const versions = this.versions() ?? (await this.loadVersions());
      if (!versions) {
        return;
      }

      await this.auth.register({
        ...this.form,
        firstName: this.form.firstName.trim(),
        lastName: this.form.lastName.trim(),
        email: this.form.email.trim(),
        phoneNumber: this.form.phoneNumber.trim(),
        identificationNumber: this.form.identificationNumber.trim(),
        acceptTerms: true,
        termsVersion: versions.terms,
        privacyVersion: versions.privacy,
      });
      await this.router.navigate(['/verificar-correo'], {
        queryParams: { volver: safeReturnUrl(this.volver()), enviado: 1 },
        replaceUrl: true,
      });
    } catch (error) {
      const fields = fieldErrors(error);
      this.errors.set(fields);
      const stepOneFields = [
        'firstName',
        'lastName',
        'email',
        'phoneNumber',
        'identificationNumber',
        'dateOfBirth',
      ];
      if (stepOneFields.some((f) => fields[f])) {
        this.step.set(1);
      }

      this.error.set(this.toast.messageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
