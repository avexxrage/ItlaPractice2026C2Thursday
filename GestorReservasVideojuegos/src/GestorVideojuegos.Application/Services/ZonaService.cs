using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class ZonaService : GenericService<Zona, ZonaDto, ZonaCreateDto>, IZonaService
{
    public ZonaService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Zona> Ordenar(IQueryable<Zona> q) => q.OrderBy(z => z.Nombre);

    protected override async Task ValidarAsync(ZonaCreateDto dto, int? id)
    {
        var nombre = dto.Nombre.Trim().ToLower();
        if (await Repo.Query().AnyAsync(z => z.Id != id && z.Nombre.ToLower() == nombre))
            throw new BusinessException($"Ya existe una zona llamada \"{dto.Nombre}\".");

        if (id is not null)
        {
            var estaciones = await _unitOfWork.Repository<Estacion>().Query().CountAsync(e => e.ZonaId == id);
            if (dto.Capacidad < estaciones)
                throw new BusinessException($"La zona ya tiene {estaciones} estaciones; la capacidad no puede ser menor.");
        }
    }
}
