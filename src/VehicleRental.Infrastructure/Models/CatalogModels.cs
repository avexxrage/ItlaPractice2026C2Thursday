using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Infrastructure.Models;

public enum VehicleSortOption
{
    Recommended = 0,
    PriceAscending = 1,
    PriceDescending = 2,
    Newest = 3,
    TopRated = 4,
}

/// <summary>Filtros de la búsqueda pública de vehículos.</summary>
public sealed record VehicleSearchFilter
{
    public string? Query { get; init; }
    public string? Province { get; init; }
    public string? City { get; init; }
    public VehicleCategory? Category { get; init; }
    public TransmissionType? Transmission { get; init; }
    public FuelType? FuelType { get; init; }
    public int? MinSeats { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }

    /// <summary>Si se indican ambas fechas, se excluyen los vehículos ocupados o bloqueados en ese rango.</summary>
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }

    public bool InstantBookOnly { get; init; }

    /// <summary>Restringe la búsqueda a estos vehículos (por ejemplo, los favoritos del usuario).</summary>
    public int[]? VehicleIds { get; init; }
    public bool DeliveryOnly { get; init; }
    public bool AirportDeliveryOnly { get; init; }
    public bool RideshareOnly { get; init; }

    public VehicleSortOption Sort { get; init; } = VehicleSortOption.Recommended;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

/// <summary>Tarjeta de vehículo para la búsqueda (sin placa ni dirección exacta).</summary>
public sealed record VehicleCardModel(
    int Id,
    string Brand,
    string Model,
    int Year,
    VehicleCategory Category,
    TransmissionType Transmission,
    FuelType FuelType,
    int Seats,
    decimal DailyRate,
    string? Province,
    string? City,
    string? CoverPhoto,
    double? AverageRating,
    int ReviewCount,
    ProviderType ProviderType,
    string ProviderDisplayName,
    bool InstantBook,
    bool OffersDelivery,
    int? DailyDistanceLimitKm,
    int WeeklyDiscountPercent,
    int MonthlyDiscountPercent,
    bool RideshareAllowed,
    bool AirportDelivery);

public sealed record VehicleBookingSettingsModel(
    bool InstantBook,
    int WeeklyDiscountPercent,
    int MonthlyDiscountPercent,
    int? DailyDistanceLimitKm,
    decimal? ExtraKmPrice,
    int MinTripDays,
    int MaxTripDays,
    int AdvanceNoticeHours,
    bool OffersDelivery,
    decimal? DeliveryFee,
    string? DeliveryNotes,
    bool SmokingAllowed,
    bool PetsAllowed,
    bool RideshareAllowed,
    bool AirportDelivery);

public sealed record VehicleDetailModel(
    int Id,
    string Brand,
    string Model,
    int Year,
    string Color,
    VehicleCategory Category,
    TransmissionType Transmission,
    FuelType FuelType,
    int Seats,
    int Mileage,
    decimal DailyRate,
    decimal EstimatedCommercialValue,
    string? Description,
    string? Province,
    string? City,
    VehicleStatus Status,
    IReadOnlyList<VehiclePhotoModel> Photos,
    double? AverageRating,
    int ReviewCount,
    int ProviderId,
    ProviderType ProviderType,
    string ProviderDisplayName,
    bool ProviderVerified,
    DateTime ProviderSince,
    int? ProviderUserId,
    VehicleBookingSettingsModel Settings,
    int HostCompletedTrips);

public sealed record VehiclePhotoModel(int Id, string FileReference, int SortOrder);

/// <summary>Rango ocupado del calendario (reserva activa o bloqueo del propietario).</summary>
public sealed record BusyRangeModel(DateTime StartDate, DateTime EndDate);

public sealed record ReviewModel(
    int Id,
    int ReservationId,
    int VehicleId,
    string RenterDisplayName,
    int Rating,
    string? Comment,
    DateTime CreatedAt);

/// <summary>Reputación del arrendatario que ve el propietario antes de aceptar una solicitud.</summary>
public sealed record GuestReputationModel(double? AverageRating, int ReviewCount, int CompletedTrips);
