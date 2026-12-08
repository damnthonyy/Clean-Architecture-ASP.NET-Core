namespace CleanArch.Domain.Common;

/// <summary>
/// Thrown by an entity when an operation would break one of its invariants (ADR 0004).
/// Use cases translate it into a validation error; anywhere else, it is a bug.
/// </summary>
public class DomainException(string message) : Exception(message);
