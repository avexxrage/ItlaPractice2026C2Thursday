namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de TipoEstacion que la API devuelve.</summary>
public class TipoEstacionDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal PrecioBaseHora { get; set; }
    public DateTime FechaCreacion { get; set; }
}
