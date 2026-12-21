namespace SecureHive.ErrorOr;

/// <summary>
/// Represents the compiler-provided source location of an error without capturing a runtime stack trace.
/// A default instance has no source information.
/// </summary>
/// <param name="FilePath">The source file path at compile time.</param>
/// <param name="LineNumber">The source line number.</param>
/// <param name="MemberName">The name of the calling member.</param>
public readonly record struct ErrorOrigin(string? FilePath, int LineNumber, string? MemberName)
{
    /// <summary>
    /// Formats the source location for diagnostics. Formatting occurs only when this method is called.
    /// </summary>
    public override string ToString() => $"{FilePath}:{LineNumber} in {MemberName}";
}
