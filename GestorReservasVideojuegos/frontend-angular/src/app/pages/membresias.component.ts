import { Component } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { Membresia } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-membresias',
  imports: [ReactiveFormsModule, ...UI],
  template: `
    <app-page-head titulo="Membresías" sub="Niveles de cliente. El descuento se aplica solo al calcular cada reserva." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar membresía' : 'Nueva membresía' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Nombre" [requerido]="true" [error]="err('nombre')">
            <input formControlName="nombre" maxlength="60" placeholder="Oro" />
          </app-campo>
          <app-campo etiqueta="Descuento (%)" [requerido]="true" [error]="err('porcentajeDescuento')">
            <input type="number" formControlName="porcentajeDescuento" min="0" max="100" step="1" />
          </app-campo>
          <app-campo etiqueta="Descripción" [ancho]="true" [error]="err('descripcion')">
            <input formControlName="descripcion" maxlength="300" placeholder="Quién califica para esta membresía" />
          </app-campo>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Crear membresía" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Membresías" [total]="items().length" [(busqueda)]="busqueda" />
      <div class="tabla">
        <table>
          <thead><tr><th>Nombre</th><th>Descripción</th><th class="num">Descuento</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (m of filtrados(); track m.id) {
              <tr>
                <td><strong>{{ m.nombre }}</strong></td>
                <td class="tenue">{{ m.descripcion || '—' }}</td>
                <td class="num">{{ m.porcentajeDescuento }} %</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(m)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(m, m.nombre)">Eliminar</button>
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
export class MembresiasComponent extends CrudPage<Membresia> {
  readonly endpoint = 'membresias';
  readonly nombre = 'membresía';
  readonly form = this.fb.group({
    nombre: ['', [Validators.required, Validators.maxLength(60)]],
    descripcion: ['', [Validators.maxLength(300)]],
    porcentajeDescuento: [0, [Validators.required, Validators.min(0), Validators.max(100)]],
  });
  protected vacio() { return { nombre: '', descripcion: '', porcentajeDescuento: 0 }; }
}
