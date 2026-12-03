using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace VehicleRental.Infrastructure.Context;

internal static class UtcDates
{
    public static DateTime ToStore(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value,
    };

    public static DateTime FromStore(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

internal sealed class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(v => UtcDates.ToStore(v), v => UtcDates.FromStore(v));

internal sealed class NullableUtcDateTimeConverter()
    : ValueConverter<DateTime?, DateTime?>(
        v => v.HasValue ? UtcDates.ToStore(v.Value) : v,
        v => v.HasValue ? UtcDates.FromStore(v.Value) : v);
