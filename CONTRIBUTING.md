# Contributing to Tegl.Optional

Bug reports, migration problems and pull requests are welcome.

## Reporting a problem

[Open an issue](https://github.com/baodq97/tegl-optional/issues/new/choose) and pick the closest form. For a bug, a
short code sample that shows it helps most.

Moving from Optional 4.x? Read the [migration guide](docs/MIGRATION.md) first. If something is missing or unclear there,
that is worth an issue too.

For a new feature or a change to the public API, open an issue before you write the code, so we can agree on the shape.

## Building and testing

You need the exact .NET SDK version in [`global.json`](global.json).

```bash
dotnet build Tegl.Optional.slnx -c Release            # warnings are errors
dotnet test --solution Tegl.Optional.slnx -c Release
dotnet format Tegl.Optional.slnx
```

## Pull requests

* Branch from `main` and keep each pull request to one topic.
* A bug fix comes with a test that fails without the fix.
* Public members need XML documentation.
* Combinators must not allocate; `AllocationTests` checks this.
* After a public API change, run `python3 -I eng/update-public-api.py` and `eng/apicompat.sh`. The second one checks
  binary compatibility with Optional 4.0.0.
* If you fix something reported in the original project, reference it as `nlkl/Optional#N`.

CI runs on x64 and Arm64 and must pass before a merge. Pull requests are squash-merged.

[`CLAUDE.md`](CLAUDE.md) lists the less obvious rules and known pitfalls. They apply to people as well as to coding agents.

## License

By contributing, you agree that your contribution is licensed under the [MIT License](LICENSE).
