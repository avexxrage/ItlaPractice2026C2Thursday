using System.ComponentModel.DataAnnotations;

namespace VehicleRental.API.Contracts;

public sealed record UpdateProfileRequest
{
    [Required(ErrorMessage = "Escribe tu nombre."), StringLength(80)]
    public string FirstName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu apellido."), StringLength(80)]
    public string LastName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu teléfono."), StringLength(20, MinimumLength = 7, ErrorMessage = "El teléfono no es válido.")]
    public string PhoneNumber { get; init; } = string.Empty;
}

public sealed record AcceptTermsRequest
{
    public bool Accept { get; init; }

    [Required]
    public string TermsVersion { get; init; } = string.Empty;

    [Required]
    public string PrivacyVersion { get; init; } = string.Empty;
}

/// <summary>Formulario (multipart) con la licencia y el documento de identidad.</summary>
public sealed class RenterDocumentsForm
{
    [Required(ErrorMessage = "Escribe el número de licencia."), StringLength(30)]
    public string DriverLicenseNumber { get; init; } = string.Empty;

    public DateOnly DriverLicenseExpiration { get; init; }

    [Required(ErrorMessage = "Sube la foto de tu cédula o pasaporte.")]
    public IFormFile? IdentityDocument { get; init; }

    [Required(ErrorMessage = "Sube la foto de tu licencia de conducir.")]
    public IFormFile? DriverLicense { get; init; }
}

public sealed record DeleteAccountRequest
{
    [Required(ErrorMessage = "Escribe tu contraseña para confirmar.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record LegalDocumentResponse(string Key, string Title, string Version, string EffectiveDate, string Content);
