using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

public class Cliente : BaseEntity
{
    public Cliente() { }

    public Cliente(string nombres, string apellidos, string cedula, DateTime fechaNacimiento)
    {
        Nombres = nombres;
        Apellidos = apellidos;
        Cedula = cedula;
        FechaNacimiento = fechaNacimiento;
    }

    public override string ObtenerDescripcion() => $"{NombreCompleto()} ({Cedula})";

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

    /// <summary>Edad cumplida hoy (sobrecarga sin parámetros).</summary>
    public int EdadEn() => EdadEn(DateTime.Today);

    /// <summary>Edad cumplida en una fecha dada (sobrecarga con fecha).</summary>
    public int EdadEn(DateTime fecha)
    {
        var edad = fecha.Year - FechaNacimiento.Year;
        if (FechaNacimiento.Date > fecha.Date.AddYears(-edad)) edad--;
        return edad;
    }

    /// <summary>¿Puede jugar este juego hoy?</summary>
    public bool PuedeJugar(Juego juego) => PuedeJugar(juego, DateTime.Today);

    /// <summary>¿Puede jugar este juego en esa fecha? (según la edad mínima de su clasificación)</summary>
    public bool PuedeJugar(Juego juego, DateTime fecha) => EdadEn(fecha) >= juego.EdadMinima;

    public string NombreCompleto() => $"{Nombres} {Apellidos}";
}
