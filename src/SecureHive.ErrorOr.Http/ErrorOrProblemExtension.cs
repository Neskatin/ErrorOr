using System.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace SecureHive.ErrorOr.Http;

/// <summary>
/// Provides extension methods for handling ErrorOr results in HTTP responses.
/// </summary>
public static class ErrorOrProblemExtension
{
    /// <summary>The key for the trace identifier in problem details.</summary>
    private const string TraceId = "traceId";

    /// <summary>The key for the errors collection in problem details.</summary>
    private const string Errors = "errors";

    /// <summary>The key for the error code in problem details.</summary>
    private const string ErrorCode = "errorCode";

    private static readonly int[] _errorStatusCodes = new int[Enum.GetValues<ErrorType>().Length];

    static ErrorOrProblemExtension()
    {
        // Default value for any uninitialized or out-of-range indices
        for (var i = 0; i < _errorStatusCodes.Length; i++)
        {
            _errorStatusCodes[i] = StatusCodes.Status500InternalServerError;
        }

        _errorStatusCodes[(int)ErrorType.Failure] = StatusCodes.Status412PreconditionFailed;
        _errorStatusCodes[(int)ErrorType.Validation] = StatusCodes.Status400BadRequest;
        _errorStatusCodes[(int)ErrorType.Conflict] = StatusCodes.Status409Conflict;
        _errorStatusCodes[(int)ErrorType.NotFound] = StatusCodes.Status404NotFound;
        _errorStatusCodes[(int)ErrorType.Unauthorized] = StatusCodes.Status401Unauthorized;
        _errorStatusCodes[(int)ErrorType.Forbidden] = StatusCodes.Status403Forbidden;
    }

    /// <summary>
    /// Matches an asynchronous ErrorOr result to produce an HTTP response.
    /// </summary>
    /// <typeparam name="TValue">The type of the success value.</typeparam>
    /// <param name="error">The task containing the ErrorOr result.</param>
    /// <param name="onValue">Optional function to handle successful results.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    public static async Task<IResult> MatchResponse<TValue>(this Task<ErrorOr<TValue>> error, Func<TValue, IResult>? onValue = null) =>
        (await error).MatchResponse(onValue);

    /// <summary>
    /// Matches an ErrorOr result to produce an HTTP response.
    /// </summary>
    /// <typeparam name="TValue">The type of the success value.</typeparam>
    /// <param name="error">The ErrorOr result.</param>
    /// <param name="onValue">Optional function to handle successful results.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    public static IResult MatchResponse<TValue>(this ErrorOr<TValue> error, Func<TValue, IResult>? onValue = null) =>
        error.Match(onValue ?? HandleSuccess, HandleFailure);

    /// <summary>
    /// Matches an asynchronous <see cref="ErrorOr{T1, T2}"/> result to produce an HTTP response.
    /// Each success case is mapped with <see cref="HandleSuccess{TValue}(TValue)"/>.
    /// </summary>
    /// <typeparam name="T1">The type of the first possible success value.</typeparam>
    /// <typeparam name="T2">The type of the second possible success value.</typeparam>
    /// <param name="result">The task containing the result.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    public static async Task<IResult> MatchResponse<T1, T2>(this Task<ErrorOr<T1, T2>> result) =>
        (await result).MatchResponse();

    /// <summary>
    /// Matches an <see cref="ErrorOr{T1, T2}"/> result to produce an HTTP response.
    /// Each success case is mapped with <see cref="HandleSuccess{TValue}(TValue)"/>.
    /// </summary>
    /// <typeparam name="T1">The type of the first possible success value.</typeparam>
    /// <typeparam name="T2">The type of the second possible success value.</typeparam>
    /// <param name="result">The result.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the result is <see langword="default"/>.</exception>
    public static IResult MatchResponse<T1, T2>(this ErrorOr<T1, T2> result) =>
        result switch
        {
            T1 value => HandleSuccess(value),
            T2 value => HandleSuccess(value),
            IReadOnlyList<Error> errors => HandleFailure(errors),
            null => throw new InvalidOperationException("The ErrorOr instance is not initialized."),
        };

    /// <summary>
    /// Matches an asynchronous <see cref="ErrorOr{T1, T2, T3}"/> result to produce an HTTP response.
    /// Each success case is mapped with <see cref="HandleSuccess{TValue}(TValue)"/>.
    /// </summary>
    /// <typeparam name="T1">The type of the first possible success value.</typeparam>
    /// <typeparam name="T2">The type of the second possible success value.</typeparam>
    /// <typeparam name="T3">The type of the third possible success value.</typeparam>
    /// <param name="result">The task containing the result.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    public static async Task<IResult> MatchResponse<T1, T2, T3>(this Task<ErrorOr<T1, T2, T3>> result) =>
        (await result).MatchResponse();

    /// <summary>
    /// Matches an <see cref="ErrorOr{T1, T2, T3}"/> result to produce an HTTP response.
    /// Each success case is mapped with <see cref="HandleSuccess{TValue}(TValue)"/>.
    /// </summary>
    /// <typeparam name="T1">The type of the first possible success value.</typeparam>
    /// <typeparam name="T2">The type of the second possible success value.</typeparam>
    /// <typeparam name="T3">The type of the third possible success value.</typeparam>
    /// <param name="result">The result.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the result is <see langword="default"/>.</exception>
    public static IResult MatchResponse<T1, T2, T3>(this ErrorOr<T1, T2, T3> result) =>
        result switch
        {
            T1 value => HandleSuccess(value),
            T2 value => HandleSuccess(value),
            T3 value => HandleSuccess(value),
            IReadOnlyList<Error> errors => HandleFailure(errors),
            null => throw new InvalidOperationException("The ErrorOr instance is not initialized."),
        };

    /// <summary>
    /// Matches an asynchronous <see cref="ErrorOr{T1, T2, T3, T4}"/> result to produce an HTTP response.
    /// Each success case is mapped with <see cref="HandleSuccess{TValue}(TValue)"/>.
    /// </summary>
    /// <typeparam name="T1">The type of the first possible success value.</typeparam>
    /// <typeparam name="T2">The type of the second possible success value.</typeparam>
    /// <typeparam name="T3">The type of the third possible success value.</typeparam>
    /// <typeparam name="T4">The type of the fourth possible success value.</typeparam>
    /// <param name="result">The task containing the result.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    public static async Task<IResult> MatchResponse<T1, T2, T3, T4>(this Task<ErrorOr<T1, T2, T3, T4>> result) =>
        (await result).MatchResponse();

    /// <summary>
    /// Matches an <see cref="ErrorOr{T1, T2, T3, T4}"/> result to produce an HTTP response.
    /// Each success case is mapped with <see cref="HandleSuccess{TValue}(TValue)"/>.
    /// </summary>
    /// <typeparam name="T1">The type of the first possible success value.</typeparam>
    /// <typeparam name="T2">The type of the second possible success value.</typeparam>
    /// <typeparam name="T3">The type of the third possible success value.</typeparam>
    /// <typeparam name="T4">The type of the fourth possible success value.</typeparam>
    /// <param name="result">The result.</param>
    /// <returns>An HTTP result representing either success or failure.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the result is <see langword="default"/>.</exception>
    public static IResult MatchResponse<T1, T2, T3, T4>(this ErrorOr<T1, T2, T3, T4> result) =>
        result switch
        {
            T1 value => HandleSuccess(value),
            T2 value => HandleSuccess(value),
            T3 value => HandleSuccess(value),
            T4 value => HandleSuccess(value),
            IReadOnlyList<Error> errors => HandleFailure(errors),
            null => throw new InvalidOperationException("The ErrorOr instance is not initialized."),
        };

    /// <summary>
    /// Handles successful results by converting them to appropriate HTTP responses.
    /// </summary>
    /// <typeparam name="TValue">The type of the success value.</typeparam>
    /// <param name="value">The success value to handle.</param>
    /// <returns>An HTTP result representing the success.</returns>
    public static IResult HandleSuccess<TValue>(TValue value)
    {
        // typeof checks on value types are JIT-time constants, so only the matching branch is compiled
        // and the result marker structs are never boxed.
        if (typeof(TValue) == typeof(Success) || typeof(TValue) == typeof(Updated))
            return TypedResults.Ok();

        if (typeof(TValue) == typeof(Created))
            return TypedResults.Created();

        if (typeof(TValue) == typeof(Deleted))
            return TypedResults.NoContent();

        return TypedResults.Ok(value);
    }

    /// <summary>
    /// Converts a single error to an HTTP problem details response.
    /// </summary>
    /// <param name="error">The error to convert.</param>
    /// <returns>An HTTP result containing problem details.</returns>
    public static IResult HandleFailure(this Error error) => HandleFailure([error]);

    /// <summary>
    /// Converts a list of errors to an HTTP problem details response.
    /// </summary>
    /// <param name="errors">The list of errors to convert.</param>
    /// <returns>An HTTP result containing problem details for the first error.</returns>
    public static IResult HandleFailure(IReadOnlyList<Error> errors)
    {
        var firstError = errors[0];
        var errorTypeIndex = (int)firstError.Type;
        var errorTypeName = Enum.GetName(firstError.Type);

        if (ErrorOrOptions.ActivityErrorLoggingEnabled)
        {
            Activity.Current?.SetTag(
                ErrorOrOptions.ActivityErrorsPropertyName,
                string.Join(Environment.NewLine, errors.Select(x => x.Origin == default ? x.ToString() : $"{x} at {x.Origin}"))
            );
        }

        return TypedResults.Problem(
            new()
            {
                Title = firstError.Code,
                Detail = firstError.Description,
                Type = errorTypeName,
                Status = errorTypeIndex >= 0 && errorTypeIndex < _errorStatusCodes.Length
                    ? _errorStatusCodes[errorTypeIndex]
                    : StatusCodes.Status500InternalServerError,
                Extensions = new Dictionary<string, object?>
                {
                    { TraceId, Activity.Current?.TraceId },
                    { ErrorCode, firstError.Code },
                    { Errors, errors },
                },
            }
        );
    }
}
