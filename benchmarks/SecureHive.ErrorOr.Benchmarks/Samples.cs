namespace SecureHive.ErrorOr.Benchmarks;

/// <summary>
/// A 64-byte value type, representing a large struct success value such as a DTO with several numeric fields.
/// Four distinct types are needed because the success types of a multi-value result must differ.
/// </summary>
public readonly record struct Block1(long A, long B, long C, long D, long E, long F, long G, long H);

/// <inheritdoc cref="Block1"/>
public readonly record struct Block2(long A, long B, long C, long D, long E, long F, long G, long H);

/// <inheritdoc cref="Block1"/>
public readonly record struct Block3(long A, long B, long C, long D, long E, long F, long G, long H);

/// <inheritdoc cref="Block1"/>
public readonly record struct Block4(long A, long B, long C, long D, long E, long F, long G, long H);

internal static class Samples
{
    public static T Create<T>()
    {
        object value = typeof(T) switch
        {
            var t when t == typeof(decimal) => 42m,
            var t when t == typeof(Block4) => new Block4(1, 2, 3, 4, 5, 6, 7, 8),
            var t when t == typeof(int[]) => new[] { 1, 2, 3 },
            _ => throw new NotSupportedException($"No sample value for '{typeof(T)}'."),
        };

        return (T)value;
    }
}
