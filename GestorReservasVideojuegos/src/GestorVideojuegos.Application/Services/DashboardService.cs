using AutoMapper;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Enums;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

/// <summary>Indicadores para la pantalla de inicio (solo lectura).</summary>
public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public DashboardService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<DashboardDto> GetResumenAsync()
    {
        var hoy = DateTime.Today;
        var manana = hoy.AddDays(1);
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var ahora = DateTime.Now;

        var estaciones = await _unitOfWork.Repository<Estacion>().Query().AsNoTracking()
            .Select(e => e.Estado).ToListAsync();

        var reservas = _unitOfWork.Repository<Reserva>().Query().AsNoTracking();

        // Montos decimales: se traen y se suman en memoria (limitación de SQLite).
        var pagosMes = await _unitOfWork.Repository<Pago>().Query().AsNoTracking()
            .Where(p => p.FechaPago >= inicioMes)
            .Select(p => new { p.FechaPago, p.Monto })
            .ToListAsync();

        var proximas = await reservas
            .Include(r => r.Cliente).Include(r => r.Estacion).Include(r => r.Juego).Include(r => r.Pagos)
            .Where(r => r.FechaFin > ahora && (r.Estado == EstadoReserva.Pendiente || r.Estado == EstadoReserva.Confirmada || r.Estado == EstadoReserva.EnCurso))
            .OrderBy(r => r.FechaInicio)
            .Take(6)
            .ToListAsync();

        var juegos = await reservas
            .Where(r => r.JuegoId != null && r.Estado != EstadoReserva.Cancelada)
            .GroupBy(r => r.Juego!.Titulo)
            .Select(g => new ConteoDto { Nombre = g.Key, Cantidad = g.Count() })
            .OrderByDescending(c => c.Cantidad)
            .Take(5)
            .ToListAsync();

        var porTipo = await reservas
            .Where(r => r.Estado != EstadoReserva.Cancelada)
            .GroupBy(r => r.Estacion!.TipoEstacion!.Nombre)
            .Select(g => new ConteoDto { Nombre = g.Key, Cantidad = g.Count() })
            .OrderByDescending(c => c.Cantidad)
            .ToListAsync();

        return new DashboardDto
        {
            EstacionesTotales = estaciones.Count,
            EstacionesDisponibles = estaciones.Count(e => e == EstadoEstacion.Disponible),
            EstacionesOcupadas = estaciones.Count(e => e == EstadoEstacion.Ocupada),
            EstacionesMantenimiento = estaciones.Count(e => e is EstadoEstacion.Mantenimiento or EstadoEstacion.FueraDeServicio),
            ReservasHoy = await reservas.CountAsync(r => r.FechaInicio >= hoy && r.FechaInicio < manana && r.Estado != EstadoReserva.Cancelada),
            ReservasEnCurso = await reservas.CountAsync(r => r.Estado == EstadoReserva.EnCurso),
            ClientesActivos = await _unitOfWork.Repository<Cliente>().Query().CountAsync(c => c.Activo),
            IngresosHoy = pagosMes.Where(p => p.FechaPago >= hoy && p.FechaPago < manana).Sum(p => p.Monto),
            IngresosMes = pagosMes.Sum(p => p.Monto),
            ProximasReservas = _mapper.Map<List<ReservaDto>>(proximas),
            JuegosPopulares = juegos,
            UsoPorTipo = porTipo
        };
    }
}
