using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class PagosController : GenericController<PagoDto, PagoCreateDto>
{
    public PagosController(IPagoService service) : base(service) { }
}
