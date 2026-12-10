using System.ComponentModel.DataAnnotations;
using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Estacion.</summary>
public class EstacionCreateDto
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(20, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Codigo { get; set; } = string.Empty;
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(100, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Nombre { get; set; } = string.Empty;
    [StringLength(400, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string? Especificaciones { get; set; }
    public EstadoEstacion Estado { get; set; } = EstadoEstacion.Disponible;
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int TipoEstacionId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int ZonaId { get; set; }
}
