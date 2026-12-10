using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>
/// Precio por hora de un tipo de estación en una franja horaria
/// (por ejemplo, "Hora feliz" de 10:00 a 14:00). Si <see cref="DiaSemana"/> es nulo
/// aplica todos los días.
/// </summary>
public class Tarifa : BaseEntity
{
    public Tarifa() { }

    public Tarifa(string nombre, int tipoEstacionId, decimal precioHora, TimeSpan horaInicio, TimeSpan horaFin)
    {
        Nombre = nombre;
        TipoEstacionId = tipoEstacionId;
        PrecioHora = precioHora;
        HoraInicio = horaInicio;
        HoraFin = horaFin;
    }

    public override string ObtenerDescripcion() => $"{Nombre}: RD$ {PrecioHora:N2}/h";

    /// <summary>¿La tarifa aplica a esa fecha y hora? (sobrecarga 1: fecha completa)</summary>
    public bool AplicaA(DateTime momento) => AplicaA(momento.DayOfWeek, momento.TimeOfDay);

    /// <summary>¿La tarifa aplica a ese día y hora? (sobrecarga 2: día + hora por separado)</summary>
    public bool AplicaA(DayOfWeek dia, TimeSpan hora) =>
        Activa && (DiaSemana is null || DiaSemana == dia) && HoraInicio <= hora && hora < HoraFin;

    public string Nombre { get; set; } = string.Empty;
    public decimal PrecioHora { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public DayOfWeek? DiaSemana { get; set; }
    public bool Activa { get; set; } = true;

    public int TipoEstacionId { get; set; }
    public TipoEstacion? TipoEstacion { get; set; }
}
