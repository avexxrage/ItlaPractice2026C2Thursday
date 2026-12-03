using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Core;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class AccountRepository : BaseRepository<User>, IAccountRepository
{
    public AccountRepository(VehicleRentalContext context)
        : base(context)
    {
    }

    public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Entities.Include(u => u.Provider).FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken);
    }

    public Task<User?> GetUserAsync(int userId, CancellationToken cancellationToken = default)
        => Entities.Include(u => u.Provider).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Entities.AnyAsync(u => u.Email == normalized, cancellationToken);
    }

    public Task<bool> IdentificationExistsAsync(string normalizedIdentification, CancellationToken cancellationToken = default)
        => Entities.AnyAsync(u => u.IdentificationNumber == normalizedIdentification, cancellationToken);

    public Task<bool> AnyAdministratorAsync(CancellationToken cancellationToken = default)
        => Entities.AnyAsync(u => u.Role == UserRole.Admin && !u.IsDeleted, cancellationToken);

    public Task AddUserAsync(User user, CancellationToken cancellationToken = default) => AddAsync(user, cancellationToken);

    public async Task AddTermsAcceptanceAsync(TermsAcceptance acceptance, CancellationToken cancellationToken = default)
        => await Context.TermsAcceptances.AddAsync(acceptance, cancellationToken);

    public Task<TermsAcceptance?> GetLatestTermsAcceptanceAsync(int userId, CancellationToken cancellationToken = default)
        => Context.TermsAcceptances.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.AcceptedAt)
            .ThenByDescending(t => t.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task ReplaceUserTokenAsync(UserToken token, CancellationToken cancellationToken = default)
    {
        var previous = await Context.UserTokens
            .Where(t => t.UserId == token.UserId && t.Purpose == token.Purpose && t.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var old in previous)
        {
            old.MarkUsed();
        }

        await Context.UserTokens.AddAsync(token, cancellationToken);
    }

    public Task<UserToken?> GetActiveUserTokenAsync(int userId, UserTokenPurpose purpose, DateTime now, CancellationToken cancellationToken = default)
        => Context.UserTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountRecentUserTokensAsync(int userId, UserTokenPurpose purpose, DateTime since, CancellationToken cancellationToken = default)
        => Context.UserTokens.CountAsync(t => t.UserId == userId && t.Purpose == purpose && t.CreatedAt >= since, cancellationToken);

    public async Task AddRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken = default)
        => await Context.RefreshTokens.AddAsync(token, cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default)
        => Context.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task RevokeAllRefreshTokensAsync(int userId, CancellationToken cancellationToken = default)
    {
        var tokens = await Context.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.Revoke();
        }
    }

    public Task<int> CountOpenReservationsAsync(int userId, CancellationToken cancellationToken = default)
        => Context.Reservations.CountAsync(
            r => (r.RenterId == userId || r.Provider!.UserId == userId)
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Active),
            cancellationToken);

    public async Task DeactivateProviderVehiclesAsync(int providerId, CancellationToken cancellationToken = default)
    {
        var vehicles = await Context.Vehicles.Where(v => v.ProviderId == providerId && v.Status == VehicleStatus.Active).ToListAsync(cancellationToken);
        foreach (var vehicle in vehicles)
        {
            vehicle.Deactivate();
        }
    }

    public async Task<IReadOnlyList<int>> GetAdministratorIdsAsync(CancellationToken cancellationToken = default)
        => await Entities.AsNoTracking().Where(u => u.Role == UserRole.Admin && !u.IsDeleted).Select(u => u.Id).ToListAsync(cancellationToken);

    public async Task<(string FirstName, string Email)?> GetContactAsync(int userId, CancellationToken cancellationToken = default)
    {
        var row = await Entities.AsNoTracking()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .Select(u => new { u.FirstName, u.Email })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : (row.FirstName, row.Email);
    }
}
