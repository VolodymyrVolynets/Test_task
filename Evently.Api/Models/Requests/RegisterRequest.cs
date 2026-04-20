using System.ComponentModel.DataAnnotations;

namespace Evently.Api.Models.Requests;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password
);