using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GestorVideojuegos.API.Controllers;

public class EstacionesController : GenericController<EstacionDto, EstacionCreateDto>
{
    private readonly IEstacionService _estaciones;

    public EstacionesController(IEstacionService service) : base(service) => _estaciones = service;

    /// <summary>Estaciones libres entre <paramref name="inicio"/> y <paramref name="fin"/>.</summary>
    /// <example>GET api/estaciones/disponibles?inicio=2026-12-10T15:00&amp;fin=2026-12-10T17:00</example>
    [HttpGet("disponibles")]
    public async Task<ActionResult<IEnumerable<EstacionDto>>> Disponibles(
        [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int? tipoEstacionId)
        => Ok(await _estaciones.GetDisponiblesAsync(inicio, fin, tipoEstacionId));
}
