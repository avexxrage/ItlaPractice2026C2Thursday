using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class HostRepository : IHostRepository
{
    private readonly VehicleRentalContext _context;
    private readonly IReservationRepository _reservations;

    public HostRepository(VehicleRentalContext context, IReservationRepository reservations)
    {
        _context = context;
        _reservations = reservations;
    }

    public async Task<HostMembershipModel?> GetMembershipAsync(int userId, CancellationToken cancellationToken = default)
    {
        var owned = await _context.Providers.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => new HostMembershipModel(p.Id, true, p.Type, p.VerificationStatus, p.Company != null ? p.Company.TradeName : null, p.UserId))
            .FirstOrDefaultAsync(cancellationToken);
        if (owned is not null)
        {
            return owned;
        }

        return await _context.ProviderMembers.AsNoTracking()
            .Where(m => m.UserId == userId)
            .Select(m => new HostMembershipModel(
                m.ProviderId, false, m.Provider!.Type, m.Provider.VerificationStatus,
                m.Provider.Company != null ? m.Provider.Company.TradeName : null, m.Provider.UserId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TeamMemberModel>> GetTeamAsync(int providerId, CancellationToken cancellationToken = default)
    {
        var owner = await _context.Providers.AsNoTracking()
            .Where(p => p.Id == providerId && p.User != null)
            .Select(p => new TeamMemberModel(p.User!.Id, p.User.FirstName + " " + p.User.LastName, p.User.Email, true, p.CreatedAt))
            .ToListAsync(cancellationToken);

        var members = await _context.ProviderMembers.AsNoTracking()
            .Where(m => m.ProviderId == providerId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new TeamMemberModel(m.UserId, m.User!.FirstName + " " + m.User.LastName, m.User.Email, false, m.CreatedAt))
            .ToListAsync(cancellationToken);

        return owner.Concat(members).ToList();
    }

    public async Task<TeamMemberModel> AddMemberAsync(int providerId, string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == normalized && !u.IsDeleted, cancellationToken)
            ?? throw new DomainException("No hay ninguna cuenta con ese correo. La persona debe registrarse primero en la app.");

        if (user.Status != UserStatus.Active)
        {
            throw new DomainException("Esa cuenta aún no está activa (debe confirmar su correo).");
        }

        if (await _context.Providers.AnyAsync(p => p.UserId == user.Id, cancellationToken)
            || await _context.ProviderMembers.AnyAsync(m => m.UserId == user.Id, cancellationToken))
        {
            throw new DomainException("Esa persona ya administra otra flota o publica sus propios vehículos.");
        }

        if (await _context.ProviderMembers.CountAsync(m => m.ProviderId == providerId, cancellationToken) >= ProviderMember.MaxMembersPerProvider)
        {
            throw new DomainException($"Tu equipo puede tener como máximo {ProviderMember.MaxMembersPerProvider} personas.");
        }

        var member = new ProviderMember(providerId, user.Id);
        await _context.ProviderMembers.AddAsync(member, cancellationToken);
        await SaveAsync(cancellationToken);
        return new TeamMemberModel(user.Id, user.FullName, user.Email, false, member.CreatedAt);
    }

    public async Task RemoveMemberAsync(int providerId, int userId, CancellationToken cancellationToken = default)
    {
        var member = await _context.ProviderMembers.FirstOrDefaultAsync(m => m.ProviderId == providerId && m.UserId == userId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(User), userId);
        _context.ProviderMembers.Remove(member);
        await SaveAsync(cancellationToken);
    }

    public async Task<HostDashboardModel> GetDashboardAsync(int providerId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var vehicles = await _context.Vehicles.AsNoTracking()
            .Where(v => v.ProviderId == providerId)
            .Select(v => new { v.Id, v.Status })
            .ToListAsync(cancellationToken);

        var horizon = nowUtc.AddDays(30);
        var reservations = await _context.Reservations.AsNoTracking()
            .Where(r => r.ProviderId == providerId
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Active))
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.StartDate,
                r.EndDate,
                Title = r.Vehicle!.Brand + " " + r.Vehicle.Model + " " + r.Vehicle.Year,
                Renter = r.Renter!.FirstName + " " + r.Renter.LastName,
            })
            .ToListAsync(cancellationToken);

        var published = vehicles.Count(v => v.Status == VehicleStatus.Active);
        var bookedHours = reservations
            .Where(r => r.Status != ReservationStatus.Pending)
            .Sum(r => Math.Max(0, (Min(r.EndDate, horizon) - Max(r.StartDate, nowUtc)).TotalHours));
        var occupancy = published == 0 ? 0 : Math.Round(Math.Min(1, bookedHours / (published * 30 * 24.0)) * 100, 1);

        var ratings = await _context.Reviews.AsNoTracking()
            .Where(r => r.Type == ReviewType.GuestToVehicle && r.Vehicle!.ProviderId == providerId)
            .Select(r => r.Rating)
            .ToListAsync(cancellationToken);

        var today = nowUtc.Date;
        var agendaEnd = today.AddDays(3);
        var agenda = reservations
            .Where(r => r.Status is ReservationStatus.Confirmed && r.StartDate >= today && r.StartDate < agendaEnd)
            .Select(r => new HostAgendaItemModel(r.Id, r.Title, r.Renter, r.StartDate, "pickup", r.Status))
            .Concat(reservations
                .Where(r => r.Status is ReservationStatus.Active && r.EndDate >= today && r.EndDate < agendaEnd)
                .Select(r => new HostAgendaItemModel(r.Id, r.Title, r.Renter, r.EndDate, "return", r.Status)))
            .OrderBy(a => a.Time)
            .ToList();

        return new HostDashboardModel(
            vehicles.Count,
            published,
            vehicles.Count(v => v.Status == VehicleStatus.Draft),
            reservations.Count(r => r.Status == ReservationStatus.Pending),
            reservations.Count(r => r.Status == ReservationStatus.Confirmed),
            reservations.Count(r => r.Status == ReservationStatus.Active),
            occupancy,
            ratings.Count == 0 ? null : Math.Round(ratings.Average(), 1),
            ratings.Count,
            await _reservations.GetHostEarningsAsync(providerId, cancellationToken),
            agenda);
    }

    public async Task<IReadOnlyList<FleetCalendarRowModel>> GetFleetCalendarAsync(int providerId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var vehicles = await _context.Vehicles.AsNoTracking()
            .Where(v => v.ProviderId == providerId)
            .OrderBy(v => v.Brand).ThenBy(v => v.Model)
            .Select(v => new { v.Id, Title = v.Brand + " " + v.Model + " " + v.Year, v.LicensePlate, v.Status })
            .ToListAsync(cancellationToken);
        var ids = vehicles.Select(v => v.Id).ToList();

        var reservations = await _context.Reservations.AsNoTracking()
            .Where(r => ids.Contains(r.VehicleId)
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Active || r.Status == ReservationStatus.Completed)
                && r.StartDate < to && from < r.EndDate)
            .Select(r => new { r.VehicleId, r.Id, r.StartDate, r.EndDate, r.Status, Renter = r.Renter!.FirstName })
            .ToListAsync(cancellationToken);

        var blocks = await _context.VehicleAvailabilities.AsNoTracking()
            .Where(a => ids.Contains(a.VehicleId) && !a.IsAvailable && a.StartDate < to && from < a.EndDate)
            .Select(a => new { a.VehicleId, a.Id, a.StartDate, a.EndDate, a.Notes })
            .ToListAsync(cancellationToken);

        return vehicles.Select(v => new FleetCalendarRowModel(
            v.Id,
            v.Title,
            v.LicensePlate,
            v.Status,
            reservations.Where(r => r.VehicleId == v.Id)
                .Select(r => new FleetCalendarEntryModel(r.StartDate, r.EndDate, r.Status.ToString(), r.Id, null, r.Renter))
                .Concat(blocks.Where(b => b.VehicleId == v.Id)
                    .Select(b => new FleetCalendarEntryModel(b.StartDate, b.EndDate, "Blocked", null, b.Id, b.Notes)))
                .OrderBy(e => e.StartDate)
                .ToList())).ToList();
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new PersistenceException("No se pudieron guardar los cambios del equipo.", ex);
        }
    }
}
