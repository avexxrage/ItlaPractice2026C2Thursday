using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>
/// Tiempo reservado por un cliente en una estación. Guarda el precio aplicado
/// en el momento de reservar, para que un cambio de tarifa no altere reservas viejas.
/// </summary>
public class Reserva : BaseEntity
{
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
