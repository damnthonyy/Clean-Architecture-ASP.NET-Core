using System.ComponentModel.DataAnnotations;
using CleanArch.Application.CQRS;
using CleanArch.Domain.Common;

namespace CleanArch.Application.Features.Account.Commands.Register;

public class RegisterCommand : ICommand<BaseResponse<string>>
{
    [Required]
    public string FirstName { get; set; }

    [Required]
    public string LastName { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [MinLength(6)]
    public string UserName { get; set; }

    [Required]
    [MinLength(6)]
    public string Password { get; set; }
}
