/// F# structural equality and inequality in a columnar Where (#155).
module FSharpTesting.EqualityTests

open System
open System.Linq.Expressions
open Microsoft.StreamProcessing
open Microsoft.VisualStudio.TestTools.UnitTesting
open FSharpTesting.Harness

let private payloads =
    [ Cls(1, Some 1, { RK = 1; RV = 1 }, Small(1, 1), (1, 1))
      Cls(2, Some 2, { RK = 2; RV = 2 }, Big(2, 2), (2, 2))
      Cls(3, None, { RK = 1; RV = 1 }, Small(1, 1), (1, 1)) ]

/// Code generation declines F#'s structural = and <> (#155): columnar mode falls back to row mode, and strict mode,
/// which turns off the fallback, throws naming the declined operator.
let private declined = "__trill_declined_operator__"

type private Kept =
    /// Compares the keys kept by Where with those F# selects.
    static member Where(known, keep: Expression<Func<Cls, bool>>, accept: Cls -> bool) =
        Kept.Run(known, returned, keep, accept)

    /// As Where, for an operator code generation declines.
    static member WhereDeclined(keep: Expression<Func<Cls, bool>>, accept: Cls -> bool) =
        Kept.Run(None, (fun expected -> declinedInStrict declined (returned expected)), keep, accept)

    static member private Run(known, correct: int list -> Outcome<int list> -> bool, keep: Expression<Func<Cls, bool>>, accept: Cls -> bool) =
        let expected = payloads |> List.filter accept |> List.map (fun p -> p.K)
        let input = payloads |> List.map (fun p -> iv (int64 p.K) 20L p)
        expect known (correct expected) (fun () -> rows ((ingress input).Where(keep)) |> List.map (fun (_, _, p) -> p.K))

[<TestClass>]
type EqualityTests() =

    [<TestMethod>]
    member _.``= on an int field``() =
        Kept.Where(None, (fun p -> p.K = 2), (fun p -> p.K = 2))

    [<TestMethod>]
    member _.``= on an option field``() =
        Kept.WhereDeclined((fun p -> p.O = Some 1), (fun p -> p.O = Some 1))

    [<TestMethod>]
    member _.``<> on an option field``() =
        Kept.WhereDeclined((fun p -> p.O <> Some 1), (fun p -> p.O <> Some 1))

    [<TestMethod>]
    member _.``= on a record field``() =
        Kept.WhereDeclined((fun p -> p.R = { RK = 1; RV = 1 }), (fun p -> p.R = { RK = 1; RV = 1 }))

    [<TestMethod>]
    member _.``= on a union field``() =
        Kept.WhereDeclined((fun p -> p.U = Small(1, 1)), (fun p -> p.U = Small(1, 1)))

    [<TestMethod>]
    member _.``= on a tuple field``() =
        Kept.WhereDeclined((fun p -> p.T = (1, 1)), (fun p -> p.T = (1, 1)))
