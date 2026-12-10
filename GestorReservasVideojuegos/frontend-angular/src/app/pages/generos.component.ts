import { Component } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { GeneroJuego } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-generos',
  imports: [ReactiveFormsModule, ...UI],
  template: `
    <app-page-head titulo="Géneros" sub="Categorías para organizar el catálogo de juegos." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar género' : 'Nuevo género' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Nombre" [requerido]="true" [error]="err('nombre')">
            <input formControlName="nombre" maxlength="60" placeholder="Carreras" />
          </app-campo>
          <app-campo etiqueta="Descripción" [ancho]="true" [error]="err('descripcion')">
            <input formControlName="descripcion" maxlength="300" />
          </app-campo>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Crear género" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Géneros" [total]="items().length" [(busqueda)]="busqueda" />
      <div class="tabla">
        <table>
          <thead><tr><th>Nombre</th><th>Descripción</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (g of filtrados(); track g.id) {
              <tr>
                <td><strong>{{ g.nombre }}</strong></td>
                <td class="tenue">{{ g.descripcion || '—' }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(g)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(g, g.nombre)">Eliminar</button>
                </td>
              </tr>
            } @empty {
              <tr appVacio [columnas]="3" [cargando]="cargando()" [buscando]="!!busqueda()"></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class GenerosComponent extends CrudPage<GeneroJuego> {
  readonly endpoint = 'generosjuego';
  readonly nombre = 'género';
  override masculino = true;
  readonly form = this.fb.group({
    nombre: ['', [Validators.required, Validators.maxLength(60)]],
    descripcion: ['', [Validators.maxLength(300)]],
  });
  protected vacio() { return { nombre: '', descripcion: '' }; }
}
