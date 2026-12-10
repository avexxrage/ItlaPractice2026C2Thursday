/** Modelos (interfaces) que reflejan los DTOs que devuelve la API. */

export type EstadoEstacion = 'Disponible' | 'Ocupada' | 'Mantenimiento' | 'FueraDeServicio';
export type EstadoReserva = 'Pendiente' | 'Confirmada' | 'EnCurso' | 'Finalizada' | 'Cancelada' | 'NoAsistio';
export type ClasificacionEdad = 'Todos' | 'Mayores10' | 'Adolescentes' | 'Maduro';
export type MetodoPago = 'Efectivo' | 'Tarjeta' | 'Transferencia';
export type DiaSemana = 'Sunday' | 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday';

export interface Entidad { id: number; fechaCreacion?: string; }

export interface TipoEstacion extends Entidad { nombre: string; descripcion?: string; precioBaseHora: number; }
export interface Zona extends Entidad { nombre: string; descripcion?: string; capacidad: number; }
export interface Estacion extends Entidad {
  codigo: string; nombre: string; especificaciones?: string; estado: EstadoEstacion;
  tipoEstacionId: number; zonaId: number;
  tipoEstacionNombre?: string; zonaNombre?: string; precioBaseHora: number; cantidadJuegos: number;
}
export interface Tarifa extends Entidad {
  nombre: string; precioHora: number; horaInicio: string; horaFin: string; diaSemana: DiaSemana | null;
  activa: boolean; tipoEstacionId: number; tipoEstacionNombre?: string;
}
export interface Horario extends Entidad { diaSemana: DiaSemana; horaApertura: string; horaCierre: string; cerrado: boolean; }
export interface GeneroJuego extends Entidad { nombre: string; descripcion?: string; }
export interface Juego extends Entidad {
  titulo: string; desarrolladora?: string; anioLanzamiento: number; clasificacion: ClasificacionEdad;
  jugadoresMaximos: number; activo: boolean; generoJuegoId: number; generoJuegoNombre?: string;
}
export interface EstacionJuego extends Entidad {
  estacionId: number; juegoId: number; fechaInstalacion: string;
  estacionCodigo?: string; estacionNombre?: string; juegoTitulo?: string;
}
export interface Membresia extends Entidad { nombre: string; descripcion?: string; porcentajeDescuento: number; }
export interface Cliente extends Entidad {
  nombres: string; apellidos: string; cedula: string; telefono?: string; email?: string;
  fechaNacimiento: string; activo: boolean; membresiaId: number | null;
  membresiaNombre?: string; porcentajeDescuento: number; nombreCompleto: string;
}
export interface Reserva extends Entidad {
  fechaInicio: string; fechaFin: string; notas?: string; clienteId: number; estacionId: number; juegoId: number | null;
  estado: EstadoReserva; horasReservadas: number; precioHora: number; subtotal: number; descuento: number;
  total: number; totalPagado: number; pendiente: number;
  clienteNombre?: string; estacionCodigo?: string; estacionNombre?: string; juegoTitulo?: string;
}
export interface Pago extends Entidad {
  monto: number; metodo: MetodoPago; fechaPago: string; referencia?: string; reservaId: number;
  clienteNombre?: string; estacionCodigo?: string;
}
export interface Mantenimiento extends Entidad {
  fechaInicio: string; fechaFin: string; motivo: string; completado: boolean; estacionId: number;
  estacionCodigo?: string; estacionNombre?: string;
}
export interface Cotizacion {
  disponible: boolean; motivo?: string; horas: number; precioHora: number; tarifaAplicada: string;
  subtotal: number; porcentajeDescuento: number; descuento: number; total: number;
}
export interface Conteo { nombre: string; cantidad: number; }
export interface Dashboard {
  estacionesTotales: number; estacionesDisponibles: number; estacionesOcupadas: number; estacionesMantenimiento: number;
  reservasHoy: number; reservasEnCurso: number; clientesActivos: number; ingresosHoy: number; ingresosMes: number;
  proximasReservas: Reserva[]; juegosPopulares: Conteo[]; usoPorTipo: Conteo[];
}

export interface Opcion<T> { v: T; t: string; }

export const EstadosEstacion: Opcion<EstadoEstacion>[] = [
  { v: 'Disponible', t: 'Disponible' },
  { v: 'Ocupada', t: 'Ocupada' },
  { v: 'Mantenimiento', t: 'En mantenimiento' },
  { v: 'FueraDeServicio', t: 'Fuera de servicio' },
];
export const EstadosReserva: Opcion<EstadoReserva>[] = [
  { v: 'Pendiente', t: 'Pendiente' },
  { v: 'Confirmada', t: 'Confirmada' },
  { v: 'EnCurso', t: 'En curso' },
  { v: 'Finalizada', t: 'Finalizada' },
  { v: 'Cancelada', t: 'Cancelada' },
  { v: 'NoAsistio', t: 'No asistió' },
];
export const Clasificaciones: Opcion<ClasificacionEdad>[] = [
  { v: 'Todos', t: 'E · Todo público' },
  { v: 'Mayores10', t: 'E10+ · Mayores de 10' },
  { v: 'Adolescentes', t: 'T · Mayores de 13' },
  { v: 'Maduro', t: 'M · Mayores de 17' },
];
export const MetodosPago: Opcion<MetodoPago>[] = [
  { v: 'Efectivo', t: 'Efectivo' },
  { v: 'Tarjeta', t: 'Tarjeta' },
  { v: 'Transferencia', t: 'Transferencia' },
];
export const Dias: Opcion<DiaSemana>[] = [
  { v: 'Monday', t: 'Lunes' },
  { v: 'Tuesday', t: 'Martes' },
  { v: 'Wednesday', t: 'Miércoles' },
  { v: 'Thursday', t: 'Jueves' },
  { v: 'Friday', t: 'Viernes' },
  { v: 'Saturday', t: 'Sábado' },
  { v: 'Sunday', t: 'Domingo' },
];

export const etiqueta = <T>(lista: Opcion<T>[], v: T | null | undefined, vacio = '—') =>
  lista.find((o) => o.v === v)?.t ?? vacio;
