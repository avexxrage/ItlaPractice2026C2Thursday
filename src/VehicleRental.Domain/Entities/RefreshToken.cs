using VehicleRental.Domain.Core;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Token de larga duración para renovar la sesión en la app. Se rota en cada uso y solo se guarda su hash.
/// </summary>
public sealed class RefreshToken : BaseEntity
{
    public const int HashMaxLength = 128;

    private RefreshToken()
    {
    }

    public RefreshToken(int userId, string tokenHash, DateTime expiresAt)
    {
        UserId = Guard.ValidId(userId, nameof(UserId));
        TokenHash = Guard.NotEmpty(tokenHash, nameof(TokenHash), HashMaxLength);
        ExpiresAt = expiresAt;
    }

    public int UserId { get; private set; }

    public User? User { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public string? ReplacedByHash { get; private set; }

    public bool IsActive(DateTime now) => RevokedAt is null && now < ExpiresAt;

    public void Revoke(string? replacedByHash = null)
    {
        RevokedAt ??= DateTime.UtcNow;
        ReplacedByHash = replacedByHash;
    }
}
