namespace VehicleRental.API.Security;

/// <summary>
/// Configuración de los tokens. La clave NO va en el repositorio: se define con la variable de entorno
/// Jwt__Key (o con user-secrets en desarrollo).
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "VehicleRental";

    public string Audience { get; set; } = "VehicleRental.App";

    public int AccessTokenMinutes { get; set; } = 30;

    public int RefreshTokenDays { get; set; } = 30;
}
