namespace SecureHive.ErrorOr;

/// <summary>
/// Represents a successful operation result.
/// </summary>
public readonly record struct Success;

/// <summary>
/// Represents a successful creation operation result.
/// </summary>
public readonly record struct Created;

/// <summary>
/// Represents a successful deletion operation result.
/// </summary>
public readonly record struct Deleted;

/// <summary>
/// Represents a successful update operation result.
/// </summary>
public readonly record struct Updated;

/// <summary>
/// Provides static members for creating common operation results.
/// </summary>
public static class Result
{
    /// <summary>
    /// Gets a Success result.
    /// </summary>
    public static Success Success => default;

    /// <summary>
    /// Gets a Created result.
    /// </summary>
    public static Created Created => default;

    /// <summary>
    /// Gets a Deleted result.
    /// </summary>
    public static Deleted Deleted => default;

    /// <summary>
    /// Gets a Updated result.
    /// </summary>
    public static Updated Updated => default;
}
