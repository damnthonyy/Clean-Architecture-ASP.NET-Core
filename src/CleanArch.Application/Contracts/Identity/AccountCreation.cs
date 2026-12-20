namespace CleanArch.Application.Contracts.Identity;

/// <summary>The outcome of <see cref="IAccountStore.CreateAsync"/>: the new account's id, or why it was refused.</summary>
public sealed record AccountCreation(string UserId, IReadOnlyList<string> Errors)
{
    public bool Succeeded => Errors.Count == 0;

    public static AccountCreation Created(string userId) => new(userId, []);

    public static AccountCreation Refused(IReadOnlyList<string> errors) => new(null, errors);
}
