using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Puesto de juego que el cliente reserva por tiempo.</summary>
public class Estacion : BaseEntity
{
    public Estacion() { }

    public Estacion(string codigo, string nombre, int tipoEstacionId, int zonaId)
    {
        Codigo = codigo;
        Nombre = nombre;
        TipoEstacionId = tipoEstacionId;
        ZonaId = zonaId;
    }

    public override string ObtenerDescripcion() => $"{Codigo} - {Nombre}";

    /// <summary>Una estación en mantenimiento o fuera de servicio no se puede reservar.</summary>
    public bool EstaOperativa() => Estado is EstadoEstacion.Disponible or EstadoEstacion.Ocupada;

    public void Ocupar() => Estado = EstadoEstacion.Ocupada;

    public void Liberar()
    {
        if (Estado == EstadoEstacion.Ocupada) Estado = EstadoEstacion.Disponible;
    }

    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Especificaciones { get; set; }
    public EstadoEstacion Estado { get; set; } = EstadoEstacion.Disponible;

    public int TipoEstacionId { get; set; }
    public TipoEstacion? TipoEstacion { get; set; }

    public int ZonaId { get; set; }
    public Zona? Zona { get; set; }

    public ICollection<EstacionJuego> Juegos { get; set; } = new List<EstacionJuego>();
    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
    public ICollection<Mantenimiento> Mantenimientos { get; set; } = new List<Mantenimiento>();
}
