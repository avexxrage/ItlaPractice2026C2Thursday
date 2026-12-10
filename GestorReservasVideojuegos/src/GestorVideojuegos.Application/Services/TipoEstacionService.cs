using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class TipoEstacionService : GenericService<TipoEstacion, TipoEstacionDto, TipoEstacionCreateDto>, ITipoEstacionService
{
    public TipoEstacionService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<TipoEstacion> Ordenar(IQueryable<TipoEstacion> q) => q.OrderBy(t => t.Nombre);

    protected override async Task ValidarAsync(TipoEstacionCreateDto dto, int? id)
    {
        var nombre = dto.Nombre.Trim().ToLower();
        if (await Repo.Query().AnyAsync(t => t.Id != id && t.Nombre.ToLower() == nombre))
            throw new BusinessException($"Ya existe un tipo de estación llamado \"{dto.Nombre}\".");
    }
}
