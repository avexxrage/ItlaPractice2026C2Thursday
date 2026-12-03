using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Interfaces;

/// <summary>Consultas públicas: búsqueda, detalle, calendario y reseñas de vehículos publicados.</summary>
public interface ICatalogRepository
{
    Task<PagedResult<VehicleCardModel>> SearchAsync(VehicleSearchFilter filter, CancellationToken cancellationToken = default);

    /// <param name="includeUnpublished">true para el propietario o un administrador.</param>
    Task<VehicleDetailModel> GetDetailAsync(int vehicleId, bool includeUnpublished, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BusyRangeModel>> GetBusyRangesAsync(int vehicleId, DateTime from, DateTime to, CancellationToken cancellationToken = default);

    Task<PagedResult<ReviewModel>> GetReviewsAsync(int vehicleId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetProvincesAsync(CancellationToken cancellationToken = default);
}
