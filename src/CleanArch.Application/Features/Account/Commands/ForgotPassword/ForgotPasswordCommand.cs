using System.ComponentModel.DataAnnotations;
using CleanArch.Application.CQRS;

namespace CleanArch.Application.Features.Account.Commands.ForgotPassword;

public class ForgotPasswordCommand : ICommand
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }
}
