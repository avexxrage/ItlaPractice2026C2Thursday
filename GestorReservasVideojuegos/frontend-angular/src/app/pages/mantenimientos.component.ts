import { DatePipe } from '@angular/common';
import { Component, signal } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { aLocal } from '../core/format';
import { Estacion, Mantenimiento } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-mantenimientos',
  imports: [ReactiveFormsModule, DatePipe, ...UI],
  template: `
    <app-page-head titulo="Mantenimiento" sub="Periodos en que una estación no se puede reservar. Mientras esté abierto, la estación aparece en mantenimiento." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar mantenimiento' : 'Programar mantenimiento' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Estación" [requerido]="true" [error]="err('estacionId')">
            <select formControlName="estacionId">
              <option [ngValue]="null" disabled>Elige una estación</option>
              @for (e of estaciones(); track e.id) { <option [ngValue]="e.id">{{ e.codigo }} · {{ e.nombre }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Desde" [requerido]="true" [error]="err('fechaInicio')">
            <input type="datetime-local" formControlName="fechaInicio" />
          </app-campo>
          <app-campo etiqueta="Hasta" [requerido]="true" [error]="err('fechaFin')">
            <input type="datetime-local" formControlName="fechaFin" />
          </app-campo>
          <app-campo etiqueta="Motivo" [requerido]="true" [ancho]="true" [error]="err('motivo')">
            <input formControlName="motivo" maxlength="200" placeholder="Cambio de control, limpieza, actualización…" />
          </app-campo>
          <label class="check"><input type="checkbox" formControlName="completado" /> Trabajo completado</label>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Programar" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Mantenimientos" [total]="items().length" [(busqueda)]="busqueda" />
      <div class="tabla">
        <table>
          <thead><tr><th>Estación</th><th>Motivo</th><th>Desde</th><th>Hasta</th><th>Estado</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (m of filtrados(); track m.id) {
              <tr [class.apagado]="m.completado">
                <td><span class="codigo">{{ m.estacionCodigo }}</span></td>
                <td>{{ m.motivo }}</td>
                <td class="nowrap">{{ m.fechaInicio | date: 'dd/MM/yy HH:mm' }}</td>
                <td class="nowrap">{{ m.fechaFin | date: 'dd/MM/yy HH:mm' }}</td>
                <td>
                  @if (m.completado) { Completado }
                  @else if (enCurso(m)) { <span class="pill" data-estado="Mantenimiento">En curso</span> }
                  @else { Programado }
                </td>
                <td class="acc">
                  @if (!m.completado) { <button class="btn-sm ok" (click)="completar(m)">Marcar completado</button> }
                  <button class="btn-sm" (click)="edit(m)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(m, m.motivo)">Eliminar</button>
                </td>
              </tr>
            } @empty {
              <tr appVacio [columnas]="6" [cargando]="cargando()" [buscando]="!!busqueda()"></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class MantenimientosComponent extends CrudPage<Mantenimiento> {
  readonly endpoint = 'mantenimientos';
  readonly nombre = 'mantenimiento';
  override masculino = true;
  readonly estaciones = signal<Estacion[]>([]);

  readonly form = this.fb.group({
    estacionId: [null as number | null, [Validators.required]],
    fechaInicio: ['', [Validators.required]],
    fechaFin: ['', [Validators.required]],
    motivo: ['', [Validators.required, Validators.maxLength(200)]],
    completado: [false],
  });
  protected vacio() { return { estacionId: null, fechaInicio: '', fechaFin: '', motivo: '', completado: false }; }
  protected override aFormulario(m: Mantenimiento) {
    return { ...m, fechaInicio: aLocal(m.fechaInicio), fechaFin: aLocal(m.fechaFin) };
  }
  protected override cargarListas() {
    this.api.getAll<Estacion>('estaciones').subscribe((d) => this.estaciones.set(d));
  }

  enCurso(m: Mantenimiento) {
    const ahora = Date.now();
    return new Date(m.fechaInicio).getTime() <= ahora && ahora < new Date(m.fechaFin).getTime();
  }

  completar(m: Mantenimiento) {
    const { id, estacionCodigo, estacionNombre, fechaCreacion, ...resto } = m;
    this.api.update<Mantenimiento>(this.endpoint, id, { ...resto, completado: true }).subscribe({
      next: () => { this.toast.ok(`Mantenimiento de ${estacionCodigo} completado.`); this.load(); },
      error: () => this.toast.error('No se pudo marcar como completado.'),
    });
  }
}
