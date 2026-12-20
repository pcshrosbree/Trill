# Packaging and publishing Rydra.Trill

> **TL;DR:** This fork ships as the NuGet package `Rydra.Trill`, built with `dotnet pack` from the engine's project file. Versions follow Semantic Versioning, taken from git tags by MinVer. The assembly keeps the name, namespace and strong-name key of `Microsoft.StreamProcessing`. Every release is a preview first, and publishing uses nuget.org's trusted publishing with the owner's approval.

This page is for maintainers. It sets out how the package is built, versioned and published, and why. Each rule links to the guidance it follows.

## What the package contains

- **Package id:** `Rydra.Trill`. This fork is not affiliated with Microsoft. Microsoft's own package, `Trill`, was last released in 2021.
- **One assembly,** `Microsoft.StreamProcessing.dll`, for `net10.0` only, built for AnyCPU. It is pure managed code, so the same file runs on Windows, Linux and macOS, on x64 and Arm64. There are no per-platform builds.
- **The assembly name and namespace stay `Microsoft.StreamProcessing`,** so existing code keeps its `using` directives. The fork changes some behaviour; the repository's README lists the changes. A project must not reference both `Trill` and `Rydra.Trill`: they contain the same assembly.
- **Its dependency is the Roslyn compiler,** `Microsoft.CodeAnalysis.CSharp`, which the engine uses at run time to compile columnar code. Roslyn's package pins `Microsoft.CodeAnalysis.Common` to its exact version, so an application that uses Roslyn itself must use the same version. Choose the version with care, and name it in the release notes.
- **The provider project is not shipped.** The engine does not reference it.

## Build from the project file

Pack the engine project with `dotnet pack`; the old `StreamProcessing.nuspec` is retired. Microsoft's authoring guidance says: "DO create an SDK-style project and create (pack) your package using Visual Studio or the dotnet CLI" ([package authoring best practices](https://learn.microsoft.com/en-us/nuget/create-packages/package-authoring-best-practices)).

Keep the package metadata in the project file:

| Property | Value |
|---|---|
| `PackageId` | `Rydra.Trill` (set it explicitly; the default would be the assembly name) |
| `Authors`, `Description`, `PackageTags` | the fork's own; the description says the package is an independent fork |
| `PackageProjectUrl` | the operator documentation site, `https://pcshrosbree.github.io/Trill/` |
| `RepositoryUrl` | `https://github.com/pcshrosbree/Trill`, recorded by Source Link |
| `PackageLicenseExpression` | `MIT`, with `LICENSE` also packed |
| `Copyright` | the two notices in `LICENSE`: Microsoft's, which MIT requires to stay, and Peter Shrosbree's for the fork's changes |
| `PackageReadmeFile` | a short package README |
| `PackageIcon` | a 128x128 PNG from `assets/icon/` |
| `PackageReleaseNotes` | at a release, one line linking to that version's section of `CHANGELOG.md` at its tag |

Do not use `licenseUrl` or require licence acceptance: `licenseUrl` is deprecated, and MIT needs no acceptance ([best practices](https://learn.microsoft.com/en-us/nuget/create-packages/package-authoring-best-practices)). MIT asks that "the above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software", so Microsoft's notice stays.

**The package README** is not the repository README. nuget.org renders images only from allowed hosts, so use absolute URLs such as `raw.githubusercontent.com`. A README fixed after publishing needs a new package version ([package README on nuget.org](https://learn.microsoft.com/en-us/nuget/nuget-org/package-readme-on-nuget-org)).

**Brand use:** use only the fork's own icon and marks, from `assets/`; `assets/README.md` is the logo usage guide. nuget.org's terms discourage Microsoft word marks in package names, and forbid Microsoft logos without a licence ([nuget.org terms](https://www.nuget.org/policies/Terms)).

## Versions

Versions follow [Semantic Versioning 2.0](https://semver.org/), as .NET's library guidance recommends ([versioning](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/versioning)):

- **MAJOR** for a breaking change: a public API change, or a change in behaviour that users rely on, such as a checkpoint format that older versions cannot read.
- **MINOR** for new features.
- **PATCH** for fixes.

[MinVer](https://github.com/adamralph/minver) computes the version from git tags at build time. It is referenced with `PrivateAssets="All"`, so it is not a dependency of the package. MinVer's defaults match .NET's guidance:

| Version | Value | Why |
|---|---|---|
| Package version | `2.0.0`, or `2.0.0-preview.1` for a preview | what users see and reference |
| `AssemblyVersion` | `2.0.0.0`: the major version only | "CONSIDER only including a major version in the AssemblyVersion"; it must still change with each major version ("DO NOT have a fixed AssemblyVersion") |
| `FileVersion` | `2.0.0.<CI run number>` | "CONSIDER including a continuous integration build number as the AssemblyFileVersion revision" |
| `InformationalVersion` | the package version and the commit, set by the SDK | "AVOID setting the assembly informational version yourself" |

The first release of this fork is 2.0.0. Microsoft's `Trill` packages used dates as versions (2018.3.1.4 to 2021.7.22.1), but their assembly version was always `1.0.0.0`. Starting at 2.0 lets anyone tell the two assemblies apart, and marks the fork's breaking changes: .NET 10 only, behaviour fixes, and a newer compiler dependency.

**To cut a release,** tag the commit on `master` with its version, for example `v2.0.0-preview.1`. Untagged commits build as prereleases of the next version. CI must clone the full history (`fetch-depth: 0`) or MinVer cannot see the tags.

## Strong naming

The assembly is strong-named with `Sources/TrillKey.snk`, the key pair Microsoft checked into this repository. Keep it:

- .NET's guidance says: "DO NOT add, remove, or change the strong naming key. Modifying an assembly's strong naming key changes the assembly's identity and breaks compiled code that uses it." ([strong naming](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/strong-naming))
- A strong-named assembly that references an unsigned one gets compiler warning CS8002, so users who strong-name their own code need ours signed.
- Checking in the key pair is normal for open-source libraries: "CONSIDER adding the strong naming key pair (public + private) to your source control system." A strong name is an identity, not a security measure; nuget.org signs every package it hosts.

Sign fully on every operating system, so that the packed assembly does not depend on where it was built.

## Symbols and Source Link

- Publish a symbol package (`.snupkg`) beside the package (`IncludeSymbols`, `SymbolPackageFormat` = `snupkg`). nuget.org's symbol server takes portable PDBs only ([symbol packages](https://learn.microsoft.com/en-us/nuget/create-packages/symbol-packages-snupkg)).
- Source Link is built into the .NET SDK for GitHub. Set `PublishRepositoryUrl`, so a debugger can fetch the exact sources from GitHub ([Source Link](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/sourcelink)).
- Set `ContinuousIntegrationBuild` only in CI, where `GITHUB_ACTIONS` is `true`. It makes builds deterministic, but on a developer's machine it stops the debugger finding local sources ([MSBuild properties](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props)).

## Checks before publishing

- **Package validation:** set `EnablePackageValidation`. After the first stable release, also validate against it as a baseline, to catch breaking changes ([package validation](https://learn.microsoft.com/en-us/dotnet/fundamentals/apicompat/package-validation/overview)).
- **Install test:** CI packs the package, installs it into a new project on Windows, Linux and macOS, and runs a query that must run in columnar mode, not fall back to row mode.
- **Dependency audit:** on `net10.0`, NuGet audits transitive dependencies for known vulnerabilities ([auditing packages](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages)). `Sources/Directory.Build.props` treats every warning as an error, so an audit finding (NU1901 to NU1904) fails the build and the pack: no known vulnerability ships.
- **Inspect the package** in NuGet Package Explorer before the first release of each major version: check the metadata, the icon, the README, and that Source Link resolves.

## Publishing

The publish workflow does not exist yet. It will be added for the first release, and it follows these rules.

- **Preview first.** Every major version ships as a preview before it ships stable. A stable package cannot depend on a prerelease package.
- **Nothing is published without the owner's approval.** The publish workflow runs in a GitHub environment that requires it.
- **No long-lived API key.** Use [trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing): the workflow exchanges a GitHub OIDC token for a nuget.org API key "valid for **1 hour**". The nuget.org policy names this repository, the workflow file and the environment.
- **No author signing.** nuget.org signs every package it accepts, and author signing needs a certificate from a certificate authority.
- **A published version is permanent.** "nuget.org does not support permanent deletion of packages." A bad version can be unlisted or deprecated, but anyone can still install it by its exact version ([deleting packages](https://learn.microsoft.com/en-us/nuget/nuget-org/policies/deleting-packages)). Check before you push.

## Release checklist

1. `master` is green in CI, and the install test passed on every operating system.
2. The commit's macOS build-and-test jobs are green in CI or, if no macOS runner took them, the same tests run on a Mac at that commit give the same totals as the Ubuntu job.
3. `CHANGELOG.md` has a section for the version, naming the changes, any breaking change and the Roslyn version. It is brought up to date in a pull request of its own; other pull requests do not edit it.
4. Tag the commit `vX.Y.Z` or `vX.Y.Z-preview.N`, and push the tag.
5. The publish workflow packs from the tag and waits for approval.
6. After publishing, check the package page: version, icon, README, dependencies and symbols.
