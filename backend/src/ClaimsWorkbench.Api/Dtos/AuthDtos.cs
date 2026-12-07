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

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, UserDto User);
