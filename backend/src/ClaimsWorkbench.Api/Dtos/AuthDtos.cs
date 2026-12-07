using System.ComponentModel.DataAnnotations;

namespace ClaimsWorkbench.Api.Dtos;

// Request DTOs are classes with init-only properties (not positional records) so that validation
// error keys use the camelCase JSON names, e.g. errors.email.

/// <summary><c>POST /auth/login</c>. Development seed accounts are listed in the README.</summary>
public sealed class LoginRequest
{
    /// <summary>The user's email address.</summary>
    /// <example>priya.sharma@protectyou.example</example>
    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; init; } = "";

    [Required, MaxLength(200)]
    public string Password { get; init; } = "";
}

public sealed record UserDto(Guid Id, string Name, string Email, string Role);

/// <summary>
/// Login result. The access token itself is NOT in the body: it is set as an HttpOnly cookie, so page
/// scripts can never read it (CLAUDE.md §8).
/// </summary>
public sealed record LoginResponse(DateTime ExpiresAt, UserDto User);
