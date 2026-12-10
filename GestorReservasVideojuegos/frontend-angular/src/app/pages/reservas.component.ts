import { DatePipe } from '@angular/common';
import { Component, computed, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { debounceTime } from 'rxjs';
import { mensajeError } from '../core/api.service';
import { edad, hoyIso } from '../core/format';
import {
  Clasificaciones, ClasificacionEdad, Cliente, Cotizacion, Estacion, EstacionJuego, EstadoReserva,
  EstadosReserva, Juego, Reserva, TipoEstacion,
} from '../core/models';
import { CrudPage } from '../shared/crud-page';
import { EtiquetaPipe, MonedaPipe } from '../shared/pipes';
import { UI } from '../shared/ui';

const EDAD_MINIMA: Record<ClasificacionEdad, number> = { Todos: 0, Mayores10: 10, Adolescentes: 13, Maduro: 17 };
const DURACIONES = [0.5, 1, 1.5, 2, 2.5, 3, 4, 5, 6, 8];

/** Suma horas a "yyyy-MM-ddTHH:mm" y devuelve el mismo formato (hora local). */
function sumarHoras(fechaHora: string, horas: number): string {
  const d = new Date(fechaHora);
  d.setMinutes(d.getMinutes() + Math.round(horas * 60));
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`;
}

@Component({
  selector: 'app-reservas',
  imports: [ReactiveFormsModule, RouterLink, DatePipe, EtiquetaPipe, MonedaPipe, ...UI],
  template: `
    <app-page-head titulo="Reservas" sub="Elige cliente y horario: solo aparecen las estaciones libres y el precio se calcula al momento." />

    <section class="card reserva-form" id="formulario">
      <h2>{{ editId() ? 'Editar reserva #' + editId() : 'Nueva reserva' }}</h2>
      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        <div class="reserva-grid">
          <div class="pasos">
            <fieldset>
              <legend>Cliente y horario</legend>
              <div class="grid">
                <app-campo etiqueta="Cliente" [requerido]="true" [ancho]="true" [error]="err('clienteId')">
                  <select formControlName="clienteId">
                    <option [ngValue]="null" disabled>Elige un cliente</option>
                    @for (c of clientes(); track c.id) {
                      <option [ngValue]="c.id" [disabled]="!c.activo">{{ c.nombres }} {{ c.apellidos }} · {{ c.cedula }}{{ c.activo ? '' : ' (inactivo)' }}</option>
                    }
                  </select>
                </app-campo>
                <app-campo etiqueta="Fecha" [requerido]="true" [error]="err('fecha')">
                  <input type="date" formControlName="fecha" [min]="hoy" />
                </app-campo>
                <app-campo etiqueta="Hora de inicio" [requerido]="true" [error]="err('hora')">
                  <input type="time" formControlName="hora" step="900" />
                </app-campo>
                <app-campo etiqueta="Duración" [requerido]="true">
                  <select formControlName="duracion">
                    @for (d of duraciones(); track d) { <option [ngValue]="d">{{ textoDuracion(d) }}</option> }
                  </select>
                </app-campo>
              </div>
            </fieldset>

            <fieldset>
              <legend>Estación <span class="tenue">· {{ opcionesEstacion().length }} libres en ese horario</span></legend>
              <div class="tipos" role="group" aria-label="Filtrar estaciones por tipo">
                <button type="button" class="chip" [class.on]="!tipoFiltro()" (click)="tipoFiltro.set(0)">Todas</button>
                @for (t of tipos(); track t.id) {
                  <button type="button" class="chip" [class.on]="tipoFiltro() === t.id" (click)="tipoFiltro.set(t.id)">{{ t.nombre }}</button>
                }
              </div>
              @if (opcionesEstacion().length) {
                <div class="estaciones-elegir">
                  @for (e of opcionesEstacion(); track e.id) {
                    <label class="tile" [class.on]="form.value.estacionId === e.id">
                      <input type="radio" formControlName="estacionId" [value]="e.id" />
                      <span class="codigo">{{ e.codigo }}</span>
                      <span class="tile-nombre">{{ e.tipoEstacionNombre }}</span>
                      <small>{{ e.zonaNombre }}</small>
                    </label>
                  }
                </div>
              } @else {
                <p class="vacio">{{ buscandoEstaciones() ? 'Buscando estaciones libres…' : 'No hay estaciones libres en ese horario. Prueba otra hora o duración.' }}</p>
              }
              @if (err('estacionId')) { <small class="err" role="alert">Elige una estación.</small> }
            </fieldset>

            <fieldset>
              <legend>Juego y notas</legend>
              <div class="grid">
                <app-campo etiqueta="Juego (opcional)" [ayuda]="form.value.estacionId ? juegosEstacion().length + ' juegos instalados en esta estación' : 'Primero elige una estación'">
                  <select formControlName="juegoId">
                    <option [ngValue]="null">Sin juego específico</option>
                    @for (j of juegosEstacion(); track j.id) {
                      <option [ngValue]="j.id" [disabled]="!permitido(j)">{{ j.titulo }} · {{ j.clasificacion | etq: clasificaciones }}{{ permitido(j) ? '' : ' (no apto por edad)' }}</option>
                    }
                  </select>
                </app-campo>
                <app-campo etiqueta="Notas" [error]="err('notas')">
                  <input formControlName="notas" maxlength="300" placeholder="Cumpleaños, accesorios extra…" />
                </app-campo>
              </div>
            </fieldset>
          </div>

          <aside class="cotizacion" aria-live="polite">
            <h3>Resumen</h3>
            @if (cotizacion(); as c) {
              <dl>
                <div><dt>Tiempo</dt><dd>{{ textoDuracion(c.horas) }}</dd></div>
                <div><dt>Tarifa</dt><dd>{{ c.tarifaAplicada }}</dd></div>
                <div><dt>Precio por hora</dt><dd>{{ c.precioHora | rd }}</dd></div>
                <div><dt>Subtotal</dt><dd>{{ c.subtotal | rd }}</dd></div>
                @if (c.descuento) { <div class="desc"><dt>Membresía −{{ c.porcentajeDescuento }} %</dt><dd>−{{ c.descuento | rd }}</dd></div> }
              </dl>
              <p class="total"><span>Total</span><strong>{{ c.total | rd }}</strong></p>
              @if (!c.disponible && c.motivo) { <p class="alerta">{{ c.motivo }}</p> }
            } @else {
              <p class="tenue">Elige una estación para ver el precio.</p>
            }
            <app-form-acciones [editando]="!!editId()" [guardando]="guardando()" [error]="error()" textoCrear="Reservar" (cancelar)="resetForm()" />
          </aside>
        </div>
      </form>
    </section>

    <section class="card">
      <app-lista-head titulo="Agenda" [total]="visibles().length" [(busqueda)]="busqueda" placeholder="Cliente, estación, juego…">
        <div class="dia-nav">
          <button type="button" class="btn-sm" (click)="moverDia(-1)" [disabled]="!dia()" aria-label="Día anterior">‹</button>
          <input type="date" aria-label="Día de la agenda" [value]="dia()" (change)="cambiarDia($any($event.target).value)" />
          <button type="button" class="btn-sm" (click)="moverDia(1)" [disabled]="!dia()" aria-label="Día siguiente">›</button>
          <button type="button" class="chip" [class.on]="!dia()" (click)="cambiarDia('')">Todas las fechas</button>
        </div>
      </app-lista-head>
      <div class="chips" role="group" aria-label="Filtrar por estado">
        <button type="button" class="chip" [class.on]="!estadoFiltro()" (click)="estadoFiltro.set(null)">Todos los estados</button>
        @for (e of estados; track e.v) {
          <button type="button" class="chip" [class.on]="estadoFiltro() === e.v" (click)="estadoFiltro.set(e.v)">{{ e.t }}</button>
        }
      </div>
      <div class="tabla">
        <table>
          <thead><tr><th>Horario</th><th>Cliente</th><th>Estación</th><th>Juego</th><th>Estado</th><th class="num">Total</th><th class="acc"><span class="sr">Acciones</span></th></tr></thead>
          <tbody>
            @for (r of visibles(); track r.id) {
              <tr>
                <td class="nowrap">
                  <strong>{{ r.fechaInicio | date: 'HH:mm' }}–{{ r.fechaFin | date: 'HH:mm' }}</strong>
                  <small class="linea">{{ r.fechaInicio | date: 'EEE d MMM' }} · #{{ r.id }}</small>
                </td>
                <td>{{ r.clienteNombre }}@if (r.notas) {<small class="linea">{{ r.notas }}</small>}</td>
                <td><span class="codigo">{{ r.estacionCodigo }}</span></td>
                <td>{{ r.juegoTitulo ?? '—' }}</td>
                <td><span class="pill" [attr.data-estado]="r.estado">{{ r.estado | etq: estados }}</span></td>
                <td class="num nowrap">
                  {{ r.total | rd }}
                  @if (r.pendiente > 0 && r.estado !== 'Cancelada' && r.estado !== 'NoAsistio') {
                    <small class="linea debe">Debe {{ r.pendiente | rd }}</small>
                  } @else if (r.total > 0 && r.pendiente <= 0) { <small class="linea pagado">Pagado</small> }
                </td>
                <td class="acc">
                  @switch (r.estado) {
                    @case ('Pendiente') {
                      <button class="btn-sm ok" (click)="accion(r, 'confirmar')">Confirmar</button>
                      <button class="btn-sm ok" (click)="accion(r, 'iniciar')">Iniciar</button>
                    }
                    @case ('Confirmada') { <button class="btn-sm ok" (click)="accion(r, 'iniciar')">Iniciar</button> }
                    @case ('EnCurso') { <button class="btn-sm ok" (click)="accion(r, 'finalizar')">Finalizar</button> }
                  }
                  @if (r.pendiente > 0 && r.estado !== 'Cancelada' && r.estado !== 'NoAsistio') {
                    <a class="btn-sm" routerLink="/pagos" [queryParams]="{ reserva: r.id }">Cobrar</a>
                  }
                  @if (r.estado === 'Pendiente' || r.estado === 'Confirmada') {
                    <button class="btn-sm" (click)="edit(r)">Editar</button>
                    <details class="mas">
                      <summary class="btn-sm">Más</summary>
                      <div class="menu">
                        <button type="button" (click)="accion(r, 'no-asistio')">No asistió</button>
                        <button type="button" (click)="accion(r, 'cancelar')">Cancelar reserva</button>
                        <button type="button" class="peligro" (click)="remove(r, '#' + r.id)">Eliminar</button>
                      </div>
                    </details>
                  }
                </td>
              </tr>
            } @empty {
              <tr appVacio [columnas]="7" [cargando]="cargando()" [buscando]="!!busqueda() || !!estadoFiltro()"
                  [texto]="dia() ? 'No hay reservas para este día.' : 'Todavía no hay reservas.'"></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class ReservasComponent extends CrudPage<Reserva> {
  readonly endpoint = 'reservas';
  readonly nombre = 'reserva';
  readonly estados = EstadosReserva;
  readonly clasificaciones = Clasificaciones;
  readonly hoy = hoyIso();

  readonly clientes = signal<Cliente[]>([]);
  readonly tipos = signal<TipoEstacion[]>([]);
  readonly estaciones = signal<Estacion[]>([]);
  readonly instalaciones = signal<EstacionJuego[]>([]);
  readonly juegos = signal<Juego[]>([]);
  readonly disponibles = signal<Estacion[]>([]);
  readonly buscandoEstaciones = signal(false);
  readonly cotizacion = signal<Cotizacion | null>(null);
  readonly tipoFiltro = signal(0);
  readonly estadoFiltro = signal<EstadoReserva | null>(null);
  readonly dia = signal(hoyIso());
  /** Estación de la reserva que se edita (ocupa su propio horario, así que no sale en "disponibles"). */
  private readonly estacionEditada = signal<number | null>(null);
  private readonly valores = signal<Record<string, any>>({});

  readonly form = this.fb.group({
    clienteId: [null as number | null, [Validators.required]],
    fecha: [hoyIso(), [Validators.required]],
    hora: [this.proximaHora(), [Validators.required]],
    duracion: [2, [Validators.required]],
    estacionId: [null as number | null, [Validators.required]],
    juegoId: [null as number | null],
    notas: ['', [Validators.maxLength(300)]],
  });

  readonly duraciones = computed(() => {
    const actual = Number(this.valores()['duracion']);
    return DURACIONES.includes(actual) || !actual ? DURACIONES : [...DURACIONES, actual].sort((a, b) => a - b);
  });

  readonly opcionesEstacion = computed(() => {
    const lista = [...this.disponibles()];
    const editada = this.estacionEditada();
    if (editada && !lista.some((e) => e.id === editada)) {
      const e = this.estaciones().find((x) => x.id === editada);
      if (e) lista.unshift(e);
    }
    const t = this.tipoFiltro();
    return t ? lista.filter((e) => e.tipoEstacionId === t) : lista;
  });

  readonly juegosEstacion = computed(() => {
    const id = this.valores()['estacionId'];
    const ids = new Set(this.instalaciones().filter((x) => x.estacionId === id).map((x) => x.juegoId));
    return this.juegos().filter((j) => ids.has(j.id) && j.activo);
  });

  private readonly clienteElegido = computed(() => this.clientes().find((c) => c.id === this.valores()['clienteId']) ?? null);

  readonly visibles = computed(() => {
    const f = this.estadoFiltro();
    return f ? this.filtrados().filter((r) => r.estado === f) : this.filtrados();
  });

  constructor() {
    super();
    this.form.valueChanges.pipe(debounceTime(250), takeUntilDestroyed()).subscribe((v) => {
      this.valores.set(v);
      this.actualizarDisponibles();
      this.cotizar();
    });
  }

  // ------------------------------------------------------------ datos

  protected vacio() {
    return { clienteId: null, fecha: hoyIso(), hora: this.proximaHora(), duracion: 2, estacionId: null, juegoId: null, notas: '' };
  }

  protected override cargarListas() {
    this.api.getAll<Cliente>('clientes').subscribe((d) => this.clientes.set(d));
    this.api.getAll<TipoEstacion>('tiposestacion').subscribe((d) => this.tipos.set(d));
    this.api.getAll<Estacion>('estaciones').subscribe((d) => this.estaciones.set(d));
    this.api.getAll<EstacionJuego>('estacionjuegos').subscribe((d) => this.instalaciones.set(d));
    this.api.getAll<Juego>('juegos').subscribe((d) => this.juegos.set(d));
    this.valores.set(this.form.getRawValue());
    this.actualizarDisponibles();
  }

  override load(): void {
    this.cargando.set(true);
    const dia = this.dia();
    const req = dia ? this.api.getAll<Reserva>('reservas/agenda', { fecha: dia }) : this.api.getAll<Reserva>('reservas');
    req.subscribe({
      next: (d) => { this.items.set(d); this.cargando.set(false); },
      error: (e) => { this.cargando.set(false); this.toast.error(mensajeError(e, 'cargar las reservas')); },
    });
  }

  protected override despuesDeGuardar() { this.actualizarDisponibles(); }

  protected override textoBusqueda(r: Reserva) {
    return `#${r.id} ${r.clienteNombre} ${r.estacionCodigo} ${r.estacionNombre} ${r.juegoTitulo ?? ''} ${r.notas ?? ''}`;
  }

  /** La API espera FechaInicio y FechaFin; el formulario trabaja con fecha + hora + duración. */
  protected override aCuerpo(v: Record<string, any>) {
    const inicio = `${v['fecha']}T${v['hora']}`;
    return {
      clienteId: v['clienteId'],
      estacionId: v['estacionId'],
      juegoId: v['juegoId'] ?? null,
      notas: v['notas'] || null,
      fechaInicio: inicio,
      fechaFin: sumarHoras(inicio, Number(v['duracion'])),
    };
  }

  protected override aFormulario(r: Reserva) {
    return {
      clienteId: r.clienteId,
      estacionId: r.estacionId,
      juegoId: r.juegoId,
      notas: r.notas ?? '',
      fecha: r.fechaInicio.substring(0, 10),
      hora: r.fechaInicio.substring(11, 16),
      duracion: Number(r.horasReservadas),
    };
  }

  override edit(r: Reserva): void {
    this.estacionEditada.set(r.estacionId);
    this.tipoFiltro.set(0);
    super.edit(r);
  }

  override resetForm(): void {
    this.estacionEditada.set(null);
    super.resetForm();
  }

  // ------------------------------------------------- disponibilidad y precio

  private rango(): { inicio: string; fin: string } | null {
    const v = this.form.getRawValue();
    if (!v.fecha || !v.hora || !v.duracion) return null;
    const inicio = `${v.fecha}T${v.hora}`;
    return { inicio, fin: sumarHoras(inicio, Number(v.duracion)) };
  }

  private actualizarDisponibles() {
    const r = this.rango();
    if (!r) { this.disponibles.set([]); return; }
    this.buscandoEstaciones.set(true);
    this.api.getAll<Estacion>('estaciones/disponibles', r).subscribe({
      next: (d) => {
        this.disponibles.set(d);
        this.buscandoEstaciones.set(false);
        // Si la estación elegida dejó de estar libre, se quita la selección.
        const elegida = this.form.value.estacionId;
        if (elegida && elegida !== this.estacionEditada() && !d.some((e) => e.id === elegida)) {
          this.form.controls.estacionId.setValue(null);
        }
      },
      error: () => { this.disponibles.set([]); this.buscandoEstaciones.set(false); },
    });
  }

  private cotizar() {
    const r = this.rango();
    const estacionId = this.form.value.estacionId;
    if (!r || !estacionId) { this.cotizacion.set(null); return; }
    this.api.get<Cotizacion>('reservas/cotizar', { estacionId, ...r, clienteId: this.form.value.clienteId }).subscribe({
      next: (c) => {
        // Al editar, la propia reserva "choca" consigo misma; ese aviso no aplica.
        if (this.editId() && estacionId === this.estacionEditada()) c = { ...c, disponible: true, motivo: undefined };
        this.cotizacion.set(c);
      },
      error: () => this.cotizacion.set(null),
    });
  }

  permitido(j: Juego): boolean {
    const c = this.clienteElegido();
    return !c || edad(c.fechaNacimiento) >= EDAD_MINIMA[j.clasificacion];
  }

  // ------------------------------------------------------------ agenda

  cambiarDia(d: string) { this.dia.set(d); this.load(); }

  moverDia(delta: number) {
    const d = new Date(`${this.dia()}T12:00`);
    d.setDate(d.getDate() + delta);
    this.cambiarDia(`${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`);
  }

  accion(r: Reserva, accion: 'confirmar' | 'iniciar' | 'finalizar' | 'cancelar' | 'no-asistio') {
    if (accion === 'cancelar' && !confirm(`¿Cancelar la reserva #${r.id} de ${r.clienteNombre}?`)) return;
    const textos = {
      confirmar: 'Reserva confirmada.',
      iniciar: `Sesión iniciada en ${r.estacionCodigo}.`,
      finalizar: `Sesión finalizada. ${r.estacionCodigo} queda libre.`,
      cancelar: 'Reserva cancelada.',
      'no-asistio': 'Marcada como "no asistió".',
    };
    this.api.action<Reserva>('reservas', r.id, accion).subscribe({
      next: () => { this.toast.ok(textos[accion]); this.load(); this.actualizarDisponibles(); },
      error: (e) => this.toast.error(mensajeError(e)),
    });
  }

  textoDuracion(h: number) {
    const horas = Math.floor(h);
    const min = Math.round((h - horas) * 60);
    return [horas ? `${horas} h` : '', min ? `${min} min` : ''].filter(Boolean).join(' ') || '0 min';
  }

  /** Próxima hora en punto (para proponer un inicio razonable). */
  private proximaHora() {
    const h = Math.min(new Date().getHours() + 1, 20);
    return `${String(h).padStart(2, '0')}:00`;
  }
}
