namespace VehicleRental.Domain.Core.Enums;

/// <summary>
/// Rol de la cuenta. Un cliente puede alquilar y, si registra un proveedor, también publicar vehículos.
/// </summary>
public enum UserRole
{
    Customer = 1,
    Admin = 2,
}
