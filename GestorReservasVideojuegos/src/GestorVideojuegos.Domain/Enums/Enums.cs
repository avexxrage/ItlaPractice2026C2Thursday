namespace GestorVideojuegos.Domain.Enums;

/// <summary>Situación actual de una estación de juego.</summary>
public enum EstadoEstacion { Disponible = 1, Ocupada = 2, Mantenimiento = 3, FueraDeServicio = 4 }

/// <summary>Ciclo de vida de una reserva.</summary>
public enum EstadoReserva { Pendiente = 1, Confirmada = 2, EnCurso = 3, Finalizada = 4, Cancelada = 5, NoAsistio = 6 }

/// <summary>Clasificación por edad del juego (estilo ESRB).</summary>
public enum ClasificacionEdad { Todos = 1, Mayores10 = 2, Adolescentes = 3, Maduro = 4 }

public enum MetodoPago { Efectivo = 1, Tarjeta = 2, Transferencia = 3 }
