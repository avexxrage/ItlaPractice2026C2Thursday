using Microsoft.Extensions.Options;
using VehicleRental.API.Contracts;
using VehicleRental.API.Security;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Security;

namespace VehicleRental.API.Services;

/// <summary>Registro, inicio de sesión, sesiones renovables, verificación de correo y contraseñas.</summary>
public sealed class AuthService
{
    private static readonly TimeSpan EmailCodeLifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan ResetCodeLifetime = TimeSpan.FromMinutes(15);
    private const int MaxCodesPerHour = 5;

    // Hash válido de una contraseña aleatoria: se usa para que el tiempo de respuesta no revele si el correo existe.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString(), 12);

    private readonly IAccountRepository _accounts;
    private readonly IPasswordHasher _hasher;
    private readonly TokenService _tokens;
    private readonly IEmailSender _email;
    private readonly LegalDocumentService _legal;
    private readonly AccountService _accountService;
    private readonly AppSettings _app;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IAccountRepository accounts,
        IPasswordHasher hasher,
        TokenService tokens,
        IEmailSender email,
        LegalDocumentService legal,
        AccountService accountService,
        IOptions<AppSettings> app,
        ILogger<AuthService> logger)
    {
        _accounts = accounts;
        _hasher = hasher;
        _tokens = tokens;
        _email = email;
        _legal = legal;
        _accountService = accountService;
        _app = app.Value;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress, string? userAgent, CancellationToken ct)
    {
        if (!request.AcceptTerms)
        {
            throw new FieldValidationException("acceptTerms", "Debes aceptar los Términos y Condiciones y la Política de Privacidad.");
        }

        if (!_legal.IsCurrent(request.TermsVersion, request.PrivacyVersion))
        {
            throw new FieldValidationException("acceptTerms", "Los términos se actualizaron. Vuelve a leerlos y acéptalos.");
        }

        PasswordPolicy.Validate(request.Password, "password");

        if (await _accounts.EmailExistsAsync(request.Email, ct))
        {
            throw new FieldValidationException("email", "Ya existe una cuenta con ese correo. Inicia sesión o recupera tu contraseña.");
        }

        User user;
        try
        {
            user = User.Register(
                request.FirstName,
                request.LastName,
                request.Email,
                request.PhoneNumber,
                request.IdentificationNumber,
                request.DateOfBirth,
                _hasher.Hash(request.Password),
                DateOnly.FromDateTime(DateTime.UtcNow));
        }
        catch (DomainException ex)
        {
            throw new FieldValidationException(FieldFor(ex.Message), ex.Message);
        }

        if (await _accounts.IdentificationExistsAsync(user.IdentificationNumber, ct))
        {
            throw new FieldValidationException("identificationNumber", "Ya existe una cuenta con ese documento de identidad.");
        }

        await _accounts.AddUserAsync(user, ct);
        await _accounts.SaveChangesAsync(ct);

        await _accounts.AddTermsAcceptanceAsync(new TermsAcceptance(user.Id, _legal.Terms.Version, _legal.Privacy.Version, ipAddress, userAgent), ct);
        await _accounts.SaveChangesAsync(ct);

        try
        {
            await SendEmailCodeAsync(user, ct);
        }
        catch (DomainException ex)
        {
            // La cuenta ya existe; el usuario puede pedir otro código desde la app.
            _logger.LogWarning("No se envió el código de verificación a {UserId}: {Message}", user.Id, ex.Message);
        }

        _logger.LogInformation("Cuenta creada {UserId}", user.Id);
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await _accounts.FindByEmailAsync(request.Email, ct);
        var valid = _hasher.Verify(request.Password, user?.PasswordHash ?? DummyHash);
        if (user is null || !valid || user.IsDeleted)
        {
            throw new UnauthorizedAccessException("Correo o contraseña incorrectos.");
        }

        if (!user.CanSignIn)
        {
            throw new ForbiddenException("Tu cuenta está suspendida. Escríbenos si crees que es un error.");
        }

        user.RegisterLogin();
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var stored = await _accounts.FindRefreshTokenAsync(SecretHasher.Hash(refreshToken), ct);
        if (stored is null)
        {
            throw new UnauthorizedAccessException("Tu sesión venció. Inicia sesión de nuevo.");
        }

        if (!stored.IsActive(DateTime.UtcNow))
        {
            // Reutilizar un token ya rotado indica posible robo: se cierran todas las sesiones.
            if (stored.ReplacedByHash is not null)
            {
                await _accounts.RevokeAllRefreshTokensAsync(stored.UserId, ct);
                await _accounts.SaveChangesAsync(ct);
                _logger.LogWarning("Reutilización de token de sesión detectada para el usuario {UserId}", stored.UserId);
            }

            throw new UnauthorizedAccessException("Tu sesión venció. Inicia sesión de nuevo.");
        }

        var user = stored.User!;
        if (!user.CanSignIn)
        {
            throw new UnauthorizedAccessException("Tu sesión ya no es válida.");
        }

        return await IssueAsync(user, ct, stored);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct)
    {
        var stored = await _accounts.FindRefreshTokenAsync(SecretHasher.Hash(refreshToken), ct);
        if (stored is not null)
        {
            stored.Revoke();
            await _accounts.SaveChangesAsync(ct);
        }
    }

    public async Task<SessionUser> ConfirmEmailAsync(int userId, string code, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        if (user.EmailConfirmed)
        {
            return await _accountService.GetSessionAsync(user.Id, ct);
        }

        await VerifyCodeAsync(user.Id, UserTokenPurpose.EmailConfirmation, code, ct);
        user.ConfirmEmail();
        await _accounts.SaveChangesAsync(ct);
        return await _accountService.GetSessionAsync(user.Id, ct);
    }

    public async Task ResendEmailCodeAsync(int userId, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        if (user.EmailConfirmed)
        {
            throw new DomainException("Tu correo ya está confirmado.");
        }

        await SendEmailCodeAsync(user, ct);
    }

    public async Task ForgotPasswordAsync(string email, CancellationToken ct)
    {
        var user = await _accounts.FindByEmailAsync(email, ct);
        if (user is null || !user.CanSignIn)
        {
            return; // Misma respuesta exista o no la cuenta.
        }

        if (await _accounts.CountRecentUserTokensAsync(user.Id, UserTokenPurpose.PasswordReset, DateTime.UtcNow.AddHours(-1), ct) >= MaxCodesPerHour)
        {
            return;
        }

        var code = SecretHasher.NewNumericCode();
        await _accounts.ReplaceUserTokenAsync(new UserToken(user.Id, UserTokenPurpose.PasswordReset, SecretHasher.Hash(code), DateTime.UtcNow.Add(ResetCodeLifetime)), ct);
        await _accounts.SaveChangesAsync(ct);
        var (subject, html) = EmailTemplates.ResetPassword(_app.Name, user.FirstName, code);
        await SendSafelyAsync(user.Email, subject, html, ct);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var user = await _accounts.FindByEmailAsync(request.Email, ct);
        if (user is null || !user.CanSignIn)
        {
            throw new FieldValidationException("code", "El código no es válido o ya venció.");
        }

        PasswordPolicy.Validate(request.NewPassword, "newPassword");
        await VerifyCodeAsync(user.Id, UserTokenPurpose.PasswordReset, request.Code, ct);
        user.SetPasswordHash(_hasher.Hash(request.NewPassword));
        user.ConfirmEmail(); // Demostró que controla el correo.
        await _accounts.RevokeAllRefreshTokensAsync(user.Id, ct);
        await _accounts.SaveChangesAsync(ct);
    }

    public async Task<AuthResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await RequireUserAsync(userId, ct);
        if (!_hasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new FieldValidationException("currentPassword", "La contraseña actual no es correcta.");
        }

        PasswordPolicy.Validate(request.NewPassword, "newPassword");
        user.SetPasswordHash(_hasher.Hash(request.NewPassword));
        await _accounts.RevokeAllRefreshTokensAsync(user.Id, ct);
        await _accounts.SaveChangesAsync(ct);
        return await IssueAsync(user, ct);
    }

    private async Task<AuthResponse> IssueAsync(User user, CancellationToken ct, RefreshToken? replacing = null)
    {
        var (access, accessExpires) = _tokens.CreateAccessToken(user);
        var refresh = SecretHasher.NewToken();
        var refreshHash = SecretHasher.Hash(refresh);
        var refreshExpires = _tokens.RefreshTokenExpiration();

        replacing?.Revoke(refreshHash);
        await _accounts.AddRefreshTokenAsync(new RefreshToken(user.Id, refreshHash, refreshExpires), ct);
        await _accounts.SaveChangesAsync(ct);

        var session = await _accountService.GetSessionAsync(user.Id, ct);
        return new AuthResponse(access, accessExpires, refresh, refreshExpires, session);
    }

    private async Task SendEmailCodeAsync(User user, CancellationToken ct)
    {
        if (await _accounts.CountRecentUserTokensAsync(user.Id, UserTokenPurpose.EmailConfirmation, DateTime.UtcNow.AddHours(-1), ct) >= MaxCodesPerHour)
        {
            throw new DomainException("Pediste demasiados códigos. Espera una hora e inténtalo de nuevo.");
        }

        var code = SecretHasher.NewNumericCode();
        await _accounts.ReplaceUserTokenAsync(new UserToken(user.Id, UserTokenPurpose.EmailConfirmation, SecretHasher.Hash(code), DateTime.UtcNow.Add(EmailCodeLifetime)), ct);
        await _accounts.SaveChangesAsync(ct);
        var (subject, html) = EmailTemplates.ConfirmEmail(_app.Name, user.FirstName, code);
        await SendSafelyAsync(user.Email, subject, html, ct);
    }

    private async Task VerifyCodeAsync(int userId, UserTokenPurpose purpose, string code, CancellationToken ct)
    {
        var token = await _accounts.GetActiveUserTokenAsync(userId, purpose, DateTime.UtcNow, ct);
        if (token is null || !token.IsUsable(DateTime.UtcNow))
        {
            throw new FieldValidationException("code", "El código no es válido o ya venció. Pide uno nuevo.");
        }

        if (!SecretHasher.Matches(code.Trim(), token.CodeHash))
        {
            token.RegisterFailedAttempt();
            await _accounts.SaveChangesAsync(ct);
            throw new FieldValidationException("code", token.IsUsable(DateTime.UtcNow)
                ? "El código no es correcto."
                : "Demasiados intentos. Pide un código nuevo.");
        }

        token.MarkUsed();
    }

    private async Task SendSafelyAsync(string to, string subject, string html, CancellationToken ct)
    {
        try
        {
            await _email.SendAsync(to, subject, html, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el correo '{Subject}'", subject);
            throw new DomainException("No pudimos enviar el correo en este momento. Inténtalo de nuevo en unos minutos.");
        }
    }

    private async Task<User> RequireUserAsync(int userId, CancellationToken ct)
        => await _accounts.GetUserAsync(userId, ct) is { IsDeleted: false } user
            ? user
            : throw new UnauthorizedAccessException("Tu sesión ya no es válida.");

    private static string FieldFor(string message)
    {
        var m = message.ToLowerInvariant();
        return m switch
        {
            _ when m.Contains("firstname") || m.Contains("nombre") && !m.Contains("apellido") => "firstName",
            _ when m.Contains("lastname") || m.Contains("apellido") => "lastName",
            _ when m.Contains("correo") || m.Contains("email") => "email",
            _ when m.Contains("teléfono") || m.Contains("phone") => "phoneNumber",
            _ when m.Contains("identificación") || m.Contains("identification") => "identificationNumber",
            _ when m.Contains("nacimiento") || m.Contains("años") => "dateOfBirth",
            _ => "general",
        };
    }
}

public static class PasswordPolicy
{
    public static void Validate(string password, string field)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            throw new FieldValidationException(field, "La contraseña debe tener al menos 8 caracteres.");
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new FieldValidationException(field, "La contraseña debe tener letras y números.");
        }
    }
}
