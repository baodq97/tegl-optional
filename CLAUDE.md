# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Tegl.Optional is a continuation of [nlkl/Optional](https://github.com/nlkl/Optional) for modern .NET
(.NET 11, C# 15). It is a fork: `main` was branched from upstream `develop` (5.0.0-alpha), not `master` (4.x).
Remotes: `origin` = baodq97/tegl-optional, `upstream` = nlkl/Optional. The original code style is kept,
everything else is modernized one reviewable commit at a time.

## Commands

```bash
dotnet build Tegl.Optional.slnx -c Release                       # must report 0 warnings (TreatWarningsAsErrors)
dotnet test --solution Tegl.Optional.slnx -c Release             # Microsoft.Testing.Platform: --solution/--project are required
dotnet test --project src/Tegl.Optional.Tests -c Release --filter "FullyQualifiedName~UnionTests"   # one class
dotnet test --project src/Tegl.Optional.Tests -c Release --filter "Name=Maybe_Switch"               # one test
dotnet test --solution Tegl.Optional.slnx -c Release -- --coverage --coverage-output-format cobertura  # -> TestResults/
dotnet format Tegl.Optional.slnx --verify-no-changes             # style, imports, UTF-8 BOM; run `dotnet format Tegl.Optional.slnx` to fix
python3 -I eng/update-public-api.py                              # sync PublicAPI.Unshipped.txt after public API changes
```

The SDK is pinned in `global.json` (11.0.100, latestFeature roll-forward). The test project uses `MSTest.Sdk`.

## Layout and architecture

- `src/Tegl.Optional/Option_Maybe.cs` (`Option<T>`) and `Option_Either.cs` (`Option<T, TException>`) are
  `readonly struct`s holding `hasValue` + `value` (+ `exception`). Instance combinators live on the structs;
  extension methods are grouped by namespace: `Tegl.Optional` (creation, `SomeWhen`/`NotNull`…),
  `.Async` (one `partial class OptionTaskExtensions` split into `_Maybe.cs`/`_Either.cs`), `.Linq`,
  `.Async.Linq`, `.Collections`, `.Unsafe` (`ValueOrFailure`, `ToNullable`…). Users opt in per namespace.
- **C# 15 unions**: both structs are `[Union]` with a nested `IUnionMembers` member provider implemented
  *explicitly* (so it does not change the public surface). Case types: `T` / `None` for `Option<T>`,
  `T` / `TException` for `Option<T, TException>`. Pattern matching goes through the non-boxing
  `TryGetValue` members; `TypeInfo<T>.CanBeNull` skips `value != null`, which boxes in Tier-0 JIT code.
  Some(null) has null *contents*: it matches the `null` pattern, so a switch over `Option<string?>` needs a
  `null` arm while `Option<string>` does not.
- **Allocation-free core**: `Map`, `FlatMap`, `WithException`, `MapException`, `NoneWhen`… branch on
  `hasValue` directly, and `GetEnumerator()` returns the `OptionEnumerator<T>` struct. Do not reimplement
  combinators on top of `Match(lambda, lambda)` or `SomeWhen(lambda)`: every captured argument becomes a
  closure allocation. `AllocationTests` assert 0 bytes; delegates used there must be `static readonly`
  fields, and the measurement retries until the JIT has tiered up.
- **Async conventions**: overloads whose receiver is `Task<Option<…>>` end with
  `bool executeOnCapturedContext = false` (hence the class-level RS0026/RS0027 suppressions); internal awaits
  use `ConfigureAwait(continueOnCapturedContext: false)` with the named argument. A delegate returning a
  null task throws `InvalidOperationException("… must not return a null task.")`. Factories
  (`exceptionFactory`, `alternativeFactory`…) must only run when their result is needed:
  `AsyncContractTests` checks this for every overload (upstream had an eager-factory bug here, fixed in
  `fede97f`).
- `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` (PublicApiAnalyzers) list the whole public surface; a
  public API change without updating them is a build error (RS0016/RS0017). Review that diff as the API change.

## Code conventions (enforced: `AnalysisLevel=latest-all`, `EnforceCodeStyleInBuild`, warnings are errors)

- Style of the original sources, captured in `.editorconfig`: Allman braces, 4 spaces, LF, **UTF-8 with
  BOM** for `.cs` (files created with Write have no BOM: run `dotnet format` and it adds it), block-scoped
  namespaces, usings outside the namespace with `System` first, `var`, no `this.`, private fields camelCase
  without underscore, single-line guard clauses.
- Null guards: `ArgumentNullException.ThrowIfNull(x);`.
- Every public member needs XML docs (CS1591 is an error). Follow the existing wording
  ("Transforms the value, if present, …"; Task receivers: "Awaits the optional, then …").
- Culture/comparison always explicit: `string.Format(CultureInfo.CurrentCulture, …)`,
  `ToString(CultureInfo.InvariantCulture)`, `ToUpperInvariant()`, `GetHashCode(StringComparison.Ordinal)`.
- Fix analyzer findings instead of suppressing. When suppression is unavoidable, use
  `[SuppressMessage(..., Justification = "...")]` at the narrowest scope (member, then type). Test-wide rules
  live in `src/Tegl.Optional.Tests/.editorconfig`, each with a comment. Never add `NoWarn`.
- Tests (MSTest 4): names `Area_Behavior` (`Maybe_Switch`, `AsyncEither_FlatMapAsync`); `Assert.ThrowsExactly`
  / `ThrowsExactlyAsync` (not `ThrowsException`); `Assert.AreEqual(expected, actual)` order (MSTEST0017);
  `Assert.AreNotEqual<object>` when the two sides have different types; `.ConfigureAwait(false)` on awaits;
  helper types `internal`/`private sealed`. No FluentAssertions (v8 is commercial) and no `Assert.Inconclusive`
  placeholders. Cover both the Some and None paths, and every receiver/delegate shape of an overload family.
- New dependencies need a reason; the library itself has none.

## Commits and outward actions

- Each commit is self-contained: builds with 0 warnings, passes all tests, `dotnet format --verify-no-changes`
  is clean, PublicAPI files updated. Message: imperative subject, body explaining why; reference upstream
  issues/PRs (`nlkl/Optional#69`) and credit upstream commits when fixing inherited bugs. Bug fixes go in their
  own commit with a regression test that fails without the fix.
- Local `main` still tracks `origin/develop`; the first push must be `git push -u origin main`.
- Pushing, opening PRs, commenting upstream and `dotnet nuget push` are outward-facing: ask first.

## Gotchas

- An XML comment in a `.csproj` must not contain `--` (MSB4025), e.g. when documenting `dotnet test -- --coverage`.
- `dotnet format` only applies analyzer code fixes when the project otherwise compiles; for info-level
  fixers use `dotnet format analyzers --diagnostics <ID> --severity info`.
- Method-group arguments can fail generic inference against overloads that differ only in the delegate's
  return type (CS0411); use a lambda or explicit type arguments.
- `FlatMap`/`FlatMapAsync` from `Option<T>` into an `Option<TResult, TException>` returns `Option<TResult>`
  and drops the exceptional value (upstream behavior, covered by a test).
- Roslyn issue: a `null` arm in one union switch inside a loop can make another union switch in the same loop
  report CS8655 on the next iteration (fixed in Roslyn main, not yet in the shipped compiler). Avoid mixing
  them in one loop body.
