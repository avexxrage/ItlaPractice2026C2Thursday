import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { AgoPipe, MoneyPipe } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { OpenClaim, ReservationView } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';
import { EmptyState, PageHead, Sheet, StatusBadge } from '../../shared/ui';

/** Reclamaciones por daños: el equipo revisa las fotos y decide. */
@Component({
  selector: 'app-admin-claims',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Icon, EmptyState, PageHead, Sheet, StatusBadge, TranslatePipe, MoneyPipe, AgoPipe],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'admin.claims' | t" back="/admin" />
      @for (c of items(); track c.id) {
        <article class="card stack-s item">
          <div class="row between">
            <span class="bold">{{ c.claimedAmount | money }}</span>
            <app-status kind="claim" [value]="c.status" />
          </div>
          <p class="small muted">{{ c.vehicleTitle }} · {{ c.renterName }} · {{ c.createdAt | ago }}</p>
          <p>{{ c.description }}</p>
          <p class="tiny muted">{{ 'admin.evidenceN' | t: { count: c.evidenceCount } }}</p>
          <a class="btn secondary small" [routerLink]="['/admin/reservas', c.reservationId]"><app-icon name="eye" [size]="16" />{{ 'admin.viewReservation' | t }}</a>
          @if (c.status === 'Submitted') {
            <button type="button" class="btn ghost small" (click)="startReview(c)">{{ 'admin.startReview' | t }}</button>
          }
          @if (c.status === 'Submitted' || c.status === 'UnderReview') {
            <div class="grid-2">
              <button type="button" class="btn danger-outline small" (click)="open(c, 'reject')">{{ 'admin.rejectClaim' | t }}</button>
              <button type="button" class="btn small" (click)="open(c, 'accept')">{{ 'admin.acceptClaim' | t }}</button>
            </div>
          }
          @if (c.status === 'Accepted') {
            <button type="button" class="btn small" (click)="open(c, 'retain')">{{ 'admin.retainDeposit' | t }}</button>
          }
        </article>
      } @empty {
        <app-empty icon="check" [title]="'admin.noClaims' | t" />
      }
    </div>

    <app-sheet [open]="!!active()" [title]="(mode() === 'retain' ? 'admin.retainDeposit' : mode() === 'accept' ? 'admin.acceptClaim' : 'admin.rejectClaim') | t" (closed)="active.set(null)">
      <div class="stack">
        @if (mode() === 'retain') {
          <p class="small muted">{{ 'admin.retainHint' | t: { amount: (active()?.claimedAmount ?? 0) | money } }}</p>
          <div class="field">
            <label for="amount">{{ 'admin.retainAmount' | t }}</label>
            <input id="amount" type="number" inputmode="decimal" min="1" [(ngModel)]="amount" />
          </div>
        } @else if (mode() === 'accept') {
          <div class="notice warning"><app-icon name="info" /><span class="small">{{ 'admin.acceptHint' | t }}</span></div>
        }
        <div class="field">
          <label for="notes">{{ 'admin.resolutionNotes' | t }}</label>
          <textarea id="notes" rows="4" maxlength="2000" [(ngModel)]="notes"></textarea>
        </div>
        <button type="button" class="btn block" [class.danger]="mode() === 'reject'" [disabled]="busy() || notes.trim().length < 5 || (mode() === 'retain' && !amount)" (click)="submit()">
          {{ 'common.confirm' | t }}
        </button>
      </div>
    </app-sheet>
  `,
  styles: `.item { margin-bottom: 12px; }`,
})
export class ClaimsPage {
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly items = signal<OpenClaim[]>([]);
  protected readonly active = signal<OpenClaim | null>(null);
  protected readonly mode = signal<'accept' | 'reject' | 'retain'>('accept');
  protected readonly busy = signal(false);
  protected notes = '';
  protected amount: number | null = null;

  constructor() {
    void this.load();
  }

  protected open(claim: OpenClaim, mode: 'accept' | 'reject' | 'retain'): void {
    this.mode.set(mode);
    this.notes = '';
    this.amount = claim.claimedAmount;
    this.active.set(claim);
  }

  protected async startReview(claim: OpenClaim): Promise<void> {
    try {
      await this.api.post(`api/admin/claims/${claim.id}/review`);
      await this.load();
    } catch (error) {
      this.toast.error(error);
    }
  }

  protected async submit(): Promise<void> {
    const claim = this.active();
    if (!claim) return;
    this.busy.set(true);
    try {
      if (this.mode() === 'retain') {
        const reservation = await this.api.get<ReservationView>(`api/reservations/${claim.reservationId}`);
        if (!reservation.deposit) {
          throw this.i18n.t('admin.noDeposit');
        }

        await this.api.post(`api/admin/deposits/${reservation.deposit.id}/retain`, { damageClaimId: claim.id, amount: this.amount, notes: this.notes.trim() });
      } else {
        await this.api.post(`api/admin/claims/${claim.id}/${this.mode()}`, { notes: this.notes.trim() });
      }

      this.active.set(null);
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
      this.items.set(await this.api.get<OpenClaim[]>('api/admin/claims'));
    } catch (error) {
      this.toast.error(error);
    }
  }
}
