using System.ComponentModel.DataAnnotations;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Tarifa.</summary>
public class TarifaCreateDto
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(80, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Nombre { get; set; } = string.Empty;
    [Range(0, 100000, ErrorMessage = "{0} debe estar entre {1} y {2}.")] public decimal PrecioHora { get; set; }
    /// <summary>Formato "HH:mm".</summary>
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    /// <summary>Nulo = aplica todos los días.</summary>
    public DayOfWeek? DiaSemana { get; set; }
    public bool Activa { get; set; } = true;
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int TipoEstacionId { get; set; }
}
