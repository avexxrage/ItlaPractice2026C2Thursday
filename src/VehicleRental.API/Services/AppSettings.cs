namespace VehicleRental.API.Services;

/// <summary>Datos públicos de la app y del operador (se usan en correos y en los textos legales).</summary>
public sealed class AppSettings
{
    public const string SectionName = "App";

    public string Name { get; set; } = "CariKeys";

    /// <summary>Razón social del operador de la plataforma.</summary>
    public string OperatorName { get; set; } = "[Razón social del operador]";

    public string OperatorRnc { get; set; } = "[RNC]";

    public string ContactEmail { get; set; } = "[correo de contacto]";

    public string Address { get; set; } = "[dirección]";

    /// <summary>URL pública de la app web (enlaces de los correos).</summary>
    public string PublicUrl { get; set; } = "http://localhost:4200";
}

/// <summary>Reglas de negocio configurables.</summary>
public sealed class RentalSettings
{
    public const string SectionName = "Rental";

    public int MinimumRenterAge { get; set; } = 21;

    /// <summary>Horas que tiene el propietario para responder una solicitud.</summary>
    public int PendingResponseHours { get; set; } = 24;

    /// <summary>Días después de terminar el viaje para abrir una reclamación por daños.</summary>
    public int DamageClaimWindowDays { get; set; } = 3;

    public int MinimumInspectionPhotos { get; set; } = 4;
}
