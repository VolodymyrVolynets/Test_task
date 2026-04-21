using Evently.Api.Data;
using Evently.Api.Data.Entities;
using Evently.Api.Models.Requests;
using Evently.Api.Models.Responses;
using Evently.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Evently.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController(AppDbContext db, EventService eventService, BookingService bookingService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetEvents(CancellationToken ct)
    {
        var events = await eventService.GetEventsAsync(ct);
        return Ok(events);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetEvent(Guid id, CancellationToken ct)
    {
        var ev = await eventService.GetByIdAsync(id, ct);
        return ev is null ? NotFound() : Ok(ev);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateEvent(
        [FromBody] CreateEventRequest request,
        CancellationToken ct)
    {
        var ev = await eventService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetEvent), new { id = ev.Id }, ev);
    }

    //istead of calling database to get bookins and then call again everytime in a loop we made just one call
    [HttpGet("{eventId:guid}/bookings")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetEventBookings(Guid eventId, CancellationToken ct)
    {
        var result = await db.Bookings
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Active)
            .Join(
                db.Users,
                booking => booking.UserId,
                user => user.Id,
                (booking, user) => new AdminBookingResponse(
                    booking.Id,
                    user.Email,
                    booking.SeatsCount,
                    booking.TotalPrice,
                    booking.CreatedAt))
            .ToListAsync(ct);

        return Ok(result);
    }

    [HttpGet("{eventId:guid}/summary")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetEventSummary(Guid eventId)
    {
        var summary = await bookingService.GetEventSummaryAsync(eventId);
        return Ok(summary);
    }
}
