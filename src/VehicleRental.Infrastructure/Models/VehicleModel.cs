using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Infrastructure.Models;

public sealed record VehicleCreateModel
{
    /// <summary>Lo asigna el servidor según la cuenta del anfitrión; no se acepta del cliente.</summary>
    [JsonIgnore]
    public int ProviderId { get; init; }

    [Required, StringLength(50)]
    public string Brand { get; init; } = string.Empty;

    [Required, StringLength(50)]
    public string Model { get; init; } = string.Empty;

    [Range(1980, 2100)]
    public int Year { get; init; }

    [Required, StringLength(15, MinimumLength = 5)]
    public string LicensePlate { get; init; } = string.Empty;

    [Required, StringLength(30)]
    public string Color { get; init; } = string.Empty;

    public TransmissionType Transmission { get; init; }

    public FuelType FuelType { get; init; }

    public VehicleCategory Category { get; init; }

    [Range(0, int.MaxValue)]
    public int Mileage { get; init; }

    [Range(typeof(decimal), "0.01", "9999999999")]
    public decimal DailyRate { get; init; }

    [Range(typeof(decimal), "0.01", "999999999999")]
    public decimal EstimatedCommercialValue { get; init; }

    [StringLength(1000)]
    public string? Description { get; init; }

    [Range(1, 60)]
    public int Seats { get; init; } = 5;

    [StringLength(80)]
    public string? Province { get; init; }

    [StringLength(80)]
    public string? City { get; init; }

    /// <summary>Dirección exacta de entrega (privada hasta confirmar la reserva).</summary>
    [StringLength(250)]
    public string? PickupAddress { get; init; }

    public bool InstantBook { get; init; }

    [Range(0, 60)]
    public int WeeklyDiscountPercent { get; init; }

    [Range(0, 60)]
    public int MonthlyDiscountPercent { get; init; }

    /// <summary>Kilómetros incluidos por día; vacío = ilimitado.</summary>
    [Range(50, 2000)]
    public int? DailyDistanceLimitKm { get; init; }

    [Range(typeof(decimal), "0.01", "100000")]
    public decimal? ExtraKmPrice { get; init; }

    [Range(1, 90)]
    public int MinTripDays { get; init; } = 1;

    [Range(1, 90)]
    public int MaxTripDays { get; init; } = 30;

    [Range(0, 168)]
    public int AdvanceNoticeHours { get; init; } = 2;

    public bool OffersDelivery { get; init; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal? DeliveryFee { get; init; }

    [StringLength(250)]
    public string? DeliveryNotes { get; init; }

    public bool SmokingAllowed { get; init; }

    public bool PetsAllowed { get; init; }

    public bool RideshareAllowed { get; init; }

    public bool AirportDelivery { get; init; }
}

public sealed record VehicleUpdateModel
{
    [Required, StringLength(50)]
    public string Brand { get; init; } = string.Empty;

    [Required, StringLength(50)]
    public string Model { get; init; } = string.Empty;

    [Range(1980, 2100)]
    public int Year { get; init; }

    [Required, StringLength(30)]
    public string Color { get; init; } = string.Empty;

    public TransmissionType Transmission { get; init; }

    public FuelType FuelType { get; init; }

    public VehicleCategory Category { get; init; }

    [Range(0, int.MaxValue)]
    public int Mileage { get; init; }

    [Range(typeof(decimal), "0.01", "9999999999")]
    public decimal DailyRate { get; init; }

    [Range(typeof(decimal), "0.01", "999999999999")]
    public decimal EstimatedCommercialValue { get; init; }

    [StringLength(1000)]
    public string? Description { get; init; }

    [Range(1, 60)]
    public int Seats { get; init; } = 5;

    [StringLength(80)]
    public string? Province { get; init; }

    [StringLength(80)]
    public string? City { get; init; }

    /// <summary>Dirección exacta de entrega (privada hasta confirmar la reserva).</summary>
    [StringLength(250)]
    public string? PickupAddress { get; init; }

    public bool InstantBook { get; init; }

    [Range(0, 60)]
    public int WeeklyDiscountPercent { get; init; }

    [Range(0, 60)]
    public int MonthlyDiscountPercent { get; init; }

    /// <summary>Kilómetros incluidos por día; vacío = ilimitado.</summary>
    [Range(50, 2000)]
    public int? DailyDistanceLimitKm { get; init; }

    [Range(typeof(decimal), "0.01", "100000")]
    public decimal? ExtraKmPrice { get; init; }

    [Range(1, 90)]
    public int MinTripDays { get; init; } = 1;

    [Range(1, 90)]
    public int MaxTripDays { get; init; } = 30;

    [Range(0, 168)]
    public int AdvanceNoticeHours { get; init; } = 2;

    public bool OffersDelivery { get; init; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal? DeliveryFee { get; init; }

    [StringLength(250)]
    public string? DeliveryNotes { get; init; }

    public bool SmokingAllowed { get; init; }

    public bool PetsAllowed { get; init; }

    public bool RideshareAllowed { get; init; }

    public bool AirportDelivery { get; init; }
}

/// <summary>Filtros opcionales para buscar vehículos.</summary>
public sealed record VehicleFilterModel
{
    public string? Brand { get; init; }

    public VehicleCategory? Category { get; init; }

    public VehicleStatus? Status { get; init; }

    public int? ProviderId { get; init; }
}

public sealed record VehicleLocationModel
{
    [Required, StringLength(80)]
    public string Province { get; init; } = string.Empty;

    [Required, StringLength(80)]
    public string City { get; init; } = string.Empty;

    [Required, StringLength(250)]
    public string PickupAddress { get; init; } = string.Empty;
}

public sealed record VehicleModel(
    int Id,
    int ProviderId,
    ProviderType ProviderType,
    string Brand,
    string Model,
    int Year,
    string LicensePlate,
    string Color,
    TransmissionType Transmission,
    FuelType FuelType,
    VehicleCategory Category,
    int Mileage,
    decimal DailyRate,
    decimal EstimatedCommercialValue,
    string? Description,
    VehicleStatus Status,
    DateTime CreatedAt,
    int Seats = 5,
    string? Province = null,
    string? City = null,
    string? PickupAddress = null,
    string? CoverPhoto = null,
    int PhotoCount = 0,
    VehicleBookingSettingsModel? Settings = null);
