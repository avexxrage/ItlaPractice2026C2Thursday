namespace VehicleRental.API.Services;

/// <summary>Hora de República Dominicana (UTC-4, sin horario de verano) para los textos de avisos y correos.</summary>
public static class LocalTime
{
    private static readonly TimeZoneInfo Zone = Resolve();

    public static DateTime FromUtc(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static string Short(DateTime utc) => FromUtc(utc).ToString("dd/MM h:mm tt", System.Globalization.CultureInfo.GetCultureInfo("es-DO"));

    private static TimeZoneInfo Resolve()
    {
        foreach (var id in new[] { "America/Santo_Domingo", "SA Western Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
            {
                return zone;
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("AST", TimeSpan.FromHours(-4), "Atlántico", "Atlántico");
    }
}
