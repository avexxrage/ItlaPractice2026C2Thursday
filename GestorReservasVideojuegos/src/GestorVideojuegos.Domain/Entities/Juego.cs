using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Domain.Entities;

public class Juego : BaseEntity
{
    public Juego() { }

    public Juego(string titulo, int generoJuegoId, ClasificacionEdad clasificacion)
    {
        Titulo = titulo;
        GeneroJuegoId = generoJuegoId;
        Clasificacion = clasificacion;
    }

    public override string ObtenerDescripcion() => $"{Titulo} ({Clasificacion})";

    /// <summary>Edad mínima según la clasificación (E, E10+, T, M).</summary>
    public int EdadMinima => Clasificacion switch
    {
        ClasificacionEdad.Mayores10 => 10,
        ClasificacionEdad.Adolescentes => 13,
        ClasificacionEdad.Maduro => 17,
        _ => 0
    };

    public string Titulo { get; set; } = string.Empty;
    public string? Desarrolladora { get; set; }
    public int AnioLanzamiento { get; set; }
    public ClasificacionEdad Clasificacion { get; set; } = ClasificacionEdad.Todos;
    public int JugadoresMaximos { get; set; } = 1;
    public bool Activo { get; set; } = true;

    public int GeneroJuegoId { get; set; }
    public GeneroJuego? GeneroJuego { get; set; }

    public ICollection<EstacionJuego> Estaciones { get; set; } = new List<EstacionJuego>();
}
