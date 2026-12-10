using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Estacion que la API devuelve.</summary>
public class EstacionDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Especificaciones { get; set; }
    public EstadoEstacion Estado { get; set; } = EstadoEstacion.Disponible;
    public int TipoEstacionId { get; set; }
    public int ZonaId { get; set; }
    public string? TipoEstacionNombre { get; set; }
    public string? ZonaNombre { get; set; }
    public decimal PrecioBaseHora { get; set; }
    public int CantidadJuegos { get; set; }
    public DateTime FechaCreacion { get; set; }
}
