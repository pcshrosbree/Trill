// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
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
    public struct PartitionedEgressRow
    {
        public int A;
        public long B;
    }

    // A partitioned stream with a named struct payload, from a columnar array ingress straight into
    // ToStreamEventObservable. Its egress writes the low watermarks the ingress passes on, so the code it generates
    // must compile for them: if code generation fails (CS0246 on a type parameter name the generated class does not
    // have), the egress falls back to row mode, where the events still come out right but the columnar speed is lost.
    // Every class checks the events out against the row-mode list below; the columnar classes check too that the
    // ingress is columnar and that no operator reports a fall back to row mode.
    public abstract class PartitionedEgressColumnarTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // Six rows over two partitions; an explicit punctuation for partition 1 after row 3, and low watermarks after
        // rows 2 and 4. At the end of the stream the ingress adds a low watermark at infinity.
        private const int Rows = 6;

        // The events out, in order, as row mode gives them: kind, partition, time (start-end for rows), payload.
        private static readonly string[] Expected =
        {
            "Interval k0 0-1 0:0",
            "Interval k1 10-11 1:10",
            "Interval k0 20-21 2:20",
            "LowWatermark k0 20 0:0",
            "Interval k1 30-31 3:30",
            "Punctuation k1 35 0:0",
            "Interval k0 40-41 4:40",
            "LowWatermark k0 40 0:0",
            "Interval k1 50-51 5:50",
            "LowWatermark k0 " + StreamEvent.InfinitySyncTime + " 0:0",
        };

        internal PartitionedEgressColumnarTestsBase(ConfigModifier modifier) : base(modifier) { }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedStreamEventEgressKeepsRowsPunctuationsAndLowWatermarksColumnar()
        {
            var reports = new List<RowModeReport>();
            List<string> events;
            Config.RowModeReporter = r =>
            {
                lock (reports) reports.Add(r);
            };
            try
            {
                var input = Segment(Input()).ToStreamable();
                Assert.AreEqual(!Config.ForceRowBasedExecution, input.Properties.IsColumnar, "ingress columnar");
                events = input.ToStreamEventObservable().Select(Describe).ToEnumerable().ToList();
            }
            finally
            {
                Config.RowModeReporter = null;
            }

            // The egress code generation must succeed, so the egress, like the ingress, stays columnar.
            Assert.AreEqual(0, reports.Count, "reports of a fall back to row mode: " + string.Join("; ", reports));
            CollectionAssert.AreEqual(
                Expected,
                events,
                "events out: expected " + string.Join(" | ", Expected) + "; got " + string.Join(" | ", events));
        }

        private static PartitionedStreamEvent<int, PartitionedEgressRow>[] Input()
        {
            var events = new List<PartitionedStreamEvent<int, PartitionedEgressRow>>();
            for (int i = 0; i < Rows; i++)
            {
                events.Add(PartitionedStreamEvent.CreateInterval(
                    i % 2, i * 10L, (i * 10L) + 1, new PartitionedEgressRow { A = i, B = i * 10L }));
                if (i == 3) events.Add(PartitionedStreamEvent.CreatePunctuation<int, PartitionedEgressRow>(1, 35));
                if (i == 2 || i == 4) events.Add(PartitionedStreamEvent.CreateLowWatermark<int, PartitionedEgressRow>(i * 10L));
            }

            return events.ToArray();
        }

        private static IObservable<ArraySegment<T>> Segment<T>(T[] array)
            => new[] { new ArraySegment<T>(array) }.ToObservable();

        private static string Describe(PartitionedStreamEvent<int, PartitionedEgressRow> e)
            => e.IsData
                ? $"{e.Kind} k{e.PartitionKey} {e.StartTime}-{e.EndTime} {e.Payload.A}:{e.Payload.B}"
                : $"{e.Kind} k{e.PartitionKey} {e.StartTime} {e.Payload.A}:{e.Payload.B}";
    }

    [TestClass]
    public class PartitionedEgressColumnarTestsRow : PartitionedEgressColumnarTestsBase
    {
        public PartitionedEgressColumnarTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    // The default settings, where a failed code generation falls back to row mode.
    [TestClass]
    public class PartitionedEgressColumnarTestsColumnarFallback : PartitionedEgressColumnarTestsBase
    {
        public PartitionedEgressColumnarTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }
    }

    [TestClass]
    public class PartitionedEgressColumnarTestsColumnarNoFallback : PartitionedEgressColumnarTestsBase
    {
        public PartitionedEgressColumnarTestsColumnarNoFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }
}
