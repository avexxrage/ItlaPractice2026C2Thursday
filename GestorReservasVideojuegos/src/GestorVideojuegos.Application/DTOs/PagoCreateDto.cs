using System.ComponentModel.DataAnnotations;
using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Pago.</summary>
public class PagoCreateDto
{
    [Range(0.01, 1000000, ErrorMessage = "{0} debe estar entre {1} y {2}.")] public decimal Monto { get; set; }
    public MetodoPago Metodo { get; set; } = MetodoPago.Efectivo;
    public DateTime FechaPago { get; set; } = DateTime.Now;
    [StringLength(60, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string? Referencia { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int ReservaId { get; set; }
}
