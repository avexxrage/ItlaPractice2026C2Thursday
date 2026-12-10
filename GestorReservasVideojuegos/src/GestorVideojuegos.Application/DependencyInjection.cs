using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Application.Mappings;
using GestorVideojuegos.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GestorVideojuegos.Application;

/// <summary>
/// Registro de dependencias de la capa de Aplicación (servicios + AutoMapper).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(MappingProfile).Assembly);

        services.AddScoped<ITipoEstacionService, TipoEstacionService>();
        services.AddScoped<IZonaService, ZonaService>();
        services.AddScoped<IEstacionService, EstacionService>();
        services.AddScoped<ITarifaService, TarifaService>();
        services.AddScoped<IHorarioService, HorarioService>();
        services.AddScoped<IGeneroJuegoService, GeneroJuegoService>();
        services.AddScoped<IJuegoService, JuegoService>();
        services.AddScoped<IEstacionJuegoService, EstacionJuegoService>();
        services.AddScoped<IMembresiaService, MembresiaService>();
        services.AddScoped<IClienteService, ClienteService>();
        services.AddScoped<IReservaService, ReservaService>();
        services.AddScoped<IPagoService, PagoService>();
        services.AddScoped<IMantenimientoService, MantenimientoService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
