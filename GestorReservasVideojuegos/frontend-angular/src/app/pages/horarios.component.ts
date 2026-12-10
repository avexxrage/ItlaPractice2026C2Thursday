import { Component, computed } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { aTimeSpan, hhmm } from '../core/format';
import { Dias, DiaSemana, Horario } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { EtiquetaPipe, HoraPipe } from '../shared/pipes';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-horarios',
  imports: [ReactiveFormsModule, EtiquetaPipe, HoraPipe, ...UI],
  template: `
    <app-page-head titulo="Horarios" sub="Cuándo abre el centro. Ninguna reserva puede quedar fuera de este horario." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar horario' : 'Nuevo horario' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Día" [requerido]="true">
            <select formControlName="diaSemana">
              @for (d of dias; track d.v) { <option [ngValue]="d.v">{{ d.t }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Abre" [requerido]="true" [error]="err('horaApertura')">
            <input type="time" formControlName="horaApertura" />
          </app-campo>
          <app-campo etiqueta="Cierra" [requerido]="true" [error]="err('horaCierre')">
            <input type="time" formControlName="horaCierre" />
          </app-campo>
          <label class="check"><input type="checkbox" formControlName="cerrado" /> Cerrado ese día</label>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Agregar horario" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Semana" [total]="items().length" [(busqueda)]="busqueda" />
      <div class="semana">
        @for (h of ordenados(); track h.id) {
          <article class="dia" [class.cerrado]="h.cerrado">
            <h3>{{ h.diaSemana | etq: dias }}</h3>
            <p class="horas">{{ h.cerrado ? 'Cerrado' : (h.horaApertura | hora) + ' – ' + (h.horaCierre | hora) }}</p>
            <div class="acc">
              <button class="btn-sm" (click)="edit(h)">Editar</button>
              <button class="btn-sm peligro" (click)="remove(h, diaTexto(h))">Eliminar</button>
            </div>
          </article>
        } @empty {
          <p class="vacio">{{ cargando() ? 'Cargando…' : 'No hay horarios. Sin horario, no se puede reservar ese día.' }}</p>
        }
      </div>
    </section>
  `,
})
export class HorariosComponent extends CrudPage<Horario> {
  readonly endpoint = 'horarios';
  readonly nombre = 'horario';
  override masculino = true;
  readonly dias = Dias;

  readonly form = this.fb.group({
    diaSemana: ['Monday' as DiaSemana, [Validators.required]],
    horaApertura: ['10:00', [Validators.required]],
    horaCierre: ['22:00', [Validators.required]],
    cerrado: [false],
  });
  protected vacio() { return { diaSemana: 'Monday', horaApertura: '10:00', horaCierre: '22:00', cerrado: false }; }
  protected override aFormulario(h: Horario) {
    return { ...h, horaApertura: hhmm(h.horaApertura), horaCierre: hhmm(h.horaCierre) };
  }
  protected override aCuerpo(v: Record<string, unknown>) {
    return { ...v, horaApertura: aTimeSpan(String(v['horaApertura'])), horaCierre: aTimeSpan(String(v['horaCierre'])) };
  }
  /** Orden lunes → domingo (la API ordena domingo primero). */
  readonly ordenados = computed(() =>
    [...this.filtrados()].sort((a, b) => Dias.findIndex((d) => d.v === a.diaSemana) - Dias.findIndex((d) => d.v === b.diaSemana)));

  diaTexto(h: Horario) { return Dias.find((d) => d.v === h.diaSemana)?.t ?? ''; }
  protected override textoBusqueda(h: Horario) { return this.diaTexto(h); }
}
