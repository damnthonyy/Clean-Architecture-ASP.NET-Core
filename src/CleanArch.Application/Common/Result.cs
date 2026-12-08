namespace CleanArch.Application.Common;

/// <summary>
/// The outcome of a use case that can be refused: success, or an <see cref="Common.Error"/>.
/// Unexpected failures are exceptions, not results (ADR 0005).
/// </summary>
public class Result
{
    private static readonly Result SuccessResult = new(null);

    protected Result(Error error) => Error = error;

    public Error Error { get; }

    public bool IsSuccess => Error is null;

    public bool IsFailure => !IsSuccess;

    public static Result Success() => SuccessResult;

    public static Result Failure(Error error) => new(error ?? throw new ArgumentNullException(nameof(error)));

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>The outcome of a use case that returns a <typeparamref name="T"/> when it succeeds.</summary>
public sealed class Result<T> : Result
{
    private readonly T _value;

    private Result(T value) : base(null) => _value = value;

    private Result(Error error) : base(error ?? throw new ArgumentNullException(nameof(error))) { }

    /// <summary>The value of a successful result. Reading it on a failure is a bug, so it throws.</summary>
    public T Value => IsSuccess
        ? _value
        : throw new InvalidOperationException($"A failed result has no value ({Error.Type}: {Error.Message}).");

    public static Result<T> Success(T value) => new(value);

    public static new Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
