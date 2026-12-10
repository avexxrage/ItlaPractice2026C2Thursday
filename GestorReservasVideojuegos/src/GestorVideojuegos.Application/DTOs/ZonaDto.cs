namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Zona que la API devuelve.</summary>
public class ZonaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Capacidad { get; set; }
    public DateTime FechaCreacion { get; set; }
}
