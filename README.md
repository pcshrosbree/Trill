<h1 align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/trill-readme-banner-1280x640-dark.svg">
  <img src="assets/readme/trill-readme-banner-1280x640.svg" alt="Trill" width="100%">
</picture>
</h1>

<p align="center">A maintained fork of Microsoft's Trill, a stream query engine for .NET.</p>

Trill is a one-pass, in-memory streaming analytics engine for .NET, created at Microsoft Research, that runs temporal queries over live or recorded events.

This fork, maintained by Peter Shrosbree, fixes faults in the engine and keeps Trill working on current .NET: it targets .NET 10 and is tested on .NET 10 and .NET 11. Microsoft's last release, in 2021, mistakes .NET 7 and later for .NET Framework. The fork is not affiliated with Microsoft, and it is not StreamInsight, Azure Stream Analytics or Reactive Extensions.

[![CI](https://github.com/pcshrosbree/Trill/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/pcshrosbree/Trill/actions/workflows/ci.yml) [![Docs](https://github.com/pcshrosbree/Trill/actions/workflows/pages.yml/badge.svg?branch=master)](https://pcshrosbree.github.io/Trill/) [![Licence: MIT](https://img.shields.io/badge/licence-MIT-blue.svg)](LICENSE)

## A first query

Each event has a start time and an exclusive end time. This program keeps the events whose value is more than 1, and prints them with their lifetimes:

```csharp
using System.Reactive.Linq;
using Microsoft.StreamProcessing;

var input = new[]
{
    StreamEvent.CreateInterval(1, 5, new Reading { Key = "a", Value = 1 }),
    StreamEvent.CreateInterval(3, 9, new Reading { Key = "b", Value = 2 }),
    StreamEvent.CreateInterval(6, 8, new Reading { Key = "a", Value = 3 }),
}.ToObservable().ToStreamable();

var query = input.Where(e => e.Value > 1);
foreach (var ev in query.ToStreamEventObservable().ToEnumerable())
    if (ev.IsData) Console.WriteLine($"{ev.Payload.Key}:{ev.Payload.Value} [{ev.StartTime}, {ev.EndTime})");

public class Reading { public string Key = ""; public int Value; }
```

```text
b:2 [3, 9)
a:3 [6, 8)
```

Run it in a .NET 10 console project that references the library and the `System.Reactive` package. The [Where](https://pcshrosbree.github.io/Trill/operators/where.html) page shows the same query as a live diagram: drag an input event, and Trill, running in your browser, computes the output again.

<details>
<summary>The same query in F#</summary>

```fsharp
open System.Reactive.Linq
open Microsoft.StreamProcessing

type Reading = { Key: string; Value: int }

let input =
    [| StreamEvent.CreateInterval(1L, 5L, { Key = "a"; Value = 1 })
       StreamEvent.CreateInterval(3L, 9L, { Key = "b"; Value = 2 })
       StreamEvent.CreateInterval(6L, 8L, { Key = "a"; Value = 3 }) |]
        .ToObservable()
        .ToStreamable()

let query = input.Where(fun e -> e.Value > 1)

for ev in query.ToStreamEventObservable().ToEnumerable() do
    if ev.IsData then
        printfn "%s:%d [%d, %d)" ev.Payload.Key ev.Payload.Value ev.StartTime ev.EndTime
```

> **Note:** An F# record runs in [row mode](https://pcshrosbree.github.io/Trill/row-mode.html) today: Trill falls back to row mode for it, and the program prints the same output as the C# program. [Issue #321](https://github.com/pcshrosbree/Trill/issues/321) tracks running F# records in columnar mode.

</details>

## Get started

You need the .NET 10 SDK. Until the first release on NuGet, build the library from source:

```shell
git clone https://github.com/pcshrosbree/Trill.git
dotnet build Trill/Sources/Core/Microsoft.StreamProcessing/Microsoft.StreamProcessing.csproj -c Release
```

To run the first query, create a console project beside the `Trill` folder with `dotnet new console -o FirstQuery`. In the `FirstQuery` folder, add the library and `System.Reactive`:

```shell
dotnet add reference ../Trill/Sources/Core/Microsoft.StreamProcessing/Microsoft.StreamProcessing.csproj
dotnet add package System.Reactive
```

Then replace `Program.cs` with the C# program above, and run `dotnet run`.

The namespace is still `Microsoft.StreamProcessing`. Start with [Reading the diagrams](https://pcshrosbree.github.io/Trill/introduction.html), which explains events and lifetimes, then the [operator reference](https://pcshrosbree.github.io/Trill/operators.html).

## Documentation

- [Operators](https://pcshrosbree.github.io/Trill/operators.html), each with a live diagram computed by Trill.
- Concepts: [row and columnar mode](https://pcshrosbree.github.io/Trill/row-mode.html) and [how Trill compares keys and payloads](https://pcshrosbree.github.io/Trill/equality.html).
- Microsoft's original [guides](docs/microsoft-guides-2018/README.md).
- Microsoft's [samples](https://github.com/microsoft/TrillSamples), which use Microsoft's 2019 package, not this fork.
- Background: the [VLDB paper](https://www.microsoft.com/en-us/research/wp-content/uploads/2016/02/trill-vldb2015.pdf) and the [IEEE Data Engineering Bulletin article](https://www.microsoft.com/en-us/research/wp-content/uploads/2016/07/trill-debull.pdf).

## Differences from Microsoft's Trill

The fork changes some default behaviour, and checkpoints from earlier versions must be rebuilt by replaying their input, as must binary streams that hold keys whose hashes changed or types whose serialized form changed: [CHANGELOG.md](CHANGELOG.md) lists these breaking changes first, then the other changes. It targets .NET 10 only and requires Roslyn 5.13.0 or later.

## Status

- **Works:** CI builds the .NET 10 target and tests it on the .NET 10 and .NET 11 runtimes, on Linux (x64 and Arm64), Windows and macOS.
- **Known faults:** some queries can still hang, or give wrong results with no error. The [open issues](https://github.com/pcshrosbree/Trill/issues) describe the ones found so far.
- **Not yet:** a NuGet package. Build from source for now.
- **Next:** the first release, as the package `Rydra.Trill` with the same namespace, and more engine fixes.

## Help, security and contributing

- Questions, bugs and ideas: [GitHub issues](https://github.com/pcshrosbree/Trill/issues).
- Security: do not open a public issue; report privately, as [SECURITY.md](SECURITY.md) describes.
- Contributing: [CONTRIBUTING.md](CONTRIBUTING.md) says how changes land.

## Credits and licence

Trill was created at Microsoft Research. This fork starts from commit `b3d6b9bb48` of [microsoft/Trill](https://github.com/microsoft/Trill); see [Microsoft's original README](https://github.com/microsoft/Trill/blob/b3d6b9bb48fad935d3a862ef0a0b072b80a647fb/README.md). Some changes come from the `modernize-net10` branch of [Amir Burbea's fork](https://github.com/amirburbea/Trill), with him as their author.

The code is under the [MIT licence](LICENSE): Copyright (c) Microsoft Corporation. All rights reserved. Copyright (c) 2026 Peter Shrosbree. This fork's logo and other images are Peter Shrosbree's own work, copyright (c) 2026. They are under the same MIT licence, which grants no right in the name "Trill"; [assets/README.md](assets/README.md) says how the project uses them.
