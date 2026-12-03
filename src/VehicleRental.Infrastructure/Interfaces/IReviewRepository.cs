using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Interfaces;

public interface IReviewRepository
{
    /// <summary>El arrendatario califica el vehículo.</summary>
    Task<ReviewModel> CreateGuestReviewAsync(int reservationId, int renterId, int rating, string? comment, CancellationToken cancellationToken = default);

    /// <summary>El propietario califica al arrendatario.</summary>
    Task<ReviewModel> CreateHostReviewAsync(int reservationId, int hostUserId, int rating, string? comment, CancellationToken cancellationToken = default);

    /// <summary>Reputación del arrendatario según los propietarios.</summary>
    Task<GuestReputationModel> GetGuestReputationAsync(int userId, CancellationToken cancellationToken = default);
}
