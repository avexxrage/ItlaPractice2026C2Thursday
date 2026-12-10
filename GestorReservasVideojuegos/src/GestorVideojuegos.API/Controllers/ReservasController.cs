using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GestorVideojuegos.API.Controllers;

public class ReservasController : GenericController<ReservaDto, ReservaCreateDto>
{
    private readonly IReservaService _reservas;

    public ReservasController(IReservaService service) : base(service) => _reservas = service;

    /// <summary>Precio y disponibilidad de una posible reserva, sin guardarla.</summary>
    [HttpGet("cotizar")]
    public async Task<ActionResult<CotizacionDto>> Cotizar(
        [FromQuery] int estacionId, [FromQuery] DateTime inicio, [FromQuery] DateTime fin, [FromQuery] int? clienteId)
        => Ok(await _reservas.CotizarAsync(estacionId, inicio, fin, clienteId));

    /// <summary>Reservas de un día (por defecto, hoy).</summary>
    [HttpGet("agenda")]
    public async Task<ActionResult<IEnumerable<ReservaDto>>> Agenda([FromQuery] DateTime? fecha)
        => Ok(await _reservas.GetAgendaAsync(fecha ?? DateTime.Today));

    [HttpPost("{id:int}/confirmar")]
    public async Task<ActionResult<ReservaDto>> Confirmar(int id) => Ok(await _reservas.ConfirmarAsync(id));

    [HttpPost("{id:int}/iniciar")]
    public async Task<ActionResult<ReservaDto>> Iniciar(int id) => Ok(await _reservas.IniciarAsync(id));

    [HttpPost("{id:int}/finalizar")]
    public async Task<ActionResult<ReservaDto>> Finalizar(int id) => Ok(await _reservas.FinalizarAsync(id));

    [HttpPost("{id:int}/cancelar")]
    public async Task<ActionResult<ReservaDto>> Cancelar(int id) => Ok(await _reservas.CancelarAsync(id));

    [HttpPost("{id:int}/no-asistio")]
    public async Task<ActionResult<ReservaDto>> NoAsistio(int id) => Ok(await _reservas.MarcarNoAsistioAsync(id));
}
