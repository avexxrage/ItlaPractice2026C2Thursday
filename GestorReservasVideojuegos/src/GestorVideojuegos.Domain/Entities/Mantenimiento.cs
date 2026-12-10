using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Periodo en que una estación no se puede reservar (reparación, limpieza, actualización).</summary>
public class Mantenimiento : BaseEntity
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public bool Completado { get; set; }

    public int EstacionId { get; set; }
    public Estacion? Estacion { get; set; }
}
