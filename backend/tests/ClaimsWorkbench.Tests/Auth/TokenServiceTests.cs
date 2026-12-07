using System.Security.Claims;
using SecurityClaim = System.Security.Claims.Claim;
using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Features.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ClaimsWorkbench.Tests.Auth;

public class TokenServiceTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "claims-workbench",
        Audience = "claims-workbench",
        ExpiryMinutes = 60,
        SigningKey = "test-only-signing-key-0123456789abcdef-0123456789",
    };

    private static readonly AppUser User = new()
    {
        Id = Guid.NewGuid(),
        FullName = "Priya Sharma",
        Email = "priya.sharma@protectyou.example",
    };

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task Issued_token_validates_and_carries_user_id_and_role()
    {
        var token = new TokenService(Options, TimeProvider.System).Issue(User, Roles.Adjuster);

        var result = await new JsonWebTokenHandler { MapInboundClaims = false }
            .ValidateTokenAsync(token.AccessToken, TokenService.ValidationParameters(Options));

        Assert.True(result.IsValid);
        var user = CurrentUser.From(new ClaimsPrincipal(result.ClaimsIdentity));
        Assert.Equal(new CurrentUser(User.Id, Roles.Adjuster), user);
    }

    [Fact]
    public void Token_expires_after_the_configured_minutes()
    {
        var now = new DateTimeOffset(2026, 12, 6, 17, 0, 0, TimeSpan.Zero);
        var token = new TokenService(Options, new FixedClock(now)).Issue(User, Roles.Supervisor);

        Assert.Equal(now.UtcDateTime.AddMinutes(60), token.ExpiresAt);
        Assert.Equal(DateTimeKind.Utc, token.ExpiresAt.Kind);
    }

    [Fact]
    public async Task Expired_token_is_rejected()
    {
        var longAgo = DateTimeOffset.UtcNow.AddHours(-3);
        var token = new TokenService(Options, new FixedClock(longAgo)).Issue(User, Roles.Adjuster);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.AccessToken, TokenService.ValidationParameters(Options));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Token_signed_with_another_key_is_rejected()
    {
        var other = new JwtOptions { Issuer = Options.Issuer, Audience = Options.Audience, SigningKey = new string('k', 64) };
        var token = new TokenService(other, TimeProvider.System).Issue(User, Roles.Supervisor);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.AccessToken, TokenService.ValidationParameters(Options));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short-key")]
    public void Missing_or_short_signing_key_fails_at_startup(string key)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "i",
            ["Jwt:Audience"] = "a",
            ["Jwt:SigningKey"] = key,
        }).Build();

        Assert.Throws<InvalidOperationException>(() => JwtOptions.FromConfiguration(config));
    }

    [Fact]
    public void Principal_without_valid_role_is_not_a_current_user()
    {
        var identity = new ClaimsIdentity(
            [new SecurityClaim(TokenClaims.UserId, Guid.NewGuid().ToString()), new SecurityClaim(TokenClaims.Role, "Admin")],
            authenticationType: "test");

        Assert.Null(CurrentUser.From(new ClaimsPrincipal(identity)));
    }
}
