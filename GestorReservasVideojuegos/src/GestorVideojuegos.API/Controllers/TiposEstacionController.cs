using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class TiposEstacionController : GenericController<TipoEstacionDto, TipoEstacionCreateDto>
{
    public TiposEstacionController(ITipoEstacionService service) : base(service) { }
}
