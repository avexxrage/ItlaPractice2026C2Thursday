import { Component, signal } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { aTimeSpan, hhmm } from '../core/format';
import { Dias, DiaSemana, Tarifa, TipoEstacion } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { EtiquetaPipe, HoraPipe, MonedaPipe } from '../shared/pipes';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-tarifas',
  imports: [ReactiveFormsModule, EtiquetaPipe, HoraPipe, MonedaPipe, ...UI],
  template: `
    <app-page-head titulo="Tarifas" sub="Precios especiales por franja horaria. Si ninguna aplica, se cobra el precio base del tipo de estación." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar tarifa' : 'Nueva tarifa' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Nombre" [requerido]="true" [error]="err('nombre')">
            <input formControlName="nombre" maxlength="80" placeholder="Hora feliz" />
          </app-campo>
          <app-campo etiqueta="Tipo de estación" [requerido]="true" [error]="err('tipoEstacionId')">
            <select formControlName="tipoEstacionId">
              <option [ngValue]="null" disabled>Elige un tipo</option>
              @for (t of tipos(); track t.id) { <option [ngValue]="t.id">{{ t.nombre }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Precio por hora (RD$)" [requerido]="true" [error]="err('precioHora')">
            <input type="number" formControlName="precioHora" min="0" step="5" />
          </app-campo>
          <app-campo etiqueta="Día" ayuda="Una tarifa de un día concreto tiene prioridad sobre una de todos los días.">
            <select formControlName="diaSemana">
              <option [ngValue]="null">Todos los días</option>
              @for (d of dias; track d.v) { <option [ngValue]="d.v">{{ d.t }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Desde" [requerido]="true" [error]="err('horaInicio')">
            <input type="time" formControlName="horaInicio" />
          </app-campo>
          <app-campo etiqueta="Hasta" [requerido]="true" [error]="err('horaFin')">
            <input type="time" formControlName="horaFin" />
          </app-campo>
          <label class="check"><input type="checkbox" formControlName="activa" /> Tarifa activa</label>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Crear tarifa" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Tarifas" [total]="items().length" [(busqueda)]="busqueda" />
      <div class="tabla">
        <table>
          <thead><tr><th>Nombre</th><th>Tipo</th><th>Día</th><th>Franja</th><th class="num">Precio / hora</th><th>Estado</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (t of filtrados(); track t.id) {
              <tr [class.apagado]="!t.activa">
                <td><strong>{{ t.nombre }}</strong></td>
                <td>{{ t.tipoEstacionNombre }}</td>
                <td>{{ t.diaSemana | etq: dias : 'Todos los días' }}</td>
                <td class="nowrap">{{ t.horaInicio | hora }} – {{ t.horaFin | hora }}</td>
                <td class="num">{{ t.precioHora | rd }}</td>
                <td>{{ t.activa ? 'Activa' : 'Inactiva' }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(t)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(t, t.nombre)">Eliminar</button>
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
export class TarifasComponent extends CrudPage<Tarifa> {
  readonly endpoint = 'tarifas';
  readonly nombre = 'tarifa';
  readonly dias = Dias;
  readonly tipos = signal<TipoEstacion[]>([]);

  readonly form = this.fb.group({
    nombre: ['', [Validators.required, Validators.maxLength(80)]],
    tipoEstacionId: [null as number | null, [Validators.required]],
    precioHora: [100, [Validators.required, Validators.min(0)]],
    diaSemana: [null as DiaSemana | null],
    horaInicio: ['10:00', [Validators.required]],
    horaFin: ['14:00', [Validators.required]],
    activa: [true],
  });
  protected vacio() {
    return { nombre: '', tipoEstacionId: null, precioHora: 100, diaSemana: null, horaInicio: '10:00', horaFin: '14:00', activa: true };
  }
  protected override aFormulario(t: Tarifa) {
    return { ...t, horaInicio: hhmm(t.horaInicio), horaFin: hhmm(t.horaFin) };
  }
  protected override aCuerpo(v: Record<string, unknown>) {
    return { ...v, horaInicio: aTimeSpan(String(v['horaInicio'])), horaFin: aTimeSpan(String(v['horaFin'])) };
  }
  protected override cargarListas() {
    this.api.getAll<TipoEstacion>('tiposestacion').subscribe((d) => this.tipos.set(d));
  }
}
