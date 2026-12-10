using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>
/// Tiempo reservado por un cliente en una estación. Guarda el precio aplicado
/// en el momento de reservar, para que un cambio de tarifa no altere reservas viejas.
/// </summary>
public class Reserva : BaseEntity
{
    public Reserva() { }

    public Reserva(int clienteId, int estacionId, DateTime fechaInicio, DateTime fechaFin)
    {
        ClienteId = clienteId;
        EstacionId = estacionId;
        FechaInicio = fechaInicio;
        FechaFin = fechaFin;
    }

    public override string ObtenerDescripcion() => $"#{Id} {FechaInicio:dd/MM HH:mm}-{FechaFin:HH:mm} ({Estado})";

    /// <summary>Duración en horas.</summary>
    public decimal CalcularHoras() => Math.Round((decimal)(FechaFin - FechaInicio).TotalHours, 2);

    /// <summary>¿Ocupa la estación? (pendiente, confirmada o en curso)</summary>
    public bool EstaActiva() => EstadosActivos.Contains(Estado);

    /// <summary>¿Choca con un rango de tiempo? (sobrecarga 1: fechas)</summary>
    public bool SeSolapaCon(DateTime inicio, DateTime fin) => FechaInicio < fin && inicio < FechaFin;

    /// <summary>¿Choca con otra reserva activa de la misma estación? (sobrecarga 2: otra reserva)</summary>
    public bool SeSolapaCon(Reserva otra) =>
        otra.Id != Id && otra.EstacionId == EstacionId && otra.EstaActiva() && SeSolapaCon(otra.FechaInicio, otra.FechaFin);

    /// <summary>Calcula el precio sin descuento (sobrecarga 1).</summary>
    public void CalcularTotal(decimal precioHora) => CalcularTotal(precioHora, 0);

    /// <summary>Calcula el precio aplicando un porcentaje de descuento (sobrecarga 2).</summary>
    public void CalcularTotal(decimal precioHora, decimal porcentajeDescuento)
    {
        HorasReservadas = CalcularHoras();
        PrecioHora = precioHora;
        Subtotal = Math.Round(HorasReservadas * precioHora, 2);
        Descuento = Math.Round(Subtotal * porcentajeDescuento / 100m, 2);
        Total = Subtotal - Descuento;
    }

    public decimal TotalPagado() => Pagos.Sum(p => p.Monto);

    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public EstadoReserva Estado { get; set; } = EstadoReserva.Pendiente;
    public string? Notas { get; set; }

    public decimal HorasReservadas { get; set; }
    public decimal PrecioHora { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public decimal Total { get; set; }

    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public int EstacionId { get; set; }
    public Estacion? Estacion { get; set; }

    /// <summary>Juego que el cliente piensa usar (opcional).</summary>
    public int? JuegoId { get; set; }
    public Juego? Juego { get; set; }

    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();

    /// <summary>Estados que ocupan la estación (bloquean el horario para otras reservas).</summary>
    public static readonly EstadoReserva[] EstadosActivos = { EstadoReserva.Pendiente, EstadoReserva.Confirmada, EstadoReserva.EnCurso };
}
