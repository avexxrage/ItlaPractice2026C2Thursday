using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Área física del centro (sala principal, zona VIP, zona VR...).</summary>
public class Zona : BaseEntity
{
    public Zona() { }

    public Zona(string nombre, int capacidad)
    {
        Nombre = nombre;
        Capacidad = capacidad;
    }

    public override string ObtenerDescripcion() => $"{Nombre} · capacidad {Capacidad}";

    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Capacidad { get; set; }

    public ICollection<Estacion> Estaciones { get; set; } = new List<Estacion>();
}
