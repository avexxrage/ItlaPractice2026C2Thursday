namespace VehicleRental.Infrastructure.Exceptions;

/// <summary>
/// No existe un registro con el identificador solicitado.
/// </summary>
public sealed class EntityNotFoundException : PersistenceException
{
    public EntityNotFoundException(string entityName, int id)
        : base($"No se encontró {FriendlyName(entityName)}.")
    {
        EntityName = entityName;
        EntityId = id;
    }

    public string EntityName { get; }

    public int EntityId { get; }

    private static string FriendlyName(string entityName) => entityName switch
    {
        "User" => "el usuario",
        "Company" => "la empresa",
        "Provider" => "el proveedor",
        "Vehicle" => "el vehículo",
        "VehiclePhoto" => "la foto",
        "VehicleDocument" => "el documento",
        "VehicleAvailability" => "el período de disponibilidad",
        "Reservation" => "la reserva",
        "SecurityDeposit" => "el depósito",
        "VehicleInspection" => "la inspección",
        "InspectionEvidence" => "la evidencia",
        "DamageClaim" => "la reclamación",
        "Review" => "la reseña",
        _ => "el registro",
    };
}
