namespace CleanArch.Application.Features.Account.Commands.Authenticate;

public class AuthenticateResponse
{
    public string Id { get; set; }
    public string UserName { get; set; }
    public string Email { get; set; }
    public List<string> Roles { get; set; }
    public bool IsVerified { get; set; }
    public string JWToken { get; set; }
}
