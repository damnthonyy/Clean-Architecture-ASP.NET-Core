using CleanArch.Domain.Enums;

namespace CleanArch.Api.Extensions;

/// <summary>Names of the authorization policies applied on controller actions (ADR 0014).</summary>
public static class Policies
{
    /// <summary>Any signed-in user with a role, <see cref="Roles.Basic"/> included.</summary>
    public const string CanRead = nameof(CanRead);

    /// <summary>Moderators and above: create, update and delete.</summary>
    public const string CanWrite = nameof(CanWrite);
}

public static class AuthorizationExtensions
{
    public static IServiceCollection AddApiAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.CanRead, policy => policy.RequireRole(
                nameof(Roles.Basic), nameof(Roles.Moderator), nameof(Roles.Admin), nameof(Roles.SuperAdmin)))
            .AddPolicy(Policies.CanWrite, policy => policy.RequireRole(
                nameof(Roles.Moderator), nameof(Roles.Admin), nameof(Roles.SuperAdmin)));

        return services;
    }
}
