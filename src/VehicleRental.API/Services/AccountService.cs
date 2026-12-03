using Microsoft.Extensions.Options;
using VehicleRental.API.Contracts;
using VehicleRental.API.Security;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Services;

/// <summary>Perfil, términos, verificación del arrendatario, alta como anfitrión y eliminación de la cuenta.</summary>
public sealed class AccountService
{
    private readonly IAccountRepository _accounts;
    private readonly IHostRepository _hosts;
    private readonly IProviderRepository _providers;
    private readonly ICompanyRepository _companies;
    private readonly IPasswordHasher _hasher;
    private readonly UploadService _uploads;
    private readonly LegalDocumentService _legal;
    private readonly RentalSettings _rental;
    private readonly ILogger<AccountService> _logger;

    public AccountService(
        IAccountRepository accounts,
        IHostRepository hosts,
        IProviderRepository providers,
        ICompanyRepository companies,
        IPasswordHasher hasher,
        UploadService uploads,
        LegalDocumentService legal,
        IOptions<RentalSettings> rental,
        ILogger<AccountService> logger)
    {
        _accounts = accounts;
        _hosts = hosts;
        _providers = providers;
        _companies = companies;
        _hasher = hasher;
        _uploads = uploads;
        _legal = legal;
        _rental = rental.Value;
        _logger = logger;
    }

    public async Task<SessionUser> GetSessionAsync(int userId, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        var membership = await _hosts.GetMembershipAsync(userId, ct);
        var acceptance = await _accounts.GetLatestTermsAcceptanceAsync(userId, ct);

        return new SessionUser(
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email,
            user.PhoneNumber,
            user.Role,
            user.Status,
            user.EmailConfirmed,
            user.RenterVerificationStatus,
            user.RenterDocumentsSubmittedAt is not null,
            user.RenterVerificationNotes,
            user.CanRent,
            user.DateOfBirth,
            user.DriverLicenseExpiration,
            membership is null ? null : new HostSummary(membership.ProviderId, membership.Type, membership.VerificationStatus, membership.CompanyName),
            user.Role != UserRole.Admin && !_legal.IsCurrent(acceptance?.TermsVersion, acceptance?.PrivacyVersion),
            _legal.Terms.Version,
            _legal.Privacy.Version);
    }

    public async Task<bool> HasAcceptedCurrentTermsAsync(int userId, CancellationToken ct)
    {
        var acceptance = await _accounts.GetLatestTermsAcceptanceAsync(userId, ct);
        return _legal.IsCurrent(acceptance?.TermsVersion, acceptance?.PrivacyVersion);
    }

    public async Task<SessionUser> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        user.UpdateProfile(request.FirstName, request.LastName, user.Email, request.PhoneNumber);
        await _accounts.SaveChangesAsync(ct);
        return await GetSessionAsync(userId, ct);
    }

    public async Task<SessionUser> AcceptTermsAsync(int userId, AcceptTermsRequest request, string? ip, string? userAgent, CancellationToken ct)
    {
        if (!request.Accept)
        {
            throw new FieldValidationException("accept", "Debes aceptar los Términos y la Política de Privacidad para continuar.");
        }

        if (!_legal.IsCurrent(request.TermsVersion, request.PrivacyVersion))
        {
            throw new FieldValidationException("accept", "Los términos cambiaron mientras los leías. Vuelve a abrirlos.");
        }

        await RequireUserAsync(userId, ct);
        await _accounts.AddTermsAcceptanceAsync(new TermsAcceptance(userId, request.TermsVersion, request.PrivacyVersion, ip, userAgent), ct);
        await _accounts.SaveChangesAsync(ct);
        return await GetSessionAsync(userId, ct);
    }

    public async Task<SessionUser> SubmitRenterDocumentsAsync(int userId, RenterDocumentsForm form, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (user.DateOfBirth is { } dob && User.AgeOn(dob, today) < _rental.MinimumRenterAge)
        {
            throw new DomainException($"Para alquilar debes tener al menos {_rental.MinimumRenterAge} años.");
        }

        if (form.DriverLicenseExpiration < today)
        {
            throw new FieldValidationException("driverLicenseExpiration", "La licencia está vencida.");
        }

        var identity = await _uploads.SaveImageAsync(form.IdentityDocument, "users", "identityDocument", ct);
        string license;
        try
        {
            license = await _uploads.SaveImageAsync(form.DriverLicense, "users", "driverLicense", ct);
        }
        catch
        {
            await _uploads.DeleteQuietlyAsync(identity, ct);
            throw;
        }

        var oldIdentity = user.IdentityDocumentFile;
        var oldLicense = user.DriverLicenseFile;
        try
        {
            user.SubmitRenterDocuments(form.DriverLicenseNumber, form.DriverLicenseExpiration, identity, license, today);
            await _accounts.SaveChangesAsync(ct);
        }
        catch
        {
            await _uploads.DeleteQuietlyAsync(identity, ct);
            await _uploads.DeleteQuietlyAsync(license, ct);
            throw;
        }

        await _uploads.DeleteQuietlyAsync(oldIdentity, ct);
        await _uploads.DeleteQuietlyAsync(oldLicense, ct);
        return await GetSessionAsync(userId, ct);
    }

    /// <summary>Alta como anfitrión particular. Requiere haber enviado el documento de identidad.</summary>
    public async Task<SessionUser> BecomeHostAsync(int userId, CancellationToken ct)
    {
        var user = await RequireActiveUserAsync(userId, ct);
        if (await _hosts.GetMembershipAsync(userId, ct) is not null)
        {
            throw new DomainException("Ya tienes una cuenta de anfitrión.");
        }

        if (user.IdentityDocumentFile is null)
        {
            throw new DomainException("Antes de publicar, envía tu documento de identidad desde tu perfil (Verificación).");
        }

        await _providers.CreateIndividualAsync(new ProviderIndividualCreateModel { UserId = userId }, ct);
        return await GetSessionAsync(userId, ct);
    }

    /// <summary>Alta de un Rent a Car: crea la empresa y su cuenta de proveedor administrada por el usuario.</summary>
    public async Task<SessionUser> RegisterCompanyAsync(int userId, CompanyCreateModel model, CancellationToken ct)
    {
        await RequireActiveUserAsync(userId, ct);
        if (await _hosts.GetMembershipAsync(userId, ct) is not null)
        {
            throw new DomainException("Ya tienes una cuenta de anfitrión o perteneces a una flota.");
        }

        var company = await _companies.CreateAsync(model, ct);
        await _providers.CreateRentACarAsync(new ProviderCompanyCreateModel { CompanyId = company.Id, ManagerUserId = userId }, ct);
        return await GetSessionAsync(userId, ct);
    }

    public async Task DeleteAccountAsync(int userId, string password, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        if (user.Role == UserRole.Admin)
        {
            throw new DomainException("Una cuenta de administrador no se puede eliminar desde la app.");
        }

        if (!_hasher.Verify(password, user.PasswordHash))
        {
            throw new FieldValidationException("password", "La contraseña no es correcta.");
        }

        if (await _accounts.CountOpenReservationsAsync(userId, ct) > 0)
        {
            throw new DomainException("Tienes reservas pendientes, confirmadas o en curso. Cancélalas o termínalas antes de eliminar tu cuenta.");
        }

        if (user.Provider is { } provider)
        {
            await _accounts.DeactivateProviderVehiclesAsync(provider.Id, ct);
        }

        var files = new[] { user.IdentityDocumentFile, user.DriverLicenseFile };
        user.Anonymize();
        await _accounts.RevokeAllRefreshTokensAsync(userId, ct);
        await _accounts.SaveChangesAsync(ct);

        foreach (var file in files)
        {
            await _uploads.DeleteQuietlyAsync(file, ct);
        }

        _logger.LogInformation("Cuenta {UserId} eliminada a petición del usuario", userId);
    }

    private async Task<User> RequireUserAsync(int userId, CancellationToken ct)
        => await _accounts.GetUserAsync(userId, ct) is { IsDeleted: false } user
            ? user
            : throw new UnauthorizedAccessException("Tu sesión ya no es válida.");

    private async Task<User> RequireActiveUserAsync(int userId, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        if (user.Status != UserStatus.Active)
        {
            throw new DomainException("Confirma tu correo para continuar.");
        }

        return user;
    }
}
