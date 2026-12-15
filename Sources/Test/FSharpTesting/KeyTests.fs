/// F# values as grouping keys over int payloads, each checked against the same count grouped by an int key.
module FSharpTesting.KeyTests

open System
open Microsoft.StreamProcessing
open Microsoft.VisualStudio.TestTools.UnitTesting
open FSharpTesting.Harness

/// Builds the keys from int payloads: a positive payload is its own key, any other is the empty key.
type Keys =
    static member Option(x: int) = if x > 0 then Some x else None
    static member ValueOption(x: int) = if x > 0 then ValueSome x else ValueNone
    static member Int(x: int) = if x > 0 then x else -1

let private timed (values: int list) =
    values |> List.mapi (fun i v -> iv (int64 i + 1L) (int64 i + 10L) v)

/// Counts per key, as key * 1000 + count; -1 stands for the empty key.
let private countByInt (values: int list) =
    rows (
        (ingress (timed values))
            .GroupAggregate((fun x -> Keys.Int x), (fun w -> w.Count()), (fun g n -> g.Key * 1000 + int n))
    )
    |> List.sort

let private countByOption (values: int list) =
    rows (
        (ingress (timed values))
            .GroupAggregate(
                (fun x -> Keys.Option x),
                (fun w -> w.Count()),
                (fun g n -> (if g.Key.IsSome then g.Key.Value else -1) * 1000 + int n)
            )
    )
    |> List.sort

let private countByValueOption (values: int list) =
    rows (
        (ingress (timed values))
            .GroupAggregate(
                (fun x -> Keys.ValueOption x),
                (fun w -> w.Count()),
                (fun g n -> (if g.Key.IsSome then g.Key.Value else -1) * 1000 + int n)
            )
    )
    |> List.sort

/// The first two frames of a stack trace, without file names.
let private topFrames (e: exn) =
    if isNull e.StackTrace then
        []
    else
        e.StackTrace.Split('\n')
        |> Array.map (fun l -> l.Trim())
        |> Array.truncate 2
        |> Array.map (fun l -> l.Split(" in ").[0])
        |> List.ofArray

/// #206 shows as a NullReferenceException from the grouping operator's work on the option key: in row mode in a
/// compiled lambda over the option that GroupNestedPipe calls, in the columnar modes in the generated group class.
let private issue206 =
    let shows (e: System.NullReferenceException) =
        match topFrames e with
        | first :: _ when Text.RegularExpressions.Regex.IsMatch(first, @"^at GeneratedGroupStreamable_\d+\.OnNext\(") ->
            true
        | [ first; second ] ->
            first.StartsWith "at lambda_method"
            && first.EndsWith "FSharpOption`1)"
            && second.StartsWith "at Microsoft.StreamProcessing.GroupNestedPipe`3.OnNext("
        | _ -> false

    Some { Issue = "#206"; Modes = allModes; Shows = raised<System.NullReferenceException, _> shows }

[<TestClass>]
type KeyTests() =

    [<TestMethod>]
    member _.``A value option key, ValueNone included, counts as an int key does``() =
        let expected = countByInt [ 1; 0; 0 ]
        expect None (returned expected) (fun () -> countByValueOption [ 1; 0; 0 ])

    [<TestMethod>]
    member _.``An option key with no None counts as an int key does``() =
        let expected = countByInt [ 1; 2; 2 ]
        expect None (returned expected) (fun () -> countByOption [ 1; 2; 2 ])

    [<TestMethod>]
    member _.``An option key, None included, counts as an int key does``() =
        let expected = countByInt [ 1; 0; 0 ]
        expect issue206 (returned expected) (fun () -> countByOption [ 1; 0; 0 ])
