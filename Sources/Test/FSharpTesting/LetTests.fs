/// F#'s `let` in a lambda, printed by code generation as one C# expression.
module FSharpTesting.LetTests

open System
open System.Linq
open System.Linq.Expressions
open Microsoft.FSharp.Linq.RuntimeHelpers
open Microsoft.FSharp.Quotations
open Microsoft.StreamProcessing
open Microsoft.StreamProcessing.Aggregates
open Microsoft.VisualStudio.TestTools.UnitTesting
open FSharpTesting.Harness

/// One lambda as the compiled F# function and as the tree F# makes for a method call (FSharp.Core's converter, as
/// the compiler uses it for an Expression argument). The F# function is what each test expects.
type private L =
    static member One<'A, 'R>([<ReflectedDefinition(true)>] q: Expr<'A -> 'R>) =
        match q.Raw with
        | Patterns.WithValue(f, _, Patterns.Lambda(x, body)) ->
            let tree =
                LeafExpressionConverter.QuotationToExpression(Expr.NewDelegate(typeof<Func<'A, 'R>>, [ x ], body))
                :?> Expression<Func<'A, 'R>>

            (f :?> 'A -> 'R), tree
        | _ -> failwith "expected a lambda"

    static member Two<'A, 'B, 'R>([<ReflectedDefinition(true)>] q: Expr<'A -> 'B -> 'R>) =
        match q.Raw with
        | Patterns.WithValue(f, _, Patterns.Lambda(x, Patterns.Lambda(y, body))) ->
            let tree =
                LeafExpressionConverter.QuotationToExpression(Expr.NewDelegate(typeof<Func<'A, 'B, 'R>>, [ x; y ], body))
                :?> Expression<Func<'A, 'B, 'R>>

            (f :?> 'A -> 'B -> 'R), tree
        | _ -> failwith "expected a two-argument lambda"

let mutable private calls = 0

let counted (c: Cls) =
    calls <- calls + 1
    c.K

let cls k = Cls(k, None, { RK = 0; RV = 0 }, Small(0, 0), (k, 2))

let private events () =
    [ iv 1L 5L (cls 1); iv 3L 9L (cls 2); iv 6L 8L (cls 3) ]

/// The rows Trill keeps, as (start, end, K).
let private kept (query: IStreamable<Empty, Cls>) =
    rows query |> List.map (fun (s, e, p) -> (s, e, p.K))

/// The rows the F# function keeps from the same events, on fresh payloads.
let private fsharpKeeps (f: Cls -> bool) =
    events () |> List.filter (fun e -> f e.Payload) |> List.map (fun e -> (e.StartTime, e.EndTime, e.Payload.K))

let private noReports () = equal [] (distinctReports ())

/// In Columnar mode, code generation failed and the query fell back. Row mode generates no code, and Strict mode throws.
let private fellBackInColumnar () =
    if mode = Columnar then
        let reports = distinctReports ()

        if not (reports |> List.exists (fun r -> r.StartsWith("CodeGenerationFailed", StringComparison.Ordinal))) then
            Assert.Fail(sprintf "Expected a code generation failure, got %A" reports)

/// The action raised an 'E itself. A code generation failure in Strict mode wraps exceptions of its own, so a match
/// on an inner exception could pass for the wrong reason.
let private threwItself<'E, 'R when 'E :> exn> (outcome: Outcome<'R>) =
    match outcome with
    | Raised e -> e :? 'E
    | Returned _ -> false

let private whereCase (f, tree: Expression<Func<Cls, bool>>) =
    let expected = fsharpKeeps f
    equal expected (kept ((ingress (events ())).Where(tree)))
    noReports ()

/// A hand-built tree the printer must leave as a block: the rows of its compiled form, the fallback's throw in Strict
/// mode, and its report in Columnar mode.
let private fallsBack (tree: Expression<Func<Cls, bool>>) =
    let compiled = tree.Compile()
    let correct = returned (fsharpKeeps (fun x -> compiled.Invoke x))
    expect None (declinedInStrict "Code Generation failed" correct) (fun () -> kept ((ingress (events ())).Where(tree)))
    fellBackInColumnar ()

[<TestClass>]
type LetTests() =

    [<TestMethod>]
    member _.``A let used once runs columnar``() =
        whereCase (L.One(fun (c: Cls) -> let v = c.K in v > 1))

    [<TestMethod>]
    member _.``A let used twice runs columnar``() =
        whereCase (L.One(fun (c: Cls) -> let v = c.K in v > 1 && v < 10))

    [<TestMethod>]
    member _.``Nested lets and a let inside the value of a let run columnar``() =
        whereCase (L.One(fun (c: Cls) -> let v = c.K in let w = v * 2 in w > 2 && w < 20))
        whereCase (L.One(fun (c: Cls) -> let a = (let b = c.K in b * 2) in a > 2))

    [<TestMethod>]
    member _.``A let of a method call runs it once per event``() =
        let f, tree = L.One(fun (c: Cls) -> let n = counted c in n + n > 2)
        calls <- 0
        let expected = fsharpKeeps f
        equal 3 calls
        calls <- 0
        equal expected (kept ((ingress (events ())).Where(tree)))
        equal 3 calls
        noReports ()

    [<TestMethod>]
    member _.``A let in either branch of an if that yields a value runs columnar``() =
        whereCase (L.One(fun (c: Cls) -> (if c.K > 1 then (let v = c.K * 2 in v) else 0) > 4))
        whereCase (L.One(fun (c: Cls) -> (if c.K <= 1 then 0 else (let v = c.K * 2 in v)) > 4))
        // For K = 2 the then branch would divide by zero: it must not run.
        whereCase (L.One(fun (c: Cls) -> (if c.K <> 2 then (let q = 10 / (c.K - 2) in q) else (let v = c.K * 2 in v)) > 0))

    [<TestMethod>]
    member _.``A let named with a prime runs columnar``() =
        whereCase (L.One(fun (c: Cls) -> let k' = c.K in k' > 1))

    [<TestMethod>]
    member _.``A parameter named like a generated name keeps its own meaning``() =
        // Named __let1_v, the let would hide the parameter, and the two lambdas would print the same text and so share
        // a cache key. The printer skips that name.
        let ints () = [ iv 1L 5L 1; iv 3L 9L 2; iv 6L 8L 3 ]

        for f, tree in
            [ L.One(fun (__let1_v: int) -> let v = __let1_v + 1 in v + v > 5)
              L.One(fun (__let1_v: int) -> let v = __let1_v + 1 in v + __let1_v > 5) ] do
            let expected =
                ints () |> List.filter (fun e -> f e.Payload) |> List.map (fun e -> (e.StartTime, e.EndTime, e.Payload))

            equal expected (rows ((ingress (ints ())).Where(tree)))
            noReports ()

    [<TestMethod>]
    member _.``A tuple pattern let over a tuple field runs columnar``() =
        whereCase (L.One(fun (c: Cls) -> let (a, b) = c.T in a <= b))

    [<TestMethod>]
    member _.``A let of a division throws before a short-circuiting body like the compiled lambda``() =
        let f, tree = L.One(fun (c: Cls) -> let q = 10 / (c.K - 2) in c.K <> 2 && q > 0)

        let fsharpThrows =
            try
                fsharpKeeps f |> ignore
                false
            with :? DivideByZeroException ->
                true

        equal true fsharpThrows
        expect None (threwItself<DivideByZeroException, _>) (fun () -> kept ((ingress (events ())).Where(tree)))
        noReports ()

    [<TestMethod>]
    member _.``A let over a null payload throws like the compiled lambda``() =
        let f, tree = L.One(fun (c: Cls) -> let v = c.K in v > 1)
        let input = [ iv 1L 5L (cls 1); iv 3L 9L (null: Cls); iv 6L 8L (cls 3) ]

        let fsharpThrows =
            try
                input |> List.iter (fun e -> f e.Payload |> ignore)
                false
            with :? NullReferenceException ->
                true

        equal true fsharpThrows
        // Count the rows without reading them: reading a null payload here would throw for the wrong reason.
        expect None (threwItself<NullReferenceException, _>) (fun () -> List.length (rows ((ingress input).Where(tree))))
        noReports ()

    [<TestMethod>]
    member _.``A let whose value is null runs its body like the compiled lambda``() =
        whereCase (
            L.One(fun (c: Cls) ->
                let s = if c.K = 2 then (null: string) else c.K.ToString()
                Object.ReferenceEquals(s, null))
        )

    [<TestMethod>]
    member _.``The same let lambda in two fused Wheres and a let Where then a let Select``() =
        let f, tree = L.One(fun (c: Cls) -> let v = counted c in v > 1 && v < 10)
        calls <- 0
        let expected = fsharpKeeps (fun c -> f c && f c)
        let fsharpCalls = calls
        calls <- 0
        equal expected (kept ((ingress (events ())).Where(tree).Where(tree)))
        equal fsharpCalls calls
        noReports ()
        let g, sel = L.One(fun (c: Cls) -> let v = c.K in v * 2)

        let expected =
            events () |> List.filter (fun e -> f e.Payload) |> List.map (fun e -> (e.StartTime, e.EndTime, g e.Payload))

        equal expected (rows ((ingress (events ())).Where(tree).Select(sel)))
        noReports ()

    [<TestMethod>]
    member _.``A Select with a let runs columnar``() =
        let g, sel = L.One(fun (c: Cls) -> let v = c.K in v * 2 + v)
        let expected = events () |> List.map (fun e -> (e.StartTime, e.EndTime, g e.Payload))
        equal expected (rows ((ingress (events ())).Select(sel)))
        noReports ()

    [<TestMethod>]
    member _.``A SelectMany with a let used twice runs columnar``() =
        let g, sel = L.One(fun (c: Cls) -> let v = c.K in Enumerable.Repeat(v, v))

        let expected =
            events () |> List.collect (fun e -> [ for x in g e.Payload -> (e.StartTime, e.EndTime, x) ])

        equal (List.sort expected) (List.sort (rows ((ingress (events ())).SelectMany(sel))))
        noReports ()

    [<TestMethod>]
    member _.``A join result selector with a let that shadows a parameter``() =
        let r, res = L.Two(fun (l: int) (r: int) -> let l = l + r in l * 10)
        let ints () = [ iv 1L 5L 1; iv 1L 5L 2; iv 1L 5L 3 ]

        let expected =
            [ for a in [ 1; 2; 3 ] do
                  for b in [ 1; 2; 3 ] do
                      if a = b then
                          yield (1L, 5L, r a b) ]

        let output =
            rows ((ingress (ints ())).Join(ingress (ints ()), (fun (l: int) -> l), (fun (r: int) -> r), res))

        equal (List.sort expected) (List.sort output)
        noReports ()

    [<TestMethod>]
    member _.``Join key selectors with a let run columnar``() =
        let k, key = L.One(fun (x: int) -> let m = x % 2 in m)
        let ints () = [ iv 1L 5L 1; iv 1L 5L 2; iv 1L 5L 3 ]

        let expected =
            [ for a in [ 1; 2; 3 ] do
                  for b in [ 1; 2; 3 ] do
                      if k a = k b then
                          yield (1L, 5L, a * 10 + b) ]

        let output =
            rows ((ingress (ints ())).Join(ingress (ints ()), key, key, (fun (l: int) (r: int) -> l * 10 + r)))

        equal (List.sort expected) (List.sort output)
        noReports ()

    [<TestMethod>]
    member _.``An aggregate selector with a let used twice or shadowing its parameter``() =
        let ints () = [ iv 1L 5L 1; iv 1L 5L 2; iv 1L 5L 3 ]

        for (f, sel) in [ L.One(fun (x: int) -> let y = x * 2 in y + y); L.One(fun (x: int) -> let x = x * 2 in x + x) ] do
            let output =
                rows ((ingress (ints ())).Aggregate(fun w -> w.Sum(sel)))
                |> List.filter (fun (_, e, _) -> e <> StreamEvent.InfinitySyncTime)

            equal [ (1L, 5L, List.sumBy f [ 1; 2; 3 ]) ] output
            noReports ()

    [<TestMethod>]
    member _.``A grouping key and aggregate and result selectors with lets``() =
        let k, key = L.One(fun (c: Cls) -> let m = c.K % 2 in m)
        let s, sel = L.One(fun (c: Cls) -> let v = c.K in v + v)
        let same () = [ iv 1L 5L (cls 1); iv 1L 5L (cls 2); iv 1L 5L (cls 3) ]

        let expected =
            same ()
            |> List.groupBy (fun e -> k e.Payload)
            |> List.map (fun (_, es) -> (1L, 5L, es |> List.sumBy (fun e -> s e.Payload) |> fun t -> t * 2))

        let output =
            rows (
                (ingress (same ()))
                    .GroupAggregate(key, (fun w -> w.Sum(sel)), (fun (_: GroupSelectorInput<int>) (t: int) -> let u = t * 2 in u))
            )
            |> List.filter (fun (_, e, _) -> e <> StreamEvent.InfinitySyncTime)

        equal (List.sort expected) (List.sort output)
        noReports ()

    [<TestMethod>]
    member _.``A second build of the same let lambda loads no new assemblies``() =
        let f, first = L.One(fun (c: Cls) -> let v = c.K in v > 2 && v < 9)
        let _, second = L.One(fun (c: Cls) -> let v = c.K in v > 2 && v < 9)
        equal (fsharpKeeps f) (kept ((ingress (events ())).Where(first)))
        noReports ()
        let before = AppDomain.CurrentDomain.GetAssemblies().Length
        equal (fsharpKeeps f) (kept ((ingress (events ())).Where(second)))
        equal before (AppDomain.CurrentDomain.GetAssemblies().Length)
        noReports ()

    [<TestMethod>]
    member _.``A hand-built block whose variable is wider than its value keeps the overload the tree binds``() =
        // `var` would type the variable as string, and C# would then bind Pick(string) where the tree binds Pick(obj).
        let c = Expression.Parameter(typeof<Cls>, "c")
        let v = Expression.Variable(typeof<obj>, "v")
        let pickObj = typeof<Pick>.GetMethod("Pick", [| typeof<obj> |])

        let body =
            Expression.Block(
                [ v ],
                Expression.Assign(v, Expression.Call(Expression.Field(c, "K"), typeof<int>.GetMethod("ToString", [||]))),
                Expression.Equal(Expression.Call(pickObj, v), Expression.Constant(1))
            )

        fallsBack (Expression.Lambda<Func<Cls, bool>>(body, c))

    [<TestMethod>]
    member _.``A hand-built block whose type is wider than its body keeps the overload the tree binds``() =
        // The conditional would take the body's type, string, and C# would then bind Pick(string).
        let c = Expression.Parameter(typeof<Cls>, "c")
        let v = Expression.Variable(typeof<string>, "v")
        let pickObj = typeof<Pick>.GetMethod("Pick", [| typeof<obj> |])

        let block =
            Expression.Block(
                typeof<obj>,
                [ v ],
                (Expression.Assign(v, Expression.Call(Expression.Field(c, "K"), typeof<int>.GetMethod("ToString", [||])))
                 :> Expression),
                (v :> Expression)
            )

        fallsBack (Expression.Lambda<Func<Cls, bool>>(Expression.Equal(Expression.Call(pickObj, block), Expression.Constant(1)), c))

    [<TestMethod>]
    member _.``A hand-built block whose value reads its own variable falls back with the right rows``() =
        // v is K outside. Inside, the same variable is declared again and starts at 0, so the inner value is 1 and
        // the tree tests 1 + K > 3. Printed before its own name exists, the inner value would read the outer v.
        let c = Expression.Parameter(typeof<Cls>, "c")
        let v = Expression.Variable(typeof<int>, "v")

        let inner =
            Expression.Block([ v ], (Expression.Assign(v, Expression.Add(v, Expression.Constant(1))) :> Expression), (v :> Expression))

        let outer =
            Expression.Block([ v ], (Expression.Assign(v, Expression.Field(c, "K")) :> Expression), (Expression.Add(inner, v) :> Expression))

        fallsBack (Expression.Lambda<Func<Cls, bool>>(Expression.GreaterThan(outer, Expression.Constant(3)), c))

    [<TestMethod>]
    member _.``A hand-built variable declared again in a nested block keeps each name to its own body``() =
        // v is K outside and 10 * K inside, so the tree tests 10 * K + K > 25.
        let c = Expression.Parameter(typeof<Cls>, "c")
        let v = Expression.Variable(typeof<int>, "v")
        let k = Expression.Field(c, "K")

        let inner =
            Expression.Block([ v ], (Expression.Assign(v, Expression.Multiply(k, Expression.Constant(10))) :> Expression), (v :> Expression))

        let outer =
            Expression.Block([ v ], (Expression.Assign(v, k) :> Expression), (Expression.Add(inner, v) :> Expression))

        let tree = Expression.Lambda<Func<Cls, bool>>(Expression.GreaterThan(outer, Expression.Constant(25)), c)
        let compiled = tree.Compile()
        equal (fsharpKeeps (fun x -> compiled.Invoke x)) (kept ((ingress (events ())).Where(tree)))
        noReports ()

    [<TestMethod>]
    member _.``A let that copies a mutable variable falls back with the right rows``() =
        let f, tree =
            L.One(fun (c: Cls) ->
                let mutable m = c.K
                let a = m
                m <- m + 10
                a > 1)

        let correct = returned (fsharpKeeps f)

        expect None (declinedInStrict "Code Generation failed" correct) (fun () -> kept ((ingress (events ())).Where(tree)))
        fellBackInColumnar ()

/// Two overloads: a tree that binds Pick(obj) must not become Pick(string) in the generated C#.
and Pick =
    static member Pick(_: obj) = 1
    static member Pick(_: string) = 2
