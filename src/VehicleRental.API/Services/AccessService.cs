using VehicleRental.API.Security;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Services;

public enum ReservationRole
{
    Renter,
    Host,
    Admin,
}

/// <summary>
/// Comprobaciones de propiedad: cada usuario solo ve y modifica sus propios recursos.
/// Si el recurso no le pertenece se responde 404 (no se revela que existe).
/// </summary>
public sealed class AccessService
{
    private readonly CurrentUser _currentUser;
    private readonly IHostRepository _hosts;
    private readonly IVehicleRepository _vehicles;
    private readonly IReservationRepository _reservations;
    private HostMembershipModel? _membership;
    private bool _membershipLoaded;

    public AccessService(CurrentUser currentUser, IHostRepository hosts, IVehicleRepository vehicles, IReservationRepository reservations)
    {
        _currentUser = currentUser;
        _hosts = hosts;
        _vehicles = vehicles;
        _reservations = reservations;
    }

    public async Task<HostMembershipModel?> GetMembershipAsync(CancellationToken ct)
    {
        if (!_membershipLoaded)
        {
            _membership = await _hosts.GetMembershipAsync(_currentUser.Id, ct);
            _membershipLoaded = true;
        }

        return _membership;
    }

    public async Task<HostMembershipModel> RequireHostAsync(CancellationToken ct)
        => await GetMembershipAsync(ct)
            ?? throw new ForbiddenException("Primero activa tu cuenta de anfitrión para publicar vehículos.");

    public async Task<HostMembershipModel> RequireHostOwnerAsync(CancellationToken ct)
    {
        var membership = await RequireHostAsync(ct);
        if (!membership.IsOwner)
        {
            throw new ForbiddenException("Solo el dueño de la cuenta puede hacer este cambio.");
        }

        return membership;
    }

    public async Task<HostMembershipModel> RequireVehicleAsync(int vehicleId, CancellationToken ct)
    {
        var membership = await RequireHostAsync(ct);
        var providerId = await _vehicles.GetProviderIdAsync(vehicleId, ct);
        if (providerId != membership.ProviderId)
        {
            throw new EntityNotFoundException(nameof(Vehicle), vehicleId);
        }

        return membership;
    }

    /// <summary>Devuelve el rol del usuario en la reserva o lanza 404 si no participa.</summary>
    public async Task<(ReservationParticipantsModel Participants, ReservationRole Role)> RequireReservationAsync(int reservationId, CancellationToken ct)
    {
        var participants = await _reservations.GetParticipantsAsync(reservationId, ct);
        if (participants.RenterId == _currentUser.Id)
        {
            return (participants, ReservationRole.Renter);
        }

        var membership = await GetMembershipAsync(ct);
        if (membership is not null && membership.ProviderId == participants.ProviderId)
        {
            return (participants, ReservationRole.Host);
        }

        if (_currentUser.IsAdmin)
        {
            return (participants, ReservationRole.Admin);
        }

        throw new EntityNotFoundException(nameof(Reservation), reservationId);
    }

    public async Task<ReservationParticipantsModel> RequireReservationAsHostAsync(int reservationId, CancellationToken ct)
    {
        var (participants, role) = await RequireReservationAsync(reservationId, ct);
        if (role != ReservationRole.Host)
        {
            throw new ForbiddenException("Solo el anfitrión puede realizar esta acción.");
        }

        return participants;
    }

    public async Task<ReservationParticipantsModel> RequireReservationAsRenterAsync(int reservationId, CancellationToken ct)
    {
        var (participants, role) = await RequireReservationAsync(reservationId, ct);
        if (role != ReservationRole.Renter)
        {
            throw new ForbiddenException("Solo el arrendatario puede realizar esta acción.");
        }

        return participants;
    }

    public static bool IsVerified(HostMembershipModel membership) => membership.VerificationStatus == VerificationStatus.Verified;
}
