using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace CleanArch.Api.Extensions;

public static class JwtAuthenticationExtensions
{
    /// <summary>
    /// Authenticates incoming requests with the JWT bearer token issued by Infrastructure.
    /// Both sides read the same JwtSettings section.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.RequireHttpsMetadata = false;
                o.SaveToken = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidIssuer = configuration["JwtSettings:Issuer"],
                    ValidAudience = configuration["JwtSettings:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JwtSettings:Key"]!))
                };

                o.Events = new JwtBearerEvents
                {
                    // Invalid/expired token: treat as anonymous, so the request gets a 401
                    // (previously this wrote a 500 with the full exception text to the client).
                    OnAuthenticationFailed = c =>
                    {
                        c.NoResult();
                        return Task.CompletedTask;
                    },
                };
                // The 401 and 403 responses have no body; UseStatusCodePages turns them into problem details,
                // like every other error of the API.
            });

        return services;
    }
}
