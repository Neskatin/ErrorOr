using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace SecureHive.ErrorOr.Benchmarks;

/// <summary>
/// Compares the inline layout of <see cref="ErrorOr{T1, T2, T3, T4}"/> (one field per success type, no boxing) with a
/// single boxed <see cref="object"/> field (<see cref="BoxedErrorOr{T1, T2, T3, T4}"/>) for small value types, large
/// value types, and reference types. Each benchmark returns the last case, which is the worst case for the inline
/// layout because every preceding field is copied along with it.
/// </summary>
/// <remarks>
/// Run in Release: <c>dotnet run -c Release --project benchmarks/SecureHive.ErrorOr.Benchmarks -- --filter *LayoutBenchmarks*</c>
/// </remarks>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public abstract class MultiValueLayoutBenchmarks<T1, T2, T3, T4>
    where T1 : notnull
    where T2 : notnull
    where T3 : notnull
    where T4 : notnull
{
    private const int ArrayLength = 1_024;

    private T4 _value = default!;

    [GlobalSetup]
    public void Setup() => _value = Samples.Create<T4>();

    [Benchmark(Baseline = true, Description = "Inline")]
    [BenchmarkCategory("ReturnThroughCalls")]
    public int Inline_ReturnThroughCalls() => InlineLevel1(_value).Match(static _ => 1, static _ => 2, static _ => 3, static _ => 4, static _ => 0);

    [Benchmark(Description = "Boxed")]
    [BenchmarkCategory("ReturnThroughCalls")]
    public int Boxed_ReturnThroughCalls() => BoxedLevel1(_value).Match(static _ => 1, static _ => 2, static _ => 3, static _ => 4, static _ => 0);

    [Benchmark(Baseline = true, Description = "Inline")]
    [BenchmarkCategory("AsyncAwait")]
    public async Task<int> Inline_AsyncAwait() =>
        (await InlineAsyncLevel1(_value)).Match(static _ => 1, static _ => 2, static _ => 3, static _ => 4, static _ => 0);

    [Benchmark(Description = "Boxed")]
    [BenchmarkCategory("AsyncAwait")]
    public async Task<int> Boxed_AsyncAwait() =>
        (await BoxedAsyncLevel1(_value)).Match(static _ => 1, static _ => 2, static _ => 3, static _ => 4, static _ => 0);

    [Benchmark(Baseline = true, Description = "Inline")]
    [BenchmarkCategory("StoreInArray")]
    public ErrorOr<T1, T2, T3, T4>[] Inline_StoreInArray()
    {
        var results = new ErrorOr<T1, T2, T3, T4>[ArrayLength];
        for (var i = 0; i < results.Length; i++)
            results[i] = ErrorOr<T1, T2, T3, T4>.Success(_value);

        return results;
    }

    [Benchmark(Description = "Boxed")]
    [BenchmarkCategory("StoreInArray")]
    public BoxedErrorOr<T1, T2, T3, T4>[] Boxed_StoreInArray()
    {
        var results = new BoxedErrorOr<T1, T2, T3, T4>[ArrayLength];
        for (var i = 0; i < results.Length; i++)
            results[i] = BoxedErrorOr<T1, T2, T3, T4>.Success(_value);

        return results;
    }

    // A call chain as in a typical service: each level returns the result of the level below it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ErrorOr<T1, T2, T3, T4> InlineLevel1(T4 value) => InlineLevel2(value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ErrorOr<T1, T2, T3, T4> InlineLevel2(T4 value) => InlineLevel3(value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ErrorOr<T1, T2, T3, T4> InlineLevel3(T4 value) => ErrorOr<T1, T2, T3, T4>.Success(value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BoxedErrorOr<T1, T2, T3, T4> BoxedLevel1(T4 value) => BoxedLevel2(value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BoxedErrorOr<T1, T2, T3, T4> BoxedLevel2(T4 value) => BoxedLevel3(value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BoxedErrorOr<T1, T2, T3, T4> BoxedLevel3(T4 value) => BoxedErrorOr<T1, T2, T3, T4>.Success(value);

    // Task.Yield forces every level to suspend, so the state machines are moved to the heap and their size, which
    // includes the awaited result, shows up in the allocated bytes.
    private static async ValueTask<ErrorOr<T1, T2, T3, T4>> InlineAsyncLevel1(T4 value) => await InlineAsyncLevel2(value);

    private static async ValueTask<ErrorOr<T1, T2, T3, T4>> InlineAsyncLevel2(T4 value)
    {
        await Task.Yield();

        return ErrorOr<T1, T2, T3, T4>.Success(value);
    }

    private static async ValueTask<BoxedErrorOr<T1, T2, T3, T4>> BoxedAsyncLevel1(T4 value) => await BoxedAsyncLevel2(value);

    private static async ValueTask<BoxedErrorOr<T1, T2, T3, T4>> BoxedAsyncLevel2(T4 value)
    {
        await Task.Yield();

        return BoxedErrorOr<T1, T2, T3, T4>.Success(value);
    }
}

/// <summary>
/// Small value types: the inline layout grows to 56 bytes, the boxed layout boxes every success value.
/// </summary>
public class SmallValueLayoutBenchmarks : MultiValueLayoutBenchmarks<int, long, Guid, decimal>;

/// <summary>
/// Four 64-byte value types: the inline layout grows to more than 256 bytes.
/// </summary>
public class LargeValueLayoutBenchmarks : MultiValueLayoutBenchmarks<Block1, Block2, Block3, Block4>;

/// <summary>
/// Reference types: neither layout boxes, so only the struct size differs.
/// </summary>
public class ReferenceLayoutBenchmarks : MultiValueLayoutBenchmarks<string, Version, Uri, int[]>;
