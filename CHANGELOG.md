# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Tegl.Optional continues [nlkl/Optional](https://github.com/nlkl/Optional). Its first release is
compared with **Optional 4.0.0**, the last stable upstream release; changes that were already on the
upstream `develop` branch (published as `5.0.0-alpha`) are marked *(upstream)*. See
[MIGRATION.md](docs/MIGRATION.md) for upgrade steps.

## [Unreleased]

## [5.1.0] - 2026-12-10

### Added

- The package now includes a Roslyn analyzer (`analyzers/dotnet/cs`, Roslyn 5.0 or later). Its rule `TEGLOPT001` (Usage, Warning) reports a statement that drops an option, or a `Task`/`ValueTask` of one, so the error is lost. Keep the result, or write `_ =` to drop it on purpose. See [Analyzers](README.md#analyzers).

  **Upgrading:** this adds new warnings to existing code. With `TreatWarningsAsErrors` they become errors. Fix them, or set the severity in `.editorconfig`: `dotnet_diagnostic.TEGLOPT001.severity = suggestion`.

### Changed

- Docs and the `tegl-optional` skill, from a consumer's adoption of 5.0.0:
  - union error types (a case converts to the option only through the union);
  - an HTTP edge that switches into `TypedResults`;
  - assertions on options in tests;
  - EF Core saves with `CatchWhenAsync`;
  - when `SomeNotNullAsync` after `FirstOrDefaultAsync` is fine.

  `SkillSampleTests` covers the union-error cases.

## [5.0.0] - 2026-12-09

The first stable release. It contains everything since 5.0.0-preview.1, and the public API is now the
shipped baseline (`PublicAPI.Shipped.txt`).

### Breaking

Async combinators follow one error contract, the Task-based Asynchronous Pattern: a null argument throws
from the call, and every other error is reported through the returned task. Exceptions never become `None`
or an exceptional value. See [MIGRATION.md](docs/MIGRATION.md#8-async-errors).

- A null argument to a `Task<Option<…>>` receiver method, or to `OrAsync`/`ElseAsync` on an option, now throws
  `ArgumentNullException` from the call instead of returning a faulted task.
- A delegate that throws inside `MapAsync`, `MapExceptionAsync` or a `FlatMapAsync` on an option now faults the
  returned task instead of throwing from the call. An `OperationCanceledException` cancels the task.
- A delegate returning a null task to `FlatMapAsync` on an option now faults the returned task with
  `InvalidOperationException` instead of throwing from the call.

### Added

- A Claude Code skill, `tegl-optional`, that teaches coding agents the Tegl.Optional 5 idioms:
  - namespaces and union conversions;
  - `Catch` at I/O boundaries;
  - `Combine`;
  - the async error rules;
  - migration from Optional 4.0.

  It ships two ways. This repository is a plugin marketplace (`claude plugin marketplace add baodq97/tegl-optional`),
  and the NuGet package contains it at `skills/tegl-optional/SKILL.md`. `SkillSampleTests` compiles the skill's code.
  See [plugins/tegl-optional](plugins/tegl-optional/README.md).
- `MatchAsync` in `Tegl.Optional.Async`, for `Option<T>`, `Option<T, TException>` and tasks of them: asynchronous
  handlers (with or without a result) on an option, and synchronous or asynchronous handlers (functions or actions)
  on a task, with `executeOnCapturedContext`. It follows the async error contract and completes synchronously
  when the task and the handler's task already have.
- `Tap` and `TapNone` (`TapException` on `Option<T, TException>`): run a side effect and return the option
  unchanged. `TapAsync`, `TapNoneAsync` and `TapExceptionAsync` in `Tegl.Optional.Async` take asynchronous
  actions on options and actions or asynchronous actions on tasks. Passing a Task-returning lambda to `Tap` is a
  compile error (it would not be awaited), pointing to `TapAsync`; a `ValueTask`-returning lambda is not caught
  (analyzer CA2012 reports it).
- `Sequence` and `Traverse` in `Tegl.Optional.Collections`: combine options into one option of an
  `IReadOnlyList<T>`, or the first empty or exceptional option, without enumerating the rest. `TraverseAsync`
  awaits the selector one element at a time and stops at the first failure.
- `SomeNotNullAsync` (reference types) and `ToOptionAsync` (nullable value types) on `Task<T?>` and
  `ValueTask<T?>`, with or without an exceptional value: an awaited lookup straight into an option.
- `TryGetValue` on both option types and `TryGetException` on `Option<T, TException>`. They report the case
  (`Some(null)` has a value), unlike type patterns, which never match `null`.
- `Option.Catch` and `Option.CatchAsync`: run an operation and turn the exceptions of a named type into an
  exceptional value through a mapper, `(HttpRequestException ex) => error`. `CatchWhen` and `CatchWhenAsync` take
  a classifier for several types: it returns the exceptional value, or `None` to rethrow. Other exceptions
  propagate unchanged, an `OperationCanceledException` is never caught (unless wrapped, as in an
  `AggregateException` from `Task.Result`), and the async versions take a
  `CancellationToken` that they pass to the operation (an already canceled token skips it).
- `Combine` on a tuple of 2 to 4 `Option<T, TException>`: passes the values to a selector, or returns the first
  exceptional value in tuple order, without allocating. `CombineAsync` in `Tegl.Optional.Async` does the same
  for tasks. It waits for every task, so none is left running unobserved. Faults win over cancellation, and
  cancellation wins over an exceptional value.
- `Partition` in `Tegl.Optional.Collections`: splits `Option<T, TException>` items into values and exceptional
  values in one enumeration.

### Documented

- A union `switch` cannot tell the cases of `Option<T, TException>` apart when `T` and `TException` are the
  same type: it throws `SwitchExpressionException` on the exceptional case. Use `Match` or `TryGetException`.
- EF Core lookups that return an option, without a package: `Select(x => Option.Some(x)).FirstOrDefaultAsync()`
  tells "no row" apart from a row whose value is `null` or `0`, with the same SQL as `FirstOrDefaultAsync`.

### Changed

- Async combinators complete synchronously when they can: on an empty option, on a receiver task that has
  already completed, and on a delegate task that has already completed. No state machine is created on these
  paths, an empty `Option<T>` result comes from a cached task, and an unchanged option returns the receiver
  task itself (for example `FilterAsync` that keeps the value, or `OrAsync` on a value), so these paths allocate
  nothing. `FlatMapAsync` and `ElseAsync` on an option return the delegate's task as is. Results and the error
  contract are unchanged; pending tasks take the same path as before.
- `FirstOrNone(predicate)` and `SingleOrNone(predicate)` scan arrays and `List<T>` as spans and no longer
  allocate an enumerator, like the BCL's `FirstOrDefault(predicate)`. As in the BCL, a predicate that modifies
  the list is no longer detected (`InvalidOperationException: Collection was modified`).

## [5.0.0-preview.1] - 2026-12-09

### Breaking

- The package is `Tegl.Optional` and the root namespace is `Tegl.Optional` (was `Optional`).
- Targets .NET 11 only. .NET Framework, .NET Standard and earlier .NET versions are no longer supported.
- `Option<T>` and `Option<T, TException>` are C# unions, which changes how some existing code compiles:
  - A value converts implicitly to an option: `option.Equals(5)` now compares with `Some(5)` and can return
    true (it used to call `Equals(object)` and return false), and `option == 5` now compiles.
  - Type patterns test the contents: `option is Option<int>` no longer compiles (CS8121) when `option`
    is already an `Option<int>`.
- `GetEnumerator()` returns the `OptionEnumerator<T>` struct instead of `IEnumerator<T>`. Source compatible,
  but assemblies compiled against Optional must be rebuilt.
- `NotNull()` moved from the option structs to extension methods in `Tegl.Optional`, adding overloads that
  narrow `Option<T?>` to `Option<T>`. Source compatible; rebuild required. *(upstream)*
- The `Optional.Utilities` package (`Parse`, `Safe`) is no longer provided. *(upstream)*
- The `[Serializable]` round-trip tests are gone because .NET 11 no longer ships `BinaryFormatter`.
  The types are still marked `[Serializable]`.

### Added

- Pattern matching on options: `option switch { int value => ..., None => ... }`, checked for
  exhaustiveness by the compiler, and conversions such as `Option<int> x = 5;`, `Option<int> y = new None();`,
  `Option<int, string> z = "error";`. New `None` type.
- Async combinators (`MapAsync`, `FlatMapAsync`, `FilterAsync`, `OrAsync`, `ElseAsync`, `FlattenAsync`,
  `NotNullAsync`, `WithExceptionAsync`, `WithoutExceptionAsync`, `MapExceptionAsync`) and async LINQ query
  syntax, for both option types, in `Tegl.Optional.Async`; previously the separate `Optional.Async`
  package. *(upstream)*
- `SomeWhen`/`NoneWhen` overloads whose exception factory receives the value. *(upstream)*
- Debugger display for options. *(upstream)*
- Nullable reference type annotations on the whole API, and Native AOT compatibility.

### Changed

- `Option<T>` and `Option<T, TException>` are `readonly struct`s. *(upstream)*
- `Map`, `FlatMap`, `WithException`, `WithoutException`, `MapException`, `NoneWhen` and `foreach` over an
  option no longer allocate.
- `SomeNotNull` accepts a nullable argument and returns a non-nullable option
  (`string?` → `Option<string>`).

### Fixed

- `FlatMapAsync(mapping, exceptionFactory)` on `Option<T, TException>` called `exceptionFactory` even when
  the mapping returned a value. It now runs only when the mapping returns no value, like `FlatMap`.
  *(upstream bug since the async Either support)*

[Unreleased]: https://github.com/baodq97/tegl-optional/compare/v5.1.0...HEAD
[5.1.0]: https://github.com/baodq97/tegl-optional/compare/v5.0.0...v5.1.0
[5.0.0]: https://github.com/baodq97/tegl-optional/compare/v5.0.0-preview.1...v5.0.0
[5.0.0-preview.1]: https://github.com/baodq97/tegl-optional/releases/tag/v5.0.0-preview.1
