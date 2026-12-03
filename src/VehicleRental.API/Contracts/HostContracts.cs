using System.ComponentModel.DataAnnotations;
using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.API.Contracts;

/// <summary>Inspección de entrega o devolución con fotos (multipart).</summary>
public sealed class InspectionForm
{
    public InspectionType Type { get; init; }

    [Range(0, 2_000_000, ErrorMessage = "El kilometraje no es válido.")]
    public int Mileage { get; init; }

    [Range(0, 100, ErrorMessage = "El combustible debe estar entre 0 y 100 %.")]
    public int FuelLevelPercentage { get; init; }

    [StringLength(1000)]
    public string? Observations { get; init; }

    public List<IFormFile> Photos { get; init; } = [];
}

public sealed class EvidenceForm
{
    [Required(ErrorMessage = "Selecciona al menos una foto.")]
    public List<IFormFile> Photos { get; init; } = [];

    [StringLength(250)]
    public string? Description { get; init; }
}

public sealed class VehicleDocumentForm
{
    public DocumentType DocumentType { get; init; }

    [StringLength(50)]
    public string? DocumentNumber { get; init; }

    public DateTime ExpirationDate { get; init; }

    [Required(ErrorMessage = "Sube el archivo del documento.")]
    public IFormFile? File { get; init; }
}

public sealed record DepositHoldRequest
{
    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "El monto no es válido.")]
    public decimal HeldAmount { get; init; }

    /// <summary>Cómo se recibió el depósito: efectivo, transferencia (número), voucher de tarjeta...</summary>
    [Required(ErrorMessage = "Indica la referencia del depósito."), StringLength(100)]
    public string Reference { get; init; } = string.Empty;
}

public sealed record DamageClaimRequest
{
    [Required(ErrorMessage = "Describe el daño."), StringLength(2000, MinimumLength = 10, ErrorMessage = "Describe el daño con al menos 10 caracteres.")]
    public string Description { get; init; } = string.Empty;

    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "El monto no es válido.")]
    public decimal ClaimedAmount { get; init; }
}

public sealed record AvailabilityBlockRequest
{
    public DateTime StartDate { get; init; }

    public DateTime EndDate { get; init; }

    [StringLength(250)]
    public string? Notes { get; init; }
}
