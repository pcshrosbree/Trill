// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reflection;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // What strict columnar mode does when a test's query is built, before the query runs.
    public enum ClipIdentityStrictRefusal
    {
        // Nothing: strict columnar mode runs the query.
        None,

        // The Join cannot generate its selector (#133), so it refuses with a code generation failure.
        CodeGeneration,

        // Columnar code cannot use the Join's payload comparer, so it refuses that comparer.
        Comparer,
    }

    internal static class ClipIdentityHelpers
    {
        // Row mode's rows for a Join on the edges a1 over [1,7) and b2 over [4,9) that passes them on, clipped at 8.
        internal const string ClippedEdges = "1+:a1, 4+:b2, end 1-7:a1, end 4-8:b2";

        // The same with the end edges given new objects: no end edge ends its start edge, so both are clipped at 8.
        internal const string ClippedNewEndObjects = "1+:a1, 4+:b2, end 1-8:a1, end 4-8:b2";

        // A comparer that reads the fields, so that a Join matches the edges itself.
        internal static readonly IEqualityComparerExpression<JoinPayload> Fields
            = new EqualityComparerExpression<JoinPayload>((x, y) => x.Name == y.Name && x.Value == y.Value, x => x.Value);

        internal static StreamEvent<JoinPayload>[] EdgeEvents()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            return new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(4, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, b) };
        }

        // Each end edge carries a new object with its start edge's fields: malformed input.
        internal static StreamEvent<JoinPayload>[] NewEndObjects()
            => new[]
            {
                StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateStart(4, JoinClassPayloadHelpers.Plain("b", 2)),
                StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd(9, 4, JoinClassPayloadHelpers.Plain("b", 2)),
            };

        // a1 starts at 1 and stays open; then an end edge to 7 with the given start time and payload.
        internal static StreamEvent<JoinPayload>[] OpenStartAndEnd(JoinPayload start, long endEdgeStart, JoinPayload end)
            => new[] { StreamEvent.CreateStart(1, start), StreamEvent.CreateEnd(7, endEdgeStart, end) };

        // a1 over [1,9) as a start and an end edge.
        internal static StreamEvent<JoinPayload>[] LongEdge()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            return new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(9, 1, a) };
        }

        // b2 over [1,7) as a start and an end edge.
        internal static StreamEvent<JoinPayload>[] ShortEdge()
        {
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            return new[] { StreamEvent.CreateStart(1, b), StreamEvent.CreateEnd(7, 1, b) };
        }

        // In columnar mode the rows are converted from columns here, as an operator converts a columnar input.
        internal static IStreamable<Empty, JoinPayload> Converted(params StreamEvent<JoinPayload>[] events) => JoinClassPayloadHelpers.Ingress(false, events).ColumnToRow();

        // The rows of these events, selected from a payload type that cannot be held in columns: each carries the
        // object given, in every mode.
        internal static IStreamable<Empty, JoinPayload> Kept(params StreamEvent<JoinPayload>[] events)
        {
            var holders = new Dictionary<JoinPayload, JoinRowOnlyHolder>();
            JoinRowOnlyHolder Holder(JoinPayload p)
            {
                if (!holders.TryGetValue(p, out var h)) holders[p] = h = new JoinRowOnlyHolder { Held = p };
                return h;
            }

            return events.Select(e => e.IsStart ? StreamEvent.CreateStart(e.StartTime, Holder(e.Payload)) : StreamEvent.CreateEnd(e.EndTime, e.StartTime, Holder(e.Payload)))
                .ToObservable().ToStreamable().Select(h => h.Held);
        }

        internal static IStreamable<Empty, int> PointAt(long time) => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreatePoint(time, 0));

        // A start edge at 0 that stays open, of a payload that cannot be held in columns.
        internal static IStreamable<Empty, JoinRowOnlyPayload> RowOnlyStartAtZero() => new[] { StreamEvent.CreateStart(0, new JoinRowOnlyPayload { Value = 7 }) }.ToObservable().ToStreamable();

        internal static string ValuedText(JoinValuedPayload p) => p.Name + p.Value;

        // The end edges a Clip pipe holds in its missedEnds lists (one list, or one for each partition).
        internal static int MissedEnds(object pipe)
        {
            const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var list = pipe.GetType().GetField("missedEnds", Flags);
            if (list != null) return ((ICollection)list.GetValue(pipe)).Count;
            var data = pipe.GetType().GetField("partitionData", Flags) ?? throw new AssertFailedException(pipe.GetType().Name + " has no field missedEnds");
            int count = 0;
            foreach (var entry in (Array)data.FieldType.GetField("entries").GetValue(data.GetValue(pipe)))
            {
                var partition = entry.GetType().GetField("value").GetValue(entry);
                if (partition == null) continue;
                var partitionList = partition.GetType().GetField("missedEnds") ?? throw new AssertFailedException(pipe.GetType().Name + " has no field missedEnds");
                count += ((ICollection)partitionList.GetValue(partition)).Count;
            }

            return count;
        }
    }

    // Passes on its source's rows and keeps the observer it is subscribed with. For the left input of a binary
    // operator, that observer's Parent is the operator's pipe.
    internal sealed class ClipIdentityCapture<TKey, TPayload> : IStreamable<TKey, TPayload>
    {
        private readonly IStreamable<TKey, TPayload> source;
        private IStreamObserver<TKey, TPayload> observer;

        public ClipIdentityCapture(IStreamable<TKey, TPayload> source) => this.source = source;

        public StreamProperties<TKey, TPayload> Properties => this.source.Properties;

        public string ErrorMessages => this.source.ErrorMessages;

        public IDisposable Subscribe(IStreamObserver<TKey, TPayload> observer)
        {
            this.observer = observer;
            return this.source.Subscribe(observer);
        }

        public object Pipe()
        {
            for (var t = this.observer.GetType(); t != null; t = t.BaseType)
            {
                var parent = t.GetField("Parent", BindingFlags.NonPublic | BindingFlags.Instance);
                if (parent != null) return parent.GetValue(this.observer);
            }

            throw new AssertFailedException("the observer has no Parent");
        }
    }

    // ClipEventDuration on class payloads whose default comparer compares references (#197). Clip matches each left end
    // edge to its start edge with that comparer. Rows converted from columnar batches carry a new object for each edge,
    // so such an end edge missed its start edge, and Clip kept the event until the next right event, with no error.
    // When an end edge that is not null misses, Clip now throws as the query leaves its time (or both inputs complete)
    // if a start edge that is not null and has its start time and key is still stored; and a Join passes on that its
    // inputs' rows were converted. Row mode is the oracle: where nothing throws, every mode gives its rows. A query
    // that throws stops in the middle of a batch, so these tests do not check the memory pools.
    public abstract class ClipIdentityTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        // Trill hashes a long key to its low 32 bits, so 0 and this key have the same hash code.
        private const long SameHashKey = 0x100000000L;

        private readonly bool columnar;
        private readonly bool strict;

        internal ClipIdentityTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        // The issue's query. The Join's selector cannot be generated, so in columnar mode the Join converts both inputs
        // to rows and passes on the left payloads; Clip misses a1's end edge at 7.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinThatFallsBack()
            => Throws(ClipIdentityHelpers.ClippedEdges, () => Joined().ClipEventDuration(ClipIdentityHelpers.PointAt(8)), ClipIdentityStrictRefusal.CodeGeneration);

        // The same with no right row, so nothing clips a1 later: Clip throws at the end edge itself.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinThatFallsBackWithNoRightRow()
            => Throws("1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2", () => Joined().ClipEventDuration(new StreamEvent<int>[0].ToObservable().ToStreamable()), ClipIdentityStrictRefusal.CodeGeneration);

        // The Join on its own gives row mode's rows: its field comparer matches the edges.
        [TestMethod, TestCategory("Gated")]
        public void JoinThatFallsBackWithoutClip()
            => Gives("1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2", Joined, JoinClassPayloadHelpers.PlainText, ClipIdentityStrictRefusal.CodeGeneration);

        // A class whose Equals(object) compares the fields: its end edges find their start edges.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinThatFallsBackOfAValuedClass()
            => Gives(
                ClipIdentityHelpers.ClippedEdges,
                () => JoinClassPayloadHelpers.Edges((n, v) => new JoinValuedPayload { Name = n, Value = v })
                    .SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<JoinValuedPayload>((x, y) => x.Name == y.Name && x.Value == y.Value, x => x.Value))
                    .Join(JoinClassPayloadHelpers.Seven(), (l, r) => l).ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                ClipIdentityHelpers.ValuedText,
                ClipIdentityStrictRefusal.CodeGeneration);

        // Both edges are clipped at 5, before their end edges, which then find no start edge at all.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinThatFallsBackBeforeTheEndEdges()
            => Gives("1+:a1, 4+:b2, end 1-5:a1, end 4-5:b2", () => Joined().ClipEventDuration(ClipIdentityHelpers.PointAt(5)), JoinClassPayloadHelpers.PlainText, ClipIdentityStrictRefusal.CodeGeneration);

        // A comparer that reads the fields, set after the Join, matches the converted end edges.
        [TestMethod, TestCategory("Gated")]
        public void ClipWithAFieldComparerAfterAJoinThatFallsBack()
            => Gives(
                ClipIdentityHelpers.ClippedEdges,
                () => Joined().SetProperty().PayloadEqualityComparer(ClipIdentityHelpers.Fields).ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                JoinClassPayloadHelpers.PlainText,
                ClipIdentityStrictRefusal.CodeGeneration);

        // The Join's default comparer cannot be used by columnar code, so the Join converts its inputs; it starts no
        // right row after the edges, so it does not throw itself, and Clip misses a1's end edge.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinWithTheDefaultComparer()
            => Throws(
                ClipIdentityHelpers.ClippedEdges,
                () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).Join(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(0, 7)), (l, r) => l)
                    .ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                ClipIdentityStrictRefusal.Comparer);

        // Only the left input is columnar: the Join converts it without trying to generate code, also in strict columnar
        // mode, and passes on the left payloads.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinWhenOnlyTheLeftInputIsColumnar()
            => Throws(ClipIdentityHelpers.ClippedEdges, () => LeftWithFields().Join(JoinClassPayloadTestsBase.RowOnlySeven(), (l, r) => l).ClipEventDuration(ClipIdentityHelpers.PointAt(8)));

        // Only the right input is columnar, and the selector passes on the right payloads.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinThatPassesOnItsRightPayloads()
            => Throws(ClipIdentityHelpers.ClippedEdges, () => JoinClassPayloadTestsBase.RowOnlySeven().Join(LeftWithFields(), (l, r) => r).ClipEventDuration(ClipIdentityHelpers.PointAt(8)));

        // A second Join, both of whose inputs are rows, passes on that the first one's left rows were converted. Its right
        // start edge never ends, so the second Join joins nothing after the end edges and does not throw itself.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterTwoJoins()
            => Throws(
                ClipIdentityHelpers.ClippedEdges,
                () => LeftWithFields().Join(JoinClassPayloadTestsBase.RowOnlySeven(), (l, r) => l).Join(ClipIdentityHelpers.RowOnlyStartAtZero(), (l, r) => l)
                    .ClipEventDuration(ClipIdentityHelpers.PointAt(8)));

        // The left rows keep their objects and only the right input is converted: each end edge finds its start edge.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinWhenOnlyTheRightInputIsColumnar()
            => Gives(
                ClipIdentityHelpers.ClippedEdges,
                () => ClipIdentityHelpers.Kept(ClipIdentityHelpers.EdgeEvents()).Join(JoinClassPayloadHelpers.Seven(), (l, r) => l).ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                JoinClassPayloadHelpers.PlainText);

        // A selector that builds a new payload for each row, with both edges clipped at 5, before their end edges.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinThatBuildsPayloadsBeforeTheEndEdges()
            => Gives("1+:a8, 4+:b9, end 1-5:a8, end 4-5:b9", () => BuildsPayloads().ClipEventDuration(ClipIdentityHelpers.PointAt(5)), JoinClassPayloadHelpers.PlainText);

        // The same clipped at 8. The Join builds a new object for each end edge too, so in row mode a1's end edge does not
        // end its start edge, and Clip keeps a1 until 8. The columnar modes cannot tell that from a lost match and throw.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoinThatBuildsPayloads()
            => Throws("1+:a8, 4+:b9, end 1-8:a8, end 4-8:b9", () => BuildsPayloads().ClipEventDuration(ClipIdentityHelpers.PointAt(8)));

        // Clip on converted rows with no Join.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedEdges()
            => Throws(ClipIdentityHelpers.ClippedEdges, () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.EdgeEvents()).ClipEventDuration(ClipIdentityHelpers.PointAt(8)));

        // Malformed input: in row mode no end edge ends its start edge. Converted rows cannot tell that from a lost match,
        // so the columnar modes throw.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnEdgesWithNewEndObjects()
            => Throws(ClipIdentityHelpers.ClippedNewEndObjects, () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.NewEndObjects()).ClipEventDuration(ClipIdentityHelpers.PointAt(8)));

        // Null stays null on converted rows: a null end edge did not end a1, and b2's end edge did not end a null start
        // edge. Two null edges match.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAStartEdgeAndANullEndEdge()
            => Gives("1+:a1, end 1-8:a1", () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 1, null)).ClipEventDuration(ClipIdentityHelpers.PointAt(8)), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnANullStartEdgeAndAnEndEdgeOfAnObject()
            => Gives("1+:null, end 1-8:null", () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.OpenStartAndEnd(null, 1, JoinClassPayloadHelpers.Plain("b", 2))).ClipEventDuration(ClipIdentityHelpers.PointAt(8)), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnNullEdges()
            => Gives("1+:null, end 1-7:null", () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.OpenStartAndEnd(null, 1, null)).ClipEventDuration(ClipIdentityHelpers.PointAt(8)), JoinClassPayloadHelpers.PlainText);

        // a1 stays open; the end edge from 4 to 7 has no start edge, and a1's start time is not 4.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnOpenStartEdgeAndAnEndEdgeWithoutAStart()
            => Gives("1+:a1, end 1-8:a1", () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 4, JoinClassPayloadHelpers.Plain("b", 2))).ClipEventDuration(ClipIdentityHelpers.PointAt(8)), JoinClassPayloadHelpers.PlainText);

        // As above with the end edge from 1 to 7, but a1's key is 0 and the end edge's is SameHashKey, so its start time is
        // a1's but its key is not.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnOpenStartEdgeAndAnEndEdgeWithoutAStartOfAKeyWithTheSameHash()
            => Gives(
                "1+:a1, end 1-8:a1",
                () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 1, JoinClassPayloadHelpers.Plain("b", 2)))
                    .ClipEventDuration(ClipIdentityHelpers.PointAt(8), l => l.Value == 1 ? 0L : SameHashKey, r => 0L),
                JoinClassPayloadHelpers.PlainText);

        // A converted edge a1 over [1,9) and a kept edge b2 over [1,7), with the same start time and key. b2's end edge
        // finds its start edge; a1 is clipped at 8, before its end edge.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAConvertedAndAKeptEdge()
            => Gives(
                "1+:a1, 1+:b2, end 1-7:b2, end 1-8:a1",
                () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.LongEdge()).Union(ClipIdentityHelpers.Kept(ClipIdentityHelpers.ShortEdge())).ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                JoinClassPayloadHelpers.PlainText);

        // a1 ends at 7, the right point's time. Its end edge reaches Clip before the point, and Clip takes the left row
        // first at the same time: in the columnar modes it misses a1's start edge, and the point then ends a1 at 7, as
        // row mode's end edge does. Every mode gives these rows.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnEdgeEndedAtTheRightPointsTimeEndEdgeFirst() => SameTime(endEdgeFirst: true);

        // The point reaches Clip first and ends a1 at 7; a1's end edge then finds no start edge.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnEdgeEndedAtTheRightPointsTimePointFirst() => SameTime(endEdgeFirst: false);

        // Both inputs end at a1's end edge's time without moving time forward.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnEdgeWhenBothInputsEndAtItsEndEdge()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            Throws(
                "1+:a1, end 1-7:a1",
                () => JoinClassPayloadHelpers.IngressThatStops(StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a)).ColumnToRow()
                    .ClipEventDuration(JoinClassPayloadHelpers.IngressThatStops(StreamEvent.CreatePunctuation<int>(7))));
        }

        // A zero-length row at 5 (sync time 5, other time 5), which Clip takes as an end edge whose start time is 5, comes
        // before a1's start edge at 5. No start edge is stored when it misses, so Clip does not record it, and a1's later
        // start edge does not make the query throw. Row mode does not match the row to a1 either.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAZeroLengthRowBeforeAStartEdgeAtItsTime()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            Gives("5+:a1, end 5-8:a1", () => ClipIdentityHelpers.Converted(new StreamEvent<JoinPayload>(5, 5, a), StreamEvent.CreateStart(5, a)).ClipEventDuration(ClipIdentityHelpers.PointAt(8)), JoinClassPayloadHelpers.PlainText);
        }

        // An end edge that matches no start edge, with no stored start edge it may have ended: Clip records nothing for
        // it. The rows do not show that, so the test reads the pipe's list once the end edge is processed.
        [TestMethod, TestCategory("Gated")]
        public void ClipRecordsNoMissWithoutAStartEdge()
        {
            var left = new Subject<StreamEvent<JoinPayload>>();
            var right = new Subject<StreamEvent<int>>();
            var capture = new ClipIdentityCapture<Empty, JoinPayload>(left.ToStreamable().ColumnToRow());
            using (capture.ClipEventDuration(right.ToStreamable()).ToStreamEventObservable().Subscribe(e => { }))
            {
                left.OnNext(StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("b", 2)));
                left.OnNext(StreamEvent.CreatePunctuation<JoinPayload>(7));
                right.OnNext(StreamEvent.CreatePunctuation<int>(7));
                var pipe = capture.Pipe();
                Assert.AreEqual(0, ((BinaryPipe<Empty, JoinPayload, int, JoinPayload>)pipe).CurrentlyBufferedLeftInputCount, "the end edge was not processed");
                Assert.AreEqual(0, ClipIdentityHelpers.MissedEnds(pipe));
                left.OnCompleted();
                right.OnCompleted();
            }
        }

        private static IStreamable<Empty, JoinPayload> Joined()
            => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).SetProperty().PayloadEqualityComparer(ClipIdentityHelpers.Fields)
                .Join(JoinClassPayloadHelpers.Seven(), (l, r) => l);

        private static IStreamable<Empty, JoinPayload> LeftWithFields()
            => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).SetProperty().PayloadEqualityComparer(ClipIdentityHelpers.Fields);

        private static IStreamable<Empty, JoinPayload> BuildsPayloads()
            => LeftWithFields().Join(JoinClassPayloadTestsBase.RowOnlySeven(), (l, r) => new JoinPayload { Name = l.Name, Value = l.Value + r.Value });

        private void SameTime(bool endEdgeFirst)
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var left = new Subject<StreamEvent<JoinPayload>>();
            var right = new Subject<StreamEvent<int>>();
            var query = left.ToStreamable().ColumnToRow().ClipEventDuration(right.ToStreamable());
            var given = new List<StreamEvent<JoinPayload>>();
            Exception thrown = null;
            using (query.ToStreamEventObservable().Where(e => e.IsData).Subscribe(given.Add, e => thrown = e))
            {
                try
                {
                    left.OnNext(StreamEvent.CreateStart(1, a));
                    if (endEdgeFirst) left.OnNext(StreamEvent.CreateEnd(7, 1, a));
                    left.OnNext(StreamEvent.CreatePunctuation<JoinPayload>(7));
                    right.OnNext(StreamEvent.CreatePoint(7, 0));
                    right.OnNext(StreamEvent.CreatePunctuation<int>(7));
                    if (!endEdgeFirst) left.OnNext(StreamEvent.CreateEnd(7, 1, a));
                    left.OnCompleted();
                    right.OnCompleted();
                }
                catch (Exception e)
                {
                    thrown ??= e;
                }
            }

            Assert.IsNull(thrown, "the query threw " + thrown?.GetType().Name + ": " + thrown?.Message);
            Assert.AreEqual("1+:a1, end 1-7:a1", string.Join(", ", given.OrderBy(e => e.IsEnd ? e.EndTime : e.StartTime).Select(e => JoinClassPayloadHelpers.Row(e, JoinClassPayloadHelpers.PlainText))));
        }

        // Row mode gives these rows. The columnar modes throw the exception for lost payload identity while the query
        // runs, after rows that row mode gives too.
        private void Throws(string rowModeRows, Func<IStreamable<Empty, JoinPayload>> build, ClipIdentityStrictRefusal refusal = ClipIdentityStrictRefusal.None)
        {
            if (Refused(build, refusal)) return;
            if (!this.columnar)
            {
                Assert.AreEqual(rowModeRows, JoinClassPayloadHelpers.Rows(build()));
                return;
            }

            JoinPartitionedHelpers.Throws(rowModeRows, "ClipEventDuration", build(), JoinClassPayloadHelpers.PlainText);
        }

        // Every mode gives these rows.
        private void Gives<T>(string expected, Func<IStreamable<Empty, T>> build, Func<T, string> text, ClipIdentityStrictRefusal refusal = ClipIdentityStrictRefusal.None)
        {
            if (Refused(build, refusal)) return;
            Assert.AreEqual(expected, JoinClassPayloadHelpers.Rows(build(), text));
        }

        // Strict columnar mode refuses the query's Join when it is built, as before.
        private bool Refused<T>(Func<IStreamable<Empty, T>> build, ClipIdentityStrictRefusal refusal)
        {
            if (!this.strict || refusal == ClipIdentityStrictRefusal.None) return false;
            if (refusal == ClipIdentityStrictRefusal.CodeGeneration)
            {
                var failed = Assert.ThrowsException<InvalidOperationException>(() => build());
                StringAssert.StartsWith(failed.Message, "Code Generation failed when it wasn't supposed to! Operator: EquiJoin.");
            }
            else
            {
                var refused = Assert.ThrowsException<StreamProcessingException>(() => build());
                StringAssert.Contains(refused.Message, "does not implement the interface IEqualityComparerExpression");
            }

            return true;
        }
    }

    [TestClass]
    public class ClipIdentityTestsRow : ClipIdentityTestsBase
    {
        public ClipIdentityTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ClipIdentityTestsColumnar : ClipIdentityTestsBase
    {
        public ClipIdentityTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ClipIdentityTestsColumnarStrict : ClipIdentityTestsBase
    {
        public ClipIdentityTestsColumnarStrict() : base(true, true) { }
    }

    // The same on partitioned streams, which PartitionedClipJoinPipe clips. Partition() gives rows: in columnar mode it
    // converts its input's batches, with a new object for each payload. Strict columnar mode runs these queries too.
    public abstract class ClipIdentityPartitionedTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        // Trill hashes a long key to its low 32 bits, so 0 and this key have the same hash code.
        private const long SameHashKey = 0x100000000L;

        private readonly bool columnar;

        internal ClipIdentityPartitionedTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.columnar = columnar;

        [TestMethod, TestCategory("Gated")]
        public void ClipOnEdges() => Throws(ClipIdentityHelpers.ClippedEdges, Partitioned(ClipIdentityHelpers.EdgeEvents()).ClipEventDuration(PointAt(8)));

        // A Join with a field comparer passes on its left payloads.
        [TestMethod, TestCategory("Gated")]
        public void ClipAfterAJoin()
            => Throws(
                ClipIdentityHelpers.ClippedEdges,
                Partitioned(ClipIdentityHelpers.EdgeEvents()).SetProperty().PayloadEqualityComparer(ClipIdentityHelpers.Fields)
                    .Join(Partitioned(StreamEvent.CreateInterval(0, 20, 7)), (l, r) => l).ClipEventDuration(PointAt(8)));

        // Malformed input: in row mode no end edge ends its start edge; the columnar modes throw.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnEdgesWithNewEndObjects() => Throws(ClipIdentityHelpers.ClippedNewEndObjects, Partitioned(ClipIdentityHelpers.NewEndObjects()).ClipEventDuration(PointAt(8)));

        [TestMethod, TestCategory("Gated")]
        public void ClipOnAStartEdgeAndANullEndEdge()
            => JoinPartitionedHelpers.Gives("1+:a1, end 1-8:a1", Partitioned(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 1, null)).ClipEventDuration(PointAt(8)), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnANullStartEdgeAndAnEndEdgeOfAnObject()
            => JoinPartitionedHelpers.Gives("1+:null, end 1-8:null", Partitioned(ClipIdentityHelpers.OpenStartAndEnd(null, 1, JoinClassPayloadHelpers.Plain("b", 2))).ClipEventDuration(PointAt(8)), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnOpenStartEdgeAndAnEndEdgeWithoutAStart()
            => JoinPartitionedHelpers.Gives("1+:a1, end 1-8:a1", Partitioned(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 4, JoinClassPayloadHelpers.Plain("b", 2))).ClipEventDuration(PointAt(8)), JoinClassPayloadHelpers.PlainText);

        // With key selectors, a group key in the partition: a1's is 0 and the end edge's is SameHashKey.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnOpenStartEdgeAndAnEndEdgeWithoutAStartOfAKeyWithTheSameHash()
            => JoinPartitionedHelpers.Gives(
                "1+:a1, end 1-8:a1",
                Partitioned(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 1, JoinClassPayloadHelpers.Plain("b", 2)))
                    .ClipEventDuration(PointAt(8), l => l.Value == 1 ? 0L : SameHashKey, r => 0L),
                JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnAConvertedAndAKeptEdge()
            => JoinPartitionedHelpers.Gives(
                "1+:a1, 1+:b2, end 1-7:b2, end 1-8:a1",
                Partitioned(ClipIdentityHelpers.LongEdge()).Union(ClipIdentityHelpers.Kept(ClipIdentityHelpers.ShortEdge()).Partition(p => 1)).ClipEventDuration(PointAt(8)),
                JoinClassPayloadHelpers.PlainText);

        // a1's end edge is at the right point's time, and Clip takes it first; the point then ends a1 at 7.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnEdgeEndedAtTheRightPointsTime()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            JoinPartitionedHelpers.Gives("1+:a1, end 1-7:a1", Partitioned(StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a)).ClipEventDuration(PointAt(7)), JoinClassPayloadHelpers.PlainText);
        }

        // Both inputs end at a1's end edge's time without moving time forward.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAnEdgeWhenBothInputsEndAtItsEndEdge()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            Throws("1+:a1, end 1-7:a1", JoinClassPayloadHelpers.IngressThatStops(StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a)).Partition(e => 1)
                .ClipEventDuration(JoinClassPayloadHelpers.IngressThatStops(StreamEvent.CreatePunctuation<int>(7)).Partition(e => 1)));
        }

        // A zero-length row at 5 before a1's start edge at 5: Clip does not record it, and nothing throws.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnAZeroLengthRowBeforeAStartEdgeAtItsTime()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            JoinPartitionedHelpers.Gives("5+:a1, end 5-8:a1", Partitioned(new StreamEvent<JoinPayload>(5, 5, a), StreamEvent.CreateStart(5, a)).ClipEventDuration(PointAt(8)), JoinClassPayloadHelpers.PlainText);
        }

        // An end edge with no stored start edge it may have ended: the partition's list stays empty.
        [TestMethod, TestCategory("Gated")]
        public void ClipRecordsNoMissWithoutAStartEdge()
        {
            var left = new Subject<StreamEvent<JoinPayload>>();
            var right = new Subject<StreamEvent<int>>();
            var capture = new ClipIdentityCapture<PartitionKey<int>, JoinPayload>(left.ToStreamable().Partition(e => 1));
            using (capture.ClipEventDuration(right.ToStreamable().Partition(e => 1)).ToStreamEventObservable().Subscribe(e => { }))
            {
                left.OnNext(StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("b", 2)));
                left.OnNext(StreamEvent.CreatePunctuation<JoinPayload>(7));
                right.OnNext(StreamEvent.CreatePunctuation<int>(7));
                var pipe = capture.Pipe();
                Assert.AreEqual(0, ((BinaryPipe<PartitionKey<int>, JoinPayload, int, JoinPayload>)pipe).CurrentlyBufferedLeftInputCount, "the end edge was not processed");
                Assert.AreEqual(0, ClipIdentityHelpers.MissedEnds(pipe));
                left.OnCompleted();
                right.OnCompleted();
            }
        }

        private static IStreamable<PartitionKey<int>, T> Partitioned<T>(params StreamEvent<T>[] events) => events.ToObservable().ToStreamable().Partition(e => 1);

        private static IStreamable<PartitionKey<int>, int> PointAt(long time) => Partitioned(StreamEvent.CreatePoint(time, 0));

        private void Throws(string rowModeRows, IStreamable<PartitionKey<int>, JoinPayload> query)
        {
            if (this.columnar) JoinPartitionedHelpers.Throws(rowModeRows, "ClipEventDuration", query, JoinClassPayloadHelpers.PlainText);
            else JoinPartitionedHelpers.Gives(rowModeRows, query, JoinClassPayloadHelpers.PlainText);
        }
    }

    [TestClass]
    public class ClipIdentityPartitionedTestsRow : ClipIdentityPartitionedTestsBase
    {
        public ClipIdentityPartitionedTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ClipIdentityPartitionedTestsColumnar : ClipIdentityPartitionedTestsBase
    {
        public ClipIdentityPartitionedTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ClipIdentityPartitionedTestsColumnarStrict : ClipIdentityPartitionedTestsBase
    {
        public ClipIdentityPartitionedTestsColumnarStrict() : base(true, true) { }
    }
}
