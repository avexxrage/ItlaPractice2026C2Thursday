namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de GeneroJuego que la API devuelve.</summary>
public class GeneroJuegoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public DateTime FechaCreacion { get; set; }
}
