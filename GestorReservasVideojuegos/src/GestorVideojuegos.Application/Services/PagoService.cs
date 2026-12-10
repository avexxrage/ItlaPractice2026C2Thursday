using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Enums;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

public class PagoService : GenericService<Pago, PagoDto, PagoCreateDto>, IPagoService
{
    public PagoService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Pago> ConsultaDetallada() => Repo.Query()
        .Include(p => p.Reserva).ThenInclude(r => r!.Cliente)
        .Include(p => p.Reserva).ThenInclude(r => r!.Estacion);

    protected override IQueryable<Pago> Ordenar(IQueryable<Pago> q) => q.OrderByDescending(p => p.FechaPago);

    protected override async Task ValidarAsync(PagoCreateDto dto, int? id)
    {
        var reserva = await _unitOfWork.Repository<Reserva>().Query()
            .Include(r => r.Pagos)
            .FirstOrDefaultAsync(r => r.Id == dto.ReservaId)
            ?? throw new BusinessException("La reserva indicada no existe.");

        if (reserva.Estado is EstadoReserva.Cancelada or EstadoReserva.NoAsistio)
            throw new BusinessException($"No se registran pagos de una reserva {Textos.Estado(reserva.Estado)}.");

        if (dto.Metodo != MetodoPago.Efectivo && string.IsNullOrWhiteSpace(dto.Referencia))
            throw new BusinessException("Los pagos con tarjeta o transferencia necesitan un número de referencia.");

        // La suma de decimales se hace en memoria (SQLite no suma decimales en SQL).
        var pagado = reserva.Pagos.Where(p => p.Id != id).Sum(p => p.Monto);
        var pendiente = reserva.Total - pagado;
        if (dto.Monto > pendiente)
            throw new BusinessException($"El monto supera lo pendiente de la reserva (RD$ {pendiente:N2}).");
    }
}
