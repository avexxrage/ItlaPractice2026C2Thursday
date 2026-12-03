using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using VehicleRental.API.Security;
using VehicleRental.API.Services;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.API.Controllers;

/// <summary>
/// Sirve los archivos subidos. Las fotos de vehículos son públicas; documentos de identidad,
/// licencias, documentos del vehículo y fotos de inspección solo los ven las personas involucradas.
/// </summary>
[ApiController]
[Route("api/files")]
public sealed class FilesController : ControllerBase
{
    private readonly IFileStorage _storage;
    private readonly IFileReferenceRepository _references;
    private readonly AccessService _access;
    private readonly CurrentUser _currentUser;

    public FilesController(IFileStorage storage, IFileReferenceRepository references, AccessService access, CurrentUser currentUser)
    {
        _storage = storage;
        _references = references;
        _access = access;
        _currentUser = currentUser;
    }

    [HttpGet("{**key}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(string key, CancellationToken ct)
    {
        if (!_storage.IsValidKey(key))
        {
            return NotFound();
        }

        var isPublic = key.StartsWith("vehicles/", StringComparison.Ordinal);
        if (!isPublic)
        {
            if (_currentUser.IdOrNull is null)
            {
                return Unauthorized();
            }

            if (!await CanReadPrivateAsync(key, ct))
            {
                return NotFound();
            }
        }

        var stream = await _storage.OpenReadAsync(key, ct);
        if (stream is null)
        {
            return NotFound();
        }

        Response.Headers[HeaderNames.CacheControl] = isPublic ? "public, max-age=604800, immutable" : "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(stream, UploadService.ContentTypeFor(key), enableRangeProcessing: true);
    }

    private async Task<bool> CanReadPrivateAsync(string key, CancellationToken ct)
    {
        if (_currentUser.IsAdmin)
        {
            return true;
        }

        var owner = await _references.FindOwnerAsync(key, ct);
        if (owner is null)
        {
            return false;
        }

        if (owner.UserId is { } userId)
        {
            return userId == _currentUser.Id;
        }

        try
        {
            if (owner.ReservationId is { } reservationId)
            {
                await _access.RequireReservationAsync(reservationId, ct);
                return true;
            }

            if (owner.VehicleId is { } vehicleId)
            {
                await _access.RequireVehicleAsync(vehicleId, ct);
                return true;
            }
        }
        catch (Exception ex) when (ex is ForbiddenException or Infrastructure.Exceptions.EntityNotFoundException)
        {
            return false;
        }

        return false;
    }
}
