import { DatePipe } from '@angular/common';
import { Component, signal } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { edad } from '../core/format';
import { Cliente, Membresia } from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { UI } from '../shared/ui';

@Component({
  selector: 'app-clientes',
  imports: [ReactiveFormsModule, DatePipe, ...UI],
  template: `
    <app-page-head titulo="Clientes" sub="Personas que reservan tiempo. La edad decide qué juegos pueden usar." />

    <section class="card" id="formulario">
      <h2>{{ editId() ? 'Editar cliente' : 'Nuevo cliente' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="grid">
          <app-campo etiqueta="Nombres" [requerido]="true" [error]="err('nombres')">
            <input formControlName="nombres" maxlength="80" autocomplete="off" />
          </app-campo>
          <app-campo etiqueta="Apellidos" [requerido]="true" [error]="err('apellidos')">
            <input formControlName="apellidos" maxlength="80" autocomplete="off" />
          </app-campo>
          <app-campo etiqueta="Cédula" [requerido]="true" [error]="err('cedula') && 'Escribe los 11 dígitos, por ejemplo 001-0000000-1.'">
            <input formControlName="cedula" inputmode="numeric" placeholder="000-0000000-0" maxlength="13" />
          </app-campo>
          <app-campo etiqueta="Fecha de nacimiento" [requerido]="true" [error]="err('fechaNacimiento')">
            <input type="date" formControlName="fechaNacimiento" [max]="maxNacimiento" />
          </app-campo>
          <app-campo etiqueta="Teléfono" [error]="err('telefono')">
            <input type="tel" formControlName="telefono" placeholder="809-555-0000" maxlength="20" />
          </app-campo>
          <app-campo etiqueta="Correo" [error]="err('email')">
            <input type="email" formControlName="email" maxlength="120" />
          </app-campo>
          <app-campo etiqueta="Membresía">
            <select formControlName="membresiaId">
              <option [ngValue]="null">Sin membresía</option>
              @for (m of membresias(); track m.id) { <option [ngValue]="m.id">{{ m.nombre }} ({{ m.porcentajeDescuento }} %)</option> }
            </select>
          </app-campo>
          <label class="check"><input type="checkbox" formControlName="activo" /> Cliente activo (puede reservar)</label>
        </div>
        <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Registrar cliente" (cancelar)="resetForm()" />
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Clientes" [total]="items().length" [(busqueda)]="busqueda" placeholder="Nombre, cédula o teléfono…" />
      <div class="tabla">
        <table>
          <thead><tr><th>Cliente</th><th>Cédula</th><th class="num">Edad</th><th>Contacto</th><th>Membresía</th><th>Registro</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (c of filtrados(); track c.id) {
              <tr [class.apagado]="!c.activo">
                <td><strong>{{ c.nombres }} {{ c.apellidos }}</strong>@if (!c.activo) {<small class="linea">Inactivo</small>}</td>
                <td class="nowrap">{{ c.cedula }}</td>
                <td class="num">{{ edadDe(c) }}</td>
                <td>{{ c.telefono || '—' }}@if (c.email) {<small class="linea">{{ c.email }}</small>}</td>
                <td>{{ c.membresiaNombre ?? 'Sin membresía' }}@if (c.porcentajeDescuento) {<small class="linea">{{ c.porcentajeDescuento }} % de descuento</small>}</td>
                <td class="nowrap">{{ c.fechaCreacion | date: 'dd/MM/yyyy' }}</td>
                <td class="acc">
                  <button class="btn-sm" (click)="edit(c)">Editar</button>
                  <button class="btn-sm peligro" (click)="remove(c, c.nombres + ' ' + c.apellidos)">Eliminar</button>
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
export class ClientesComponent extends CrudPage<Cliente> {
  readonly endpoint = 'clientes';
  readonly nombre = 'cliente';
  override masculino = true;
  readonly membresias = signal<Membresia[]>([]);
  readonly maxNacimiento = new Date().toISOString().substring(0, 10);
  readonly edadDe = (c: Cliente) => edad(c.fechaNacimiento);

  readonly form = this.fb.group({
    nombres: ['', [Validators.required, Validators.maxLength(80)]],
    apellidos: ['', [Validators.required, Validators.maxLength(80)]],
    cedula: ['', [Validators.required, Validators.pattern(/^\d{3}-?\d{7}-?\d$/)]],
    fechaNacimiento: ['', [Validators.required]],
    telefono: ['', [Validators.maxLength(20)]],
    email: ['', [Validators.email, Validators.maxLength(120)]],
    membresiaId: [null as number | null],
    activo: [true],
  });
  protected vacio() {
    return { nombres: '', apellidos: '', cedula: '', fechaNacimiento: '', telefono: '', email: '', membresiaId: null, activo: true };
  }
  protected override aFormulario(c: Cliente) {
    return { ...c, fechaNacimiento: c.fechaNacimiento.substring(0, 10) };
  }
  protected override textoBusqueda(c: Cliente) {
    return `${c.nombres} ${c.apellidos} ${c.cedula} ${c.cedula.replace(/-/g, '')} ${c.telefono ?? ''} ${c.email ?? ''}`;
  }
  protected override cargarListas() {
    this.api.getAll<Membresia>('membresias').subscribe((d) => this.membresias.set(d));
  }
}
