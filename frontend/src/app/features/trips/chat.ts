import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { DrDatePipe, utcToDrParts } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { InboxService } from '../../core/inbox.service';
import { ChatMessage, ReservationView } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';
import { PageHead } from '../../shared/ui';

const POLL_MS = 8000;

@Component({
  selector: 'app-chat',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, Icon, PageHead, TranslatePipe, DrDatePipe],
  template: `
    <div class="chat">
      <div class="head">
        <app-page-head [title]="title()" [back]="backLink()" />
      </div>
      <div class="messages" #scroller>
        <p class="tiny faint center notice-text">{{ 'chat.notice' | t }}</p>
        @for (m of messages(); track m.id) {
          @if (showDay($index)) {
            <p class="day tiny faint">{{ m.sentAt | drDate: 'day' }}</p>
          }
          <div class="bubble" [class.mine]="m.senderId === me()">
            @if (m.senderId !== me()) {
              <span class="tiny bold sender">{{ m.senderName }}</span>
            }
            <p>{{ m.body }}</p>
            <span class="tiny time">{{ m.sentAt | drDate: 'time' }}</span>
          </div>
        } @empty {
          @if (!loading()) {
            <p class="muted center empty">{{ 'chat.empty' | t }}</p>
          }
        }
      </div>
      @if (canWrite()) {
        <form class="composer" (ngSubmit)="send()">
          <textarea
            name="body"
            rows="1"
            maxlength="2000"
            [(ngModel)]="text"
            [placeholder]="'chat.placeholder' | t"
            (keydown.enter)="onEnter($event)"
            [attr.aria-label]="'chat.placeholder' | t"
          ></textarea>
          <button
            type="submit"
            class="icon-btn send"
            [disabled]="sending() || !text.trim()"
            [attr.aria-label]="'chat.send' | t"
          >
            <app-icon name="send" [size]="20" />
          </button>
        </form>
      } @else if (!loading()) {
        <p class="closed small muted center">{{ 'chat.closed' | t }}</p>
      }
    </div>
  `,
  styles: `
    .chat {
      display: flex;
      flex-direction: column;
      height: 100dvh;
      max-width: 720px;
      margin: 0 auto;
    }
    .head {
      padding: calc(8px + var(--safe-top)) 12px 0;
      border-bottom: 1px solid var(--border);
    }
    .head ::ng-deep h1 {
      font-size: 1.05rem !important;
    }
    .messages {
      flex: 1;
      overflow-y: auto;
      padding: 16px;
      display: flex;
      flex-direction: column;
      gap: 8px;
    }
    .notice-text {
      margin-bottom: 8px;
    }
    .day {
      text-align: center;
      margin: 8px 0;
    }
    .day::first-letter {
      text-transform: uppercase;
    }
    .bubble {
      max-width: 80%;
      padding: 8px 12px;
      border-radius: 16px 16px 16px 4px;
      background: var(--surface-2);
      align-self: flex-start;
      display: flex;
      flex-direction: column;
      gap: 2px;
    }
    .bubble.mine {
      align-self: flex-end;
      background: var(--brand);
      color: var(--on-brand);
      border-radius: 16px 16px 4px 16px;
    }
    .bubble p {
      white-space: pre-wrap;
      word-break: break-word;
    }
    .time {
      opacity: 0.7;
      align-self: flex-end;
    }
    .sender {
      color: var(--brand);
    }
    .empty {
      margin-top: 32px;
    }
    .composer {
      display: flex;
      gap: 8px;
      align-items: flex-end;
      padding: 10px 12px calc(10px + var(--safe-bottom));
      border-top: 1px solid var(--border);
      background: var(--surface);
    }
    textarea {
      flex: 1;
      resize: none;
      min-height: 44px;
      max-height: 140px;
      padding: 11px 14px;
      border-radius: 22px;
      border: 1px solid var(--border);
      background: var(--surface-2);
      outline: none;
    }
    .send {
      background: var(--brand);
      color: var(--on-brand);
      width: 44px;
      height: 44px;
    }
    .send:disabled {
      opacity: 0.5;
    }
    .closed {
      padding: 16px;
      border-top: 1px solid var(--border);
    }
  `,
})
export class ChatPage {
  private readonly api = inject(Api);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly inbox = inject(InboxService);
  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');
  readonly id = input.required<string>();

  protected readonly reservation = signal<ReservationView | null>(null);
  protected readonly messages = signal<ChatMessage[]>([]);
  protected readonly loading = signal(true);
  protected readonly sending = signal(false);
  protected text = '';
  private timer: ReturnType<typeof setInterval> | null = null;

  protected readonly me = computed(() => this.auth.user()?.id ?? 0);
  protected readonly canWrite = computed(
    () => this.reservation()?.availableActions.includes('message') ?? false,
  );
  protected readonly title = computed(() => {
    const r = this.reservation();
    if (!r) return '';
    const other = r.role === 'renter' ? r.host.name : r.renter.name;
    return `${other} · ${r.vehicleTitle}`;
  });
  protected readonly backLink = computed(() => {
    const base = this.router.url.startsWith('/anfitrion') ? '/anfitrion/reservas' : '/viajes';
    return `${base}/${this.id()}`;
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => this.timer && clearInterval(this.timer));
    effect(() => {
      const id = Number(this.id());
      untracked(() => void this.start(id));
    });
  }

  protected showDay(index: number): boolean {
    const list = this.messages();
    // Compara el día en hora de RD (no en UTC), para no repetir la fecha en la noche.
    return (
      index === 0 ||
      utcToDrParts(list[index].sentAt).date !== utcToDrParts(list[index - 1].sentAt).date
    );
  }

  protected onEnter(event: Event): void {
    const keyboard = event as KeyboardEvent;
    // En el teclado del celular Enter hace salto de línea; en computadora envía (Shift+Enter = salto).
    if (!keyboard.shiftKey && window.matchMedia('(pointer: fine)').matches) {
      event.preventDefault();
      void this.send();
    }
  }

  protected async send(): Promise<void> {
    const body = this.text.trim();
    if (!body || this.sending()) {
      return;
    }

    this.sending.set(true);
    try {
      const message = await this.api.post<ChatMessage>(`api/reservations/${this.id()}/messages`, {
        body,
      });
      this.text = '';
      this.append([message]);
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.sending.set(false);
    }
  }

  private async start(id: number): Promise<void> {
    this.loading.set(true);
    try {
      this.reservation.set(await this.api.get<ReservationView>(`api/reservations/${id}`));
      const list = await this.api.get<ChatMessage[]>(`api/reservations/${id}/messages`);
      this.messages.set(list);
      this.scrollDown();
      void this.inbox.refresh();
    } catch (error) {
      this.toast.error(error);
    } finally {
      this.loading.set(false);
    }

    if (this.timer) clearInterval(this.timer);
    this.timer = setInterval(() => {
      if (document.visibilityState === 'visible') {
        void this.poll(id);
      }
    }, POLL_MS);
  }

  private async poll(id: number): Promise<void> {
    const last = this.messages().at(-1)?.id;
    try {
      const list = await this.api.get<ChatMessage[]>(`api/reservations/${id}/messages`, {
        after: last,
      });
      if (list.length) {
        this.append(list);
        void this.inbox.refresh();
      }
    } catch {
      // Se reintenta en la siguiente vuelta.
    }
  }

  private append(list: ChatMessage[]): void {
    const known = new Set(this.messages().map((m) => m.id));
    const fresh = list.filter((m) => !known.has(m.id));
    if (fresh.length) {
      this.messages.set([...this.messages(), ...fresh]);
      this.scrollDown();
    }
  }

  private scrollDown(): void {
    setTimeout(() => {
      const el = this.scroller()?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }
}
