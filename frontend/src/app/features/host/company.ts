import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api, fieldErrors } from '../../core/api';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { Company } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { LoadError, PageHead, StatusBadge } from '../../shared/ui';

@Component({
  selector: 'app-host-company',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, LoadError, PageHead, StatusBadge, TranslatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'host.nav.company' | t" back="/anfitrion" />
      @if (company(); as c) {
        <div class="card flat stack-s">
          <div class="row between">
            <span class="bold">{{ c.tradeName }}</span
            ><app-status kind="verification" [value]="c.verificationStatus" />
          </div>
          <div class="kv">
            <span>RNC</span><span>{{ c.rnc }}</span>
          </div>
          <div class="kv">
            <span>{{ 'company.commercialRegistry' | t }}</span
            ><span>{{ c.commercialRegistry }}</span>
          </div>
        </div>
        <form class="stack form" (ngSubmit)="save()">
          <div class="field" [class.invalid]="errors()['tradeName']">
            <label for="name">{{ 'company.tradeName' | t }}</label>
            <input id="name" name="name" maxlength="150" [(ngModel)]="form.tradeName" />
            @if (errors()['tradeName']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="field" [class.invalid]="errors()['contactEmail']">
            <label for="email">{{ 'company.contactEmail' | t }}</label>
            <input
              id="email"
              name="email"
              type="email"
              maxlength="150"
              [(ngModel)]="form.contactEmail"
            />
            @if (errors()['contactEmail']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="field" [class.invalid]="errors()['contactPhone']">
            <label for="phone">{{ 'company.contactPhone' | t }}</label>
            <input
              id="phone"
              name="phone"
              type="tel"
              maxlength="20"
              [(ngModel)]="form.contactPhone"
            />
            @if (errors()['contactPhone']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <div class="field" [class.invalid]="errors()['address']">
            <label for="address">{{ 'company.address' | t }}</label>
            <input id="address" name="address" maxlength="250" [(ngModel)]="form.address" />
            @if (errors()['address']; as e) {
              <span class="error">{{ e }}</span>
            }
          </div>
          <button type="submit" class="btn block" [disabled]="busy()">
            {{ 'common.save' | t }}
          </button>
        </form>
      } @else if (loadError(); as message) {
        <app-load-error [message]="message" (retry)="load()" />
      } @else {
        <div class="center-load"><span class="spinner"></span></div>
      }
    </div>
  `,
  styles: `
    .form {
      margin-top: 20px;
    }
  `,
})
export class HostCompanyPage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly company = signal<Company | null>(null);
  protected readonly busy = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly errors = signal<Record<string, string>>({});
  protected form = { tradeName: '', contactEmail: '', contactPhone: '', address: '' };

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.api
      .get<Company>('api/host/company')
      .then((c) => {
        this.company.set(c);
        this.form = {
          tradeName: c.tradeName,
          contactEmail: c.contactEmail,
          contactPhone: c.contactPhone,
          address: c.address,
        };
      })
      .catch((error) => this.loadError.set(this.toast.messageOf(error)));
  }

  protected async save(): Promise<void> {
    this.busy.set(true);
    this.errors.set({});
    try {
      this.company.set(await this.api.put<Company>('api/host/company', this.form));
      this.toast.success(this.i18n.t('common.saved'));
    } catch (error) {
      this.errors.set(fieldErrors(error));
      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }
}
