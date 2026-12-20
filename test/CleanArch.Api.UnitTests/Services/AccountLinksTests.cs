using CleanArch.Api.Configuration;
using CleanArch.Api.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace CleanArch.Api.UnitTests.Services;

public class AccountLinksTests
{
    [Fact]
    public void EmailConfirmation_UsesTheConfiguredApiUrl_AndEncodesTheValues()
    {
        // Built from configuration only: no HttpContext, so the Origin and Host headers cannot be used.
        var links = new AccountLinks(Options.Create(new PublicUrlSettings { Api = "https://api.example.com/" }));

        var link = new Uri(links.EmailConfirmation("user 1", "a+b/c="));
        var query = QueryHelpers.ParseQuery(link.Query);

        Assert.Equal("https://api.example.com/api/v1/account/confirm-email/", link.GetLeftPart(UriPartial.Path));
        Assert.Equal("user 1", query["userId"]);
        Assert.Equal("a+b/c=", query["code"]);
    }
}
