using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleRental.API.Contracts;
using VehicleRental.API.Filters;
using VehicleRental.API.Services;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Controllers;

/// <summary>Reservas desde el lado del arrendatario, más el chat y las fotos compartidas.</summary>
[ApiController]
[Route("api/reservations")]
[Authorize]
[RequireCurrentTerms]
[Produces("application/json")]
public sealed class ReservationsController : ControllerBase
{
    private readonly ReservationService _service;

    public ReservationsController(ReservationService service) => _service = service;

    [HttpPost]
    public async Task<ActionResult<ReservationView>> Create(CreateReservationRequest request, CancellationToken ct)
    {
        var view = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = view.Id }, view);
    }

    /// <summary>Detalle visible para el arrendatario, el anfitrión o un administrador.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReservationView>> Get(int id, CancellationToken ct)
        => Ok(await _service.GetViewAsync(id, ct));

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<ReservationView>> Cancel(int id, ReasonRequest request, CancellationToken ct)
        => Ok(await _service.CancelAsRenterAsync(id, request.Reason, ct));

    [HttpPost("{id:int}/review")]
    public async Task<ActionResult<ReviewModel>> Review(int id, ReviewRequest request, CancellationToken ct)
        => Ok(await _service.ReviewAsGuestAsync(id, request, ct));

    [HttpGet("{id:int}/messages")]
    public async Task<ActionResult<IReadOnlyList<MessageModel>>> Messages(int id, [FromQuery] int? after, CancellationToken ct)
        => Ok(await _service.GetMessagesAsync(id, after, ct));

    [HttpPost("{id:int}/messages")]
    public async Task<ActionResult<MessageModel>> SendMessage(int id, MessageRequest request, CancellationToken ct)
        => Ok(await _service.SendMessageAsync(id, request.Body, ct));

    /// <summary>Fotos adicionales en una inspección (arrendatario o anfitrión).</summary>
    [HttpPost("{id:int}/inspections/{inspectionId:int}/evidence")]
    [RequestSizeLimit(90 * 1024 * 1024)]
    public async Task<ActionResult<ReservationView>> AddEvidence(int id, int inspectionId, [FromForm] EvidenceForm form, CancellationToken ct)
        => Ok(await _service.AddEvidenceAsync(id, inspectionId, form, ct));
}
