using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Infrastructure.Models;

/// <summary>Flota que administra un usuario (como dueño o como miembro del equipo).</summary>
public sealed record HostMembershipModel(
    int ProviderId,
    bool IsOwner,
    ProviderType Type,
    VerificationStatus VerificationStatus,
    string? CompanyName,
    int? OwnerUserId);

public sealed record TeamMemberModel(int UserId, string FullName, string Email, bool IsOwner, DateTime AddedAt);

public sealed record HostAgendaItemModel(int ReservationId, string VehicleTitle, string RenterName, DateTime Time, string Kind, ReservationStatus Status);

public sealed record HostDashboardModel(
    int TotalVehicles,
    int PublishedVehicles,
    int DraftVehicles,
    int PendingRequests,
    int UpcomingTrips,
    int ActiveTrips,
    double OccupancyNext30Days,
    double? AverageRating,
    int ReviewCount,
    HostEarningsModel Earnings,
    IReadOnlyList<HostAgendaItemModel> Agenda);

/// <summary>Ocupación de la flota en un rango (para el calendario de flota).</summary>
public sealed record FleetCalendarRowModel(
    int VehicleId,
    string VehicleTitle,
    string LicensePlate,
    VehicleStatus Status,
    IReadOnlyList<FleetCalendarEntryModel> Entries);

public sealed record FleetCalendarEntryModel(DateTime StartDate, DateTime EndDate, string Kind, int? ReservationId, int? AvailabilityId, string? Label);
