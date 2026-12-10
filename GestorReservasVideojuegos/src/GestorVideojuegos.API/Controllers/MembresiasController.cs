using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class MembresiasController : GenericController<MembresiaDto, MembresiaCreateDto>
{
    public MembresiasController(IMembresiaService service) : base(service) { }
}
