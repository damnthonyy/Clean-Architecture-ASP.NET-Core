namespace CleanArch.Application.Exceptions;

/// <summary>The caller could not be authenticated (wrong credentials, unconfirmed account).</summary>
public class UnauthorizedException(string message) : ApplicationException(message);
