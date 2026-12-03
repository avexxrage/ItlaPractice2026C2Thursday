import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';
import { ProblemDetails } from './models';

export const API_URL = environment.apiUrl.replace(/\/$/, '');

/** Dirección completa de un recurso del API ("api/vehicles" → "https://.../api/vehicles"). */
export function apiUrl(path: string): string {
  return `${API_URL}/${path.replace(/^\//, '')}`;
}

/** Dirección pública de un archivo subido (solo las fotos de vehículos son públicas). */
export function fileUrl(key: string | null | undefined): string | null {
  return key ? apiUrl(`api/files/${key}`) : null;
}

export function isPublicFile(key: string): boolean {
  return key.startsWith('vehicles/');
}

type QueryValue = string | number | boolean | null | undefined;

/** Cliente del API con promesas (más simple de usar con señales y async/await). */
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  get<T>(path: string, query?: Record<string, QueryValue>): Promise<T> {
    return firstValueFrom(this.http.get<T>(apiUrl(path), { params: toParams(query) }));
  }

  post<T>(path: string, body: unknown = {}, query?: Record<string, QueryValue>): Promise<T> {
    return firstValueFrom(this.http.post<T>(apiUrl(path), body, { params: toParams(query) }));
  }

  put<T>(path: string, body: unknown): Promise<T> {
    return firstValueFrom(this.http.put<T>(apiUrl(path), body));
  }

  delete<T = void>(path: string): Promise<T> {
    return firstValueFrom(this.http.delete<T>(apiUrl(path)));
  }

  /** Descarga un archivo privado con la sesión actual. */
  blob(path: string): Promise<Blob> {
    return firstValueFrom(this.http.get(apiUrl(path), { responseType: 'blob' }));
  }
}

function toParams(query?: Record<string, QueryValue>): HttpParams | undefined {
  if (!query) {
    return undefined;
  }

  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== null && value !== undefined && value !== '' && value !== false) {
      params = params.set(key, String(value));
    }
  }

  return params;
}

export function problemOf(error: unknown): ProblemDetails | null {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    return error.error as ProblemDetails;
  }

  return null;
}

export function statusOf(error: unknown): number {
  return error instanceof HttpErrorResponse ? error.status : 0;
}

/** Errores de validación por campo, con los nombres de campo en camelCase. */
export function fieldErrors(error: unknown): Record<string, string> {
  const result: Record<string, string> = {};
  const errors = problemOf(error)?.errors;
  if (!errors) {
    return result;
  }

  for (const [field, messages] of Object.entries(errors)) {
    if (messages?.length) {
      const key = field.replace(/^\$\./, '');
      result[key.charAt(0).toLowerCase() + key.slice(1)] = messages[0];
    }
  }

  return result;
}
