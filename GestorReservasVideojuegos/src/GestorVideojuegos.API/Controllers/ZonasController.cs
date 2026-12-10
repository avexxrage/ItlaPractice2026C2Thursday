using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class ZonasController : GenericController<ZonaDto, ZonaCreateDto>
{
    public ZonasController(IZonaService service) : base(service) { }
}
