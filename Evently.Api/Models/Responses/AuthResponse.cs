namespace Evently.Api.Models.Responses;

public record AuthResponse(Guid UserId, string Email, string Token);