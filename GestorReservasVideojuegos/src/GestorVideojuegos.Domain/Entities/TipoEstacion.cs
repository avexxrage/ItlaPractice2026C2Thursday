using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Tipo de equipo: PC Gamer, PlayStation 5, Xbox, Nintendo Switch, VR...</summary>
public class TipoEstacion : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    /// <summary>Precio por hora cuando ninguna tarifa especial aplica.</summary>
    public decimal PrecioBaseHora { get; set; }

    public ICollection<Estacion> Estaciones { get; set; } = new List<Estacion>();
    public ICollection<Tarifa> Tarifas { get; set; } = new List<Tarifa>();
}
