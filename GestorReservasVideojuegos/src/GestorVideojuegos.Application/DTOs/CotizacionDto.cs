namespace GestorVideojuegos.Application.DTOs;

/// <summary>Resultado de cotizar una reserva antes de crearla.</summary>
public class CotizacionDto
{
    public bool Disponible { get; set; }
    public string? Motivo { get; set; }
    public decimal Horas { get; set; }
    public decimal PrecioHora { get; set; }
    public string TarifaAplicada { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public decimal Descuento { get; set; }
    public decimal Total { get; set; }
}
