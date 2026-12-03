namespace VehicleRental.Infrastructure.Models;

public sealed record MessageModel(int Id, int ReservationId, int SenderId, string SenderName, string Body, DateTime SentAt, DateTime? ReadAt);

public sealed record NotificationModel(int Id, string Title, string Body, string? Link, DateTime CreatedAt, DateTime? ReadAt);

public sealed record InboxSummaryModel(int UnreadNotifications, int UnreadMessages);
