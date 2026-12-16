// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    [TestClass]
    public class LifetimeArgumentNotesTests : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // The <exception> notes in LifetimeExtensions.cs: a row for each null check, rows passing 0 and -1 for each
        // "0 or less" check, and a row for each branch of a compound condition. Each row gives the call, the exception
        // type it throws, and the parameter name the exception carries; a row with no exception type must not throw.
        // Every call is made while the query is built, before any subscription. ProgressiveQuantizeLifetime's checks
        // of progress against period name no parameter.
        [TestMethod, TestCategory("Gated")]
        public void EachArgumentCheckThrowsWhatItsNoteSays()
        {
            IStreamable<Empty, int> none = null;
            IStreamable<PartitionKey<int>, int> noPartitioned = null;
            var s = Input();
            var p = PartitionedInput();
            var rows = new (string Call, Action Build, Type Expected, string ParamName)[]
            {
                ("TumblingWindowLifetime, source", () => none.TumblingWindowLifetime(4), typeof(ArgumentNullException), "source"),
                ("TumblingWindowLifetime, tumbleDuration, 0", () => s.TumblingWindowLifetime(0), typeof(ArgumentException), "tumbleDuration"),
                ("TumblingWindowLifetime, tumbleDuration, -1", () => s.TumblingWindowLifetime(-1), typeof(ArgumentException), "tumbleDuration"),
                ("HoppingWindowLifetime, source", () => none.HoppingWindowLifetime(4, 2), typeof(ArgumentNullException), "source"),
                ("HoppingWindowLifetime, windowSize, 0", () => s.HoppingWindowLifetime(0, 2), typeof(ArgumentException), "windowSize"),
                ("HoppingWindowLifetime, windowSize, -1", () => s.HoppingWindowLifetime(-1, 2), typeof(ArgumentException), "windowSize"),
                ("HoppingWindowLifetime, period, 0", () => s.HoppingWindowLifetime(4, 0), typeof(ArgumentException), "period"),
                ("HoppingWindowLifetime, period, -1", () => s.HoppingWindowLifetime(4, -1), typeof(ArgumentException), "period"),
                ("QuantizeLifetime, source", () => none.QuantizeLifetime(4, 2), typeof(ArgumentNullException), "source"),
                ("QuantizeLifetime, windowSize, 0", () => s.QuantizeLifetime(0, 2), typeof(ArgumentException), "windowSize"),
                ("QuantizeLifetime, windowSize, -1", () => s.QuantizeLifetime(-1, 2), typeof(ArgumentException), "windowSize"),
                ("QuantizeLifetime, period, 0", () => s.QuantizeLifetime(4, 0), typeof(ArgumentException), "period"),
                ("QuantizeLifetime, period, -1", () => s.QuantizeLifetime(4, -1), typeof(ArgumentException), "period"),
                ("ProgressiveQuantizeLifetime, source", () => none.ProgressiveQuantizeLifetime(4, 6, 2), typeof(ArgumentNullException), "source"),
                ("ProgressiveQuantizeLifetime, windowSize, 0", () => s.ProgressiveQuantizeLifetime(0, 6, 2), typeof(ArgumentException), "windowSize"),
                ("ProgressiveQuantizeLifetime, windowSize, -1", () => s.ProgressiveQuantizeLifetime(-1, 6, 2), typeof(ArgumentException), "windowSize"),
                ("ProgressiveQuantizeLifetime, period, 0", () => s.ProgressiveQuantizeLifetime(4, 0, 2), typeof(ArgumentException), "period"),
                ("ProgressiveQuantizeLifetime, period, -1", () => s.ProgressiveQuantizeLifetime(4, -1, 2), typeof(ArgumentException), "period"),
                ("ProgressiveQuantizeLifetime, progress, 0", () => s.ProgressiveQuantizeLifetime(4, 6, 0), typeof(ArgumentException), "progress"),
                ("ProgressiveQuantizeLifetime, progress, -1", () => s.ProgressiveQuantizeLifetime(4, 6, -1), typeof(ArgumentException), "progress"),
                ("ProgressiveQuantizeLifetime, progress not dividing period", () => s.ProgressiveQuantizeLifetime(4, 6, 4), typeof(ArgumentException), null),
                ("ProgressiveQuantizeLifetime, progress equal to period", () => s.ProgressiveQuantizeLifetime(4, 6, 6), typeof(ArgumentException), null),
                ("RepetitiveHoppingWindowLifetime, source", () => none.RepetitiveHoppingWindowLifetime(4, 2), typeof(ArgumentNullException), "source"),
                ("RepetitiveHoppingWindowLifetime, windowSize, 0", () => s.RepetitiveHoppingWindowLifetime(0, 2), typeof(ArgumentException), "windowSize"),
                ("RepetitiveHoppingWindowLifetime, windowSize, -1", () => s.RepetitiveHoppingWindowLifetime(-1, 2), typeof(ArgumentException), "windowSize"),
                ("RepetitiveHoppingWindowLifetime, period, 0", () => s.RepetitiveHoppingWindowLifetime(4, 0), typeof(ArgumentException), "period"),
                ("RepetitiveHoppingWindowLifetime, period, -1", () => s.RepetitiveHoppingWindowLifetime(4, -1), typeof(ArgumentException), "period"),
                ("SessionTimeoutWindow, source", () => none.SessionTimeoutWindow(3), typeof(ArgumentNullException), "source"),
                ("SessionTimeoutWindow, timeout, 0", () => s.SessionTimeoutWindow(0), typeof(ArgumentException), "timeout"),
                ("SessionTimeoutWindow, timeout, -1", () => s.SessionTimeoutWindow(-1), typeof(ArgumentException), "timeout"),
                ("SessionTimeoutWindow, maxDuration (3, 3)", () => s.SessionTimeoutWindow(3, 3), typeof(ArgumentException), "maxDuration"),
                ("SessionTimeoutWindow, maxDuration (3, 2)", () => s.SessionTimeoutWindow(3, 2), typeof(ArgumentException), "maxDuration"),
                ("SessionTimeoutWindow, maxDuration (InfinitySyncTime, 0)", () => s.SessionTimeoutWindow(StreamEvent.InfinitySyncTime, 0), typeof(ArgumentException), "maxDuration"),
                ("SessionTimeoutWindow, maxDuration (InfinitySyncTime, -1)", () => s.SessionTimeoutWindow(StreamEvent.InfinitySyncTime, -1), typeof(ArgumentException), "maxDuration"),
                ("SessionTimeoutWindow, maxDuration (3, 0) is accepted", () => s.SessionTimeoutWindow(3, 0), null, null),
                ("SessionTimeoutWindow, maxDuration (3, -1) is accepted", () => s.SessionTimeoutWindow(3, -1), null, null),
                ("AlterEventDuration(start), source", () => none.AlterEventDuration(vs => 1), typeof(ArgumentNullException), "source"),
                ("AlterEventDuration(start), durationSelector", () => s.AlterEventDuration((System.Linq.Expressions.Expression<Func<long, long>>)null), typeof(ArgumentNullException), "durationSelector"),
                ("AlterEventDuration(start, end), source", () => none.AlterEventDuration((vs, ve) => 1), typeof(ArgumentNullException), "source"),
                ("AlterEventDuration(start, end), durationSelector", () => s.AlterEventDuration((System.Linq.Expressions.Expression<Func<long, long, long>>)null), typeof(ArgumentNullException), "durationSelector"),
                ("AlterEventDuration(long), source", () => none.AlterEventDuration(5), typeof(ArgumentNullException), "source"),
                ("AlterEventDuration(long), duration, 0", () => s.AlterEventDuration(0), typeof(ArgumentException), "duration"),
                ("AlterEventDuration(long), duration, -1", () => s.AlterEventDuration(-1), typeof(ArgumentException), "duration"),
                ("ShiftEventLifetime(selector), source", () => none.ShiftEventLifetime(vs => 1), typeof(ArgumentNullException), "source"),
                ("ShiftEventLifetime(selector), null shiftSelector returns the source", () => SameStream(s, s.ShiftEventLifetime((System.Linq.Expressions.Expression<Func<long, long>>)null)), null, null),
                ("ShiftEventLifetime(long), source", () => none.ShiftEventLifetime(1), typeof(ArgumentNullException), "source"),
                ("AlterEventLifetime(start, duration), source", () => none.AlterEventLifetime(vs => vs, vs => 1), typeof(ArgumentNullException), "source"),
                ("AlterEventLifetime(start, duration), startTimeSelector", () => s.AlterEventLifetime(null, vs => 1), typeof(ArgumentNullException), "startTimeSelector"),
                ("AlterEventLifetime(start, duration), durationSelector", () => s.AlterEventLifetime(vs => vs, (System.Linq.Expressions.Expression<Func<long, long>>)null), typeof(ArgumentNullException), "durationSelector"),
                ("AlterEventLifetime(start, start and end), source", () => none.AlterEventLifetime(vs => vs, (vs, ve) => 1), typeof(ArgumentNullException), "source"),
                ("AlterEventLifetime(start, start and end), startTimeSelector", () => s.AlterEventLifetime(null, (vs, ve) => 1), typeof(ArgumentNullException), "startTimeSelector"),
                ("AlterEventLifetime(start, start and end), durationSelector", () => s.AlterEventLifetime(vs => vs, (System.Linq.Expressions.Expression<Func<long, long, long>>)null), typeof(ArgumentNullException), "durationSelector"),
                ("AlterEventLifetime(partitioned), source", () => noPartitioned.AlterEventLifetime((k, vs) => vs, (k, vs, ve) => 1), typeof(ArgumentNullException), "source"),
                ("AlterEventLifetime(partitioned), startTimeSelector", () => p.AlterEventLifetime(null, (k, vs, ve) => 1), typeof(ArgumentNullException), "startTimeSelector"),
                ("AlterEventLifetime(partitioned), durationSelector", () => p.AlterEventLifetime((k, vs) => vs, null), typeof(ArgumentNullException), "durationSelector"),
                ("AlterEventLifetime(start, long), source", () => none.AlterEventLifetime(vs => vs, 5), typeof(ArgumentNullException), "source"),
                ("AlterEventLifetime(start, long), startTimeSelector", () => s.AlterEventLifetime(null, 5), typeof(ArgumentNullException), "startTimeSelector"),
                ("AlterEventLifetime(start, long), duration, 0", () => s.AlterEventLifetime(vs => vs, 0), typeof(ArgumentException), "duration"),
                ("AlterEventLifetime(start, long), duration, -1", () => s.AlterEventLifetime(vs => vs, -1), typeof(ArgumentException), "duration"),
                ("ClipEventDuration, source", () => none.ClipEventDuration(5), typeof(ArgumentNullException), "source"),
                ("ClipEventDuration, limit, 0", () => s.ClipEventDuration(0), typeof(ArgumentException), "limit"),
                ("ClipEventDuration, limit, -1", () => s.ClipEventDuration(-1), typeof(ArgumentException), "limit"),
            };

            var failures = new List<string>();
            foreach (var row in rows)
            {
                try
                {
                    row.Build();
                    if (row.Expected != null) failures.Add($"{row.Call}: no exception");
                }
                catch (Exception e)
                {
                    var actualParam = (e as ArgumentException)?.ParamName;
                    if (row.Expected == null)
                        failures.Add($"{row.Call}: {e.GetType().Name} ({actualParam ?? "no parameter"}), expected no exception");
                    else if (e.GetType() != row.Expected || actualParam != row.ParamName)
                        failures.Add($"{row.Call}: {e.GetType().Name} ({actualParam ?? "no parameter"}), expected {row.Expected.Name} ({row.ParamName ?? "no parameter"})");
                }
            }

            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
        }

        // Throws unless the call returned the very stream it was given.
        private static void SameStream(IStreamable<Empty, int> source, IStreamable<Empty, int> result)
        {
            if (!ReferenceEquals(source, result)) throw new InvalidOperationException("a new stream, not the source");
        }

        private static IStreamable<Empty, int> Input()
            => new[] { StreamEvent.CreateInterval(1, 2, 7) }.ToObservable().ToStreamable();

        private static IStreamable<PartitionKey<int>, int> PartitionedInput()
            => new[] { PartitionedStreamEvent.CreateInterval(0, 1, 2, 7) }.ToObservable().ToStreamable();
    }
}
