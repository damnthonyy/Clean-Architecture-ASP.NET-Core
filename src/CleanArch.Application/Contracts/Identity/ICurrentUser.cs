namespace CleanArch.Application.Contracts.Identity;

/// <summary>The user behind the current operation (for an HTTP request, the bearer of its token).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The user's id, or <c>null</c> when nobody is signed in.</summary>
    string UserId { get; }
}
