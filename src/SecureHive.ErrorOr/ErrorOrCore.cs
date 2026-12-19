using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace SecureHive.ErrorOr;

/// <summary>
/// Shared, allocation-aware implementation used by all ErrorOr result types.
/// Throw helpers are kept out of line so the hot success paths of the callers stay small and inlineable.
/// </summary>
internal static class ErrorOrCore
{
    internal const string ErrorsNotAvailableMessage =
        "The Errors property cannot be accessed when no errors have been recorded.";

    internal const string FirstErrorNotAvailableMessage =
        "The FirstError property cannot be accessed when no errors have been recorded.";

    internal const string NotInitializedMessage =
        "The ErrorOr instance is not initialized. It was created with 'default' instead of a value or errors.";

    internal static Error[] ValidateErrors(Error[] errors, string typeName)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Length == 0)
            ThrowEmptyErrors(typeName);

        return errors;
    }

    /// <summary>
    /// Returns the errors as an array, reusing the instance when it already is one.
    /// </summary>
    internal static Error[] ToErrorArray(IReadOnlyList<Error> errors, string typeName)
    {
        ArgumentNullException.ThrowIfNull(errors);

        return ValidateErrors(errors as Error[] ?? [.. errors], typeName);
    }

    internal static bool ErrorsEqual(Error[] errors1, Error[] errors2)
    {
        if (ReferenceEquals(errors1, errors2))
            return true;

        if (errors1.Length != errors2.Length)
            return false;

        for (var i = 0; i < errors1.Length; i++)
            if (!errors1[i].Equals(errors2[i]))
                return false;

        return true;
    }

    internal static int GetErrorsHashCode(Error[] errors)
    {
        var hashCode = new HashCode();

        for (var i = 0; i < errors.Length; i++)
            hashCode.Add(errors[i]);

        return hashCode.ToHashCode();
    }

    internal static void AddToActivity(Error[] errors)
    {
        var activity = Activity.Current;
        if (activity is null)
            return;

        foreach (var error in errors)
        {
            ActivityTagsCollection? tags = null;
            if (error.Origin != default)
            {
                tags = new()
                {
                    { "error.origin.file", error.Origin.FilePath },
                    { "error.origin.line", error.Origin.LineNumber },
                    { "error.origin.member", error.Origin.MemberName },
                };
            }

            activity.AddEvent(new(error.ToDiagnosticString(), tags: tags));
        }
    }

    internal static void FailIfError(Error[] errors)
    {
        AddToActivity(errors);

        Activity.Current?.SetStatus(ActivityStatusCode.Error, errors[0].ToDiagnosticString());
    }

    internal static string FormatErrors(Error[] errors) =>
        $"ErrorOr {{ Errors = [{string.Join(", ", errors)}] }}";

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void ThrowErrorOrException(Error[] errors) => throw new ErrorOrException(errors);

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static T ThrowInvalidOperation<T>(string message) => throw new InvalidOperationException(message);

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static T ThrowValueNotAvailable<T>(Error[] errors) =>
        throw new InvalidOperationException(
            $"The Value property cannot be accessed when errors have been recorded.{Environment.NewLine}{ErrorOrException.CreateMessage(errors)}"
        );

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowEmptyErrors(string typeName) =>
        throw new ArgumentException(
            $"Cannot create an {typeName} from an empty collection of errors.",
            "errors"
        );
}
