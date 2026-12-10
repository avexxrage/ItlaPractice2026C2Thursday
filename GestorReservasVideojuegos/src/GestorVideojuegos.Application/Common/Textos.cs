using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Application.Common;

/// <summary>Textos en español para mostrar enumeraciones y días en mensajes.</summary>
public static class Textos
{
    private static readonly string[] Dias = { "domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado" };

    public static string Dia(DayOfWeek dia) => Dias[(int)dia];

    public static string Hora(TimeSpan hora) => hora.ToString(@"hh\:mm");

    public static int EdadMinima(ClasificacionEdad c) => c switch
    {
        ClasificacionEdad.Mayores10 => 10,
        ClasificacionEdad.Adolescentes => 13,
        ClasificacionEdad.Maduro => 17,
        _ => 0
    };

    public static string Estado(EstadoReserva e) => e switch
    {
        EstadoReserva.EnCurso => "en curso",
        EstadoReserva.NoAsistio => "no asistió",
        _ => e.ToString().ToLowerInvariant()
    };
}
