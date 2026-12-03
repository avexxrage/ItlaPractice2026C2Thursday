using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class AdminRepository : IAdminRepository
{
    private readonly VehicleRentalContext _context;

    public AdminRepository(VehicleRentalContext context) => _context = context;

    public async Task<AdminStatsModel> GetStatsAsync(CancellationToken cancellationToken = default)
        => new(
            await _context.Users.CountAsync(u => !u.IsDeleted, cancellationToken),
            await _context.Users.CountAsync(u => !u.IsDeleted && u.RenterDocumentsSubmittedAt != null && u.RenterVerificationStatus == VerificationStatus.Pending, cancellationToken),
            await _context.Providers.CountAsync(p => p.VerificationStatus == VerificationStatus.Pending, cancellationToken),
            await _context.Companies.CountAsync(c => c.VerificationStatus == VerificationStatus.Pending, cancellationToken),
            await _context.VehicleDocuments.CountAsync(d => d.ValidationStatus == VerificationStatus.Pending, cancellationToken),
            await _context.Vehicles.CountAsync(v => v.Status == VehicleStatus.Active, cancellationToken),
            await _context.Reservations.CountAsync(r => r.Status == ReservationStatus.Active, cancellationToken),
            await _context.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending, cancellationToken),
            await _context.DamageClaims.CountAsync(c => c.Status == DamageClaimStatus.Submitted || c.Status == DamageClaimStatus.UnderReview, cancellationToken));

    public async Task<PagedResult<AdminUserModel>> GetUsersAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _context.Users.AsNoTracking().Where(u => !u.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(u => EF.Functions.Like(u.FirstName, pattern)
                || EF.Functions.Like(u.LastName, pattern)
                || EF.Functions.Like(u.Email, pattern));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(u => u.RegisteredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AdminUserModel(
                u.Id,
                u.FirstName + " " + u.LastName,
                u.Email,
                u.PhoneNumber,
                u.Role,
                u.Status,
                u.EmailConfirmed,
                u.RenterVerificationStatus,
                u.Provider != null ? (int?)u.Provider.Id : null,
                u.RegisteredAt,
                u.LastLoginAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminUserModel>(rows, total, page, pageSize);
    }

    public async Task<IReadOnlyList<RenterVerificationModel>> GetPendingRenterVerificationsAsync(CancellationToken cancellationToken = default)
    {
        var users = await _context.Users.AsNoTracking()
            .Where(u => !u.IsDeleted && u.RenterDocumentsSubmittedAt != null && u.RenterVerificationStatus == VerificationStatus.Pending)
            .OrderBy(u => u.RenterDocumentsSubmittedAt)
            .ToListAsync(cancellationToken);
        return users.Select(ToVerification).ToList();
    }

    public async Task<RenterVerificationModel> GetRenterVerificationAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(User), userId);
        return ToVerification(user);
    }

    public async Task<IReadOnlyList<PendingDocumentModel>> GetPendingVehicleDocumentsAsync(CancellationToken cancellationToken = default)
        => await _context.VehicleDocuments.AsNoTracking()
            .Where(d => d.ValidationStatus == VerificationStatus.Pending)
            .OrderBy(d => d.CreatedAt)
            .Select(d => new PendingDocumentModel(
                d.Id,
                d.VehicleId,
                d.Vehicle!.Brand + " " + d.Vehicle.Model + " " + d.Vehicle.Year + " (" + d.Vehicle.LicensePlate + ")",
                d.DocumentType,
                d.DocumentNumber,
                d.ExpirationDate,
                d.FileReference,
                d.ValidationStatus))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OpenClaimModel>> GetOpenClaimsAsync(CancellationToken cancellationToken = default)
        => await _context.DamageClaims.AsNoTracking()
            .Where(c => c.Status == DamageClaimStatus.Submitted || c.Status == DamageClaimStatus.UnderReview)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new OpenClaimModel(
                c.Id,
                c.ReservationId,
                c.Reservation!.Vehicle!.Brand + " " + c.Reservation.Vehicle.Model + " " + c.Reservation.Vehicle.Year,
                c.Reservation.Renter!.FirstName + " " + c.Reservation.Renter.LastName,
                c.Description,
                c.ClaimedAmount,
                c.Status,
                c.VehicleInspectionId,
                c.VehicleInspection != null ? c.VehicleInspection.Evidences.Count : 0,
                c.CreatedAt))
            .ToListAsync(cancellationToken);

    private static RenterVerificationModel ToVerification(User u) => new(
        u.Id,
        u.FullName,
        u.Email,
        u.PhoneNumber,
        u.IdentificationNumber,
        u.DateOfBirth,
        u.DriverLicenseNumber,
        u.DriverLicenseExpiration,
        u.IdentityDocumentFile,
        u.DriverLicenseFile,
        u.RenterDocumentsSubmittedAt,
        u.RenterVerificationStatus,
        u.RenterVerificationNotes);
}
