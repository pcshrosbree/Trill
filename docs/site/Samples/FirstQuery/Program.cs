// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************

using System.Reactive.Linq;
using Microsoft.StreamProcessing;

var input = new[]
{
    StreamEvent.CreateInterval(1, 5, new Reading { Key = "a", Value = 1 }),
    StreamEvent.CreateInterval(3, 9, new Reading { Key = "b", Value = 2 }),
    StreamEvent.CreateInterval(6, 8, new Reading { Key = "a", Value = 3 }),
}.ToObservable().ToStreamable();

var query = input.Where(e => e.Value > 1);
foreach (var ev in query.ToStreamEventObservable().ToEnumerable())
    if (ev.IsData) Console.WriteLine($"{ev.Payload.Key}:{ev.Payload.Value} [{ev.StartTime}, {ev.EndTime})");

public class Reading { public string Key = ""; public int Value; }
