namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Horario que la API devuelve.</summary>
public class HorarioDto
{
    public int Id { get; set; }
    public DayOfWeek DiaSemana { get; set; }
    public TimeSpan HoraApertura { get; set; }
    public TimeSpan HoraCierre { get; set; }
    public bool Cerrado { get; set; }
    public DateTime FechaCreacion { get; set; }
}
