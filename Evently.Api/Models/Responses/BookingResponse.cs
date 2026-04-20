namespace Evently.Api.Models.Responses;

public record BookingResponse(
    Guid Id,
    Guid EventId,
    string EventTitle,
    int SeatsCount,
    decimal TotalPrice,
    string Status,
    DateTimeOffset CreatedAt
);