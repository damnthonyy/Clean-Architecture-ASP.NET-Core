namespace CleanArch.Application.Common;

/// <summary>An expected refusal: something the caller can fix or must handle (ADR 0005).</summary>
public sealed record Error(ErrorType Type, string Message, IReadOnlyDictionary<string, string[]> Fields = null)
{
    public static Error Validation(string message) => new(ErrorType.Validation, message);

    /// <summary>Invalid input, with the messages for each field.</summary>
    public static Error Validation(IReadOnlyDictionary<string, string[]> fields) =>
        new(ErrorType.Validation, "One or more validation errors occurred.", fields);

    public static Error Unauthorized(string message) => new(ErrorType.Unauthorized, message);

    public static Error NotFound(string entity, object id) => new(ErrorType.NotFound, $"{entity} {id} was not found.");

    public static Error Conflict(string message) => new(ErrorType.Conflict, message);
}
