using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CleanArch.Application.Contracts.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CleanArch.Infrastructure.Identity;

/// <summary>Issues HMAC-SHA256 signed JWTs. The API validates them with the same <see cref="JwtSettings"/>.</summary>
public class JwtAccessTokenIssuer(IOptions<JwtSettings> settings, TimeProvider timeProvider) : IAccessTokenIssuer
{
    private readonly JwtSettings _settings = settings.Value;

    public string Issue(UserAccount account)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.UserName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new("uid", account.Id),
        };
        claims.AddRange(account.Roles.Select(role => new Claim("roles", role)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: now.AddMinutes(_settings.DurationInMinutes),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
