using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Domain.Entities;

public class Pago : BaseEntity
{
    public Pago() { }

    public Pago(int reservaId, decimal monto, MetodoPago metodo)
    {
        ReservaId = reservaId;
        Monto = monto;
        Metodo = metodo;
    }

    public override string ObtenerDescripcion() => $"RD$ {Monto:N2} en {Metodo}";

    public decimal Monto { get; set; }
    public MetodoPago Metodo { get; set; } = MetodoPago.Efectivo;
    public DateTime FechaPago { get; set; } = DateTime.Now;
    public string? Referencia { get; set; }

    public int ReservaId { get; set; }
    public Reserva? Reserva { get; set; }
}
