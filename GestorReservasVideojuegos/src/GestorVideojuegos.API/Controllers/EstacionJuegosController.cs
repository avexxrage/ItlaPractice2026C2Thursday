using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class EstacionJuegosController : GenericController<EstacionJuegoDto, EstacionJuegoCreateDto>
{
    public EstacionJuegosController(IEstacionJuegoService service) : base(service) { }
}
