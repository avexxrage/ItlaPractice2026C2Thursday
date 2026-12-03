import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnDestroy, computed, inject, input, model, output } from '@angular/core';
import { Router } from '@angular/router';
import { TranslatePipe } from '../core/i18n/translate.pipe';
import { DamageClaimStatus, ReservationStatus, SecurityDepositStatus, VehicleStatus, VerificationStatus } from '../core/models';
import { Icon } from './icon';

/** Encabezado de página con botón para volver. */
@Component({
  selector: 'app-page-head',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, TranslatePipe],
  template: `
    <header class="page-head">
      @if (back() !== null) {
        <button type="button" class="icon-btn" (click)="goBack()" [attr.aria-label]="'common.back' | t">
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
  readonly title = input.required<string>();
  /** Ruta a la que volver si no hay historial; null oculta el botón. */
  readonly back = input<string | null>('/');

  protected goBack(): void {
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
    .empty { display: flex; flex-direction: column; align-items: center; text-align: center; gap: 8px; padding: 40px 16px; }
    .circle { width: 64px; height: 64px; border-radius: 50%; background: var(--brand-soft); color: var(--brand); display: grid; place-items: center; margin-bottom: 4px; }
    p { max-width: 340px; }
  `,
})
export class EmptyState {
  readonly icon = input('info');
  readonly title = input.required<string>();
  readonly text = input<string | null>(null);
}

/** Selector de 1 a 5 estrellas. */
@Component({
  selector: 'app-stars-input',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, TranslatePipe],
  template: `
    <div class="stars" role="radiogroup" [attr.aria-label]="'review.rating' | t">
      @for (n of [1, 2, 3, 4, 5]; track n) {
        <button type="button" role="radio" [attr.aria-checked]="value() === n" [attr.aria-label]="n" (click)="value.set(n)" [class.on]="n <= value()">
          <app-icon name="star" [size]="34" [filled]="n <= value()" [stroke]="1.5" />
        </button>
      }
    </div>
  `,
  styles: `
    .stars { display: flex; gap: 4px; justify-content: center; }
    button { background: none; border: 0; padding: 4px; color: var(--text-3); cursor: pointer; }
    button.on { color: var(--star); }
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
  readonly value = input.required<ReservationStatus | SecurityDepositStatus | DamageClaimStatus | VehicleStatus | VerificationStatus>();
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
        <div class="sheet" role="dialog" aria-modal="true" [attr.aria-label]="title()" (click)="$event.stopPropagation()">
          <div class="sheet-grip"></div>
          <div class="sheet-head">
            <h2>{{ title() }}</h2>
            <button type="button" class="icon-btn" (click)="closed.emit()" [attr.aria-label]="'common.close' | t"><app-icon name="x" /></button>
          </div>
          <ng-content />
        </div>
      </div>
    }
  `,
})
export class Sheet {
  readonly open = input(false);
  readonly title = input('');
  readonly closed = output<void>();
}

/** Vista previa de una foto elegida en el dispositivo (antes de subirla). */
@Component({
  selector: 'app-local-thumb',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `@if (url()) {<img [src]="url()" alt="" />}`,
  styles: `:host { display: block; width: 100%; height: 100%; } img { width: 100%; height: 100%; object-fit: cover; display: block; }`,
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
