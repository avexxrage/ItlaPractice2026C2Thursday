using GestorVideojuegos.Application.DTOs;

namespace GestorVideojuegos.Application.Interfaces;

public interface IReservaService : IGenericService<ReservaDto, ReservaCreateDto>
{
    /// <summary>Calcula precio y disponibilidad sin guardar nada.</summary>
    Task<CotizacionDto> CotizarAsync(int estacionId, DateTime inicio, DateTime fin, int? clienteId);

    /// <summary>Reservas de un día, ordenadas por hora.</summary>
    Task<IEnumerable<ReservaDto>> GetAgendaAsync(DateTime fecha);

    Task<ReservaDto> ConfirmarAsync(int id);
    Task<ReservaDto> IniciarAsync(int id);
    Task<ReservaDto> FinalizarAsync(int id);
    Task<ReservaDto> CancelarAsync(int id);
    Task<ReservaDto> MarcarNoAsistioAsync(int id);
}
