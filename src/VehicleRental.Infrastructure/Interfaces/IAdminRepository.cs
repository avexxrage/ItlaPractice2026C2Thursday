using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Interfaces;

/// <summary>Consultas del panel de administración.</summary>
public interface IAdminRepository
{
    Task<AdminStatsModel> GetStatsAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<AdminUserModel>> GetUsersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RenterVerificationModel>> GetPendingRenterVerificationsAsync(CancellationToken cancellationToken = default);

    Task<RenterVerificationModel> GetRenterVerificationAsync(int userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PendingDocumentModel>> GetPendingVehicleDocumentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpenClaimModel>> GetOpenClaimsAsync(CancellationToken cancellationToken = default);
}
