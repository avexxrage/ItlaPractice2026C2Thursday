using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleRental.API.Contracts;
using VehicleRental.API.Services;
using VehicleRental.Infrastructure.Exceptions;

namespace VehicleRental.API.Controllers;

[ApiController]
[Route("api/legal")]
[AllowAnonymous]
public sealed class LegalController : ControllerBase
{
    private readonly LegalDocumentService _legal;

    public LegalController(LegalDocumentService legal) => _legal = legal;

    /// <summary>Texto vigente de "terminos" o "privacidad" (con su versión).</summary>
    [HttpGet("{key}")]
    [ResponseCache(Duration = 300)]
    public ActionResult<LegalDocumentResponse> Get(string key)
        => Ok(_legal.Get(key) ?? throw new EntityNotFoundException("LegalDocument", 0));
}
