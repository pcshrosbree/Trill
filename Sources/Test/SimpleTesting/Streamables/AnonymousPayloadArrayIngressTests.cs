// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct AnonymousPayloadRow
    {
        public int A;
        public long B;
    }

    // The seven public array ingresses, each given an anonymous payload type in an array segment that starts at
    // index 1. In columnar mode the ingress copies each payload's members into the batch's columns, one row per
    // element, and every element of the segment must come out as its own row. A Select into a named struct follows
    // the ingress, so that no anonymous type reaches the egress; the columnar classes check that the ingress is
    // columnar and that it does not report a fall back to row mode.
    public abstract class AnonymousPayloadArrayIngressTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // Six elements; the segment holds the last five.
        private const int Size = 6;
        private const int First = 1;

        private static readonly string[] Expected = { "1:10", "2:20", "3:30", "4:40", "5:50" };

        internal AnonymousPayloadArrayIngressTestsBase(ConfigModifier modifier) : base(modifier) { }

        [TestMethod, TestCategory("Gated")]
        public void StreamEventArrayIngressKeepsEveryAnonymousPayloadRow()
        {
            var events = Make(i => new { A = i, B = (long)i * 10 })
                .Select((p, i) => StreamEvent.CreateInterval(i * 10L, (i * 10L) + 1, p)).ToArray();

            Check(() => Segment(events).ToStreamable(), p => new AnonymousPayloadRow { A = p.A, B = p.B });
        }

        [TestMethod, TestCategory("Gated")]
        public void TemporalArrayIngressKeepsEveryAnonymousPayloadRow()
        {
            var payloads = Make(i => new { A = i, B = (long)i * 10 });

            Check(
                () => Segment(payloads).ToTemporalArrayStreamable(p => p.B, p => p.B + 1),
                p => new AnonymousPayloadRow { A = p.A, B = p.B });
        }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedStreamEventArrayIngressKeepsEveryAnonymousPayloadRow()
        {
            var events = Make(i => new { A = i, B = (long)i * 10 })
                .Select((p, i) => PartitionedStreamEvent.CreateInterval(i % 2, i * 10L, (i * 10L) + 1, p)).ToArray();

            CheckPartitioned(() => Segment(events).ToStreamable(), p => new AnonymousPayloadRow { A = p.A, B = p.B });
        }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedArrayIngressWithStartEdgeKeepsEveryAnonymousPayloadRow()
        {
            var payloads = Make(i => new { A = i, B = (long)i * 10 });

            CheckPartitioned(
                () => Segment(payloads).ToPartitionedArrayStreamable(p => p.A % 2, p => p.B),
                p => new AnonymousPayloadRow { A = p.A, B = p.B });
        }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedArrayIngressWithStartAndEndEdgesKeepsEveryAnonymousPayloadRow()
        {
            var payloads = Make(i => new { A = i, B = (long)i * 10 });

            CheckPartitioned(
                () => Segment(payloads).ToPartitionedArrayStreamable(p => p.A % 2, p => p.B, p => p.B + 1),
                p => new AnonymousPayloadRow { A = p.A, B = p.B });
        }

        [TestMethod, TestCategory("Gated")]
        public void AtemporalArrayIngressWithWallClockKeepsEveryAnonymousPayloadRow()
        {
            var payloads = Make(i => new { A = i, B = (long)i * 10 });

            Check(
                () => Segment(payloads).ToAtemporalArrayStreamable(TimelinePolicy.WallClock(), OnCompletedPolicy.EndOfStream),
                p => new AnonymousPayloadRow { A = p.A, B = p.B });
        }

        [TestMethod, TestCategory("Gated")]
        public void AtemporalArrayIngressWithSequenceKeepsEveryAnonymousPayloadRow()
        {
            var payloads = Make(i => new { A = i, B = (long)i * 10 });

            Check(
                () => Segment(payloads).ToAtemporalArrayStreamable(TimelinePolicy.Sequence(2), OnCompletedPolicy.EndOfStream),
                p => new AnonymousPayloadRow { A = p.A, B = p.B });
        }

        private static T[] Make<T>(Func<int, T> make) => Enumerable.Range(0, Size).Select(make).ToArray();

        // One array segment that starts at index First and runs to the end of the array.
        private static IObservable<ArraySegment<T>> Segment<T>(T[] array)
            => new[] { new ArraySegment<T>(array, First, array.Length - First) }.ToObservable();

        private static void Check<TPayload>(
            Func<IStreamable<Empty, TPayload>> ingress, Expression<Func<TPayload, AnonymousPayloadRow>> toNamed)
            => WithReports(() =>
            {
                var input = ingress();
                AssertColumnar(input);
                var named = input.Select(toNamed);
                AssertColumnar(named);
                return named.ToStreamEventObservable()
                    .Where(e => e.IsData)
                    .Select(e => e.Payload.A + ":" + e.Payload.B)
                    .ToEnumerable()
                    .ToList();
            });

        // A Select on a partitioned stream has no columnar form, so it runs in row mode and reports that, reading the
        // rows from the batches the columnar ingress wrote. That report is the only one allowed; the ingress itself
        // must be columnar and must not report.
        private static void CheckPartitioned<TPayload>(
            Func<IStreamable<PartitionKey<int>, TPayload>> ingress, Expression<Func<TPayload, AnonymousPayloadRow>> toNamed)
        {
            object select = null;
            WithReports(
                () =>
                {
                    var input = ingress();
                    AssertColumnar(input);
                    var named = input.Select(toNamed);
                    select = named;
                    return named.ToTemporalObservable((k, s, e, p) => p.A + ":" + p.B).ToEnumerable().ToList();
                },
                r => ReferenceEquals(r.Operator, select) && r.Reason == RowModeReason.PartitionedStream);
        }

        // Builds and runs the query with the row-mode reporter set. In the columnar classes no operator may report
        // a fall back to row mode, other than the reports allowed, so the rows checked are the ones the columnar
        // ingress wrote. The rows are checked last, so that a failure names the rows the query gave.
        private static void WithReports(Func<List<string>> run, Func<RowModeReport, bool> allowed = null)
        {
            var reports = new List<RowModeReport>();
            Config.RowModeReporter = r =>
            {
                lock (reports) reports.Add(r);
            };
            List<string> rows;
            try
            {
                rows = run();
            }
            finally
            {
                Config.RowModeReporter = null;
            }

            var unexpected = reports.Where(r => allowed == null || !allowed(r)).ToList();
            Assert.AreEqual(0, unexpected.Count, string.Join("; ", unexpected));
            CollectionAssert.AreEquivalent(
                Expected,
                rows,
                "rows for the segment's anonymous payloads: expected " + string.Join(" ", Expected) + "; got " + string.Join(" ", rows));
        }

        private static void AssertColumnar<TKey, TPayload>(IStreamable<TKey, TPayload> result)
            => Assert.AreEqual(!Config.ForceRowBasedExecution, result.Properties.IsColumnar, result.GetType().Name + " columnar");
    }

    [TestClass]
    public class AnonymousPayloadArrayIngressTestsRow : AnonymousPayloadArrayIngressTestsBase
    {
        public AnonymousPayloadArrayIngressTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    // The default settings, where a failed code generation falls back to row mode.
    [TestClass]
    public class AnonymousPayloadArrayIngressTestsColumnarFallback : AnonymousPayloadArrayIngressTestsBase
    {
        public AnonymousPayloadArrayIngressTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }
    }

    [TestClass]
    public class AnonymousPayloadArrayIngressTestsColumnarNoFallback : AnonymousPayloadArrayIngressTestsBase
    {
        public AnonymousPayloadArrayIngressTestsColumnarNoFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }
}
