using System.ComponentModel.DataAnnotations;

namespace Evently.Api.Models.Requests;

public record CreateEventRequest(
    [Required, MinLength(3)] string Title,
    [Required] string Description,
    [Required] DateTimeOffset StartsAt,
    [Range(1, 10_000)] int TotalSeats,
    [Range(0.01, 100_000)] decimal PricePerSeat
);