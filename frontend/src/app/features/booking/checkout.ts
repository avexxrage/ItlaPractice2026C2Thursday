import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api, fieldErrors } from '../../core/api';
import { AuthService } from '../../core/auth.service';
import { DrDatePipe, MoneyPipe, drToUtcIso, drToday } from '../../core/format';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { TranslateService } from '../../core/i18n/translate.service';
import { QuoteResponse, ReservationView, VehicleDetail } from '../../core/models';
import { ToastService } from '../../core/toast.service';
import { FileImage } from '../../shared/file-image';
import { Icon } from '../../shared/icon';
import { EmptyState, PageHead } from '../../shared/ui';

@Component({
  selector: 'app-checkout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterLink,
    FileImage,
    Icon,
    PageHead,
    EmptyState,
    TranslatePipe,
    MoneyPipe,
    DrDatePipe,
  ],
  template: `
    <div class="page narrow">
      <app-page-head [title]="'checkout.title' | t" [back]="vehicleLink()" />

      @if (invalidDates()) {
        <app-empty icon="calendar" [title]="'checkout.invalidDates' | t">
          <a class="btn" [routerLink]="vehicleLink()">{{ 'vehicle.chooseDates' | t }}</a>
        </app-empty>
      } @else if (vehicle(); as v) {
        <section class="summary card">
          <app-file-image class="thumb" [key]="v.photos[0]?.fileReference" [alt]="v.brand" />
          <div class="grow">
            <h3>{{ v.brand }} {{ v.model }} {{ v.year }}</h3>
            <p class="muted small">{{ v.providerDisplayName }}</p>
            <p class="muted small">
              <app-icon name="pin" [size]="13" /> {{ v.city }}, {{ v.province }}
            </p>
          </div>
        </section>

        <section class="section">
          <h2>{{ 'checkout.trip' | t }}</h2>
          <div class="trip card flat">
            <div>
              <p class="small muted">{{ 'checkout.pickup' | t }}</p>
              <p class="bold">{{ desde() | drDate: 'day' }}</p>
              <p class="small">{{ recogida() }}</p>
            </div>
            <app-icon name="chevron-right" class="faint" />
            <div>
              <p class="small muted">{{ 'checkout.return' | t }}</p>
              <p class="bold">{{ hasta() | drDate: 'day' }}</p>
              <p class="small">{{ devolucion() }}</p>
            </div>
            <a
              class="link-btn small change"
              [routerLink]="vehicleLink()"
              [queryParams]="{
                desde: desde(),
                hasta: hasta(),
                recogida: recogida(),
                devolucion: devolucion(),
              }"
              >{{ 'common.change' | t }}</a
            >
          </div>
        </section>

        @if (v.settings.offersDelivery) {
          <section class="section">
            <h2>{{ 'checkout.howToGet' | t }}</h2>
            <div class="options">
              <label class="option" [class.on]="!delivery()">
                <input
                  type="radio"
                  name="delivery"
                  [checked]="!delivery()"
                  (change)="delivery.set(false)"
                />
                <div class="grow">
                  <p class="bold">{{ 'checkout.pickupAtHost' | t }}</p>
                  <p class="muted small">{{ 'checkout.pickupAtHostText' | t }}</p>
                </div>
              </label>
              <label class="option" [class.on]="delivery()">
                <input
                  type="radio"
                  name="delivery"
                  [checked]="delivery()"
                  (change)="delivery.set(true)"
                />
                <div class="grow">
                  <p class="bold">
                    {{ 'checkout.deliveryTo' | t }} · {{ v.settings.deliveryFee ?? 0 | money }}
                  </p>
                  <p class="muted small">
                    {{ v.settings.deliveryNotes ?? ('checkout.deliveryText' | t) }}
                  </p>
                </div>
              </label>
            </div>
            @if (delivery()) {
              <div class="field" [class.invalid]="errors()['deliveryAddress']">
                <label for="address">{{ 'checkout.address' | t }}</label>
                <textarea
                  id="address"
                  rows="2"
                  maxlength="250"
                  aria-describedby="address-hint"
                  [ngModel]="address()"
                  (ngModelChange)="address.set($event)"
                  [placeholder]="'checkout.addressPlaceholder' | t"
                ></textarea>
                <span id="address-hint" class="hint">{{ 'checkout.addressMin' | t }}</span>
                @if (errors()['deliveryAddress']; as e) {
                  <span class="error">{{ e }}</span>
                }
              </div>
            }
          </section>
        }

        <section class="section">
          <h2>{{ 'checkout.price' | t }}</h2>
          @if (quote(); as q) {
            <div class="card">
              <div class="kv">
                <span
                  >{{ q.price.dailyRate | money }} ×
                  {{ 'common.daysN' | t: { count: q.price.days } }}</span
                ><span>{{ q.price.subtotal | money }}</span>
              </div>
              @if (q.price.discount > 0) {
                <div class="kv good">
                  <span>{{ 'checkout.discount' | t: { percent: q.price.discountPercent } }}</span
                  ><span>-{{ q.price.discount | money }}</span>
                </div>
              }
              @if (q.price.deliveryFee > 0) {
                <div class="kv">
                  <span>{{ 'checkout.deliveryFee' | t }}</span
                  ><span>{{ q.price.deliveryFee | money }}</span>
                </div>
              }
              <div class="kv total">
                <span>{{ 'checkout.total' | t }}</span
                ><span>{{ q.price.total | money }}</span>
              </div>
              @if (q.price.includedKm) {
                <p class="muted small km">
                  {{ 'checkout.includedKm' | t: { km: q.price.includedKm } }}
                </p>
              }
            </div>
            <div class="card flat deposit">
              <div class="kv">
                <span>{{ 'checkout.deposit' | t }}</span
                ><span>{{ q.estimatedDeposit | money }}</span>
              </div>
              <p class="muted small">{{ 'checkout.depositText' | t }}</p>
            </div>
            @if (!q.available) {
              <div class="notice danger">
                <app-icon name="alert" /><span>{{
                  q.unavailableReason ?? ('vehicle.unavailable' | t)
                }}</span>
              </div>
            }
          } @else if (quoteError()) {
            <div class="notice danger">
              <app-icon name="alert" /><span>{{ quoteError() }}</span>
            </div>
          } @else {
            <div class="skeleton" style="height: 140px"></div>
          }
        </section>

        <section class="section">
          <h2>{{ 'checkout.payment' | t }}</h2>
          <div class="notice">
            <app-icon name="money" /><span>{{ 'checkout.paymentText' | t }}</span>
          </div>
        </section>

        @if (quote(); as q) {
          <section class="section">
            <h2>{{ 'vehicle.cancellation' | t }}</h2>
            <p class="muted">
              {{
                'checkout.freeCancelUntil'
                  | t: { date: (q.freeCancellationUntil | drDate: 'datetime') }
              }}
            </p>
          </section>
        }

        @if (auth.user(); as user) {
          @if (!user.canRent) {
            <section class="section">
              <div class="notice warning">
                <app-icon name="shield" />
                <div class="stack-s">
                  @switch (verificationState()) {
                    @case ('pending') {
                      <p class="bold">{{ 'checkout.verifyPending' | t }}</p>
                      <p class="small">{{ 'checkout.verifyPendingText' | t }}</p>
                    }
                    @case ('rejected') {
                      <p class="bold">{{ 'checkout.verifyRejected' | t }}</p>
                      <p class="small">{{ user.renterVerificationNotes }}</p>
                      <a
                        class="btn small"
                        routerLink="/cuenta/verificacion"
                        [queryParams]="{ volver: currentUrl() }"
                        >{{ 'checkout.verifyAgain' | t }}</a
                      >
                    }
                    @default {
                      <p class="bold">{{ 'checkout.verifyNeeded' | t }}</p>
                      <p class="small">{{ 'checkout.verifyNeededText' | t }}</p>
                      <a
                        class="btn small"
                        routerLink="/cuenta/verificacion"
                        [queryParams]="{ volver: currentUrl() }"
                        >{{ 'checkout.verifyNow' | t }}</a
                      >
                    }
                  }
                </div>
              </div>
            </section>
          }
        }

        <p class="muted small agree">
          {{ 'checkout.agree' | t }}
          <a routerLink="/legal/terminos">{{ 'legal.terms' | t }}</a>.
        </p>
      } @else if (loadError()) {
        <app-empty icon="alert" [title]="'errors.loadTitle' | t" [text]="'errors.network' | t" />
      } @else {
        <div class="center-load"><span class="spinner"></span></div>
      }
    </div>

    @if (vehicle() && !invalidDates()) {
      <div class="action-bar">
        <div class="action-bar-inner">
          <div class="grow">
            @if (quote(); as q) {
              <p class="bold">{{ q.price.total | money }}</p>
              <p class="muted small">
                {{ (q.instantBook ? 'checkout.instantNote' : 'checkout.requestNote') | t }}
              </p>
            }
          </div>
          <button type="button" class="btn accent" [disabled]="!canSubmit()" (click)="submit()">
            @if (submitting()) {
              <span class="spinner"></span>
            }
            {{ (quote()?.instantBook ? 'checkout.bookNow' : 'checkout.sendRequest') | t }}
          </button>
        </div>
      </div>
    }
  `,
  styles: `
    .summary {
      display: flex;
      gap: 12px;
      align-items: center;
    }
    .thumb {
      width: 96px;
      height: 72px;
      border-radius: var(--radius);
      flex-shrink: 0;
    }
    .trip {
      display: flex;
      align-items: center;
      gap: 12px;
      position: relative;
    }
    .trip > div {
      flex: 1;
    }
    .change {
      position: absolute;
      top: 12px;
      right: 14px;
    }
    .options {
      display: flex;
      flex-direction: column;
      gap: 10px;
      margin-bottom: 12px;
    }
    .option {
      display: flex;
      gap: 12px;
      align-items: flex-start;
      padding: 14px;
      border: 1px solid var(--border);
      border-radius: var(--radius);
      cursor: pointer;
    }
    .option.on {
      border-color: var(--brand);
      background: var(--brand-soft);
    }
    .option input {
      accent-color: var(--brand);
      width: 20px;
      height: 20px;
      margin: 2px 0 0;
    }
    .good {
      color: var(--success);
    }
    .km {
      margin-top: 8px;
    }
    .deposit {
      margin-top: 12px;
    }
    .deposit p {
      margin-top: 4px;
    }
    .notice {
      margin-top: 12px;
    }
    .agree {
      margin-top: 24px;
    }
    .page {
      padding-bottom: 140px;
    }
  `,
})
export class CheckoutPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(TranslateService);
  protected readonly auth = inject(AuthService);

  readonly id = input.required<string>();
  readonly desde = input<string>('');
  readonly hasta = input<string>('');
  readonly recogida = input<string>('10:00');
  readonly devolucion = input<string>('10:00');

  protected readonly vehicle = signal<VehicleDetail | null>(null);
  protected readonly loadError = signal(false);
  protected readonly quote = signal<QuoteResponse | null>(null);
  protected readonly quoteError = signal<string | null>(null);
  protected readonly quoting = signal(false);
  private quoteSeq = 0;
  protected readonly delivery = signal(false);
  protected readonly address = signal('');
  protected readonly submitting = signal(false);
  protected readonly errors = signal<Record<string, string>>({});

  protected readonly vehicleLink = computed(() => `/vehiculos/${this.id()}`);
  protected readonly currentUrl = computed(() => this.router.url);

  protected readonly invalidDates = computed(() => {
    const date = /^\d{4}-\d{2}-\d{2}$/;
    const time = /^\d{2}:\d{2}$/;
    return (
      !date.test(this.desde() ?? '') ||
      !date.test(this.hasta() ?? '') ||
      !time.test(this.recogida() ?? '') ||
      !time.test(this.devolucion() ?? '') ||
      this.desde() < drToday() ||
      this.hasta() <= this.desde()
    );
  });

  protected readonly verificationState = computed(() => {
    const user = this.auth.user();
    if (!user) {
      return 'none';
    }

    if (user.renterVerificationStatus === 'Rejected') {
      return 'rejected';
    }

    return user.renterDocumentsSubmitted && user.renterVerificationStatus === 'Pending'
      ? 'pending'
      : 'none';
  });

  protected readonly canSubmit = computed(
    () =>
      !this.submitting() &&
      !this.quoting() &&
      !!this.quote()?.available &&
      !!this.auth.user()?.canRent &&
      (!this.delivery() || this.address().trim().length >= 5),
  );

  private readonly startIso = computed(() => drToUtcIso(this.desde(), this.recogida()));
  private readonly endIso = computed(() => drToUtcIso(this.hasta(), this.devolucion()));

  constructor() {
    effect(() => {
      const id = Number(this.id());
      untracked(() => {
        this.api
          .get<VehicleDetail>(`api/vehicles/${id}`)
          .then((v) => this.vehicle.set(v))
          .catch(() => this.loadError.set(true));
      });
    });

    effect(() => {
      const vehicle = this.vehicle();
      const delivery = this.delivery();
      if (!vehicle || this.invalidDates()) {
        return;
      }

      const start = this.startIso();
      const end = this.endIso();
      untracked(() => void this.requestQuote(vehicle.id, start, end, delivery));
    });

    // Al volver de la verificación, refresca el estado del usuario.
    void this.auth.reloadUser().catch(() => undefined);
  }

  protected async submit(): Promise<void> {
    const vehicle = this.vehicle();
    if (!vehicle || !this.canSubmit()) {
      return;
    }

    this.submitting.set(true);
    this.errors.set({});
    try {
      const reservation = await this.api.post<ReservationView>('api/reservations', {
        vehicleId: vehicle.id,
        startDate: this.startIso(),
        endDate: this.endIso(),
        delivery: this.delivery(),
        deliveryAddress: this.delivery() ? this.address().trim() : null,
      });
      this.toast.success(
        this.i18n.t(reservation.status === 'Confirmed' ? 'checkout.booked' : 'checkout.requested'),
      );
      await this.router.navigate(['/viajes', reservation.id], { replaceUrl: true });
    } catch (error) {
      this.errors.set(fieldErrors(error));
      this.toast.error(error);
      void this.requestQuote(vehicle.id, this.startIso(), this.endIso(), this.delivery());
    } finally {
      this.submitting.set(false);
    }
  }

  private async requestQuote(
    id: number,
    start: string,
    end: string,
    delivery: boolean,
  ): Promise<void> {
    // Solo cuenta la última cotización: al cambiar la entrega, la anterior se descarta.
    const seq = ++this.quoteSeq;
    this.quoting.set(true);
    this.quoteError.set(null);
    try {
      const quote = await this.api.get<QuoteResponse>(`api/vehicles/${id}/quote`, {
        start,
        end,
        delivery,
      });
      if (seq === this.quoteSeq) this.quote.set(quote);
    } catch (error) {
      if (seq !== this.quoteSeq) return;
      this.quote.set(null);
      this.quoteError.set(this.toast.messageOf(error));
    } finally {
      if (seq === this.quoteSeq) this.quoting.set(false);
    }
  }
}
