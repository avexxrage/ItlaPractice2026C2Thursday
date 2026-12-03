using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Interfaces;

/// <summary>Chat de reservas, notificaciones dentro de la app y favoritos.</summary>
public interface ICommunicationRepository
{
    Task<IReadOnlyList<MessageModel>> GetMessagesAsync(int reservationId, int? afterId, CancellationToken cancellationToken = default);

    Task<MessageModel> AddMessageAsync(int reservationId, int senderId, string body, CancellationToken cancellationToken = default);

    /// <summary>Marca como leídos los mensajes que recibió el usuario en esa reserva.</summary>
    Task MarkMessagesReadAsync(int reservationId, int readerId, CancellationToken cancellationToken = default);

    Task NotifyAsync(int userId, string title, string body, string? link, CancellationToken cancellationToken = default);

    Task<PagedResult<NotificationModel>> GetNotificationsAsync(int userId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task MarkNotificationsReadAsync(int userId, int? notificationId, CancellationToken cancellationToken = default);

    Task<InboxSummaryModel> GetInboxSummaryAsync(int userId, CancellationToken cancellationToken = default);

    Task<bool> ToggleFavoriteAsync(int userId, int vehicleId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> GetFavoriteIdsAsync(int userId, CancellationToken cancellationToken = default);
}
