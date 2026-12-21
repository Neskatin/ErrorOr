using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace SecureHive.ErrorOr;

/// <summary>
/// Represents an error that can occur during application execution.
/// This struct is immutable and provides various factory methods for creating common error types.
/// Serialized to JSON by <see cref="ErrorJsonConverter"/>.
/// </summary>
[JsonConverter(typeof(ErrorJsonConverter))]
public readonly record struct Error
{
    /// <summary>
    /// Gets the error code that uniquely identifies the error type.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Gets the human-readable description of the error.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Gets the type of the error, categorizing it into predefined error categories.
    /// </summary>
    public ErrorType Type { get; }

    /// <summary>
    /// Gets additional metadata associated with the error, if any.
    /// </summary>
    public IReadOnlyDictionary<string, object>? Metadata { get; }

    /// <summary>
    /// Gets the source location where this error was created, rather than where it was returned or handled.
    /// This diagnostic information is excluded from error equality, and from JSON serialization unless an
    /// <see cref="ErrorJsonConverter"/> with <see cref="ErrorJsonConverter.IncludeOrigin"/> is registered.
    /// </summary>
    public ErrorOrigin Origin { get; }

    internal Error(string code, string description, ErrorType type, IReadOnlyDictionary<string, object>? metadata, ErrorOrigin origin)
    {
        Code = code;
        Description = description;
        Type = type;
        Metadata = metadata;
        Origin = origin;
    }

    /// <summary>
    /// Creates a general failure error.
    /// </summary>
    /// <param name="code">The error code. Defaults to "General.Failure".</param>
    /// <param name="description">The error description. Defaults to "A failure has occurred."</param>
    /// <param name="metadata">Optional metadata associated with the error.</param>
    /// <param name="filePath">The caller's source file path. Supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller's source line number. Supplied automatically by the compiler.</param>
    /// <param name="memberName">The caller's member name. Supplied automatically by the compiler.</param>
    /// <returns>A new Error instance representing a failure.</returns>
    public static Error Failure(
        string code = "General.Failure",
        string description = "A failure has occurred.",
        Dictionary<string, object>? metadata = null,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) =>
        new(code, description, ErrorType.Failure, metadata, new(filePath, lineNumber, memberName));

    /// <summary>
    /// Creates an unexpected error.
    /// </summary>
    /// <param name="code">The error code. Defaults to "General.Unexpected".</param>
    /// <param name="description">The error description. Defaults to "An unexpected error has occurred."</param>
    /// <param name="metadata">Optional metadata associated with the error.</param>
    /// <param name="filePath">The caller's source file path. Supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller's source line number. Supplied automatically by the compiler.</param>
    /// <param name="memberName">The caller's member name. Supplied automatically by the compiler.</param>
    /// <returns>A new Error instance representing an unexpected error.</returns>
    public static Error Unexpected(
        string code = "General.Unexpected",
        string description = "An unexpected error has occurred.",
        Dictionary<string, object>? metadata = null,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) =>
        new(code, description, ErrorType.Unexpected, metadata, new(filePath, lineNumber, memberName));

    /// <summary>
    /// Creates a validation error.
    /// </summary>
    /// <param name="code">The error code. Defaults to "General.Validation".</param>
    /// <param name="description">The error description. Defaults to "A validation error has occurred."</param>
    /// <param name="metadata">Optional metadata associated with the error.</param>
    /// <param name="filePath">The caller's source file path. Supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller's source line number. Supplied automatically by the compiler.</param>
    /// <param name="memberName">The caller's member name. Supplied automatically by the compiler.</param>
    /// <returns>A new Error instance representing a validation error.</returns>
    public static Error Validation(
        string code = "General.Validation",
        string description = "A validation error has occurred.",
        Dictionary<string, object>? metadata = null,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) =>
        new(code, description, ErrorType.Validation, metadata, new(filePath, lineNumber, memberName));

    /// <summary>
    /// Creates a conflict error.
    /// </summary>
    /// <param name="code">The error code. Defaults to "General.Conflict".</param>
    /// <param name="description">The error description. Defaults to "A conflict error has occurred."</param>
    /// <param name="metadata">Optional metadata associated with the error.</param>
    /// <param name="filePath">The caller's source file path. Supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller's source line number. Supplied automatically by the compiler.</param>
    /// <param name="memberName">The caller's member name. Supplied automatically by the compiler.</param>
    /// <returns>A new Error instance representing a conflict error.</returns>
    public static Error Conflict(
        string code = "General.Conflict",
        string description = "A conflict error has occurred.",
        Dictionary<string, object>? metadata = null,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) =>
        new(code, description, ErrorType.Conflict, metadata, new(filePath, lineNumber, memberName));

    /// <summary>
    /// Creates a not found error.
    /// </summary>
    /// <param name="code">The error code. Defaults to "General.NotFound".</param>
    /// <param name="description">The error description. Defaults to "A 'Not Found' error has occurred."</param>
    /// <param name="metadata">Optional metadata associated with the error.</param>
    /// <param name="filePath">The caller's source file path. Supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller's source line number. Supplied automatically by the compiler.</param>
    /// <param name="memberName">The caller's member name. Supplied automatically by the compiler.</param>
    /// <returns>A new Error instance representing a not found error.</returns>
    public static Error NotFound(
        string code = "General.NotFound",
        string description = "A 'Not Found' error has occurred.",
        Dictionary<string, object>? metadata = null,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) =>
        new(code, description, ErrorType.NotFound, metadata, new(filePath, lineNumber, memberName));

    /// <summary>
    /// Creates an unauthorized error.
    /// </summary>
    /// <param name="code">The error code. Defaults to "General.Unauthorized".</param>
    /// <param name="description">The error description. Defaults to "An 'Unauthorized' error has occurred."</param>
    /// <param name="metadata">Optional metadata associated with the error.</param>
    /// <param name="filePath">The caller's source file path. Supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller's source line number. Supplied automatically by the compiler.</param>
    /// <param name="memberName">The caller's member name. Supplied automatically by the compiler.</param>
    /// <returns>A new Error instance representing an unauthorized error.</returns>
    public static Error Unauthorized(
        string code = "General.Unauthorized",
        string description = "An 'Unauthorized' error has occurred.",
        Dictionary<string, object>? metadata = null,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) =>
        new(code, description, ErrorType.Unauthorized, metadata, new(filePath, lineNumber, memberName));

    /// <summary>
    /// Creates a forbidden error.
    /// </summary>
    /// <param name="code">The error code. Defaults to "General.Forbidden".</param>
    /// <param name="description">The error description. Defaults to "A 'Forbidden' error has occurred."</param>
    /// <param name="metadata">Optional metadata associated with the error.</param>
    /// <param name="filePath">The caller's source file path. Supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller's source line number. Supplied automatically by the compiler.</param>
    /// <param name="memberName">The caller's member name. Supplied automatically by the compiler.</param>
    /// <returns>A new Error instance representing a forbidden error.</returns>
    public static Error Forbidden(
        string code = "General.Forbidden",
        string description = "A 'Forbidden' error has occurred.",
        Dictionary<string, object>? metadata = null,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = ""
    ) =>
        new(code, description, ErrorType.Forbidden, metadata, new(filePath, lineNumber, memberName));

    /// <summary>
    /// Determines whether the current Error is equal to another Error.
    /// </summary>
    /// <param name="other">The Error to compare with the current Error.</param>
    /// <returns>true if the specified Error is equal to the current Error; otherwise, false.</returns>
    public bool Equals(Error other)
    {
        if (Type != other.Type ||
            Code != other.Code ||
            Description != other.Description)
        {
            return false;
        }

        if (Metadata is null)
        {
            return other.Metadata is null;
        }

        return other.Metadata is not null && CompareMetadata(Metadata, other.Metadata);
    }

    /// <summary>
    /// Returns a hash code for the current Error instance.
    /// </summary>
    /// <returns>A hash code for the current Error instance.</returns>
    public override int GetHashCode() => Metadata is null ? HashCode.Combine(Code, Description, Type) : ComposeHashCode();

    /// <summary>
    /// Returns a string representation of the current Error instance.
    /// </summary>
    /// <returns>A string containing the error type, code, and description.</returns>
    public override string ToString() => $"[{Type}] {Code}: {Description}";

    internal string ToDiagnosticString() => Origin == default ? ToString() : $"{this} at {Origin}";

    private int ComposeHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(Code);
        hashCode.Add(Description);
        hashCode.Add(Type);

        // Metadata equality ignores entry order, so combine the entry hashes order-independently.
        var metadataHashCode = 0;
        foreach (var keyValuePair in Metadata!)
            metadataHashCode += HashCode.Combine(keyValuePair.Key, keyValuePair.Value);

        hashCode.Add(metadataHashCode);

        return hashCode.ToHashCode();
    }

    private static bool CompareMetadata(IReadOnlyDictionary<string, object> metadata, IReadOnlyDictionary<string, object> otherMetadata)
    {
        if (ReferenceEquals(metadata, otherMetadata))
            return true;

        if (metadata.Count != otherMetadata.Count)
            return false;

        foreach (var keyValuePair in metadata)
            if (!otherMetadata.TryGetValue(keyValuePair.Key, out var otherValue) || !Equals(keyValuePair.Value, otherValue))
                return false;

        return true;
    }
}
