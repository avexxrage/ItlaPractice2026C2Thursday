using System.ComponentModel.DataAnnotations;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Contracts;

public sealed record CreateReservationRequest
{
    [Range(1, int.MaxValue)]
    public int VehicleId { get; init; }

    public DateTime StartDate { get; init; }

    public DateTime EndDate { get; init; }

    public bool Delivery { get; init; }

    [StringLength(250)]
    public string? DeliveryAddress { get; init; }
}

public sealed record QuoteResponse(
    PriceQuote Price,
    decimal EstimatedDeposit,
    bool Available,
    string? UnavailableReason,
    bool InstantBook,
    DateTime FreeCancellationUntil);

public sealed record ReasonRequest
{
    [Required(ErrorMessage = "Escribe el motivo."), StringLength(500, MinimumLength = 3, ErrorMessage = "Escribe un motivo un poco más detallado.")]
    public string Reason { get; init; } = string.Empty;
}

public sealed record ReviewRequest
{
    [Range(1, 5, ErrorMessage = "Elige entre 1 y 5 estrellas.")]
    public int Rating { get; init; }

    [StringLength(1000)]
    public string? Comment { get; init; }
}

public sealed record MessageRequest
{
    [Required(ErrorMessage = "Escribe un mensaje."), StringLength(2000)]
    public string Body { get; init; } = string.Empty;
}

/// <summary>Vista de una reserva para quien la consulta (arrendatario, propietario o administrador).</summary>
public sealed record ReservationView(
    int Id,
    string Role,
    ReservationStatus Status,
    DateTime StartDate,
    DateTime EndDate,
    int RentalDays,
    decimal DailyRate,
    ReservationPriceModel Price,
    string? CancellationReason,
    ReservationParty? CancelledBy,
    DateTime? CancelledAt,
    bool LateCancellation,
    bool FreeCancellationNow,
    bool InstantBooked,
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    int VehicleId,
    string VehicleTitle,
    string? LicensePlate,
    string? CoverPhoto,
    string? Province,
    string? City,
    string? PickupAddress,
    bool DeliveryRequested,
    string? DeliveryAddress,
    ContactModel Renter,
    GuestReputationModel? RenterReputation,
    ContactModel Host,
    SecurityDepositModel? Deposit,
    IReadOnlyList<VehicleInspectionModel> Inspections,
    IReadOnlyList<DamageClaimModel> DamageClaims,
    ReviewModel? GuestReview,
    ReviewModel? HostReview,
    IReadOnlyList<string> AvailableActions);
