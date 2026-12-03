using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.Tests.Api;

/// <summary>Correos capturados en memoria para leer los códigos de verificación.</summary>
public sealed partial class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<(string To, string Subject, string Html)> _sent = new();

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        _sent.Enqueue((to, subject, htmlBody));
        return Task.CompletedTask;
    }

    public string LastCodeFor(string email)
    {
        var message = _sent.Reverse().First(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase));
        return SixDigits().Match(message.Subject + " " + message.Html).Value;
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex SixDigits();
}

/// <summary>
/// API completa sobre SQLite en memoria (el mismo motor que en producción) y almacenamiento temporal.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@pruebas.do";
    public const string AdminPassword = "Admin12345";

    private readonly string _dbName = $"tests-{Guid.NewGuid():N}";
    private readonly string _filesRoot = Path.Combine(Path.GetTempPath(), $"vr-files-{Guid.NewGuid():N}");
    private readonly SqliteConnection _keepAlive;

    public ApiFactory()
    {
        _keepAlive = new SqliteConnection(ConnectionString);
        _keepAlive.Open();
    }

    public CapturingEmailSender Emails { get; } = new();

    private string ConnectionString => $"Data Source=file:{_dbName}?mode=memory&cache=shared";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:VehicleRental"] = ConnectionString,
            ["Jwt:Key"] = "clave-para-pruebas-automaticas-con-mas-de-32-caracteres",
            ["Seed:AdminEmail"] = AdminEmail,
            ["Seed:AdminPassword"] = AdminPassword,
            ["Seed:DemoData"] = "false",
            ["FileStorage:RootPath"] = _filesRoot,
            ["RateLimit:AuthPermitLimit"] = "100000",
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAlive.Dispose();
            if (Directory.Exists(_filesRoot))
            {
                Directory.Delete(_filesRoot, recursive: true);
            }
        }
    }
}
