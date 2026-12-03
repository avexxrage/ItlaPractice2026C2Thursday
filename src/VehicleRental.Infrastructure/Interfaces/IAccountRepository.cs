using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;

namespace VehicleRental.Infrastructure.Interfaces;

/// <summary>Datos de cuentas: inicio de sesión, códigos por correo, sesiones y aceptación de términos.</summary>
public interface IAccountRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<User?> GetUserAsync(int userId, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<bool> IdentificationExistsAsync(string normalizedIdentification, CancellationToken cancellationToken = default);

    Task<bool> AnyAdministratorAsync(CancellationToken cancellationToken = default);

    Task AddUserAsync(User user, CancellationToken cancellationToken = default);

    Task AddTermsAcceptanceAsync(TermsAcceptance acceptance, CancellationToken cancellationToken = default);

    Task<TermsAcceptance?> GetLatestTermsAcceptanceAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Invalida los códigos anteriores del mismo tipo y guarda el nuevo.</summary>
    Task ReplaceUserTokenAsync(UserToken token, CancellationToken cancellationToken = default);

    Task<UserToken?> GetActiveUserTokenAsync(int userId, UserTokenPurpose purpose, DateTime now, CancellationToken cancellationToken = default);

    Task<int> CountRecentUserTokensAsync(int userId, UserTokenPurpose purpose, DateTime since, CancellationToken cancellationToken = default);

    Task AddRefreshTokenAsync(RefreshToken token, CancellationToken cancellationToken = default);

    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task RevokeAllRefreshTokensAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Reservas sin terminar donde el usuario es arrendatario o propietario.</summary>
    Task<int> CountOpenReservationsAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Retira de la búsqueda los vehículos del proveedor (al eliminar la cuenta).</summary>
    Task DeactivateProviderVehiclesAsync(int providerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> GetAdministratorIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Nombre y correo para avisos por correo (null si la cuenta no existe o fue eliminada).</summary>
    Task<(string FirstName, string Email)?> GetContactAsync(int userId, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
