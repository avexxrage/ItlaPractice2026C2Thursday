using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class HorarioService : GenericService<Horario, HorarioDto, HorarioCreateDto>, IHorarioService
{
    public HorarioService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Horario> Ordenar(IQueryable<Horario> q) => q.OrderBy(h => h.DiaSemana);

    protected override async Task ValidarAsync(HorarioCreateDto dto, int? id)
    {
        if (await Repo.Query().AnyAsync(h => h.Id != id && h.DiaSemana == dto.DiaSemana))
            throw new BusinessException($"Ya hay un horario registrado para el {Textos.Dia(dto.DiaSemana)}.");

        if (!dto.Cerrado && dto.HoraCierre <= dto.HoraApertura)
            throw new BusinessException("La hora de cierre debe ser posterior a la de apertura.");
    }
}
