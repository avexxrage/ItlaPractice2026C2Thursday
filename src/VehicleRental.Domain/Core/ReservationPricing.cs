using VehicleRental.Domain.Entities;

namespace VehicleRental.Domain.Core;

/// <summary>Desglose del precio de un viaje. Se muestra completo antes de reservar.</summary>
public sealed record PriceQuote(
    int Days,
    decimal DailyRate,
    decimal Subtotal,
    int DiscountPercent,
    decimal Discount,
    decimal DeliveryFee,
    decimal Total,
    int? IncludedKm);

/// <summary>Calcula el precio de un viaje con los descuentos por duración y la entrega a domicilio.</summary>
public static class ReservationPricing
{
    public const int WeeklyThresholdDays = 7;
    public const int MonthlyThresholdDays = 30;

    public static int CountDays(DateTime start, DateTime end) => Math.Max(1, (int)Math.Ceiling((end - start).TotalDays));

    public static PriceQuote Quote(Vehicle vehicle, DateTime start, DateTime end, bool delivery)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        Guard.DateRange(start, end, "de recogida", "de devolución");

        var days = CountDays(start, end);
        var subtotal = vehicle.DailyRate * days;
        var percent = days >= MonthlyThresholdDays && vehicle.MonthlyDiscountPercent > 0
            ? vehicle.MonthlyDiscountPercent
            : days >= WeeklyThresholdDays ? vehicle.WeeklyDiscountPercent : 0;
        var discount = Math.Round(subtotal * percent / 100m, 2, MidpointRounding.AwayFromZero);

        if (delivery && !vehicle.OffersDelivery)
        {
            throw new DomainException("Este vehículo no ofrece entrega a domicilio.");
        }

        var deliveryFee = delivery ? vehicle.DeliveryFee ?? 0 : 0;
        var total = subtotal - discount + deliveryFee;
        var includedKm = vehicle.DailyDistanceLimitKm is { } perDay ? perDay * days : (int?)null;

        return new PriceQuote(days, vehicle.DailyRate, subtotal, percent, discount, deliveryFee, total, includedKm);
    }

    /// <summary>Valida las reglas de reserva del propietario (duración y antelación).</summary>
    public static void EnsureTripRules(Vehicle vehicle, DateTime start, DateTime end, DateTime nowUtc)
    {
        var days = CountDays(start, end);
        if (days < vehicle.MinTripDays)
        {
            throw new DomainException($"Este vehículo se alquila por un mínimo de {vehicle.MinTripDays} día(s).");
        }

        if (days > vehicle.MaxTripDays)
        {
            throw new DomainException($"Este vehículo se alquila por un máximo de {vehicle.MaxTripDays} días.");
        }

        if (start < nowUtc.AddHours(vehicle.AdvanceNoticeHours))
        {
            throw new DomainException(vehicle.AdvanceNoticeHours == 0
                ? "La fecha de recogida no puede estar en el pasado."
                : $"Este vehículo requiere reservar con al menos {vehicle.AdvanceNoticeHours} hora(s) de antelación.");
        }
    }
}
