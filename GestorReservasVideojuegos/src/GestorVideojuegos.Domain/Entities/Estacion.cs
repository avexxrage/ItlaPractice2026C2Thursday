using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Puesto de juego que el cliente reserva por tiempo.</summary>
public class Estacion : BaseEntity
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Especificaciones { get; set; }
    public EstadoEstacion Estado { get; set; } = EstadoEstacion.Disponible;

    public int TipoEstacionId { get; set; }
    public TipoEstacion? TipoEstacion { get; set; }

    public int ZonaId { get; set; }
    public Zona? Zona { get; set; }

    public ICollection<EstacionJuego> Juegos { get; set; } = new List<EstacionJuego>();
    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
    public ICollection<Mantenimiento> Mantenimientos { get; set; } = new List<Mantenimiento>();
}
