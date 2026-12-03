using Microsoft.Extensions.Options;
using VehicleRental.API.Contracts;
using VehicleRental.API.Security;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.API.Services;

/// <summary>
/// Flujo completo de un viaje: cotización, solicitud o reserva inmediata, aceptación, depósito,
/// inspecciones con fotos, inicio, devolución, reclamaciones, liberación del depósito y reseñas.
/// </summary>
public sealed class ReservationService
{
    private readonly IReservationRepository _reservations;
    private readonly ISecurityDepositRepository _deposits;
    private readonly IVehicleInspectionRepository _inspections;
    private readonly IDamageClaimRepository _claims;
    private readonly IReviewRepository _reviews;
    private readonly ICommunicationRepository _communication;
    private readonly IAccountRepository _accounts;
    private readonly SecurityDepositCalculator _depositCalculator;
    private readonly AccessService _access;
    private readonly CurrentUser _currentUser;
    private readonly UploadService _uploads;
    private readonly NotificationService _notifications;
    private readonly RentalSettings _rental;

    public ReservationService(
        IReservationRepository reservations,
        ISecurityDepositRepository deposits,
        IVehicleInspectionRepository inspections,
        IDamageClaimRepository claims,
        IReviewRepository reviews,
        ICommunicationRepository communication,
        IAccountRepository accounts,
        SecurityDepositCalculator depositCalculator,
        AccessService access,
        CurrentUser currentUser,
        UploadService uploads,
        NotificationService notifications,
        IOptions<RentalSettings> rental)
    {
        _reservations = reservations;
        _deposits = deposits;
        _inspections = inspections;
        _claims = claims;
        _reviews = reviews;
        _communication = communication;
        _accounts = accounts;
        _depositCalculator = depositCalculator;
        _access = access;
        _currentUser = currentUser;
        _uploads = uploads;
        _notifications = notifications;
        _rental = rental.Value;
    }

    // ---------- Arrendatario ----------

    public async Task<QuoteResponse> QuoteAsync(int vehicleId, DateTime start, DateTime end, bool delivery, CancellationToken ct)
    {
        var result = await _reservations.QuoteAsync(vehicleId, ToUtc(start), ToUtc(end), delivery, ct);
        var risk = _currentUser.IdOrNull is { } userId ? await RiskForAsync(userId, ct) : RiskLevel.Medium;
        var deposit = _depositCalculator.Calculate(result.EstimatedCommercialValue, result.Category, result.Quote.Days, risk);
        var startUtc = ToUtc(start);
        var now = DateTime.UtcNow;
        var freeUntil = startUtc.AddHours(-Reservation.FreeCancellationHours);
        if (freeUntil < now)
        {
            freeUntil = now.AddHours(Reservation.LastMinuteGraceHours);
        }

        return new QuoteResponse(result.Quote, deposit, result.Available, result.UnavailableReason, result.InstantBook, freeUntil);
    }

    public async Task<ReservationView> CreateAsync(CreateReservationRequest request, CancellationToken ct)
    {
        var userId = _currentUser.Id;
        var user = await _accounts.GetUserAsync(userId, ct) ?? throw new UnauthorizedAccessException("Tu sesión ya no es válida.");
        if (user.DateOfBirth is { } dob && User.AgeOn(dob, DateOnly.FromDateTime(DateTime.UtcNow)) < _rental.MinimumRenterAge)
        {
            throw new DomainException($"Para alquilar debes tener al menos {_rental.MinimumRenterAge} años.");
        }

        if (request.Delivery && string.IsNullOrWhiteSpace(request.DeliveryAddress))
        {
            throw new FieldValidationException("deliveryAddress", "Indica dónde quieres recibir el vehículo.");
        }

        var risk = await RiskForAsync(userId, ct);
        var created = await _reservations.CreateFromAppAsync(
            new ReservationRequestModel(request.VehicleId, userId, ToUtc(request.StartDate), ToUtc(request.EndDate), request.Delivery, request.DeliveryAddress),
            risk,
            ct);

        var participants = await _reservations.GetParticipantsAsync(created.Id, ct);
        var link = $"/anfitrion/reservas/{created.Id}";
        var detail = await _reservations.GetDetailAsync(created.Id, ct);
        if (detail.InstantBooked)
        {
            await ConfirmInternalAsync(created.Id, ct);
            await NotifyHostTeamAsync(participants, "Nueva reserva confirmada",
                $"{user.FirstName} reservó tu {detail.VehicleTitle} del {LocalTime.Short(detail.StartDate)} al {LocalTime.Short(detail.EndDate)}.", link, ct);
            await _notifications.NotifyAsync(userId, "¡Reserva confirmada!",
                $"Tu reserva del {detail.VehicleTitle} está confirmada. Coordina la entrega por el chat.", $"/viajes/{created.Id}", true, ct);
        }
        else
        {
            await NotifyHostTeamAsync(participants, "Nueva solicitud de reserva",
                $"{user.FirstName} quiere alquilar tu {detail.VehicleTitle} del {LocalTime.Short(detail.StartDate)} al {LocalTime.Short(detail.EndDate)}. Tienes {_rental.PendingResponseHours} h para responder.", link, ct);
        }

        return await GetViewAsync(created.Id, ct);
    }

    public async Task<ReservationView> CancelAsRenterAsync(int id, string reason, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsRenterAsync(id, ct);
        await _reservations.CancelAsync(id, reason, ReservationParty.Renter, ct);
        await NotifyHostTeamAsync(participants, "Reserva cancelada por el cliente", $"Motivo: {reason}", $"/anfitrion/reservas/{id}", ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReviewModel> ReviewAsGuestAsync(int id, ReviewRequest request, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsRenterAsync(id, ct);
        var review = await _reviews.CreateGuestReviewAsync(id, _currentUser.Id, request.Rating, request.Comment, ct);
        await NotifyHostTeamAsync(participants, "Recibiste una reseña", $"Te calificaron con {request.Rating} estrella(s).", $"/anfitrion/reservas/{id}", ct);
        return review;
    }

    // ---------- Anfitrión ----------

    public async Task<ReservationView> AcceptAsync(int id, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        await ConfirmInternalAsync(id, ct);
        await _notifications.NotifyAsync(participants.RenterId, "¡Tu solicitud fue aceptada!",
            "El anfitrión confirmó tu reserva. Coordina la entrega por el chat.", $"/viajes/{id}", true, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> DeclineAsync(int id, string reason, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        var detail = await _reservations.GetDetailAsync(id, ct);
        if (detail.Status != ReservationStatus.Pending)
        {
            throw new DomainException("Solo se pueden rechazar solicitudes pendientes. Para una reserva confirmada usa Cancelar.");
        }

        await _reservations.CancelAsync(id, reason, ReservationParty.Provider, ct);
        await _notifications.NotifyAsync(participants.RenterId, "Solicitud no aceptada",
            $"El anfitrión no pudo aceptar tu solicitud del {detail.VehicleTitle}. Busca otra opción para tus fechas.", $"/viajes/{id}", true, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> CancelAsHostAsync(int id, string reason, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        await _reservations.CancelAsync(id, reason, ReservationParty.Provider, ct);
        await _notifications.NotifyAsync(participants.RenterId, "El anfitrión canceló tu reserva",
            $"Motivo: {reason}. Lo sentimos; busca otra opción para tus fechas.", $"/viajes/{id}", true, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> RegisterDepositAsync(int id, DepositHoldRequest request, CancellationToken ct)
    {
        await _access.RequireReservationAsHostAsync(id, ct);
        var deposit = await _deposits.GetByReservationAsync(id, ct);
        await _deposits.RegisterHoldAsync(deposit.Id, new SecurityDepositHoldModel { HeldAmount = request.HeldAmount, PaymentProviderReference = request.Reference }, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> RegisterInspectionAsync(int id, InspectionForm form, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        if (form.Photos.Count < _rental.MinimumInspectionPhotos)
        {
            throw new FieldValidationException("photos", $"Sube al menos {_rental.MinimumInspectionPhotos} fotos: frente, atrás, laterales, tablero (kilometraje y combustible).");
        }

        if (form.Photos.Count > 20)
        {
            throw new FieldValidationException("photos", "Puedes subir hasta 20 fotos por inspección.");
        }

        var saved = new List<string>();
        try
        {
            foreach (var photo in form.Photos)
            {
                saved.Add(await _uploads.SaveImageAsync(photo, "inspections", "photos", ct));
            }

            await _inspections.CreateWithEvidencesAsync(
                new VehicleInspectionCreateModel
                {
                    ReservationId = id,
                    Type = form.Type,
                    Mileage = form.Mileage,
                    FuelLevelPercentage = form.FuelLevelPercentage,
                    Observations = form.Observations,
                },
                saved,
                ct);
        }
        catch
        {
            foreach (var key in saved)
            {
                await _uploads.DeleteQuietlyAsync(key, ct);
            }

            throw;
        }

        var label = form.Type == InspectionType.Delivery ? "entrega" : "devolución";
        await _notifications.NotifyAsync(participants.RenterId, $"Inspección de {label} registrada",
            $"El anfitrión registró el estado del vehículo ({form.Mileage:N0} km, {form.FuelLevelPercentage} % de combustible). Revisa las fotos y agrega las tuyas si ves algo distinto.",
            $"/viajes/{id}", false, ct);
        return await GetViewAsync(id, ct);
    }

    /// <summary>Fotos adicionales de cualquiera de las dos partes en una inspección (protección mutua).</summary>
    public async Task<ReservationView> AddEvidenceAsync(int id, int inspectionId, EvidenceForm form, CancellationToken ct)
    {
        var (participants, role) = await _access.RequireReservationAsync(id, ct);
        if (role == ReservationRole.Admin)
        {
            throw new ForbiddenException("Las evidencias las suben el arrendatario o el anfitrión.");
        }

        var inspection = await _inspections.GetModelByIdAsync(inspectionId, ct);
        if (inspection.ReservationId != id)
        {
            throw new FieldValidationException("inspectionId", "La inspección no pertenece a esta reserva.");
        }

        if (form.Photos.Count is 0 or > 10)
        {
            throw new FieldValidationException("photos", "Sube entre 1 y 10 fotos.");
        }

        var author = role == ReservationRole.Renter ? "Arrendatario" : "Anfitrión";
        foreach (var photo in form.Photos)
        {
            var key = await _uploads.SaveImageAsync(photo, "inspections", "photos", ct);
            await _inspections.AddEvidenceAsync(inspectionId, new InspectionEvidenceCreateModel
            {
                FileReference = key,
                EvidenceType = EvidenceType.Photo,
                Description = string.IsNullOrWhiteSpace(form.Description) ? $"Foto del {author.ToLowerInvariant()}" : $"{author}: {form.Description.Trim()}",
            }, ct);
        }

        var counterpart = role == ReservationRole.Renter ? participants.ProviderUserId : participants.RenterId;
        await _notifications.NotifyAsync(counterpart, "Nuevas fotos en la inspección", $"El {author.ToLowerInvariant()} agregó {form.Photos.Count} foto(s).", LinkFor(role == ReservationRole.Renter ? ReservationRole.Host : ReservationRole.Renter, id), false, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> StartAsync(int id, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        await _reservations.StartAsync(id, ct);
        await _notifications.NotifyAsync(participants.RenterId, "¡Buen viaje!", "Tu viaje comenzó. Conduce con cuidado y devuelve el vehículo en las mismas condiciones.", $"/viajes/{id}", false, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> CompleteAsync(int id, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        await _reservations.CompleteAsync(id, ct);
        await _notifications.NotifyAsync(participants.RenterId, "Viaje terminado", "Gracias por viajar con nosotros. Califica tu experiencia.", $"/viajes/{id}", true, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> OpenClaimAsync(int id, DamageClaimRequest request, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        var detail = await _reservations.GetDetailAsync(id, ct);
        if (detail.Status == ReservationStatus.Completed && detail.CompletedAt is { } completed
            && DateTime.UtcNow > completed.AddDays(_rental.DamageClaimWindowDays))
        {
            throw new DomainException($"Las reclamaciones se abren dentro de los {_rental.DamageClaimWindowDays} días siguientes a la devolución.");
        }

        var returnInspection = detail.Inspections.FirstOrDefault(i => i.Type == InspectionType.Return);
        await _claims.CreateAsync(new DamageClaimCreateModel
        {
            ReservationId = id,
            Description = request.Description,
            ClaimedAmount = request.ClaimedAmount,
            VehicleInspectionId = returnInspection?.Id,
        }, ct);

        await _notifications.NotifyAsync(participants.RenterId, "Se abrió una reclamación por daños",
            "El anfitrión reportó daños. Nuestro equipo revisará las fotos de entrega y devolución antes de decidir. Puedes responder por el chat y agregar tus fotos.",
            $"/viajes/{id}", true, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReservationView> ReleaseDepositAsync(int id, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        var deposit = await _deposits.GetByReservationAsync(id, ct);
        await _deposits.ReleaseAsync(deposit.Id, ct);
        await _notifications.NotifyAsync(participants.RenterId, "Depósito liberado", "El anfitrión liberó tu depósito de garantía.", $"/viajes/{id}", true, ct);
        return await GetViewAsync(id, ct);
    }

    public async Task<ReviewModel> ReviewAsHostAsync(int id, ReviewRequest request, CancellationToken ct)
    {
        var participants = await _access.RequireReservationAsHostAsync(id, ct);
        var review = await _reviews.CreateHostReviewAsync(id, _currentUser.Id, request.Rating, request.Comment, ct);
        await _notifications.NotifyAsync(participants.RenterId, "El anfitrión te calificó", $"Recibiste {request.Rating} estrella(s).", $"/viajes/{id}", false, ct);
        return review;
    }

    // ---------- Chat ----------

    public async Task<IReadOnlyList<MessageModel>> GetMessagesAsync(int id, int? afterId, CancellationToken ct)
    {
        var (_, role) = await _access.RequireReservationAsync(id, ct);
        var messages = await _communication.GetMessagesAsync(id, afterId, ct);
        if (role != ReservationRole.Admin && messages.Any(m => m.SenderId != _currentUser.Id && m.ReadAt is null))
        {
            await _communication.MarkMessagesReadAsync(id, _currentUser.Id, ct);
        }

        return messages;
    }

    public async Task<MessageModel> SendMessageAsync(int id, string body, CancellationToken ct)
    {
        var (participants, role) = await _access.RequireReservationAsync(id, ct);
        if (role == ReservationRole.Admin)
        {
            throw new ForbiddenException("El chat es entre el arrendatario y el anfitrión.");
        }

        var message = await _communication.AddMessageAsync(id, _currentUser.Id, body, ct);
        var preview = body.Length > 120 ? body[..120] + "…" : body;
        if (role == ReservationRole.Renter)
        {
            await NotifyHostTeamAsync(participants, $"Mensaje de {message.SenderName}", preview, $"/anfitrion/reservas/{id}", ct, email: false);
        }
        else
        {
            await _notifications.NotifyAsync(participants.RenterId, $"Mensaje de {message.SenderName}", preview, $"/viajes/{id}", false, ct);
        }

        return message;
    }

    // ---------- Vista ----------

    public async Task<ReservationView> GetViewAsync(int id, CancellationToken ct)
    {
        var (_, role) = await _access.RequireReservationAsync(id, ct);
        var d = await _reservations.GetDetailAsync(id, ct);
        var shared = d.Status is ReservationStatus.Confirmed or ReservationStatus.Active or ReservationStatus.Completed;
        var full = role == ReservationRole.Admin || shared;

        // Antes de confirmar solo se comparte el nombre; teléfono, correo y dirección exacta se muestran después.
        var renter = full ? d.Renter : d.Renter with { PhoneNumber = null, Email = null };
        var host = full ? d.Provider : d.Provider with { PhoneNumber = null, Email = null };
        if (role == ReservationRole.Renter)
        {
            renter = d.Renter;
        }

        var reputation = role is ReservationRole.Host or ReservationRole.Admin
            ? await _reviews.GetGuestReputationAsync(d.RenterId, ct)
            : null;

        return new ReservationView(
            d.Id,
            role.ToString().ToLowerInvariant(),
            d.Status,
            d.StartDate,
            d.EndDate,
            d.RentalDays,
            d.DailyRate,
            d.Price,
            d.CancellationReason,
            d.CancelledBy,
            d.CancelledAt,
            d.LateCancellation,
            d.FreeCancellationNow,
            d.InstantBooked,
            d.CreatedAt,
            d.ConfirmedAt,
            d.StartedAt,
            d.CompletedAt,
            d.VehicleId,
            d.VehicleTitle,
            full || role == ReservationRole.Host ? d.LicensePlate : null,
            d.CoverPhoto,
            d.Province,
            d.City,
            full || role == ReservationRole.Host ? d.PickupAddress : null,
            d.DeliveryRequested,
            d.DeliveryAddress,
            renter,
            reputation,
            host,
            d.Deposit,
            d.Inspections,
            d.DamageClaims,
            d.GuestReview,
            d.HostReview,
            ActionsFor(role, d));
    }

    private static IReadOnlyList<string> ActionsFor(ReservationRole role, ReservationDetailModel d)
    {
        var actions = new List<string>();
        var hasDelivery = d.Inspections.Any(i => i.Type == InspectionType.Delivery);
        var hasReturn = d.Inspections.Any(i => i.Type == InspectionType.Return);
        var reviewOpen = d.Status == ReservationStatus.Completed
            && DateTime.UtcNow <= (d.CompletedAt ?? d.EndDate).AddDays(Review.ReviewWindowDays);
        var chatOpen = d.Status is ReservationStatus.Pending or ReservationStatus.Confirmed or ReservationStatus.Active
            || (d.Status == ReservationStatus.Completed && DateTime.UtcNow <= (d.CompletedAt ?? d.EndDate).AddDays(Review.ReviewWindowDays));

        if (role == ReservationRole.Renter)
        {
            if (d.Status is ReservationStatus.Pending or ReservationStatus.Confirmed)
            {
                actions.Add("cancel");
            }

            if (d.Inspections.Count > 0 && d.Status is ReservationStatus.Confirmed or ReservationStatus.Active or ReservationStatus.Completed)
            {
                actions.Add("addEvidence");
            }

            if (reviewOpen && d.GuestReview is null)
            {
                actions.Add("review");
            }
        }
        else if (role == ReservationRole.Host)
        {
            switch (d.Status)
            {
                case ReservationStatus.Pending:
                    actions.AddRange(["accept", "decline"]);
                    break;
                case ReservationStatus.Confirmed:
                    actions.Add("cancel");
                    if (d.Deposit?.Status == SecurityDepositStatus.Pending)
                    {
                        actions.Add("registerDeposit");
                    }

                    if (!hasDelivery)
                    {
                        actions.Add("deliveryInspection");
                    }

                    if (hasDelivery && d.Deposit?.Status == SecurityDepositStatus.Held)
                    {
                        actions.Add("start");
                    }

                    break;
                case ReservationStatus.Active:
                    actions.Add(hasReturn ? "complete" : "returnInspection");
                    actions.Add("claim");
                    break;
                case ReservationStatus.Completed:
                    var openClaims = d.DamageClaims.Any(c => c.Status is DamageClaimStatus.Submitted or DamageClaimStatus.UnderReview or DamageClaimStatus.Accepted);
                    if (d.Deposit?.Status == SecurityDepositStatus.Held && !openClaims)
                    {
                        actions.Add("releaseDeposit");
                    }

                    actions.Add("claim");
                    if (reviewOpen && d.HostReview is null)
                    {
                        actions.Add("review");
                    }

                    break;
            }

            if (d.Inspections.Count > 0 && d.Status is ReservationStatus.Confirmed or ReservationStatus.Active or ReservationStatus.Completed)
            {
                actions.Add("addEvidence");
            }
        }

        if (role != ReservationRole.Admin && chatOpen)
        {
            actions.Add("message");
        }

        return actions;
    }

    // ---------- Apoyo ----------

    private async Task ConfirmInternalAsync(int id, CancellationToken ct)
    {
        var input = await _reservations.GetDepositInputAsync(id, ct);
        var amount = _depositCalculator.Calculate(input.EstimatedCommercialValue, input.Category, input.RentalDays, input.RiskLevel);
        await _reservations.ConfirmAsync(id, amount, ct);
    }

    /// <summary>
    /// Nivel de riesgo según el historial: bajo con 3 o más viajes sin reclamaciones aceptadas,
    /// alto si tuvo reclamaciones aceptadas o cancelaciones tardías frecuentes.
    /// </summary>
    private async Task<RiskLevel> RiskForAsync(int renterId, CancellationToken ct)
    {
        var history = await _reservations.GetRenterHistoryAsync(renterId, ct);
        if (history.AcceptedClaims > 0 || history.CancelledReservations >= 3 && history.CompletedReservations == 0)
        {
            return RiskLevel.High;
        }

        return history.CompletedReservations >= 3 ? RiskLevel.Low : RiskLevel.Medium;
    }

    private async Task NotifyHostTeamAsync(ReservationParticipantsModel participants, string title, string body, string link, CancellationToken ct, bool email = true)
        => await _notifications.NotifyAsync(participants.ProviderUserId, title, body, link, email, ct);

    private static string LinkFor(ReservationRole role, int id) => role == ReservationRole.Host ? $"/anfitrion/reservas/{id}" : $"/viajes/{id}";

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
