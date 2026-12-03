using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;

namespace VehicleRental.Tests.Domain;

public class MarketplaceRulesTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private static Vehicle NewVehicle(decimal rate = 3000m)
    {
        var vehicle = new Vehicle(1, "Toyota", "Corolla", 2022, "A123456", "Blanco", TransmissionType.Automatic,
            FuelType.Gasoline, VehicleCategory.Sedan, 10_000, rate, 1_200_000m, null);
        vehicle.SetBookingSettings(false, 10, 25, null, null, 1, 60, 2, true, 800m, null, false, false);
        return vehicle;
    }

    [Fact]
    public void Quote_applies_weekly_and_monthly_discounts_and_delivery()
    {
        var vehicle = NewVehicle();
        var start = DateTime.UtcNow.Date.AddDays(3);

        var threeDays = ReservationPricing.Quote(vehicle, start, start.AddDays(3), delivery: false);
        var week = ReservationPricing.Quote(vehicle, start, start.AddDays(7), delivery: true);
        var month = ReservationPricing.Quote(vehicle, start, start.AddDays(30), delivery: false);

        Assert.Equal(9_000m, threeDays.Total);
        Assert.Equal(0, threeDays.DiscountPercent);
        Assert.Equal(21_000m - 2_100m + 800m, week.Total);
        Assert.Equal(25, month.DiscountPercent);
        Assert.Equal(90_000m - 22_500m, month.Total);
    }

    [Fact]
    public void Quote_rejects_delivery_when_the_vehicle_does_not_offer_it()
    {
        var vehicle = NewVehicle();
        vehicle.SetBookingSettings(false, 0, 0, null, null, 1, 30, 0, false, null, null, false, false);
        var start = DateTime.UtcNow.AddDays(2);

        Assert.Throws<DomainException>(() => ReservationPricing.Quote(vehicle, start, start.AddDays(2), delivery: true));
    }

    [Fact]
    public void Trip_rules_enforce_minimum_days_and_advance_notice()
    {
        var vehicle = NewVehicle();
        vehicle.SetBookingSettings(false, 0, 0, null, null, 3, 10, 24, false, null, null, false, false);
        var now = DateTime.UtcNow;

        Assert.Throws<DomainException>(() => ReservationPricing.EnsureTripRules(vehicle, now.AddDays(2), now.AddDays(3), now));
        Assert.Throws<DomainException>(() => ReservationPricing.EnsureTripRules(vehicle, now.AddHours(5), now.AddDays(4), now));
        ReservationPricing.EnsureTripRules(vehicle, now.AddDays(2), now.AddDays(5), now);
    }

    [Fact]
    public void Limited_mileage_requires_a_price_per_extra_kilometer()
    {
        var vehicle = NewVehicle();
        Assert.Throws<DomainException>(() => vehicle.SetBookingSettings(false, 0, 0, 200, null, 1, 30, 2, false, null, null, false, false));
    }

    [Fact]
    public void Free_cancellation_until_24_hours_before_start()
    {
        var start = DateTime.UtcNow.AddDays(5);
        var reservation = new Reservation(1, 2, 3, start, start.AddDays(2), 2000m, RiskLevel.Medium);

        Assert.True(reservation.IsFreeCancellation(start.AddHours(-25)));
        Assert.False(reservation.IsFreeCancellation(start.AddHours(-23)));
    }

    [Fact]
    public void Renter_cancelling_late_is_recorded()
    {
        var start = DateTime.UtcNow.AddHours(30);
        var reservation = new Reservation(1, 2, 3, start, start.AddDays(2), 2000m, RiskLevel.Medium);
        reservation.Confirm(5000m);

        reservation.Cancel("Cambio de planes", ReservationParty.Renter);

        Assert.Equal(ReservationParty.Renter, reservation.CancelledBy);
        Assert.False(reservation.LateCancellation); // aún faltan más de 24 h
    }

    [Fact]
    public void Registration_requires_adult_and_anonymize_removes_personal_data()
    {
        Assert.Throws<DomainException>(() =>
            User.Register("Ana", "Pérez", "ana@correo.do", "809-555-0000", "00112345678", Today.AddYears(-16), "hash-de-prueba", Today));

        var user = User.Register("Ana", "Pérez", "ana@correo.do", "809-555-0000", "00112345678", Today.AddYears(-30), "hash-de-prueba", Today);
        user.ConfirmEmail();
        user.Anonymize();

        Assert.True(user.IsDeleted);
        Assert.DoesNotContain("ana", user.Email, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Usuario", user.FirstName);
        Assert.Null(user.DateOfBirth);
        Assert.False(user.CanSignIn);
    }

    [Fact]
    public void Reviews_only_for_completed_trips_and_within_range()
    {
        var start = DateTime.UtcNow.AddDays(1);
        var reservation = new Reservation(1, 2, 3, start, start.AddDays(2), 2000m, RiskLevel.Medium);

        Assert.Throws<DomainException>(() => Review.ByGuest(reservation, 2, 5, "Excelente", DateTime.UtcNow));
    }

    [Fact]
    public void Vehicle_cannot_be_published_without_location_and_photos()
    {
        var vehicle = NewVehicle();
        Assert.Throws<DomainException>(() => vehicle.EnsureReadyToPublish());

        vehicle.SetLocation("Santiago", "Santiago de los Caballeros", "Calle del Sol 1");
        Assert.Throws<DomainException>(() => vehicle.EnsureReadyToPublish());

        vehicle.AddPhoto("vehicles/0123456789abcdef0123456789abcdef.jpg");
        vehicle.EnsureReadyToPublish();
    }
}
