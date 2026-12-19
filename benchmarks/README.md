# Benchmarks

```bash
dotnet run -c Release --project benchmarks/SecureHive.ErrorOr.Benchmarks -- --filter '*LayoutBenchmarks*'
```

The benchmarks run in-process because BenchmarkDotNet 0.15 cannot generate a child project for `net11.0` yet.

## Multi-value layout

`MultiValueLayoutBenchmarks` compares the inline layout of `ErrorOr<T1, T2, T3, T4>` (one field per success type)
with a single boxed `object` field (`BoxedErrorOr`). Each benchmark returns the fourth case.

- **ReturnThroughCalls** returns a result through three non-inlined calls and matches it.
- **AsyncAwait** returns a result through two `async ValueTask` levels that suspend.
- **StoreInArray** fills an array of 1,024 results.

Results from 2026-11-22 (.NET 11.0.0, i9-13900HX, in-process, default job):

| Success types              | Benchmark          | Inline     | Boxed      | Inline alloc | Boxed alloc |
|----------------------------|--------------------|-----------:|-----------:|-------------:|------------:|
| `int, long, Guid, decimal` | ReturnThroughCalls |   13.3 ns  |    9.5 ns  |          0 B |        32 B |
|                            | AsyncAwait         |    879 ns  |    806 ns  |        663 B |       501 B |
|                            | StoreInArray       |  3,113 ns  |  4,271 ns  |     57,368 B |    57,368 B |
| four 64-byte structs       | ReturnThroughCalls |   18.6 ns  |   12.1 ns  |          0 B |        80 B |
|                            | AsyncAwait         |  1,184 ns  |    876 ns  |      2,044 B |       647 B |
|                            | StoreInArray       | 76,013 ns  |  7,099 ns  |    278,884 B |   106,520 B |
| four reference types       | ReturnThroughCalls |    7.6 ns  |    7.3 ns  |          0 B |         0 B |
|                            | AsyncAwait         |    841 ns  |    751 ns  |        599 B |       454 B |
|                            | StoreInArray       |  2,518 ns  |  1,262 ns  |     49,176 B |    24,600 B |

The inline layout is the only one that never allocates on the synchronous path. However, the larger struct costs more
to copy than a small box in these microbenchmarks, and it makes async state machines and arrays larger. The
ReturnThroughCalls timings do not include the GC cost of the boxed layout's allocations under load.

Decision: the inline layout is kept, because it is the only one that never allocates on the synchronous path. The
multi-value types document that reference types or small structs should be preferred as success types.
