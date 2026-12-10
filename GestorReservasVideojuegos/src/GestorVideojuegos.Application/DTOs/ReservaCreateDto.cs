using System.ComponentModel.DataAnnotations;
using GestorVideojuegos.Domain.Enums;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Reserva.</summary>
public class ReservaCreateDto
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    [StringLength(300, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string? Notas { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int ClienteId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int EstacionId { get; set; }
    public int? JuegoId { get; set; }
}
