/** Utilidades de formato compartidas por las páginas. */

/** "10:00:00" → "10:00" (para <input type="time">). */
export const hhmm = (t?: string | null) => (t ?? '').substring(0, 5);

/** "10:00" → "10:00:00" (formato TimeSpan que espera la API). */
export const aTimeSpan = (t: string) => (t && t.length === 5 ? `${t}:00` : t);

/** "2026-12-10T15:00:00" → "2026-12-10T15:00" (para <input type="datetime-local">). */
export const aLocal = (d?: string | null) => (d ?? '').substring(0, 16);

/** Fecha local de hoy en formato yyyy-MM-dd. */
export function hoyIso(dias = 0): string {
  const d = new Date();
  d.setDate(d.getDate() + dias);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

/** Edad cumplida a partir de una fecha de nacimiento. */
export function edad(fechaNacimiento: string): number {
  const n = new Date(fechaNacimiento);
  const h = new Date();
  let e = h.getFullYear() - n.getFullYear();
  if (h.getMonth() < n.getMonth() || (h.getMonth() === n.getMonth() && h.getDate() < n.getDate())) e--;
  return e;
}
