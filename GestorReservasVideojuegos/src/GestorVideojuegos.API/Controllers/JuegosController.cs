using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class JuegosController : GenericController<JuegoDto, JuegoCreateDto>
{
    public JuegosController(IJuegoService service) : base(service) { }
}
