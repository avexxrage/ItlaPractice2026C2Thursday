using System.ComponentModel.DataAnnotations;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Infrastructure.Models;

/// <summary>
/// Solicitud de reserva. El precio se toma del vehículo; las fechas no se editan:
/// para cambiarlas se cancela y se crea una nueva reserva.
/// </summary>
public sealed record ReservationCreateModel
{
    [Range(1, int.MaxValue)]
    public int VehicleId { get; init; }

    [Range(1, int.MaxValue)]
    public int RenterId { get; init; }

    public DateTime StartDate { get; init; }

    public DateTime EndDate { get; init; }

    public RiskLevel RiskLevel { get; init; } = RiskLevel.Medium;
}

/// <summary>Filtros opcionales para listar reservas.</summary>
public sealed record ReservationFilterModel
{
    public int? RenterId { get; init; }

    public int? VehicleId { get; init; }

    public int? ProviderId { get; init; }

    public ReservationStatus? Status { get; init; }
}

public sealed record ReservationModel(
    int Id,
    int VehicleId,
    string VehicleDescription,
    int RenterId,
    string RenterFullName,
    int ProviderId,
    DateTime StartDate,
    DateTime EndDate,
    int RentalDays,
    decimal DailyRate,
    decimal TotalPrice,
    RiskLevel RiskLevel,
    ReservationStatus Status,
    string? CancellationReason,
    int? SecurityDepositId,
    decimal? SecurityDepositAmount,
    SecurityDepositStatus? SecurityDepositStatus,
    DateTime CreatedAt);

/// <summary>Datos que necesita el cálculo dinámico del depósito.</summary>
public sealed record ReservationDepositInputModel(
    int ReservationId,
    decimal EstimatedCommercialValue,
    VehicleCategory Category,
    int RentalDays,
    RiskLevel RiskLevel);

/// <summary>Quién participa en una reserva (para comprobar permisos).</summary>
public sealed record ReservationParticipantsModel(int ReservationId, int RenterId, int ProviderId, int? ProviderUserId, int VehicleId);

/// <summary>Historial del arrendatario usado para estimar el nivel de riesgo.</summary>
public sealed record RenterHistoryModel(int CompletedReservations, int AcceptedClaims, int CancelledReservations);

/// <summary>Fila de listado de reservas (mis viajes / reservas de mis vehículos).</summary>
public sealed record ReservationSummaryModel(
    int Id,
    int VehicleId,
    string VehicleTitle,
    string? CoverPhoto,
    string? City,
    DateTime StartDate,
    DateTime EndDate,
    int RentalDays,
    decimal TotalPrice,
    ReservationStatus Status,
    SecurityDepositStatus? DepositStatus,
    string CounterpartName,
    bool HasMyReview,
    DateTime CreatedAt);

public sealed record ContactModel(string Name, string? PhoneNumber, string? Email);

/// <summary>Detalle completo de una reserva. La API decide qué partes mostrar según quién consulta.</summary>
public sealed record ReservationDetailModel(
    int Id,
    ReservationStatus Status,
    DateTime StartDate,
    DateTime EndDate,
    int RentalDays,
    decimal DailyRate,
    decimal TotalPrice,
    RiskLevel RiskLevel,
    string? CancellationReason,
    DateTime CreatedAt,
    int VehicleId,
    string VehicleTitle,
    string LicensePlate,
    string? CoverPhoto,
    string? Province,
    string? City,
    string? PickupAddress,
    int RenterId,
    ContactModel Renter,
    int ProviderId,
    int? ProviderUserId,
    ContactModel Provider,
    SecurityDepositModel? Deposit,
    IReadOnlyList<VehicleInspectionModel> Inspections,
    IReadOnlyList<DamageClaimModel> DamageClaims,
    ReviewModel? GuestReview,
    ReviewModel? HostReview,
    ReservationPriceModel Price,
    bool DeliveryRequested,
    string? DeliveryAddress,
    bool InstantBooked,
    ReservationParty? CancelledBy,
    DateTime? CancelledAt,
    bool LateCancellation,
    DateTime? ConfirmedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    bool FreeCancellationNow);

public sealed record ReservationPriceModel(
    decimal Subtotal,
    decimal Discount,
    decimal DeliveryFee,
    decimal Total,
    int? IncludedKm,
    decimal? ExtraKmPrice,
    int ExtraKilometers,
    decimal ExtraKmCharge);

/// <summary>Solicitud de reserva desde la app (el arrendatario es el usuario autenticado).</summary>
public sealed record ReservationRequestModel(int VehicleId, int RenterId, DateTime StartDate, DateTime EndDate, bool Delivery, string? DeliveryAddress);

public sealed record QuoteResultModel(
    PriceQuote Quote,
    bool Available,
    string? UnavailableReason,
    decimal EstimatedCommercialValue,
    VehicleCategory Category,
    bool InstantBook);

public sealed record HostEarningsModel(decimal TotalEarned, decimal EarnedThisMonth, decimal Upcoming, int CompletedTrips);
