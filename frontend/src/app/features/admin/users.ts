import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Api } from '../../core/api';
import { DrDatePipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { AdminUser, PagedResult } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { DialogService } from '../../shared/dialog.service';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';

@Component({
  selector: 'app-admin-users',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, PageHead, TranslatePipe, DrDatePipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'admin.users' | t" back="/admin" />
      <form class="row search" (ngSubmit)="load(1)">
        <input
          class="input grow"
          name="q"
          type="search"
          [(ngModel)]="query"
          [placeholder]="'admin.searchUsers' | t"
          [attr.aria-label]="'admin.searchUsers' | t"
        />
        <button type="submit" class="btn" [attr.aria-label]="'common.search' | t">
          <app-icon name="search" [size]="18" />
        </button>
      </form>
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      }
      <div class="list">
        @for (u of items(); track u.id) {
          <div class="list-item">
            <div class="grow">
              <p class="bold">
                {{ u.fullName }}
                @if (u.role === 'Admin') {
                  <span class="badge info">Admin</span>
                }
              </p>
              <p class="small muted ellipsis">{{ u.email }} · {{ u.phoneNumber }}</p>
              <p class="tiny faint">
                {{ 'status.user.' + u.status | t }} ·
                {{ 'admin.registered' | t: { date: (u.registeredAt | drDate: 'short') } }}
                @if (u.providerId) {
                  · {{ 'admin.isHost' | t }}
                }
              </p>
            </div>
            @if (u.role !== 'Admin') {
              @if (u.status === 'Suspended') {
                <button type="button" class="btn secondary small" (click)="reactivate(u)">
                  {{ 'admin.reactivate' | t }}
                </button>
              } @else {
                <button type="button" class="btn danger-outline small" (click)="suspend(u)">
                  {{ 'admin.suspend' | t }}
                </button>
              }
            }
          </div>
        }
      </div>
      @if (page() < totalPages()) {
        <button
          type="button"
          class="btn secondary block more"
          [disabled]="loading()"
          (click)="load(page() + 1)"
        >
          {{ 'common.loadMore' | t }}
        </button>
      }
    </div>
  `,
  styles: `
    .search {
      margin-bottom: 16px;
    }
    .badge {
      margin-left: 6px;
    }
    .more {
      margin-top: 16px;
    }
  `,
})
export class UsersPage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(DialogService);
  private readonly i18n = inject(TranslateService);
  protected readonly items = signal<AdminUser[]>([]);
  protected readonly page = signal(1);
  protected readonly totalPages = signal(1);
  protected query = '';
  protected readonly loading = signal(false);

  constructor() {
    void this.load(1);
  }

  protected async load(page: number): Promise<void> {
    if (this.loading()) return;
    this.loading.set(true);
    try {
      const result = await this.api.get<PagedResult<AdminUser>>('api/admin/users', {
        search: this.query.trim() || undefined,
        page,
      });
      this.items.set(page === 1 ? result.items : [...this.items(), ...result.items]);
      this.page.set(page);
      this.totalPages.set(result.totalPages);
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.loading.set(false);
    }
  }

  protected async suspend(user: AdminUser): Promise<void> {
    const reason = await this.dialog.prompt({
      title: this.i18n.t('admin.suspendTitle', { name: user.fullName }),
      danger: true,
      input: { label: this.i18n.t('admin.rejectReason'), minLength: 3, multiline: true },
    });
    if (reason === null) return;
    await this.run(() => this.api.post(`api/admin/users/${user.id}/suspend`, { reason }));
  }

  protected async reactivate(user: AdminUser): Promise<void> {
    await this.run(() => this.api.post(`api/admin/users/${user.id}/reactivate`));
  }

  private async run(call: () => Promise<unknown>): Promise<void> {
    try {
      await call();
      this.toast.success(this.i18n.t('common.saved'));
      await this.load(1);
    } catch (error) {
      this.toast.error(error);
    }
  }
}
