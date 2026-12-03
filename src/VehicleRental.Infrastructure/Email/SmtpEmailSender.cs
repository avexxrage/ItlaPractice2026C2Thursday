using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.Infrastructure.Email;

/// <summary>
/// Envía correos por SMTP. Si no hay servidor configurado (desarrollo), registra el correo en el log
/// para poder probar la verificación y la recuperación de contraseña.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailSettings> options, ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        if (!_settings.IsConfigured)
        {
            _logger.LogWarning("SMTP sin configurar. Correo para {To} – {Subject}:\n{Body}", to, subject, htmlBody);
            return;
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, _settings.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
        };
        message.To.Add(to);

        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.EnableSsl,
            Credentials = string.IsNullOrEmpty(_settings.UserName)
                ? null
                : new NetworkCredential(_settings.UserName, _settings.Password),
        };

        await client.SendMailAsync(message, cancellationToken);
    }
}
