using GestorVideojuegos.Domain.Common;

namespace GestorVideojuegos.Domain.Entities;

/// <summary>Periodo en que una estación no se puede reservar (reparación, limpieza, actualización).</summary>
public class Mantenimiento : BaseEntity
{
    public Mantenimiento() { }

    public Mantenimiento(int estacionId, DateTime fechaInicio, DateTime fechaFin, string motivo)
    {
        EstacionId = estacionId;
        FechaInicio = fechaInicio;
        FechaFin = fechaFin;
        Motivo = motivo;
    }

    public override string ObtenerDescripcion() => $"{Motivo} ({FechaInicio:dd/MM HH:mm} - {FechaFin:dd/MM HH:mm})";

    /// <summary>¿El mantenimiento sigue abierto en ese momento?</summary>
    public bool EstaActivoEn(DateTime momento) => !Completado && FechaInicio <= momento && momento < FechaFin;

    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public bool Completado { get; set; }

    public int EstacionId { get; set; }
    public Estacion? Estacion { get; set; }
}
