using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class MantenimientosController : GenericController<MantenimientoDto, MantenimientoCreateDto>
{
    public MantenimientosController(IMantenimientoService service) : base(service) { }
}
