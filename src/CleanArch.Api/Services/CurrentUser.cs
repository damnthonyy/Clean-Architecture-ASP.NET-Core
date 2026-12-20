using System.Security.Claims;
using CleanArch.Application.Contracts.Identity;

namespace CleanArch.Api.Services;

/// <summary>Reads the signed-in user from the current HTTP request. Lives in Api: only Api knows about HTTP.</summary>
public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string UserId =>
        Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? Principal?.FindFirst("sub")?.Value;
}
