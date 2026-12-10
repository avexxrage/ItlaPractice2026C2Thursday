using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Domain.Entities;

public class Juego : BaseEntity
{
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
