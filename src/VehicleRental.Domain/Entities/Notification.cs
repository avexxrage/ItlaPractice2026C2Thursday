using VehicleRental.Domain.Core;

namespace VehicleRental.Domain.Entities;

/// <summary>Aviso dentro de la app (nueva solicitud, reserva confirmada, mensaje, verificación...).</summary>
public sealed class Notification : BaseEntity
{
    public const int TitleMaxLength = 120;
    public const int BodyMaxLength = 500;
    public const int LinkMaxLength = 200;

    private Notification()
    {
    }

    public Notification(int userId, string title, string body, string? link)
    {
        UserId = Guard.ValidId(userId, nameof(UserId));
        Title = Guard.NotEmpty(title, "título", TitleMaxLength);
        Body = Guard.NotEmpty(body, "mensaje", BodyMaxLength);
        Link = Guard.Optional(link, "enlace", LinkMaxLength);
    }

    public int UserId { get; private set; }

    public User? User { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Body { get; private set; } = string.Empty;

    /// <summary>Ruta de la app a la que lleva el aviso (por ejemplo /viajes/12).</summary>
    public string? Link { get; private set; }

    public DateTime? ReadAt { get; private set; }

    public void MarkRead() => ReadAt ??= DateTime.UtcNow;
}
