using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class MembresiaService : GenericService<Membresia, MembresiaDto, MembresiaCreateDto>, IMembresiaService
{
    public MembresiaService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Membresia> Ordenar(IQueryable<Membresia> q) => q.OrderBy(m => m.Nombre);

    protected override async Task ValidarAsync(MembresiaCreateDto dto, int? id)
    {
        var nombre = dto.Nombre.Trim().ToLower();
        if (await Repo.Query().AnyAsync(m => m.Id != id && m.Nombre.ToLower() == nombre))
            throw new BusinessException($"Ya existe la membresía \"{dto.Nombre}\".");
    }
}
