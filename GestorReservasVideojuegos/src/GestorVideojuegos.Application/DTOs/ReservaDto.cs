using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Reserva que la API devuelve.</summary>
public class ReservaDto
{
    public int Id { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string? Notas { get; set; }
    public int ClienteId { get; set; }
    public int EstacionId { get; set; }
    public int? JuegoId { get; set; }
    public EstadoReserva Estado { get; set; }
    public decimal HorasReservadas { get; set; }
    public decimal PrecioHora { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public decimal Total { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal Pendiente => Total - TotalPagado;
    public string? ClienteNombre { get; set; }
    public string? EstacionCodigo { get; set; }
    public string? EstacionNombre { get; set; }
    public string? JuegoTitulo { get; set; }
    public DateTime FechaCreacion { get; set; }
}
