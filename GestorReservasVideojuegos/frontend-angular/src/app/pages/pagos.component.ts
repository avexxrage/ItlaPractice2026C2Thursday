import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { aLocal } from '../core/format';
import { MetodoPago, MetodosPago, Pago, Reserva } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { EtiquetaPipe, MonedaPipe } from '../shared/pipes';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-pagos',
  imports: [ReactiveFormsModule, DatePipe, EtiquetaPipe, MonedaPipe, ...UI],
  template: `
    <app-page-head titulo="Pagos" sub="Cobros de las reservas. Se puede abonar una parte y saldar el resto después." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar pago' : 'Registrar pago' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Reserva" [requerido]="true" [ancho]="true" [error]="err('reservaId')">
            <select formControlName="reservaId">
              <option [ngValue]="null" disabled>Elige una reserva con saldo pendiente</option>
              @for (r of reservasCobrables(); track r.id) {
                <option [ngValue]="r.id">#{{ r.id }} · {{ r.clienteNombre }} · {{ r.estacionCodigo }} · {{ r.fechaInicio | date: 'dd/MM HH:mm' }} · debe {{ r.pendiente | rd }}</option>
              }
            </select>
          </app-campo>
          <app-campo etiqueta="Monto (RD$)" [requerido]="true" [error]="err('monto')"
                     [ayuda]="seleccionada() ? 'Pendiente: ' + (seleccionada()!.pendiente | rd) : ''">
            <input type="number" formControlName="monto" min="0.01" step="0.01" />
          </app-campo>
          <app-campo etiqueta="Método" [requerido]="true">
            <select formControlName="metodo">
              @for (m of metodos; track m.v) { <option [ngValue]="m.v">{{ m.t }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Referencia" [error]="err('referencia')" ayuda="Obligatoria para tarjeta o transferencia.">
            <input formControlName="referencia" maxlength="60" />
          </app-campo>
          <app-campo etiqueta="Fecha del pago" [requerido]="true" [error]="err('fechaPago')">
            <input type="datetime-local" formControlName="fechaPago" />
          </app-campo>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Registrar pago" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Pagos" [total]="items().length" [(busqueda)]="busqueda">
        <p class="total-lista">Total listado: <strong>{{ totalListado() | rd }}</strong></p>
      </app-lista-head>
      <div class="tabla">
        <table>
          <thead><tr><th>Fecha</th><th>Reserva</th><th>Cliente</th><th>Método</th><th>Referencia</th><th class="num">Monto</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (p of filtrados(); track p.id) {
              <tr>
                <td class="nowrap">{{ p.fechaPago | date: 'dd/MM/yy HH:mm' }}</td>
                <td>#{{ p.reservaId }} <span class="codigo">{{ p.estacionCodigo }}</span></td>
                <td>{{ p.clienteNombre }}</td>
                <td>{{ p.metodo | etq: metodos }}</td>
                <td class="tenue">{{ p.referencia || '—' }}</td>
                <td class="num"><strong>{{ p.monto | rd }}</strong></td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(p)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(p, '#' + p.id)">Eliminar</button>
                </td>
              </tr>
            } @empty {
              <tr appVacio [columnas]="7" [cargando]="cargando()" [buscando]="!!busqueda()"></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class PagosComponent extends CrudPage<Pago> {
  readonly endpoint = 'pagos';
  readonly nombre = 'pago';
  override masculino = true;
  readonly metodos = MetodosPago;
  readonly reservas = signal<Reserva[]>([]);
  private readonly route = inject(ActivatedRoute);
  private preseleccionada = false;

  readonly form = this.fb.group({
    reservaId: [null as number | null, [Validators.required]],
    monto: [null as number | null, [Validators.required, Validators.min(0.01)]],
    metodo: ['Efectivo' as MetodoPago, [Validators.required]],
    referencia: ['', [Validators.maxLength(60)]],
    fechaPago: [this.ahora(), [Validators.required]],
  });

  private readonly reservaId = signal<number | null>(null);
  readonly seleccionada = computed(() => this.reservas().find((r) => r.id === this.reservaId()) ?? null);

  /** Reservas con saldo pendiente (o la del pago que se está editando). */
  readonly reservasCobrables = computed(() => {
    const actual = this.reservaId();
    return this.reservas().filter((r) =>
      r.id === actual || (r.pendiente > 0 && r.estado !== 'Cancelada' && r.estado !== 'NoAsistio'));
  });

  readonly totalListado = computed(() => this.filtrados().reduce((s, p) => s + p.monto, 0));

  constructor() {
    super();
    this.form.controls.reservaId.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => {
      this.reservaId.set(id);
      const r = this.reservas().find((x) => x.id === id);
      if (r && !this.editId()) this.form.controls.monto.setValue(r.pendiente);
    });
  }

  private ahora() { return aLocal(new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString()); }

  protected vacio() { return { reservaId: null, monto: null, metodo: 'Efectivo', referencia: '', fechaPago: this.ahora() }; }
  protected override aFormulario(p: Pago) { return { ...p, fechaPago: aLocal(p.fechaPago) }; }
  protected override textoBusqueda(p: Pago) { return `#${p.reservaId} ${p.clienteNombre} ${p.estacionCodigo} ${p.referencia ?? ''} ${p.metodo}`; }
  protected override despuesDeGuardar() { this.cargarListas(); }

  protected override cargarListas() {
    this.api.getAll<Reserva>('reservas').subscribe((d) => {
      this.reservas.set(d);
      // Si se llegó desde "Cobrar" en Reservas, se preselecciona esa reserva.
      const pre = Number(this.route.snapshot.queryParamMap.get('reserva'));
      if (pre && !this.preseleccionada && d.some((r) => r.id === pre)) {
        this.preseleccionada = true;
        this.form.controls.reservaId.setValue(pre);
      }
    });
  }
}
