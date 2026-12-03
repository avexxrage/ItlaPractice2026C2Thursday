using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Calificación después de un viaje completado. Cada parte deja como máximo una por reserva:
/// el arrendatario califica el vehículo y el propietario califica al arrendatario.
/// </summary>
public sealed class Review : BaseEntity
{
    public const int CommentMaxLength = 1000;
    public const int MinRating = 1;
    public const int MaxRating = 5;

    /// <summary>Días después de completar el viaje en los que se puede dejar la reseña.</summary>
    public const int ReviewWindowDays = 14;

    private Review()
    {
    }

    public int ReservationId { get; private set; }

    public Reservation? Reservation { get; private set; }

    public int VehicleId { get; private set; }

    public Vehicle? Vehicle { get; private set; }

    public ReviewType Type { get; private set; }

    /// <summary>Usuario que escribe la reseña.</summary>
    public int AuthorId { get; private set; }

    public User? Author { get; private set; }

    /// <summary>Arrendatario calificado (solo en reseñas del propietario).</summary>
    public int? SubjectUserId { get; private set; }

    public User? SubjectUser { get; private set; }

    public int Rating { get; private set; }

    public string? Comment { get; private set; }

    public static Review ByGuest(Reservation reservation, int renterId, int rating, string? comment, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        if (reservation.RenterId != renterId)
        {
            throw new DomainException("Solo el arrendatario de la reserva puede calificar el vehículo.");
        }

        return Build(reservation, ReviewType.GuestToVehicle, renterId, null, rating, comment, nowUtc);
    }

    public static Review ByHost(Reservation reservation, int hostUserId, int rating, string? comment, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        return Build(reservation, ReviewType.HostToGuest, hostUserId, reservation.RenterId, rating, comment, nowUtc);
    }

    private static Review Build(Reservation reservation, ReviewType type, int authorId, int? subjectUserId, int rating, string? comment, DateTime nowUtc)
    {
        if (reservation.Status != ReservationStatus.Completed)
        {
            throw new DomainException("Solo se pueden calificar viajes completados.");
        }

        var completedAt = reservation.CompletedAt ?? reservation.EndDate;
        if (nowUtc > completedAt.AddDays(ReviewWindowDays))
        {
            throw new DomainException($"El plazo para calificar este viaje ({ReviewWindowDays} días) ya terminó.");
        }

        if (rating is < MinRating or > MaxRating)
        {
            throw new DomainException($"La calificación debe estar entre {MinRating} y {MaxRating} estrellas.");
        }

        return new Review
        {
            ReservationId = reservation.Id,
            VehicleId = reservation.VehicleId,
            Type = type,
            AuthorId = Guard.ValidId(authorId, nameof(AuthorId)),
            SubjectUserId = subjectUserId,
            Rating = rating,
            Comment = Guard.Optional(comment, "comentario", CommentMaxLength),
        };
    }
}
