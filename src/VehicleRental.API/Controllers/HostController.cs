using System.ComponentModel.DataAnnotations;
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

/// <summary>
/// Panel del anfitrión (particular o Rent a Car): flota, fotos, documentos, calendario,
/// solicitudes y gestión de cada viaje. Solo accede a sus propios vehículos y reservas.
/// </summary>
[ApiController]
[Route("api/host")]
[Authorize]
[RequireCurrentTerms]
[Produces("application/json")]
public sealed class HostController : ControllerBase
{
    private readonly AccessService _access;
    private readonly IHostRepository _hosts;
    private readonly IVehicleRepository _vehicles;
    private readonly ICatalogRepository _catalog;
    private readonly IVehicleDocumentRepository _documents;
    private readonly IVehicleAvailabilityRepository _availability;
    private readonly IReservationRepository _reservations;
    private readonly ICompanyRepository _companies;
    private readonly ReservationService _service;
    private readonly UploadService _uploads;
    private readonly NotificationService _notifications;
    private readonly CurrentUser _currentUser;

    public HostController(
        AccessService access,
        IHostRepository hosts,
        IVehicleRepository vehicles,
        ICatalogRepository catalog,
        IVehicleDocumentRepository documents,
        IVehicleAvailabilityRepository availability,
        IReservationRepository reservations,
        ICompanyRepository companies,
        ReservationService service,
        UploadService uploads,
        NotificationService notifications,
        CurrentUser currentUser)
    {
        _access = access;
        _hosts = hosts;
        _vehicles = vehicles;
        _catalog = catalog;
        _documents = documents;
        _availability = availability;
        _reservations = reservations;
        _companies = companies;
        _service = service;
        _uploads = uploads;
        _notifications = notifications;
        _currentUser = currentUser;
    }

    // ---------- Tablero ----------

    [HttpGet("dashboard")]
    public async Task<ActionResult<HostDashboardModel>> Dashboard(CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        return Ok(await _hosts.GetDashboardAsync(host.ProviderId, DateTime.UtcNow, ct));
    }

    [HttpGet("earnings")]
    public async Task<ActionResult<HostEarningsModel>> Earnings(CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        return Ok(await _reservations.GetHostEarningsAsync(host.ProviderId, ct));
    }

    /// <summary>Calendario de toda la flota (reservas y bloqueos) en un rango de hasta 62 días.</summary>
    [HttpGet("calendar")]
    public async Task<ActionResult<IReadOnlyList<FleetCalendarRowModel>>> Calendar([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        var start = (from ?? DateTime.UtcNow.Date).ToUniversalTime();
        var end = (to ?? start.AddDays(14)).ToUniversalTime();
        if (end <= start || end > start.AddDays(62))
        {
            end = start.AddDays(14);
        }

        return Ok(await _hosts.GetFleetCalendarAsync(host.ProviderId, start, end, ct));
    }

    // ---------- Vehículos ----------

    [HttpGet("vehicles")]
    public async Task<ActionResult<IReadOnlyList<VehicleModel>>> Vehicles(CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        return Ok(await _vehicles.GetModelsAsync(new VehicleFilterModel { ProviderId = host.ProviderId }, ct));
    }

    [HttpGet("vehicles/{id:int}")]
    public async Task<ActionResult<VehicleDetailModel>> Vehicle(int id, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _catalog.GetDetailAsync(id, includeUnpublished: true, ct));
    }

    [HttpGet("vehicles/{id:int}/edit")]
    public async Task<ActionResult<VehicleModel>> VehicleForEdit(int id, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _vehicles.GetModelByIdAsync(id, ct));
    }

    [HttpPost("vehicles")]
    public async Task<ActionResult<VehicleModel>> CreateVehicle(VehicleCreateModel request, CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        RequireLocation(request.Province, request.City, request.PickupAddress);
        var vehicle = await _vehicles.CreateAsync(request with { ProviderId = host.ProviderId }, ct);
        return CreatedAtAction(nameof(VehicleForEdit), new { id = vehicle.Id }, vehicle);
    }

    [HttpPut("vehicles/{id:int}")]
    public async Task<ActionResult<VehicleModel>> UpdateVehicle(int id, VehicleUpdateModel request, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        RequireLocation(request.Province, request.City, request.PickupAddress);
        return Ok(await _vehicles.UpdateAsync(id, request, ct));
    }

    [HttpDelete("vehicles/{id:int}")]
    public async Task<IActionResult> DeleteVehicle(int id, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        var photos = await _vehicles.GetPhotosAsync(id, ct);
        var documents = await _documents.GetByVehicleAsync(id, ct);
        await _vehicles.DeleteAsync(id, ct);
        foreach (var key in photos.Select(p => p.FileReference).Concat(documents.Select(d => d.FileReference)))
        {
            await _uploads.DeleteQuietlyAsync(key, ct);
        }

        return NoContent();
    }

    /// <summary>Publica el vehículo. Requiere cuenta verificada, ubicación y al menos una foto.</summary>
    [HttpPost("vehicles/{id:int}/publish")]
    public async Task<ActionResult<VehicleModel>> Publish(int id, CancellationToken ct)
    {
        var host = await _access.RequireVehicleAsync(id, ct);
        if (!AccessService.IsVerified(host))
        {
            throw new ForbiddenException("Tu cuenta de anfitrión aún está en revisión. Te avisaremos cuando esté verificada para publicar.");
        }

        return Ok(await _vehicles.PublishAsync(id, ct));
    }

    [HttpPost("vehicles/{id:int}/pause")]
    public async Task<ActionResult<VehicleModel>> Pause(int id, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _vehicles.DeactivateAsync(id, ct));
    }

    [HttpPost("vehicles/{id:int}/maintenance")]
    public async Task<ActionResult<VehicleModel>> Maintenance(int id, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _vehicles.SendToMaintenanceAsync(id, ct));
    }

    // ---------- Fotos ----------

    [HttpPost("vehicles/{id:int}/photos")]
    [RequestSizeLimit(90 * 1024 * 1024)]
    public async Task<ActionResult<IReadOnlyList<VehiclePhotoModel>>> AddPhotos(int id, [FromForm] List<IFormFile> photos, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        if (photos.Count == 0)
        {
            throw new FieldValidationException("photos", "Selecciona al menos una foto.");
        }

        foreach (var photo in photos)
        {
            var key = await _uploads.SaveImageAsync(photo, "vehicles", "photos", ct);
            try
            {
                await _vehicles.AddPhotoAsync(id, key, ct);
            }
            catch
            {
                await _uploads.DeleteQuietlyAsync(key, ct);
                throw;
            }
        }

        return Ok(await _vehicles.GetPhotosAsync(id, ct));
    }

    [HttpDelete("vehicles/{id:int}/photos/{photoId:int}")]
    public async Task<ActionResult<IReadOnlyList<VehiclePhotoModel>>> RemovePhoto(int id, int photoId, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        var key = await _vehicles.RemovePhotoAsync(id, photoId, ct);
        await _uploads.DeleteQuietlyAsync(key, ct);
        return Ok(await _vehicles.GetPhotosAsync(id, ct));
    }

    [HttpPost("vehicles/{id:int}/photos/{photoId:int}/cover")]
    public async Task<ActionResult<IReadOnlyList<VehiclePhotoModel>>> SetCover(int id, int photoId, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _vehicles.SetCoverPhotoAsync(id, photoId, ct));
    }

    // ---------- Documentos del vehículo ----------

    [HttpGet("vehicles/{id:int}/documents")]
    public async Task<ActionResult<IReadOnlyList<VehicleDocumentModel>>> Documents(int id, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _documents.GetByVehicleAsync(id, ct));
    }

    [HttpPost("vehicles/{id:int}/documents")]
    [RequestSizeLimit(15 * 1024 * 1024)]
    public async Task<ActionResult<VehicleDocumentModel>> AddDocument(int id, [FromForm] VehicleDocumentForm form, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        var key = await _uploads.SaveDocumentAsync(form.File, "documents", "file", ct);
        try
        {
            return Ok(await _documents.CreateAsync(new VehicleDocumentCreateModel
            {
                VehicleId = id,
                DocumentType = form.DocumentType,
                DocumentNumber = form.DocumentNumber,
                ExpirationDate = form.ExpirationDate,
                FileReference = key,
            }, ct));
        }
        catch
        {
            await _uploads.DeleteQuietlyAsync(key, ct);
            throw;
        }
    }

    [HttpDelete("vehicles/{id:int}/documents/{documentId:int}")]
    public async Task<IActionResult> DeleteDocument(int id, int documentId, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        var document = await _documents.GetModelByIdAsync(documentId, ct);
        if (document.VehicleId != id)
        {
            return NotFound();
        }

        await _documents.DeleteAsync(documentId, ct);
        await _uploads.DeleteQuietlyAsync(document.FileReference, ct);
        return NoContent();
    }

    // ---------- Disponibilidad ----------

    [HttpGet("vehicles/{id:int}/blocks")]
    public async Task<ActionResult<IReadOnlyList<VehicleAvailabilityModel>>> Blocks(int id, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _availability.GetByVehicleAsync(id, ct));
    }

    /// <summary>Bloquea fechas (uso personal, mantenimiento o reservas tomadas fuera de la app).</summary>
    [HttpPost("vehicles/{id:int}/blocks")]
    public async Task<ActionResult<VehicleAvailabilityModel>> AddBlock(int id, AvailabilityBlockRequest request, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        return Ok(await _availability.CreateAsync(new VehicleAvailabilityCreateModel
        {
            VehicleId = id,
            StartDate = request.StartDate.ToUniversalTime(),
            EndDate = request.EndDate.ToUniversalTime(),
            IsAvailable = false,
            Notes = request.Notes,
        }, ct));
    }

    [HttpDelete("vehicles/{id:int}/blocks/{blockId:int}")]
    public async Task<IActionResult> DeleteBlock(int id, int blockId, CancellationToken ct)
    {
        await _access.RequireVehicleAsync(id, ct);
        var block = await _availability.GetModelByIdAsync(blockId, ct);
        if (block.VehicleId != id)
        {
            return NotFound();
        }

        await _availability.DeleteAsync(blockId, ct);
        return NoContent();
    }

    // ---------- Reservas ----------

    [HttpGet("reservations")]
    public async Task<ActionResult<IReadOnlyList<ReservationSummaryModel>>> Reservations([FromQuery] ReservationStatus? status, CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        return Ok(await _reservations.GetForProviderAsync(host.ProviderId, status, ct));
    }

    [HttpPost("reservations/{id:int}/accept")]
    public async Task<ActionResult<ReservationView>> Accept(int id, CancellationToken ct) => Ok(await _service.AcceptAsync(id, ct));

    [HttpPost("reservations/{id:int}/decline")]
    public async Task<ActionResult<ReservationView>> Decline(int id, ReasonRequest request, CancellationToken ct)
        => Ok(await _service.DeclineAsync(id, request.Reason, ct));

    [HttpPost("reservations/{id:int}/cancel")]
    public async Task<ActionResult<ReservationView>> Cancel(int id, ReasonRequest request, CancellationToken ct)
        => Ok(await _service.CancelAsHostAsync(id, request.Reason, ct));

    [HttpPost("reservations/{id:int}/deposit")]
    public async Task<ActionResult<ReservationView>> Deposit(int id, DepositHoldRequest request, CancellationToken ct)
        => Ok(await _service.RegisterDepositAsync(id, request, ct));

    [HttpPost("reservations/{id:int}/inspections")]
    [RequestSizeLimit(160 * 1024 * 1024)]
    public async Task<ActionResult<ReservationView>> Inspection(int id, [FromForm] InspectionForm form, CancellationToken ct)
        => Ok(await _service.RegisterInspectionAsync(id, form, ct));

    [HttpPost("reservations/{id:int}/start")]
    public async Task<ActionResult<ReservationView>> Start(int id, CancellationToken ct) => Ok(await _service.StartAsync(id, ct));

    [HttpPost("reservations/{id:int}/complete")]
    public async Task<ActionResult<ReservationView>> Complete(int id, CancellationToken ct) => Ok(await _service.CompleteAsync(id, ct));

    [HttpPost("reservations/{id:int}/claims")]
    public async Task<ActionResult<ReservationView>> Claim(int id, DamageClaimRequest request, CancellationToken ct)
        => Ok(await _service.OpenClaimAsync(id, request, ct));

    [HttpPost("reservations/{id:int}/release-deposit")]
    public async Task<ActionResult<ReservationView>> ReleaseDeposit(int id, CancellationToken ct) => Ok(await _service.ReleaseDepositAsync(id, ct));

    [HttpPost("reservations/{id:int}/review")]
    public async Task<ActionResult<ReviewModel>> Review(int id, ReviewRequest request, CancellationToken ct)
        => Ok(await _service.ReviewAsHostAsync(id, request, ct));

    // ---------- Empresa y equipo ----------

    [HttpGet("company")]
    public async Task<ActionResult<CompanyModel>> Company(CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        var companyId = await CompanyIdAsync(host, ct);
        return Ok(await _companies.GetModelByIdAsync(companyId, ct));
    }

    [HttpPut("company")]
    public async Task<ActionResult<CompanyModel>> UpdateCompany(CompanyUpdateModel request, CancellationToken ct)
    {
        var host = await _access.RequireHostOwnerAsync(ct);
        var companyId = await CompanyIdAsync(host, ct);
        return Ok(await _companies.UpdateAsync(companyId, request, ct));
    }

    [HttpGet("team")]
    public async Task<ActionResult<IReadOnlyList<TeamMemberModel>>> Team(CancellationToken ct)
    {
        var host = await _access.RequireHostAsync(ct);
        return Ok(await _hosts.GetTeamAsync(host.ProviderId, ct));
    }

    /// <summary>Agrega a una persona (ya registrada) para que ayude a administrar la flota.</summary>
    [HttpPost("team")]
    public async Task<ActionResult<TeamMemberModel>> AddMember(AddMemberRequest request, CancellationToken ct)
    {
        var host = await _access.RequireHostOwnerAsync(ct);
        var member = await _hosts.AddMemberAsync(host.ProviderId, request.Email, ct);
        await _notifications.NotifyAsync(member.UserId, "Te agregaron a un equipo",
            $"Ahora puedes administrar la flota de {host.CompanyName ?? "un anfitrión"}.", "/anfitrion", true, ct);
        return Ok(member);
    }

    [HttpDelete("team/{userId:int}")]
    public async Task<IActionResult> RemoveMember(int userId, CancellationToken ct)
    {
        var host = await _access.RequireHostOwnerAsync(ct);
        if (userId == _currentUser.Id)
        {
            throw new FieldValidationException("userId", "No puedes quitarte a ti mismo.");
        }

        await _hosts.RemoveMemberAsync(host.ProviderId, userId, ct);
        return NoContent();
    }

    private async Task<int> CompanyIdAsync(HostMembershipModel host, CancellationToken ct)
    {
        if (host.Type != ProviderType.RentACarCompany)
        {
            throw new FieldValidationException("company", "Tu cuenta es de anfitrión particular.");
        }

        var companies = await _companies.GetModelsAsync(ct);
        return companies.First(c => c.ProviderId == host.ProviderId).Id;
    }

    private static void RequireLocation(string? province, string? city, string? address)
    {
        if (string.IsNullOrWhiteSpace(province))
        {
            throw new FieldValidationException("province", "Elige la provincia.");
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            throw new FieldValidationException("city", "Escribe la ciudad o sector.");
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new FieldValidationException("pickupAddress", "Escribe la dirección de entrega.");
        }
    }
}

public sealed record AddMemberRequest
{
    [Required(ErrorMessage = "Escribe el correo."), EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; init; } = string.Empty;
}
