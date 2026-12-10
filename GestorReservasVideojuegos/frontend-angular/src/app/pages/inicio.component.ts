import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApiService, mensajeError } from '../core/api.service';
import { hoyIso } from '../core/format';
import { Conteo, Dashboard, Estacion, EstadosEstacion, EstadosReserva, Reserva, Zona } from '../core/models';
import { EtiquetaPipe, MonedaPipe } from '../shared/pipes';

interface Puesto { estacion: Estacion; actual?: Reserva; proxima?: Reserva; }

@Component({
  selector: 'app-inicio',
  imports: [RouterLink, DatePipe, EtiquetaPipe, MonedaPipe],
  template: `
    <header class="page-head">
      <div>
        <h1>Sala de juego</h1>
        <p class="sub">{{ ahora() | date: "EEEE d 'de' MMMM, HH:mm" }}</p>
      </div>
      <a class="btn" routerLink="/reservas">Nueva reserva</a>
    </header>

    @if (error()) { <p class="alerta" role="alert">{{ error() }}</p> }

    @if (resumen(); as d) {
      <section class="franja" aria-label="Resumen de hoy">
        <div><span class="punto" data-estado="Disponible"></span><strong>{{ d.estacionesDisponibles }}</strong> libres</div>
        <div><span class="punto" data-estado="Ocupada"></span><strong>{{ d.estacionesOcupadas }}</strong> en uso</div>
        <div><span class="punto" data-estado="Mantenimiento"></span><strong>{{ d.estacionesMantenimiento }}</strong> sin servicio</div>
        <div class="sep"><strong>{{ d.reservasHoy }}</strong> reservas hoy</div>
        <div><strong>{{ d.ingresosHoy | rd }}</strong> cobrado hoy</div>
        <div><strong>{{ d.ingresosMes | rd }}</strong> en el mes</div>
      </section>
    }

    <section class="card plano">
      <div class="lista-head">
        <h2>Plano del centro</h2>
        <p class="leyenda">
          @for (e of estadosEstacion; track e.v) { <span><span class="punto" [attr.data-estado]="e.v"></span>{{ e.t }}</span> }
        </p>
      </div>
      @if (cargando()) { <p class="vacio">Cargando estaciones…</p> }
      <div class="zonas">
        @for (z of plano(); track z.zona.id) {
          <div class="zona">
            <h3>{{ z.zona.nombre }} <span class="tenue">{{ z.puestos.length }}/{{ z.zona.capacidad }}</span></h3>
            <div class="puestos">
              @for (p of z.puestos; track p.estacion.id) {
                <a class="puesto" [attr.data-estado]="p.estacion.estado" routerLink="/reservas"
                   [attr.aria-label]="p.estacion.codigo + ', ' + (p.estacion.estado | etq: estadosEstacion)">
                  <span class="codigo">{{ p.estacion.codigo }}</span>
                  <span class="tipo">{{ p.estacion.tipoEstacionNombre }}</span>
                  @if (p.actual) {
                    <span class="nota">{{ primerNombre(p.actual.clienteNombre) }} hasta {{ p.actual.fechaFin | date: 'HH:mm' }}</span>
                  } @else if (p.proxima) {
                    <span class="nota">Reservada {{ p.proxima.fechaInicio | date: 'HH:mm' }}</span>
                  } @else {
                    <span class="nota">{{ p.estacion.estado | etq: estadosEstacion }}</span>
                  }
                </a>
              }
            </div>
          </div>
        }
      </div>
    </section>

    <div class="dos-col">
      <section class="card">
        <div class="lista-head"><h2>Próximas reservas</h2><a class="enlace" routerLink="/reservas">Ver agenda</a></div>
        @if (resumen()?.proximasReservas?.length) {
          <ol class="proximas">
            @for (r of resumen()!.proximasReservas; track r.id) {
              <li>
                <time>{{ r.fechaInicio | date: 'HH:mm' }}</time>
                <div>
                  <strong>{{ r.clienteNombre }}</strong>
                  <small>{{ r.estacionCodigo }} · {{ r.juegoTitulo ?? 'Sin juego' }} · {{ r.fechaInicio | date: 'EEE d' }}</small>
                </div>
                <span class="pill" [attr.data-estado]="r.estado">{{ r.estado | etq: estadosReserva }}</span>
              </li>
            }
          </ol>
        } @else { <p class="vacio">No hay reservas pendientes.</p> }
      </section>

      <section class="card">
        <h2>Lo más jugado</h2>
        <ul class="barras">
          @for (j of resumen()?.juegosPopulares ?? []; track j.nombre) {
            <li><span>{{ j.nombre }}</span><span class="barra" [style.--p]="pct(j, resumen()!.juegosPopulares)"></span><b>{{ j.cantidad }}</b></li>
          } @empty { <li class="tenue">Aún no hay datos.</li> }
        </ul>
        <h2 class="mt">Reservas por tipo</h2>
        <ul class="barras">
          @for (t of resumen()?.usoPorTipo ?? []; track t.nombre) {
            <li><span>{{ t.nombre }}</span><span class="barra" [style.--p]="pct(t, resumen()!.usoPorTipo)"></span><b>{{ t.cantidad }}</b></li>
          } @empty { <li class="tenue">Aún no hay datos.</li> }
        </ul>
      </section>
    </div>
  `,
})
export class InicioComponent implements OnInit, OnDestroy {
  private api = inject(ApiService);
  readonly estadosEstacion = EstadosEstacion;
  readonly estadosReserva = EstadosReserva;

  readonly resumen = signal<Dashboard | null>(null);
  readonly estaciones = signal<Estacion[]>([]);
  readonly zonas = signal<Zona[]>([]);
  readonly hoy = signal<Reserva[]>([]);
  readonly cargando = signal(true);
  readonly error = signal('');
  readonly ahora = signal(new Date());
  private timer?: ReturnType<typeof setInterval>;

  /** Estaciones agrupadas por zona, con la reserva en curso o la próxima de hoy. */
  readonly plano = computed(() => {
    const ahora = this.ahora().getTime();
    const activas = this.hoy().filter((r) => ['Pendiente', 'Confirmada', 'EnCurso'].includes(r.estado));
    return this.zonas().map((zona) => ({
      zona,
      puestos: this.estaciones().filter((e) => e.zonaId === zona.id).map<Puesto>((estacion) => {
        const suyas = activas.filter((r) => r.estacionId === estacion.id);
        return {
          estacion,
          actual: suyas.find((r) => r.estado === 'EnCurso'),
          proxima: suyas.filter((r) => new Date(r.fechaFin).getTime() > ahora)
            .sort((a, b) => a.fechaInicio.localeCompare(b.fechaInicio))[0],
        };
      }),
    })).filter((z) => z.puestos.length);
  });

  ngOnInit() {
    this.cargar();
    // Refresca cada minuto para que el plano refleje el estado real.
    this.timer = setInterval(() => { this.ahora.set(new Date()); this.cargar(); }, 60_000);
  }

  ngOnDestroy() { clearInterval(this.timer); }

  cargar() {
    forkJoin({
      resumen: this.api.get<Dashboard>('dashboard'),
      estaciones: this.api.getAll<Estacion>('estaciones'),
      zonas: this.api.getAll<Zona>('zonas'),
      hoy: this.api.getAll<Reserva>('reservas/agenda', { fecha: hoyIso() }),
    }).subscribe({
      next: (d) => {
        this.resumen.set(d.resumen);
        this.estaciones.set(d.estaciones);
        this.zonas.set(d.zonas);
        this.hoy.set(d.hoy);
        this.cargando.set(false);
        this.error.set('');
      },
      error: (e) => { this.cargando.set(false); this.error.set(mensajeError(e, 'cargar el resumen')); },
    });
  }

  pct(item: Conteo, lista: Conteo[]) {
    const max = Math.max(...lista.map((x) => x.cantidad), 1);
    return Math.round((item.cantidad / max) * 100) + '%';
  }

  primerNombre(n?: string) { return (n ?? '').split(' ')[0]; }
}
