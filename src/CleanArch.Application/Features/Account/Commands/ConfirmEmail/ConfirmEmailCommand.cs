using CleanArch.Application.CQRS;
using CleanArch.Domain.Common;

namespace CleanArch.Application.Features.Account.Commands.ConfirmEmail;

public class ConfirmEmailCommand : ICommand<BaseResponse<string>>
{
    public string UserId { get; set; }
    public string Code { get; set; }
}
