# tegl-optional plugin for Claude Code

A Claude Code skill that teaches an agent how to write C# with [Tegl.Optional](../../README.md) 5. Models trained on the
older nlkl Optional 4.0 tend to make these mistakes:
- they import the old namespaces (`using Optional;`);
- they create options with explicit type arguments instead of the C# 15 union conversions;
- they wrap I/O in `catch (Exception)`, which also catches cancellation, and they copy `ex.Message` into responses;
- they check results one by one with `HasValue` and "should not reach here" sentinels instead of `Combine`;
- they miss the async error rules and the migration steps.

The skill covers each of these. Claude loads it when a project uses Tegl.Optional (or Optional 4.0) and the task
creates, chains, combines or migrates options.

## Install

```bash
claude plugin marketplace add baodq97/tegl-optional
claude plugin install tegl-optional@tegl-optional            # add --scope project to share it through .claude/settings.json
```

The NuGet package also contains the skill, at `skills/tegl-optional/SKILL.md`. Agents that read the .NET package
skills convention, or `dotnet-package-skills install`, can take it from there.

The plugin version follows the package version. Update the plugin when you update the package.

## Optional: a line in your CLAUDE.md

Claude decides from the skill's description whether to load it. To make it reliable in a project that uses the
library, add this to the project's `CLAUDE.md` (or `AGENTS.md`):

```text
This project uses Tegl.Optional 5 (not Optional 4.0). Use the tegl-optional skill when writing or changing code that uses options.
```

## Evals

`evals/` holds five cases for `claude plugin eval`:
- `lookup`;
- `http-boundary`;
- `combine`;
- `idioms`;
- `migrate`.

Each case gives Claude a small project and a task, and the graders check the code Claude leaves. Every run is billed.
From this folder:

```bash
claude plugin eval . --runs 1 --model sonnet --scaffold --allow-tools Write Edit --trust-plugin --max-cost-usd 3 --no-publish -j 5 --output-dir evals/results
```

Without `--ablation none`, each case runs with and without the plugin, which shows what the skill adds. Last
results (Sonnet, 1 run per arm):
- with the skill, every case scored 1.00 and the skill was invoked every time;
- without it, the mean was 0.47.
