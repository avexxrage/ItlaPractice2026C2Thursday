namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Membresia que la API devuelve.</summary>
public class MembresiaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public DateTime FechaCreacion { get; set; }
}
