using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class CommunicationRepository : ICommunicationRepository
{
    private readonly VehicleRentalContext _context;

    public CommunicationRepository(VehicleRentalContext context) => _context = context;

    public async Task<IReadOnlyList<MessageModel>> GetMessagesAsync(int reservationId, int? afterId, CancellationToken cancellationToken = default)
    {
        var query = _context.ReservationMessages.AsNoTracking().Where(m => m.ReservationId == reservationId);
        if (afterId is not null)
        {
            query = query.Where(m => m.Id > afterId);
        }

        return await query
            .OrderBy(m => m.Id)
            .Take(500)
            .Select(m => new MessageModel(m.Id, m.ReservationId, m.SenderId, m.Sender!.FirstName, m.Body, m.SentAt, m.ReadAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<MessageModel> AddMessageAsync(int reservationId, int senderId, string body, CancellationToken cancellationToken = default)
    {
        var message = new ReservationMessage(reservationId, senderId, body);
        await _context.ReservationMessages.AddAsync(message, cancellationToken);
        await SaveAsync(cancellationToken);
        var sender = await _context.Users.AsNoTracking().Where(u => u.Id == senderId).Select(u => u.FirstName).FirstAsync(cancellationToken);
        return new MessageModel(message.Id, reservationId, senderId, sender, message.Body, message.SentAt, null);
    }

    public async Task MarkMessagesReadAsync(int reservationId, int readerId, CancellationToken cancellationToken = default)
    {
        var unread = await _context.ReservationMessages
            .Where(m => m.ReservationId == reservationId && m.SenderId != readerId && m.ReadAt == null)
            .ToListAsync(cancellationToken);
        foreach (var message in unread)
        {
            message.MarkRead();
        }

        if (unread.Count > 0)
        {
            await SaveAsync(cancellationToken);
        }
    }

    public async Task NotifyAsync(int userId, string title, string body, string? link, CancellationToken cancellationToken = default)
    {
        await _context.Notifications.AddAsync(new Notification(userId, title, body, link), cancellationToken);
        await SaveAsync(cancellationToken);
    }

    public async Task<PagedResult<NotificationModel>> GetNotificationsAsync(int userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var query = _context.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(n => n.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationModel(n.Id, n.Title, n.Body, n.Link, n.CreatedAt, n.ReadAt))
            .ToListAsync(cancellationToken);
        return new PagedResult<NotificationModel>(items, total, page, pageSize);
    }

    public async Task MarkNotificationsReadAsync(int userId, int? notificationId, CancellationToken cancellationToken = default)
    {
        var query = _context.Notifications.Where(n => n.UserId == userId && n.ReadAt == null);
        if (notificationId is not null)
        {
            query = query.Where(n => n.Id == notificationId);
        }

        var unread = await query.ToListAsync(cancellationToken);
        foreach (var notification in unread)
        {
            notification.MarkRead();
        }

        if (unread.Count > 0)
        {
            await SaveAsync(cancellationToken);
        }
    }

    public async Task<InboxSummaryModel> GetInboxSummaryAsync(int userId, CancellationToken cancellationToken = default)
    {
        var notifications = await _context.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, cancellationToken);
        var messages = await _context.ReservationMessages.CountAsync(
            m => m.SenderId != userId
                && m.ReadAt == null
                && (m.Reservation!.RenterId == userId || m.Reservation.Provider!.UserId == userId),
            cancellationToken);
        return new InboxSummaryModel(notifications, messages);
    }

    public async Task<bool> ToggleFavoriteAsync(int userId, int vehicleId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.VehicleId == vehicleId, cancellationToken);
        if (existing is not null)
        {
            _context.Favorites.Remove(existing);
            await SaveAsync(cancellationToken);
            return false;
        }

        if (!await _context.Vehicles.AnyAsync(v => v.Id == vehicleId, cancellationToken))
        {
            throw new EntityNotFoundException(nameof(Vehicle), vehicleId);
        }

        await _context.Favorites.AddAsync(new Favorite(userId, vehicleId), cancellationToken);
        await SaveAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<int>> GetFavoriteIdsAsync(int userId, CancellationToken cancellationToken = default)
        => await _context.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.Id)
            .Select(f => f.VehicleId)
            .ToListAsync(cancellationToken);

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new PersistenceException("No se pudieron guardar los cambios.", ex);
        }
    }
}
