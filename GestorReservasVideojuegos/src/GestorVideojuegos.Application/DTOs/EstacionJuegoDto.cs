namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de EstacionJuego que la API devuelve.</summary>
public class EstacionJuegoDto
{
    public int Id { get; set; }
    public int EstacionId { get; set; }
    public int JuegoId { get; set; }
    public DateTime FechaInstalacion { get; set; } = DateTime.Today;
    public string? EstacionCodigo { get; set; }
    public string? EstacionNombre { get; set; }
    public string? JuegoTitulo { get; set; }
    public DateTime FechaCreacion { get; set; }
}
