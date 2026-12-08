using System.IdentityModel.Tokens.Jwt;
using System.Text;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace CleanArch.Infrastructure.UnitTests.Identity;

public class JwtAccessTokenIssuerTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    private static readonly JwtSettings Settings = new()
    {
        Key = "unit-test-signing-key-that-is-long-enough-1234567890",
        Issuer = "unit-test-issuer",
        Audience = "unit-test-audience",
        DurationInMinutes = 30
    };

    private static readonly UserAccount Alice = new("user-1", "alice", "alice@example.com", EmailConfirmed: true, ["Admin", "Basic"]);

    private static string Issue()
    {
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        return new JwtAccessTokenIssuer(Options.Create(Settings), clock.Object).Issue(Alice);
    }

    [Fact]
    public void Token_IsSignedWithTheConfiguredKey_ForTheConfiguredIssuerAndAudience()
    {
        new JwtSecurityTokenHandler().ValidateToken(Issue(), new TokenValidationParameters
        {
            ValidIssuer = Settings.Issuer,
            ValidAudience = Settings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Settings.Key)),
            ValidateLifetime = false,
        }, out var validated);

        Assert.Equal(SecurityAlgorithms.HmacSha256, ((JwtSecurityToken)validated).SignatureAlgorithm);
    }

    [Fact]
    public void Token_CarriesTheAccount_AndItsRoles()
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(Issue());

        Assert.Equal("alice", token.Subject);
        Assert.Equal("user-1", token.Claims.Single(c => c.Type == "uid").Value);
        Assert.Equal("alice@example.com", token.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(["Admin", "Basic"], token.Claims.Where(c => c.Type == "roles").Select(c => c.Value));
        Assert.DoesNotContain(token.Claims, c => c.Type == "ip");
    }

    [Fact]
    public void Token_ExpiresAfterTheConfiguredDuration()
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(Issue());

        Assert.Equal(Now.UtcDateTime.AddMinutes(30), token.ValidTo);
    }
}
