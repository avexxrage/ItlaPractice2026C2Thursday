import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { API_URL } from './api';
import { AuthService } from './auth.service';

const PUBLIC_AUTH = ['api/auth/login', 'api/auth/register', 'api/auth/refresh', 'api/auth/forgot-password', 'api/auth/reset-password'];

/**
 * Agrega el token a las peticiones del API, renueva la sesión si venció
 * y lleva a aceptar los términos nuevos cuando el servidor responde 428.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!isApiRequest(request.url) || PUBLIC_AUTH.some((path) => request.url.includes(path))) {
    return next(request);
  }

  const withToken = (token: string | null): HttpRequest<unknown> =>
    token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;

  return from(auth.validToken()).pipe(
    switchMap((token) =>
      next(withToken(token)).pipe(
        catchError((error: unknown) => {
          if (!(error instanceof HttpErrorResponse)) {
            return throwError(() => error);
          }

          if (error.status === 401 && token) {
            // El token pudo vencer o ser revocado: un intento de renovación y se repite la petición.
            return from(auth.refresh()).pipe(
              switchMap((ok) => {
                if (!ok) {
                  void router.navigate(['/entrar'], { queryParams: { volver: router.url } });
                  return throwError(() => error);
                }

                return next(withToken(auth.token));
              }),
            );
          }

          if (error.status === 428 && (error.error as { code?: string } | null)?.code === 'terms_outdated') {
            void router.navigate(['/cuenta/terminos'], { queryParams: { volver: router.url } });
          }

          return throwError(() => error);
        }),
      ),
    ),
  );
};

function isApiRequest(url: string): boolean {
  return url.startsWith(`${API_URL}/api/`) || url.startsWith('/api/') || url.startsWith('api/');
}
