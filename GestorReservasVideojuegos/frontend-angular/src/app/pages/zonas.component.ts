import { Component } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { Zona } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-zonas',
  imports: [ReactiveFormsModule, ...UI],
  template: `
    <app-page-head titulo="Zonas" sub="Áreas físicas del centro y cuántas estaciones caben en cada una." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar zona' : 'Nueva zona' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Nombre" [requerido]="true" [error]="err('nombre')">
            <input formControlName="nombre" maxlength="80" placeholder="Sala principal" />
          </app-campo>
          <app-campo etiqueta="Capacidad (estaciones)" [requerido]="true" [error]="err('capacidad')">
            <input type="number" formControlName="capacidad" min="1" max="500" />
          </app-campo>
          <app-campo etiqueta="Descripción" [ancho]="true" [error]="err('descripcion')">
            <input formControlName="descripcion" maxlength="300" />
          </app-campo>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Crear zona" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Zonas" [total]="items().length" [(busqueda)]="busqueda" />
      <div class="tabla">
        <table>
          <thead><tr><th>Nombre</th><th>Descripción</th><th class="num">Capacidad</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (z of filtrados(); track z.id) {
              <tr>
                <td><strong>{{ z.nombre }}</strong></td>
                <td class="tenue">{{ z.descripcion || '—' }}</td>
                <td class="num">{{ z.capacidad }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(z)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(z, z.nombre)">Eliminar</button>
                </td>
              </tr>
            } @empty {
              <tr appVacio [columnas]="4" [cargando]="cargando()" [buscando]="!!busqueda()"></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class ZonasComponent extends CrudPage<Zona> {
  readonly endpoint = 'zonas';
  readonly nombre = 'zona';
  readonly form = this.fb.group({
    nombre: ['', [Validators.required, Validators.maxLength(80)]],
    descripcion: ['', [Validators.maxLength(300)]],
    capacidad: [10, [Validators.required, Validators.min(1), Validators.max(500)]],
  });
  protected vacio() { return { nombre: '', descripcion: '', capacidad: 10 }; }
}
