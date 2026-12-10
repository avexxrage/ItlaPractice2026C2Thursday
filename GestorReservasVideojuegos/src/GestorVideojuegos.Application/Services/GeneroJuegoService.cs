using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class GeneroJuegoService : GenericService<GeneroJuego, GeneroJuegoDto, GeneroJuegoCreateDto>, IGeneroJuegoService
{
    public GeneroJuegoService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<GeneroJuego> Ordenar(IQueryable<GeneroJuego> q) => q.OrderBy(g => g.Nombre);

    protected override async Task ValidarAsync(GeneroJuegoCreateDto dto, int? id)
    {
        var nombre = dto.Nombre.Trim().ToLower();
        if (await Repo.Query().AnyAsync(g => g.Id != id && g.Nombre.ToLower() == nombre))
            throw new BusinessException($"Ya existe el género \"{dto.Nombre}\".");
    }
}
