using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Exceptions;
using VehicleRental.Infrastructure.Interfaces;
using VehicleRental.Infrastructure.Models;

namespace VehicleRental.Infrastructure.Repositories;

public sealed class ReviewRepository : IReviewRepository
{
    private readonly VehicleRentalContext _context;

    public ReviewRepository(VehicleRentalContext context) => _context = context;

    public Task<ReviewModel> CreateGuestReviewAsync(int reservationId, int renterId, int rating, string? comment, CancellationToken cancellationToken = default)
        => CreateAsync(reservationId, ReviewType.GuestToVehicle, r => Review.ByGuest(r, renterId, rating, comment, DateTime.UtcNow), cancellationToken);

    public Task<ReviewModel> CreateHostReviewAsync(int reservationId, int hostUserId, int rating, string? comment, CancellationToken cancellationToken = default)
        => CreateAsync(reservationId, ReviewType.HostToGuest, r => Review.ByHost(r, hostUserId, rating, comment, DateTime.UtcNow), cancellationToken);

    public async Task<GuestReputationModel> GetGuestReputationAsync(int userId, CancellationToken cancellationToken = default)
    {
        var ratings = await _context.Reviews.AsNoTracking()
            .Where(r => r.SubjectUserId == userId && r.Type == ReviewType.HostToGuest)
            .Select(r => r.Rating)
            .ToListAsync(cancellationToken);
        var trips = await _context.Reservations.CountAsync(r => r.RenterId == userId && r.Status == ReservationStatus.Completed, cancellationToken);
        return new GuestReputationModel(ratings.Count == 0 ? null : Math.Round(ratings.Average(), 1), ratings.Count, trips);
    }

    private async Task<ReviewModel> CreateAsync(int reservationId, ReviewType type, Func<Reservation, Review> factory, CancellationToken cancellationToken)
    {
        var reservation = await _context.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Reservation), reservationId);

        if (await _context.Reviews.AnyAsync(r => r.ReservationId == reservationId && r.Type == type, cancellationToken))
        {
            throw new DomainException("Ya calificaste este viaje.");
        }

        var review = factory(reservation);
        await _context.Reviews.AddAsync(review, cancellationToken);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new PersistenceException("No se pudo guardar la calificación.", ex);
        }

        return new ReviewModel(review.Id, review.ReservationId, review.VehicleId, string.Empty, review.Rating, review.Comment, review.CreatedAt);
    }
}
