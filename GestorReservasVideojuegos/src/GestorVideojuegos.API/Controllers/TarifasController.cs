using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class TarifasController : GenericController<TarifaDto, TarifaCreateDto>
{
    public TarifasController(ITarifaService service) : base(service) { }
}
