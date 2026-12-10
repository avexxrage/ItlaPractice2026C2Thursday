using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class EstacionJuegoService : GenericService<EstacionJuego, EstacionJuegoDto, EstacionJuegoCreateDto>, IEstacionJuegoService
{
    public EstacionJuegoService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<EstacionJuego> ConsultaDetallada() =>
        Repo.Query().Include(x => x.Estacion).Include(x => x.Juego);

    protected override IQueryable<EstacionJuego> Ordenar(IQueryable<EstacionJuego> q) =>
        q.OrderBy(x => x.Estacion!.Codigo).ThenBy(x => x.Juego!.Titulo);

    protected override async Task ValidarAsync(EstacionJuegoCreateDto dto, int? id)
    {
        if (!await _unitOfWork.Repository<Estacion>().Query().AnyAsync(e => e.Id == dto.EstacionId))
            throw new BusinessException("La estación indicada no existe.");
        if (!await _unitOfWork.Repository<Juego>().Query().AnyAsync(j => j.Id == dto.JuegoId))
            throw new BusinessException("El juego indicado no existe.");

        if (await Repo.Query().AnyAsync(x => x.Id != id && x.EstacionId == dto.EstacionId && x.JuegoId == dto.JuegoId))
            throw new BusinessException("Ese juego ya está instalado en esa estación.");
    }
}
