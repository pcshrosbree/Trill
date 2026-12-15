/// F# values as grouping keys over int payloads, checked against counts recorded from a row-mode run.
/// A comparison with a live int-key query would miss a wrong result that every key type shares.
module FSharpTesting.KeyTests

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

/// Expands each (start, end, key * 1000 + count) into the two rows row mode gives for it: an end edge, and a start
/// edge whose end is StreamEvent.InfinitySyncTime.
let private rowModeRows (counts: (int64 * int64 * int) list) =
    counts
    |> List.collect (fun (s, e, v) -> [ (s, e, v); (s, StreamEvent.InfinitySyncTime, v) ])
    |> List.sort

/// Counts over [1,10), [2,11) and [3,12) of 1, 0, 0: key 1 once, the empty key once, twice, once.
let private rows100 =
    rowModeRows [ (1L, 10L, 1001); (2L, 3L, -999); (3L, 11L, -998); (11L, 12L, -999) ]

/// The same for 1, 2, 2: key 1 once, key 2 once, twice, once.
let private rows122 =
    rowModeRows [ (1L, 10L, 1001); (2L, 3L, 2001); (3L, 11L, 2002); (11L, 12L, 2001) ]

[<TestClass>]
type KeyTests() =

    [<TestMethod>]
    member _.``An int key counts as row mode does``() =
        expect None (returned rows100) (fun () -> countByInt [ 1; 0; 0 ])
        expect None (returned rows122) (fun () -> countByInt [ 1; 2; 2 ])

    [<TestMethod>]
    member _.``A value option key, ValueNone included, counts as an int key does``() =
        expect None (returned rows100) (fun () -> countByValueOption [ 1; 0; 0 ])

    [<TestMethod>]
    member _.``An option key with no None counts as an int key does``() =
        expect None (returned rows122) (fun () -> countByOption [ 1; 2; 2 ])

    [<TestMethod>]
    member _.``An option key, None included, counts as an int key does``() =
        expect None (returned rows100) (fun () -> countByOption [ 1; 0; 0 ])
