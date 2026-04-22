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
        //ussing transaction to gurantee completion
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        //find a booking
        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct) 
            ?? throw new Exception($"Booking with id '{bookingId}' was not found.");

        //check if user is owner
        if (booking.UserId != requestingUserId)
            throw new Exception("Only the booking owner can cancel this booking.");

        //check if not cancelled
        if (booking.Status == BookingStatus.Cancelled)
            throw new Exception("Booking has already been cancelled.");

        //find event
        var eventEntity = await db.Events
            .FirstOrDefaultAsync(e => e.Id == booking.EventId, ct)
                ?? throw new Exception($"Event with id '{booking.EventId}' was not found.");

        //Check if event starting more than two hours
        if (eventEntity.StartsAt <= DateTimeOffset.UtcNow.AddHours(2))
            throw new Exception("Cancellation is not allowed less than 2 hours before the event starts.");

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTimeOffset.Now;

        eventEntity.AvailableSeats += booking.SeatsCount;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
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

    //Cacellation token added, getting event async, instead of manualy counting revenue pass request to db to count
    public async Task<BookingSummaryResponse> GetEventSummaryAsync(Guid eventId, CancellationToken ct = default)
    {
        var ev = await db.Events
        .AsNoTracking()
        .FirstOrDefaultAsync(e => e.Id == eventId, ct)
            ?? throw new Exception($"Event {eventId} not found.");

        var activeBookingsCount = await db.Bookings
            .AsNoTracking()
            .CountAsync(b => b.EventId == eventId && b.Status == BookingStatus.Active, ct);

        var cancelledBookingsCount = await db.Bookings
            .AsNoTracking()
            .CountAsync(b => b.EventId == eventId && b.Status == BookingStatus.Cancelled, ct);

        var totalRevenue = await db.Bookings
            .AsNoTracking()
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Active)
            .SumAsync(b => (decimal?)b.TotalPrice, ct) ?? 0m;

        var now = DateTimeOffset.UtcNow;

        return new BookingSummaryResponse(
            ev.Id,
            ev.Title,
            activeBookingsCount,
            cancelledBookingsCount,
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