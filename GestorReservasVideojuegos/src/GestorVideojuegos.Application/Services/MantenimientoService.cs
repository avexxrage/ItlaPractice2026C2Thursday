using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Enums;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

/// <summary>
/// Un mantenimiento bloquea la estación: mientras esté abierto y cubra el momento
/// actual, la estación pasa a estado Mantenimiento; al completarlo vuelve a Disponible.
/// </summary>
public class MantenimientoService : GenericService<Mantenimiento, MantenimientoDto, MantenimientoCreateDto>, IMantenimientoService
{
    public MantenimientoService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Mantenimiento> ConsultaDetallada() => Repo.Query().Include(m => m.Estacion);

    protected override IQueryable<Mantenimiento> Ordenar(IQueryable<Mantenimiento> q) => q.OrderByDescending(m => m.FechaInicio);

    protected override async Task ValidarAsync(MantenimientoCreateDto dto, int? id)
    {
        if (dto.FechaFin <= dto.FechaInicio)
            throw new BusinessException("La fecha de fin debe ser posterior a la de inicio.");

        if (!await _unitOfWork.Repository<Estacion>().Query().AnyAsync(e => e.Id == dto.EstacionId))
            throw new BusinessException("La estación indicada no existe.");

        if (dto.Completado) return;

        var activos = Reserva.EstadosActivos;
        var reservas = await _unitOfWork.Repository<Reserva>().Query()
            .Where(r => r.EstacionId == dto.EstacionId && activos.Contains(r.Estado))
            .Where(r => r.FechaInicio < dto.FechaFin && dto.FechaInicio < r.FechaFin)
            .CountAsync();
        if (reservas > 0)
            throw new BusinessException(
                $"Hay {reservas} reserva(s) activa(s) en ese periodo. Cancélalas o muévelas antes de programar el mantenimiento.");
    }

    public override async Task<MantenimientoDto> CreateAsync(MantenimientoCreateDto dto)
    {
        var creado = await base.CreateAsync(dto);
        await SincronizarEstacionAsync(dto.EstacionId);
        return (await GetByIdAsync(creado.Id))!;
    }

    public override async Task<MantenimientoDto?> UpdateAsync(int id, MantenimientoCreateDto dto)
    {
        var anterior = await Repo.Query().AsNoTracking().Where(m => m.Id == id).Select(m => (int?)m.EstacionId).FirstOrDefaultAsync();
        var actualizado = await base.UpdateAsync(id, dto);
        if (actualizado is null) return null;

        await SincronizarEstacionAsync(dto.EstacionId);
        if (anterior is not null && anterior != dto.EstacionId)
            await SincronizarEstacionAsync(anterior.Value);
        return await GetByIdAsync(id);
    }

    public override async Task<bool> DeleteAsync(int id)
    {
        var estacionId = await Repo.Query().AsNoTracking().Where(m => m.Id == id).Select(m => (int?)m.EstacionId).FirstOrDefaultAsync();
        var borrado = await base.DeleteAsync(id);
        if (borrado && estacionId is not null) await SincronizarEstacionAsync(estacionId.Value);
        return borrado;
    }

    /// <summary>Pone la estación en Mantenimiento si hay uno abierto ahora, o la libera si ya no.</summary>
    private async Task SincronizarEstacionAsync(int estacionId)
    {
        var estacion = await _unitOfWork.Repository<Estacion>().GetByIdAsync(estacionId);
        if (estacion is null) return;

        var ahora = DateTime.Now;
        var abierto = await Repo.Query()
            .AnyAsync(m => m.EstacionId == estacionId && !m.Completado && m.FechaInicio <= ahora && ahora < m.FechaFin);

        if (abierto && estacion.Estado == EstadoEstacion.Disponible)
            estacion.Estado = EstadoEstacion.Mantenimiento;
        else if (!abierto && estacion.Estado == EstadoEstacion.Mantenimiento)
            estacion.Estado = EstadoEstacion.Disponible;
        else
            return;

        estacion.FechaModificacion = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();
    }
}
