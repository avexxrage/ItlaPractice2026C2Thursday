namespace VehicleRental.Domain.Core.Enums;

/// <summary>Quién realizó una acción sobre la reserva (por ejemplo, la cancelación).</summary>
public enum ReservationParty
{
    Renter = 1,
    Provider = 2,
    Admin = 3,
    System = 4,
}
