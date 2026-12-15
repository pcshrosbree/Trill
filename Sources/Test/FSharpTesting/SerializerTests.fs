/// F# values through the engine's state serializer, the one checkpoints use. A value comes back equal by F#'s
/// equality, or its type is refused with a SerializationException. Losing data silently is #283.
module FSharpTesting.SerializerTests

open System.IO
open System.Runtime.Serialization
open Microsoft.StreamProcessing.Serializer
open Microsoft.VisualStudio.TestTools.UnitTesting
open FSharpTesting.Harness

/// #283 shows as the values coming back at their defaults, or as no refusal.
let private issue283 (shows: Outcome<'R> -> bool) =
    Some { Issue = "#283"; Modes = allModes; Shows = shows }

let private roundTrip (values: 'T list) =
    let serializer = StreamSerializer.Create<'T>()

    values
    |> List.map (fun v ->
        use stream = new MemoryStream()
        serializer.Serialize(stream, v)
        stream.Position <- 0L
        serializer.Deserialize(stream))

/// Checks that the values come back unchanged; `defaults` is what #283 gives back instead.
let private roundTrips (values: 'T list) (defaults: 'T list) =
    expect (issue283 (returned defaults)) (returned values) (fun () -> roundTrip values)

/// The refusal of a type whose state is in a read-only field: the message names the type and the field.
let private readOnlyRefusal (typeName: string) (field: string) =
    raised<SerializationException, unit> (fun e ->
        e.Message.StartsWith(sprintf "Type '%s' cannot be serialized" typeName)
        && e.Message.Contains(sprintf "read-only compiler-generated fields (%s)" field))

let private refusedByResolver (typeName: string) =
    raised<SerializationException, unit> (fun e -> e.Message = sprintf "Type '%s' is not supported by the resolver." typeName)

[<TestClass>]
type SerializerTests() =

    [<TestMethod>]
    member _.``Controls: an int and a tuple round-trip``() =
        expect None (returned [ 2; 0 ]) (fun () -> roundTrip [ 2; 0 ])
        expect None (returned [ (1, 2) ]) (fun () -> roundTrip [ (1, 2) ])

    [<TestMethod>]
    member _.``A CLIMutable record round-trips``() =
        let values = [ { MK = 1; MV = 2 } ]
        expect None (returned values) (fun () -> roundTrip values)

    [<TestMethod>]
    member _.``A value option round-trips``() =
        roundTrips [ ValueSome 2; ValueNone ] [ ValueNone; ValueNone ]

    [<TestMethod>]
    member _.``A struct record round-trips``() =
        roundTrips [ { SK = 1; SV = 2 } ] [ { SK = 0; SV = 0 } ]

    [<TestMethod>]
    member _.``A struct union round-trips``() =
        roundTrips [ SSmall(1, 2); SBig(3, 4) ] [ SSmall(0, 0); SSmall(0, 0) ]

    [<TestMethod>]
    member _.``An option is refused, naming its read-only field``() =
        expect
            (issue283 (returned ()))
            (readOnlyRefusal "Microsoft.FSharp.Core.FSharpOption`1[System.Int32]" "FSharpOption`1.value")
            (fun () -> StreamSerializer.Create<int option>() |> ignore)

    [<TestMethod>]
    member _.``A record is refused``() =
        expect None (refusedByResolver "FSharpTesting.Rec") (fun () -> StreamSerializer.Create<Rec>() |> ignore)

    [<TestMethod>]
    member _.``An enum-like union is refused``() =
        expect None (refusedByResolver "FSharpTesting.Color") (fun () -> StreamSerializer.Create<Color>() |> ignore)
