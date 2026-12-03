using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class CatalogRepository : ICatalogRepository
{
    public const int MaxPageSize = 50;

    private readonly VehicleRentalContext _context;

    public CatalogRepository(VehicleRentalContext context) => _context = context;

    public async Task<PagedResult<VehicleCardModel>> SearchAsync(VehicleSearchFilter filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);

        var query = _context.Vehicles.AsNoTracking()
            .Where(v => v.Status == VehicleStatus.Active && v.Provider!.VerificationStatus == VerificationStatus.Verified);

        if (filter.InstantBookOnly)
        {
            query = query.Where(v => v.InstantBook);
        }

        if (filter.DeliveryOnly)
        {
            query = query.Where(v => v.OffersDelivery);
        }

        if (filter.AirportDeliveryOnly)
        {
            query = query.Where(v => v.AirportDelivery);
        }

        if (filter.RideshareOnly)
        {
            query = query.Where(v => v.RideshareAllowed);
        }

        if (filter.VehicleIds is { Length: > 0 } ids)
        {
            query = query.Where(v => ids.Contains(v.Id));
        }

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            foreach (var term in filter.Query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5))
            {
                var pattern = $"%{term}%";
                query = query.Where(v => EF.Functions.Like(v.Brand, pattern)
                    || EF.Functions.Like(v.Model, pattern)
                    || EF.Functions.Like(v.City!, pattern));
            }
        }

        if (!string.IsNullOrWhiteSpace(filter.Province))
        {
            query = query.Where(v => v.Province == filter.Province.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            query = query.Where(v => EF.Functions.Like(v.City!, $"%{filter.City.Trim()}%"));
        }

        if (filter.Category is not null)
        {
            query = query.Where(v => v.Category == filter.Category);
        }

        if (filter.Transmission is not null)
        {
            query = query.Where(v => v.Transmission == filter.Transmission);
        }

        if (filter.FuelType is not null)
        {
            query = query.Where(v => v.FuelType == filter.FuelType);
        }

        if (filter.MinSeats is not null)
        {
            query = query.Where(v => v.Seats >= filter.MinSeats);
        }

        if (filter.MinPrice is not null)
        {
            query = query.Where(v => v.DailyRate >= filter.MinPrice);
        }

        if (filter.MaxPrice is not null)
        {
            query = query.Where(v => v.DailyRate <= filter.MaxPrice);
        }

        if (filter.StartDate is { } start && filter.EndDate is { } end && start < end)
        {
            query = query.Where(v =>
                !_context.Reservations.Any(r => r.VehicleId == v.Id
                    && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Active)
                    && r.StartDate < end && start < r.EndDate)
                && !_context.VehicleAvailabilities.Any(a => a.VehicleId == v.Id
                    && !a.IsAvailable
                    && a.StartDate < end && start < a.EndDate));
        }

        var projected = query.Select(v => new
        {
            Vehicle = v,
            ProviderType = v.Provider!.Type,
            CompanyName = v.Provider.Company != null ? v.Provider.Company.TradeName : null,
            OwnerFirstName = v.Provider.User != null ? v.Provider.User.FirstName : null,
            Cover = v.Photos.OrderBy(p => p.SortOrder).Select(p => p.FileReference).FirstOrDefault(),
            Rating = _context.Reviews.Where(r => r.VehicleId == v.Id && r.Type == ReviewType.GuestToVehicle).Average(r => (double?)r.Rating),
            Reviews = _context.Reviews.Count(r => r.VehicleId == v.Id && r.Type == ReviewType.GuestToVehicle),
        });

        projected = filter.Sort switch
        {
            VehicleSortOption.PriceAscending => projected.OrderBy(x => x.Vehicle.DailyRate).ThenBy(x => x.Vehicle.Id),
            VehicleSortOption.PriceDescending => projected.OrderByDescending(x => x.Vehicle.DailyRate).ThenBy(x => x.Vehicle.Id),
            VehicleSortOption.Newest => projected.OrderByDescending(x => x.Vehicle.CreatedAt).ThenBy(x => x.Vehicle.Id),
            VehicleSortOption.TopRated => projected.OrderByDescending(x => x.Rating ?? 0).ThenByDescending(x => x.Reviews).ThenBy(x => x.Vehicle.Id),
            _ => projected.OrderByDescending(x => x.Reviews > 0).ThenByDescending(x => x.Rating ?? 0).ThenByDescending(x => x.Vehicle.CreatedAt).ThenBy(x => x.Vehicle.Id),
        };

        var total = await query.CountAsync(cancellationToken);
        var rows = await projected.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        var items = rows.Select(x => new VehicleCardModel(
            x.Vehicle.Id,
            x.Vehicle.Brand,
            x.Vehicle.Model,
            x.Vehicle.Year,
            x.Vehicle.Category,
            x.Vehicle.Transmission,
            x.Vehicle.FuelType,
            x.Vehicle.Seats,
            x.Vehicle.DailyRate,
            x.Vehicle.Province,
            x.Vehicle.City,
            x.Cover,
            x.Rating is null ? null : Math.Round(x.Rating.Value, 1),
            x.Reviews,
            x.ProviderType,
            DisplayName(x.ProviderType, x.CompanyName, x.OwnerFirstName),
            x.Vehicle.InstantBook,
            x.Vehicle.OffersDelivery,
            x.Vehicle.DailyDistanceLimitKm,
            x.Vehicle.WeeklyDiscountPercent,
            x.Vehicle.MonthlyDiscountPercent,
            x.Vehicle.RideshareAllowed,
            x.Vehicle.AirportDelivery)).ToList();

        return new PagedResult<VehicleCardModel>(items, total, page, pageSize);
    }

    public async Task<VehicleDetailModel> GetDetailAsync(int vehicleId, bool includeUnpublished, CancellationToken cancellationToken = default)
    {
        var vehicle = await _context.Vehicles.AsNoTracking()
            .Include(v => v.Photos)
            .Include(v => v.Provider!).ThenInclude(p => p.Company)
            .Include(v => v.Provider!).ThenInclude(p => p.User)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == vehicleId, cancellationToken);

        var published = vehicle is not null
            && vehicle.Status == VehicleStatus.Active
            && vehicle.Provider!.VerificationStatus == VerificationStatus.Verified;

        if (vehicle is null || (!published && !includeUnpublished))
        {
            throw new EntityNotFoundException(nameof(Vehicle), vehicleId);
        }

        var ratings = await _context.Reviews.AsNoTracking()
            .Where(r => r.VehicleId == vehicleId && r.Type == ReviewType.GuestToVehicle)
            .Select(r => r.Rating)
            .ToListAsync(cancellationToken);

        var provider = vehicle.Provider!;
        var hostTrips = await _context.Reservations.CountAsync(
            r => r.ProviderId == provider.Id && r.Status == ReservationStatus.Completed, cancellationToken);
        return new VehicleDetailModel(
            vehicle.Id,
            vehicle.Brand,
            vehicle.Model,
            vehicle.Year,
            vehicle.Color,
            vehicle.Category,
            vehicle.Transmission,
            vehicle.FuelType,
            vehicle.Seats,
            vehicle.Mileage,
            vehicle.DailyRate,
            vehicle.EstimatedCommercialValue,
            vehicle.Description,
            vehicle.Province,
            vehicle.City,
            vehicle.Status,
            vehicle.Photos.OrderBy(p => p.SortOrder).Select(p => new VehiclePhotoModel(p.Id, p.FileReference, p.SortOrder)).ToList(),
            ratings.Count == 0 ? null : Math.Round(ratings.Average(), 1),
            ratings.Count,
            provider.Id,
            provider.Type,
            DisplayName(provider.Type, provider.Company?.TradeName, provider.User?.FirstName),
            provider.VerificationStatus == VerificationStatus.Verified,
            provider.CreatedAt,
            provider.UserId,
            ToSettings(vehicle),
            hostTrips);
    }

    public async Task<IReadOnlyList<BusyRangeModel>> GetBusyRangesAsync(int vehicleId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var reservations = await _context.Reservations.AsNoTracking()
            .Where(r => r.VehicleId == vehicleId && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Active) && r.StartDate < to && from < r.EndDate)
            .Select(r => new BusyRangeModel(r.StartDate, r.EndDate))
            .ToListAsync(cancellationToken);

        var blocks = await _context.VehicleAvailabilities.AsNoTracking()
            .Where(a => a.VehicleId == vehicleId && !a.IsAvailable && a.StartDate < to && from < a.EndDate)
            .Select(a => new BusyRangeModel(a.StartDate, a.EndDate))
            .ToListAsync(cancellationToken);

        return reservations.Concat(blocks).OrderBy(r => r.StartDate).ToList();
    }

    public async Task<PagedResult<ReviewModel>> GetReviewsAsync(int vehicleId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var query = _context.Reviews.AsNoTracking().Where(r => r.VehicleId == vehicleId && r.Type == ReviewType.GuestToVehicle);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new { r.Id, r.ReservationId, r.VehicleId, r.Author!.FirstName, r.Author.LastName, r.Author.IsDeleted, r.Rating, r.Comment, r.CreatedAt })
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => new ReviewModel(
            r.Id,
            r.ReservationId,
            r.VehicleId,
            r.IsDeleted ? "Usuario eliminado" : $"{r.FirstName} {(r.LastName.Length > 0 ? r.LastName[0] + "." : string.Empty)}",
            r.Rating,
            r.Comment,
            r.CreatedAt)).ToList();

        return new PagedResult<ReviewModel>(items, total, page, pageSize);
    }

    public async Task<IReadOnlyList<string>> GetProvincesAsync(CancellationToken cancellationToken = default)
        => await _context.Vehicles.AsNoTracking()
            .Where(v => v.Status == VehicleStatus.Active && v.Province != null)
            .Select(v => v.Province!)
            .Distinct()
            .OrderBy(p => p)
            .ToListAsync(cancellationToken);

    public static VehicleBookingSettingsModel ToSettings(Vehicle v) => new(
        v.InstantBook,
        v.WeeklyDiscountPercent,
        v.MonthlyDiscountPercent,
        v.DailyDistanceLimitKm,
        v.ExtraKmPrice,
        v.MinTripDays,
        v.MaxTripDays,
        v.AdvanceNoticeHours,
        v.OffersDelivery,
        v.DeliveryFee,
        v.DeliveryNotes,
        v.SmokingAllowed,
        v.PetsAllowed,
        v.RideshareAllowed,
        v.AirportDelivery);

    private static string DisplayName(ProviderType type, string? companyName, string? ownerFirstName)
        => type == ProviderType.RentACarCompany
            ? companyName ?? "Rent a Car"
            : ownerFirstName ?? "Propietario";
}
