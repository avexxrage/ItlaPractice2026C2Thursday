namespace VehicleRental.Domain.Core.Enums;

public enum ReviewType
{
    /// <summary>El arrendatario califica el vehículo y al propietario.</summary>
    GuestToVehicle = 1,

    /// <summary>El propietario califica al arrendatario.</summary>
    HostToGuest = 2,
}
