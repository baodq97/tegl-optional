# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Fork of nlkl/Optional (`upstream`), branched from upstream `develop`, modernized for .NET 11 / C# 15.

## Commands

```bash
dotnet build Tegl.Optional.slnx -c Release            # warnings are errors
dotnet test --solution Tegl.Optional.slnx -c Release  # MTP: --solution/--project required
dotnet test --project test/Tegl.Optional.Tests -c Release --filter "Name=Maybe_Switch"
dotnet test --solution Tegl.Optional.slnx -c Release -- --coverage --coverage-output-format cobertura
dotnet format Tegl.Optional.slnx                      # also adds the UTF-8 BOM .cs files require
python3 -I eng/update-public-api.py                   # after any public API change (else RS0016/RS0017)
eng/apicompat.sh                                      # binary compat vs Optional 4.0.0 (CI gate); --update-suppressions to accept a documented break
dotnet run -c Release --project bench/Tegl.Optional.Benchmarks -- --filter '*'   # vs Optional 4.0.0; results in docs/benchmarks.md
```

## Rules that are not obvious from the code

- Never implement combinators via `Match(lambda, …)`/`SomeWhen(lambda)`: closures allocate, `AllocationTests` expect 0 bytes.
- Factories (`exceptionFactory`, `alternativeFactory`…) run only when their result is needed; `AsyncContractTests` checks every overload.
- `Task<Option>` receivers take a trailing `bool executeOnCapturedContext = false`; awaits use `ConfigureAwait(continueOnCapturedContext: false)`.
- Union members (`IUnionMembers`) stay explicit so the public API doesn't change. Some(null) matches the `null` pattern.
- Fix analyzer findings; if unavoidable, `[SuppressMessage(..., Justification = ...)]` at the narrowest scope. No `NoWarn`.
- Public members need XML docs; formatting is culture-explicit (`CultureInfo`, `StringComparison`, `ToUpperInvariant`).
- MSTest 4: `Assert.ThrowsExactly[Async]`, `AreEqual(expected, actual)`, `.ConfigureAwait(false)`. No FluentAssertions (commercial), no `Assert.Inconclusive`.
- The agent skill `plugins/tegl-optional/skills/tegl-optional/SKILL.md` describes the public API, and `SkillSampleTests` compiles its code. A public API change updates both in the same PR, then `claude plugin validate plugins/tegl-optional`. The plugin's evals (`plugins/tegl-optional/README.md`) are billed: run them only when the skill changes, after asking the owner.
- `plugins/tegl-optional/.claude-plugin/plugin.json` `version` equals the release version; the release PR bumps it, and `release.yml` fails on a mismatch.
- Analyzers (`src/Tegl.Optional.Analyzers`, packed into the Tegl.Optional package at `analyzers/dotnet/cs`):
  - IDs are `TEGLOPT###`, and a shipped ID is never reused;
  - a new or changed rule goes in `AnalyzerReleases.Unshipped.md`, and the release PR moves those lines to `AnalyzerReleases.Shipped.md` under the version;
  - keep `Microsoft.CodeAnalysis.CSharp` at 5.0.0, the oldest compiler that loads the analyzer; only the tests use a newer one;
  - tests in `test/Tegl.Optional.Tests/Analyzers` mark expected lines with `// expect`.

## Commits

- Every commit builds with 0 warnings, passes tests, and passes `dotnet format --verify-no-changes`.
- Bug fixes get their own commit, with a regression test shown to fail without the fix.
- Reference upstream issues as `nlkl/Optional#N`.
- `main` is protected (ruleset): work on a branch and open a PR with `gh pr create --repo baodq97/tegl-optional` (a fork defaults to upstream); CI on x64 and Arm64 must pass. Merge with squash only (`gh pr merge N --squash`); merge stacked PRs bottom-up without `--delete-branch` on the base, which would close the PR above it.
- Releases: push a `v*` tag; `release.yml` publishes to nuget.org and creates the GitHub Release.
- Ask before pushing, publishing, or commenting upstream.

## Gotchas

- The SDK is pinned exactly (`global.json`, `rollForward: disable`) because it adds implicit packages (ILLink) to `packages.lock.json`. To bump it: edit `global.json`, `dotnetup install`, `dotnet restore Tegl.Optional.slnx --force-evaluate`, commit both.
- Allocation tests: never pass a value type to `GC.KeepAlive(object)` (it boxes); local runs can hide this because the JIT stack-allocates the box. Reproduce CI with `DOTNET_JitObjectStackAllocation=0`.
- Don't shorten `ValueGenerator`'s 100 ms delay: context-capture tests need the whole continuation chain built before the value arrives (flaky on CI otherwise).
- `PublishAot` projects restore an ILCompiler package per RID: keep `RuntimeIdentifiers` listing every CI RID, or the locked restore fails on the other architecture (NU1004). Publishing the sample locally with `--use-current-runtime` adds `"net11.0/linux-x64": {}` to `src/Tegl.Optional/packages.lock.json`; restore that file (`git checkout -- src/Tegl.Optional/packages.lock.json`) before committing, or CI fails with NU1004.
- `--` inside an XML comment breaks a `.csproj` (MSB4025).
- CS0411 with method groups across overloads that differ only by delegate return type: pass a lambda instead.
