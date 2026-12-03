namespace VehicleRental.Infrastructure.Interfaces;

/// <summary>Quién puede ver un archivo privado, según el registro que lo referencia.</summary>
public sealed record FileOwnerModel(int? UserId, int? ReservationId, int? VehicleId);

public interface IFileReferenceRepository
{
    Task<FileOwnerModel?> FindOwnerAsync(string key, CancellationToken cancellationToken = default);
}
