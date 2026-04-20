using Evently.Api.Data;
using Evently.Api.Data.Entities;
using Evently.Api.Models.Requests;
using Evently.Api.Models.Responses;
using Microsoft.EntityFrameworkCore;

namespace Evently.Api.Services;

public class EventService(AppDbContext db)
{
    public async Task<List<EventResponse>> GetEventsAsync(CancellationToken ct = default)
    {
        var events = await db.Events
            .Where(e => !e.IsCancelled)
            .OrderBy(e => e.StartsAt)
            .AsNoTracking()
            .ToListAsync(ct);

        return events.Select(MapToResponse).ToList();
    }

    public async Task<EventResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var ev = await db.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        return ev is null ? null : MapToResponse(ev);
    }

    public async Task<EventResponse> CreateAsync(CreateEventRequest request, CancellationToken ct = default)
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Description = request.Description,
            StartsAt = request.StartsAt,
            TotalSeats = request.TotalSeats,
            AvailableSeats = request.TotalSeats,
            PricePerSeat = request.PricePerSeat,
            IsCancelled = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);

        return MapToResponse(ev);
    }

    private static EventResponse MapToResponse(Event ev) => new(
        ev.Id,
        ev.Title,
        ev.Description,
        ev.StartsAt,
        ev.TotalSeats,
        ev.AvailableSeats,
        ev.PricePerSeat,
        ev.IsCancelled
    );
}