# Benchmarks

`bench/Tegl.Optional.Benchmarks` compares Tegl.Optional with the original **Optional 4.0.0** (NuGet), using
BenchmarkDotNet. Each benchmark runs the same work over 1,024 options, a third of them empty, with static
non-capturing delegates, so the allocations reported come from the library (except where noted).

## Run

```bash
dotnet run -c Release --project bench/Tegl.Optional.Benchmarks -- --filter '*'
dotnet run -c Release --project bench/Tegl.Optional.Benchmarks -- --filter '*Pipeline*'   # one category
```

Results are written to `BenchmarkDotNet.Artifacts/`. Benchmarks are not run in CI: shared runners are too noisy
for timing, so CI only builds them. Allocation regressions are caught by `AllocationTests` instead.

## Results

Intel Core i7-7700 (4 cores, 3.6 GHz), Ubuntu 26.10, .NET SDK 11.0.101, .NET 11.0.1 x64 RyuJIT,
BenchmarkDotNet 0.16.0-preview.2, default job. Measured on 2026-12-09 at commit `0f2379f`.

| Method               | Categories     | Mean        | Error     | StdDev      | Ratio | Gen0    | Allocated | Alloc Ratio |
|--------------------- |--------------- |------------:|----------:|------------:|------:|--------:|----------:|------------:|
| EitherPipelineLegacy | EitherPipeline | 55,995.9 ns | 775.09 ns | 1,357.51 ns |  1.00 | 62.3779 |  261000 B |        1.00 |
| EitherPipeline       | EitherPipeline |  8,963.2 ns |  35.39 ns |    33.11 ns |  0.16 |  3.6316 |   15240 B |        0.06 |
|                      |                |             |           |             |       |         |           |             |
| ForeachLegacy        | Foreach        |  5,926.9 ns |  64.74 ns |    57.39 ns |  1.00 |  7.8354 |   32768 B |        1.00 |
| Foreach              | Foreach        |    589.2 ns |   1.43 ns |     1.12 ns |  0.10 |       - |         - |        0.00 |
|                      |                |             |           |             |       |         |           |             |
| LinqSelectManyLegacy | LinqSelectMany | 37,135.3 ns | 142.06 ns |   118.63 ns |  1.00 | 39.7949 |  166496 B |        1.00 |
| LinqSelectMany       | LinqSelectMany |  2,691.2 ns |   3.70 ns |     3.28 ns |  0.07 |       - |         - |        0.00 |
|                      |                |             |           |             |       |         |           |             |
| MatchLegacy          | Match          |  1,537.3 ns |   2.21 ns |     1.96 ns |  1.00 |       - |         - |          NA |
| Match                | Match          |  1,536.8 ns |   0.95 ns |     0.84 ns |  1.00 |       - |         - |          NA |
| Switch               | Match          |    963.7 ns |   1.20 ns |     1.07 ns |  0.63 |       - |         - |          NA |
|                      |                |             |           |             |       |         |           |             |
| MaybePipelineLegacy  | MaybePipeline  | 19,059.0 ns |  68.14 ns |    60.40 ns |  1.00 | 19.5618 |   81920 B |        1.00 |
| MaybePipeline        | MaybePipeline  |  3,064.1 ns |   1.34 ns |     1.25 ns |  0.16 |       - |         - |        0.00 |

## Reading the results

| Category | What it measures | Result |
|---|---|---|
| Match | `Match(some, none)` vs a union `switch` | `Match` is unchanged; `switch` is 37% faster because it avoids two delegate calls |
| MaybePipeline | `Map → Filter → FlatMap → ValueOr` | 6.2× faster, no allocations (was 80 KB): the combinators no longer build closures |
| EitherPipeline | `WithException → Map → FlatMap → MapException → Match` | 6.2× faster, 94% less memory. The remaining 15 KB is the benchmark's own `e + "!"` string concatenation in `MapException` |
| Foreach | `foreach` over each option | 10× faster, no allocations: `GetEnumerator` returns a struct instead of an iterator object |
| LinqSelectMany | `SelectMany(selector, resultSelector)` (two `from` clauses) | 14× faster, no allocations (was 163 KB) |

## Async and collection helpers

Same machine and setup, measured on 2026-12-09 with the async fast paths (`feat/async-perf`). Optional 4.0.0
has no async API, so the async baselines are the same step written by hand with `async`/`await`. Receiver and
delegate tasks are already completed and cached. The 72 B in every async row is the benchmark method's own task.

| Method                  | Categories   | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|------------------------ |------------- |----------:|----------:|----------:|------:|----------:|------------:|
| AsyncFilterHandWritten  | AsyncFilter  | 19.568 us | 1.0555 us | 3.0453 us |  1.00 |   73800 B |       1.000 |
| AsyncFilter             | AsyncFilter  |  6.999 us | 0.0319 us | 0.0266 us |  0.37 |      72 B |       0.001 |
|                         |              |           |           |           |       |           |             |
| AsyncFlatMapHandWritten | AsyncFlatMap | 21.891 us | 0.1108 us | 0.0983 us |  1.00 |   49176 B |       1.000 |
| AsyncFlatMap            | AsyncFlatMap |  6.646 us | 0.0163 us | 0.0127 us |  0.30 |      72 B |       0.001 |
|                         |              |           |           |           |       |           |             |
| AsyncMapHandWritten     | AsyncMap     | 21.980 us | 0.2066 us | 0.1832 us |  1.00 |   49176 B |        1.00 |
| AsyncMap                | AsyncMap     | 15.687 us | 0.0691 us | 0.0577 us |  0.71 |   49176 B |        1.00 |
|                         |              |           |           |           |       |           |             |
| FirstOrNoneLegacy       | FirstOrNone  | 99.395 us | 0.8141 us | 0.7217 us |  1.00 |    4608 B |        1.00 |
| FirstOrNone             | FirstOrNone  |  9.040 us | 0.0082 us | 0.0064 us |  0.09 |         - |        0.00 |

| Category | What it measures | Result |
|---|---|---|
| AsyncFilter | `Task<Option<T>>.FilterAsync(predicate)` | 2.8× faster, no allocations: a kept value returns the receiver task, an empty result the cached None task |
| AsyncFlatMap | `Option<T>.FlatMapAsync(async mapping)` | 3.3× faster, no allocations: the delegate's task is returned as is |
| AsyncMap | `Task<Option<T>>.MapAsync(mapping)` | 1.4× faster, same memory: a new value needs a new task (`Task.FromResult`); empty results are free |
| FirstOrNone | `FirstOrNone(predicate)` on an `int[]` and a `List<int>` of 1,024 | 11× faster, no allocations: arrays and lists are scanned as spans |

BenchmarkDotNet reports "Max: 0.80GHz" for this machine because it reads the minimum scaling frequency; the CPU
runs at up to 3.6 GHz.
