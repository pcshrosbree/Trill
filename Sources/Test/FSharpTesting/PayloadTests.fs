/// F# types as payloads through a Where: the rows in every mode, and which types run columnar.
module FSharpTesting.PayloadTests

open System
open System.Linq.Expressions
open Microsoft.StreamProcessing
open Microsoft.VisualStudio.TestTools.UnitTesting
open FSharpTesting.Harness

/// A static member, so that F# turns the lambda argument into an expression tree.
type private Through =
    /// Compares payload values, because columnar execution rebuilds class instances.
    static member Where(values: 'T list, keep: Expression<Func<'T, bool>>, kept: 'T list, notColumnar: string option) =
        let input = values |> List.mapi (fun i v -> iv (int64 i) (int64 i + 10L) v)

        let expected =
            input
            |> List.filter (fun e -> List.contains e.Payload kept)
            |> List.map (fun e -> (e.StartTime, e.EndTime, string e.Payload))

        let output = rows ((ingress input).Where(keep)) |> List.map (fun (s, e, p) -> (s, e, string p))
        equal expected output

        match mode, notColumnar with
        | Row, _
        | _, None -> equal [] (distinctReports ())
        | _, Some reason -> equal [ "TypeNotColumnar | " + reason ] (distinctReports ())

[<TestClass>]
type PayloadTests() =

    [<TestMethod>]
    member _.``A class with public fields runs columnar``() =
        let a = Cls(1, Some 1, { RK = 1; RV = 1 }, Small(1, 1), (1, 1))
        let b = Cls(2, None, { RK = 2; RV = 2 }, Big(2, 2), (2, 2))
        Through.Where([ a; b ], (fun p -> p.K > 1), [ b ], None)

    [<TestMethod>]
    member _.``A record falls back: its fields are not public``() =
        Through.Where(
            [ { RK = 1; RV = 1 }; { RK = 2; RV = 2 } ],
            (fun p -> p.RK > 1),
            [ { RK = 2; RV = 2 } ],
            Some "FSharpTesting.Rec | field RK@ is not public"
        )

    [<TestMethod>]
    member _.``A CLIMutable record falls back: its fields are not public``() =
        Through.Where(
            [ { MK = 1; MV = 1 }; { MK = 2; MV = 2 } ],
            (fun p -> p.MK > 1),
            [ { MK = 2; MV = 2 } ],
            Some "FSharpTesting.RecM | field MK@ is not public"
        )

    [<TestMethod>]
    member _.``A struct record falls back: its fields are not public``() =
        Through.Where(
            [ { SK = 1; SV = 1 }; { SK = 2; SV = 2 } ],
            (fun p -> p.SK > 1),
            [ { SK = 2; SV = 2 } ],
            Some "FSharpTesting.RecS | field SK@ is not public"
        )

    [<TestMethod>]
    member _.``A union falls back: its type is abstract``() =
        Through.Where(
            [ Small(1, 1); Big(2, 2) ],
            (fun p -> p.IsBig),
            [ Big(2, 2) ],
            Some "FSharpTesting.Uni | the type is abstract or an interface"
        )

    [<TestMethod>]
    member _.``An enum-like union falls back: its tag is not public``() =
        Through.Where([ Red; Blue ], (fun p -> p.IsBlue), [ Blue ], Some "FSharpTesting.Color | field _tag is not public")

    [<TestMethod>]
    member _.``A struct union falls back: its fields are not public``() =
        Through.Where(
            [ SSmall(1, 1); SBig(2, 2) ],
            (fun p -> p.IsSBig),
            [ SBig(2, 2) ],
            Some "FSharpTesting.SUni | field _ssk is not public"
        )

    [<TestMethod>]
    member _.``An option falls back: its value is not public``() =
        Through.Where(
            [ Some 1; Some 2 ],
            (fun p -> p.Value > 1),
            [ Some 2 ],
            Some "Microsoft.FSharp.Core.FSharpOption`1[System.Int32] | field value is not public"
        )

    [<TestMethod>]
    member _.``A value option falls back: its fields are not public``() =
        Through.Where(
            [ ValueSome 1; ValueSome 2 ],
            (fun p -> p.Value > 1),
            [ ValueSome 2 ],
            Some "Microsoft.FSharp.Core.FSharpValueOption`1[System.Int32] | field item is not public"
        )

    [<TestMethod>]
    member _.``A member val class falls back: its backing fields are not public``() =
        let a = ClsPlain(K = 1, V = 1)
        let b = ClsPlain(K = 2, V = 2)
        Through.Where([ a; b ], (fun p -> p.K > 1), [ b ], Some "FSharpTesting.ClsPlain | field K@ is not public")
