using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

public class GeneroJuego : BaseEntity
{
    public GeneroJuego() { }

    public GeneroJuego(string nombre)
    {
        Nombre = nombre;
    }

    public override string ObtenerDescripcion() => Nombre;

    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public ICollection<Juego> Juegos { get; set; } = new List<Juego>();
}
