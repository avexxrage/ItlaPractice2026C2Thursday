using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using VehicleRental.API.Contracts;

namespace VehicleRental.API.Services;

/// <summary>
/// Carga los Términos y Condiciones y la Política de Privacidad desde la carpeta Legal.
/// Cada archivo declara su versión; al cambiarla, la app pide aceptar de nuevo.
/// </summary>
public sealed partial class LegalDocumentService
{
    public const string TermsKey = "terminos";
    public const string PrivacyKey = "privacidad";

    private readonly Dictionary<string, LegalDocumentResponse> _documents = new(StringComparer.OrdinalIgnoreCase);

    public LegalDocumentService(IOptions<AppSettings> options, IOptions<RentalSettings> rentalOptions, IWebHostEnvironment environment)
    {
        var app = options.Value;
        var rental = rentalOptions.Value;
        foreach (var (key, title) in new[] { (TermsKey, "Términos y Condiciones"), (PrivacyKey, "Política de Privacidad") })
        {
            var path = Path.Combine(environment.ContentRootPath, "Legal", $"{key}.md");
            if (!File.Exists(path))
            {
                path = Path.Combine(AppContext.BaseDirectory, "Legal", $"{key}.md");
            }

            var raw = File.ReadAllText(path);
            var version = VersionPattern().Match(raw).Groups[1].Value.Trim();
            var effective = EffectivePattern().Match(raw).Groups[1].Value.Trim();
            if (string.IsNullOrEmpty(version))
            {
                throw new InvalidOperationException($"El documento legal '{key}' no declara su versión.");
            }

            var content = CommentPattern().Replace(raw, string.Empty).Trim()
                .Replace("{{APP_NAME}}", app.Name)
                .Replace("{{OPERATOR_NAME}}", app.OperatorName)
                .Replace("{{OPERATOR_RNC}}", app.OperatorRnc)
                .Replace("{{CONTACT_EMAIL}}", app.ContactEmail)
                .Replace("{{ADDRESS}}", app.Address)
                .Replace("{{EFFECTIVE_DATE}}", effective)
                .Replace("{{VERSION}}", version)
                .Replace("{{MIN_RENTER_AGE}}", rental.MinimumRenterAge.ToString())
                .Replace("{{CLAIM_DAYS}}", rental.DamageClaimWindowDays.ToString());

            _documents[key] = new LegalDocumentResponse(key, title, version, effective, content);
        }
    }

    public LegalDocumentResponse Terms => _documents[TermsKey];

    public LegalDocumentResponse Privacy => _documents[PrivacyKey];

    public LegalDocumentResponse? Get(string key) => _documents.GetValueOrDefault(key);

    public bool IsCurrent(string? termsVersion, string? privacyVersion)
        => termsVersion == Terms.Version && privacyVersion == Privacy.Version;

    [GeneratedRegex(@"<!--\s*version:\s*([^>]+?)\s*-->", RegexOptions.IgnoreCase)]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"<!--\s*vigencia:\s*([^>]+?)\s*-->", RegexOptions.IgnoreCase)]
    private static partial Regex EffectivePattern();

    [GeneratedRegex(@"<!--[\s\S]*?-->")]
    private static partial Regex CommentPattern();
}
