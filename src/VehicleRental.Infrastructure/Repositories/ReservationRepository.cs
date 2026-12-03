using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Core;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class ReservationRepository : BaseRepository<Reservation>, IReservationRepository
{
    public ReservationRepository(VehicleRentalContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<ReservationModel>> GetModelsAsync(ReservationFilterModel filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var query = WithDetails(Entities.AsNoTracking());

        if (filter.RenterId is not null)
        {
            query = query.Where(r => r.RenterId == filter.RenterId);
        }

        if (filter.VehicleId is not null)
        {
            query = query.Where(r => r.VehicleId == filter.VehicleId);
        }

        if (filter.ProviderId is not null)
        {
            query = query.Where(r => r.ProviderId == filter.ProviderId);
        }

        if (filter.Status is not null)
        {
            query = query.Where(r => r.Status == filter.Status);
        }

        var reservations = await query.OrderByDescending(r => r.StartDate).ToListAsync(cancellationToken);
        return reservations.Select(ToModel).ToList();
    }

    public async Task<ReservationModel> GetModelByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservation = await WithDetails(Entities.AsNoTracking()).FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Reservation), id);

        return ToModel(reservation);
    }

    public async Task<ReservationModel> CreateAsync(ReservationCreateModel model, CancellationToken cancellationToken = default)
    {
        var renter = await Context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == model.RenterId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(User), model.RenterId);

        if (!renter.CanRent)
        {
            throw ReservationException.RenterNotAllowed(renter.Id);
        }

        var vehicle = await Context.Vehicles.AsNoTracking()
            .Include(v => v.Provider)
            .FirstOrDefaultAsync(v => v.Id == model.VehicleId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), model.VehicleId);

        if (vehicle.Provider?.UserId == renter.Id)
        {
            throw ReservationException.OwnVehicle();
        }

        // La entidad valida fechas, precio y riesgo antes de consultar disponibilidad.
        var reservation = new Reservation(
            vehicle.Id,
            renter.Id,
            vehicle.ProviderId,
            model.StartDate,
            model.EndDate,
            vehicle.DailyRate,
            model.RiskLevel);

        if (vehicle.Status != VehicleStatus.Active || await IsBlockedAsync(vehicle.Id, reservation, cancellationToken))
        {
            throw ReservationException.VehicleNotAvailable(vehicle.Id);
        }

        var overlaps = await Entities.AnyAsync(
            r => r.VehicleId == vehicle.Id
                && (r.Status == ReservationStatus.Pending
                    || r.Status == ReservationStatus.Confirmed
                    || r.Status == ReservationStatus.Active)
                && r.StartDate < reservation.EndDate
                && reservation.StartDate < r.EndDate,
            cancellationToken);

        if (overlaps)
        {
            throw ReservationException.OverlappingReservation(vehicle.Id);
        }

        await AddAsync(reservation, cancellationToken);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(reservation.Id, cancellationToken);
    }

    public async Task<QuoteResultModel> QuoteAsync(int vehicleId, DateTime startDate, DateTime endDate, bool delivery, CancellationToken cancellationToken = default)
    {
        var vehicle = await LoadBookableVehicleAsync(vehicleId, cancellationToken);
        var quote = ReservationPricing.Quote(vehicle, startDate, endDate, delivery);
        string? problem = null;
        try
        {
            ReservationPricing.EnsureTripRules(vehicle, startDate, endDate, DateTime.UtcNow);
            if (await IsUnavailableAsync(vehicle.Id, startDate, endDate, cancellationToken))
            {
                problem = "El vehículo no está disponible en esas fechas.";
            }
        }
        catch (DomainException ex)
        {
            problem = ex.Message;
        }

        return new QuoteResultModel(quote, problem is null, problem, vehicle.EstimatedCommercialValue, vehicle.Category, vehicle.InstantBook);
    }

    public async Task<ReservationModel> CreateFromAppAsync(ReservationRequestModel request, RiskLevel riskLevel, CancellationToken cancellationToken = default)
    {
        var renter = await Context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.RenterId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(User), request.RenterId);

        if (!renter.CanRent)
        {
            throw ReservationException.RenterNotAllowed(renter.Id);
        }

        var vehicle = await LoadBookableVehicleAsync(request.VehicleId, cancellationToken);
        if (vehicle.Provider?.UserId == renter.Id)
        {
            throw ReservationException.OwnVehicle();
        }

        ReservationPricing.EnsureTripRules(vehicle, request.StartDate, request.EndDate, DateTime.UtcNow);
        var quote = ReservationPricing.Quote(vehicle, request.StartDate, request.EndDate, request.Delivery);
        var reservation = Reservation.Create(vehicle, renter.Id, request.StartDate, request.EndDate, quote, riskLevel, request.Delivery ? request.DeliveryAddress : null);

        if (await IsUnavailableAsync(vehicle.Id, reservation.StartDate, reservation.EndDate, cancellationToken))
        {
            throw ReservationException.OverlappingReservation(vehicle.Id);
        }

        await AddAsync(reservation, cancellationToken);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(reservation.Id, cancellationToken);
    }

    public async Task<ReservationModel> CancelAsync(int id, string reason, ReservationParty party, CancellationToken cancellationToken = default)
    {
        var reservation = await LoadForWorkflowAsync(id, cancellationToken);
        reservation.Cancel(reason, party);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<ReservationParticipantsModel>> ExpirePendingAsync(DateTime nowUtc, TimeSpan responseWindow, CancellationToken cancellationToken = default)
    {
        var limit = nowUtc - responseWindow;
        var expired = await Entities
            .Include(r => r.Provider)
            .Where(r => r.Status == ReservationStatus.Pending && (r.CreatedAt <= limit || r.StartDate <= nowUtc))
            .ToListAsync(cancellationToken);

        foreach (var reservation in expired)
        {
            reservation.Cancel("La solicitud venció sin respuesta del propietario.", ReservationParty.System);
        }

        if (expired.Count > 0)
        {
            await SaveChangesAsync(cancellationToken);
        }

        return expired.Select(r => new ReservationParticipantsModel(r.Id, r.RenterId, r.ProviderId, r.Provider?.UserId, r.VehicleId)).ToList();
    }

    public async Task<HostEarningsModel> GetHostEarningsAsync(int providerId, CancellationToken cancellationToken = default)
    {
        var rows = await Entities.AsNoTracking()
            .Where(r => r.ProviderId == providerId
                && (r.Status == ReservationStatus.Completed || r.Status == ReservationStatus.Active || r.Status == ReservationStatus.Confirmed))
            .Select(r => new { r.Status, r.TotalPrice, r.EndDate })
            .ToListAsync(cancellationToken);

        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return new HostEarningsModel(
            rows.Where(r => r.Status == ReservationStatus.Completed).Sum(r => r.TotalPrice),
            rows.Where(r => r.Status == ReservationStatus.Completed && r.EndDate >= monthStart).Sum(r => r.TotalPrice),
            rows.Where(r => r.Status != ReservationStatus.Completed).Sum(r => r.TotalPrice),
            rows.Count(r => r.Status == ReservationStatus.Completed));
    }

    private async Task<Vehicle> LoadBookableVehicleAsync(int vehicleId, CancellationToken cancellationToken)
    {
        var vehicle = await Context.Vehicles.AsNoTracking()
            .Include(v => v.Provider)
            .FirstOrDefaultAsync(v => v.Id == vehicleId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Vehicle), vehicleId);

        if (vehicle.Status != VehicleStatus.Active || vehicle.Provider?.VerificationStatus != VerificationStatus.Verified)
        {
            throw ReservationException.VehicleNotAvailable(vehicle.Id);
        }

        return vehicle;
    }

    private async Task<bool> IsUnavailableAsync(int vehicleId, DateTime start, DateTime end, CancellationToken cancellationToken)
    {
        var blocked = await Context.VehicleAvailabilities.AnyAsync(
            a => a.VehicleId == vehicleId && !a.IsAvailable && a.StartDate < end && start < a.EndDate,
            cancellationToken);
        if (blocked)
        {
            return true;
        }

        return await Entities.AnyAsync(
            r => r.VehicleId == vehicleId
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Active)
                && r.StartDate < end
                && start < r.EndDate,
            cancellationToken);
    }

    public async Task<ReservationDepositInputModel> GetDepositInputAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservation = await Entities.AsNoTracking()
            .Include(r => r.Vehicle)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Reservation), id);

        return new ReservationDepositInputModel(
            reservation.Id,
            reservation.Vehicle!.EstimatedCommercialValue,
            reservation.Vehicle.Category,
            reservation.RentalDays,
            reservation.RiskLevel);
    }

    public async Task<ReservationModel> ConfirmAsync(int id, decimal calculatedDepositAmount, CancellationToken cancellationToken = default)
    {
        var reservation = await LoadForWorkflowAsync(id, cancellationToken);
        reservation.Confirm(calculatedDepositAmount);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public async Task<ReservationModel> StartAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservation = await LoadForWorkflowAsync(id, cancellationToken);
        reservation.Start();
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public async Task<ReservationModel> CompleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var reservation = await LoadForWorkflowAsync(id, cancellationToken);
        reservation.Complete();

        // El kilometraje de devolución actualiza el registro del vehículo.
        var returnInspection = reservation.Inspections.Single(i => i.Type == InspectionType.Return);
        var vehicle = await Context.Vehicles.FirstAsync(v => v.Id == reservation.VehicleId, cancellationToken);
        vehicle.UpdateMileage(returnInspection.Mileage);

        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public async Task<ReservationModel> CancelAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        var reservation = await LoadForWorkflowAsync(id, cancellationToken);
        reservation.Cancel(reason);
        await SaveChangesAsync(cancellationToken);
        return await GetModelByIdAsync(id, cancellationToken);
    }

    public async Task<ReservationParticipantsModel> GetParticipantsAsync(int id, CancellationToken cancellationToken = default)
        => await Entities.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ReservationParticipantsModel(r.Id, r.RenterId, r.ProviderId, r.Provider!.UserId, r.VehicleId))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Reservation), id);

    public async Task<RenterHistoryModel> GetRenterHistoryAsync(int renterId, CancellationToken cancellationToken = default)
    {
        var completed = await Entities.CountAsync(r => r.RenterId == renterId && r.Status == ReservationStatus.Completed, cancellationToken);
        var cancelled = await Entities.CountAsync(r => r.RenterId == renterId && r.Status == ReservationStatus.Cancelled, cancellationToken);
        var accepted = await Context.DamageClaims.CountAsync(
            c => c.Reservation!.RenterId == renterId && c.Status == DamageClaimStatus.Accepted, cancellationToken);
        return new RenterHistoryModel(completed, accepted, cancelled);
    }

    public Task<IReadOnlyList<ReservationSummaryModel>> GetForRenterAsync(int renterId, ReservationStatus? status, CancellationToken cancellationToken = default)
        => GetSummariesAsync(Entities.Where(r => r.RenterId == renterId), status, forProvider: false, cancellationToken);

    public Task<IReadOnlyList<ReservationSummaryModel>> GetForProviderAsync(int providerId, ReservationStatus? status, CancellationToken cancellationToken = default)
        => GetSummariesAsync(Entities.Where(r => r.ProviderId == providerId), status, forProvider: true, cancellationToken);

    public async Task<ReservationDetailModel> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var r = await Entities.AsNoTracking()
            .Include(x => x.Vehicle!).ThenInclude(v => v.Photos)
            .Include(x => x.Renter)
            .Include(x => x.Provider!).ThenInclude(p => p.User)
            .Include(x => x.Provider!).ThenInclude(p => p.Company)
            .Include(x => x.SecurityDeposit)
            .Include(x => x.Inspections).ThenInclude(i => i.Evidences)
            .Include(x => x.DamageClaims)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Reservation), id);

        var reviews = await Context.Reviews.AsNoTracking()
            .Where(v => v.ReservationId == id)
            .Select(v => new { v.Type, Model = new ReviewModel(v.Id, v.ReservationId, v.VehicleId, string.Empty, v.Rating, v.Comment, v.CreatedAt) })
            .ToListAsync(cancellationToken);

        var vehicle = r.Vehicle!;
        var provider = r.Provider!;
        var providerContact = provider.Company is not null
            ? new ContactModel(provider.Company.TradeName, provider.Company.ContactPhone, provider.Company.ContactEmail)
            : new ContactModel(provider.User?.FullName ?? "Propietario", provider.User?.PhoneNumber, provider.User?.Email);
        var deposit = r.SecurityDeposit;

        return new ReservationDetailModel(
            r.Id,
            r.Status,
            r.StartDate,
            r.EndDate,
            r.RentalDays,
            r.DailyRate,
            r.TotalPrice,
            r.RiskLevel,
            r.CancellationReason,
            r.CreatedAt,
            vehicle.Id,
            $"{vehicle.Brand} {vehicle.Model} {vehicle.Year}",
            vehicle.LicensePlate,
            vehicle.Photos.OrderBy(p => p.SortOrder).Select(p => p.FileReference).FirstOrDefault(),
            vehicle.Province,
            vehicle.City,
            vehicle.PickupAddress,
            r.RenterId,
            new ContactModel(r.Renter!.FullName, r.Renter.PhoneNumber, r.Renter.Email),
            r.ProviderId,
            provider.UserId,
            providerContact,
            deposit is null
                ? null
                : new SecurityDepositModel(deposit.Id, deposit.ReservationId, deposit.CalculatedAmount, deposit.HeldAmount, deposit.RetainedAmount,
                    deposit.Status, deposit.PaymentProviderReference, deposit.Notes, deposit.CreatedAt, deposit.HeldAt, deposit.ReleasedAt),
            r.Inspections.OrderBy(i => i.Type).Select(i => new VehicleInspectionModel(
                i.Id, i.ReservationId, i.Type, i.Mileage, i.FuelLevelPercentage, i.Observations, i.InspectedAt,
                i.Evidences.OrderBy(e => e.Id).Select(e => new InspectionEvidenceModel(e.Id, e.VehicleInspectionId, e.FileReference, e.EvidenceType, e.Description, e.RegisteredAt)).ToList())).ToList(),
            r.DamageClaims.OrderBy(c => c.Id).Select(c => new DamageClaimModel(
                c.Id, c.ReservationId, c.VehicleInspectionId, c.Description, c.ClaimedAmount, c.Status, c.ResolutionNotes, c.CreatedAt, c.ResolvedAt)).ToList(),
            reviews.FirstOrDefault(x => x.Type == ReviewType.GuestToVehicle)?.Model,
            reviews.FirstOrDefault(x => x.Type == ReviewType.HostToGuest)?.Model,
            new ReservationPriceModel(r.Subtotal, r.DiscountAmount, r.DeliveryFee, r.TotalPrice, r.IncludedKm, r.ExtraKmPrice, r.ExtraKilometers,
                r.ExtraKmPrice is { } kmPrice ? r.ExtraKilometers * kmPrice : 0),
            r.DeliveryRequested,
            r.DeliveryAddress,
            r.InstantBooked,
            r.CancelledBy,
            r.CancelledAt,
            r.LateCancellation,
            r.ConfirmedAt,
            r.StartedAt,
            r.CompletedAt,
            r.IsFreeCancellation(DateTime.UtcNow));
    }

    private async Task<IReadOnlyList<ReservationSummaryModel>> GetSummariesAsync(
        IQueryable<Reservation> query,
        ReservationStatus? status,
        bool forProvider,
        CancellationToken cancellationToken)
    {
        if (status is not null)
        {
            query = query.Where(r => r.Status == status);
        }

        var rows = await query.AsNoTracking()
            .OrderByDescending(r => r.StartDate)
            .Select(r => new
            {
                r.Id,
                r.VehicleId,
                r.Vehicle!.Brand,
                r.Vehicle.Model,
                r.Vehicle.Year,
                r.Vehicle.City,
                Cover = r.Vehicle.Photos.OrderBy(p => p.SortOrder).Select(p => p.FileReference).FirstOrDefault(),
                r.StartDate,
                r.EndDate,
                r.DailyRate,
                r.TotalPrice,
                r.Status,
                DepositStatus = r.SecurityDeposit != null ? (SecurityDepositStatus?)r.SecurityDeposit.Status : null,
                RenterName = r.Renter!.FirstName + " " + r.Renter.LastName,
                CompanyName = r.Provider!.Company != null ? r.Provider.Company.TradeName : null,
                OwnerName = r.Provider.User != null ? r.Provider.User.FirstName + " " + r.Provider.User.LastName : null,
                HasGuestReview = Context.Reviews.Any(v => v.ReservationId == r.Id && v.Type == ReviewType.GuestToVehicle),
                HasHostReview = Context.Reviews.Any(v => v.ReservationId == r.Id && v.Type == ReviewType.HostToGuest),
                r.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        return rows.Select(x => new ReservationSummaryModel(
            x.Id,
            x.VehicleId,
            $"{x.Brand} {x.Model} {x.Year}",
            x.Cover,
            x.City,
            x.StartDate,
            x.EndDate,
            Math.Max(1, (int)Math.Ceiling((x.EndDate - x.StartDate).TotalDays)),
            x.TotalPrice,
            x.Status,
            x.DepositStatus,
            forProvider ? x.RenterName : x.CompanyName ?? x.OwnerName ?? "Propietario",
            forProvider ? x.HasHostReview : x.HasGuestReview,
            x.CreatedAt)).ToList();
    }

    private Task<bool> IsBlockedAsync(int vehicleId, Reservation reservation, CancellationToken cancellationToken)
        => Context.VehicleAvailabilities.AnyAsync(
            a => a.VehicleId == vehicleId
                && !a.IsAvailable
                && a.StartDate < reservation.EndDate
                && reservation.StartDate < a.EndDate,
            cancellationToken);

    private async Task<Reservation> LoadForWorkflowAsync(int id, CancellationToken cancellationToken)
        => await Entities
            .Include(r => r.SecurityDeposit)
            .Include(r => r.Inspections)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Reservation), id);

    private static IQueryable<Reservation> WithDetails(IQueryable<Reservation> query)
        => query
            .Include(r => r.Vehicle)
            .Include(r => r.Renter)
            .Include(r => r.SecurityDeposit);

    private static ReservationModel ToModel(Reservation reservation) => new(
        reservation.Id,
        reservation.VehicleId,
        reservation.Vehicle is null
            ? string.Empty
            : $"{reservation.Vehicle.Brand} {reservation.Vehicle.Model} {reservation.Vehicle.Year} ({reservation.Vehicle.LicensePlate})",
        reservation.RenterId,
        reservation.Renter?.FullName ?? string.Empty,
        reservation.ProviderId,
        reservation.StartDate,
        reservation.EndDate,
        reservation.RentalDays,
        reservation.DailyRate,
        reservation.TotalPrice,
        reservation.RiskLevel,
        reservation.Status,
        reservation.CancellationReason,
        reservation.SecurityDeposit?.Id,
        reservation.SecurityDeposit?.CalculatedAmount,
        reservation.SecurityDeposit?.Status,
        reservation.CreatedAt);
}
