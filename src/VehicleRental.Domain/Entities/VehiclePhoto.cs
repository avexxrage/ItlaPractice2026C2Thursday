using VehicleRental.Domain.Core;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Foto pública de un vehículo. La de menor <see cref="SortOrder"/> es la portada.
/// </summary>
public sealed class VehiclePhoto : BaseEntity
{
    public const int FileReferenceMaxLength = 500;

    private VehiclePhoto()
    {
    }

    internal VehiclePhoto(Vehicle vehicle, string fileReference, int sortOrder)
    {
        Vehicle = vehicle;
        VehicleId = vehicle.Id;
        FileReference = Guard.NotEmpty(fileReference, "archivo de la foto", FileReferenceMaxLength);
        SortOrder = sortOrder;
    }

    public int VehicleId { get; private set; }

    public Vehicle? Vehicle { get; private set; }

    public string FileReference { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }

    internal void MoveTo(int sortOrder) => SortOrder = sortOrder;
}
