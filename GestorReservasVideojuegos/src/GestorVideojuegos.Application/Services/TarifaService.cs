using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class TarifaService : GenericService<Tarifa, TarifaDto, TarifaCreateDto>, ITarifaService
{
    public TarifaService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Tarifa> ConsultaDetallada() => Repo.Query().Include(t => t.TipoEstacion);

    /// <summary>
    /// SQLite no sabe ordenar columnas TimeSpan, así que el orden por hora se hace en memoria.
    /// </summary>
    public override async Task<IEnumerable<TarifaDto>> GetAllAsync()
    {
        var lista = await ConsultaDetallada().AsNoTracking().ToListAsync();
        var ordenada = lista.OrderBy(t => t.TipoEstacion?.Nombre).ThenBy(t => t.DiaSemana.HasValue).ThenBy(t => t.HoraInicio);
        return _mapper.Map<IEnumerable<TarifaDto>>(ordenada);
    }

    protected override async Task ValidarAsync(TarifaCreateDto dto, int? id)
    {
        if (dto.HoraFin <= dto.HoraInicio)
            throw new BusinessException("La hora de fin de la tarifa debe ser posterior a la hora de inicio.");
        if (dto.HoraFin > TimeSpan.FromHours(24))
            throw new BusinessException("La hora de fin no puede pasar de las 24:00.");

        if (!await _unitOfWork.Repository<TipoEstacion>().Query().AnyAsync(t => t.Id == dto.TipoEstacionId))
            throw new BusinessException("El tipo de estación indicado no existe.");

        if (!dto.Activa) return;

        // Dos tarifas activas del mismo tipo y día no pueden cubrir la misma franja.
        var choque = await Repo.Query()
            .Where(t => t.Id != id && t.Activa && t.TipoEstacionId == dto.TipoEstacionId && t.DiaSemana == dto.DiaSemana)
            .ToListAsync();
        var otra = choque.FirstOrDefault(t => t.HoraInicio < dto.HoraFin && dto.HoraInicio < t.HoraFin);
        if (otra is not null)
            throw new BusinessException(
                $"La franja choca con la tarifa \"{otra.Nombre}\" ({Textos.Hora(otra.HoraInicio)}–{Textos.Hora(otra.HoraFin)}).");
    }
}
