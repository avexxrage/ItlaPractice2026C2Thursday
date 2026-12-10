using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class JuegoService : GenericService<Juego, JuegoDto, JuegoCreateDto>, IJuegoService
{
    public JuegoService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Juego> ConsultaDetallada() => Repo.Query().Include(j => j.GeneroJuego);

    protected override IQueryable<Juego> Ordenar(IQueryable<Juego> q) => q.OrderBy(j => j.Titulo);

    protected override async Task ValidarAsync(JuegoCreateDto dto, int? id)
    {
        if (dto.AnioLanzamiento > DateTime.Today.Year + 1)
            throw new BusinessException("El año de lanzamiento no puede estar tan lejos en el futuro.");

        if (!await _unitOfWork.Repository<GeneroJuego>().Query().AnyAsync(g => g.Id == dto.GeneroJuegoId))
            throw new BusinessException("El género indicado no existe.");

        var titulo = dto.Titulo.Trim().ToLower();
        if (await Repo.Query().AnyAsync(j => j.Id != id && j.Titulo.ToLower() == titulo))
            throw new BusinessException($"El juego \"{dto.Titulo}\" ya está registrado.");
    }
}
