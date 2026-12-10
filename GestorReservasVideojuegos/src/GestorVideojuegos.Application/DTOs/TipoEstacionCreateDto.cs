using System.ComponentModel.DataAnnotations;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de TipoEstacion.</summary>
public class TipoEstacionCreateDto
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(80, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Nombre { get; set; } = string.Empty;
    [StringLength(300, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string? Descripcion { get; set; }
    [Range(0, 100000, ErrorMessage = "{0} debe estar entre {1} y {2}.")] public decimal PrecioBaseHora { get; set; }
}
