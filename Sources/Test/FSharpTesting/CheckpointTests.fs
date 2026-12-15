/// A Join with F# payloads across a checkpoint and a restore.
module FSharpTesting.CheckpointTests

open System.Collections.Generic
open System.IO
open System.Reactive.Linq
open System.Reactive.Subjects
open System.Runtime.Serialization
open Microsoft.StreamProcessing
open Microsoft.VisualStudio.TestTools.UnitTesting
open FSharpTesting.Harness

/// The query, built the same way in both containers: a restore checks that the two queries' schemas match, and
/// F# names a lambda's `_` parameter afresh at each lambda.
let private join (container: QueryContainer) (left: Subject<StreamEvent<'T>>) (right: Subject<StreamEvent<int>>) =
    container.RegisterInput(left).Join(container.RegisterInput(right), (fun (a: 'T) -> 0), (fun (b: int) -> 0), (fun a (b: int) -> a))

/// Sends the left start edge before the checkpoint and the matching right edge after the restore; returns the
/// left payloads the join gives.
let private acrossCheckpoint (value: 'T) : 'T list =
    use state = new MemoryStream()
    let container1 = QueryContainer()
    let left1 = new Subject<StreamEvent<'T>>()
    let right1 = new Subject<StreamEvent<int>>()
    let query1 = join container1 left1 right1
    container1.RegisterOutput(query1).ForEachAsync(fun _ -> ()) |> ignore
    let process1 = container1.Restore(null)
    left1.OnNext(StreamEvent.CreateStart(1L, value))
    process1.Checkpoint(state)
    state.Position <- 0L

    let container2 = QueryContainer()
    let left2 = new Subject<StreamEvent<'T>>()
    let right2 = new Subject<StreamEvent<int>>()
    let query2 = join container2 left2 right2
    let output = List<'T>()

    let isDone =
        container2.RegisterOutput(query2).Where(fun e -> e.IsData).ForEachAsync(fun e -> output.Add e.Payload)

    container2.Restore(state) |> ignore
    right2.OnNext(StreamEvent.CreateStart(2L, 0))
    left2.OnCompleted()
    right2.OnCompleted()
    isDone.Wait()
    List.ofSeq output

[<TestClass>]
type CheckpointTests() =

    [<TestMethod>]
    member _.``Control: an int``() =
        expect None (returned [ 2 ]) (fun () -> acrossCheckpoint 2)

    [<TestMethod>]
    member _.``A value option``() =
        expect
            (Some { Issue = "#283"; Modes = allModes; Shows = returned [ ValueNone ] })
            (returned [ ValueSome 2 ])
            (fun () -> acrossCheckpoint (ValueSome 2))

    [<TestMethod>]
    member _.``An option is refused``() =
        expect
            (Some { Issue = "#283"; Modes = allModes; Shows = returned [ Some 0 ] })
            (raised<SerializationException, _> (fun e ->
                e.Message.StartsWith "Type 'Microsoft.FSharp.Core.FSharpOption`1[System.Int32]' cannot be serialized"
                && e.Message.Contains "read-only compiler-generated fields (FSharpOption`1.value)"))
            (fun () -> acrossCheckpoint (Some 2))
