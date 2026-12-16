/// Struct-tuple patterns and their workaround in Where predicates.
module FSharpTesting.LambdaTests

open System
open Microsoft.StreamProcessing
open Microsoft.VisualStudio.TestTools.UnitTesting
open FSharpTesting.Harness

let private payloads = [ struct (1, 2); struct (3, 1); struct (2, 2) ]

let private expected = [ struct (1, 2); struct (2, 2) ]

let private input = payloads |> List.mapi (fun i p -> iv (int64 i) 20L p)

let private kept (query: unit -> (int64 * int64 * struct (int * int)) list) () =
    query () |> List.map (fun (_, _, p) -> p)

/// The workaround: a named function takes the struct tuple apart, so the lambda holds only a call.
let private lte (struct (x, y): struct (int * int)) = x <= y

/// FSharp.Core throws while converting the predicate to an expression tree; fixed upstream for FSharp.Core 11.0.200.
let private structTuplePattern =
    Some
        { Issue = "dotnet/fsharp issue 20884"
          Modes = allModes
          Shows =
            raised<ArgumentException, _> (fun e ->
                e.GetType() = typeof<ArgumentException>
                && e.ParamName = "index"
                && e.Message.StartsWith(
                    "The tuple index '1' was out of range for tuple type 'System.ValueTuple`2[",
                    StringComparison.Ordinal
                )) }

[<TestClass>]
type LambdaTests() =

    [<TestMethod>]
    member _.``a struct-tuple pattern in a Where``() =
        expect
            structTuplePattern
            (returned expected)
            (kept (fun () -> rows ((ingress input).Where(fun (p: struct (int * int)) -> let struct (x, y) = p in x <= y))))

    [<TestMethod>]
    member _.``a named function over a struct tuple in a Where``() =
        expect None (returned expected) (kept (fun () -> rows ((ingress input).Where(fun p -> lte p))))
