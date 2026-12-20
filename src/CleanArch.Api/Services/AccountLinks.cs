using CleanArch.Api.Configuration;
using CleanArch.Application.Contracts.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace CleanArch.Api.Services;

/// <summary>
/// Builds the links emailed to users from configuration only. The Origin and Host headers are
/// client-controlled: using them would let anyone make the API email a link to their own site.
/// </summary>
public class AccountLinks(IOptions<PublicUrlSettings> publicUrls) : IAccountLinks
{
    private readonly string _apiBaseUrl = publicUrls.Value.Api.TrimEnd('/');

    public string EmailConfirmation(string userId, string code)
    {
        var link = $"{_apiBaseUrl}/api/v1/account/confirm-email/";
        link = QueryHelpers.AddQueryString(link, "userId", userId);
        return QueryHelpers.AddQueryString(link, "code", code);
    }
}
