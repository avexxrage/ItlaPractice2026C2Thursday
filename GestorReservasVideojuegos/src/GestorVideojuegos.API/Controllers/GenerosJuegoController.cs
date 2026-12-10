using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class GenerosJuegoController : GenericController<GeneroJuegoDto, GeneroJuegoCreateDto>
{
    public GenerosJuegoController(IGeneroJuegoService service) : base(service) { }
}
