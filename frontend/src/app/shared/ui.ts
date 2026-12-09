import { Location } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  computed,
  effect,
  inject,
  input,
  model,
  output,
  viewChild,
} from '@angular/core';
import { Router } from '@angular/router';
import { BackService } from '../core/back.service';
import { TranslatePipe } from '../core/i18n/translate.pipe';
import {
  DamageClaimStatus,
  ReservationStatus,
  SecurityDepositStatus,
  VehicleStatus,
  VerificationStatus,
} from '../core/models';
import { Icon } from './icon';

/** Encabezado de página con botón para volver. */
@Component({
  selector: 'app-page-head',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, TranslatePipe],
  template: `
    <header class="page-head">
      @if (back() !== null) {
        <button
          type="button"
          class="icon-btn"
          (click)="goBack()"
          [attr.aria-label]="'common.back' | t"
        >
          <app-icon name="chevron-left" [size]="24" />
        </button>
      }
      <h1>{{ title() }}</h1>
      <ng-content />
    </header>
  `,
})
export class PageHead {
  private readonly location = inject(Location);
  private readonly router = inject(Router);
  private readonly backs = inject(BackService);
  readonly title = input.required<string>();
  /** Ruta a la que volver si no hay historial; null oculta el botón. */
  readonly back = input<string | null>('/');

  protected goBack(): void {
    // Primero vuelve al paso anterior de un formulario, si lo hay.
    if (this.backs.handle()) {
      return;
    }

    const state = this.location.getState() as { navigationId?: number } | null;
    if (state?.navigationId && state.navigationId > 1) {
      this.location.back();
    } else {
      void this.router.navigateByUrl(this.back() ?? '/');
    }
  }
}

/** Estado vacío con ícono, texto y acción opcional. */
@Component({
  selector: 'app-empty',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon],
  template: `
    <div class="empty">
      <div class="circle"><app-icon [name]="icon()" [size]="28" /></div>
      <h3>{{ title() }}</h3>
      @if (text()) {
        <p class="muted">{{ text() }}</p>
      }
      <ng-content />
    </div>
  `,
  styles: `
    .empty {
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
      gap: 8px;
      padding: 40px 16px;
    }
    .circle {
      width: 64px;
      height: 64px;
      border-radius: 50%;
      background: var(--brand-soft);
      color: var(--brand);
      display: grid;
      place-items: center;
      margin-bottom: 4px;
    }
    p {
      max-width: 340px;
    }
  `,
})
export class EmptyState {
  readonly icon = input('info');
  readonly title = input.required<string>();
  readonly text = input<string | null>(null);
}

/** Estado de error al cargar una pantalla, con botón para reintentar. */
@Component({
  selector: 'app-load-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [EmptyState, TranslatePipe],
  template: `
    <app-empty
      icon="alert"
      [title]="'errors.loadTitle' | t"
      [text]="message() ?? ('errors.network' | t)"
    >
      <button type="button" class="btn secondary" (click)="retry.emit()">
        {{ 'common.retry' | t }}
      </button>
    </app-empty>
  `,
})
export class LoadError {
  readonly message = input<string | null>(null);
  readonly retry = output<void>();
}

/** Selector de 1 a 5 estrellas. */
@Component({
  selector: 'app-stars-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, TranslatePipe],
  template: `
    <div class="stars" role="radiogroup" [attr.aria-label]="'review.rating' | t">
      @for (n of [1, 2, 3, 4, 5]; track n) {
        <button
          type="button"
          role="radio"
          [attr.aria-checked]="value() === n"
          [attr.aria-label]="n"
          (click)="value.set(n)"
          [class.on]="n <= value()"
        >
          <app-icon name="star" [size]="34" [filled]="n <= value()" [stroke]="1.5" />
        </button>
      }
    </div>
  `,
  styles: `
    .stars {
      display: flex;
      gap: 4px;
      justify-content: center;
    }
    button {
      background: none;
      border: 0;
      padding: 4px;
      color: var(--text-3);
      cursor: pointer;
    }
    button.on {
      color: var(--star);
    }
  `,
})
export class StarsInput {
  readonly value = model(0);
}

type StatusKind = 'reservation' | 'deposit' | 'claim' | 'vehicle' | 'verification';

const TONES: Record<string, string> = {
  Pending: 'warning',
  Confirmed: 'brand',
  Active: 'info',
  Completed: 'success',
  Cancelled: 'danger',
  Held: 'info',
  Released: 'success',
  Retained: 'danger',
  Submitted: 'warning',
  UnderReview: 'info',
  Accepted: 'danger',
  Rejected: 'danger',
  Draft: '',
  Inactive: '',
  UnderMaintenance: 'warning',
  Verified: 'success',
};

/** Etiqueta de color según el estado. */
@Component({
  selector: 'app-status',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslatePipe],
  template: `<span class="badge {{ tone() }}">{{ 'status.' + kind() + '.' + value() | t }}</span>`,
})
export class StatusBadge {
  readonly kind = input.required<StatusKind>();
  readonly value = input.required<
    | ReservationStatus
    | SecurityDepositStatus
    | DamageClaimStatus
    | VehicleStatus
    | VerificationStatus
  >();
  protected readonly tone = computed(() => {
    if (this.kind() === 'vehicle' && this.value() === 'Active') {
      return 'success';
    }

    if (this.kind() === 'claim' && this.value() === 'Rejected') {
      return '';
    }

    return TONES[this.value()] ?? '';
  });
}

/** Hoja inferior (en escritorio, diálogo centrado). */
@Component({
  selector: 'app-sheet',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, TranslatePipe],
  template: `
    @if (open()) {
      <div class="backdrop" (click)="closed.emit()" role="presentation">
        <div
          #panel
          class="sheet"
          role="dialog"
          aria-modal="true"
          tabindex="-1"
          [attr.aria-label]="title()"
          (click)="$event.stopPropagation()"
          (keydown)="keepFocus($event, panel)"
        >
          <div class="sheet-grip"></div>
          <div class="sheet-head">
            <h2>{{ title() }}</h2>
            <button
              type="button"
              class="icon-btn"
              (click)="closed.emit()"
              [attr.aria-label]="'common.close' | t"
            >
              <app-icon name="x" />
            </button>
          </div>
          <ng-content />
        </div>
      </div>
    }
  `,
})
export class Sheet {
  private readonly backs = inject(BackService);
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');
  readonly open = input(false);
  readonly title = input('');
  readonly closed = output<void>();

  constructor() {
    // Atrás de Android y Escape cierran la hoja; el foco entra al abrirla y vuelve al cerrarla.
    effect((onCleanup) => {
      if (!this.open()) {
        return;
      }

      const previous = document.activeElement as HTMLElement | null;
      const remove = this.backs.push(() => this.closed.emit(), true);
      setTimeout(() => this.panel()?.nativeElement.focus());
      onCleanup(() => {
        remove();
        previous?.focus?.();
      });
    });
  }

  protected keepFocus(event: KeyboardEvent, panel: HTMLElement): void {
    trapTab(event, panel);
  }
}

/** Mantiene el foco del teclado dentro de una hoja o diálogo abierto. */
export function trapTab(event: KeyboardEvent, container: HTMLElement): void {
  if (event.key !== 'Tab') {
    return;
  }

  const items = Array.from(
    container.querySelectorAll<HTMLElement>(
      'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])',
    ),
  ).filter((el) => el.offsetParent !== null);
  if (items.length === 0) {
    event.preventDefault();
    return;
  }

  const first = items[0];
  const last = items[items.length - 1];
  const active = document.activeElement;
  if (event.shiftKey && (active === first || active === container)) {
    event.preventDefault();
    last.focus();
  } else if (!event.shiftKey && active === last) {
    event.preventDefault();
    first.focus();
  }
}

/** Vista previa de una foto elegida en el dispositivo (antes de subirla). */
@Component({
  selector: 'app-local-thumb',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (url()) {
    <img [src]="url()" alt="" />
  }`,
  styles: `
    :host {
      display: block;
      width: 100%;
      height: 100%;
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: cover;
      display: block;
    }
  `,
})
export class LocalThumb implements OnDestroy {
  readonly file = input.required<File>();
  private current: string | null = null;
  protected readonly url = computed(() => {
    if (this.current) URL.revokeObjectURL(this.current);
    this.current = URL.createObjectURL(this.file());
    return this.current;
  });

  ngOnDestroy(): void {
    if (this.current) URL.revokeObjectURL(this.current);
  }
}
