namespace CleanArch.Application.Common;

/// <summary>Why a use case refused a request. Api turns each type into an HTTP status.</summary>
public enum ErrorType
{
    /// <summary>The input is invalid.</summary>
    Validation,

    /// <summary>The caller could not be identified (wrong credentials).</summary>
    Unauthorized,

    /// <summary>What the request refers to does not exist.</summary>
    NotFound,

    /// <summary>The request contradicts the current state (a name already taken).</summary>
    Conflict
}
