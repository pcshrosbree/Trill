# Contributing to this fork of Trill

Thank you for helping. Issues and pull requests are welcome. To report a security vulnerability, do not open a public issue; follow [SECURITY.md](SECURITY.md).

## Before you start

- For a bug, open an [issue](https://github.com/pcshrosbree/Trill/issues) with a short program that shows it, and say whether it happens in row mode, columnar mode or both.
- Keep each pull request to one change. The fork keeps changes small and separate, so that each can be offered back to [microsoft/Trill](https://github.com/microsoft/Trill) as its own pull request.

## Build and test

You need the .NET 10 SDK. These commands build the library and run the main tests locally; CI runs further checks:

```shell
dotnet build Sources/Core/Microsoft.StreamProcessing/Microsoft.StreamProcessing.csproj -c Release
dotnet test --project Sources/Test/SimpleTesting/SimpleTesting.csproj -c Release --filter "TestCategory!=SchedulerChildProcess&TestCategory!=CiRuntimeCheck&TestCategory!=CiRoslynCheck"
dotnet test --project Sources/Test/SimpleTesting/SimpleTesting.csproj -c Release --filter "TestCategory=SchedulerChildProcess"
```

The F# tests run once per execution mode: set `TRILL_FSHARP_MODE` to `row`, `columnar` or `strict`, then run `dotnet test --project Sources/Test/FSharpTesting/FSharpTesting.fsproj -c Release`. The tests use MSTest on Microsoft.Testing.Platform, which `global.json` selects for `dotnet test`. The platform collects usage data unless `TESTINGPLATFORM_TELEMETRY_OPTOUT` or `DOTNET_CLI_TELEMETRY_OPTOUT` is set to `1`. [Row and columnar mode](https://pcshrosbree.github.io/Trill/row-mode.html) explains the execution modes.

A change under `docs/site` is also checked by the documentation workflow, [`.github/workflows/pages.yml`](.github/workflows/pages.yml). These commands run its diagram tests locally; [docs/site/README.md](docs/site/README.md) describes them and the site's other checks:

```shell
dotnet build docs/site/DiagramTests/DiagramTests.csproj -c Release
dotnet docs/site/DiagramTests/bin/Release/net10.0/DiagramTests.dll
```

The diagram tests read the tag `verification-snapshot-2` with git, and a clone without it, such as a shallow one, fetches it with the command that `DefinitionLinksTests` prints in its failure message.

## What a change needs

- **Tests.** A test of a columnar change compares row, columnar and strict columnar results, and checks `Config.RowModeReporter` where it matters which operators fall back to row mode. Each test isolates one guard, with a control that passes before the change.
- **Generated code.** A change to a `.tt` template makes the same change to its checked-in generated `.cs` file.
- **Diagrams.** If a change alters whether a diagram's row and columnar runs agree, or which diagrams fall back to row mode, update `KnownDifferences` or `KnownRowModeFallbacks` in `docs/site/DiagramTests/BothModesTests.cs`; when a `KnownDifferences` entry changes, add, update or remove the page's "Columnar mode differs" note to match, or `PageNotesMatchTheKnownDifferences` fails.
- **Change log.** Say in your pull request whether it changes Trill's behaviour, and whether the change is breaking. A change is breaking if code that built and ran on Microsoft's Trill now fails to compile, throws, or gives a different result with no error; a fix that makes a throwing or wrong case right is not breaking. You do not need to edit [CHANGELOG.md](CHANGELOG.md). The maintainer adds each entry, and a separate pull request brings the change log up to date before each release.

## How changes land

1. Every change lands through a pull request in this repository.
2. Every required check must pass, and the review must be complete, before a change lands. The required checks are CI's six build-and-test jobs on Linux (x64 and Arm64) and Windows, which build the .NET 10 target and test it on the .NET 10 and .NET 11 runtimes. The two macOS build-and-test jobs run on every pull request too, but are not required; a change does not land if one of them ran and failed.
3. The branch must be up to date with `master`, which keeps a linear history.
4. The maintainer, Peter Shrosbree, reviews every change before it lands.

## Contributor agreement

Unless you say otherwise in your pull request, a contribution you submit for inclusion in this repository is licensed under the [MIT licence](LICENSE), with no additional terms or conditions. There is no contributor licence agreement to sign and no sign-off line to add.

If AI tools wrote a substantial part of your change, please say so in the pull request. This does not stop a change from landing.

## Code of conduct

This project follows the [Contributor Covenant Code of Conduct](CODE_OF_CONDUCT.md). By taking part, you agree to follow it. Report unacceptable behaviour to the maintainer at <trill@rydra.dev>.

## AI assistance

The maintainer's own changes are prepared with AI assistance (Anthropic Claude, OpenAI Codex and Google Gemini), and he reviews every change before it lands.

## Licence

The code is under the [MIT licence](LICENSE). So are this fork's logo and other images in `assets`, which are Peter Shrosbree's own work; see their [README](assets/README.md). [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), adapted from the Contributor Covenant 2.1, is under CC BY 4.0.
