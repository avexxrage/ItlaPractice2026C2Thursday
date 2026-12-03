using VehicleRental.Domain.Core;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Persona que ayuda a administrar la flota de un proveedor (por ejemplo, un empleado de un Rent a Car).
/// Puede gestionar vehículos y reservas, pero no el equipo ni los datos de la empresa.
/// </summary>
public sealed class ProviderMember : BaseEntity
{
    public const int MaxMembersPerProvider = 10;

    private ProviderMember()
    {
    }

    public ProviderMember(int providerId, int userId)
    {
        ProviderId = Guard.ValidId(providerId, nameof(ProviderId));
        UserId = Guard.ValidId(userId, nameof(UserId));
    }

    public int ProviderId { get; private set; }

    public Provider? Provider { get; private set; }

    public int UserId { get; private set; }

    public User? User { get; private set; }
}
