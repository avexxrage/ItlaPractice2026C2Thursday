using System.ComponentModel.DataAnnotations;
namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos que el cliente envía para crear o editar un registro de Cliente.</summary>
public class ClienteCreateDto
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(80, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Nombres { get; set; } = string.Empty;
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(80, ErrorMessage = "{0} admite como máximo {1} caracteres.")] public string Apellidos { get; set; } = string.Empty;
    [Required(ErrorMessage = "El campo {0} es obligatorio."), RegularExpression(@"^\d{3}-?\d{7}-?\d{1}$", ErrorMessage = "La cédula debe tener 11 dígitos (000-0000000-0).")]
    public string Cedula { get; set; } = string.Empty;
    [Phone(ErrorMessage = "El teléfono no es válido."), StringLength(20)] public string? Telefono { get; set; }
    [EmailAddress(ErrorMessage = "El correo no es válido."), StringLength(120)] public string? Email { get; set; }
    public DateTime FechaNacimiento { get; set; }
    public bool Activo { get; set; } = true;
    public int? MembresiaId { get; set; }
}
