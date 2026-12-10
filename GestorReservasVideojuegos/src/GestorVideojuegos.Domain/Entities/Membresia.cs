using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Nivel de membresía del cliente con su porcentaje de descuento.</summary>
public class Membresia : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal PorcentajeDescuento { get; set; }

    public ICollection<Cliente> Clientes { get; set; } = new List<Cliente>();
}
