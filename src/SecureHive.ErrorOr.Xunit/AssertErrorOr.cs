using System.Runtime.CompilerServices;
using Xunit.Sdk;

namespace SecureHive.ErrorOr.Xunit;

public static class AssertErrorOr
{
    // ArgumentNullException.ThrowIfNull(object) would box a struct result. `value is null` alone also boxes in
    // unoptimized (Debug or tier-0) code, so value types skip the check.
    private static void ThrowIfNull<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (!typeof(T).IsValueType && value is null)
            throw new ArgumentNullException(paramName);
    }

    private static IReadOnlyList<Error> ErrorsOf<TErrorOr>(TErrorOr errorOr)
        where TErrorOr : IErrorOr =>
        errorOr.IsError ? errorOr.Errors ?? [] : [];

    private static string FormatError(Error e, int? index = null)
    {
        var metadataStr = e.Metadata is not null
            ? $" {{ {string.Join(", ", e.Metadata.Select(m => $"{m.Key}: {m.Value}"))} }}"
            : string.Empty;

        var prefix = index is not null ? $"  {index}. " : "  ";

        return $"{prefix}{e}{metadataStr}";
    }

    private static List<string> FormatErrorLines<TErrorOr>(TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        if (!errorOr.IsError)
            return ["  No errors."];

        return ErrorsOf(errorOr).Select((e, i) => FormatError(e, i + 1)).ToList();
    }

    private static string FormatBlock(string label, List<string> lines, int padToCount)
    {
        while (lines.Count < padToCount)
            lines.Add(string.Empty);

        return $"{label}:{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
    }

    private static string FormatExpectedActual<TExpected, TActual>(TExpected expected, TActual actual)
        where TExpected : IErrorOr
        where TActual : IErrorOr
    {
        var expectedLines = FormatErrorLines(expected);
        var actualLines = FormatErrorLines(actual);
        var maxLines = Math.Max(expectedLines.Count, actualLines.Count);

        return $"{FormatBlock("Expected", expectedLines, maxLines)}{Environment.NewLine}" +
               $"{FormatBlock($"Actual (Count: {ErrorsOf(actual).Count})", actualLines, maxLines)}";
    }

    private static string FormatActualOnly<TErrorOr>(TErrorOr actual)
        where TErrorOr : IErrorOr
    {
        var lines = FormatErrorLines(actual);

        return $"Actual (Count: {ErrorsOf(actual).Count}):{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
    }

    /// <summary>
    /// Asserts that the ErrorOr result contains errors.
    /// </summary>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <exception cref="XunitException">Thrown when the ErrorOr does not contain errors.</exception>
    public static void IsError<TErrorOr>(TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        ThrowIfNull(errorOr);

        if (!errorOr.IsError)
            throw new XunitException(
                "Assert.IsError() Failure: Expected ErrorOr to contain errors, but it was successful."
            );
    }

    /// <summary>
    /// Asserts that the <see cref="ErrorOr{TValue}"/> contains errors.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <exception cref="XunitException">Thrown when the ErrorOr does not contain errors.</exception>
    public static void IsError<TValue>(ErrorOr<TValue> errorOr) =>
        IsError<ErrorOr<TValue>>(errorOr);

    /// <summary>
    /// Asserts that the ErrorOr result is successful and does not contain errors.
    /// </summary>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <exception cref="XunitException">Thrown when the ErrorOr contains errors.</exception>
    public static void NotError<TErrorOr>(TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        ThrowIfNull(errorOr);

        if (errorOr.IsError)
            throw new XunitException(
                $"Assert.NotError() Failure: Expected ErrorOr to be successful, but it contained errors.{Environment.NewLine}{FormatActualOnly(errorOr)}"
            );
    }

    /// <summary>
    /// Asserts that the <see cref="ErrorOr{TValue}"/> is successful and does not contain errors.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <exception cref="XunitException">Thrown when the ErrorOr contains errors.</exception>
    public static void NotError<TValue>(ErrorOr<TValue> errorOr) =>
        NotError<ErrorOr<TValue>>(errorOr);

    /// <summary>
    /// Asserts that two ErrorOr results contain equal errors.
    /// </summary>
    /// <typeparam name="TExpected">The expected ErrorOr type. Value types are not boxed.</typeparam>
    /// <typeparam name="TActual">The actual ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="expected">The expected ErrorOr result.</param>
    /// <param name="actual">The actual ErrorOr result.</param>
    /// <exception cref="XunitException">Thrown when the errors do not match or error counts differ.</exception>
    public static void ErrorsEqual<TExpected, TActual>(TExpected expected, TActual actual)
        where TExpected : IErrorOr
        where TActual : IErrorOr
    {
        ThrowIfNull(expected);
        ThrowIfNull(actual);

        IsError(expected);
        IsError(actual);

        var expectedErrors = ErrorsOf(expected);
        var actualErrors = ErrorsOf(actual);

        if (expectedErrors.Count != actualErrors.Count)
            throw new XunitException(
                $"Assert.ErrorsEqual() Failure: Error count mismatch.{Environment.NewLine}" +
                FormatExpectedActual(expected, actual)
            );

        for (var i = 0; i < expectedErrors.Count; i++)
        {
            if (!expectedErrors[i].Equals(actualErrors[i]))
                throw new XunitException(
                    $"Assert.ErrorsEqual() Failure: Error at index {i} does not match.{Environment.NewLine}" +
                    FormatExpectedActual(expected, actual)
                );
        }
    }

    /// <summary>
    /// Asserts that two <see cref="ErrorOr{TValue}"/> instances contain equal errors.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="expected">The expected ErrorOr instance.</param>
    /// <param name="actual">The actual ErrorOr instance.</param>
    /// <exception cref="XunitException">Thrown when the errors do not match or error counts differ.</exception>
    public static void ErrorsEqual<TValue>(ErrorOr<TValue> expected, ErrorOr<TValue> actual) =>
        ErrorsEqual<ErrorOr<TValue>, ErrorOr<TValue>>(expected, actual);

    /// <summary>
    /// Asserts that the ErrorOr result contains the specified error.
    /// </summary>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <param name="expected">The expected error.</param>
    /// <exception cref="XunitException">Thrown when the expected error is not found.</exception>
    public static void ContainsError<TErrorOr>(TErrorOr errorOr, Error expected)
        where TErrorOr : IErrorOr
    {
        ThrowIfNull(errorOr);

        IsError(errorOr);

        if (!ErrorsOf(errorOr).Any(e => e.Equals(expected)))
        {
            var expectedLines = new List<string> { FormatError(expected) };
            var actualLines = FormatErrorLines(errorOr);
            var maxLines = Math.Max(expectedLines.Count, actualLines.Count);

            throw new XunitException(
                $"Assert.ContainsError() Failure: Expected error not found.{Environment.NewLine}" +
                $"{FormatBlock("Expected", expectedLines, maxLines)}{Environment.NewLine}" +
                FormatBlock($"Actual (Count: {ErrorsOf(errorOr).Count})", actualLines, maxLines)
            );
        }
    }

    /// <summary>
    /// Asserts that the <see cref="ErrorOr{TValue}"/> contains the specified error.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <param name="expected">The expected error.</param>
    /// <exception cref="XunitException">Thrown when the expected error is not found.</exception>
    public static void ContainsError<TValue>(ErrorOr<TValue> errorOr, Error expected) =>
        ContainsError<ErrorOr<TValue>>(errorOr, expected);

    /// <summary>
    /// Asserts that the ErrorOr result contains at least one error with the specified code.
    /// </summary>
    /// <param name="expected">The expected error code.</param>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <exception cref="XunitException">Thrown when no error with the matching code is found.</exception>
    public static void IsErrorCode<TErrorOr>(string expected, TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        ThrowIfNull(errorOr);

        IsError(errorOr);

        if (ErrorsOf(errorOr).All(e => e.Code != expected))
        {
            var expectedLines = new List<string> { $"  Code: {expected}" };
            var actualLines = FormatErrorLines(errorOr);
            var maxLines = Math.Max(expectedLines.Count, actualLines.Count);

            throw new XunitException(
                $"Assert.IsErrorCode() Failure: No error with matching code found.{Environment.NewLine}" +
                $"{FormatBlock("Expected", expectedLines, maxLines)}{Environment.NewLine}" +
                FormatBlock($"Actual (Count: {ErrorsOf(errorOr).Count})", actualLines, maxLines)
            );
        }
    }

    /// <summary>
    /// Asserts that the <see cref="ErrorOr{TValue}"/> contains at least one error with the specified code.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="expected">The expected error code.</param>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <exception cref="XunitException">Thrown when no error with the matching code is found.</exception>
    public static void IsErrorCode<TValue>(string expected, ErrorOr<TValue> errorOr) =>
        IsErrorCode<ErrorOr<TValue>>(expected, errorOr);

    /// <summary>
    /// Asserts that the ErrorOr result contains at least one error with the specified description.
    /// </summary>
    /// <param name="expected">The expected error description.</param>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <exception cref="XunitException">Thrown when no error with the matching description is found.</exception>
    public static void IsErrorDescription<TErrorOr>(string expected, TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        ThrowIfNull(errorOr);

        IsError(errorOr);

        if (ErrorsOf(errorOr).All(e => e.Description != expected))
        {
            var expectedLines = new List<string> { $"  Description: {expected}" };
            var actualLines = FormatErrorLines(errorOr);
            var maxLines = Math.Max(expectedLines.Count, actualLines.Count);

            throw new XunitException(
                $"Assert.IsErrorDescription() Failure: No error with matching description found.{Environment.NewLine}" +
                $"{FormatBlock("Expected", expectedLines, maxLines)}{Environment.NewLine}" +
                FormatBlock($"Actual (Count: {ErrorsOf(errorOr).Count})", actualLines, maxLines)
            );
        }
    }

    /// <summary>
    /// Asserts that the <see cref="ErrorOr{TValue}"/> contains at least one error with the specified description.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="expected">The expected error description.</param>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <exception cref="XunitException">Thrown when no error with the matching description is found.</exception>
    public static void IsErrorDescription<TValue>(string expected, ErrorOr<TValue> errorOr) =>
        IsErrorDescription<ErrorOr<TValue>>(expected, errorOr);

    /// <summary>
    /// Asserts that the ErrorOr result contains at least one error with exactly matching metadata.
    /// </summary>
    /// <param name="expected">The expected metadata dictionary.</param>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <exception cref="XunitException">Thrown when no error with exactly matching metadata is found.</exception>
    public static void IsErrorMetadata<TErrorOr>(Dictionary<string, object> expected, TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        ThrowIfNull(errorOr);

        IsError(errorOr);

        var match = ErrorsOf(errorOr).Any(e =>
            e.Metadata is not null &&
            e.Metadata.Count == expected.Count &&
            expected.All(kv => e.Metadata.TryGetValue(kv.Key, out var val) && kv.Value.Equals(val))
        );

        if (!match)
        {
            var expectedLines = new List<string>
            {
                $"  Metadata: {{ {string.Join(", ", expected.Select(kv => $"{kv.Key}: {kv.Value}"))} }}"
            };
            var actualLines = FormatErrorLines(errorOr);
            var maxLines = Math.Max(expectedLines.Count, actualLines.Count);

            throw new XunitException(
                $"Assert.IsErrorMetadata() Failure: No error with exactly matching metadata found.{Environment.NewLine}" +
                $"{FormatBlock("Expected", expectedLines, maxLines)}{Environment.NewLine}" +
                FormatBlock($"Actual (Count: {ErrorsOf(errorOr).Count})", actualLines, maxLines)
            );
        }
    }

    /// <summary>
    /// Asserts that the <see cref="ErrorOr{TValue}"/> contains at least one error with exactly matching metadata.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="expected">The expected metadata dictionary.</param>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <exception cref="XunitException">Thrown when no error with exactly matching metadata is found.</exception>
    public static void IsErrorMetadata<TValue>(Dictionary<string, object> expected, ErrorOr<TValue> errorOr) =>
        IsErrorMetadata<ErrorOr<TValue>>(expected, errorOr);

    /// <summary>
    /// Asserts that the ErrorOr result contains at least one error that contains all the expected metadata entries.
    /// </summary>
    /// <param name="expected">The expected metadata entries.</param>
    /// <typeparam name="TErrorOr">The ErrorOr type. Value types are not boxed.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <exception cref="XunitException">Thrown when no error contains all the expected metadata entries.</exception>
    public static void ContainsErrorMetadata<TErrorOr>(Dictionary<string, object> expected, TErrorOr errorOr)
        where TErrorOr : IErrorOr
    {
        ThrowIfNull(errorOr);

        IsError(errorOr);

        var match = ErrorsOf(errorOr).Any(e =>
            e.Metadata is not null &&
            expected.All(kv => e.Metadata.TryGetValue(kv.Key, out var val) && kv.Value.Equals(val))
        );

        if (!match)
        {
            var expectedLines = new List<string>
            {
                $"  Metadata: {{ {string.Join(", ", expected.Select(kv => $"{kv.Key}: {kv.Value}"))} }}"
            };
            var actualLines = FormatErrorLines(errorOr);
            var maxLines = Math.Max(expectedLines.Count, actualLines.Count);

            throw new XunitException(
                $"Assert.ContainsErrorMetadata() Failure: No error contains the expected metadata entries.{Environment.NewLine}" +
                $"{FormatBlock("Expected", expectedLines, maxLines)}{Environment.NewLine}" +
                FormatBlock($"Actual (Count: {ErrorsOf(errorOr).Count})", actualLines, maxLines)
            );
        }
    }

    /// <summary>
    /// Asserts that the <see cref="ErrorOr{TValue}"/> contains at least one error that contains all the expected metadata entries.
    /// </summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="expected">The expected metadata entries.</param>
    /// <param name="errorOr">The ErrorOr instance to check.</param>
    /// <exception cref="XunitException">Thrown when no error contains all the expected metadata entries.</exception>
    public static void ContainsErrorMetadata<TValue>(Dictionary<string, object> expected, ErrorOr<TValue> errorOr) =>
        ContainsErrorMetadata<ErrorOr<TValue>>(expected, errorOr);

    /// <summary>
    /// Asserts that the ErrorOr result is successful and holds a value of type <typeparamref name="TExpected"/>,
    /// and returns that value. Works for <see cref="ErrorOr{TValue}"/> and all multi-value ErrorOr types.
    /// </summary>
    /// <typeparam name="TExpected">The expected value type. A value of a derived type also matches.</typeparam>
    /// <param name="errorOr">The ErrorOr result to check.</param>
    /// <returns>The held value.</returns>
    /// <exception cref="XunitException">Thrown when the result contains errors, holds no value, or holds a value of another type.</exception>
    public static TExpected IsValue<TExpected>(IErrorOr errorOr)
    {
        ArgumentNullException.ThrowIfNull(errorOr);

        if (errorOr.IsError)
            throw new XunitException(
                $"Assert.IsValue() Failure: Expected ErrorOr to hold a value of type {typeof(TExpected).Name}, but it contained errors.{Environment.NewLine}{FormatActualOnly(errorOr)}"
            );

        var value = errorOr switch
        {
            IUnion union => union.Value,
            IErrorOr<TExpected> typed => typed.Value,
            _ => null,
        };

        if (value is TExpected expected)
            return expected;

        throw new XunitException(
            value is null
                ? $"Assert.IsValue() Failure: Expected ErrorOr to hold a value of type {typeof(TExpected).Name}, but it held no value."
                : $"Assert.IsValue() Failure: Expected ErrorOr to hold a value of type {typeof(TExpected).Name}, but it held a value of type {value.GetType().Name}."
        );
    }
}
