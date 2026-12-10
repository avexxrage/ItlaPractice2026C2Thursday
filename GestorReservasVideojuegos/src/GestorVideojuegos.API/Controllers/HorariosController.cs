using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class HorariosController : GenericController<HorarioDto, HorarioCreateDto>
{
    public HorariosController(IHorarioService service) : base(service) { }
}
