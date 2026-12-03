import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard, hostGuard } from './core/guards';

const hide = { hideNav: true };

export const routes: Routes = [
  { path: '', loadComponent: () => import('./features/explore/explore').then((m) => m.ExplorePage) },
  { path: 'vehiculos/:id', data: hide, loadComponent: () => import('./features/vehicle/vehicle-detail').then((m) => m.VehicleDetailPage) },
  { path: 'reservar/:id', data: hide, canActivate: [authGuard], loadComponent: () => import('./features/booking/checkout').then((m) => m.CheckoutPage) },

  { path: 'entrar', data: hide, canActivate: [guestGuard], loadComponent: () => import('./features/auth/login').then((m) => m.LoginPage) },
  { path: 'registro', data: hide, canActivate: [guestGuard], loadComponent: () => import('./features/auth/register').then((m) => m.RegisterPage) },
  { path: 'recuperar', data: hide, loadComponent: () => import('./features/auth/recover').then((m) => m.RecoverPage) },
  { path: 'verificar-correo', data: hide, loadComponent: () => import('./features/auth/verify-email').then((m) => m.VerifyEmailPage) },
  { path: 'legal/:key', data: hide, loadComponent: () => import('./features/account/legal').then((m) => m.LegalPage) },

  { path: 'favoritos', canActivate: [authGuard], loadComponent: () => import('./features/account/favorites').then((m) => m.FavoritesPage) },
  { path: 'notificaciones', canActivate: [authGuard], loadComponent: () => import('./features/account/notifications').then((m) => m.NotificationsPage) },
  { path: 'viajes', canActivate: [authGuard], loadComponent: () => import('./features/trips/trips').then((m) => m.TripsPage) },
  { path: 'viajes/:id', canActivate: [authGuard], loadComponent: () => import('./features/trips/reservation-detail').then((m) => m.ReservationDetailPage) },
  { path: 'viajes/:id/chat', data: hide, canActivate: [authGuard], loadComponent: () => import('./features/trips/chat').then((m) => m.ChatPage) },

  { path: 'cuenta', loadComponent: () => import('./features/account/account').then((m) => m.AccountPage) },
  { path: 'cuenta/perfil', canActivate: [authGuard], loadComponent: () => import('./features/account/profile').then((m) => m.ProfilePage) },
  { path: 'cuenta/verificacion', canActivate: [authGuard], loadComponent: () => import('./features/account/verification').then((m) => m.VerificationPage) },
  { path: 'cuenta/seguridad', canActivate: [authGuard], loadComponent: () => import('./features/account/security').then((m) => m.SecurityPage) },
  { path: 'cuenta/terminos', data: hide, canActivate: [authGuard], loadComponent: () => import('./features/account/accept-terms').then((m) => m.AcceptTermsPage) },
  { path: 'cuenta/eliminar', canActivate: [authGuard], loadComponent: () => import('./features/account/delete-account').then((m) => m.DeleteAccountPage) },

  { path: 'anfitrion/empezar', canActivate: [authGuard], loadComponent: () => import('./features/host/become-host').then((m) => m.BecomeHostPage) },
  {
    path: 'anfitrion',
    canActivate: [hostGuard],
    children: [
      { path: '', loadComponent: () => import('./features/host/dashboard').then((m) => m.HostDashboardPage) },
      { path: 'vehiculos', loadComponent: () => import('./features/host/vehicles').then((m) => m.HostVehiclesPage) },
      { path: 'vehiculos/nuevo', loadComponent: () => import('./features/host/vehicle-editor').then((m) => m.VehicleEditorPage) },
      { path: 'vehiculos/:id', loadComponent: () => import('./features/host/vehicle-manage').then((m) => m.VehicleManagePage) },
      { path: 'vehiculos/:id/editar', loadComponent: () => import('./features/host/vehicle-editor').then((m) => m.VehicleEditorPage) },
      { path: 'reservas', loadComponent: () => import('./features/host/reservations').then((m) => m.HostReservationsPage) },
      { path: 'reservas/:id', loadComponent: () => import('./features/trips/reservation-detail').then((m) => m.ReservationDetailPage) },
      { path: 'reservas/:id/chat', data: hide, loadComponent: () => import('./features/trips/chat').then((m) => m.ChatPage) },
      { path: 'calendario', loadComponent: () => import('./features/host/calendar').then((m) => m.HostCalendarPage) },
      { path: 'equipo', loadComponent: () => import('./features/host/team').then((m) => m.HostTeamPage) },
      { path: 'empresa', loadComponent: () => import('./features/host/company').then((m) => m.HostCompanyPage) },
    ],
  },

  {
    path: 'admin',
    canActivate: [adminGuard],
    children: [
      { path: '', loadComponent: () => import('./features/admin/admin-home').then((m) => m.AdminHomePage) },
      { path: 'verificaciones', loadComponent: () => import('./features/admin/renter-verifications').then((m) => m.RenterVerificationsPage) },
      { path: 'anfitriones', loadComponent: () => import('./features/admin/providers').then((m) => m.ProvidersPage) },
      { path: 'documentos', loadComponent: () => import('./features/admin/documents').then((m) => m.DocumentsPage) },
      { path: 'reclamaciones', loadComponent: () => import('./features/admin/claims').then((m) => m.ClaimsPage) },
      { path: 'usuarios', loadComponent: () => import('./features/admin/users').then((m) => m.UsersPage) },
      { path: 'reservas/:id', loadComponent: () => import('./features/trips/reservation-detail').then((m) => m.ReservationDetailPage) },
    ],
  },

  { path: '**', loadComponent: () => import('./features/not-found').then((m) => m.NotFoundPage) },
];
