namespace CleanArch.Application.UseCases.Account.Authenticate;

public sealed record AuthenticateResponse(
    string Id,
    string UserName,
    string Email,
    IReadOnlyList<string> Roles,
    bool IsVerified,
    string JWToken);
