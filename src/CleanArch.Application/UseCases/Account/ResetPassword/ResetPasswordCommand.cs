namespace CleanArch.Application.UseCases.Account.ResetPassword;

public class ResetPasswordCommand
{
    public string Email { get; set; }
    public string Token { get; set; }
    public string Password { get; set; }
    public string ConfirmPassword { get; set; }
}
