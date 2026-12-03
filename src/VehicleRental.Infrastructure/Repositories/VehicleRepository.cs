using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Core;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class VehicleRepository : BaseRepository<Vehicle>, IVehicleRepository
{
    public VehicleRepository(VehicleRentalContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<VehicleModel>> GetModelsAsync(VehicleFilterModel filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = Entities.AsNoTracking().Include(v => v.Provider).Include(v => v.Photos).AsSplitQuery().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Brand))
        {
            query = query.Where(v => EF.Functions.Like(v.Brand, $"%{filter.Brand.Trim()}%"));
        }

        if (filter.Category is not null)
        {
            query = query.Where(v => v.Category == filter.Category);
        }

        if (filter.Status is not null)
        {
            query = query.Where(v => v.Status == filter.Status);
        }

        if (filter.ProviderId is not null)
        {
            query = query.Where(v => v.ProviderId == filter.ProviderId);
        }

        var vehicles = await query.OrderBy(v => v.Brand).ThenBy(v => v.Model).ToListAsync(cancellationToken);
        return vehicles.Select(ToModel).ToList();
    }

    public async Task<VehicleModel> GetModelByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var vehicle = await Entities.AsNoTracking()
            .Include(v => v.Provider)
            .Include(v => v.Photos)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), id);

        return ToModel(vehicle);
    }

    public async Task<VehicleModel> CreateAsync(VehicleCreateModel model, CancellationToken cancellationToken = default)
    {
        await EnsureExistsAsync<Provider>(model.ProviderId, cancellationToken);

        var vehicle = new Vehicle(
            model.ProviderId,
            model.Brand,
            model.Model,
            model.Year,
            model.LicensePlate,
            model.Color,
            model.Transmission,
            model.FuelType,
            model.Category,
            model.Mileage,
            model.DailyRate,
            model.EstimatedCommercialValue,
            model.Description);
        vehicle.SetBookingSettings(
            model.InstantBook,
            model.WeeklyDiscountPercent,
            model.MonthlyDiscountPercent,
            model.DailyDistanceLimitKm,
            model.ExtraKmPrice,
            model.MinTripDays,
            model.MaxTripDays,
            model.AdvanceNoticeHours,
            model.OffersDelivery,
            model.DeliveryFee,
            model.DeliveryNotes,
            model.SmokingAllowed,
            model.PetsAllowed,
            model.RideshareAllowed,
            model.AirportDelivery);
        vehicle.SetSeats(model.Seats);
        if (!string.IsNullOrWhiteSpace(model.Province) || !string.IsNullOrWhiteSpace(model.City) || !string.IsNullOrWhiteSpace(model.PickupAddress))
        {
            vehicle.SetLocation(model.Province ?? string.Empty, model.City ?? string.Empty, model.PickupAddress ?? string.Empty);
        }

        if (await Entities.AnyAsync(v => v.LicensePlate == vehicle.LicensePlate, cancellationToken))
        {
            throw VehicleException.DuplicatePlate(vehicle.LicensePlate);
        }

        await AddAsync(vehicle, cancellationToken);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(vehicle.Id, cancellationToken);
    }

    public async Task<VehicleModel> UpdateAsync(int id, VehicleUpdateModel model, CancellationToken cancellationToken = default)
    {
        var vehicle = await GetRequiredAsync(id, cancellationToken);

        vehicle.UpdateDetails(
            model.Brand,
            model.Model,
            model.Year,
            model.Color,
            model.Transmission,
            model.FuelType,
            model.Category,
            model.DailyRate,
            model.EstimatedCommercialValue,
            model.Description);
        vehicle.UpdateMileage(model.Mileage);
        vehicle.SetBookingSettings(
            model.InstantBook,
            model.WeeklyDiscountPercent,
            model.MonthlyDiscountPercent,
            model.DailyDistanceLimitKm,
            model.ExtraKmPrice,
            model.MinTripDays,
            model.MaxTripDays,
            model.AdvanceNoticeHours,
            model.OffersDelivery,
            model.DeliveryFee,
            model.DeliveryNotes,
            model.SmokingAllowed,
            model.PetsAllowed,
            model.RideshareAllowed,
            model.AirportDelivery);
        vehicle.SetSeats(model.Seats);
        if (!string.IsNullOrWhiteSpace(model.Province) || !string.IsNullOrWhiteSpace(model.City) || !string.IsNullOrWhiteSpace(model.PickupAddress))
        {
            vehicle.SetLocation(model.Province ?? string.Empty, model.City ?? string.Empty, model.PickupAddress ?? string.Empty);
        }

        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var vehicle = await GetRequiredAsync(id, cancellationToken);

        if (await Context.Reservations.AnyAsync(r => r.VehicleId == id, cancellationToken))
        {
            throw VehicleException.HasReservations(id);
        }

        Remove(vehicle);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task<VehicleModel> PublishAsync(int id, CancellationToken cancellationToken = default)
    {
        var vehicle = await Entities.Include(v => v.Provider).Include(v => v.Photos).FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), id);

        vehicle.EnsureReadyToPublish();
        vehicle.Publish(providerVerified: vehicle.Provider?.CanPublishVehicles == true);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public Task<VehicleModel> DeactivateAsync(int id, CancellationToken cancellationToken = default)
        => ChangeAsync(id, v => v.Deactivate(), cancellationToken);

    public Task<VehicleModel> SendToMaintenanceAsync(int id, CancellationToken cancellationToken = default)
        => ChangeAsync(id, v => v.SendToMaintenance(), cancellationToken);

    public async Task<VehicleModel> SetLocationAsync(int id, VehicleLocationModel model, CancellationToken cancellationToken = default)
    {
        var vehicle = await GetRequiredAsync(id, cancellationToken);
        vehicle.SetLocation(model.Province, model.City, model.PickupAddress);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public async Task<VehiclePhotoModel> AddPhotoAsync(int id, string fileReference, CancellationToken cancellationToken = default)
    {
        var vehicle = await Entities.Include(v => v.Photos).FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), id);
        var photo = vehicle.AddPhoto(fileReference);
        await SaveChangesAsync(cancellationToken);
        return new VehiclePhotoModel(photo.Id, photo.FileReference, photo.SortOrder);
    }

    public async Task<string> RemovePhotoAsync(int id, int photoId, CancellationToken cancellationToken = default)
    {
        var vehicle = await Entities.Include(v => v.Photos).FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), id);
        var photo = vehicle.Photos.FirstOrDefault(p => p.Id == photoId)
            ?? throw new EntityNotFoundException(nameof(VehiclePhoto), photoId);
        var fileReference = photo.FileReference;
        vehicle.RemovePhoto(photoId);
        await SaveChangesAsync(cancellationToken);
        return fileReference;
    }

    public async Task<IReadOnlyList<VehiclePhotoModel>> SetCoverPhotoAsync(int id, int photoId, CancellationToken cancellationToken = default)
    {
        var vehicle = await Entities.Include(v => v.Photos).FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), id);
        vehicle.SetCoverPhoto(photoId);
        await SaveChangesAsync(cancellationToken);
        return vehicle.Photos.OrderBy(p => p.SortOrder).Select(p => new VehiclePhotoModel(p.Id, p.FileReference, p.SortOrder)).ToList();
    }

    public async Task<IReadOnlyList<VehiclePhotoModel>> GetPhotosAsync(int id, CancellationToken cancellationToken = default)
        => await Context.VehiclePhotos.AsNoTracking()
            .Where(p => p.VehicleId == id)
            .OrderBy(p => p.SortOrder)
            .Select(p => new VehiclePhotoModel(p.Id, p.FileReference, p.SortOrder))
            .ToListAsync(cancellationToken);

    public async Task<int?> GetProviderIdAsync(int id, CancellationToken cancellationToken = default)
        => await Entities.AsNoTracking().Where(v => v.Id == id).Select(v => (int?)v.ProviderId).FirstOrDefaultAsync(cancellationToken);

    private async Task<VehicleModel> ChangeAsync(int id, Action<Vehicle> change, CancellationToken cancellationToken)
    {
        var vehicle = await GetRequiredAsync(id, cancellationToken);
        change(vehicle);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    private static VehicleModel ToModel(Vehicle vehicle) => new(
        vehicle.Id,
        vehicle.ProviderId,
        vehicle.Provider!.Type,
        vehicle.Brand,
        vehicle.Model,
        vehicle.Year,
        vehicle.LicensePlate,
        vehicle.Color,
        vehicle.Transmission,
        vehicle.FuelType,
        vehicle.Category,
        vehicle.Mileage,
        vehicle.DailyRate,
        vehicle.EstimatedCommercialValue,
        vehicle.Description,
        vehicle.Status,
        vehicle.CreatedAt,
        vehicle.Seats,
        vehicle.Province,
        vehicle.City,
        vehicle.PickupAddress,
        vehicle.Photos.OrderBy(p => p.SortOrder).Select(p => p.FileReference).FirstOrDefault(),
        vehicle.Photos.Count,
        CatalogRepository.ToSettings(vehicle));
}
