using System.ComponentModel.DataAnnotations;

namespace VehicleRental.API.Contracts;

public sealed record ResolutionRequest
{
    [Required(ErrorMessage = "Escribe la resolución."), StringLength(2000, MinimumLength = 5)]
    public string Notes { get; init; } = string.Empty;
}

public sealed record RetainDepositRequest
{
    [Range(1, int.MaxValue)]
    public int DamageClaimId { get; init; }

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Amount { get; init; }

    [Required, StringLength(500)]
    public string Notes { get; init; } = string.Empty;
}
