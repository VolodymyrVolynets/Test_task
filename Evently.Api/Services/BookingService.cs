using Evently.Api.Data;
using Evently.Api.Data.Entities;
using Evently.Api.Models.Requests;
using Evently.Api.Models.Responses;
using Microsoft.EntityFrameworkCore;

namespace Evently.Api.Services;

public class BookingService(AppDbContext db)
{
    public async Task<BookingResponse> CreateBookingAsync(Guid userId, CreateBookingRequest request, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        //Create transactions to gurantee updating events database and booking database or nothing
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        //Instead of finding event and then removing avaliable seats, remove them in one sql request and return number of affected rows
        var affectedRows = await db.Events
            .Where(e =>
                e.Id == request.EventId &&
                !e.IsCancelled &&
                e.StartsAt > now &&
                e.AvailableSeats >= request.SeatsCount)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    e => e.AvailableSeats,
                    e => e.AvailableSeats - request.SeatsCount),
                ct);

        if (affectedRows == 0)
            throw new Exception("Event is unavailable, already started, cancelled, or does not have enough seats.");

        var eventData = await db.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EventId, ct)
            ?? throw new Exception($"Event {request.EventId} not found.");

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EventId = eventData.Id,
            SeatsCount = request.SeatsCount,
            TotalPrice = eventData.PricePerSeat * request.SeatsCount,
            Status = BookingStatus.Active,
            CreatedAt = now
        };

        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);
        //transaction gurantee compliton everything or nothing
        await tx.CommitAsync(ct);

        return await MapToResponseAsync(booking, ct);
    }
    public Task CancelBookingAsync(Guid bookingId, Guid requestingUserId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<List<BookingResponse>> GetUserBookingsAsync(Guid userId, CancellationToken ct = default)
    {
        var bookings = await db.Bookings
            .Include(b => b.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);

        return bookings.Select(b => new BookingResponse(
            b.Id,
            b.EventId,
            b.Event.Title,
            b.SeatsCount,
            b.TotalPrice,
            b.Status.ToString(),
            b.CreatedAt
        )).ToList();
    }

    public async Task<BookingSummaryResponse> GetEventSummaryAsync(Guid eventId)
    {
        var ev = db.Events.Find(eventId);
        if (ev is null)
            throw new Exception($"Event {eventId} not found.");

        var bookings = await db.Bookings
            .Where(b => b.EventId == eventId)
            .ToListAsync();

        var activeBookings = bookings.Where(b => b.Status == BookingStatus.Active).ToList();
        var cancelledBookings = bookings.Where(b => b.Status == BookingStatus.Cancelled).ToList();

        decimal totalRevenue = 0;
        foreach (var booking in activeBookings)
            totalRevenue += booking.TotalPrice;

        var now = DateTime.Now;

        await db.SaveChangesAsync();

        return new BookingSummaryResponse(
            ev.Id,
            ev.Title,
            activeBookings.Count,
            cancelledBookings.Count,
            totalRevenue,
            ev.StartsAt > now
        );
    }

    private async Task<BookingResponse> MapToResponseAsync(Booking booking, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync(new object[] { booking.EventId }, ct);
        return new BookingResponse(
            booking.Id,
            booking.EventId,
            ev!.Title,
            booking.SeatsCount,
            booking.TotalPrice,
            booking.Status.ToString(),
            booking.CreatedAt
        );
    }
}