using CleanArch.Application.CQRS;
using CleanArch.Application.Features.Account.Commands.Authenticate;
using CleanArch.Application.Features.Account.Commands.ConfirmEmail;
using CleanArch.Application.Features.Account.Commands.ForgotPassword;
using CleanArch.Application.Features.Account.Commands.Register;
using CleanArch.Application.Features.Account.Commands.ResetPassword;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.Account;

[Route("api/[controller]")]
[ApiController]
public class AccountController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("authenticate")]
    public async Task<IActionResult> AuthenticateAsync(AuthenticateCommand command)
    {
        return Ok(await dispatcher.Send(command));
    }

    [HttpPost("register")]
    public async Task<IActionResult> RegisterAsync(RegisterCommand command)
    {
        return Ok(await dispatcher.Send(command));
    }

    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmailAsync([FromQuery] string userId, [FromQuery] string code)
    {
        return Ok(await dispatcher.Send(new ConfirmEmailCommand { UserId = userId, Code = code }));
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command)
    {
        await dispatcher.Send(command);
        return Ok();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command)
    {
        return Ok(await dispatcher.Send(command));
    }
}
