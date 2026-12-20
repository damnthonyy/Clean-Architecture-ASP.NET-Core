using CleanArch.Api.ExceptionHandling;
using CleanArch.Application.UseCases.Account.Authenticate;
using CleanArch.Application.UseCases.Account.ConfirmEmail;
using CleanArch.Application.UseCases.Account.ForgotPassword;
using CleanArch.Application.UseCases.Account.Register;
using CleanArch.Application.UseCases.Account.ResetPassword;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.Controllers;

/// <summary>Sign-in and account management: open to anonymous callers.</summary>
[AllowAnonymous]
public class AccountController : BaseController
{
    [HttpPost("authenticate")]
    [ProducesResponseType<AuthenticateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Authenticate(
        AuthenticateCommand command, [FromServices] AuthenticateHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();

    /// <summary>Returns the new user's id. The confirmation link is sent by email.</summary>
    [HttpPost("register")]
    [ProducesResponseType<string>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        RegisterCommand command, [FromServices] RegisterHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();

    [HttpGet("confirm-email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(
        [FromQuery] string userId, [FromQuery] string code, [FromServices] ConfirmEmailHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ConfirmEmailCommand { UserId = userId, Code = code }, cancellationToken)).ToActionResult();

    /// <summary>Always succeeds for a well-formed email, whether an account exists or not.</summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordCommand command, [FromServices] ForgotPasswordHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();

    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordCommand command, [FromServices] ResetPasswordHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();
}
