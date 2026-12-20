# Get started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The library is not on NuGet yet, so build it from source:

```shell
git clone https://github.com/pcshrosbree/Trill.git
dotnet build Trill/Sources/Core/Microsoft.StreamProcessing/Microsoft.StreamProcessing.csproj -c Release
```

A NuGet package will follow with the fork's first release. The namespace is still `Microsoft.StreamProcessing`.

## A first query

Each event has a start time and an exclusive end time. This program keeps the events whose value is more than 1, and prints them with their lifetimes.

Create a console project beside the `Trill` folder, and add the library and the `System.Reactive` package to it. Then replace its program file with the program below, and run it with `dotnet run`.

# [C#](#tab/csharp)

```shell
dotnet new console -o FirstQuery
cd FirstQuery
dotnet add reference ../Trill/Sources/Core/Microsoft.StreamProcessing/Microsoft.StreamProcessing.csproj
dotnet add package System.Reactive
```

`Program.cs`:

[!code-csharp[](../Samples/FirstQuery/Program.cs?range=6-)]

It prints:

[!code-text[](../Samples/FirstQuery/FirstQuery.out)]

# [F#](#tab/fsharp)

```shell
dotnet new console -lang "F#" -o FirstQueryFs
cd FirstQueryFs
dotnet add reference ../Trill/Sources/Core/Microsoft.StreamProcessing/Microsoft.StreamProcessing.csproj
dotnet add package System.Reactive
```

`Program.fs`:

[!code-fsharp[](../Samples/FirstQueryFs/Program.fs?range=6-)]

It prints:

[!code-text[](../Samples/FirstQueryFs/FirstQueryFs.out)]

> **Note:** An F# record runs in [row mode](row-mode.md) today: Trill falls back to row mode for it, and the program prints the same output as the C# program. [Issue #321](https://github.com/pcshrosbree/Trill/issues/321) tracks running F# records in columnar mode.

---

`a:1` is dropped, because its value is not more than 1, and `b:2` and `a:3` keep their lifetimes. The [Where](operators/where.md) page shows this query as a live diagram.

## HelloWorld

HelloWorld is a port of Microsoft's [HelloWorld sample](https://github.com/microsoft/TrillSamples/tree/master/TrillSamples/HelloWorld). The F# version is this fork's translation of that port. It finds the times when a sensor's reading rises above 42.

What it does:

- `HistoricData` (`historicData` in F#) holds ten readings, one per tick. `CreateStream` (`createStream`) turns each reading into an event from its `Time` to `Time + 1`.
- `Multicast` lets the query read its input twice.
- `AlterEventLifetime(s => s + 1, 1)` (in F#, `AlterEventLifetime((fun s -> s + 1L), 1L)`) moves each reading one tick later, onto the next reading's tick.
- The query keeps the readings above the threshold, and the moved readings below it. `Join` pairs each reading above the threshold with the moved reading on the same tick: the reading just before it, if that one was below.
- Each pair becomes an event with the time, the low value and the high value.

It is in the clone. Run it from the folder that holds `Trill`; from the first query's project folder, that is:

# [C#](#tab/csharp)

```shell
cd ..
dotnet run --project Trill/docs/site/Samples/HelloWorld
```

`Program.cs`:

[!code-csharp[](../Samples/HelloWorld/Program.cs)]

It prints:

[!code-text[](../Samples/HelloWorld/HelloWorld.out)]

# [F#](#tab/fsharp)

```shell
cd ..
dotnet run --project Trill/docs/site/Samples/HelloWorldFs
```

`Program.fs`:

[!code-fsharp[](../Samples/HelloWorldFs/Program.fs)]

It prints the same lines as the C# program. `Crossing` overrides `ToString` so that its events print as the C# program's anonymous type does:

[!code-text[](../Samples/HelloWorldFs/HelloWorldFs.out)]

---

The reading rises above 42 at time 5, from 30 to 45, and at time 9, from 35 to 60. The fall at time 7 does not appear: the query looks only for rises. Unlike the first query, HelloWorld prints punctuations as well as data, so its last line is a punctuation.

Its `Join` runs in row mode: Trill reports it as `NotSupported`, because `SensorReading` overrides `Equals` ([How Trill compares keys and payloads](equality.md)).

## Next steps

- [Reading the diagrams](introduction.md) explains how the diagrams draw events and their lifetimes.
- [Operators](operators.md): the operator pages, grouped by category, each with a live diagram computed by Trill.
- The [API reference](xref:Microsoft.StreamProcessing) lists the library's public API, with its documentation comments.
