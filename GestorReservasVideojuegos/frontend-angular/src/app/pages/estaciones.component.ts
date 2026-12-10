import { Component, computed, signal } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { Estacion, EstadoEstacion, EstadosEstacion, TipoEstacion, Zona } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { EtiquetaPipe, MonedaPipe } from '../shared/pipes';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-estaciones',
  imports: [ReactiveFormsModule, EtiquetaPipe, MonedaPipe, ...UI],
  template: `
    <app-page-head titulo="Estaciones" sub="Cada puesto que se puede reservar por tiempo." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar estación' : 'Nueva estación' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Código" [requerido]="true" [error]="err('codigo')" ayuda="Único, por ejemplo PC-06">
            <input formControlName="codigo" maxlength="20" placeholder="PC-06" autocapitalize="characters" />
          </app-campo>
          <app-campo etiqueta="Nombre" [requerido]="true" [error]="err('nombre')">
            <input formControlName="nombre" maxlength="100" placeholder="PC 6" />
          </app-campo>
          <app-campo etiqueta="Tipo" [requerido]="true" [error]="err('tipoEstacionId')">
            <select formControlName="tipoEstacionId">
              <option [ngValue]="null" disabled>Elige un tipo</option>
              @for (t of tipos(); track t.id) { <option [ngValue]="t.id">{{ t.nombre }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Zona" [requerido]="true" [error]="err('zonaId')">
            <select formControlName="zonaId">
              <option [ngValue]="null" disabled>Elige una zona</option>
              @for (z of zonas(); track z.id) { <option [ngValue]="z.id">{{ z.nombre }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Estado" [requerido]="true" ayuda="“Ocupada” la pone el sistema al iniciar una sesión.">
            <select formControlName="estado">
              @for (e of estados; track e.v) { <option [ngValue]="e.v">{{ e.t }}</option> }
            </select>
          </app-campo>
          <app-campo etiqueta="Especificaciones" [ancho]="true" [error]="err('especificaciones')">
            <input formControlName="especificaciones" maxlength="400" placeholder="Procesador, gráfica, pantalla…" />
          </app-campo>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Crear estación" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Estaciones" [total]="items().length" [(busqueda)]="busqueda">
        <div class="chips" role="group" aria-label="Filtrar por estado">
          <button type="button" class="chip" [class.on]="!estadoFiltro()" (click)="estadoFiltro.set(null)">Todas</button>
          @for (e of estados; track e.v) {
            <button type="button" class="chip" [class.on]="estadoFiltro() === e.v" (click)="estadoFiltro.set(e.v)">{{ e.t }}</button>
          }
        </div>
      </app-lista-head>
      <div class="tabla">
        <table>
          <thead><tr><th>Código</th><th>Nombre</th><th>Tipo</th><th>Zona</th><th>Estado</th><th class="num">Juegos</th><th class="num">Base / hora</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (e of visibles(); track e.id) {
              <tr>
                <td><span class="codigo">{{ e.codigo }}</span></td>
                <td>{{ e.nombre }}@if (e.especificaciones) {<small class="linea">{{ e.especificaciones }}</small>}</td>
                <td>{{ e.tipoEstacionNombre }}</td>
                <td>{{ e.zonaNombre }}</td>
                <td><span class="pill" [attr.data-estado]="e.estado">{{ e.estado | etq: estados }}</span></td>
                <td class="num">{{ e.cantidadJuegos }}</td>
                <td class="num">{{ e.precioBaseHora | rd }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(e)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(e, e.codigo)">Eliminar</button>
                </td>
              </tr>
            } @empty {
              <tr appVacio [columnas]="8" [cargando]="cargando()" [buscando]="!!busqueda() || !!estadoFiltro()"></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class EstacionesComponent extends CrudPage<Estacion> {
  readonly endpoint = 'estaciones';
  readonly nombre = 'estación';
  readonly estados = EstadosEstacion;
  readonly tipos = signal<TipoEstacion[]>([]);
  readonly zonas = signal<Zona[]>([]);
  readonly estadoFiltro = signal<EstadoEstacion | null>(null);
  readonly visibles = computed(() => {
    const f = this.estadoFiltro();
    return f ? this.filtrados().filter((e) => e.estado === f) : this.filtrados();
  });

  readonly form = this.fb.group({
    codigo: ['', [Validators.required, Validators.maxLength(20)]],
    nombre: ['', [Validators.required, Validators.maxLength(100)]],
    especificaciones: ['', [Validators.maxLength(400)]],
    estado: ['Disponible' as EstadoEstacion, [Validators.required]],
    tipoEstacionId: [null as number | null, [Validators.required]],
    zonaId: [null as number | null, [Validators.required]],
  });
  protected vacio() {
    return { codigo: '', nombre: '', especificaciones: '', estado: 'Disponible', tipoEstacionId: null, zonaId: null };
  }

  protected override cargarListas() {
    this.api.getAll<TipoEstacion>('tiposestacion').subscribe((d) => this.tipos.set(d));
    this.api.getAll<Zona>('zonas').subscribe((d) => this.zonas.set(d));
  }
}
