using Microsoft.EntityFrameworkCore;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class FileReferenceRepository : IFileReferenceRepository
{
    private readonly VehicleRentalContext _context;

    public FileReferenceRepository(VehicleRentalContext context) => _context = context;

    public async Task<FileOwnerModel?> FindOwnerAsync(string key, CancellationToken cancellationToken = default)
    {
        if (key.StartsWith("users/", StringComparison.Ordinal))
        {
            var userId = await _context.Users.AsNoTracking()
                .Where(u => u.IdentityDocumentFile == key || u.DriverLicenseFile == key)
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync(cancellationToken);
            return userId is null ? null : new FileOwnerModel(userId, null, null);
        }

        if (key.StartsWith("inspections/", StringComparison.Ordinal))
        {
            var reservationId = await _context.InspectionEvidences.AsNoTracking()
                .Where(e => e.FileReference == key)
                .Select(e => (int?)e.VehicleInspection!.ReservationId)
                .FirstOrDefaultAsync(cancellationToken);
            return reservationId is null ? null : new FileOwnerModel(null, reservationId, null);
        }

        if (key.StartsWith("documents/", StringComparison.Ordinal))
        {
            var vehicleId = await _context.VehicleDocuments.AsNoTracking()
                .Where(d => d.FileReference == key)
                .Select(d => (int?)d.VehicleId)
                .FirstOrDefaultAsync(cancellationToken);
            return vehicleId is null ? null : new FileOwnerModel(null, null, vehicleId);
        }

        return null;
    }
}
