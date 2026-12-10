using System.ComponentModel.DataAnnotations;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Membresia.</summary>
public class MembresiaCreateDto
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(60, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Nombre { get; set; } = string.Empty;
    [StringLength(300, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string? Descripcion { get; set; }
    [Range(0, 100, ErrorMessage = "{0} debe estar entre {1} y {2}.")] public decimal PorcentajeDescuento { get; set; }
}
