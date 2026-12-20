using System.Security.Claims;
using CleanArch.Api.Services;
using Microsoft.AspNetCore.Http;
using Moq;

namespace CleanArch.Api.UnitTests.Services;

public class CurrentUserTests
{
    private static CurrentUser Create(HttpContext context)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.SetupGet(a => a.HttpContext).Returns(context);
        return new CurrentUser(accessor.Object);
    }

    private static HttpContext ContextWith(params Claim[] claims) => new DefaultHttpContext
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: claims.Length > 0 ? "Bearer" : null))
    };

    [Fact]
    public void NoHttpContext_IsAnonymous()
    {
        var user = Create(null);

        Assert.False(user.IsAuthenticated);
        Assert.Null(user.UserId);
    }

    [Fact]
    public void AuthenticatedUser_ExposesNameIdentifier()
    {
        var user = Create(ContextWith(new Claim(ClaimTypes.NameIdentifier, "user-1"), new Claim("email", "a@b.c")));

        Assert.True(user.IsAuthenticated);
        Assert.Equal("user-1", user.UserId);
    }

    [Fact]
    public void SubClaim_IsUsedWhenNameIdentifierMissing()
    {
        var user = Create(ContextWith(new Claim("sub", "superadmin")));

        Assert.Equal("superadmin", user.UserId);
    }

    [Fact]
    public void UnauthenticatedPrincipal_IsNotAuthenticated()
    {
        var user = Create(ContextWith());

        Assert.False(user.IsAuthenticated);
        Assert.Null(user.UserId);
    }
}
