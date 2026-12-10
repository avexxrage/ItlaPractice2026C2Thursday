using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Nivel de membresía del cliente con su porcentaje de descuento.</summary>
public class Membresia : BaseEntity
{
    public Membresia() { }

    public Membresia(string nombre, decimal porcentajeDescuento)
    {
        Nombre = nombre;
        PorcentajeDescuento = porcentajeDescuento;
    }

    public override string ObtenerDescripcion() => $"{Nombre} ({PorcentajeDescuento}% de descuento)";

    /// <summary>Descuento que corresponde a un monto.</summary>
    public decimal CalcularDescuento(decimal monto) => Math.Round(monto * PorcentajeDescuento / 100m, 2);

    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal PorcentajeDescuento { get; set; }

    public ICollection<Cliente> Clientes { get; set; } = new List<Cliente>();
}
