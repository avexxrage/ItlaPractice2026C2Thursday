using VehicleRental.Domain.Core;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Constancia de que un usuario aceptó una versión concreta de los Términos y Condiciones
/// y de la Política de Privacidad. No se modifica ni se borra: es la evidencia del consentimiento.
/// </summary>
public sealed class TermsAcceptance : BaseEntity
{
    public const int VersionMaxLength = 20;
    public const int IpAddressMaxLength = 45;
    public const int UserAgentMaxLength = 300;

    private TermsAcceptance()
    {
    }

    public TermsAcceptance(int userId, string termsVersion, string privacyVersion, string? ipAddress, string? userAgent)
    {
        UserId = Guard.ValidId(userId, nameof(UserId));
        TermsVersion = Guard.NotEmpty(termsVersion, "versión de los términos", VersionMaxLength);
        PrivacyVersion = Guard.NotEmpty(privacyVersion, "versión de la política de privacidad", VersionMaxLength);
        IpAddress = Truncate(ipAddress, IpAddressMaxLength);
        UserAgent = Truncate(userAgent, UserAgentMaxLength);
        AcceptedAt = DateTime.UtcNow;
    }

    public int UserId { get; private set; }

    public User? User { get; private set; }

    public string TermsVersion { get; private set; } = string.Empty;

    public string PrivacyVersion { get; private set; } = string.Empty;

    public DateTime AcceptedAt { get; private set; }

    public string? IpAddress { get; private set; }

    public string? UserAgent { get; private set; }

    private static string? Truncate(string? value, int max)
        => string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value : value[..max];
}
