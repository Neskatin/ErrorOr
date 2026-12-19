namespace SecureHive.ErrorOr.Benchmarks;

/// <summary>
/// The alternative multi-value layout, used only for comparison: a single <see cref="object"/> field holds whichever
/// value is present. The struct stays small for any success types, but every value-type success boxes on creation.
/// </summary>
public readonly struct BoxedErrorOr<T1, T2, T3, T4>
{
    private readonly object? _value;
    private readonly Error[]? _errors;
    private readonly byte _index;

    private BoxedErrorOr(byte index, object? value)
    {
        _index = index;
        _value = value;
        _errors = null;
    }

    private BoxedErrorOr(Error[] errors)
    {
        _index = 0;
        _value = null;
        _errors = errors;
    }

    public static BoxedErrorOr<T1, T2, T3, T4> Success(T1 value) => new(1, value);

    public static BoxedErrorOr<T1, T2, T3, T4> Success(T2 value) => new(2, value);

    public static BoxedErrorOr<T1, T2, T3, T4> Success(T3 value) => new(3, value);

    public static BoxedErrorOr<T1, T2, T3, T4> Success(T4 value) => new(4, value);

    public static BoxedErrorOr<T1, T2, T3, T4> Failure(Error[] errors) => new(errors);

    public TResult Match<TResult>(
        Func<T1, TResult> onValue1,
        Func<T2, TResult> onValue2,
        Func<T3, TResult> onValue3,
        Func<T4, TResult> onValue4,
        Func<IReadOnlyList<Error>, TResult> onError
    ) =>
        _index switch
        {
            1 => onValue1((T1)_value!),
            2 => onValue2((T2)_value!),
            3 => onValue3((T3)_value!),
            4 => onValue4((T4)_value!),
            _ => onError(_errors!),
        };
}
