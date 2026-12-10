using AutoMapper;
using GestorVideojuegos.Application.Common;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Enums;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

/// <summary>
/// Servicio central del sistema. Además del CRUD, aplica las reglas del negocio:
/// horario del centro, disponibilidad de la estación, clasificación por edad
/// del juego, tarifa por franja horaria y descuento por membresía.
/// </summary>
public class ReservaService : GenericService<Reserva, ReservaDto, ReservaCreateDto>, IReservaService
{
    private static readonly TimeSpan DuracionMinima = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan DuracionMaxima = TimeSpan.FromHours(12);

    public ReservaService(IUnitOfWork unitOfWork, IMapper mapper) : base(unitOfWork, mapper) { }

    protected override IQueryable<Reserva> ConsultaDetallada() => Repo.Query()
        .Include(r => r.Cliente)
        .Include(r => r.Estacion)
        .Include(r => r.Juego)
        .Include(r => r.Pagos);

    protected override IQueryable<Reserva> Ordenar(IQueryable<Reserva> q) => q.OrderByDescending(r => r.FechaInicio);

    // ---------------------------------------------------------------- CRUD

    public override async Task<ReservaDto> CreateAsync(ReservaCreateDto dto)
    {
        if (dto.FechaInicio < DateTime.Now.AddMinutes(-5))
            throw new BusinessException("No se puede reservar en una fecha u hora que ya pasó.");

        var precio = await ValidarYCalcularAsync(dto, null);
        var reserva = _mapper.Map<Reserva>(dto);
        AplicarPrecio(reserva, precio);
        reserva.Estado = EstadoReserva.Pendiente;

        await Repo.AddAsync(reserva);
        await _unitOfWork.SaveChangesAsync();
        return (await GetByIdAsync(reserva.Id))!;
    }

    public override async Task<ReservaDto?> UpdateAsync(int id, ReservaCreateDto dto)
    {
        var reserva = await Repo.GetByIdAsync(id);
        if (reserva is null) return null;

        if (reserva.Estado is not (EstadoReserva.Pendiente or EstadoReserva.Confirmada))
            throw new BusinessException($"Una reserva {Textos.Estado(reserva.Estado)} ya no se puede editar.");

        var precio = await ValidarYCalcularAsync(dto, id);
        _mapper.Map(dto, reserva);
        AplicarPrecio(reserva, precio);
        reserva.FechaModificacion = DateTime.UtcNow;

        Repo.Update(reserva);
        await _unitOfWork.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public override async Task<bool> DeleteAsync(int id)
    {
        var reserva = await Repo.GetByIdAsync(id);
        if (reserva is null) return false;
        if (reserva.Estado == EstadoReserva.EnCurso)
            throw new BusinessException("La reserva está en curso. Finalízala o cancélala antes de eliminarla.");
        return await base.DeleteAsync(id);
    }

    // ---------------------------------------------------------- Consultas

    public async Task<IEnumerable<ReservaDto>> GetAgendaAsync(DateTime fecha)
    {
        var desde = fecha.Date;
        var hasta = desde.AddDays(1);
        var lista = await ConsultaDetallada().AsNoTracking()
            .Where(r => r.FechaInicio < hasta && r.FechaFin > desde)
            .OrderBy(r => r.FechaInicio)
            .ToListAsync();
        return _mapper.Map<IEnumerable<ReservaDto>>(lista);
    }

    public async Task<CotizacionDto> CotizarAsync(int estacionId, DateTime inicio, DateTime fin, int? clienteId)
    {
        var dto = new ReservaCreateDto { EstacionId = estacionId, FechaInicio = inicio, FechaFin = fin, ClienteId = clienteId ?? 0 };
        try
        {
            var precio = await ValidarYCalcularAsync(dto, null, clienteId is null);
            return precio.ACotizacion(true, null);
        }
        catch (BusinessException ex)
        {
            // Aunque no esté disponible, devolvemos el precio si se pudo calcular.
            var precio = await CalcularPrecioSeguroAsync(estacionId, inicio, fin, clienteId);
            return precio?.ACotizacion(false, ex.Message) ?? new CotizacionDto { Disponible = false, Motivo = ex.Message };
        }
    }

    // --------------------------------------------------- Cambios de estado

    public Task<ReservaDto> ConfirmarAsync(int id) => CambiarEstadoAsync(id, r =>
    {
        Exigir(r, EstadoReserva.Pendiente);
        r.Estado = EstadoReserva.Confirmada;
    });

    public Task<ReservaDto> IniciarAsync(int id) => CambiarEstadoAsync(id, r =>
    {
        Exigir(r, EstadoReserva.Pendiente, EstadoReserva.Confirmada);
        if (DateTime.Now < r.FechaInicio.AddMinutes(-15))
            throw new BusinessException("La sesión solo se puede iniciar desde 15 minutos antes de la hora reservada.");
        if (DateTime.Now > r.FechaFin)
            throw new BusinessException("El tiempo reservado ya terminó. Marca la reserva como \"no asistió\" o cancélala.");
        if (r.Estacion!.Estado is EstadoEstacion.Mantenimiento or EstadoEstacion.FueraDeServicio)
            throw new BusinessException($"La estación {r.Estacion.Codigo} no está disponible en este momento.");

        r.Estado = EstadoReserva.EnCurso;
        r.Estacion.Estado = EstadoEstacion.Ocupada;
    });

    public Task<ReservaDto> FinalizarAsync(int id) => CambiarEstadoAsync(id, r =>
    {
        Exigir(r, EstadoReserva.EnCurso);
        r.Estado = EstadoReserva.Finalizada;
        if (r.Estacion!.Estado == EstadoEstacion.Ocupada)
            r.Estacion.Estado = EstadoEstacion.Disponible;
    });

    public Task<ReservaDto> CancelarAsync(int id) => CambiarEstadoAsync(id, r =>
    {
        Exigir(r, EstadoReserva.Pendiente, EstadoReserva.Confirmada);
        r.Estado = EstadoReserva.Cancelada;
    });

    public Task<ReservaDto> MarcarNoAsistioAsync(int id) => CambiarEstadoAsync(id, r =>
    {
        Exigir(r, EstadoReserva.Pendiente, EstadoReserva.Confirmada);
        if (DateTime.Now < r.FechaInicio)
            throw new BusinessException("Todavía no ha llegado la hora de la reserva.");
        r.Estado = EstadoReserva.NoAsistio;
    });

    private async Task<ReservaDto> CambiarEstadoAsync(int id, Action<Reserva> cambio)
    {
        var reserva = await Repo.Query().Include(r => r.Estacion).FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new KeyNotFoundException($"No existe la reserva {id}.");

        cambio(reserva);
        reserva.FechaModificacion = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();
        return (await GetByIdAsync(id))!;
    }

    private static void Exigir(Reserva r, params EstadoReserva[] permitidos)
    {
        if (!permitidos.Contains(r.Estado))
            throw new BusinessException(
                $"La reserva está {Textos.Estado(r.Estado)}; esta acción solo aplica a reservas " +
                string.Join(" o ", permitidos.Select(Textos.Estado)) + ".");
    }

    // ---------------------------------------------- Reglas y precio

    /// <summary>
    /// Valida todas las reglas de una reserva y devuelve el precio calculado.
    /// <paramref name="sinCliente"/> permite cotizar sin elegir cliente.
    /// </summary>
    private async Task<Precio> ValidarYCalcularAsync(ReservaCreateDto dto, int? id, bool sinCliente = false)
    {
        var inicio = dto.FechaInicio;
        var fin = dto.FechaFin;
        var duracion = fin - inicio;

        if (duracion <= TimeSpan.Zero)
            throw new BusinessException("La hora de fin debe ser posterior a la de inicio.");
        if (duracion < DuracionMinima)
            throw new BusinessException("La reserva mínima es de 30 minutos.");
        if (duracion > DuracionMaxima)
            throw new BusinessException("La reserva máxima es de 12 horas.");

        await ValidarHorarioAsync(inicio, fin);

        var estacion = await _unitOfWork.Repository<Estacion>().Query()
            .Include(e => e.TipoEstacion)
            .FirstOrDefaultAsync(e => e.Id == dto.EstacionId)
            ?? throw new BusinessException("La estación indicada no existe.");

        if (estacion.Estado is EstadoEstacion.Mantenimiento or EstadoEstacion.FueraDeServicio)
            throw new BusinessException($"La estación {estacion.Codigo} está en {(estacion.Estado == EstadoEstacion.Mantenimiento ? "mantenimiento" : "fuera de servicio")}.");

        var activos = Reserva.EstadosActivos;
        var choque = await Repo.Query()
            .Where(r => r.Id != id && r.EstacionId == dto.EstacionId && activos.Contains(r.Estado))
            .Where(r => r.FechaInicio < fin && inicio < r.FechaFin)
            .OrderBy(r => r.FechaInicio)
            .FirstOrDefaultAsync();
        if (choque is not null)
            throw new BusinessException(
                $"La estación {estacion.Codigo} ya está reservada de {choque.FechaInicio:HH:mm} a {choque.FechaFin:HH:mm} ese día.");

        var mant = await _unitOfWork.Repository<Mantenimiento>().Query()
            .Where(m => m.EstacionId == dto.EstacionId && !m.Completado && m.FechaInicio < fin && inicio < m.FechaFin)
            .FirstOrDefaultAsync();
        if (mant is not null)
            throw new BusinessException($"La estación {estacion.Codigo} tiene mantenimiento programado en ese horario ({mant.Motivo}).");

        Cliente? cliente = null;
        if (!sinCliente)
        {
            cliente = await _unitOfWork.Repository<Cliente>().Query()
                .Include(c => c.Membresia)
                .FirstOrDefaultAsync(c => c.Id == dto.ClienteId)
                ?? throw new BusinessException("El cliente indicado no existe.");

            if (!cliente.Activo)
                throw new BusinessException($"{cliente.Nombres} {cliente.Apellidos} está inactivo y no puede reservar.");

            var otra = await Repo.Query()
                .Include(r => r.Estacion)
                .Where(r => r.Id != id && r.ClienteId == dto.ClienteId && activos.Contains(r.Estado))
                .Where(r => r.FechaInicio < fin && inicio < r.FechaFin)
                .FirstOrDefaultAsync();
            if (otra is not null)
                throw new BusinessException($"El cliente ya tiene otra reserva en ese horario (estación {otra.Estacion!.Codigo}).");
        }

        if (dto.JuegoId is not null)
        {
            var juego = await _unitOfWork.Repository<Juego>().Query().FirstOrDefaultAsync(j => j.Id == dto.JuegoId)
                ?? throw new BusinessException("El juego indicado no existe.");
            if (!juego.Activo)
                throw new BusinessException($"\"{juego.Titulo}\" no está disponible actualmente.");

            var instalado = await _unitOfWork.Repository<EstacionJuego>().Query()
                .AnyAsync(x => x.EstacionId == dto.EstacionId && x.JuegoId == dto.JuegoId);
            if (!instalado)
                throw new BusinessException($"\"{juego.Titulo}\" no está instalado en la estación {estacion.Codigo}.");

            var edadMinima = Textos.EdadMinima(juego.Clasificacion);
            if (cliente is not null && cliente.EdadEn(inicio) < edadMinima)
                throw new BusinessException($"\"{juego.Titulo}\" es para mayores de {edadMinima} años y el cliente tiene {cliente.EdadEn(inicio)}.");
        }

        return await CalcularPrecioAsync(estacion, inicio, fin, cliente?.Membresia);
    }

    private async Task ValidarHorarioAsync(DateTime inicio, DateTime fin)
    {
        var horario = await _unitOfWork.Repository<Horario>().Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.DiaSemana == inicio.DayOfWeek);

        var dia = Textos.Dia(inicio.DayOfWeek);
        if (horario is null || horario.Cerrado)
            throw new BusinessException($"El centro no abre los {dia}.");

        var apertura = inicio.Date + horario.HoraApertura;
        var cierre = inicio.Date + horario.HoraCierre;
        if (inicio < apertura || fin > cierre)
            throw new BusinessException(
                $"Los {dia} el centro abre de {Textos.Hora(horario.HoraApertura)} a {Textos.Hora(horario.HoraCierre)}; la reserva debe quedar dentro de ese horario.");
    }

    private async Task<Precio> CalcularPrecioAsync(Estacion estacion, DateTime inicio, DateTime fin, Membresia? membresia)
    {
        // Se filtra la franja en memoria porque SQLite no compara columnas TimeSpan de forma fiable.
        var tarifas = await _unitOfWork.Repository<Tarifa>().Query().AsNoTracking()
            .Where(t => t.Activa && t.TipoEstacionId == estacion.TipoEstacionId)
            .ToListAsync();

        var hora = inicio.TimeOfDay;
        var tarifa = tarifas
            .Where(t => t.DiaSemana == null || t.DiaSemana == inicio.DayOfWeek)
            .Where(t => t.HoraInicio <= hora && hora < t.HoraFin)
            .OrderByDescending(t => t.DiaSemana.HasValue) // la tarifa de un día concreto gana a la general
            .ThenBy(t => t.PrecioHora)
            .FirstOrDefault();

        var horas = Math.Round((decimal)(fin - inicio).TotalHours, 2);
        var precioHora = tarifa?.PrecioHora ?? estacion.TipoEstacion!.PrecioBaseHora;
        var subtotal = Math.Round(horas * precioHora, 2);
        var porcentaje = membresia?.PorcentajeDescuento ?? 0;
        var descuento = Math.Round(subtotal * porcentaje / 100m, 2);

        return new Precio(horas, precioHora, tarifa?.Nombre ?? "Precio base", subtotal, porcentaje, descuento);
    }

    private async Task<Precio?> CalcularPrecioSeguroAsync(int estacionId, DateTime inicio, DateTime fin, int? clienteId)
    {
        if (fin <= inicio) return null;
        var estacion = await _unitOfWork.Repository<Estacion>().Query().Include(e => e.TipoEstacion)
            .AsNoTracking().FirstOrDefaultAsync(e => e.Id == estacionId);
        if (estacion is null) return null;
        var membresia = clienteId is null ? null : await _unitOfWork.Repository<Cliente>().Query()
            .Where(c => c.Id == clienteId).Select(c => c.Membresia).FirstOrDefaultAsync();
        return await CalcularPrecioAsync(estacion, inicio, fin, membresia);
    }

    private static void AplicarPrecio(Reserva r, Precio p)
    {
        r.HorasReservadas = p.Horas;
        r.PrecioHora = p.PrecioHora;
        r.Subtotal = p.Subtotal;
        r.Descuento = p.Descuento;
        r.Total = p.Subtotal - p.Descuento;
    }

    private sealed record Precio(decimal Horas, decimal PrecioHora, string Tarifa, decimal Subtotal, decimal Porcentaje, decimal Descuento)
    {
        public CotizacionDto ACotizacion(bool disponible, string? motivo) => new()
        {
            Disponible = disponible,
            Motivo = motivo,
            Horas = Horas,
            PrecioHora = PrecioHora,
            TarifaAplicada = Tarifa,
            Subtotal = Subtotal,
            PorcentajeDescuento = Porcentaje,
            Descuento = Descuento,
            Total = Subtotal - Descuento
        };
    }
}
