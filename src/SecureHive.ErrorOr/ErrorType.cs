using System.Text.Json.Serialization;

namespace SecureHive.ErrorOr;

/// <summary>
/// Represents different types of errors that can occur in the system.
/// Serialized to JSON by name (for example <c>"NotFound"</c>), so reordering members does not change the wire format.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ErrorType>))]
public enum ErrorType
{
    /// <summary>
    /// Represents a general failure in the system.
    /// </summary>
    Failure,

    /// <summary>
    /// Represents an unexpected error that occurred during execution.
    /// </summary>
    Unexpected,

    /// <summary>
    /// Represents a validation error when input data is invalid.
    /// </summary>
    Validation,

    /// <summary>
    /// Represents a conflict error when the requested operation conflicts with the current state.
    /// </summary>
    Conflict,

    /// <summary>
    /// Represents a not found error when the requested resource doesn't exist.
    /// </summary>
    NotFound,

    /// <summary>
    /// Represents an unauthorized error when authentication is required but not provided.
    /// </summary>
    Unauthorized,

    /// <summary>
    /// Represents a forbidden error when the authenticated user doesn't have sufficient permissions.
    /// </summary>
    Forbidden,
}
