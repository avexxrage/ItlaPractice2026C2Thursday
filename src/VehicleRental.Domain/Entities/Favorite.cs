using VehicleRental.Domain.Core;

namespace VehicleRental.Domain.Entities;

/// <summary>Vehículo guardado por un usuario.</summary>
public sealed class Favorite : BaseEntity
{
    private Favorite()
    {
    }

    public Favorite(int userId, int vehicleId)
    {
        UserId = Guard.ValidId(userId, nameof(UserId));
        VehicleId = Guard.ValidId(vehicleId, nameof(VehicleId));
    }

    public int UserId { get; private set; }

    public User? User { get; private set; }

    public int VehicleId { get; private set; }

    public Vehicle? Vehicle { get; private set; }
}
