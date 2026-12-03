using System.ComponentModel.DataAnnotations;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;

namespace VehicleRental.API.Contracts;

public sealed record RegisterRequest
{
    [Required(ErrorMessage = "Escribe tu nombre."), StringLength(80)]
    public string FirstName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu apellido."), StringLength(80)]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress(ErrorMessage = "El correo no es válido."), StringLength(150)]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu teléfono."), StringLength(20, MinimumLength = 7, ErrorMessage = "El teléfono no es válido.")]
    public string PhoneNumber { get; init; } = string.Empty;

    /// <summary>Cédula o pasaporte.</summary>
    [Required(ErrorMessage = "Escribe tu cédula o pasaporte."), StringLength(20, MinimumLength = 6, ErrorMessage = "El documento no es válido.")]
    public string IdentificationNumber { get; init; } = string.Empty;

    public DateOnly DateOfBirth { get; init; }

    [Required(ErrorMessage = "Escribe una contraseña."), StringLength(128, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string Password { get; init; } = string.Empty;

    /// <summary>Debe ser true: aceptación expresa de los Términos y la Política de Privacidad.</summary>
    public bool AcceptTerms { get; init; }

    [Required, StringLength(TermsAcceptance.VersionMaxLength)]
    public string TermsVersion { get; init; } = string.Empty;

    [Required, StringLength(TermsAcceptance.VersionMaxLength)]
    public string PrivacyVersion { get; init; } = string.Empty;
}

public sealed record LoginRequest
{
    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu contraseña.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record RefreshRequest
{
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}

public sealed record CodeRequest
{
    [Required(ErrorMessage = "Escribe el código."), RegularExpression("^[0-9]{6}$", ErrorMessage = "El código tiene 6 dígitos.")]
    public string Code { get; init; } = string.Empty;
}

public sealed record ForgotPasswordRequest
{
    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; init; } = string.Empty;
}

public sealed record ResetPasswordRequest
{
    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe el código."), RegularExpression("^[0-9]{6}$", ErrorMessage = "El código tiene 6 dígitos.")]
    public string Code { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe la nueva contraseña."), StringLength(128, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string NewPassword { get; init; } = string.Empty;
}

public sealed record ChangePasswordRequest
{
    [Required(ErrorMessage = "Escribe tu contraseña actual.")]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe la nueva contraseña."), StringLength(128, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string NewPassword { get; init; } = string.Empty;

    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}

public sealed record AuthResponse(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, SessionUser User);

/// <summary>Datos de la sesión que la app necesita para decidir qué mostrar.</summary>
public sealed record SessionUser(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    UserRole Role,
    UserStatus Status,
    bool EmailConfirmed,
    VerificationStatus RenterVerificationStatus,
    bool RenterDocumentsSubmitted,
    string? RenterVerificationNotes,
    bool CanRent,
    DateOnly? DateOfBirth,
    DateOnly? DriverLicenseExpiration,
    HostSummary? Host,
    bool MustAcceptTerms,
    string CurrentTermsVersion,
    string CurrentPrivacyVersion);

public sealed record HostSummary(int ProviderId, ProviderType Type, VerificationStatus VerificationStatus, string? CompanyName);
