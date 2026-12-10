using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;

namespace GestorVideojuegos.API.Controllers;

public class ClientesController : GenericController<ClienteDto, ClienteCreateDto>
{
    public ClientesController(IClienteService service) : base(service) { }
}
