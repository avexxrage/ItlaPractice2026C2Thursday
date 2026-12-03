using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VehicleRental.API.Contracts;
using VehicleRental.API.Security;
using VehicleRental.API.Services;

namespace VehicleRental.API.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly CurrentUser _currentUser;

    public AuthController(AuthService auth, CurrentUser currentUser)
    {
        _auth = auth;
        _currentUser = currentUser;
    }

    /// <summary>Crea la cuenta. Exige aceptar la versión vigente de los Términos y la Política de Privacidad.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
        => Ok(await _auth.RegisterAsync(request, _currentUser.IpAddress, _currentUser.UserAgent, ct));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
        => Ok(await _auth.LoginAsync(request, ct));

    /// <summary>Renueva la sesión con el token de larga duración (se rota en cada uso).</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken ct)
        => Ok(await _auth.RefreshAsync(request.RefreshToken, ct));

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        await _auth.LogoutAsync(request.RefreshToken, ct);
        return NoContent();
    }

    [HttpPost("confirm-email")]
    [Authorize]
    public async Task<ActionResult<SessionUser>> ConfirmEmail(CodeRequest request, CancellationToken ct)
        => Ok(await _auth.ConfirmEmailAsync(_currentUser.Id, request.Code, ct));

    [HttpPost("resend-code")]
    [Authorize]
    public async Task<IActionResult> ResendCode(CancellationToken ct)
    {
        await _auth.ResendEmailCodeAsync(_currentUser.Id, ct);
        return NoContent();
    }

    /// <summary>Envía un código para restablecer la contraseña. Responde igual exista o no la cuenta.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await _auth.ForgotPasswordAsync(request.Email, ct);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await _auth.ResetPasswordAsync(request, ct);
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
        => Ok(await _auth.ChangePasswordAsync(_currentUser.Id, request, ct));
}
