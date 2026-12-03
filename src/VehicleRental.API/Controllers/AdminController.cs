using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleRental.API.Contracts;
using VehicleRental.API.Security;
using VehicleRental.API.Services;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Controllers;

/// <summary>Panel de administración: verificaciones, documentos, reclamaciones y usuarios.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminRepository _admin;
    private readonly IAccountRepository _accounts;
    private readonly IUserRepository _users;
    private readonly IProviderRepository _providers;
    private readonly ICompanyRepository _companies;
    private readonly IVehicleDocumentRepository _documents;
    private readonly IDamageClaimRepository _claims;
    private readonly ISecurityDepositRepository _deposits;
    private readonly IReservationRepository _reservations;
    private readonly NotificationService _notifications;
    private readonly CurrentUser _currentUser;

    public AdminController(
        IAdminRepository admin,
        IAccountRepository accounts,
        IUserRepository users,
        IProviderRepository providers,
        ICompanyRepository companies,
        IVehicleDocumentRepository documents,
        IDamageClaimRepository claims,
        ISecurityDepositRepository deposits,
        IReservationRepository reservations,
        NotificationService notifications,
        CurrentUser currentUser)
    {
        _admin = admin;
        _accounts = accounts;
        _users = users;
        _providers = providers;
        _companies = companies;
        _documents = documents;
        _claims = claims;
        _deposits = deposits;
        _reservations = reservations;
        _notifications = notifications;
        _currentUser = currentUser;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsModel>> Stats(CancellationToken ct) => Ok(await _admin.GetStatsAsync(ct));

    // ---------- Usuarios ----------

    [HttpGet("users")]
    public async Task<ActionResult<PagedResult<AdminUserModel>>> Users([FromQuery] string? search, [FromQuery] int page = 1, CancellationToken ct = default)
        => Ok(await _admin.GetUsersAsync(search, page, 25, ct));

    [HttpPost("users/{id:int}/suspend")]
    public async Task<IActionResult> Suspend(int id, ReasonRequest request, CancellationToken ct)
    {
        if (id == _currentUser.Id)
        {
            throw new FieldValidationException("id", "No puedes suspender tu propia cuenta.");
        }

        await _users.SuspendAsync(id, ct);
        await _accounts.RevokeAllRefreshTokensAsync(id, ct);
        await _accounts.SaveChangesAsync(ct);
        await _notifications.NotifyAsync(id, "Cuenta suspendida", $"Motivo: {request.Reason}", null, true, ct);
        return NoContent();
    }

    [HttpPost("users/{id:int}/reactivate")]
    public async Task<IActionResult> Reactivate(int id, CancellationToken ct)
    {
        var user = await _accounts.GetUserAsync(id, ct) ?? throw new DomainException("El usuario no existe.");
        user.Reactivate();
        await _accounts.SaveChangesAsync(ct);
        await _notifications.NotifyAsync(id, "Cuenta reactivada", "Ya puedes volver a usar la app.", "/", true, ct);
        return NoContent();
    }

    // ---------- Verificación de arrendatarios ----------

    [HttpGet("renter-verifications")]
    public async Task<ActionResult<IReadOnlyList<RenterVerificationModel>>> RenterVerifications(CancellationToken ct)
        => Ok(await _admin.GetPendingRenterVerificationsAsync(ct));

    [HttpGet("renter-verifications/{userId:int}")]
    public async Task<ActionResult<RenterVerificationModel>> RenterVerification(int userId, CancellationToken ct)
        => Ok(await _admin.GetRenterVerificationAsync(userId, ct));

    [HttpPost("renter-verifications/{userId:int}/approve")]
    public async Task<IActionResult> ApproveRenter(int userId, CancellationToken ct)
    {
        var user = await _accounts.GetUserAsync(userId, ct) ?? throw new DomainException("El usuario no existe.");
        if (user.RenterDocumentsSubmittedAt is null)
        {
            throw new DomainException("El usuario no ha enviado sus documentos.");
        }

        user.VerifyAsRenter();
        await _accounts.SaveChangesAsync(ct);
        await _notifications.NotifyAsync(userId, "¡Tu cuenta está verificada!", "Ya puedes reservar vehículos.", "/", true, ct);
        return NoContent();
    }

    [HttpPost("renter-verifications/{userId:int}/reject")]
    public async Task<IActionResult> RejectRenter(int userId, ReasonRequest request, CancellationToken ct)
    {
        var user = await _accounts.GetUserAsync(userId, ct) ?? throw new DomainException("El usuario no existe.");
        user.RejectRenterVerification(request.Reason);
        await _accounts.SaveChangesAsync(ct);
        await _notifications.NotifyAsync(userId, "Revisa tus documentos", $"No pudimos verificar tu cuenta: {request.Reason}", "/cuenta/verificacion", true, ct);
        return NoContent();
    }

    // ---------- Anfitriones y empresas ----------

    [HttpGet("providers")]
    public async Task<ActionResult<IReadOnlyList<ProviderModel>>> Providers([FromQuery] VerificationStatus? status, CancellationToken ct)
    {
        var providers = await _providers.GetModelsAsync(ct);
        return Ok(status is null ? providers : providers.Where(p => p.VerificationStatus == status).ToList());
    }

    [HttpPost("providers/{id:int}/verify")]
    public async Task<ActionResult<ProviderModel>> VerifyProvider(int id, CancellationToken ct)
    {
        var provider = await _providers.VerifyAsync(id, ct);
        await _notifications.NotifyAsync(provider.UserId, "¡Cuenta de anfitrión verificada!", "Ya puedes publicar tus vehículos.", "/anfitrion", true, ct);
        return Ok(provider);
    }

    [HttpPost("providers/{id:int}/reject")]
    public async Task<ActionResult<ProviderModel>> RejectProvider(int id, ReasonRequest request, CancellationToken ct)
    {
        var provider = await _providers.RejectAsync(id, ct);
        await _notifications.NotifyAsync(provider.UserId, "Cuenta de anfitrión no aprobada", $"Motivo: {request.Reason}", "/anfitrion", true, ct);
        return Ok(provider);
    }

    [HttpGet("companies")]
    public async Task<ActionResult<IReadOnlyList<CompanyModel>>> Companies(CancellationToken ct) => Ok(await _companies.GetModelsAsync(ct));

    [HttpPost("companies/{id:int}/verify")]
    public async Task<ActionResult<CompanyModel>> VerifyCompany(int id, CancellationToken ct) => Ok(await _companies.VerifyAsync(id, ct));

    [HttpPost("companies/{id:int}/reject")]
    public async Task<ActionResult<CompanyModel>> RejectCompany(int id, CancellationToken ct) => Ok(await _companies.RejectAsync(id, ct));

    // ---------- Documentos de vehículos ----------

    [HttpGet("vehicle-documents")]
    public async Task<ActionResult<IReadOnlyList<PendingDocumentModel>>> VehicleDocuments(CancellationToken ct)
        => Ok(await _admin.GetPendingVehicleDocumentsAsync(ct));

    [HttpPost("vehicle-documents/{id:int}/approve")]
    public async Task<ActionResult<VehicleDocumentModel>> ApproveDocument(int id, CancellationToken ct) => Ok(await _documents.ApproveAsync(id, ct));

    [HttpPost("vehicle-documents/{id:int}/reject")]
    public async Task<ActionResult<VehicleDocumentModel>> RejectDocument(int id, ReasonRequest request, CancellationToken ct)
        => Ok(await _documents.RejectAsync(id, request.Reason, ct));

    // ---------- Reclamaciones y depósitos ----------

    [HttpGet("claims")]
    public async Task<ActionResult<IReadOnlyList<OpenClaimModel>>> Claims(CancellationToken ct) => Ok(await _admin.GetOpenClaimsAsync(ct));

    [HttpPost("claims/{id:int}/review")]
    public async Task<ActionResult<DamageClaimModel>> StartReview(int id, CancellationToken ct) => Ok(await _claims.StartReviewAsync(id, ct));

    /// <summary>Acepta la reclamación (exige inspección vinculada con fotos).</summary>
    [HttpPost("claims/{id:int}/accept")]
    public async Task<ActionResult<DamageClaimModel>> AcceptClaim(int id, ResolutionRequest request, CancellationToken ct)
    {
        var claim = await _claims.AcceptAsync(id, request.Notes, ct);
        await NotifyClaimAsync(claim, "Reclamación aceptada", request.Notes, ct);
        return Ok(claim);
    }

    [HttpPost("claims/{id:int}/reject")]
    public async Task<ActionResult<DamageClaimModel>> RejectClaim(int id, ResolutionRequest request, CancellationToken ct)
    {
        var claim = await _claims.RejectAsync(id, request.Notes, ct);
        await NotifyClaimAsync(claim, "Reclamación rechazada", request.Notes, ct);
        return Ok(claim);
    }

    [HttpPost("deposits/{id:int}/retain")]
    public async Task<ActionResult<SecurityDepositModel>> Retain(int id, RetainDepositRequest request, CancellationToken ct)
        => Ok(await _deposits.RetainAsync(id, new SecurityDepositRetainModel { DamageClaimId = request.DamageClaimId, Amount = request.Amount, Notes = request.Notes }, ct));

    [HttpPost("deposits/{id:int}/release")]
    public async Task<ActionResult<SecurityDepositModel>> Release(int id, CancellationToken ct) => Ok(await _deposits.ReleaseAsync(id, ct));

    private async Task NotifyClaimAsync(DamageClaimModel claim, string title, string notes, CancellationToken ct)
    {
        var participants = await _reservations.GetParticipantsAsync(claim.ReservationId, ct);
        await _notifications.NotifyAsync(participants.RenterId, title, notes, $"/viajes/{claim.ReservationId}", true, ct);
        await _notifications.NotifyAsync(participants.ProviderUserId, title, notes, $"/anfitrion/reservas/{claim.ReservationId}", true, ct);
    }
}
