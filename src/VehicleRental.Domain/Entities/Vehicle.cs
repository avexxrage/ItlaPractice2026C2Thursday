using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Vehículo publicado por un proveedor (particular o empresa).
/// </summary>
public sealed class Vehicle : BaseEntity
{
    public const int BrandMaxLength = 50;
    public const int ModelMaxLength = 50;
    public const int LicensePlateMaxLength = 10;
    public const int ColorMaxLength = 30;
    public const int DescriptionMaxLength = 1000;
    public const int MinYear = 1980;

    public const int LocationMaxLength = 80;
    public const int PickupAddressMaxLength = 250;
    public const int MaxPhotos = 10;
    public const int MinSeats = 1;
    public const int MaxSeats = 60;

    private readonly List<VehicleDocument> _documents = new();
    private readonly List<VehiclePhoto> _photos = new();
    private readonly List<VehicleAvailability> _availabilities = new();
    private readonly List<Reservation> _reservations = new();

    private Vehicle()
    {
    }

    public Vehicle(
        int providerId,
        string brand,
        string model,
        int year,
        string licensePlate,
        string color,
        TransmissionType transmission,
        FuelType fuelType,
        VehicleCategory category,
        int mileage,
        decimal dailyRate,
        decimal estimatedCommercialValue,
        string? description)
    {
        ProviderId = Guard.ValidId(providerId, nameof(ProviderId));
        LicensePlate = NormalizePlate(licensePlate);
        Mileage = Guard.NotNegative(mileage, nameof(Mileage));
        UpdateDetails(brand, model, year, color, transmission, fuelType, category, dailyRate, estimatedCommercialValue, description);
        Status = VehicleStatus.Draft;
    }

    public int ProviderId { get; private set; }

    public Provider? Provider { get; private set; }

    public string Brand { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public int Year { get; private set; }

    /// <summary>Placa / matrícula. Única en la plataforma.</summary>
    public string LicensePlate { get; private set; } = string.Empty;

    public string Color { get; private set; } = string.Empty;

    public TransmissionType Transmission { get; private set; }

    public FuelType FuelType { get; private set; }

    public VehicleCategory Category { get; private set; }

    public int Mileage { get; private set; }

    /// <summary>Precio de alquiler por día.</summary>
    public decimal DailyRate { get; private set; }

    public decimal EstimatedCommercialValue { get; private set; }

    public string? Description { get; private set; }

    public VehicleStatus Status { get; private set; }

    public int Seats { get; private set; } = 5;

    /// <summary>Provincia donde se entrega el vehículo (visible en la búsqueda).</summary>
    public string? Province { get; private set; }

    /// <summary>Ciudad o sector de entrega (visible en la búsqueda).</summary>
    public string? City { get; private set; }

    /// <summary>Dirección exacta de entrega. Solo se comparte con el arrendatario tras confirmar la reserva.</summary>
    public string? PickupAddress { get; private set; }

    public IReadOnlyCollection<VehiclePhoto> Photos => _photos;

    /// <summary>Si es true, las reservas se confirman al instante sin esperar al propietario.</summary>
    public bool InstantBook { get; private set; }

    /// <summary>Descuento (%) para viajes de 7 días o más.</summary>
    public int WeeklyDiscountPercent { get; private set; }

    /// <summary>Descuento (%) para viajes de 30 días o más.</summary>
    public int MonthlyDiscountPercent { get; private set; }

    /// <summary>Kilómetros incluidos por día. null = kilometraje ilimitado.</summary>
    public int? DailyDistanceLimitKm { get; private set; }

    /// <summary>Precio por kilómetro adicional cuando hay límite.</summary>
    public decimal? ExtraKmPrice { get; private set; }

    public int MinTripDays { get; private set; } = 1;

    public int MaxTripDays { get; private set; } = 30;

    /// <summary>Horas de antelación mínimas entre la reserva y el inicio del viaje.</summary>
    public int AdvanceNoticeHours { get; private set; } = 2;

    public bool OffersDelivery { get; private set; }

    public decimal? DeliveryFee { get; private set; }

    public string? DeliveryNotes { get; private set; }

    public bool SmokingAllowed { get; private set; }

    public bool PetsAllowed { get; private set; }

    /// <summary>El propietario permite usar el vehículo en plataformas de transporte (Uber, InDrive...).</summary>
    public bool RideshareAllowed { get; private set; }

    /// <summary>El propietario entrega en aeropuertos (además de su dirección o la del arrendatario).</summary>
    public bool AirportDelivery { get; private set; }

    public bool HasLocation => !string.IsNullOrWhiteSpace(Province) && !string.IsNullOrWhiteSpace(City);

    public IReadOnlyCollection<VehicleDocument> Documents => _documents;

    public IReadOnlyCollection<VehicleAvailability> Availabilities => _availabilities;

    public IReadOnlyCollection<Reservation> Reservations => _reservations;

    public void UpdateDetails(
        string brand,
        string model,
        int year,
        string color,
        TransmissionType transmission,
        FuelType fuelType,
        VehicleCategory category,
        decimal dailyRate,
        decimal estimatedCommercialValue,
        string? description)
    {
        var maxYear = DateTime.UtcNow.Year + 1;
        if (year < MinYear || year > maxYear)
        {
            throw new DomainException($"El año del vehículo debe estar entre {MinYear} y {maxYear}.");
        }

        Brand = Guard.NotEmpty(brand, nameof(Brand), BrandMaxLength);
        Model = Guard.NotEmpty(model, nameof(Model), ModelMaxLength);
        Year = year;
        Color = Guard.NotEmpty(color, nameof(Color), ColorMaxLength);
        Transmission = Guard.Defined(transmission, nameof(Transmission));
        FuelType = Guard.Defined(fuelType, nameof(FuelType));
        Category = Guard.Defined(category, nameof(Category));
        DailyRate = Guard.Positive(dailyRate, "precio de alquiler");
        EstimatedCommercialValue = Guard.Positive(estimatedCommercialValue, "valor comercial estimado");
        Description = Guard.Optional(description, nameof(Description), DescriptionMaxLength);
    }

    /// <summary>El kilometraje solo puede aumentar.</summary>
    public void UpdateMileage(int mileage)
    {
        if (mileage < Mileage)
        {
            throw new DomainException("El kilometraje no puede ser menor que el registrado.");
        }

        Mileage = mileage;
    }

    public void Publish(bool providerVerified)
    {
        if (!providerVerified)
        {
            throw new DomainException("El proveedor debe estar verificado para publicar vehículos.");
        }

        if (Status == VehicleStatus.Active)
        {
            throw new DomainException("El vehículo ya está publicado.");
        }

        Status = VehicleStatus.Active;
    }

    public void SetLocation(string province, string city, string pickupAddress)
    {
        Province = Guard.NotEmpty(province, "provincia", LocationMaxLength);
        City = Guard.NotEmpty(city, "ciudad", LocationMaxLength);
        PickupAddress = Guard.NotEmpty(pickupAddress, "dirección de entrega", PickupAddressMaxLength);
    }

    public const int DeliveryNotesMaxLength = 250;
    public const int MaxDiscountPercent = 60;
    public const int MaxTripDaysLimit = 90;
    public const int MaxAdvanceNoticeHours = 168;

    /// <summary>Condiciones de reserva que decide el propietario.</summary>
    public void SetBookingSettings(
        bool instantBook,
        int weeklyDiscountPercent,
        int monthlyDiscountPercent,
        int? dailyDistanceLimitKm,
        decimal? extraKmPrice,
        int minTripDays,
        int maxTripDays,
        int advanceNoticeHours,
        bool offersDelivery,
        decimal? deliveryFee,
        string? deliveryNotes,
        bool smokingAllowed,
        bool petsAllowed,
        bool rideshareAllowed = false,
        bool airportDelivery = false)
    {
        if (weeklyDiscountPercent is < 0 or > MaxDiscountPercent || monthlyDiscountPercent is < 0 or > MaxDiscountPercent)
        {
            throw new DomainException($"Los descuentos deben estar entre 0 % y {MaxDiscountPercent} %.");
        }

        if (dailyDistanceLimitKm is not null && dailyDistanceLimitKm < 50)
        {
            throw new DomainException("Si limitas el kilometraje, incluye al menos 50 km por día.");
        }

        if (dailyDistanceLimitKm is not null && (extraKmPrice is null || extraKmPrice <= 0))
        {
            throw new DomainException("Indica el precio por kilómetro adicional.");
        }

        if (minTripDays < 1 || maxTripDays > MaxTripDaysLimit || minTripDays > maxTripDays)
        {
            throw new DomainException($"La duración del viaje debe estar entre 1 y {MaxTripDaysLimit} días, y el mínimo no puede superar al máximo.");
        }

        if (advanceNoticeHours is < 0 or > MaxAdvanceNoticeHours)
        {
            throw new DomainException($"La antelación debe estar entre 0 y {MaxAdvanceNoticeHours} horas.");
        }

        if (offersDelivery && deliveryFee is < 0)
        {
            throw new DomainException("La tarifa de entrega no puede ser negativa.");
        }

        InstantBook = instantBook;
        WeeklyDiscountPercent = weeklyDiscountPercent;
        MonthlyDiscountPercent = monthlyDiscountPercent;
        DailyDistanceLimitKm = dailyDistanceLimitKm;
        ExtraKmPrice = dailyDistanceLimitKm is null ? null : extraKmPrice;
        MinTripDays = minTripDays;
        MaxTripDays = maxTripDays;
        AdvanceNoticeHours = advanceNoticeHours;
        OffersDelivery = offersDelivery;
        DeliveryFee = offersDelivery ? deliveryFee ?? 0 : null;
        DeliveryNotes = offersDelivery ? Guard.Optional(deliveryNotes, "notas de entrega", DeliveryNotesMaxLength) : null;
        SmokingAllowed = smokingAllowed;
        PetsAllowed = petsAllowed;
        RideshareAllowed = rideshareAllowed;
        AirportDelivery = offersDelivery && airportDelivery;
    }

    public void SetSeats(int seats)
    {
        if (seats is < MinSeats or > MaxSeats)
        {
            throw new DomainException($"La cantidad de asientos debe estar entre {MinSeats} y {MaxSeats}.");
        }

        Seats = seats;
    }

    public VehiclePhoto AddPhoto(string fileReference)
    {
        if (_photos.Count >= MaxPhotos)
        {
            throw new DomainException($"Un vehículo puede tener como máximo {MaxPhotos} fotos.");
        }

        var nextOrder = _photos.Count == 0 ? 0 : _photos.Max(p => p.SortOrder) + 1;
        var photo = new VehiclePhoto(this, fileReference, nextOrder);
        _photos.Add(photo);
        return photo;
    }

    /// <summary>Pone la foto indicada como portada (primera posición).</summary>
    public void SetCoverPhoto(int photoId)
    {
        var cover = _photos.FirstOrDefault(p => p.Id == photoId)
            ?? throw new DomainException("La foto no pertenece al vehículo.");
        var order = 1;
        foreach (var photo in _photos.Where(p => p.Id != photoId).OrderBy(p => p.SortOrder))
        {
            photo.MoveTo(order++);
        }

        cover.MoveTo(0);
    }

    public void RemovePhoto(int photoId)
    {
        var photo = _photos.FirstOrDefault(p => p.Id == photoId)
            ?? throw new DomainException("La foto no pertenece al vehículo.");
        if (Status == VehicleStatus.Active && _photos.Count == 1)
        {
            throw new DomainException("Un vehículo publicado debe tener al menos una foto.");
        }

        _photos.Remove(photo);
    }

    /// <summary>Requisitos para mostrar el vehículo en la búsqueda.</summary>
    public void EnsureReadyToPublish()
    {
        if (!HasLocation)
        {
            throw new DomainException("Indica la provincia, la ciudad y la dirección de entrega antes de publicar.");
        }

        if (_photos.Count == 0)
        {
            throw new DomainException("Agrega al menos una foto antes de publicar.");
        }
    }

    public void Deactivate() => Status = VehicleStatus.Inactive;

    public void SendToMaintenance() => Status = VehicleStatus.UnderMaintenance;

    private static string NormalizePlate(string licensePlate)
    {
        var plate = Guard.NotEmpty(licensePlate, nameof(LicensePlate), 15)
            .Replace("-", string.Empty)
            .Replace(" ", string.Empty)
            .ToUpperInvariant();

        if (plate.Length is < 5 or > LicensePlateMaxLength || !plate.All(char.IsLetterOrDigit))
        {
            throw new DomainException("La placa debe tener entre 5 y 10 caracteres alfanuméricos.");
        }

        return plate;
    }
}
