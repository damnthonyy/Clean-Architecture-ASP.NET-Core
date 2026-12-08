namespace CleanArch.Application.UseCases.Account.Authenticate;

/// <summary>A command, not a query: a wrong password counts towards the account lockout.</summary>
public class AuthenticateCommand
{
    public string Email { get; set; }
    public string Password { get; set; }
}
