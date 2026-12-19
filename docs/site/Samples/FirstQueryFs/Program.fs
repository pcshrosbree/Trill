// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************

open System.Reactive.Linq
open Microsoft.StreamProcessing

type Reading = { Key: string; Value: int }

let input =
    [| StreamEvent.CreateInterval(1L, 5L, { Key = "a"; Value = 1 })
       StreamEvent.CreateInterval(3L, 9L, { Key = "b"; Value = 2 })
       StreamEvent.CreateInterval(6L, 8L, { Key = "a"; Value = 3 }) |]
        .ToObservable()
        .ToStreamable()

let query = input.Where(fun e -> e.Value > 1)

for ev in query.ToStreamEventObservable().ToEnumerable() do
    if ev.IsData then
        printfn "%s:%d [%d, %d)" ev.Payload.Key ev.Payload.Value ev.StartTime ev.EndTime
