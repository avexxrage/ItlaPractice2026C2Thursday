using VehicleRental.Domain.Core;

namespace VehicleRental.Domain.Entities;

/// <summary>Mensaje del chat de una reserva entre el arrendatario y el propietario.</summary>
public sealed class ReservationMessage : BaseEntity
{
    public const int BodyMaxLength = 2000;

    private ReservationMessage()
    {
    }

    public ReservationMessage(int reservationId, int senderId, string body)
    {
        ReservationId = Guard.ValidId(reservationId, nameof(ReservationId));
        SenderId = Guard.ValidId(senderId, nameof(SenderId));
        Body = Guard.NotEmpty(body, "mensaje", BodyMaxLength);
        SentAt = DateTime.UtcNow;
    }

    public int ReservationId { get; private set; }

    public Reservation? Reservation { get; private set; }

    public int SenderId { get; private set; }

    public User? Sender { get; private set; }

    public string Body { get; private set; } = string.Empty;

    public DateTime SentAt { get; private set; }

    public DateTime? ReadAt { get; private set; }

    public void MarkRead() => ReadAt ??= DateTime.UtcNow;
}
