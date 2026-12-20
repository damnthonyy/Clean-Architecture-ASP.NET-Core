namespace CleanArch.Application.UseCases.Account.ConfirmEmail;

public class ConfirmEmailCommand
{
    public string UserId { get; set; }
    public string Code { get; set; }
}
