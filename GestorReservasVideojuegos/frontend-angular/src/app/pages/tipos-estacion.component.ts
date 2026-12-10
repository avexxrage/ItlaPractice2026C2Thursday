import { Component } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { TipoEstacion } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { MonedaPipe } from '../shared/pipes';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-tipos-estacion',
  imports: [ReactiveFormsModule, MonedaPipe, ...UI],
  template: `
    <app-page-head titulo="Tipos de estación" sub="PC, consolas, VR… y el precio por hora cuando no aplica una tarifa especial." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar tipo' : 'Nuevo tipo de estación' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Nombre" [requerido]="true" [error]="err('nombre')">
            <input formControlName="nombre" maxlength="80" placeholder="PlayStation 5" />
          </app-campo>
          <app-campo etiqueta="Precio base por hora (RD$)" [requerido]="true" [error]="err('precioBaseHora')">
            <input type="number" formControlName="precioBaseHora" min="0" step="5" />
          </app-campo>
          <app-campo etiqueta="Descripción" [ancho]="true" [error]="err('descripcion')">
            <input formControlName="descripcion" maxlength="300" placeholder="Equipo, pantalla, accesorios…" />
          </app-campo>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Crear tipo" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Tipos" [total]="items().length" [(busqueda)]="busqueda" />
      <div class="tabla">
        <table>
          <thead><tr><th>Nombre</th><th>Descripción</th><th class="num">Precio base / hora</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (t of filtrados(); track t.id) {
              <tr>
                <td><strong>{{ t.nombre }}</strong></td>
                <td class="tenue">{{ t.descripcion || '—' }}</td>
                <td class="num">{{ t.precioBaseHora | rd }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(t)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(t, t.nombre)">Eliminar</button>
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
export class TiposEstacionComponent extends CrudPage<TipoEstacion> {
  readonly endpoint = 'tiposestacion';
  readonly nombre = 'tipo de estación';
  override masculino = true;
  readonly form = this.fb.group({
    nombre: ['', [Validators.required, Validators.maxLength(80)]],
    descripcion: ['', [Validators.maxLength(300)]],
    precioBaseHora: [150, [Validators.required, Validators.min(0)]],
  });
  protected vacio() { return { nombre: '', descripcion: '', precioBaseHora: 150 }; }
}
