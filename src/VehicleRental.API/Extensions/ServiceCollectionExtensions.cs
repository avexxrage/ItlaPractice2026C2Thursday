using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VehicleRental.API.Security;
using VehicleRental.API.Services;
using VehicleRental.Domain.Core;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Email;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Repositories;
using VehicleRental.Infrastructure.Security;
using VehicleRental.Infrastructure.Storage;

namespace VehicleRental.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddVehicleRentalInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // La cadena se lee al crear el contexto: así las pruebas pueden reemplazarla.
        services.AddDbContext<VehicleRentalContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("VehicleRental")
                ?? throw new InvalidOperationException("Falta la cadena de conexión 'VehicleRental'.");
            options.UseSqlite(connectionString);
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IProviderRepository, ProviderRepository>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IVehicleDocumentRepository, VehicleDocumentRepository>();
        services.AddScoped<IVehicleAvailabilityRepository, VehicleAvailabilityRepository>();
        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<ISecurityDepositRepository, SecurityDepositRepository>();
        services.AddScoped<IVehicleInspectionRepository, VehicleInspectionRepository>();
        services.AddScoped<IDamageClaimRepository, DamageClaimRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IAdminRepository, AdminRepository>();
        services.AddScoped<ICommunicationRepository, CommunicationRepository>();
        services.AddScoped<IHostRepository, HostRepository>();
        services.AddScoped<IFileReferenceRepository, FileReferenceRepository>();

        services.Configure<FileStorageSettings>(configuration.GetSection(FileStorageSettings.SectionName));
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        return services;
    }

    public static IServiceCollection AddVehicleRentalServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(provider =>
        {
            var settings = provider.GetRequiredService<IConfiguration>().GetSection("SecurityDeposit").Get<SecurityDepositSettings>() ?? new SecurityDepositSettings();
            return new SecurityDepositCalculator(settings);
        });

        services.Configure<AppSettings>(configuration.GetSection(AppSettings.SectionName));
        services.Configure<RentalSettings>(configuration.GetSection(RentalSettings.SectionName));
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<SeedSettings>(configuration.GetSection(SeedSettings.SectionName));

        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddSingleton<TokenService>();
        services.AddSingleton<LegalDocumentService>();
        services.AddScoped<UploadService>();
        services.AddScoped<AccessService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<AccountService>();
        services.AddScoped<AuthService>();
        services.AddScoped<ReservationService>();
        services.AddScoped<DataSeeder>();
        services.AddHostedService<ReservationExpiryWorker>();
        return services;
    }

    /// <summary>JWT configurado de forma diferida (lee la clave al validar, no al registrar).</summary>
    public static IServiceCollection AddVehicleRentalAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwt) =>
            {
                var settings = jwt.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = AppClaims.Name,
                    RoleClaimType = AppClaims.Role,
                };
            });
        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddVehicleRentalRateLimiting(this IServiceCollection services)
        => services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicies.Auth, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>().GetValue("RateLimit:AuthPermitLimit", 20),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.ContentType = "application/problem+json";
                await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Demasiados intentos",
                    Detail = "Hiciste demasiados intentos seguidos. Espera un minuto y vuelve a intentarlo.",
                }, ct);
            };
        });
}
