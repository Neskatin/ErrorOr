namespace SecureHive.ErrorOr;

/// <summary>
/// Represents a result that can either be a value of type <typeparamref name="TValue"/> or an error.
/// </summary>
/// <typeparam name="TValue">The type of the value in case of success.</typeparam>
public interface IErrorOr<out TValue> : IErrorOr
{
    /// <summary>
    /// Gets the value when the result is successful.
    /// </summary>
    TValue Value { get; }
}

/// <summary>
/// Represents a result that can contain errors.
/// </summary>
public interface IErrorOr
{
    /// <summary>
    /// Gets the list of errors when the result is unsuccessful.
    /// </summary>
    IReadOnlyList<Error>? Errors { get; }

    /// <summary>
    /// Gets a value indicating whether the result contains errors.
    /// </summary>
    bool IsError { get; }
}
