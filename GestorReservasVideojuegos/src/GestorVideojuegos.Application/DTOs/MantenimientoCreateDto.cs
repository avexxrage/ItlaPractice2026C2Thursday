using System.ComponentModel.DataAnnotations;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Mantenimiento.</summary>
public class MantenimientoCreateDto
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(200, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Motivo { get; set; } = string.Empty;
    public bool Completado { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int EstacionId { get; set; }
}
