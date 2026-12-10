namespace GestorVideojuegos.Application.DTOs;

/// <summary>Resumen del día para la pantalla principal.</summary>
public class DashboardDto
{
    public int EstacionesTotales { get; set; }
    public int EstacionesDisponibles { get; set; }
    public int EstacionesOcupadas { get; set; }
    public int EstacionesMantenimiento { get; set; }
    public int ReservasHoy { get; set; }
    public int ReservasEnCurso { get; set; }
    public int ClientesActivos { get; set; }
    public decimal IngresosHoy { get; set; }
    public decimal IngresosMes { get; set; }
    public List<ReservaDto> ProximasReservas { get; set; } = new();
    public List<ConteoDto> JuegosPopulares { get; set; } = new();
    public List<ConteoDto> UsoPorTipo { get; set; } = new();
}

public class ConteoDto
{
    public string Nombre { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}
