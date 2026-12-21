namespace SecureHive.ErrorOr;

/// <summary>
/// Represents an exception thrown when an <see cref="ErrorOr{TValue}"/> result contains errors.
/// </summary>
public sealed class ErrorOrException : Exception
{
    internal ErrorOrException(IReadOnlyList<Error> errors)
        : base(CreateMessage(errors))
    {
        Errors = errors;
    }

    /// <summary>
    /// Gets the errors that caused the exception, including their creation locations.
    /// </summary>
    public IReadOnlyList<Error> Errors { get; }

    internal static string CreateMessage(IReadOnlyList<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0)
            throw new ArgumentException("At least one error is required.", nameof(errors));

        return $"ErrorOr contained errors (Count: {errors.Count}):{Environment.NewLine}" +
               string.Join(Environment.NewLine, errors.Select((error, index) => $"{index + 1}. {error.ToDiagnosticString()}"));
    }
}
