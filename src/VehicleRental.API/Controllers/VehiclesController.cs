using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleRental.API.Contracts;
using VehicleRental.API.Services;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Controllers;

/// <summary>Búsqueda pública de vehículos publicados (no requiere sesión).</summary>
[ApiController]
[Route("api/vehicles")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class VehiclesController : ControllerBase
{
    private readonly ICatalogRepository _catalog;
    private readonly ReservationService _reservations;

    public VehiclesController(ICatalogRepository catalog, ReservationService reservations)
    {
        _catalog = catalog;
        _reservations = reservations;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<VehicleCardModel>>> Search([FromQuery] VehicleSearchFilter filter, CancellationToken ct)
        => Ok(await _catalog.SearchAsync(filter with { VehicleIds = null }, ct));

    [HttpGet("provinces")]
    public async Task<ActionResult<IReadOnlyList<string>>> Provinces(CancellationToken ct)
        => Ok(await _catalog.GetProvincesAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VehicleDetailModel>> Get(int id, CancellationToken ct)
        => Ok(await _catalog.GetDetailAsync(id, includeUnpublished: false, ct));

    /// <summary>Fechas ocupadas para el calendario (máximo 6 meses).</summary>
    [HttpGet("{id:int}/calendar")]
    public async Task<ActionResult<IReadOnlyList<BusyRangeModel>>> Calendar(int id, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var start = (from ?? DateTime.UtcNow).ToUniversalTime();
        var end = (to ?? start.AddMonths(3)).ToUniversalTime();
        if (end <= start || end > start.AddMonths(6))
        {
            end = start.AddMonths(3);
        }

        return Ok(await _catalog.GetBusyRangesAsync(id, start, end, ct));
    }

    [HttpGet("{id:int}/reviews")]
    public async Task<ActionResult<PagedResult<ReviewModel>>> Reviews(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await _catalog.GetReviewsAsync(id, page, pageSize, ct));

    /// <summary>Precio total y depósito estimado para unas fechas, antes de reservar.</summary>
    [HttpGet("{id:int}/quote")]
    public async Task<ActionResult<QuoteResponse>> Quote(int id, [FromQuery] DateTime start, [FromQuery] DateTime end, [FromQuery] bool delivery, CancellationToken ct)
        => Ok(await _reservations.QuoteAsync(id, start, end, delivery, ct));
}
