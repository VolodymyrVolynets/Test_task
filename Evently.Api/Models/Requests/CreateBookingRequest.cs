using System.ComponentModel.DataAnnotations;

namespace Evently.Api.Models.Requests;

public record CreateBookingRequest(
    [Required] Guid EventId,
    [Range(1, 10)] int SeatsCount
);