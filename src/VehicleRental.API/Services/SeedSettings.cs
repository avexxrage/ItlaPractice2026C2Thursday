namespace VehicleRental.API.Services;

/// <summary>
/// Datos iniciales. En producción el administrador se define con variables de entorno
/// (Seed__AdminEmail y Seed__AdminPassword); los datos de demostración solo se cargan si DemoData es true.
/// </summary>
public sealed class SeedSettings
{
    public const string SectionName = "Seed";

    public string AdminEmail { get; set; } = string.Empty;

    public string AdminPassword { get; set; } = string.Empty;

    public bool DemoData { get; set; }

    public string DemoPassword { get; set; } = string.Empty;
}
