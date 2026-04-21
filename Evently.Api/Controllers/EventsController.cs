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
    public async Task<IActionResult> GetEvents(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] bool? hasAvailableSeats,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1)
            return BadRequest("page must be >= 1");

        if (pageSize < 1 || pageSize > 100)
            return BadRequest("pageSize must be between 1 and 100");

        if (from.HasValue && to.HasValue && from > to)
            return BadRequest("'from' cannot be later than 'to'");

        var events = await eventService.GetEventsAsync(
            from,
            to,
            hasAvailableSeats,
            page,
            pageSize,
            ct);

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

    [HttpGet("{eventId:guid}/bookings")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetEventBookings(Guid eventId, CancellationToken ct)
    {
        var bookings = await db.Bookings
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Active)
            .ToListAsync(ct);

        var result = new List<AdminBookingResponse>();
        foreach (var booking in bookings)
        {
            var user = await db.Users.FindAsync(new object[] { booking.UserId }, ct);
            result.Add(new AdminBookingResponse(
                booking.Id,
                user!.Email,
                booking.SeatsCount,
                booking.TotalPrice,
                booking.CreatedAt));
        }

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
