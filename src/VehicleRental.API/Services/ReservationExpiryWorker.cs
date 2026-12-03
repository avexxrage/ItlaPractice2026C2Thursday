using Microsoft.Extensions.Options;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.API.Services;

/// <summary>Cada 10 minutos vence las solicitudes que el anfitrión no respondió a tiempo.</summary>
public sealed class ReservationExpiryWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ReservationExpiryWorker> _logger;
    private readonly RentalSettings _settings;

    public ReservationExpiryWorker(IServiceScopeFactory scopes, IOptions<RentalSettings> settings, ILogger<ReservationExpiryWorker> logger)
    {
        _scopes = scopes;
        _settings = settings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var reservations = scope.ServiceProvider.GetRequiredService<IReservationRepository>();
                var notifications = scope.ServiceProvider.GetRequiredService<NotificationService>();
                var expired = await reservations.ExpirePendingAsync(DateTime.UtcNow, TimeSpan.FromHours(_settings.PendingResponseHours), stoppingToken);
                foreach (var reservation in expired)
                {
                    await notifications.NotifyAsync(reservation.RenterId, "Tu solicitud venció",
                        "El anfitrión no respondió a tiempo. Busca otro vehículo para tus fechas.", $"/viajes/{reservation.ReservationId}", true, stoppingToken);
                    await notifications.NotifyAsync(reservation.ProviderUserId, "Solicitud vencida",
                        "Una solicitud venció porque no se respondió a tiempo. Responder rápido mejora tu posición en la búsqueda.", $"/anfitrion/reservas/{reservation.ReservationId}", false, stoppingToken);
                }

                if (expired.Count > 0)
                {
                    _logger.LogInformation("Solicitudes vencidas: {Count}", expired.Count);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error al vencer solicitudes pendientes");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
