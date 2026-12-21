using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace SecureHive.ErrorOr;

/// <summary>
/// Represents a discriminated union of a value of type <typeparamref name="TValue"/> or one or more errors.
/// </summary>
/// <remarks>
/// The type is a C# union, so it supports exhaustive, allocation-free pattern matching:
/// <code>
/// var text = result switch
/// {
///     User user =&gt; user.Name,
///     IReadOnlyList&lt;Error&gt; errors =&gt; errors[0].Description,
/// };
/// </code>
/// A <see langword="default"/> instance of a reference type <typeparamref name="TValue"/> matches the <see langword="null"/> pattern.
/// In JSON a result is written as <c>{"value": ...}</c> or <c>{"errors": [...]}</c>.
/// </remarks>
/// <typeparam name="TValue">The type of the value when the operation is successful.</typeparam>
[Union]
[JsonConverter(typeof(ErrorOrJsonConverter<>))]
public readonly record struct ErrorOr<TValue> : IErrorOr<TValue>, ErrorOr<TValue>.IUnionMembers, IUnion
{
    private const string TypeName = "ErrorOr<TValue>";

    private readonly TValue? _value;
    private readonly Error[]? _errors;

    /// <summary>
    /// Describes the union cases of <see cref="ErrorOr{TValue}"/> to the C# compiler.
    /// The members are implemented explicitly so pattern matching never boxes the value.
    /// Use the <see cref="ErrorOr{TValue}"/> factory methods or implicit conversions instead of calling these members directly.
    /// </summary>
    public interface IUnionMembers
    {
        /// <summary>
        /// Gets the contained value or error list as an object. Only used as a fallback by the compiler; boxes value types.
        /// </summary>
        object? Value { get; }

        /// <summary>
        /// Gets a value indicating whether the instance contains a value or errors.
        /// </summary>
        bool HasValue { get; }

        /// <summary>
        /// Gets the success value without boxing.
        /// </summary>
        /// <param name="value">The success value, if present.</param>
        /// <returns><see langword="true"/> when the instance contains a success value.</returns>
        bool TryGetValue([MaybeNullWhen(false)] out TValue value);

        /// <summary>
        /// Gets the errors without boxing.
        /// </summary>
        /// <param name="value">The errors, if present.</param>
        /// <returns><see langword="true"/> when the instance contains errors.</returns>
        bool TryGetValue([MaybeNullWhen(false)] out IReadOnlyList<Error> value);

        /// <summary>
        /// Creates a successful result. Used by the compiler for union conversions.
        /// </summary>
        /// <param name="value">The success value.</param>
        /// <returns>A successful result.</returns>
        static ErrorOr<TValue> Create(TValue value) => new(value);

        /// <summary>
        /// Creates a failed result. Used by the compiler for union conversions.
        /// </summary>
        /// <param name="errors">The errors. An array is stored without copying; other lists are copied.</param>
        /// <returns>A failed result.</returns>
        static ErrorOr<TValue> Create(IReadOnlyList<Error> errors) => new(ErrorOrCore.ToErrorArray(errors, TypeName));
    }

    /// <summary>
    /// Creates a successful result containing the specified value.
    /// </summary>
    /// <param name="value">The value to store in the successful result.</param>
    /// <returns>A new instance of <see cref="ErrorOr{TValue}"/> representing a successful operation.</returns>
    public static ErrorOr<TValue> Success(TValue value) => new(value);

    /// <summary>
    /// Creates a failure result containing the specified error.
    /// </summary>
    /// <param name="error">The error that caused the failure.</param>
    /// <returns>A new instance of <see cref="ErrorOr{TValue}"/> representing a failed operation.</returns>
    public static ErrorOr<TValue> Failure(Error error) => new(error);

    /// <summary>
    /// Creates a failure result containing the specified array of errors.
    /// </summary>
    /// <param name="errors">The array of errors that caused the failure.</param>
    /// <returns>A new instance of <see cref="ErrorOr{TValue}"/> representing a failed operation.</returns>
    public static ErrorOr<TValue> Failure(Error[] errors) => new(errors);

    private ErrorOr(Error error)
    {
        _errors = [error];
        _value = default;
    }

    private ErrorOr(Error[] errors)
    {
        _errors = ErrorOrCore.ValidateErrors(errors, TypeName);
        _value = default;
    }

    private ErrorOr(TValue value)
    {
        ArgumentNullException.ThrowIfNull(value);

        _value = value;
        _errors = null;
    }

    /// <summary>
    /// Gets a value indicating whether the result represents an error.
    /// </summary>
    [MemberNotNullWhen(true, nameof(_errors))]
    [MemberNotNullWhen(false, nameof(_value))]
    public bool IsError => _errors is not null;

    /// <summary>
    /// Gets the list of errors when the operation failed.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when accessing Errors on a successful result.</exception>
    public IReadOnlyList<Error> Errors =>
        IsError
            ? _errors
            : ErrorOrCore.ThrowInvalidOperation<IReadOnlyList<Error>>(ErrorOrCore.ErrorsNotAvailableMessage);

    /// <summary>
    /// Gets the result value when the operation was successful.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when accessing Value on a failed result.</exception>
    public TValue Value =>
        IsError
            ? ErrorOrCore.ThrowValueNotAvailable<TValue>(_errors)
            : _value;

    /// <summary>
    /// Gets the first error when the operation failed.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when accessing FirstError on a successful result.</exception>
    public Error FirstError =>
        IsError
            ? _errors[0]
            : ErrorOrCore.ThrowInvalidOperation<Error>(ErrorOrCore.FirstErrorNotAvailableMessage);

    /// <summary>
    /// Implicitly converts a value to a successful <see cref="ErrorOr{TValue}"/> result.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    public static implicit operator ErrorOr<TValue>(TValue value) => Success(value);

    /// <summary>
    /// Implicitly converts an error to a failed <see cref="ErrorOr{TValue}"/> result.
    /// </summary>
    /// <param name="error">The error to convert.</param>
    public static implicit operator ErrorOr<TValue>(Error error) => Failure(error);

    /// <summary>
    /// Implicitly converts a list of errors to a failed <see cref="ErrorOr{TValue}"/> result.
    /// </summary>
    /// <param name="errors">The list of errors to convert.</param>
    /// <exception cref="ArgumentNullException">Thrown when errors is null.</exception>
    public static implicit operator ErrorOr<TValue>(List<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        return Failure(errors.ToArray());
    }

    /// <summary>
    /// Implicitly converts an array of errors to a failed <see cref="ErrorOr{TValue}"/> result.
    /// </summary>
    /// <param name="errors">The array of errors to convert.</param>
    /// <exception cref="ArgumentNullException">Thrown when errors is null.</exception>
    public static implicit operator ErrorOr<TValue>(Error[] errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        return Failure(errors);
    }

    /// <summary>
    /// Determines whether the current ErrorOr is equal to another ErrorOr.
    /// For successful results, compares the values using the default equality comparer.
    /// For error results, compares the error arrays for equality.
    /// </summary>
    /// <param name="other">The ErrorOr to compare with the current ErrorOr.</param>
    /// <returns>true if the specified ErrorOr is equal to the current ErrorOr; otherwise, false.</returns>
    public bool Equals(ErrorOr<TValue> other)
    {
        if (!IsError)
            return !other.IsError && EqualityComparer<TValue>.Default.Equals(_value, other._value);

        return other.IsError && ErrorOrCore.ErrorsEqual(_errors, other._errors);
    }

    /// <summary>
    /// Returns a hash code for the current ErrorOr instance.
    /// For successful results, returns the hash code of the value.
    /// For error results, combines the hash codes of all errors.
    /// </summary>
    /// <returns>A hash code for the current ErrorOr instance.</returns>
    public override int GetHashCode()
    {
        return IsError
            ? ErrorOrCore.GetErrorsHashCode(_errors)
            : EqualityComparer<TValue>.Default.GetHashCode(_value);
    }

    /// <summary>
    /// Returns a string representation of the result without throwing for either state.
    /// </summary>
    /// <returns>The value or the errors formatted for diagnostics.</returns>
    public override string ToString() =>
        IsError ? ErrorOrCore.FormatErrors(_errors) : $"ErrorOr {{ Value = {_value} }}";

    /// <summary>
    /// Adds error information to the current activity if the result represents an error.
    /// Each error is added as an event with type, code, description, and creation location.
    /// Source locations are also available as error.origin.file, error.origin.line, and error.origin.member event tags.
    /// </summary>
    public void AddToActivity()
    {
        if (IsError)
            ErrorOrCore.AddToActivity(_errors);
    }

    /// <summary>
    /// Sets the current activity status to Error and adds error information if the result represents an error.
    /// This method combines adding error events to the activity and setting its status.
    /// </summary>
    public void FailIfError()
    {
        if (IsError)
            ErrorOrCore.FailIfError(_errors);
    }

    /// <summary>
    /// Throws an <see cref="ErrorOrException"/> when the result contains one or more errors.
    /// </summary>
    /// <exception cref="ErrorOrException">Thrown when the result contains one or more errors.</exception>
    public void ThrowIfError()
    {
        if (IsError)
            ErrorOrCore.ThrowErrorOrException(_errors);
    }

    /// <summary>
    /// Throws an <see cref="ErrorOrException"/> when the result contains one or more errors and the caller is compiled in debug mode.
    /// </summary>
    /// <exception cref="ErrorOrException">Thrown when the result contains one or more errors and the call site is compiled in debug mode.</exception>
    [Conditional("DEBUG")]
    public void ThrowOnlyInDebug()
    {
        if (IsError)
            ErrorOrCore.ThrowErrorOrException(_errors);
    }

    /// <summary>
    /// Matches the result to one of two possible outcomes by providing functions to handle both success and error cases.
    /// </summary>
    /// <typeparam name="TNextValue">The type of the value returned by the match operation.</typeparam>
    /// <param name="onValue">A function to execute when the result is successful, receiving the value and returning a new value.</param>
    /// <param name="onError">A function to execute when the result contains errors, receiving the list of errors and returning a new value.</param>
    /// <returns>The result of executing either <paramref name="onValue"/> or <paramref name="onError"/> depending on the state.</returns>
    public TNextValue Match<TNextValue>(Func<TValue, TNextValue> onValue, Func<IReadOnlyList<Error>, TNextValue> onError) =>
        IsError ? onError(_errors) : onValue(_value);

    internal Error[]? ErrorArray => _errors;

    internal TValue? RawValue => _value;

    object? IUnionMembers.Value => IsError ? _errors : _value;

    object? IUnion.Value => IsError ? _errors : _value;

    bool IUnionMembers.HasValue => IsError || HasSuccessValue;

    bool IUnionMembers.TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        value = _value;
        return !IsError && HasSuccessValue;
    }

    // Value types always hold a value. Checking IsValueType first keeps the null check from boxing
    // the value when the JIT does not optimize (Debug builds); in Release it is a JIT-time constant.
    internal bool HasSuccessValue => typeof(TValue).IsValueType || _value is not null;

    bool IUnionMembers.TryGetValue([MaybeNullWhen(false)] out IReadOnlyList<Error> value)
    {
        value = _errors;
        return IsError;
    }
}
