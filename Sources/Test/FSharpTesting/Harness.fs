/// The execution mode of this test process, the row-mode reports a query makes, and known faults.
module FSharpTesting.Harness

open System
open System.Collections.Generic
open System.Reactive.Linq
open System.Reflection
open Microsoft.StreamProcessing
open Microsoft.VisualStudio.TestTools.UnitTesting

// The engine's settings and the reporter below are process-wide, so tests run one at a time.
[<assembly: DoNotParallelize>]
do ()

/// How the engine runs every query in this process.
type Mode =
    /// Config.ForceRowBasedExecution: every operator runs in row mode.
    | Row
    /// The default: columnar where the engine can, row mode with a report where it cannot.
    | Columnar
    /// As Columnar, but a code-generation failure throws instead of falling back. A type that is not columnar
    /// still falls back with a report.
    | Strict

/// The mode named by TRILL_FSHARP_MODE; columnar when unset.
let mode =
    match Environment.GetEnvironmentVariable "TRILL_FSHARP_MODE" with
    | null
    | ""
    | "columnar" -> Columnar
    | "row" -> Row
    | "strict" -> Strict
    | other -> failwithf "TRILL_FSHARP_MODE is '%s'; expected row, columnar or strict" other

let private reports = List<string>()

let private report (r: RowModeReport) =
    let t =
        if isNull r.NonColumnarType then
            "-"
        else
            r.NonColumnarType.ToString()

    lock reports (fun () -> reports.Add(sprintf "%O | %s | %s" r.Reason t r.Detail))

/// Sets the mode for the whole process before any test runs.
[<TestClass>]
type Setup() =
    [<AssemblyInitialize>]
    static member Initialize(_: TestContext) =
        Config.ForceRowBasedExecution <- (mode = Row)

        // DontFallBackToRowBasedExecution is internal to the engine; set it by reflection.
        let options =
            typeof<Config>.GetNestedType("CodegenOptions", BindingFlags.NonPublic)

        let strict =
            options.GetProperty(
                "DontFallBackToRowBasedExecution",
                BindingFlags.Static ||| BindingFlags.Public ||| BindingFlags.NonPublic
            )

        strict.SetValue(null, box (mode = Strict))
        Config.RowModeReporter <- Action<RowModeReport>(report)

/// An unpartitioned stream of the given events. Clears the reports, as "Reason | type | detail".
let ingress (events: StreamEvent<'T> list) : IStreamable<Empty, 'T> =
    lock reports (fun () -> reports.Clear())
    (List.toArray events).ToObservable().ToStreamable()

/// An interval event.
let iv (s: int64) (e: int64) (payload: 'T) = StreamEvent.CreateInterval(s, e, payload)

/// Runs a query to its end and returns its data events as (start, end, payload).
let rows (query: IStreamable<Empty, 'T>) : (int64 * int64 * 'T) list =
    query.ToStreamEventObservable().Where(fun e -> e.IsData).Select(fun e -> (e.StartTime, e.EndTime, e.Payload)).ToEnumerable()
    |> List.ofSeq

/// Fails unless the two values are equal by F#'s equality.
let equal (expected: 'T) (actual: 'T) =
    if expected <> actual then
        Assert.Fail(sprintf "Expected %A\nbut got %A" expected actual)

/// The distinct reports made since the query's ingress was built.
let distinctReports () =
    lock reports (fun () -> reports |> Seq.distinct |> List.ofSeq)

/// What a check's action did.
type Outcome<'R> =
    | Returned of 'R
    | Raised of exn

/// True if the action returned exactly this value.
let returned (value: 'R) (outcome: Outcome<'R>) =
    match outcome with
    | Returned v -> v = value
    | Raised _ -> false

/// True if the action raised an 'E that passes the test, directly or wrapped: through inner exceptions, and through
/// an AggregateException only when it holds that one exception.
let raised<'E, 'R when 'E :> exn> (test: 'E -> bool) (outcome: Outcome<'R>) =
    let rec find (e: exn) =
        match e with
        | null -> false
        | :? 'E as hit -> test hit
        | :? AggregateException as ae -> ae.InnerExceptions.Count = 1 && find ae.InnerExceptions.[0]
        | _ -> find e.InnerException

    match outcome with
    | Raised e -> find e
    | Returned _ -> false

/// The correct outcome where code generation declines a construct by design (as #155's guard declines F#'s = and <>),
/// not an open fault: in Strict mode, which turns off the fallback, an InvalidOperationException whose text contains
/// the marker; in the other modes, the given outcome.
let declinedInStrict (marker: string) (correct: Outcome<'R> -> bool) (outcome: Outcome<'R>) =
    match mode with
    | Strict -> raised<InvalidOperationException, 'R> (fun e -> e.Message.Contains(marker, StringComparison.Ordinal)) outcome
    | Row
    | Columnar -> correct outcome

/// An open fault in the modes where it shows, and the outcome by which it shows.
type Known<'R> =
    { Issue: string
      Modes: Mode list
      Shows: Outcome<'R> -> bool }

let allModes = [ Row; Columnar; Strict ]

let columnarModes = [ Columnar; Strict ]

/// Runs the action and checks its outcome. Where a known fault applies in this mode, the outcome must be the
/// fault's own; once it is correct, the test fails so that the fix removes the mark. Any other outcome fails.
let expect (known: Known<'R> option) (correct: Outcome<'R> -> bool) (action: unit -> 'R) =
    let outcome =
        try
            Returned(action ())
        with e ->
            Raised e

    match known with
    | Some k when List.contains mode k.Modes ->
        if correct outcome then
            Assert.Fail(sprintf "Known fault %s no longer shows in %A mode; remove its mark." k.Issue mode)
        elif k.Shows outcome then
            printfn "Known fault %s shows in %A mode: %A" k.Issue mode outcome
        else
            Assert.Fail(sprintf "Known fault %s: unexpected outcome in %A mode:\n%A" k.Issue mode outcome)
    | _ ->
        if not (correct outcome) then
            Assert.Fail(sprintf "Unexpected outcome in %A mode:\n%A" mode outcome)
