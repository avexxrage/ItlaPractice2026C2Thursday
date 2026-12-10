import { Component, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { ToastService } from './core/toast.service';

interface Enlace { ruta: string; texto: string; }

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <a class="saltar" href="#contenido">Saltar al contenido</a>
    <div class="app">
      <aside class="sidebar" [class.abierto]="menu()">
        <div class="marca">
          <svg viewBox="0 0 32 32" aria-hidden="true"><rect width="32" height="32" rx="8" fill="#7B5CFA"/><path d="M9 12h14a4 4 0 0 1 4 4v1.5a3.5 3.5 0 0 1-6.3 2.1L19.5 18h-7l-1.2 1.6A3.5 3.5 0 0 1 5 17.5V16a4 4 0 0 1 4-4Z" fill="#fff"/><path d="M10.5 14v3M9 15.5h3" stroke="#7B5CFA" stroke-width="1.4" stroke-linecap="round"/><circle cx="21" cy="14.6" r="1" fill="#7B5CFA"/><circle cx="23" cy="16.6" r="1" fill="#7B5CFA"/></svg>
          <div><strong>Gestor de Reservas</strong><small>Centro de Videojuegos</small></div>
          <button type="button" class="menu-btn" (click)="menu.set(!menu())" [attr.aria-expanded]="menu()" aria-controls="nav">Menú</button>
        </div>
        <nav id="nav" aria-label="Secciones">
          @for (g of grupos; track g.titulo) {
            <p class="grupo">{{ g.titulo }}</p>
            @for (l of g.enlaces; track l.ruta) {
              <a [routerLink]="l.ruta" routerLinkActive="activo" [routerLinkActiveOptions]="{ exact: l.ruta === '/' }">{{ l.texto }}</a>
            }
          }
        </nav>
      </aside>
      <main class="contenido" id="contenido" tabindex="-1"><router-outlet /></main>
    </div>
    @if (toast.actual(); as t) {
      <div class="toast" [class.error]="t.tipo === 'error'" role="status" aria-live="polite">{{ t.texto }}</div>
    }
  `,
})
export class AppComponent {
  readonly toast = inject(ToastService);
  readonly menu = signal(false);

  readonly grupos: { titulo: string; enlaces: Enlace[] }[] = [
    { titulo: 'Operación', enlaces: [
      { ruta: '/', texto: 'Inicio' },
      { ruta: '/reservas', texto: 'Reservas' },
      { ruta: '/pagos', texto: 'Pagos' },
      { ruta: '/clientes', texto: 'Clientes' },
    ] },
    { titulo: 'Estaciones', enlaces: [
      { ruta: '/estaciones', texto: 'Estaciones' },
      { ruta: '/juegos-instalados', texto: 'Juegos instalados' },
      { ruta: '/mantenimiento', texto: 'Mantenimiento' },
      { ruta: '/tipos-estacion', texto: 'Tipos de estación' },
      { ruta: '/zonas', texto: 'Zonas' },
    ] },
    { titulo: 'Catálogo', enlaces: [
      { ruta: '/juegos', texto: 'Juegos' },
      { ruta: '/generos', texto: 'Géneros' },
    ] },
    { titulo: 'Configuración', enlaces: [
      { ruta: '/tarifas', texto: 'Tarifas' },
      { ruta: '/horarios', texto: 'Horarios' },
      { ruta: '/membresias', texto: 'Membresías' },
    ] },
  ];

  constructor() {
    // En móvil, el menú se cierra al navegar.
    inject(Router).events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe(() => this.menu.set(false));
  }
}
