import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

/** Servicio genérico que centraliza las llamadas HTTP al API (CRUD REST). */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private base = environment.apiUrl;

  getAll<T>(endpoint: string, params?: Record<string, string | number | null | undefined>): Observable<T[]> {
    return this.http.get<T[]>(`${this.base}/${endpoint}`, { params: this.toParams(params) });
  }

  get<T>(endpoint: string, params?: Record<string, string | number | null | undefined>): Observable<T> {
    return this.http.get<T>(`${this.base}/${endpoint}`, { params: this.toParams(params) });
  }

  getById<T>(endpoint: string, id: number): Observable<T> {
    return this.http.get<T>(`${this.base}/${endpoint}/${id}`);
  }

  create<T>(endpoint: string, body: unknown): Observable<T> {
    return this.http.post<T>(`${this.base}/${endpoint}`, body);
  }

  update<T>(endpoint: string, id: number, body: unknown): Observable<T> {
    return this.http.put<T>(`${this.base}/${endpoint}/${id}`, body);
  }

  delete(endpoint: string, id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/${endpoint}/${id}`);
  }

  /** Acciones que no son CRUD, por ejemplo POST reservas/5/iniciar. */
  action<T>(endpoint: string, id: number, accion: string): Observable<T> {
    return this.http.post<T>(`${this.base}/${endpoint}/${id}/${accion}`, {});
  }

  private toParams(p?: Record<string, string | number | null | undefined>): HttpParams {
    let params = new HttpParams();
    for (const [k, v] of Object.entries(p ?? {})) {
      if (v !== null && v !== undefined && v !== '') params = params.set(k, String(v));
    }
    return params;
  }
}

/** Convierte un error HTTP en un mensaje legible para el usuario. */
export function mensajeError(e: any, accion = 'completar la operación'): string {
  if (e?.status === 0) return 'No hay conexión con la API. Verifica que el backend esté corriendo en http://localhost:5260.';
  const detalle = e?.error?.detalle ?? e?.error?.mensaje;
  if (detalle) return detalle;
  if (e?.status === 404) return 'El registro ya no existe. Recarga la lista.';
  return `No se pudo ${accion}.`;
}
