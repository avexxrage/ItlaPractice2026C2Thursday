using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Horario de apertura del centro para un día de la semana.</summary>
public class Horario : BaseEntity
{
    public DayOfWeek DiaSemana { get; set; }
    public TimeSpan HoraApertura { get; set; }
    public TimeSpan HoraCierre { get; set; }
    public bool Cerrado { get; set; }
}
