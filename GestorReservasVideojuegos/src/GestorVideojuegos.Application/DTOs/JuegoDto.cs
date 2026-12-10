using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Juego que la API devuelve.</summary>
public class JuegoDto
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Desarrolladora { get; set; }
    public int AnioLanzamiento { get; set; }
    public ClasificacionEdad Clasificacion { get; set; } = ClasificacionEdad.Todos;
    public int JugadoresMaximos { get; set; } = 1;
    public bool Activo { get; set; } = true;
    public int GeneroJuegoId { get; set; }
    public string? GeneroJuegoNombre { get; set; }
    public DateTime FechaCreacion { get; set; }
}
