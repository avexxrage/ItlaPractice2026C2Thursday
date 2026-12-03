using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using VehicleRental.API.Extensions;
using VehicleRental.API.Middleware;
using VehicleRental.API.Security;
using VehicleRental.API.Services;

var builder = WebApplication.CreateBuilder(args);

// En desarrollo, si no hay clave JWT configurada, se genera una temporal (las sesiones se pierden al reiniciar).
// En producción es obligatorio definir Jwt__Key como variable de entorno.
if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]))
{
    builder.Configuration["Jwt:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
}

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        // Errores de formato con mensajes en español y nombres de campo en camelCase.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    e => FieldName(e.Key),
                    e => e.Value!.Errors
                        .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage) || x.ErrorMessage.Contains("JSON", StringComparison.OrdinalIgnoreCase) || x.ErrorMessage.StartsWith("The ", StringComparison.Ordinal)
                            ? "El valor no es válido."
                            : x.ErrorMessage)
                        .Distinct()
                        .ToArray());

            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Datos inválidos",
                Detail = "Revisa los campos marcados.",
            };
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        };
    });

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddVehicleRentalInfrastructure(builder.Configuration);
builder.Services.AddVehicleRentalServices(builder.Configuration);
builder.Services.AddVehicleRentalAuthentication();
builder.Services.AddVehicleRentalRateLimiting();

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
    policy.WithOrigins(origins)
        .WithMethods("GET", "POST", "PUT", "DELETE")
        .WithHeaders("Authorization", "Content-Type", "Accept-Language");
}));

// Detrás de un proxy (Render, Azure, Nginx): respeta la IP real y el esquema https.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

ValidateSecrets(app);

app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Frame-Options"] = "DENY";
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// La compilación de la app (Angular) puede servirse desde wwwroot.
var webRoot = app.Environment.WebRootPath;
var serveFrontend = webRoot is not null && File.Exists(Path.Combine(webRoot, "index.html"));
if (serveFrontend)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.Map("/api/{**rest}", () => Results.Problem(statusCode: 404, title: "No encontrado", detail: "La ruta solicitada no existe."));
if (serveFrontend)
{
    app.MapFallbackToFile("index.html");
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
}

await app.RunAsync();

static string FieldName(string key)
{
    var name = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
    if (name.Length == 0 || name is "$" or "request" or "form")
    {
        return "general";
    }

    return char.ToLowerInvariant(name[0]) + name[1..];
}

static void ValidateSecrets(WebApplication app)
{
    var key = app.Configuration["Jwt:Key"];
    if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32)
    {
        throw new InvalidOperationException(
            "Falta la clave JWT (mínimo 32 caracteres). Defínela con la variable de entorno Jwt__Key " +
            "o en desarrollo con: dotnet user-secrets set \"Jwt:Key\" \"<clave>\".");
    }
}

public partial class Program
{
}
