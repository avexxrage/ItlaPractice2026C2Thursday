namespace VehicleRental.API.Security;

public static class RateLimitPolicies
{
    /// <summary>Inicio de sesión, registro y códigos: pocas peticiones por minuto y por IP.</summary>
    public const string Auth = "auth";
}
