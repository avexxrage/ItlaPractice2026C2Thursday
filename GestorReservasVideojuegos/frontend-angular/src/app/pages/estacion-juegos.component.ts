import { DatePipe } from '@angular/common';
import { Component, computed, signal } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { aLocal, hoyIso } from '../core/format';
import { Estacion, EstacionJuego, Juego } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-estacion-juegos',
  imports: [ReactiveFormsModule, DatePipe, ...UI],
  template: `
    <app-page-head titulo="Juegos instalados" sub="Qué juegos tiene cada estación. Solo se puede reservar un juego en una estación que lo tenga." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar instalación' : 'Instalar juego en estación' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Estación" [requerido]="true" [error]="err('estacionId')">
            <select formControlName="estacionId">
              <option [ngValue]="null" disabled>Elige una estación</option>
              @for (e of estaciones(); track e.id) { <option [ngValue]="e.id">{{ e.codigo }} · {{ e.tipoEstacionNombre }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Juego" [requerido]="true" [error]="err('juegoId')">
            <select formControlName="juegoId">
              <option [ngValue]="null" disabled>Elige un juego</option>
              @for (j of juegos(); track j.id) { <option [ngValue]="j.id">{{ j.titulo }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Fecha de instalación" [requerido]="true" [error]="err('fechaInstalacion')">
            <input type="date" formControlName="fechaInstalacion" />
          </app-campo>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Instalar" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Instalaciones" [total]="items().length" [(busqueda)]="busqueda" placeholder="Buscar estación o juego…">
        <select class="filtro" aria-label="Filtrar por estación" [value]="estacionFiltro()" (change)="estacionFiltro.set(+$any($event.target).value)">
          <option value="0">Todas las estaciones</option>
          @for (e of estaciones(); track e.id) { <option [value]="e.id">{{ e.codigo }}</option> }
        </select>
      </app-lista-head>
      <div class="tabla">
        <table>
          <thead><tr><th>Estación</th><th>Juego</th><th>Instalado</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (x of visibles(); track x.id) {
              <tr>
                <td><span class="codigo">{{ x.estacionCodigo }}</span> <span class="tenue">{{ x.estacionNombre }}</span></td>
                <td><strong>{{ x.juegoTitulo }}</strong></td>
                <td>{{ x.fechaInstalacion | date: 'dd/MM/yyyy' }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(x)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(x, x.juegoTitulo + ' en ' + x.estacionCodigo)">Desinstalar</button>
                </td>
              </tr>
            } @empty {
              <tr appVacio [columnas]="4" [cargando]="cargando()" [buscando]="!!busqueda() || !!estacionFiltro()"></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class EstacionJuegosComponent extends CrudPage<EstacionJuego> {
  readonly endpoint = 'estacionjuegos';
  readonly nombre = 'instalación';
  readonly estaciones = signal<Estacion[]>([]);
  readonly juegos = signal<Juego[]>([]);
  readonly estacionFiltro = signal(0);
  readonly visibles = computed(() => {
    const f = this.estacionFiltro();
    return f ? this.filtrados().filter((x) => x.estacionId === f) : this.filtrados();
  });

  readonly form = this.fb.group({
    estacionId: [null as number | null, [Validators.required]],
    juegoId: [null as number | null, [Validators.required]],
    fechaInstalacion: [hoyIso(), [Validators.required]],
  });
  protected vacio() { return { estacionId: null, juegoId: null, fechaInstalacion: hoyIso() }; }
  protected override aFormulario(x: EstacionJuego) {
    return { ...x, fechaInstalacion: aLocal(x.fechaInstalacion).substring(0, 10) };
  }
  protected override cargarListas() {
    this.api.getAll<Estacion>('estaciones').subscribe((d) => this.estaciones.set(d));
    this.api.getAll<Juego>('juegos').subscribe((d) => this.juegos.set(d));
  }
}
