using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Pago que la API devuelve.</summary>
public class PagoDto
{
    public int Id { get; set; }
    public decimal Monto { get; set; }
    public MetodoPago Metodo { get; set; } = MetodoPago.Efectivo;
    public DateTime FechaPago { get; set; } = DateTime.Now;
    public string? Referencia { get; set; }
    public int ReservaId { get; set; }
    public string? ClienteNombre { get; set; }
    public string? EstacionCodigo { get; set; }
    public DateTime FechaCreacion { get; set; }
}
