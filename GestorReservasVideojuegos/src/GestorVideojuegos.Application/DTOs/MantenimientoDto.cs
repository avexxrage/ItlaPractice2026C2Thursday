namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Mantenimiento que la API devuelve.</summary>
public class MantenimientoDto
{
    public int Id { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public bool Completado { get; set; }
    public int EstacionId { get; set; }
    public string? EstacionCodigo { get; set; }
    public string? EstacionNombre { get; set; }
    public DateTime FechaCreacion { get; set; }
}
