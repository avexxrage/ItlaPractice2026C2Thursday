namespace VehicleRental.Infrastructure.Exceptions;

public sealed class ReservationException : PersistenceException
{
    public ReservationException(string message)
        : base(message)
    {
    }

    public static ReservationException RenterNotAllowed(int renterId)
        => new("Tu cuenta aún no está verificada para alquilar. Envía tu licencia y tu documento de identidad desde tu perfil.");

    public static ReservationException VehicleNotAvailable(int vehicleId)
        => new("El vehículo no está disponible en las fechas seleccionadas.");

    public static ReservationException OverlappingReservation(int vehicleId)
        => new("El vehículo ya tiene una reserva en esas fechas. Prueba con otras fechas.");

    public static ReservationException OwnVehicle()
        => new("No puedes reservar tu propio vehículo.");
}
