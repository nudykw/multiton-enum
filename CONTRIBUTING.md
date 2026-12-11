# Contributing

**[English](CONTRIBUTING.md) · [Українська](CONTRIBUTING.ua.md)**

Thanks for taking the time to contribute. This repository is a reference implementation of the
`enum`-like multiton pattern: a small library, a Roslyn generator, four runnable samples and the tests
that pin their behaviour.

## Before you start

- **.NET SDK 10 or newer.** The library targets `net10.0`; the generator targets `net8.0` and is
  compiled against Roslyn 4.5.0. There is no `global.json`, so the installed SDK is used.
- **No database, no Docker.** Every sample runs in memory or prints SQL instead of executing it.
- **NuGet sources.** `NuGet.config` clears every source, because the machine this repository grew on is
  offline. If you need to restore from the internet, use the CI configuration:
  `dotnet restore MultitonEnums.slnx --configfile NuGet.ci.config`.

## Build and test

```powershell
dotnet build MultitonEnums.slnx
dotnet run --project tools\MultitonEnums.TestRunner\MultitonEnums.TestRunner.csproj   # Passed: 81, Failed: 0
```

On CI and on a normal developer machine `dotnet test MultitonEnums.slnx` is the canonical command. The
in-process runner exists because some sandboxed environments deny the VSTest testhost the access it needs
(`Win32Exception (5): Access is denied`); it runs the same `[Fact]` methods.

A change is ready when the build has **0 warnings** (analyzers are errors here) and all tests pass.

## What belongs where

| Area | Path | Notes |
|---|---|---|
| library | `src/MultitonEnums` | `Value`/`Name`, registry, lookup, equality, ordering, converters; no dependency outside the BCL |
| generator | `generators/MultitonEnum.Generators` | incremental generator: mirror enum, `Kind`, `Match`, converter attributes; analyzers are disabled in this project because it is compile-time tooling |
| samples | `samples/*` | each one runs standalone and has an EN/UA README with the code that matters |
| tests | `tests/*` | xunit; one file per behaviour area |

## Code style

- The analyzers run with `AnalysisMode=All` and warnings-as-errors. Do not add a suppression unless you
  can explain why the rule does not apply — every existing suppression in `.editorconfig` and
  `Directory.Build.props` carries that explanation.
- **Comments are English only** and explain *why*, not *what*. A name that needs a comment to be
  understood should be renamed instead.
- Extension methods use the C# 14 `extension(T receiver) { … }` block form.
- New behaviour comes with a test. Name the test after the condition and the expectation.
- Do not register multiton members at runtime, and do not make the set open: `switch` exhaustiveness and
  the order of `All` depend on the set being closed.

## Documentation

- Every `README.md` has a Ukrainian twin `README.ua.md`; both start with a language switch and a link back
  to the root README of their language. Keep the pairs in sync — code blocks identical, prose translated.
- Code comments and code identifiers stay English in both files; only the prose is translated.
- Commands, outputs and request/response bodies in a README must be copied from a real run. If you change
  behaviour, update the sample README it belongs to.

## Commits and pull requests

- Commit messages are English and imperative: `Add X`, `Fix Y`, `Remove Z`.
- One change per pull request; keep unrelated renames out of it.
- Never commit build output: `bin/`, `obj/`, `artifacts/` are ignored.
- In the pull request description, state what changed, why, and which commands you ran.

## Packages

```powershell
dotnet pack src\MultitonEnums\MultitonEnums.csproj --configuration Release --output artifacts
dotnet pack generators\MultitonEnum.Generators\MultitonEnum.Generators.csproj --configuration Release --output artifacts
```

- `MultitonEnums` ships `lib/net10.0` plus XML docs; `MultitonEnums.Generators` ships only
  `analyzers/dotnet/cs`.
- The version is set per project (`0.1.0` while the API is settling). Bump it in both projects together.
- A tag `v*` publishes both packages through the release workflow; it needs the `NUGET_API_KEY` secret.

## Licensing

By contributing you agree that your contribution is licensed under the MIT license (see
[LICENSE](LICENSE)).

The project follows the [code of conduct](CODE_OF_CONDUCT.md).
