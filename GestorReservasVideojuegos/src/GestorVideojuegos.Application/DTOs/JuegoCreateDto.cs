using System.ComponentModel.DataAnnotations;
using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Juego.</summary>
public class JuegoCreateDto
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(120, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Titulo { get; set; } = string.Empty;
    [StringLength(100, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string? Desarrolladora { get; set; }
    [Range(1970, 2100, ErrorMessage = "{0} debe estar entre {1} y {2}.")] public int AnioLanzamiento { get; set; }
    public ClasificacionEdad Clasificacion { get; set; } = ClasificacionEdad.Todos;
    [Range(1, 64, ErrorMessage = "{0} debe estar entre {1} y {2}.")] public int JugadoresMaximos { get; set; } = 1;
    public bool Activo { get; set; } = true;
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int GeneroJuegoId { get; set; }
}
