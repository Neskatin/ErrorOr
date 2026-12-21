using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace SecureHive.ErrorOr;

/// <summary>
/// Represents a discriminated union of one of four possible values or one or more errors.
/// </summary>
/// <remarks>
/// The type is a C# union, so it supports exhaustive, allocation-free pattern matching:
/// <code>
/// var text = result switch
/// {
///     T1 value =&gt; ...,
///     T2 value =&gt; ...,
///     T3 value =&gt; ...,
///     T4 value =&gt; ...,
///     IReadOnlyList&lt;Error&gt; errors =&gt; ...,
/// };
/// </code>
/// Each value is stored in its own field, so value types are never boxed. The struct is as large as all success types
/// together, and it is copied on every return and kept in async state machines, so prefer reference types or small
/// structs as success types.
/// A <see langword="default"/> instance contains neither a value nor errors and matches the <see langword="null"/> pattern.
/// In JSON a result is written as <c>{"value1": ...}</c> (named after the case position) or <c>{"errors": [...]}</c>.
/// </remarks>
/// <typeparam name="T1">The type of the first possible success value.</typeparam>
/// <typeparam name="T2">The type of the second possible success value.</typeparam>
/// <typeparam name="T3">The type of the third possible success value.</typeparam>
/// <typeparam name="T4">The type of the fourth possible success value.</typeparam>
[Union]
[JsonConverter(typeof(ErrorOrJsonConverter<,,,>))]
public readonly record struct ErrorOr<T1, T2, T3, T4> : IErrorOr, ErrorOr<T1, T2, T3, T4>.IUnionMembers, IUnion
{
    private const string TypeName = "ErrorOr<T1, T2, T3, T4>";

    private readonly T1? _value1;
    private readonly T2? _value2;
    private readonly T3? _value3;
    private readonly T4? _value4;
    private readonly Error[]? _errors;

    // 0 = errors or default instance, 1..N = index of the contained value.
    private readonly byte _index;

    /// <summary>
    /// Describes the union cases of <see cref="ErrorOr{T1, T2, T3, T4}"/> to the C# compiler.
    /// The members are implemented explicitly so pattern matching never boxes the value.
    /// Use the <see cref="ErrorOr{T1, T2, T3, T4}"/> factory methods or implicit conversions instead of calling these members directly.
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
        /// Gets the first success value without boxing.
        /// </summary>
        /// <param name="value">The value, if present.</param>
        /// <returns><see langword="true"/> when the instance contains a <typeparamref name="T1"/> value.</returns>
        bool TryGetValue([MaybeNullWhen(false)] out T1 value);

        /// <summary>
        /// Gets the second success value without boxing.
        /// </summary>
        /// <param name="value">The value, if present.</param>
        /// <returns><see langword="true"/> when the instance contains a <typeparamref name="T2"/> value.</returns>
        bool TryGetValue([MaybeNullWhen(false)] out T2 value);

        /// <summary>
        /// Gets the third success value without boxing.
        /// </summary>
        /// <param name="value">The value, if present.</param>
        /// <returns><see langword="true"/> when the instance contains a <typeparamref name="T3"/> value.</returns>
        bool TryGetValue([MaybeNullWhen(false)] out T3 value);

        /// <summary>
        /// Gets the fourth success value without boxing.
        /// </summary>
        /// <param name="value">The value, if present.</param>
        /// <returns><see langword="true"/> when the instance contains a <typeparamref name="T4"/> value.</returns>
        bool TryGetValue([MaybeNullWhen(false)] out T4 value);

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
        static ErrorOr<T1, T2, T3, T4> Create(T1 value) => Success(value);

        /// <summary>
        /// Creates a successful result. Used by the compiler for union conversions.
        /// </summary>
        /// <param name="value">The success value.</param>
        /// <returns>A successful result.</returns>
        static ErrorOr<T1, T2, T3, T4> Create(T2 value) => Success(value);

        /// <summary>
        /// Creates a successful result. Used by the compiler for union conversions.
        /// </summary>
        /// <param name="value">The success value.</param>
        /// <returns>A successful result.</returns>
        static ErrorOr<T1, T2, T3, T4> Create(T3 value) => Success(value);

        /// <summary>
        /// Creates a successful result. Used by the compiler for union conversions.
        /// </summary>
        /// <param name="value">The success value.</param>
        /// <returns>A successful result.</returns>
        static ErrorOr<T1, T2, T3, T4> Create(T4 value) => Success(value);

        /// <summary>
        /// Creates a failed result. Used by the compiler for union conversions.
        /// </summary>
        /// <param name="errors">The errors. An array is stored without copying; other lists are copied.</param>
        /// <returns>A failed result.</returns>
        static ErrorOr<T1, T2, T3, T4> Create(IReadOnlyList<Error> errors) => new(ErrorOrCore.ToErrorArray(errors, TypeName));
    }

    private ErrorOr(byte index, T1? value1, T2? value2, T3? value3, T4? value4)
    {
        _index = index;
        _value1 = value1;
        _value2 = value2;
        _value3 = value3;
        _value4 = value4;
        _errors = null;
    }

    private ErrorOr(Error[] errors)
    {
        _errors = ErrorOrCore.ValidateErrors(errors, TypeName);
        _index = 0;
        _value1 = default;
        _value2 = default;
        _value3 = default;
        _value4 = default;
    }

    /// <summary>
    /// Creates a successful result containing a <typeparamref name="T1"/> value.
    /// </summary>
    /// <param name="value">The value to store in the successful result.</param>
    /// <returns>A new instance of <see cref="ErrorOr{T1, T2, T3, T4}"/> representing a successful operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is null.</exception>
    public static ErrorOr<T1, T2, T3, T4> Success(T1 value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(1, value, default, default, default);
    }

    /// <summary>
    /// Creates a successful result containing a <typeparamref name="T2"/> value.
    /// </summary>
    /// <param name="value">The value to store in the successful result.</param>
    /// <returns>A new instance of <see cref="ErrorOr{T1, T2, T3, T4}"/> representing a successful operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is null.</exception>
    public static ErrorOr<T1, T2, T3, T4> Success(T2 value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(2, default, value, default, default);
    }

    /// <summary>
    /// Creates a successful result containing a <typeparamref name="T3"/> value.
    /// </summary>
    /// <param name="value">The value to store in the successful result.</param>
    /// <returns>A new instance of <see cref="ErrorOr{T1, T2, T3, T4}"/> representing a successful operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is null.</exception>
    public static ErrorOr<T1, T2, T3, T4> Success(T3 value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(3, default, default, value, default);
    }

    /// <summary>
    /// Creates a successful result containing a <typeparamref name="T4"/> value.
    /// </summary>
    /// <param name="value">The value to store in the successful result.</param>
    /// <returns>A new instance of <see cref="ErrorOr{T1, T2, T3, T4}"/> representing a successful operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is null.</exception>
    public static ErrorOr<T1, T2, T3, T4> Success(T4 value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new(4, default, default, default, value);
    }

    /// <summary>
    /// Creates a failure result containing the specified error.
    /// </summary>
    /// <param name="error">The error that caused the failure.</param>
    /// <returns>A new instance of <see cref="ErrorOr{T1, T2, T3, T4}"/> representing a failed operation.</returns>
    public static ErrorOr<T1, T2, T3, T4> Failure(Error error) => new([error]);

    /// <summary>
    /// Creates a failure result containing the specified array of errors.
    /// </summary>
    /// <param name="errors">The array of errors that caused the failure.</param>
    /// <returns>A new instance of <see cref="ErrorOr{T1, T2, T3, T4}"/> representing a failed operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="errors"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="errors"/> is empty.</exception>
    public static ErrorOr<T1, T2, T3, T4> Failure(Error[] errors) => new(errors);

    /// <summary>
    /// Gets a value indicating whether the result represents an error.
    /// </summary>
    [MemberNotNullWhen(true, nameof(_errors))]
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
    /// Gets the first error when the operation failed.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when accessing FirstError on a successful result.</exception>
    public Error FirstError =>
        IsError
            ? _errors[0]
            : ErrorOrCore.ThrowInvalidOperation<Error>(ErrorOrCore.FirstErrorNotAvailableMessage);

    /// <summary>
    /// Implicitly converts a <typeparamref name="T1"/> value to a successful <see cref="ErrorOr{T1, T2, T3, T4}"/> result.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    public static implicit operator ErrorOr<T1, T2, T3, T4>(T1 value) => Success(value);

    /// <summary>
    /// Implicitly converts a <typeparamref name="T2"/> value to a successful <see cref="ErrorOr{T1, T2, T3, T4}"/> result.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    public static implicit operator ErrorOr<T1, T2, T3, T4>(T2 value) => Success(value);

    /// <summary>
    /// Implicitly converts a <typeparamref name="T3"/> value to a successful <see cref="ErrorOr{T1, T2, T3, T4}"/> result.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    public static implicit operator ErrorOr<T1, T2, T3, T4>(T3 value) => Success(value);

    /// <summary>
    /// Implicitly converts a <typeparamref name="T4"/> value to a successful <see cref="ErrorOr{T1, T2, T3, T4}"/> result.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    public static implicit operator ErrorOr<T1, T2, T3, T4>(T4 value) => Success(value);

    /// <summary>
    /// Implicitly converts an error to a failed <see cref="ErrorOr{T1, T2, T3, T4}"/> result.
    /// </summary>
    /// <param name="error">The error to convert.</param>
    public static implicit operator ErrorOr<T1, T2, T3, T4>(Error error) => Failure(error);

    /// <summary>
    /// Implicitly converts a list of errors to a failed <see cref="ErrorOr{T1, T2, T3, T4}"/> result.
    /// </summary>
    /// <param name="errors">The list of errors to convert.</param>
    /// <exception cref="ArgumentNullException">Thrown when errors is null.</exception>
    public static implicit operator ErrorOr<T1, T2, T3, T4>(List<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        return Failure(errors.ToArray());
    }

    /// <summary>
    /// Implicitly converts an array of errors to a failed <see cref="ErrorOr{T1, T2, T3, T4}"/> result.
    /// </summary>
    /// <param name="errors">The array of errors to convert.</param>
    /// <exception cref="ArgumentNullException">Thrown when errors is null.</exception>
    public static implicit operator ErrorOr<T1, T2, T3, T4>(Error[] errors) => Failure(errors);

    /// <summary>
    /// Determines whether the current result is equal to another <see cref="ErrorOr{T1, T2, T3, T4}"/>.
    /// Successful results are equal when they contain the same case and equal values; failed results compare their errors.
    /// </summary>
    /// <param name="other">The result to compare with the current result.</param>
    /// <returns>true if the specified result is equal to the current result; otherwise, false.</returns>
    public bool Equals(ErrorOr<T1, T2, T3, T4> other)
    {
        if (_index != other._index)
            return false;

        return _index switch
        {
            1 => EqualityComparer<T1>.Default.Equals(_value1, other._value1),
            2 => EqualityComparer<T2>.Default.Equals(_value2, other._value2),
            3 => EqualityComparer<T3>.Default.Equals(_value3, other._value3),
            4 => EqualityComparer<T4>.Default.Equals(_value4, other._value4),
            _ => IsError ? other.IsError && ErrorOrCore.ErrorsEqual(_errors, other._errors) : !other.IsError,
        };
    }

    /// <summary>
    /// Returns a hash code for the current result.
    /// </summary>
    /// <returns>A hash code for the current result.</returns>
    public override int GetHashCode() =>
        _index switch
        {
            1 => HashCode.Combine(1, _value1),
            2 => HashCode.Combine(2, _value2),
            3 => HashCode.Combine(3, _value3),
            4 => HashCode.Combine(4, _value4),
            _ => IsError ? ErrorOrCore.GetErrorsHashCode(_errors) : 0,
        };

    /// <summary>
    /// Returns a string representation of the result without throwing for any state.
    /// </summary>
    /// <returns>The value or the errors formatted for diagnostics.</returns>
    public override string ToString() =>
        _index switch
        {
            1 => $"ErrorOr {{ Value = {_value1} }}",
            2 => $"ErrorOr {{ Value = {_value2} }}",
            3 => $"ErrorOr {{ Value = {_value3} }}",
            4 => $"ErrorOr {{ Value = {_value4} }}",
            _ => IsError ? ErrorOrCore.FormatErrors(_errors) : "ErrorOr { }",
        };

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
    /// Matches the result to one of its possible outcomes. Prefer a <see langword="switch"/> expression when the handlers do not need to be delegates.
    /// </summary>
    /// <typeparam name="TResult">The type of the value returned by the match operation.</typeparam>
    /// <param name="onValue1">A function to execute when the result contains a <typeparamref name="T1"/> value.</param>
    /// <param name="onValue2">A function to execute when the result contains a <typeparamref name="T2"/> value.</param>
    /// <param name="onValue3">A function to execute when the result contains a <typeparamref name="T3"/> value.</param>
    /// <param name="onValue4">A function to execute when the result contains a <typeparamref name="T4"/> value.</param>
    /// <param name="onError">A function to execute when the result contains errors.</param>
    /// <returns>The result of the executed function.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the instance is <see langword="default"/>.</exception>
    public TResult Match<TResult>(
        Func<T1, TResult> onValue1,
        Func<T2, TResult> onValue2,
        Func<T3, TResult> onValue3,
        Func<T4, TResult> onValue4,
        Func<IReadOnlyList<Error>, TResult> onError
    ) =>
        _index switch
        {
            1 => onValue1(_value1!),
            2 => onValue2(_value2!),
            3 => onValue3(_value3!),
            4 => onValue4(_value4!),
            _ => IsError ? onError(_errors) : ErrorOrCore.ThrowInvalidOperation<TResult>(ErrorOrCore.NotInitializedMessage),
        };

    internal byte Index => _index;

    internal Error[]? ErrorArray => _errors;

    internal T1? RawValue1 => _value1;

    internal T2? RawValue2 => _value2;

    internal T3? RawValue3 => _value3;

    internal T4? RawValue4 => _value4;

    object? IUnionMembers.Value =>
        _index switch
        {
            1 => _value1,
            2 => _value2,
            3 => _value3,
            4 => _value4,
            _ => _errors,
        };

    object? IUnion.Value =>
        _index switch
        {
            1 => _value1,
            2 => _value2,
            3 => _value3,
            4 => _value4,
            _ => _errors,
        };

    bool IUnionMembers.HasValue => _index != 0 || IsError;

    bool IUnionMembers.TryGetValue([MaybeNullWhen(false)] out T1 value)
    {
        value = _value1;
        return _index == 1;
    }

    bool IUnionMembers.TryGetValue([MaybeNullWhen(false)] out T2 value)
    {
        value = _value2;
        return _index == 2;
    }

    bool IUnionMembers.TryGetValue([MaybeNullWhen(false)] out T3 value)
    {
        value = _value3;
        return _index == 3;
    }

    bool IUnionMembers.TryGetValue([MaybeNullWhen(false)] out T4 value)
    {
        value = _value4;
        return _index == 4;
    }

    bool IUnionMembers.TryGetValue([MaybeNullWhen(false)] out IReadOnlyList<Error> value)
    {
        value = _errors;
        return IsError;
    }
}
