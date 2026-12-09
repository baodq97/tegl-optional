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
BenchmarkDotNet 0.16.0-preview.2, default job. Measured on 2026-12-09 for the 5.0.0 release, at `main` commit `f1b35b5`.

Optional 4.0.0 has no async API, so the async baselines (`HandWritten`) are the same step written by hand with
`async`/`await`. Receiver and delegate tasks are already completed and cached. The 72 B in every async row is the
benchmark method's own task.

| Method                  | Categories     | Mean        | Error       | StdDev      | Ratio | Gen0    | Allocated | Alloc Ratio |
|------------------------ |--------------- |------------:|------------:|------------:|------:|--------:|----------:|------------:|
| AsyncFilterHandWritten  | AsyncFilter    | 18,695.8 ns |   875.47 ns | 2,581.33 ns |  1.00 | 17.6392 |   73800 B |       1.000 |
| AsyncFilter             | AsyncFilter    |  7,954.8 ns |    24.55 ns |    21.76 ns |  0.43 |  0.0153 |      72 B |       0.001 |
|                         |                |             |             |             |       |         |           |             |
| AsyncFlatMapHandWritten | AsyncFlatMap   | 22,171.7 ns |   240.82 ns |   225.26 ns |  1.00 | 11.7493 |   49176 B |       1.000 |
| AsyncFlatMap            | AsyncFlatMap   |  6,670.2 ns |    39.00 ns |    36.48 ns |  0.30 |  0.0153 |      72 B |       0.001 |
|                         |                |             |             |             |       |         |           |             |
| AsyncMapHandWritten     | AsyncMap       | 23,219.9 ns |   111.40 ns |    93.03 ns |  1.00 | 11.7493 |   49176 B |        1.00 |
| AsyncMap                | AsyncMap       | 15,889.7 ns |   264.33 ns |   234.32 ns |  0.68 | 11.7493 |   49176 B |        1.00 |
|                         |                |             |             |             |       |         |           |             |
| EitherPipelineLegacy    | EitherPipeline | 58,719.4 ns | 1,032.30 ns | 1,013.86 ns |  1.00 | 62.3779 |  261000 B |        1.00 |
| EitherPipeline          | EitherPipeline |  9,494.1 ns |   185.41 ns |   213.52 ns |  0.16 |  3.6316 |   15240 B |        0.06 |
|                         |                |             |             |             |       |         |           |             |
| FirstOrNoneLegacy       | FirstOrNone    | 93,344.4 ns | 1,177.22 ns |   983.04 ns |  1.00 |  1.0986 |    4608 B |        1.00 |
| FirstOrNone             | FirstOrNone    |  9,075.4 ns |   109.26 ns |    91.24 ns |  0.10 |       - |         - |        0.00 |
|                         |                |             |             |             |       |         |           |             |
| ForeachLegacy           | Foreach        |  6,052.2 ns |   103.18 ns |    80.56 ns |  1.00 |  7.8354 |   32768 B |        1.00 |
| Foreach                 | Foreach        |    593.2 ns |     4.93 ns |     3.85 ns |  0.10 |       - |         - |        0.00 |
|                         |                |             |             |             |       |         |           |             |
| LinqSelectManyLegacy    | LinqSelectMany | 41,554.5 ns |   788.74 ns | 1,874.52 ns |  1.00 | 48.8892 |  204688 B |        1.00 |
| LinqSelectMany          | LinqSelectMany |  1,961.0 ns |    19.58 ns |    18.32 ns |  0.05 |       - |         - |        0.00 |
|                         |                |             |             |             |       |         |           |             |
| MatchLegacy             | Match          |  1,542.3 ns |    12.61 ns |    10.53 ns |  1.00 |       - |         - |          NA |
| Match                   | Match          |  1,548.9 ns |    21.69 ns |    18.11 ns |  1.00 |       - |         - |          NA |
| Switch                  | Match          |  3,086.2 ns |    13.21 ns |    12.36 ns |  2.00 |       - |         - |          NA |
|                         |                |             |             |             |       |         |           |             |
| MaybePipelineLegacy     | MaybePipeline  | 20,534.8 ns |    96.17 ns |    80.30 ns |  1.00 | 19.5618 |   81920 B |        1.00 |
| MaybePipeline           | MaybePipeline  |  3,101.3 ns |    35.72 ns |    31.66 ns |  0.15 |       - |         - |        0.00 |

## Reading the results

| Category | What it measures | Result |
|---|---|---|
| MaybePipeline | `Map → Filter → FlatMap → ValueOr` | 6.6× faster, no allocations (was 80 KB): the combinators no longer build closures |
| EitherPipeline | `WithException → Map → FlatMap → MapException → Match` | 6.2× faster, 94% less memory. The remaining 15 KB is the benchmark's own `e + "!"` string concatenation in `MapException` |
| Foreach | `foreach` over each option | 10× faster, no allocations: `GetEnumerator` returns a struct instead of an iterator object |
| LinqSelectMany | `SelectMany(selector, resultSelector)` (two `from` clauses) | 14–21× faster, no allocations (was 160–200 KB) |
| FirstOrNone | `FirstOrNone(predicate)` on an `int[]` and a `List<int>` of 1,024 | 10× faster, no allocations: arrays and lists are scanned as spans |
| AsyncFilter | `Task<Option<T>>.FilterAsync(predicate)` | 2.4× faster, no allocations: a kept value returns the receiver task, an empty result the cached None task |
| AsyncFlatMap | `Option<T>.FlatMapAsync(async mapping)` | 3.3× faster, no allocations: the delegate's task is returned as is |
| AsyncMap | `Task<Option<T>>.MapAsync(mapping)` | 1.5× faster, same memory: a new value needs a new task (`Task.FromResult`); empty results are free |
| Match | `Match(some, none)` vs a union `switch` | `Match` is unchanged. `switch` is not a reliable speed-up; see below |

## Stability across builds

Some results move between two stable levels from one commit to the next, even when the commit doesn't touch the
code measured. That points to code alignment or JIT layout, not to the library. Re-measured at each merge commit
before 5.0.0:
- `Switch`: 0.96 µs (37% faster than `Match`) or 3.07 µs (2× slower).
- `MaybePipeline`: 3.1 µs or 3.9 µs. Both levels are 5–6.6× faster than Optional 4.0.0.

Compare a change against a run of its own base commit, on the same machine, rather than against this table. The
check before 5.0.0 found one real regression this way: `FirstOrNone` took 16 µs after its loop moved into a helper,
and 7–9 µs once the loop was inline again (#14).

BenchmarkDotNet reports "Max: 0.80GHz" for this machine because it reads the minimum scaling frequency; the CPU
runs at up to 3.6 GHz.
