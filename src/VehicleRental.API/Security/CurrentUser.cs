using VehicleRental.Infrastructure.Exceptions;

namespace VehicleRental.API.Security;

/// <summary>Usuario autenticado de la petición actual (a partir de los claims del token).</summary>
public sealed class CurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    public int? IdOrNull => int.TryParse(_accessor.HttpContext?.User.FindFirst(AppClaims.Subject)?.Value, out var id) ? id : null;

    public int Id => IdOrNull ?? throw new UnauthorizedAccessException("Debes iniciar sesión.");

    public bool IsAdmin => _accessor.HttpContext?.User.IsInRole(AppRoles.Admin) == true;

    public string? IpAddress => _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent => _accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}
