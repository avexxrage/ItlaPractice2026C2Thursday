import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import { AgoPipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { InboxService } from '../../core/inbox.service';
import { AppNotification, PagedResult } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';
import { EmptyState, LoadError, PageHead } from '../../shared/ui';

@Component({
  selector: 'app-notifications',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, EmptyState, LoadError, PageHead, TranslatePipe, AgoPipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'notifications.title' | t" [back]="null">
        @if (items().length > 0) {
          <button type="button" class="btn ghost small" (click)="markAll()">
            {{ 'notifications.markAll' | t }}
          </button>
        }
      </app-page-head>
      @if (loading()) {
        <div class="center-load"><span class="spinner"></span></div>
      } @else if (failed()) {
        <app-load-error (retry)="retry()" />
      } @else if (items().length === 0) {
        <app-empty
          icon="bell"
          [title]="'notifications.empty' | t"
          [text]="'notifications.emptyText' | t"
        />
      } @else {
        <div class="list">
          @for (n of items(); track n.id) {
            <button type="button" class="list-item" [class.unread]="!n.readAt" (click)="open(n)">
              <span class="dot" aria-hidden="true"></span>
              @if (!n.readAt) {
                <span class="sr-only">{{ 'notifications.unread' | t }}</span>
              }
              <div class="grow">
                <p class="bold">{{ n.title }}</p>
                <p class="small muted">{{ n.body }}</p>
                <p class="tiny faint">{{ n.createdAt | ago }}</p>
              </div>
              @if (n.link) {
                <app-icon name="chevron-right" class="chev" />
              }
            </button>
          }
        </div>
        @if (page() < totalPages()) {
          <button
            type="button"
            class="btn secondary block more"
            [disabled]="loadingMore()"
            (click)="load(page() + 1)"
          >
            {{ (loadingMore() ? 'common.loading' : 'common.loadMore') | t }}
          </button>
        }
      }
    </div>
  `,
  styles: `
    .list-item {
      align-items: flex-start;
    }
    .dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      margin-top: 8px;
      background: transparent;
      flex-shrink: 0;
    }
    .unread .dot {
      background: var(--accent);
    }
    .unread {
      background: var(--brand-soft);
    }
    .more {
      margin-top: 16px;
    }
  `,
})
export class NotificationsPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly inbox = inject(InboxService);
  private readonly toast = inject(ToastService);
  protected readonly items = signal<AppNotification[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadingMore = signal(false);
  protected readonly failed = signal(false);
  protected readonly page = signal(1);
  protected readonly totalPages = signal(1);

  constructor() {
    void this.load(1);
  }

  protected retry(): void {
    this.loading.set(true);
    void this.load(1);
  }

  protected async load(page: number): Promise<void> {
    if (page > 1) {
      if (this.loadingMore()) return;
      this.loadingMore.set(true);
    }

    this.failed.set(false);
    try {
      const result = await this.api.get<PagedResult<AppNotification>>('api/me/notifications', {
        page,
      });
      this.items.set(page === 1 ? result.items : [...this.items(), ...result.items]);
      this.page.set(page);
      this.totalPages.set(result.totalPages);
    } catch (error) {
      if (page === 1) {
        this.failed.set(true);
      } else {
        this.toast.error(error);
      }
    } finally {
      this.loading.set(false);
      this.loadingMore.set(false);
    }
  }

  protected async open(notification: AppNotification): Promise<void> {
    if (!notification.readAt) {
      this.items.update((list) =>
        list.map((n) =>
          n.id === notification.id ? { ...n, readAt: new Date().toISOString() } : n,
        ),
      );
      await this.api
        .post('api/me/notifications/read', {}, { id: notification.id })
        .catch(() => undefined);
      void this.inbox.refresh();
    }

    if (notification.link?.startsWith('/')) {
      await this.router.navigateByUrl(notification.link);
    }
  }

  protected async markAll(): Promise<void> {
    try {
      await this.api.post('api/me/notifications/read');
    } catch (error) {
      this.toast.error(error);
      return;
    }

    this.items.update((list) =>
      list.map((n) => ({ ...n, readAt: n.readAt ?? new Date().toISOString() })),
    );
    void this.inbox.refresh();
  }
}
