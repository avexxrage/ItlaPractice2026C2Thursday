using System.Security.Cryptography;
using System.Text;

namespace VehicleRental.Infrastructure.Security;

/// <summary>
/// Hash SHA-256 para secretos aleatorios de alta entropía (tokens de sesión y códigos de un solo uso).
/// No se usa para contraseñas: para eso está BCrypt.
/// </summary>
public static class SecretHasher
{
    public static string Hash(string secret)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    public static bool Matches(string secret, string hash)
        => CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Hash(secret)),
            Encoding.ASCII.GetBytes(hash));

    /// <summary>Token aleatorio de 256 bits en Base64 URL-safe.</summary>
    public static string NewToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Código numérico de 6 dígitos.</summary>
    public static string NewNumericCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
}
