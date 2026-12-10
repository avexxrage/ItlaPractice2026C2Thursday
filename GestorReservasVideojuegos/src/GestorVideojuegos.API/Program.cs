using System.Text.Json.Serialization;
using GestorVideojuegos.API.Middleware;
using GestorVideojuegos.Application;
using GestorVideojuegos.Infrastructure;
using GestorVideojuegos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicy = "PermitirAngular";

// ---- Inyección de dependencias por capas ----
builder.Services.AddInfrastructure(builder.Configuration); // Capa de Infraestructura
builder.Services.AddApplication();                         // Capa de Aplicación

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        // Los enums viajan como texto ("Disponible", "Confirmada"...) en vez de números.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Errores de validación (DataAnnotations) con el mismo formato que el middleware.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errores = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(err => err.ErrorMessage))
                .Where(m => !string.IsNullOrWhiteSpace(m));
            return new BadRequestObjectResult(new
            {
                estado = 400,
                mensaje = "Revisa los datos enviados.",
                detalle = string.Join(" ", errores)
            });
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// ---- Crear la base de datos y sembrar datos de ejemplo ----
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    context.Database.EnsureCreated();
    DbInitializer.Seed(context);
}

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsPolicy);
app.UseAuthorization();
app.MapControllers();

app.Run();
