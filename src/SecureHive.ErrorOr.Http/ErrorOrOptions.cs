namespace SecureHive.ErrorOr.Http;

/// <summary>
/// Provides global configuration for ErrorOr HTTP problem details handling.
/// </summary>
public static class ErrorOrOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether errors are written to the current activity.
    /// </summary>
    public static bool ActivityErrorLoggingEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the current activity property name used for formatted ErrorOr errors.
    /// </summary>
    public static string ActivityErrorsPropertyName
    {
        get;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);

            field = value;
        }
    } = "secure-hive.errors";
}
