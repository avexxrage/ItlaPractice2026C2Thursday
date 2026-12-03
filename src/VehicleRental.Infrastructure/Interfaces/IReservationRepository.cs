using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Domain.Repository;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Interfaces;

public interface IReservationRepository : IBaseRepository<Reservation>
{
    Task<IReadOnlyList<ReservationModel>> GetModelsAsync(ReservationFilterModel filter, CancellationToken cancellationToken = default);

    Task<ReservationModel> GetModelByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ReservationModel> CreateAsync(ReservationCreateModel model, CancellationToken cancellationToken = default);

    /// <summary>Datos del vehículo y la reserva que usa el cálculo del depósito.</summary>
    Task<ReservationDepositInputModel> GetDepositInputAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Confirma la reserva y crea su depósito obligatorio con el importe ya calculado.</summary>
    Task<ReservationModel> ConfirmAsync(int id, decimal calculatedDepositAmount, CancellationToken cancellationToken = default);

    Task<ReservationModel> StartAsync(int id, CancellationToken cancellationToken = default);

    Task<ReservationModel> CompleteAsync(int id, CancellationToken cancellationToken = default);

    Task<ReservationModel> CancelAsync(int id, string reason, CancellationToken cancellationToken = default);

    Task<ReservationParticipantsModel> GetParticipantsAsync(int id, CancellationToken cancellationToken = default);

    Task<RenterHistoryModel> GetRenterHistoryAsync(int renterId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReservationSummaryModel>> GetForRenterAsync(int renterId, ReservationStatus? status, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReservationSummaryModel>> GetForProviderAsync(int providerId, ReservationStatus? status, CancellationToken cancellationToken = default);

    Task<ReservationDetailModel> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    Task<QuoteResultModel> QuoteAsync(int vehicleId, DateTime startDate, DateTime endDate, bool delivery, CancellationToken cancellationToken = default);

    Task<ReservationModel> CreateFromAppAsync(ReservationRequestModel request, RiskLevel riskLevel, CancellationToken cancellationToken = default);

    Task<ReservationModel> CancelAsync(int id, string reason, ReservationParty party, CancellationToken cancellationToken = default);

    /// <summary>Cancela las solicitudes que el propietario no respondió a tiempo y devuelve a quiénes avisar.</summary>
    Task<IReadOnlyList<ReservationParticipantsModel>> ExpirePendingAsync(DateTime nowUtc, TimeSpan responseWindow, CancellationToken cancellationToken = default);

    Task<HostEarningsModel> GetHostEarningsAsync(int providerId, CancellationToken cancellationToken = default);
}
