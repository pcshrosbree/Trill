// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************

open System
open System.Reactive.Linq
open Microsoft.StreamProcessing

// Input events to imitate sensor readings
[<AllowNullLiteral>]
type SensorReading() =
    [<DefaultValue>]
    val mutable Time: int

    [<DefaultValue>]
    val mutable Value: int

    override this.ToString() = $"{{ Time = {this.Time}, Value = {this.Value} }}"

    override this.Equals(obj) =
        match obj with
        | :? SensorReading as other -> this.Time = other.Time && this.Value = other.Value
        | _ -> false

    override this.GetHashCode() = this.Time.GetHashCode() ^^^ this.Value.GetHashCode()

// A rise above the threshold, printed as the C# port prints its anonymous type
type Crossing =
    { Time: int; Low: int; High: int }
    override this.ToString() = $"{{ Time = {this.Time}, Low = {this.Low}, High = {this.High} }}"

let reading time value = SensorReading(Time = time, Value = value)

let historicData =
    [| reading 1 0
       reading 2 20
       reading 3 15
       reading 4 30
       reading 5 45 // Here we crossed the threshold upward
       reading 6 50
       reading 7 30 // Here we crossed downward. Note that the current query logic only detects upward swings.
       reading 8 35
       reading 9 60 // Here we crossed upward again
       reading 10 20 |]

let createStream () : IStreamable<Empty, SensorReading> =
    historicData
        .ToObservable()
        .Select(fun r -> StreamEvent.CreateInterval(int64 r.Time, int64 r.Time + 1L, r))
        .ToStreamable()

// We will be building a query that takes a stream of SensorReading events.
// It will work the same way on real-time data or past recorded events.
let inputStream = createStream ()

// The query is detecting when a threshold is crossed upwards.
[<Literal>]
let Threshold = 42

let crossedThreshold =
    inputStream.Multicast(fun input ->
        // Alter all events 1 sec in the future.
        let alteredForward = input.AlterEventLifetime((fun s -> s + 1L), 1L)

        // Compare each event that occurs at input with the previous event.
        // Note that, this one works for strictly ordered, strictly (e.g 1 sec) regular streams.
        let filteredInputStream = input.Where(fun s -> s.Value > Threshold)
        let filteredAlteredStream = alteredForward.Where(fun s -> s.Value < Threshold)
        filteredInputStream.Join(filteredAlteredStream, fun evt prev -> { Time = evt.Time; Low = prev.Value; High = evt.Value }))

crossedThreshold.ToStreamEventObservable().ForEachAsync(fun r -> Console.WriteLine(r)).Wait()
