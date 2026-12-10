using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Horario de apertura del centro para un día de la semana.</summary>
public class Horario : BaseEntity
{
    public Horario() { }

    public Horario(DayOfWeek diaSemana, TimeSpan horaApertura, TimeSpan horaCierre)
    {
        DiaSemana = diaSemana;
        HoraApertura = horaApertura;
        HoraCierre = horaCierre;
    }

    public override string ObtenerDescripcion() => Cerrado ? $"{DiaSemana}: cerrado" : $"{DiaSemana}: {HoraApertura:hh\\:mm}-{HoraCierre:hh\\:mm}";

    /// <summary>¿El rango completo cae dentro del horario de ese día? (sobrecarga 1: rango)</summary>
    public bool Cubre(DateTime inicio, DateTime fin) =>
        !Cerrado && inicio.DayOfWeek == DiaSemana &&
        inicio >= inicio.Date + HoraApertura && fin <= inicio.Date + HoraCierre;

    /// <summary>¿El centro está abierto en ese momento? (sobrecarga 2: un solo instante)</summary>
    public bool Cubre(DateTime momento) =>
        !Cerrado && momento.DayOfWeek == DiaSemana &&
        momento.TimeOfDay >= HoraApertura && momento.TimeOfDay < HoraCierre;

    public DayOfWeek DiaSemana { get; set; }
    public TimeSpan HoraApertura { get; set; }
    public TimeSpan HoraCierre { get; set; }
    public bool Cerrado { get; set; }
}
