import { ChangeDetectionStrategy, Component, input, model, output } from '@angular/core';

/** Encabezado de página. */
@Component({
  selector: 'app-page-head',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="page-head">
      <div>
        <h1>{{ titulo() }}</h1>
        @if (sub()) { <p class="sub">{{ sub() }}</p> }
      </div>
      <ng-content />
    </header>
  `,
})
export class PageHeadComponent {
  titulo = input.required<string>();
  sub = input<string>('');
}

/** Campo de formulario: etiqueta + control + mensaje de error. */
@Component({
  selector: 'app-campo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'campo', '[class.ancho]': 'ancho()' },
  template: `
    <label>
      <span class="etq">{{ etiqueta() }}@if (requerido()) {<b aria-hidden="true"> *</b>}</span>
      <ng-content />
    </label>
    @if (ayuda() && !error()) { <small class="ayuda">{{ ayuda() }}</small> }
    @if (error()) { <small class="err" role="alert">{{ error() }}</small> }
  `,
})
export class CampoComponent {
  etiqueta = input.required<string>();
  requerido = input(false);
  error = input<string>('');
  ayuda = input<string>('');
  ancho = input(false);
}

/** Botones Guardar / Cancelar y error general del formulario. */
@Component({
  selector: 'app-form-acciones',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (error()) { <p class="alerta" role="alert">{{ error() }}</p> }
    <div class="acciones">
      <button type="submit" class="btn" [disabled]="guardando()">
        {{ guardando() ? 'Guardando…' : editando() ? 'Guardar cambios' : textoCrear() }}
      </button>
      @if (editando()) {
        <button type="button" class="btn-ghost" (click)="cancelar.emit()">Cancelar edición</button>
      }
    </div>
  `,
})
export class FormAccionesComponent {
  editando = input(false);
  guardando = input(false);
  error = input<string>('');
  textoCrear = input('Guardar');
  cancelar = output<void>();
}

/** Cabecera de la tabla: título, total y buscador. */
@Component({
  selector: 'app-lista-head',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="lista-head">
      <h2>{{ titulo() }} <span class="conteo">{{ total() }}</span></h2>
      <ng-content />
      <input class="buscar" type="search" [placeholder]="placeholder()" aria-label="Buscar en la lista"
             [value]="busqueda()" (input)="busqueda.set($any($event.target).value)" />
    </div>
  `,
})
export class ListaHeadComponent {
  titulo = input('Registros');
  total = input(0);
  placeholder = input('Buscar…');
  busqueda = model('');
}

/** Fila de "cargando" o "sin registros" dentro de una tabla. */
@Component({
  selector: 'tr[appVacio]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <td [attr.colspan]="columnas()" class="vacio">
      {{ cargando() ? 'Cargando…' : buscando() ? 'Nada coincide con la búsqueda.' : texto() }}
    </td>
  `,
})
export class TablaVaciaComponent {
  columnas = input(10);
  cargando = input(false);
  buscando = input(false);
  texto = input('Todavía no hay registros. Crea el primero con el formulario de arriba.');
}

export const UI = [PageHeadComponent, CampoComponent, FormAccionesComponent, ListaHeadComponent, TablaVaciaComponent];
