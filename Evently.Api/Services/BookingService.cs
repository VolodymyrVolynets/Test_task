using Evently.Api.Data;
using Evently.Api.Data.Entities;
using Evently.Api.Models.Requests;
using Evently.Api.Models.Responses;
using Microsoft.EntityFrameworkCore;

namespace Evently.Api.Services;

public class BookingService(AppDbContext db)
{
    public async Task<BookingResponse> CreateBookingAsync(
        Guid userId,
        CreateBookingRequest request,
        CancellationToken ct = default)
    {
        var @event = await db.Events.FindAsync(new object[] { request.EventId }, ct)
                     ?? throw new Exception($"Event {request.EventId} not found.");

        if (@event.IsCancelled)
            throw new Exception("Event is cancelled.");

        if (@event.StartsAt <= DateTimeOffset.UtcNow)
            throw new Exception("Event has already started.");

        if (@event.AvailableSeats < request.SeatsCount)
            throw new Exception("Not enough seats available.");

        @event.AvailableSeats -= request.SeatsCount;

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EventId = @event.Id,
            SeatsCount = request.SeatsCount,
            TotalPrice = @event.PricePerSeat * request.SeatsCount,
            Status = BookingStatus.Active,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);

        return await MapToResponseAsync(booking, ct);
    }

    public async Task CancelBookingAsync(Guid bookingId, Guid requestingUserId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct);

        if (booking is null)
            throw new Exception($"Booking with id '{bookingId}' was not found.");

        if (booking.UserId != requestingUserId)
            throw new Exception("Only the booking owner can cancel this booking.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new Exception("Booking has already been cancelled.");

        var eventEntity = await db.Events
            .FirstOrDefaultAsync(e => e.Id == booking.EventId, ct);

        if (eventEntity is null)
            throw new Exception($"Event with id '{booking.EventId}' was not found.");

        if (eventEntity.StartsAt <= DateTimeOffset.UtcNow.AddHours(2))
            throw new Exception("Cancellation is not allowed less than 2 hours before the event starts.");

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTimeOffset.UtcNow;

        eventEntity.AvailableSeats += booking.SeatsCount;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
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