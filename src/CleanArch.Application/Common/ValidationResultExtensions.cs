using FluentValidation.Results;

namespace CleanArch.Application.Common;

public static class ValidationResultExtensions
{
    /// <summary>The validation messages, grouped by field.</summary>
    public static Error ToError(this ValidationResult validationResult) =>
        Error.Validation(validationResult.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray()));
}
