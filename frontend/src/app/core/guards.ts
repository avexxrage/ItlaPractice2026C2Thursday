import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Requiere sesión; si no hay, lleva a "Entrar" y regresa después. */
export const authGuard: CanActivateFn = async (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!(await auth.ensureSession())) {
    return router.createUrlTree(['/entrar'], { queryParams: { volver: state.url } });
  }

  if (auth.needsEmail() && !state.url.startsWith('/verificar-correo')) {
    return router.createUrlTree(['/verificar-correo'], { queryParams: { volver: state.url } });
  }

  return true;
};

/** Solo para quien aún no ha iniciado sesión (pantallas de entrar y registrarse). */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isLoggedIn() ? inject(Router).createUrlTree(['/']) : true;
};

export const hostGuard: CanActivateFn = async (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!(await auth.ensureSession())) {
    return router.createUrlTree(['/entrar'], { queryParams: { volver: state.url } });
  }

  if (auth.needsEmail()) {
    return router.createUrlTree(['/verificar-correo'], { queryParams: { volver: state.url } });
  }

  return auth.isHost() ? true : router.createUrlTree(['/anfitrion/empezar']);
};

export const adminGuard: CanActivateFn = async (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!(await auth.ensureSession())) {
    return router.createUrlTree(['/entrar'], { queryParams: { volver: state.url } });
  }

  return auth.isAdmin() ? true : router.createUrlTree(['/']);
};

/** Evita redirecciones abiertas: solo se aceptan rutas internas. */
export function safeReturnUrl(value: string | null | undefined, fallback = '/'): string {
  if (!value || !value.startsWith('/') || value.startsWith('//')) {
    return fallback;
  }

  return value;
}
