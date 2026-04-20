using System.Security.Claims;
using Evently.Api.Models.Requests;
using Evently.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Evently.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController(BookingService bookingService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMyBookings(CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bookings = await bookingService.GetUserBookingsAsync(userId, ct);
        return Ok(bookings);
    }

    [HttpPost]
    public async Task<IActionResult> CreateBooking(
        [FromBody] CreateBookingRequest request,
        CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var booking = await bookingService.CreateBookingAsync(userId, request, ct);
        return CreatedAtAction(nameof(GetMyBookings), booking);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelBooking(Guid id, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await bookingService.CancelBookingAsync(id, userId, ct);
        return NoContent();
    }
}