namespace Evently.Api.Models.Requests;

public record EventQueryParams
{
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public bool? HasAvailableSeats { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}