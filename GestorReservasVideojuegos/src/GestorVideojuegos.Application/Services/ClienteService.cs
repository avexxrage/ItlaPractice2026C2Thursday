using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class ClienteService : GenericService<Cliente, ClienteDto, ClienteCreateDto>, IClienteService
{
    public ClienteService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Cliente> ConsultaDetallada() => Repo.Query().Include(c => c.Membresia);

    protected override IQueryable<Cliente> Ordenar(IQueryable<Cliente> q) => q.OrderBy(c => c.Apellidos).ThenBy(c => c.Nombres);

    /// <summary>Guarda la cédula siempre con el formato 000-0000000-0.</summary>
    private static string FormatearCedula(string cedula)
    {
        var d = new string(cedula.Where(char.IsDigit).ToArray());
        return d.Length == 11 ? $"{d[..3]}-{d[3..10]}-{d[10]}" : cedula.Trim();
    }

    protected override async Task ValidarAsync(ClienteCreateDto dto, int? id)
    {
        dto.Cedula = FormatearCedula(dto.Cedula);

        if (dto.FechaNacimiento.Date > DateTime.Today)
            throw new BusinessException("La fecha de nacimiento no puede estar en el futuro.");
        if (dto.FechaNacimiento.Date > DateTime.Today.AddYears(-5))
            throw new BusinessException("El cliente debe tener al menos 5 años.");

        if (await Repo.Query().AnyAsync(c => c.Id != id && c.Cedula == dto.Cedula))
            throw new BusinessException($"Ya existe un cliente con la cédula {dto.Cedula}.");

        if (dto.MembresiaId is not null &&
            !await _unitOfWork.Repository<Membresia>().Query().AnyAsync(m => m.Id == dto.MembresiaId))
            throw new BusinessException("La membresía indicada no existe.");
    }
}
