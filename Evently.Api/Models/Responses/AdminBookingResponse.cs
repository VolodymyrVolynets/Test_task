namespace Evently.Api.Models.Responses;

public record AdminBookingResponse(
    Guid BookingId,
    string UserEmail,
    int SeatsCount,
    decimal TotalPrice,
    DateTimeOffset CreatedAt
);