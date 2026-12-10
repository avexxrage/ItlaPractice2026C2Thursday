using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Tabla intermedia (muchos a muchos): qué juegos están instalados en cada estación.</summary>
public class EstacionJuego : BaseEntity
{
    public EstacionJuego() { }

    public EstacionJuego(int estacionId, int juegoId)
    {
        EstacionId = estacionId;
        JuegoId = juegoId;
    }

    public override string ObtenerDescripcion() => $"Estación {EstacionId} - Juego {JuegoId}";

    public int EstacionId { get; set; }
    public Estacion? Estacion { get; set; }

    public int JuegoId { get; set; }
    public Juego? Juego { get; set; }

    public DateTime FechaInstalacion { get; set; } = DateTime.Today;
}
