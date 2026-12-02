// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Sharding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // The form of a partitioned test's query, which decides the key of its Join and so the pipe that runs it.
    public enum JoinPartitionedForm
    {
        // left.Join(right, selector): the key is the partition key (PartitionedEquiJoinPipeSimple).
        Direct,

        // left.Join(right, l => key, r => key, selector): a group key in a partition (PartitionedEquiJoinPipeCompound).
        Keyed,

        // One stream holds both inputs; inside its GroupApply, a Join with key selectors: any other key
        // (PartitionedEquiJoinPipe).
        Grouped,
    }

    internal static class JoinPartitionedHelpers
    {
        internal static string Row<T>(PartitionedStreamEvent<int, T> e, Func<T, string> text)
            => (e.IsStart ? e.StartTime + "+" : e.IsEnd ? "end " + e.StartTime + "-" + e.EndTime : e.StartTime + "-" + e.EndTime) + ":" + text(e.Payload);

        // Every mode gives these rows, sorted as JoinClassPayloadHelpers.Rows sorts them.
        internal static void Gives<T>(string expected, IStreamable<PartitionKey<int>, T> query, Func<T, string> text)
            => Assert.AreEqual(expected, string.Join(", ", query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData)
                .OrderBy(e => e.IsEnd ? e.EndTime : e.StartTime).ThenBy(e => Row(e, text), StringComparer.Ordinal).Select(e => Row(e, text))));

        // The query throws the exception for lost payload identity while it runs, and every row it gave before is one
        // of row mode's rows.
        internal static void Throws<T>(string rowModeRows, string operatorName, IStreamable<PartitionKey<int>, T> query, Func<T, string> text)
            => Throws(rowModeRows, operatorName, given => query.ToStreamEventObservable().Where(e => e.IsData).Do(e => given.Add(Row(e, text))).ToEnumerable().Count());

        // The same for a stream with no key.
        internal static void Throws<T>(string rowModeRows, string operatorName, IStreamable<Empty, T> query, Func<T, string> text)
            => Throws(rowModeRows, operatorName, given => query.ToStreamEventObservable().Where(e => e.IsData).Do(e => given.Add(JoinClassPayloadHelpers.Row(e, text))).ToEnumerable().Count());

        private static void Throws(string rowModeRows, string operatorName, Action<List<string>> run)
        {
            var given = new List<string>();
            Exception thrown = null;
            try
            {
                run(given);
            }
            catch (Exception e)
            {
                thrown = e;
                while (thrown is AggregateException && thrown.InnerException != null)
                {
                    thrown = thrown.InnerException;
                }
            }

            Assert.IsInstanceOfType(thrown, typeof(InvalidOperationException), "the query gave no InvalidOperationException; it gave rows [" + string.Join(", ", given) + "] or threw " + thrown?.GetType().Name);
            StringAssert.StartsWith(thrown.Message, operatorName + " cannot tell whether an end edge of payload type 'SimpleTesting.JoinPayload' ended a start edge with the same start time and key");
            var expected = rowModeRows.Length == 0 ? new List<string>() : rowModeRows.Split(", ").ToList();
            foreach (var row in given)
            {
                Assert.IsTrue(expected.Remove(row), "before the exception the query gave a row that row mode does not: " + row + " (all rows before it: " + string.Join(", ", given) + ")");
            }
        }
    }

    // Join and WhereNotExists on partitioned streams of a class payload whose default comparer compares references.
    // Partition() gives rows: in columnar mode it converts its input's batches, with a new object for each payload, and
    // passes the rows on, so an end edge does not find its start edge in the operator after it. As for streams that
    // are not partitioned (JoinClassPayloadEdgeTests), the operator throws when its rows would depend on whether such a
    // start edge ended, and gives row mode's rows when they do not. Strict columnar mode runs these queries too.
    public abstract class JoinClassPayloadPartitionedTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        // Where one stream holds both inputs, the other input's value v is a payload whose Value is OtherTag + v.
        private const int OtherTag = 100;

        private readonly bool columnar;
        private readonly JoinPartitionedForm form;

        internal JoinClassPayloadPartitionedTestsBase(bool columnar, bool strict, JoinPartitionedForm form)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.form = form;
        }

        // The other input's interval ends at 20 and joins the stored start edges.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdges() => JoinThrows(JoinClassPayloadHelpers.JoinedEdges, Edges(), Seven());

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnTheRight() => JoinThrows(JoinClassPayloadHelpers.JoinedEdges, Edges(), Seven(), edgesOnTheRight: true);

        // The other ways a row of the other input joins the stored start edges after their end edges: its start edge,
        // its interval's start and its end edge.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesThenAStartEdge() => JoinThrows(string.Empty, Edges(), new[] { StreamEvent.CreateStart(10, 7) });

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnTheRightThenAStartEdge() => JoinThrows(string.Empty, Edges(), new[] { StreamEvent.CreateStart(10, 7) }, edgesOnTheRight: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesThenAnInterval() => JoinThrows(string.Empty, EdgesThenPunctuation(), IntervalAtTen());

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnTheRightThenAnInterval() => JoinThrows(string.Empty, EdgesThenPunctuation(), IntervalAtTen(), edgesOnTheRight: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesDuringAnEdge() => JoinThrows(JoinClassPayloadHelpers.JoinedEdges, Edges(), new[] { StreamEvent.CreateStart(0, 7), StreamEvent.CreateEnd(12, 0, 7) });

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnTheRightDuringAnEdge()
            => JoinThrows(JoinClassPayloadHelpers.JoinedEdges, Edges(), new[] { StreamEvent.CreateStart(0, 7), StreamEvent.CreateEnd(12, 0, 7) }, edgesOnTheRight: true);

        // The other input's start edge is at a1's end edge's time; it joins a1's stored start edge after the end edge
        // missed it. Row mode gives no rows.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEdgeEndedAsAnEdgeStarts() => JoinThrows(string.Empty, OneEdge(), new[] { StreamEvent.CreateStart(7, 7) });

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEdgeOnTheRightEndedAsAnEdgeStarts() => JoinThrows(string.Empty, OneEdge(), new[] { StreamEvent.CreateStart(7, 7) }, edgesOnTheRight: true);

        // Malformed input: each end edge carries a new object, so in row mode it ends no start edge and nothing
        // throws. Converted rows cannot tell that from an end edge that carried its start edge's object, so columnar
        // mode throws here too.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesWithNewEndObjects() => JoinThrows(JoinClassPayloadHelpers.JoinedEdges + ", end 1-20:7, end 4-20:7", NewEndObjects(true), Seven());

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnTheRightWithNewEndObjects()
            => JoinThrows(JoinClassPayloadHelpers.JoinedEdges + ", end 1-20:7, end 4-20:7", NewEndObjects(true), Seven(), edgesOnTheRight: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeWithANewEndObject() => WhereNotExistsThrows("1+:a1, end 1-5:a1, 6+:a1", NewEndObjects(false), new[] { StreamEvent.CreatePoint(5, 0) });

        // In the rest of the Join tests the rows do not depend on whether an end edge ended a stored start edge, and
        // every mode gives row mode's rows. Here a1 stays open and the end edge from 4 to 9 has no start edge; a1's
        // start time is not 4.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnOpenStartEdgeAndAnEndEdgeWithoutAStart() => JoinGives("1+:7, end 4-9:7, end 1-20:7", OpenStartAndEndWithoutStart(4), Seven());

        // Null stays null on converted rows: a null end edge did not end a1, and b2's end edge did not end a null
        // start edge.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAStartEdgeAndANullEndEdge() => JoinGives("1+:7, end 1-7:7, end 1-20:7", StartAndNullEnd(), Seven());

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAStartEdgeAndANullEndEdgeOnTheRight() => JoinGives("1+:7, end 1-7:7, end 1-20:7", StartAndNullEnd(), Seven(), edgesOnTheRight: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnANullStartEdgeAndAnEndEdgeOfAnObject() => JoinGives("1+:7, end 1-7:7, end 1-20:7", NullStartAndEndOfAnObject(), Seven());

        // The other input's interval ends at a1's end edge's time, before the end edge misses a1's start edge, and
        // nothing joins it afterwards.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEdgeEndedAsTheIntervalEnds() => JoinGives("1+:7, end 1-7:7", OneEdge(), new[] { StreamEvent.CreateInterval(0, 7, 7) });

        // a1 and b2 are shown again at 6, after the other input's point, so each needs its end edge.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdges() => WhereNotExistsThrows(JoinClassPayloadHelpers.UnmatchedEdges, Edges(), new[] { StreamEvent.CreatePoint(5, 0) });

        // a1 and b2 are hidden until the other input's interval ends at 12; then they would be shown.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesUnderAnIntervalThatEnds() => WhereNotExistsThrows(string.Empty, Edges(), new[] { StreamEvent.CreateInterval(0, 12, 0) });

        // a1 is shown when its end edge misses it; the other input's start edge at 9 would end it from 1 to 9.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeThenAStartEdge() => WhereNotExistsThrows("1+:a1, end 1-7:a1", OneEdge(), new[] { StreamEvent.CreateStart(9, 0) });

        // Both inputs end at a1's end edge's time without moving time forward.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeWhenBothInputsEndAtItsEndEdge()
            => WhereNotExistsThrows("1+:a1, end 1-7:a1", OneEdge(), new[] { StreamEvent.CreatePunctuation<int>(7) }, stops: true);

        // The other input's start edge at a1's end edge's time hides a1 and so gives its end edge: nothing throws.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeEndedAsAnEdgeStarts() => WhereNotExistsGives("1+:a1, end 1-7:a1", OneEdge(), new[] { StreamEvent.CreateStart(7, 0) });

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnTwoEdgesEndedAsAnEdgeStarts()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            var edges = new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(1, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(7, 1, b) };
            WhereNotExistsGives("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", edges, new[] { StreamEvent.CreateStart(7, 0) });
        }

        // The other input's start edge hides the edges for good.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesUnderAStartEdgeThatStaysOpen() => WhereNotExistsGives(string.Empty, Edges(), new[] { StreamEvent.CreateStart(0, 0) });

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnOpenStartEdgeAndAnEndEdgeWithoutAStart()
            => WhereNotExistsGives("12+:a1", OpenStartAndEndWithoutStart(4), new[] { StreamEvent.CreateInterval(0, 12, 0) });

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAStartEdgeAndANullEndEdge() => WhereNotExistsGives("1+:a1, end 1-5:a1, 6+:a1", StartAndNullEnd(), new[] { StreamEvent.CreatePoint(5, 0) });

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnANullStartEdgeAndAnEndEdgeOfAnObject()
            => WhereNotExistsGives("1+:null, end 1-5:null, 6+:null", NullStartAndEndOfAnObject(), new[] { StreamEvent.CreatePoint(5, 0) });

        protected static StreamEvent<int>[] Seven() => new[] { StreamEvent.CreateInterval(0, 20, 7) };

        // a1 starts at 1 and stays open; then an end edge for b2 from the given time to 9, with no start edge.
        protected static StreamEvent<JoinPayload>[] OpenStartAndEndWithoutStart(long endEdgeStart)
            => new[] { StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd(9, endEdgeStart, JoinClassPayloadHelpers.Plain("b", 2)) };

        protected void JoinThrows(string expected, StreamEvent<JoinPayload>[] edges, StreamEvent<int>[] other, bool edgesOnTheRight = false)
        {
            if (this.columnar) JoinPartitionedHelpers.Throws(expected, "Join", Join(edges, other, edgesOnTheRight, null, null), JoinClassPayloadHelpers.IntText);
            else JoinGives(expected, edges, other, edgesOnTheRight);
        }

        protected void JoinGives(string expected, StreamEvent<JoinPayload>[] edges, StreamEvent<int>[] other, bool edgesOnTheRight = false, Expression<Func<JoinPayload, long>> edgeKey = null, Expression<Func<int, long>> otherKey = null)
            => JoinPartitionedHelpers.Gives(expected, Join(edges, other, edgesOnTheRight, edgeKey, otherKey), JoinClassPayloadHelpers.IntText);

        protected void WhereNotExistsThrows(string expected, StreamEvent<JoinPayload>[] edges, StreamEvent<int>[] other, bool stops = false)
        {
            if (this.columnar) JoinPartitionedHelpers.Throws(expected, "WhereNotExists", WhereNotExists(edges, other, stops, null, null), JoinClassPayloadHelpers.PlainText);
            else WhereNotExistsGives(expected, edges, other, stops);
        }

        protected void WhereNotExistsGives(string expected, StreamEvent<JoinPayload>[] edges, StreamEvent<int>[] other, bool stops = false, Expression<Func<JoinPayload, long>> edgeKey = null, Expression<Func<int, long>> otherKey = null)
            => JoinPartitionedHelpers.Gives(expected, WhereNotExists(edges, other, stops, edgeKey, otherKey), JoinClassPayloadHelpers.PlainText);

        // a1 over [1,7) and b2 over [4,9) as start and end edges; each end edge carries its start edge's object.
        private static StreamEvent<JoinPayload>[] Edges()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            return new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(4, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, b) };
        }

        // The edges, then a punctuation at 11, so that the other input's interval from 10 is joined before the query
        // reaches 12.
        private static StreamEvent<JoinPayload>[] EdgesThenPunctuation() => Edges().Append(StreamEvent.CreatePunctuation<JoinPayload>(11)).ToArray();

        private static StreamEvent<int>[] IntervalAtTen() => new[] { StreamEvent.CreateInterval(10, 12, 7), StreamEvent.CreatePunctuation<int>(10) };

        private static StreamEvent<JoinPayload>[] OneEdge()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            return new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a) };
        }

        // a1 from 1 to 7 and, if asked, b2 from 4 to 9, where each end edge carries a new object with its start edge's
        // fields.
        private static StreamEvent<JoinPayload>[] NewEndObjects(bool withB)
        {
            var a = new[] { StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("a", 1)) };
            var b = new[] { StreamEvent.CreateStart(4, JoinClassPayloadHelpers.Plain("b", 2)), StreamEvent.CreateEnd(9, 4, JoinClassPayloadHelpers.Plain("b", 2)) };
            return withB ? new[] { a[0], b[0], a[1], b[1] } : a;
        }

        // a1 starts at 1 and stays open, then a null end edge from 1 to 7.
        private static StreamEvent<JoinPayload>[] StartAndNullEnd()
            => new[] { StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd<JoinPayload>(7, 1, null) };

        // A null start edge at 1 that stays open, then an end edge from 1 to 7 that carries b2.
        private static StreamEvent<JoinPayload>[] NullStartAndEndOfAnObject()
            => new[] { StreamEvent.CreateStart<JoinPayload>(1, null), StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("b", 2)) };

        // The stream of events in partition 1. With stops, it ends without moving time forward.
        private static IStreamable<PartitionKey<int>, T> Partitioned<T>(StreamEvent<T>[] events, bool stops = false)
            => (stops ? JoinClassPayloadHelpers.IngressThatStops(events) : events.ToObservable().ToStreamable()).Partition(e => 1);

        // One stream that holds both inputs, in partition 1.
        private static IStreamable<PartitionKey<int>, JoinPayload> Both(StreamEvent<JoinPayload>[] edges, StreamEvent<int>[] other, bool stops)
        {
            var objects = new Dictionary<(long, int), JoinPayload>();
            JoinPayload ObjectOf(StreamEvent<int> e)
            {
                if (!objects.TryGetValue((e.StartTime, e.Payload), out var o)) objects[(e.StartTime, e.Payload)] = o = JoinClassPayloadHelpers.Plain("other", OtherTag + e.Payload);
                return o;
            }

            var others = other.Select(e => e.IsPunctuation ? StreamEvent.CreatePunctuation<JoinPayload>(e.SyncTime)
                : e.IsStart ? StreamEvent.CreateStart(e.StartTime, ObjectOf(e))
                : e.IsEnd ? StreamEvent.CreateEnd(e.EndTime, e.StartTime, ObjectOf(e))
                : StreamEvent.CreateInterval(e.StartTime, e.EndTime, ObjectOf(e))).ToArray();
            return stops
                ? JoinClassPayloadHelpers.IngressThatStops(edges).Union(JoinClassPayloadHelpers.IngressThatStops(others)).Partition(p => 1)
                : edges.ToObservable().ToStreamable().Union(others.ToObservable().ToStreamable()).Partition(p => 1);
        }

        private static IStreamable<TKey, JoinPayload> EdgesOf<TKey>(IStreamable<TKey, JoinPayload> both) => both.Where(p => p == null || p.Value < OtherTag);

        private static IStreamable<TKey, int> OtherOf<TKey>(IStreamable<TKey, JoinPayload> both) => both.Where(p => p != null && p.Value >= OtherTag).Select(p => p.Value - OtherTag);

        // The Join of the edges with the other input, in the test's form. Its selector returns the other input's value.
        private IStreamable<PartitionKey<int>, int> Join(StreamEvent<JoinPayload>[] edges, StreamEvent<int>[] other, bool edgesOnTheRight, Expression<Func<JoinPayload, long>> edgeKey, Expression<Func<int, long>> otherKey)
        {
            edgeKey ??= p => 0L;
            otherKey ??= v => 0L;
            if (this.form == JoinPartitionedForm.Grouped)
            {
                return edgesOnTheRight
                    ? Both(edges, other, false).GroupApply(p => 0, g => OtherOf(g).Join(EdgesOf(g), otherKey, edgeKey, (l, r) => l), (k, v) => v)
                    : Both(edges, other, false).GroupApply(p => 0, g => EdgesOf(g).Join(OtherOf(g), edgeKey, otherKey, (l, r) => r), (k, v) => v);
            }

            var e = Partitioned(edges);
            var o = Partitioned(other);
            if (this.form == JoinPartitionedForm.Direct) return edgesOnTheRight ? o.Join(e, (l, r) => l) : e.Join(o, (l, r) => r);
            return edgesOnTheRight ? o.Join(e, otherKey, edgeKey, (l, r) => l) : e.Join(o, edgeKey, otherKey, (l, r) => r);
        }

        private IStreamable<PartitionKey<int>, JoinPayload> WhereNotExists(StreamEvent<JoinPayload>[] edges, StreamEvent<int>[] other, bool stops, Expression<Func<JoinPayload, long>> edgeKey, Expression<Func<int, long>> otherKey)
        {
            edgeKey ??= p => 0L;
            otherKey ??= v => 0L;
            if (this.form == JoinPartitionedForm.Grouped)
                return Both(edges, other, stops).GroupApply(p => 0, g => EdgesOf(g).WhereNotExists(OtherOf(g), edgeKey, otherKey), (k, v) => v);

            var e = Partitioned(edges, stops);
            var o = Partitioned(other, stops);
            return this.form == JoinPartitionedForm.Direct ? e.WhereNotExists(o) : e.WhereNotExists(o, edgeKey, otherKey);
        }
    }

    // The forms whose operators have a key of their own: cases that turn on the key.
    public abstract class JoinClassPayloadPartitionedKeyTestsBase : JoinClassPayloadPartitionedTestsBase
    {
        // Trill hashes a long key to its low 32 bits, so 0 and this key have the same hash code.
        private const long SameHashKey = 0x100000000L;

        internal JoinClassPayloadPartitionedKeyTestsBase(bool columnar, bool strict, JoinPartitionedForm form)
            : base(columnar, strict, form)
        {
        }

        // No row of the other input has the edges' key, so nothing joins the stored start edges.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesAndAnIntervalWithAnotherKey()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            JoinGives(string.Empty, new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a) }, Seven(), otherKey: v => 1L);
        }

        // a1 stays open with key 0; the end edge from 1 to 9 has no start edge, a1's start time and another key with
        // a1's key's hash code.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnOpenStartEdgeAndAnEndEdgeWithoutAStartOfAKeyWithTheSameHash()
            => JoinGives("1+:7, end 1-20:7", OpenStartAndEndWithoutStart(1), Seven(), edgeKey: p => p.Value == 1 ? 0L : SameHashKey);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnOpenStartEdgeAndAnEndEdgeWithoutAStartOfAKeyWithTheSameHash()
            => WhereNotExistsGives("1+:a1", OpenStartAndEndWithoutStart(1), new[] { StreamEvent.CreatePoint(20, 0) }, edgeKey: p => p.Value == 1 ? 0L : SameHashKey, otherKey: v => 5L);
    }

    [TestClass]
    public class JoinClassPayloadPartitionedDirectTestsRow : JoinClassPayloadPartitionedTestsBase
    {
        public JoinClassPayloadPartitionedDirectTestsRow() : base(false, false, JoinPartitionedForm.Direct) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedDirectTestsColumnar : JoinClassPayloadPartitionedTestsBase
    {
        public JoinClassPayloadPartitionedDirectTestsColumnar() : base(true, false, JoinPartitionedForm.Direct) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedDirectTestsColumnarStrict : JoinClassPayloadPartitionedTestsBase
    {
        public JoinClassPayloadPartitionedDirectTestsColumnarStrict() : base(true, true, JoinPartitionedForm.Direct) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedKeyedTestsRow : JoinClassPayloadPartitionedKeyTestsBase
    {
        public JoinClassPayloadPartitionedKeyedTestsRow() : base(false, false, JoinPartitionedForm.Keyed) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedKeyedTestsColumnar : JoinClassPayloadPartitionedKeyTestsBase
    {
        public JoinClassPayloadPartitionedKeyedTestsColumnar() : base(true, false, JoinPartitionedForm.Keyed) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedKeyedTestsColumnarStrict : JoinClassPayloadPartitionedKeyTestsBase
    {
        public JoinClassPayloadPartitionedKeyedTestsColumnarStrict() : base(true, true, JoinPartitionedForm.Keyed) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedGroupedTestsRow : JoinClassPayloadPartitionedKeyTestsBase
    {
        public JoinClassPayloadPartitionedGroupedTestsRow() : base(false, false, JoinPartitionedForm.Grouped) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedGroupedTestsColumnar : JoinClassPayloadPartitionedKeyTestsBase
    {
        public JoinClassPayloadPartitionedGroupedTestsColumnar() : base(true, false, JoinPartitionedForm.Grouped) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedGroupedTestsColumnarStrict : JoinClassPayloadPartitionedKeyTestsBase
    {
        public JoinClassPayloadPartitionedGroupedTestsColumnarStrict() : base(true, true, JoinPartitionedForm.Grouped) { }
    }

    // The same on columnar batches from the partitioned array ingress, where the conversion to rows is made by the
    // operator itself (one input is columnar, the other's payload cannot be held in columns) or by the grouping that a
    // key selector or GroupApply adds. Strict columnar mode runs these queries too.
    public abstract class JoinClassPayloadPartitionedIngressTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        private readonly bool columnar;

        internal JoinClassPayloadPartitionedIngressTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.columnar = columnar;

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdges() => Throws(JoinClassPayloadHelpers.JoinedEdges, "Join", Edges().Join(RowOnlySeven(), (l, r) => r.Value), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnTheRight() => Throws(JoinClassPayloadHelpers.JoinedEdges, "Join", RowOnlySeven().Join(Edges(), (l, r) => l.Value), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void KeyedJoinOnEdges() => Throws(JoinClassPayloadHelpers.JoinedEdges, "Join", Edges().Join(RowOnlySeven(), l => 0, r => 0, (l, r) => r.Value), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdges() => Throws(JoinClassPayloadHelpers.UnmatchedEdges, "WhereNotExists", Edges().WhereNotExists(RowOnlyPointAtFive()), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void KeyedWhereNotExistsOnEdges()
            => Throws(JoinClassPayloadHelpers.UnmatchedEdges, "WhereNotExists", Edges().WhereNotExists(RowOnlyPointAtFive(), l => 0, r => 0), JoinClassPayloadHelpers.PlainText);

        // Inside GroupApply, with nothing on the right: each edge needs its end edge.
        [TestMethod, TestCategory("Gated")]
        public void GroupedWhereNotExistsOnEdges()
            => Throws("1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2", "WhereNotExists", Edges().GroupApply(p => 0, g => g.WhereNotExists(g.Where(p => false)), (k, v) => v), JoinClassPayloadHelpers.PlainText);

        // A Union passes on the rows of both inputs: here an empty columnar stream and the rows that Partition()
        // converted.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAUnionWithConvertedEdges()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            var converted = new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(4, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, b) }.ToObservable().ToStreamable().Partition(p => 1);
            Throws(JoinClassPayloadHelpers.JoinedEdges, "Join", Array<JoinPayload>().Union(converted).Join(RowOnlySeven(), (l, r) => r.Value), JoinClassPayloadHelpers.IntText);
        }

        // As JoinClassPayloadEdgeTests' tests of these names, in partition 1. Two start edges with the same start time:
        // a1 on rows that Partition() converted from columns, b2 on rows that carry the objects given. a1's end edge
        // misses and marks both. b2's then finds its own start edge, and the other input's start edge at 7 hides a1
        // and so gives a1's end edge. Every edge has its end edge: nothing throws.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedAndAKeptEdgeEndedAsAnEdgeStarts() => MixedGives("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", false, 7);

        // The same with b2's end edge first.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAKeptAndAConvertedEdgeEndedAsAnEdgeStarts() => MixedGives("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", true, 7);

        // The other input's start edge at 0 hides both for good: a1's end edge marks hidden edges, and b2's finds a
        // hidden one.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedAndAKeptEdgeUnderAStartEdgeThatStaysOpen() => MixedGives(string.Empty, false, 0);

        // The other input's start edge comes later, at 9: b2 has its end edge, but a1 is still shown when the query
        // leaves 7.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedAndAKeptEdgeThenAStartEdge()
            => Throws("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", "WhereNotExists", ConvertedEdge().Union(KeptEdge()).WhereNotExists(StartAt(9)), JoinClassPayloadHelpers.PlainText);

        // The same without b2: the Union still passes on that a1's rows were converted.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedEdgeAndNoKeptEdgeThenAStartEdge()
            => Throws("1+:a1, end 1-7:a1", "WhereNotExists", ConvertedEdge().Union(KeptEdge(false)).WhereNotExists(StartAt(9)), JoinClassPayloadHelpers.PlainText);

        private static IStreamable<PartitionKey<int>, T> Array<T>(params PartitionedStreamEvent<int, T>[] events)
            => new[] { new ArraySegment<PartitionedStreamEvent<int, T>>(events) }.ToObservable().ToStreamable();

        // a1 over [1,7) and b2 over [4,9) in partition 1, as start and end edges; each end edge carries its start
        // edge's object.
        private static IStreamable<PartitionKey<int>, JoinPayload> Edges()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            return Array(PartitionedStreamEvent.CreateStart(1, 1, a), PartitionedStreamEvent.CreateStart(1, 4, b), PartitionedStreamEvent.CreateEnd(1, 7, 1, a), PartitionedStreamEvent.CreateEnd(1, 9, 4, b));
        }

        private static IStreamable<PartitionKey<int>, JoinRowOnlyPayload> RowOnlySeven() => Array(PartitionedStreamEvent.CreateInterval(1, 0, 20, new JoinRowOnlyPayload { Value = 7 }));

        private static IStreamable<PartitionKey<int>, JoinRowOnlyPayload> RowOnlyPointAtFive() => Array(PartitionedStreamEvent.CreatePoint(1, 5, new JoinRowOnlyPayload { Value = 0 }));

        // a1 over [1,7) in partition 1 as a start and an end edge, on the rows that Partition() gives.
        private static IStreamable<PartitionKey<int>, JoinPayload> ConvertedEdge()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            return new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a) }.ToObservable().ToStreamable().Partition(p => 1);
        }

        // b2 over [1,7) as a start and an end edge (or no rows), selected from a payload that cannot be held in
        // columns: each edge carries the object given.
        private static IStreamable<Empty, JoinPayload> KeptRows(bool given = true)
        {
            var b = new JoinRowOnlyHolder { Held = JoinClassPayloadHelpers.Plain("b", 2) };
            var events = given ? new[] { StreamEvent.CreateStart(1, b), StreamEvent.CreateEnd(7, 1, b) } : new StreamEvent<JoinRowOnlyHolder>[0];
            return events.ToObservable().ToStreamable().Select(h => h.Held);
        }

        // The same in partition 1.
        private static IStreamable<PartitionKey<int>, JoinPayload> KeptEdge(bool given = true) => KeptRows(given).Partition(p => 1);

        private static IStreamable<PartitionKey<int>, int> StartAt(long time) => new[] { StreamEvent.CreateStart(time, 0) }.ToObservable().ToStreamable().Partition(e => 1);

        // A WhereNotExists whose left input is the Union of a converted edge and a kept edge gives these rows. In the
        // columnar modes the row-mode reports must show the two branches: Partition() reported that it converted the
        // converted branch, and the stream the kept branch gives to its Partition() reported that it runs in rows
        // because its payload type cannot be held in columns.
        private void MixedGives(string expected, bool keptFirst, long start)
        {
            var reports = new ConcurrentQueue<RowModeReport>();
            Config.RowModeReporter = reports.Enqueue;
            try
            {
                var converted = ConvertedEdge();
                var keptRows = KeptRows();
                var kept = keptRows.Partition(p => 1);
                var left = keptFirst ? kept.Union(converted) : converted.Union(kept);
                JoinPartitionedHelpers.Gives(expected, left.WhereNotExists(StartAt(start)), JoinClassPayloadHelpers.PlainText);
                if (!this.columnar) return;
                Assert.IsTrue(
                    reports.Any(r => ReferenceEquals(r.Operator, converted) && r.Reason == RowModeReason.PartitionedStream),
                    "Partition() did not report that it converted the converted branch; the reports: " + string.Join("; ", reports));
                Assert.IsTrue(
                    reports.Any(r => ReferenceEquals(r.Operator, keptRows) && r.Reason == RowModeReason.TypeNotColumnar && r.NonColumnarType == typeof(JoinRowOnlyHolder)),
                    "the kept branch did not report that it runs in rows; the reports: " + string.Join("; ", reports));
            }
            finally
            {
                Config.RowModeReporter = null;
            }
        }

        private void Throws<T>(string expected, string operatorName, IStreamable<PartitionKey<int>, T> query, Func<T, string> text)
        {
            if (this.columnar) JoinPartitionedHelpers.Throws(expected, operatorName, query, text);
            else JoinPartitionedHelpers.Gives(expected, query, text);
        }
    }

    // The same through the public sharded classes. ShardedStreamable takes any streams: here one that Partition()
    // gives, whose rows it converted from columns in columnar mode. ReKey puts a first-level grouping over the shard;
    // Unshuffle is a ReKey to no key, after which the shard's stream can be partitioned again. The grouping and that
    // second Partition() must pass on that the rows were converted, so that the operator after them throws.
    public abstract class JoinClassPayloadPartitionedShardedTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        private readonly bool columnar;

        internal JoinClassPayloadPartitionedShardedTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.columnar = columnar;

        // A Join over a re-keyed shard is not tested here: the shard still carries the partitioned stream's low
        // watermark row, which a Join that is not partitioned reads as an end edge of no fixed key.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfAReKeyedShard()
            => Throws(
                JoinClassPayloadHelpers.UnmatchedEdges,
                "WhereNotExists",
                One(Shard(Edges()).ReKey(p => 0).Query(Shard(PointAtFive()).ReKey(v => 0), (l, r) => l.WhereNotExists(r)).Unshuffle()),
                JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAShardPartitionedAgain()
            => Throws(JoinClassPayloadHelpers.JoinedEdges, "Join", One(Shard(Edges()).Unshuffle()).Partition(p => 1).Join(Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfAShardPartitionedAgain()
            => Throws(JoinClassPayloadHelpers.UnmatchedEdges, "WhereNotExists", One(Shard(Edges()).Unshuffle()).Partition(p => 1).WhereNotExists(PointAtFive()), JoinClassPayloadHelpers.PlainText);

        // a1 over [1,7) and b2 over [4,9) as start and end edges, each end edge with its start edge's object, on the
        // rows that Partition() gives.
        private static IStreamable<PartitionKey<int>, JoinPayload> Edges()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            return new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(4, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, b) }.ToObservable().ToStreamable().Partition(p => 1);
        }

        private static IStreamable<PartitionKey<int>, int> Seven() => new[] { StreamEvent.CreateInterval(0, 20, 7) }.ToObservable().ToStreamable().Partition(v => 1);

        private static IStreamable<PartitionKey<int>, int> PointAtFive() => new[] { StreamEvent.CreatePoint(5, 0) }.ToObservable().ToStreamable().Partition(v => 1);

        private static IShardedStreamable<TKey, T> Shard<TKey, T>(IStreamable<TKey, T> stream) => new ShardedStreamable<TKey, T>(new[] { stream });

        // The stream of a sharded streamable's one shard.
        private static IStreamable<TKey, T> One<TKey, T>(IShardedStreamable<TKey, T> sharded) => ((ShardedStreamable<TKey, T>)sharded).Streamables[0];

        private void Throws<T>(string expected, string operatorName, IStreamable<PartitionKey<int>, T> query, Func<T, string> text)
        {
            if (this.columnar) JoinPartitionedHelpers.Throws(expected, operatorName, query, text);
            else JoinPartitionedHelpers.Gives(expected, query, text);
        }

        private void Throws<T>(string expected, string operatorName, IStreamable<Empty, T> query, Func<T, string> text)
        {
            if (this.columnar) JoinPartitionedHelpers.Throws(expected, operatorName, query, text);
            else Assert.AreEqual(expected, JoinClassPayloadHelpers.Rows(query, text));
        }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedShardedTestsRow : JoinClassPayloadPartitionedShardedTestsBase
    {
        public JoinClassPayloadPartitionedShardedTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedShardedTestsColumnar : JoinClassPayloadPartitionedShardedTestsBase
    {
        public JoinClassPayloadPartitionedShardedTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedShardedTestsColumnarStrict : JoinClassPayloadPartitionedShardedTestsBase
    {
        public JoinClassPayloadPartitionedShardedTestsColumnarStrict() : base(true, true) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedIngressTestsRow : JoinClassPayloadPartitionedIngressTestsBase
    {
        public JoinClassPayloadPartitionedIngressTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedIngressTestsColumnar : JoinClassPayloadPartitionedIngressTestsBase
    {
        public JoinClassPayloadPartitionedIngressTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class JoinClassPayloadPartitionedIngressTestsColumnarStrict : JoinClassPayloadPartitionedIngressTestsBase
    {
        public JoinClassPayloadPartitionedIngressTestsColumnarStrict() : base(true, true) { }
    }
}
