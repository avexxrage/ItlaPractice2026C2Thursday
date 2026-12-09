import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { NavigationStart, Router } from '@angular/router';
import { filter } from 'rxjs';
import { BackService } from '../core/back.service';
import { TranslatePipe } from '../core/i18n/translate.pipe';
import { DialogService } from './dialog.service';
import { trapTab } from './ui';

@Component({
  selector: 'app-dialog-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, TranslatePipe],
  template: `
    @if (dialog(); as d) {
      <div class="backdrop" (click)="cancel()" role="presentation">
        <div
          #panel
          class="sheet"
          role="dialog"
          aria-modal="true"
          tabindex="-1"
          [attr.aria-label]="d.title"
          (click)="$event.stopPropagation()"
          (keydown)="keepFocus($event, panel)"
        >
          <div class="sheet-grip"></div>
          <h2>{{ d.title }}</h2>
          @if (d.message) {
            <p class="muted message">{{ d.message }}</p>
          }
          @if (d.input; as input) {
            <div class="field">
              <label for="dialog-input">{{ input.label }}</label>
              @if (input.multiline) {
                <textarea
                  id="dialog-input"
                  [(ngModel)]="text"
                  [placeholder]="input.placeholder ?? ''"
                  maxlength="500"
                ></textarea>
              } @else {
                <input
                  id="dialog-input"
                  [type]="input.type ?? 'text'"
                  [(ngModel)]="text"
                  [placeholder]="input.placeholder ?? ''"
                  (keyup.enter)="accept()"
                />
              }
            </div>
          }
          <div class="buttons">
            <button type="button" class="btn secondary" (click)="cancel()">
              {{ d.cancelText ?? ('common.cancel' | t) }}
            </button>
            <button
              type="button"
              class="btn"
              [class.danger]="d.danger"
              [disabled]="!canAccept()"
              (click)="accept()"
            >
              {{ d.confirmText ?? ('common.confirm' | t) }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    h2 {
      margin-bottom: 8px;
    }
    .message {
      margin-bottom: 16px;
      white-space: pre-line;
    }
    .field {
      margin: 12px 0 4px;
    }
    .buttons {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 12px;
      margin-top: 20px;
    }
  `,
})
export class DialogHost {
  private readonly dialogs = inject(DialogService);
  protected readonly dialog = this.dialogs.active;
  protected readonly text = signal('');
  protected readonly canAccept = computed(() => {
    const input = this.dialog()?.input;
    return !input || this.text().trim().length >= (input.minLength ?? 1);
  });

  private readonly backs = inject(BackService);
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');

  constructor() {
    effect((onCleanup) => {
      if (!this.dialog()) {
        return;
      }

      this.text.set('');
      const previous = document.activeElement as HTMLElement | null;
      const remove = this.backs.push(() => this.cancel(), true);
      setTimeout(() => {
        const panel = this.panel()?.nativeElement;
        (panel?.querySelector<HTMLElement>('#dialog-input') ?? panel)?.focus();
      });
      onCleanup(() => {
        remove();
        previous?.focus?.();
      });
    });

    // Una pregunta no debe quedar abierta (ni confirmarse) en otra pantalla.
    inject(Router)
      .events.pipe(filter((event) => event instanceof NavigationStart))
      .subscribe(() => {
        if (this.dialog()) {
          this.dialogs.close(null);
        }
      });
  }

  protected keepFocus(event: KeyboardEvent, panel: HTMLElement): void {
    trapTab(event, panel);
  }

  protected cancel(): void {
    this.dialogs.close(null);
  }

  protected accept(): void {
    if (!this.canAccept()) {
      return;
    }

    this.dialogs.close(this.dialog()?.input ? this.text().trim() : true);
  }
}
