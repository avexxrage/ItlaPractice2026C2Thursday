import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Api } from '../../core/api';
import { DrDatePipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { Company, Provider } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { EmptyState, PageHead, StatusBadge } from '../../shared/ui';

@Component({
  selector: 'app-admin-providers',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [EmptyState, PageHead, StatusBadge, TranslatePipe, DrDatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'admin.hosts' | t" back="/admin" />
      <div class="tabs" role="tablist">
        <button
          type="button"
          class="tab"
          role="tab"
          [class.on]="tab() === 'providers'"
          [attr.aria-selected]="tab() === 'providers'"
          (click)="tab.set('providers')"
        >
          {{ 'admin.providers' | t }}
        </button>
        <button
          type="button"
          class="tab"
          role="tab"
          [class.on]="tab() === 'companies'"
          [attr.aria-selected]="tab() === 'companies'"
          (click)="tab.set('companies')"
        >
          {{ 'admin.companies' | t }}
        </button>
      </div>
      @if (tab() === 'providers') {
        <label class="check small only">
          <input type="checkbox" [checked]="onlyPending()" (change)="togglePending()" />{{
            'admin.onlyPending' | t
          }}
        </label>
        @for (p of providers(); track p.id) {
          <article class="card stack-s item">
            <div class="row between">
              <h3>{{ p.companyName ?? p.userFullName }}</h3>
              <app-status kind="verification" [value]="p.verificationStatus" />
            </div>
            <p class="small muted">
              {{
                (p.type === 'RentACarCompany' ? 'admin.typeCompany' : 'admin.typeIndividual') | t
              }}
              · {{ 'admin.vehiclesN' | t: { count: p.vehicleCount } }} ·
              {{ p.createdAt | drDate: 'short' }}
            </p>
            @if (p.verificationStatus !== 'Verified') {
              <div class="grid-2">
                <button
                  type="button"
                  class="btn danger-outline small"
                  [disabled]="busy()"
                  (click)="rejectProvider(p)"
                >
                  {{ 'admin.reject' | t }}
                </button>
                <button
                  type="button"
                  class="btn small"
                  [disabled]="busy()"
                  (click)="verifyProvider(p)"
                >
                  {{ 'admin.verify' | t }}
                </button>
              </div>
            }
          </article>
        } @empty {
          <app-empty icon="check" [title]="'admin.nothingPending' | t" />
        }
      } @else {
        @for (c of companies(); track c.id) {
          <article class="card stack-s item">
            <div class="row between">
              <h3>{{ c.tradeName }}</h3>
              <app-status kind="verification" [value]="c.verificationStatus" />
            </div>
            <div class="kv">
              <span>RNC</span><span>{{ c.rnc }}</span>
            </div>
            <div class="kv">
              <span>{{ 'company.commercialRegistry' | t }}</span
              ><span>{{ c.commercialRegistry }}</span>
            </div>
            <div class="kv">
              <span>{{ 'company.contactEmail' | t }}</span
              ><span>{{ c.contactEmail }}</span>
            </div>
            <div class="kv">
              <span>{{ 'company.contactPhone' | t }}</span
              ><span>{{ c.contactPhone }}</span>
            </div>
            <div class="kv">
              <span>{{ 'company.address' | t }}</span
              ><span>{{ c.address }}</span>
            </div>
            @if (c.verificationStatus === 'Pending') {
              <div class="grid-2">
                <button
                  type="button"
                  class="btn danger-outline small"
                  [disabled]="busy()"
                  (click)="companyAction(c, 'reject')"
                >
                  {{ 'admin.reject' | t }}
                </button>
                <button
                  type="button"
                  class="btn small"
                  [disabled]="busy()"
                  (click)="companyAction(c, 'verify')"
                >
                  {{ 'admin.verify' | t }}
                </button>
              </div>
            }
          </article>
        } @empty {
          <app-empty icon="building" [title]="'admin.noCompanies' | t" />
        }
      }
    </div>
  `,
  styles: `
    .item {
      margin-bottom: 12px;
    }
    .only {
      margin-bottom: 12px;
    }
  `,
})
export class ProvidersPage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);
  protected readonly tab = signal<'providers' | 'companies'>('providers');
  protected readonly providers = signal<Provider[]>([]);
  protected readonly companies = signal<Company[]>([]);
  protected readonly onlyPending = signal(true);
  protected readonly busy = signal(false);

  constructor() {
    void this.load();
  }

  protected togglePending(): void {
    this.onlyPending.set(!this.onlyPending());
    void this.load();
  }

  protected async verifyProvider(p: Provider): Promise<void> {
    if (p.type === 'RentACarCompany') {
      const company = this.companies().find((c) => c.id === p.companyId);
      if (company && company.verificationStatus !== 'Verified') {
        this.toast.info(this.i18n.t('admin.verifyCompanyFirst'));
        this.tab.set('companies');
        return;
      }
    }

    await this.run(() => this.api.post(`api/admin/providers/${p.id}/verify`));
  }

  protected async rejectProvider(p: Provider): Promise<void> {
    const reason = await this.dialog.prompt({
      title: this.i18n.t('admin.rejectTitle'),
      danger: true,
      input: { label: this.i18n.t('admin.rejectReason'), minLength: 3, multiline: true },
    });
    if (reason === null) return;
    await this.run(() => this.api.post(`api/admin/providers/${p.id}/reject`, { reason }));
  }

  protected async companyAction(c: Company, action: 'verify' | 'reject'): Promise<void> {
    if (
      action === 'reject' &&
      !(await this.dialog.confirm({
        title: this.i18n.t('admin.rejectCompanyConfirm', { name: c.tradeName }),
        danger: true,
      }))
    ) {
      return;
    }

    await this.run(() => this.api.post(`api/admin/companies/${c.id}/${action}`));
  }

  private async run(call: () => Promise<unknown>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      await call();
      this.toast.success(this.i18n.t('common.saved'));
      await this.load();
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.busy.set(false);
    }
  }

  private async load(): Promise<void> {
    try {
      const [providers, companies] = await Promise.all([
        this.api.get<Provider[]>('api/admin/providers', {
          status: this.onlyPending() ? 'Pending' : undefined,
        }),
        this.api.get<Company[]>('api/admin/companies'),
      ]);
      this.providers.set(providers);
      this.companies.set(companies);
    } catch (error) {
      this.toast.error(error);
    }
  }
}
