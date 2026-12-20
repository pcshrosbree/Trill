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

    public struct AnonymousPayloadTextRow
    {
        public int A;
        public string S;
    }

    // Seven array ingress routes, each given an anonymous payload type in an array segment. In columnar mode
    // the ingress copies each payload's members into the batch's columns, one row per element, and every element of
    // the segment must come out as its own row. A Select into a named struct follows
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

        // Issue #117's case, on each route.
        [TestMethod, TestCategory("Gated")]
        public void StreamEventArrayIngressKeepsEveryRowOfASegmentLongerThanABatch()
        {
            var events = LongArray(i => StreamEvent.CreateInterval(i, i + 1L, new { A = i, S = "s" + i }));
            CheckRows(() => LongSegment(events).ToStreamable(), p => new AnonymousPayloadTextRow { A = p.A, S = p.S });
        }

        [TestMethod, TestCategory("Gated")]
        public void TemporalArrayIngressKeepsEveryRowOfASegmentLongerThanABatch()
        {
            var payloads = LongArray(i => new { A = i, S = "s" + i });
            CheckRows(
                () => LongSegment(payloads).ToTemporalArrayStreamable(p => (long)p.A, p => p.A + 1L),
                p => new AnonymousPayloadTextRow { A = p.A, S = p.S });
        }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedStreamEventArrayIngressKeepsEveryRowOfASegmentLongerThanABatch()
        {
            var events = LongArray(i => PartitionedStreamEvent.CreateInterval(i % 2, i, i + 1L, new { A = i, S = "s" + i }));
            CheckRowsPartitioned(() => LongSegment(events).ToStreamable(), p => new AnonymousPayloadTextRow { A = p.A, S = p.S });
        }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedArrayIngressWithStartEdgeKeepsEveryRowOfASegmentLongerThanABatch()
        {
            var payloads = LongArray(i => new { A = i, S = "s" + i });
            CheckRowsPartitioned(
                () => LongSegment(payloads).ToPartitionedArrayStreamable(p => p.A % 2, p => (long)p.A),
                p => new AnonymousPayloadTextRow { A = p.A, S = p.S });
        }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedArrayIngressWithStartAndEndEdgesKeepsEveryRowOfASegmentLongerThanABatch()
        {
            var payloads = LongArray(i => new { A = i, S = "s" + i });
            CheckRowsPartitioned(
                () => LongSegment(payloads).ToPartitionedArrayStreamable(p => p.A % 2, p => (long)p.A, p => p.A + 1L),
                p => new AnonymousPayloadTextRow { A = p.A, S = p.S });
        }

        [TestMethod, TestCategory("Gated")]
        public void AtemporalArrayIngressWithWallClockKeepsEveryRowOfASegmentLongerThanABatch()
        {
            var payloads = LongArray(i => new { A = i, S = "s" + i });
            CheckRows(
                () => LongSegment(payloads).ToAtemporalArrayStreamable(TimelinePolicy.WallClock(), OnCompletedPolicy.EndOfStream),
                p => new AnonymousPayloadTextRow { A = p.A, S = p.S });
        }

        [TestMethod, TestCategory("Gated")]
        public void AtemporalArrayIngressWithSequenceKeepsEveryRowOfASegmentLongerThanABatch()
        {
            var payloads = LongArray(i => new { A = i, S = "s" + i });
            CheckRows(
                () => LongSegment(payloads).ToAtemporalArrayStreamable(TimelinePolicy.Sequence(2), OnCompletedPolicy.EndOfStream),
                p => new AnonymousPayloadTextRow { A = p.A, S = p.S });
        }

        private static T[] Make<T>(Func<int, T> make) => Enumerable.Range(0, Size).Select(make).ToArray();

        private static int LongCount => Config.DataBatchSize + 1;

        private static T[] LongArray<T>(Func<int, T> make) => Enumerable.Range(0, Config.DataBatchSize + LongCount).Select(make).ToArray();

        private static IObservable<ArraySegment<T>> LongSegment<T>(T[] array) => Segment(array, Config.DataBatchSize, LongCount);

        private static void CheckRows<TPayload>(
            Func<IStreamable<Empty, TPayload>> ingress, Expression<Func<TPayload, AnonymousPayloadTextRow>> toNamed)
            => WithReports(
                () =>
                {
                    var input = ingress();
                    AssertColumnar(input);
                    var named = input.Select(toNamed);
                    AssertColumnar(named);
                    return named.ToStreamEventObservable()
                        .Where(e => e.IsData)
                        .Select(e => e.Payload.A + ":" + e.Payload.S)
                        .ToEnumerable()
                        .ToList();
                },
                check: SameRowsAsTheLongSegment);

        private static void CheckRowsPartitioned<TPayload>(
            Func<IStreamable<PartitionKey<int>, TPayload>> ingress, Expression<Func<TPayload, AnonymousPayloadTextRow>> toNamed)
        {
            object select = null;
            WithReports(
                () =>
                {
                    var input = ingress();
                    AssertColumnar(input);
                    var named = input.Select(toNamed);
                    select = named;
                    return named.ToTemporalObservable((k, s, e, p) => p.A + ":" + p.S).ToEnumerable().ToList();
                },
                r => ReferenceEquals(r.Operator, select) && r.Reason == RowModeReason.PartitionedStream,
                SameRowsAsTheLongSegment);
        }

        // Compares the rows as sorted lists, so that output order does not matter.
        private static void SameRowsAsTheLongSegment(List<string> rows)
        {
            var expected = Enumerable.Range(Config.DataBatchSize, LongCount).Select(i => i + ":s" + i).OrderBy(s => s, StringComparer.Ordinal).ToList();
            var got = rows.OrderBy(s => s, StringComparer.Ordinal).ToList();
            Assert.AreEqual(expected.Count, got.Count, "number of rows");
            var differ = expected.Zip(got, (e, g) => (e, g)).FirstOrDefault(x => x.e != x.g);
            Assert.IsNull(differ.e, $"first row that differs: expected {differ.e}, got {differ.g}");
        }

        // One array segment that starts at index First and runs to the end of the array.
        private static IObservable<ArraySegment<T>> Segment<T>(T[] array)
            => Segment(array, First, array.Length - First);

        private static IObservable<ArraySegment<T>> Segment<T>(T[] array, int first, int count)
            => new[] { new ArraySegment<T>(array, first, count) }.ToObservable();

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
        private static void WithReports(
            Func<List<string>> run, Func<RowModeReport, bool> allowed = null, Action<List<string>> check = null)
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
            if (check != null)
            {
                check(rows);
                return;
            }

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
