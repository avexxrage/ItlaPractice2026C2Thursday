using GestorVideojuegos.Application.DTOs;

namespace GestorVideojuegos.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetResumenAsync();
}
