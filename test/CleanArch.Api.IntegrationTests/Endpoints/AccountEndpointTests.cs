using System.Net;
using System.Net.Http.Json;
using CleanArch.Domain.Common;
using CleanArch.Application.Features.Account.Commands.Authenticate;
using CleanArch.Application.Features.Account.Commands.Register;

namespace CleanArch.Api.IntegrationTests.Endpoints;

public class AccountEndpointTests(CleanArchApiFactory factory)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Authenticate_WithSeededUser_ReturnsJwt()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/account/authenticate",
            new AuthenticateCommand { Email = CleanArchApiFactory.SeededEmail, Password = CleanArchApiFactory.SeededPassword },
            CancellationToken);

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<BaseResponse<AuthenticateResponse>>(CancellationToken);
        Assert.True(body!.Success);
        Assert.False(string.IsNullOrEmpty(body.Data.JWToken));
        Assert.Contains("SuperAdmin", body.Data.Roles);
    }

    [Fact]
    public async Task Authenticate_WithWrongPassword_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/account/authenticate",
            new AuthenticateCommand { Email = CleanArchApiFactory.SeededEmail, Password = "wrong-password" },
            CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Authenticate_WithUnknownEmail_Returns401_WithoutRevealingTheEmail()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/account/authenticate",
            new AuthenticateCommand { Email = "nobody@example.com", Password = "wrong-password" },
            CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("nobody@example.com", await response.Content.ReadAsStringAsync(CancellationToken));
    }

    [Fact]
    public async Task Register_CreatesUser_ThatCannotSignInUntilConfirmed()
    {
        using var client = factory.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var registration = new RegisterCommand
        {
            FirstName = "Integration",
            LastName = "Test",
            UserName = $"user{suffix}",
            Email = $"user{suffix}@example.com",
            Password = "Password@123"
        };

        var registered = await client.PostAsJsonAsync("/api/account/register", registration, CancellationToken);
        var signIn = await client.PostAsJsonAsync("/api/account/authenticate",
            new AuthenticateCommand { Email = registration.Email, Password = registration.Password }, CancellationToken);

        Assert.True(registered.IsSuccessStatusCode, await registered.Content.ReadAsStringAsync(CancellationToken));
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
    }

    [Fact]
    public async Task Authenticate_AfterFiveWrongPasswords_LocksTheAccount()
    {
        using var client = factory.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var registration = new RegisterCommand
        {
            FirstName = "Lockout",
            LastName = "Test",
            UserName = $"lock{suffix}",
            Email = $"lock{suffix}@example.com",
            Password = "Password@123"
        };

        var registered = await client.PostAsJsonAsync("/api/account/register", registration, CancellationToken);
        var body = await registered.Content.ReadFromJsonAsync<BaseResponse<string>>(CancellationToken);
        var link = new Uri(body!.Message[body.Message.IndexOf("http", StringComparison.Ordinal)..]);
        var confirmed = await client.GetAsync($"/api/account/confirm-email{link.Query}", CancellationToken);
        Assert.True(confirmed.IsSuccessStatusCode, await confirmed.Content.ReadAsStringAsync(CancellationToken));

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var wrong = await client.PostAsJsonAsync("/api/account/authenticate",
                new AuthenticateCommand { Email = registration.Email, Password = "Wrong@123" }, CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        var rightPassword = await client.PostAsJsonAsync("/api/account/authenticate",
            new AuthenticateCommand { Email = registration.Email, Password = registration.Password }, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, rightPassword.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmail_WithUnknownUser_Returns400()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/account/confirm-email?userId=unknown&code=Y29kZQ", CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
