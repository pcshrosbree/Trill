// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;

namespace HelloWorld
{
    // Input events to imitate sensor readings
    public sealed class SensorReading
    {
        public int Time { get; set; }

        public int Value { get; set; }

        public override string ToString() => new { this.Time, this.Value }.ToString();

        public override bool Equals(object obj) =>
            obj is SensorReading other && this.Time == other.Time && this.Value == other.Value;

        public override int GetHashCode() => this.Time.GetHashCode() ^ this.Value.GetHashCode();
    }

    public sealed class Program
    {
        public static void Main(string[] args)
        {
            // We will be building a query that takes a stream of SensorReading events.
            // It will work the same way on real-time data or past recorded events.
            IStreamable<Empty, SensorReading> inputStream = CreateStream();

            // The query is detecting when a threshold is crossed upwards.
            const int threshold = 42;

            var crossedThreshold = inputStream.Multicast(
                input =>
                    {
                        // Alter all events 1 sec in the future.
                        var alteredForward = input.AlterEventLifetime(s => s + 1, 1);

                        // Compare each event that occurs at input with the previous event.
                        // Note that, this one works for strictly ordered, strictly (e.g 1 sec) regular streams.
                        var filteredInputStream = input.Where(s => s.Value > threshold);
                        var filteredAlteredStream = alteredForward.Where(s => s.Value < threshold);
                        return filteredInputStream.Join(
                            filteredAlteredStream,
                            (evt, prev) => new { evt.Time, Low = prev.Value, High = evt.Value });
                    });

            crossedThreshold.ToStreamEventObservable().ForEachAsync(r => Console.WriteLine(r)).Wait();
        }

        private static readonly SensorReading[] HistoricData = new[]
        {
            new SensorReading { Time = 1, Value = 0 },
            new SensorReading { Time = 2, Value = 20 },
            new SensorReading { Time = 3, Value = 15 },
            new SensorReading { Time = 4, Value = 30 },
            new SensorReading { Time = 5, Value = 45 }, // Here we crossed the threshold upward
            new SensorReading { Time = 6, Value = 50 },
            new SensorReading { Time = 7, Value = 30 }, // Here we crossed downward. Note that the current query logic only detects upward swings.
            new SensorReading { Time = 8, Value = 35 },
            new SensorReading { Time = 9, Value = 60 }, // Here we crossed upward again
            new SensorReading { Time = 10, Value = 20 }
        };

        private static IStreamable<Empty, SensorReading> CreateStream()
        {
            return HistoricData
                .ToObservable()
                .Select(r => StreamEvent.CreateInterval(r.Time, r.Time + 1, r))
                .ToStreamable();
        }
    }
}
