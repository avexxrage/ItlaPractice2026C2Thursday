namespace GestorVideojuegos.Application.DTOs;

/// <summary>Datos de Cliente que la API devuelve.</summary>
public class ClienteDto
{
    public int Id { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Cedula { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public DateTime FechaNacimiento { get; set; }
    public bool Activo { get; set; } = true;
    public int? MembresiaId { get; set; }
    public string? MembresiaNombre { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public string NombreCompleto => $"{Nombres} {Apellidos}";
    public DateTime FechaCreacion { get; set; }
}
