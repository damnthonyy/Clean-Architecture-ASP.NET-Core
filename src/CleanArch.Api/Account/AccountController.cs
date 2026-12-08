using CleanArch.Api.Configuration;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Domain.Services.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CleanArch.Api.Account;

[Route("api/[controller]")]
[ApiController]
public class AccountController(
    IAuthenticationService authenticationService,
    IOptions<PublicUrlSettings> publicUrls) : ControllerBase
{
    // Links sent by email are built from configuration only. The Origin and Host headers are
    // client-controlled: using them would let anyone make the API email a link to their own site.
    private readonly string _apiBaseUrl = publicUrls.Value.Api.TrimEnd('/');

    [HttpPost("authenticate")]
    public async Task<IActionResult> AuthenticateAsync(AuthenticationRequest request)
    {
        return Ok(await authenticationService.AuthenticateAsync(request));
    }
    [HttpPost("register")]
    public async Task<IActionResult> RegisterAsync(RegistrationRequest request)
    {
        return Ok(await authenticationService.RegisterAsync(request, _apiBaseUrl));
    }
    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmailAsync([FromQuery] string userId, [FromQuery] string code)
    {
        return Ok(await authenticationService.ConfirmEmailAsync(userId, code));
    }
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest model)
    {
        await authenticationService.ForgotPassword(model, _apiBaseUrl);
        return Ok();
    }
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest model)
    {

        return Ok(await authenticationService.ResetPassword(model));
    }

}