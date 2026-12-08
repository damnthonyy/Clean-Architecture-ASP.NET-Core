using System.ComponentModel.DataAnnotations;
using CleanArch.Application.CQRS;
using CleanArch.Domain.Common;

namespace CleanArch.Application.Features.Account.Commands.ResetPassword;

public class ResetPasswordCommand : ICommand<BaseResponse<string>>
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    public string Token { get; set; }

    [Required]
    [MinLength(6)]
    public string Password { get; set; }

    [Required]
    [Compare("Password")]
    public string ConfirmPassword { get; set; }
}
