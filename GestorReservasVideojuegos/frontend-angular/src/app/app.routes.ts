import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', title: 'Inicio', loadComponent: () => import('./pages/inicio.component').then((m) => m.InicioComponent) },
  { path: 'reservas', title: 'Reservas', loadComponent: () => import('./pages/reservas.component').then((m) => m.ReservasComponent) },
  { path: 'pagos', title: 'Pagos', loadComponent: () => import('./pages/pagos.component').then((m) => m.PagosComponent) },
  { path: 'clientes', title: 'Clientes', loadComponent: () => import('./pages/clientes.component').then((m) => m.ClientesComponent) },
  { path: 'membresias', title: 'Membresías', loadComponent: () => import('./pages/membresias.component').then((m) => m.MembresiasComponent) },
  { path: 'estaciones', title: 'Estaciones', loadComponent: () => import('./pages/estaciones.component').then((m) => m.EstacionesComponent) },
  { path: 'tipos-estacion', title: 'Tipos de estación', loadComponent: () => import('./pages/tipos-estacion.component').then((m) => m.TiposEstacionComponent) },
  { path: 'zonas', title: 'Zonas', loadComponent: () => import('./pages/zonas.component').then((m) => m.ZonasComponent) },
  { path: 'juegos-instalados', title: 'Juegos instalados', loadComponent: () => import('./pages/estacion-juegos.component').then((m) => m.EstacionJuegosComponent) },
  { path: 'mantenimiento', title: 'Mantenimiento', loadComponent: () => import('./pages/mantenimientos.component').then((m) => m.MantenimientosComponent) },
  { path: 'juegos', title: 'Juegos', loadComponent: () => import('./pages/juegos.component').then((m) => m.JuegosComponent) },
  { path: 'generos', title: 'Géneros', loadComponent: () => import('./pages/generos.component').then((m) => m.GenerosComponent) },
  { path: 'tarifas', title: 'Tarifas', loadComponent: () => import('./pages/tarifas.component').then((m) => m.TarifasComponent) },
  { path: 'horarios', title: 'Horarios', loadComponent: () => import('./pages/horarios.component').then((m) => m.HorariosComponent) },
  { path: '**', redirectTo: '' },
];
