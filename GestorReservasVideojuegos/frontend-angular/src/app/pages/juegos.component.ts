import { Component, signal } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { ClasificacionEdad, Clasificaciones, GeneroJuego, Juego } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { EtiquetaPipe } from '../shared/pipes';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-juegos',
  imports: [ReactiveFormsModule, EtiquetaPipe, ...UI],
  template: `
    <app-page-head titulo="Juegos" sub="Catálogo de títulos. La clasificación define la edad mínima para reservarlo." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar juego' : 'Nuevo juego' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Título" [requerido]="true" [error]="err('titulo')">
            <input formControlName="titulo" maxlength="120" />
          </app-campo>
          <app-campo etiqueta="Género" [requerido]="true" [error]="err('generoJuegoId')">
            <select formControlName="generoJuegoId">
              <option [ngValue]="null" disabled>Elige un género</option>
              @for (g of generos(); track g.id) { <option [ngValue]="g.id">{{ g.nombre }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Clasificación" [requerido]="true">
            <select formControlName="clasificacion">
              @for (c of clasificaciones; track c.v) { <option [ngValue]="c.v">{{ c.t }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Desarrolladora" [error]="err('desarrolladora')">
            <input formControlName="desarrolladora" maxlength="100" />
          </app-campo>
          <app-campo etiqueta="Año de lanzamiento" [requerido]="true" [error]="err('anioLanzamiento')">
            <input type="number" formControlName="anioLanzamiento" min="1970" max="2100" />
          </app-campo>
          <app-campo etiqueta="Jugadores máximos" [requerido]="true" [error]="err('jugadoresMaximos')">
            <input type="number" formControlName="jugadoresMaximos" min="1" max="64" />
          </app-campo>
          <label class="check"><input type="checkbox" formControlName="activo" /> Disponible para reservar</label>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Agregar juego" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Juegos" [total]="items().length" [(busqueda)]="busqueda" placeholder="Buscar título, género…" />
      <div class="tabla">
        <table>
          <thead><tr><th>Título</th><th>Género</th><th>Clasificación</th><th class="num">Año</th><th class="num">Jugadores</th><th>Estado</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (j of filtrados(); track j.id) {
              <tr [class.apagado]="!j.activo">
                <td><strong>{{ j.titulo }}</strong>@if (j.desarrolladora) {<small class="linea">{{ j.desarrolladora }}</small>}</td>
                <td>{{ j.generoJuegoNombre }}</td>
                <td><span class="esrb" [attr.data-c]="j.clasificacion">{{ j.clasificacion | etq: clasificaciones }}</span></td>
                <td class="num">{{ j.anioLanzamiento }}</td>
                <td class="num">{{ j.jugadoresMaximos }}</td>
                <td>{{ j.activo ? 'Activo' : 'Retirado' }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(j)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(j, j.titulo)">Eliminar</button>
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
export class JuegosComponent extends CrudPage<Juego> {
  readonly endpoint = 'juegos';
  readonly nombre = 'juego';
  override masculino = true;
  readonly clasificaciones = Clasificaciones;
  readonly generos = signal<GeneroJuego[]>([]);

  readonly form = this.fb.group({
    titulo: ['', [Validators.required, Validators.maxLength(120)]],
    generoJuegoId: [null as number | null, [Validators.required]],
    clasificacion: ['Todos' as ClasificacionEdad, [Validators.required]],
    desarrolladora: ['', [Validators.maxLength(100)]],
    anioLanzamiento: [new Date().getFullYear(), [Validators.required, Validators.min(1970), Validators.max(2100)]],
    jugadoresMaximos: [1, [Validators.required, Validators.min(1), Validators.max(64)]],
    activo: [true],
  });
  protected vacio() {
    return { titulo: '', generoJuegoId: null, clasificacion: 'Todos', desarrolladora: '', anioLanzamiento: new Date().getFullYear(), jugadoresMaximos: 1, activo: true };
  }
  protected override textoBusqueda(j: Juego) {
    return `${j.titulo} ${j.generoJuegoNombre} ${j.desarrolladora ?? ''}`;
  }
  protected override cargarListas() {
    this.api.getAll<GeneroJuego>('generosjuego').subscribe((d) => this.generos.set(d));
  }
}
