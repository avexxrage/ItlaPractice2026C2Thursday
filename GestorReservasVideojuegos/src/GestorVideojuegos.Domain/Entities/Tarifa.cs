using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>
/// Precio por hora de un tipo de estación en una franja horaria
/// (por ejemplo, "Hora feliz" de 10:00 a 14:00). Si <see cref="DiaSemana"/> es nulo
/// aplica todos los días.
/// </summary>
public class Tarifa : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public decimal PrecioHora { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public DayOfWeek? DiaSemana { get; set; }
    public bool Activa { get; set; } = true;

    public int TipoEstacionId { get; set; }
    public TipoEstacion? TipoEstacion { get; set; }
}
