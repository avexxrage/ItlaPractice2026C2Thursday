using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Código de un solo uso enviado por correo (confirmación de correo o recuperación de contraseña).
/// Solo se guarda el hash del código.
/// </summary>
public sealed class UserToken : BaseEntity
{
    public const int HashMaxLength = 128;
    public const int MaxAttempts = 5;

    private UserToken()
    {
    }

    public UserToken(int userId, UserTokenPurpose purpose, string codeHash, DateTime expiresAt)
    {
        UserId = Guard.ValidId(userId, nameof(UserId));
        Purpose = Guard.Defined(purpose, nameof(Purpose));
        CodeHash = Guard.NotEmpty(codeHash, nameof(CodeHash), HashMaxLength);
        ExpiresAt = expiresAt;
    }

    public int UserId { get; private set; }

    public User? User { get; private set; }

    public UserTokenPurpose Purpose { get; private set; }

    public string CodeHash { get; private set; } = string.Empty;

    public DateTime ExpiresAt { get; private set; }

    public DateTime? UsedAt { get; private set; }

    public int FailedAttempts { get; private set; }

    public bool IsUsable(DateTime now) => UsedAt is null && now < ExpiresAt && FailedAttempts < MaxAttempts;

    public void RegisterFailedAttempt() => FailedAttempts++;

    public void MarkUsed() => UsedAt = DateTime.UtcNow;
}
