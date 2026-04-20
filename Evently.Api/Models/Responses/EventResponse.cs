namespace Evently.Api.Models.Responses;

public record EventResponse(
    Guid Id,
    string Title,
    string Description,
    DateTimeOffset StartsAt,
    int TotalSeats,
    int AvailableSeats,
    decimal PricePerSeat,
    bool IsCancelled
);