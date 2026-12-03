using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleRental.API.Contracts;
using VehicleRental.API.Filters;
using VehicleRental.API.Security;
using VehicleRental.API.Services;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Controllers;

/// <summary>Todo lo que pertenece al usuario autenticado: perfil, verificación, viajes, favoritos y avisos.</summary>
[ApiController]
[Route("api/me")]
[Authorize]
[Produces("application/json")]
public sealed class MeController : ControllerBase
{
    private readonly AccountService _accounts;
    private readonly CurrentUser _currentUser;
    private readonly IReservationRepository _reservations;
    private readonly ICommunicationRepository _communication;
    private readonly ICatalogRepository _catalog;

    public MeController(
        AccountService accounts,
        CurrentUser currentUser,
        IReservationRepository reservations,
        ICommunicationRepository communication,
        ICatalogRepository catalog)
    {
        _accounts = accounts;
        _currentUser = currentUser;
        _reservations = reservations;
        _communication = communication;
        _catalog = catalog;
    }

    [HttpGet]
    public async Task<ActionResult<SessionUser>> Get(CancellationToken ct)
        => Ok(await _accounts.GetSessionAsync(_currentUser.Id, ct));

    [HttpPut("profile")]
    public async Task<ActionResult<SessionUser>> UpdateProfile(UpdateProfileRequest request, CancellationToken ct)
        => Ok(await _accounts.UpdateProfileAsync(_currentUser.Id, request, ct));

    /// <summary>Acepta la versión vigente de los Términos y la Política de Privacidad.</summary>
    [HttpPost("terms")]
    public async Task<ActionResult<SessionUser>> AcceptTerms(AcceptTermsRequest request, CancellationToken ct)
        => Ok(await _accounts.AcceptTermsAsync(_currentUser.Id, request, _currentUser.IpAddress, _currentUser.UserAgent, ct));

    /// <summary>Envía la licencia y el documento de identidad para poder alquilar.</summary>
    [HttpPost("renter-documents")]
    [RequireCurrentTerms]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<SessionUser>> SubmitRenterDocuments([FromForm] RenterDocumentsForm form, CancellationToken ct)
        => Ok(await _accounts.SubmitRenterDocumentsAsync(_currentUser.Id, form, ct));

    /// <summary>Activa la cuenta de anfitrión particular.</summary>
    [HttpPost("host")]
    [RequireCurrentTerms]
    public async Task<ActionResult<SessionUser>> BecomeHost(CancellationToken ct)
        => Ok(await _accounts.BecomeHostAsync(_currentUser.Id, ct));

    /// <summary>Registra un Rent a Car administrado por el usuario.</summary>
    [HttpPost("company")]
    [RequireCurrentTerms]
    public async Task<ActionResult<SessionUser>> RegisterCompany(CompanyCreateModel request, CancellationToken ct)
        => Ok(await _accounts.RegisterCompanyAsync(_currentUser.Id, request, ct));

    /// <summary>Elimina la cuenta y los datos personales (exigido por Google Play).</summary>
    [HttpPost("delete")]
    public async Task<IActionResult> DeleteAccount(DeleteAccountRequest request, CancellationToken ct)
    {
        await _accounts.DeleteAccountAsync(_currentUser.Id, request.Password, ct);
        return NoContent();
    }

    [HttpGet("trips")]
    public async Task<ActionResult<IReadOnlyList<ReservationSummaryModel>>> Trips([FromQuery] ReservationStatus? status, CancellationToken ct)
        => Ok(await _reservations.GetForRenterAsync(_currentUser.Id, status, ct));

    [HttpGet("favorites")]
    public async Task<ActionResult<IReadOnlyList<VehicleCardModel>>> Favorites(CancellationToken ct)
    {
        var ids = await _communication.GetFavoriteIdsAsync(_currentUser.Id, ct);
        if (ids.Count == 0)
        {
            return Ok(Array.Empty<VehicleCardModel>());
        }

        var result = await _catalog.SearchAsync(new VehicleSearchFilter { VehicleIds = ids.ToArray(), PageSize = 50 }, ct);
        return Ok(result.Items);
    }

    [HttpGet("favorites/ids")]
    public async Task<ActionResult<IReadOnlyList<int>>> FavoriteIds(CancellationToken ct)
        => Ok(await _communication.GetFavoriteIdsAsync(_currentUser.Id, ct));

    /// <summary>Agrega o quita un favorito. Devuelve si quedó guardado.</summary>
    [HttpPost("favorites/{vehicleId:int}")]
    public async Task<ActionResult<object>> ToggleFavorite(int vehicleId, CancellationToken ct)
        => Ok(new { saved = await _communication.ToggleFavoriteAsync(_currentUser.Id, vehicleId, ct) });

    [HttpGet("notifications")]
    public async Task<ActionResult<PagedResult<NotificationModel>>> Notifications([FromQuery] int page = 1, CancellationToken ct = default)
        => Ok(await _communication.GetNotificationsAsync(_currentUser.Id, page, 20, ct));

    [HttpPost("notifications/read")]
    public async Task<IActionResult> MarkNotificationsRead([FromQuery] int? id, CancellationToken ct)
    {
        await _communication.MarkNotificationsReadAsync(_currentUser.Id, id, ct);
        return NoContent();
    }

    [HttpGet("inbox")]
    public async Task<ActionResult<InboxSummaryModel>> Inbox(CancellationToken ct)
        => Ok(await _communication.GetInboxSummaryAsync(_currentUser.Id, ct));
}
