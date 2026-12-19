using Xunit.Sdk;

namespace SecureHive.ErrorOr.Xunit;

/// <summary>
/// Provides extension methods for ErrorOr results to support xUnit testing scenarios.
/// </summary>
public static class ErrorOrExtensions
{
    /// <summary>
    /// Throws an <see cref="XunitException"/> if the <see cref="ErrorOr{TValue}"/> contains errors.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <exception cref="XunitException">Thrown when the ErrorOr contains one or more errors.</exception>
    public static void ThrowIfErrorResult<TValue>(this ErrorOr<TValue> errorOr) =>
        ThrowIfErrorResult<ErrorOr<TValue>>(errorOr);

    /// <summary>
    /// Throws an <see cref="XunitException"/> if the ErrorOr result contains errors.
    /// Works for <see cref="ErrorOr{TValue}"/> and all multi-value ErrorOr types.
    /// </summary>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <exception cref="XunitException">Thrown when the ErrorOr contains one or more errors.</exception>
    public static void ThrowIfErrorResult<TErrorOr>(this TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        // ArgumentNullException.ThrowIfNull(object) would box a struct result. `errorOr is null` alone also boxes in
        // unoptimized (Debug or tier-0) code, so value types skip the check.
        if (!typeof(TErrorOr).IsValueType && errorOr is null)
            throw new ArgumentNullException(nameof(errorOr));

        if (!errorOr.IsError || errorOr.Errors is not { } errors)
            return;

        var errorMessages = errors
            .Select((e, i) =>
                {
                    var metadataStr = e.Metadata is not null
                        ? $" {{ {string.Join(", ", e.Metadata.Select(m => $"{m.Key}: {m.Value}"))} }}"
                        : string.Empty;

                    return $"  {i + 1}. {e}{metadataStr}";
                }
            )
            .ToList();

        throw new XunitException(
            $"ErrorOr contained errors (Count: {errors.Count}):{Environment.NewLine}" +
            string.Join(Environment.NewLine, errorMessages)
        );
    }
}
