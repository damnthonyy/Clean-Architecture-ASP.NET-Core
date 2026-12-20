using System.Net;
using System.Net.Http.Json;
using CleanArch.Application.UseCases.Account.Authenticate;
using CleanArch.Application.UseCases.Account.ForgotPassword;
using CleanArch.Application.UseCases.Account.Register;
using CleanArch.Application.UseCases.Account.ResetPassword;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.IntegrationTests.Endpoints;

public class AccountEndpointTests(CleanArchApiFactory factory)
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static RegisterCommand NewRegistration(string prefix)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        return new RegisterCommand
        {
            FirstName = "Integration",
            LastName = "Test",
            UserName = $"{prefix}{suffix}",
            Email = $"{prefix}{suffix}@example.com",
            Password = "Password@123"
        };
    }

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/v1/account/authenticate", new AuthenticateCommand { Email = email, Password = password }, CancellationToken);

    /// <summary>Registers a user and confirms the email with the link from the confirmation email.</summary>
    private async Task<RegisterCommand> RegisterConfirmedAsync(HttpClient client, string prefix)
    {
        var registration = NewRegistration(prefix);
        var registered = await client.PostAsJsonAsync("/api/v1/account/register", registration, CancellationToken);
        Assert.True(registered.IsSuccessStatusCode, await registered.Content.ReadAsStringAsync(CancellationToken));

        var body = factory.Inbox.LastTo(registration.Email)!.Body;
        var link = new Uri(body[body.IndexOf("http", StringComparison.Ordinal)..]);
        var confirmed = await client.GetAsync($"/api/v1/account/confirm-email{link.Query}", CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);

        return registration;
    }

    [Fact]
    public async Task Authenticate_WithSeededUser_ReturnsJwt()
    {
        using var client = factory.CreateClient();

        var response = await SignInAsync(client, CleanArchApiFactory.SeededEmail, CleanArchApiFactory.SeededPassword);

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<AuthenticateResponse>(CancellationToken);
        Assert.False(string.IsNullOrEmpty(body!.JWToken));
        Assert.Contains("SuperAdmin", body.Roles);
    }

    [Fact]
    public async Task Authenticate_WithWrongPassword_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await SignInAsync(client, CleanArchApiFactory.SeededEmail, "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Authenticate_WithUnknownEmail_Returns401_WithoutRevealingTheEmail()
    {
        using var client = factory.CreateClient();

        var response = await SignInAsync(client, "nobody@example.com", "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("nobody@example.com", await response.Content.ReadAsStringAsync(CancellationToken));
    }

    [Fact]
    public async Task Register_ReturnsTheUserId_ButNotTheConfirmationLink()
    {
        using var client = factory.CreateClient();
        var registration = NewRegistration("user");

        var registered = await client.PostAsJsonAsync("/api/v1/account/register", registration, CancellationToken);
        var signIn = await SignInAsync(client, registration.Email, registration.Password);

        Assert.Equal(HttpStatusCode.OK, registered.StatusCode);
        var body = await registered.Content.ReadAsStringAsync(CancellationToken);
        Assert.DoesNotContain("http", body);
        Assert.Contains("confirm-email", factory.Inbox.LastTo(registration.Email)!.Body);
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
    }

    [Fact]
    public async Task Register_WithTakenEmail_Returns409()
    {
        using var client = factory.CreateClient();
        var registration = NewRegistration("dup");
        registration.Email = CleanArchApiFactory.SeededEmail;

        var response = await client.PostAsJsonAsync("/api/v1/account/register", registration, CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithInvalidFields_Returns400_PerField()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/account/register", new RegisterCommand { Email = "nope" }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(CancellationToken);
        Assert.Contains("Email", problem!.Errors.Keys);
        Assert.Contains("UserName", problem.Errors.Keys);
    }

    [Fact]
    public async Task ConfirmedUser_CanSignIn()
    {
        using var client = factory.CreateClient();
        var registration = await RegisterConfirmedAsync(client, "conf");

        var signIn = await SignInAsync(client, registration.Email, registration.Password);

        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
    }

    [Fact]
    public async Task Authenticate_AfterFiveWrongPasswords_LocksTheAccount()
    {
        using var client = factory.CreateClient();
        var registration = await RegisterConfirmedAsync(client, "lock");

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var wrong = await SignInAsync(client, registration.Email, "Wrong@123");
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        var rightPassword = await SignInAsync(client, registration.Email, registration.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, rightPassword.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmail_WithUnknownUser_Returns400()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/account/confirm-email?userId=unknown&code=Y29kZQ", CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ForgotThenResetPassword_LetsTheUserSignInWithTheNewPassword()
    {
        using var client = factory.CreateClient();
        var registration = await RegisterConfirmedAsync(client, "reset");

        var forgot = await client.PostAsJsonAsync("/api/v1/account/forgot-password",
            new ForgotPasswordCommand { Email = registration.Email }, CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, forgot.StatusCode);
        var token = factory.Inbox.LastTo(registration.Email)!.Body[ForgotPasswordHandler.EmailBodyPrefix.Length..];

        var reset = await client.PostAsJsonAsync("/api/v1/account/reset-password", new ResetPasswordCommand
        {
            Email = registration.Email,
            Token = token,
            Password = "NewPassword@456",
            ConfirmPassword = "NewPassword@456"
        }, CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(client, registration.Email, "NewPassword@456")).StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_WithUnknownEmail_Returns204_WithoutSendingAnything()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/account/forgot-password",
            new ForgotPasswordCommand { Email = "ghost@example.com" }, CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(factory.Inbox.LastTo("ghost@example.com"));
    }
}
