namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Tarifa que la API devuelve.</summary>
public class TarifaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal PrecioHora { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public DayOfWeek? DiaSemana { get; set; }
    public bool Activa { get; set; } = true;
    public int TipoEstacionId { get; set; }
    public string? TipoEstacionNombre { get; set; }
    public DateTime FechaCreacion { get; set; }
}
