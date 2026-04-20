namespace Evently.Api.Models.Responses;

public record BookingSummaryResponse(
    Guid EventId,
    string EventTitle,
    int ActiveBookings,
    int CancelledBookings,
    decimal TotalRevenue,
    bool IsUpcoming
);