using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Interfaces;

/// <summary>Consultas del panel del propietario o Rent a Car: membresía, equipo, tablero y calendario de flota.</summary>
public interface IHostRepository
{
    Task<HostMembershipModel?> GetMembershipAsync(int userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamMemberModel>> GetTeamAsync(int providerId, CancellationToken cancellationToken = default);

    Task<TeamMemberModel> AddMemberAsync(int providerId, string email, CancellationToken cancellationToken = default);

    Task RemoveMemberAsync(int providerId, int userId, CancellationToken cancellationToken = default);

    Task<HostDashboardModel> GetDashboardAsync(int providerId, DateTime nowUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FleetCalendarRowModel>> GetFleetCalendarAsync(int providerId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
