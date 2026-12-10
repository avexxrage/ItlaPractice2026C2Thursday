using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

public class Cliente : BaseEntity
{
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Cedula { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public DateTime FechaNacimiento { get; set; }
    public bool Activo { get; set; } = true;

    public int? MembresiaId { get; set; }
    public Membresia? Membresia { get; set; }

    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();

    /// <summary>Edad cumplida en una fecha dada (para validar la clasificación de los juegos).</summary>
    public int EdadEn(DateTime fecha)
    {
        var edad = fecha.Year - FechaNacimiento.Year;
        if (FechaNacimiento.Date > fecha.Date.AddYears(-edad)) edad--;
        return edad;
    }
}
