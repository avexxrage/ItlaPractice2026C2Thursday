using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Enums;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class EstacionService : GenericService<Estacion, EstacionDto, EstacionCreateDto>, IEstacionService
{
    public EstacionService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Estacion> ConsultaDetallada() =>
        Repo.Query().Include(e => e.TipoEstacion).Include(e => e.Zona).Include(e => e.Juegos);

    protected override IQueryable<Estacion> Ordenar(IQueryable<Estacion> q) => q.OrderBy(e => e.Codigo);

    protected override async Task ValidarAsync(EstacionCreateDto dto, int? id)
    {
        dto.Codigo = dto.Codigo.Trim().ToUpperInvariant();

        if (await Repo.Query().AnyAsync(e => e.Id != id && e.Codigo == dto.Codigo))
            throw new BusinessException($"Ya existe una estación con el código {dto.Codigo}.");

        if (!await _unitOfWork.Repository<TipoEstacion>().Query().AnyAsync(t => t.Id == dto.TipoEstacionId))
            throw new BusinessException("El tipo de estación indicado no existe.");

        var zona = await _unitOfWork.Repository<Zona>().Query().FirstOrDefaultAsync(z => z.Id == dto.ZonaId)
            ?? throw new BusinessException("La zona indicada no existe.");

        // Capacidad de la zona: si la estación es nueva o cambia de zona, debe caber.
        var enZona = await Repo.Query().CountAsync(e => e.ZonaId == dto.ZonaId && e.Id != id);
        if (enZona >= zona.Capacidad)
            throw new BusinessException($"La zona \"{zona.Nombre}\" está llena ({zona.Capacidad} estaciones).");

        if (id is not null && dto.Estado != EstadoEstacion.Ocupada)
        {
            var enCurso = await _unitOfWork.Repository<Reserva>().Query()
                .AnyAsync(r => r.EstacionId == id && r.Estado == EstadoReserva.EnCurso);
            if (enCurso)
                throw new BusinessException("La estación tiene una sesión en curso. Finalízala antes de cambiar su estado.");
        }
    }

    public async Task<IEnumerable<EstacionDto>> GetDisponiblesAsync(DateTime inicio, DateTime fin, int? tipoEstacionId)
    {
        if (fin <= inicio)
            throw new BusinessException("La hora de fin debe ser posterior a la de inicio.");

        var activos = Reserva.EstadosActivos;
        var query = ConsultaDetallada().AsNoTracking()
            .Where(e => e.Estado != EstadoEstacion.Mantenimiento && e.Estado != EstadoEstacion.FueraDeServicio)
            .Where(e => !e.Reservas.Any(r => activos.Contains(r.Estado) && r.FechaInicio < fin && inicio < r.FechaFin))
            .Where(e => !e.Mantenimientos.Any(m => !m.Completado && m.FechaInicio < fin && inicio < m.FechaFin));

        if (tipoEstacionId is not null)
            query = query.Where(e => e.TipoEstacionId == tipoEstacionId);

        return _mapper.Map<IEnumerable<EstacionDto>>(await query.OrderBy(e => e.Codigo).ToListAsync());
    }
}
