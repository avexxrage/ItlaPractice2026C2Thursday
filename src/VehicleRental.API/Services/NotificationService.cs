using Microsoft.Extensions.Options;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.API.Services;

/// <summary>Avisos dentro de la app y, para los eventos importantes, también por correo.</summary>
public sealed class NotificationService
{
    private readonly ICommunicationRepository _communication;
    private readonly IAccountRepository _accounts;
    private readonly IEmailSender _email;
    private readonly AppSettings _app;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ICommunicationRepository communication,
        IAccountRepository accounts,
        IEmailSender email,
        IOptions<AppSettings> app,
        ILogger<NotificationService> logger)
    {
        _communication = communication;
        _accounts = accounts;
        _email = email;
        _app = app.Value;
        _logger = logger;
    }

    public async Task NotifyAsync(int? userId, string title, string body, string? link, bool sendEmail, CancellationToken ct)
    {
        if (userId is not { } id)
        {
            return;
        }

        try
        {
            await _communication.NotifyAsync(id, title, body, link, ct);
            if (!sendEmail)
            {
                return;
            }

            var user = await _accounts.GetUserAsync(id, ct);
            if (user is { IsDeleted: false, EmailConfirmed: true })
            {
                var url = link is null ? null : $"{_app.PublicUrl.TrimEnd('/')}{link}";
                var (subject, html) = EmailTemplates.Notice(_app.Name, title, body, url);
                await _email.SendAsync(user.Email, subject, html, ct);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Un aviso fallido nunca debe deshacer la operación principal.
            _logger.LogWarning(ex, "No se pudo notificar al usuario {UserId}: {Title}", id, title);
        }
    }
}
