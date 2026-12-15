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

/// #155 shows as the result of comparing references: no payload is equal to a new value, all are unequal.
let private issue155 (wrongKeys: int list) =
    Some { Issue = "#155"; Modes = columnarModes; Shows = returned wrongKeys }

type private Kept =
    /// Compares the keys kept by Where with those F# selects.
    static member Where(known, keep: Expression<Func<Cls, bool>>, accept: Cls -> bool) =
        let expected = payloads |> List.filter accept |> List.map (fun p -> p.K)
        let input = payloads |> List.map (fun p -> iv (int64 p.K) 20L p)
        expect known (returned expected) (fun () -> rows ((ingress input).Where(keep)) |> List.map (fun (_, _, p) -> p.K))

[<TestClass>]
type EqualityTests() =

    [<TestMethod>]
    member _.``= on an int field``() =
        Kept.Where(None, (fun p -> p.K = 2), (fun p -> p.K = 2))

    [<TestMethod>]
    member _.``= on an option field``() =
        Kept.Where(issue155 [], (fun p -> p.O = Some 1), (fun p -> p.O = Some 1))

    [<TestMethod>]
    member _.``<> on an option field``() =
        Kept.Where(issue155 [ 1; 2; 3 ], (fun p -> p.O <> Some 1), (fun p -> p.O <> Some 1))

    [<TestMethod>]
    member _.``= on a record field``() =
        Kept.Where(issue155 [], (fun p -> p.R = { RK = 1; RV = 1 }), (fun p -> p.R = { RK = 1; RV = 1 }))

    [<TestMethod>]
    member _.``= on a union field``() =
        Kept.Where(issue155 [], (fun p -> p.U = Small(1, 1)), (fun p -> p.U = Small(1, 1)))

    [<TestMethod>]
    member _.``= on a tuple field``() =
        Kept.Where(issue155 [], (fun p -> p.T = (1, 1)), (fun p -> p.T = (1, 1)))
