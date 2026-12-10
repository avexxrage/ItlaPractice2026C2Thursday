using System.ComponentModel.DataAnnotations;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de EstacionJuego.</summary>
public class EstacionJuegoCreateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int EstacionId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Debes elegir {0}.")] public int JuegoId { get; set; }
    public DateTime FechaInstalacion { get; set; } = DateTime.Today;
}
