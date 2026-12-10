using GestorVideojuegos.Application.DTOs;

namespace GestorVideojuegos.Application.Interfaces;

public interface IEstacionService : IGenericService<EstacionDto, EstacionCreateDto>
{
    /// <summary>Estaciones libres en un rango de tiempo (sin reservas activas ni mantenimiento).</summary>
    Task<IEnumerable<EstacionDto>> GetDisponiblesAsync(DateTime inicio, DateTime fin, int? tipoEstacionId);
}
