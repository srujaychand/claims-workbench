using System.ComponentModel.DataAnnotations;

namespace ClaimsWorkbench.Api.Features.Auth;

/// <summary>
/// Request DTOs are classes with init-only properties (not positional records) so that validation
/// error keys use the camelCase JSON names, e.g. <c>errors.email</c>.
/// </summary>
public sealed class LoginRequest
{
    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; init; } = "";

    [Required, MaxLength(200)]
    public string Password { get; init; } = "";
}

public sealed record UserDto(Guid Id, string Name, string Email, string Role);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, UserDto User);
