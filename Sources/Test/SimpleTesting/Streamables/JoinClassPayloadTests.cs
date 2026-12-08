// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // A class payload with no Equals of its own, so its default comparer compares its members. Columnar code cannot use
    // that comparer, so Join and WhereNotExists fall back to row mode, on rows converted from the columnar batches.
    public class JoinPayload
    {
        public string Name;
        public int Value;
    }

    // Each of these four compares its members too: none overrides Equals(object) or implements IEquatable<T>.
    public sealed class JoinDerivedPayload : JoinPayload
    {
    }

    public sealed class JoinHidingEqualsPayload
    {
        public string Name;
        public int Value;

        public new bool Equals(object obj) => obj is JoinHidingEqualsPayload other && this.Name == other.Name && this.Value == other.Value;
    }

    public sealed class JoinHashOnlyPayload
    {
        public string Name;
        public int Value;

        public override int GetHashCode() => this.Value;
    }

    public sealed class JoinTypedEqualsPayload
    {
        public string Name;
        public int Value;

        public bool Equals(JoinTypedEqualsPayload other) => other != null && this.Name == other.Name && this.Value == other.Value;
    }

    // A class payload with its own Equals, which compares the fields.
    public class JoinValuedPayload
    {
        public string Name;
        public int Value;

        public override bool Equals(object obj) => obj is JoinValuedPayload other && this.Name == other.Name && this.Value == other.Value;

        public override int GetHashCode() => this.Value;
    }

    // Inherits the override, so it compares the fields too.
    public sealed class JoinValuedDerivedPayload : JoinValuedPayload
    {
    }

    // A record compares its fields through IEquatable<T>.
    public sealed record JoinRecordPayload
    {
        public string Name;
        public int Value;
    }

    // A class payload whose equality compares the fields through IEquatable<T> only: it does not override
    // Equals(object), so that only Trill's use of IEquatable<T> makes its edges match.
#pragma warning disable CA1067 // Override Object.Equals(object) when implementing IEquatable<T>
    public sealed class JoinEquatablePayload : IEquatable<JoinEquatablePayload>
#pragma warning restore CA1067
    {
        public string Name;
        public int Value;

        public bool Equals(JoinEquatablePayload other) => other != null && this.Name == other.Name && this.Value == other.Value;

        public override int GetHashCode() => this.Value;
    }

    // A class payload with its own Equals(object), which compares the fields, and a generic method named Equals that
    // takes an object too.
    public sealed class JoinValuedAndGenericEqualsPayload
    {
        public string Name;
        public int Value;

        public override bool Equals(object obj) => obj is JoinValuedAndGenericEqualsPayload other && this.Name == other.Name && this.Value == other.Value;

        public bool Equals<T>(object obj) => obj is T;

        public override int GetHashCode() => this.Value;
    }

    // A class payload with no Equals(object) of its own and a generic method named Equals that takes an object.
    public sealed class JoinGenericEqualsPayload
    {
        public string Name;
        public int Value;

        public bool Equals<T>(object obj) => obj is T;
    }

    // A payload that cannot be held in columns, used by one test only, so that the memory pools show its batches alone.
    public sealed class JoinQueuedPayload
    {
        public int Value { get; init; }
    }

    // A struct payload: its default comparer reads the fields, so columnar code can use it.
    public struct JoinStructPayload
    {
        public string Name;
        public int Value;
    }

    // A class with no public field or auto-property: a columnar batch holds the object itself, and so do converted rows.
    public sealed class JoinFieldlessPayload
    {
    }

    // A payload that cannot be held in columns: its property has an init-only setter.
    public sealed class JoinRowOnlyPayload
    {
        public int Value { get; init; }
    }

    // A payload that cannot be held in columns and holds a JoinPayload: a Select of Held gives rows that carry the
    // objects given, in every mode.
    public sealed class JoinRowOnlyHolder
    {
        public JoinPayload Held { get; init; }
    }

    internal static class JoinClassPayloadHelpers
    {
        // The rows of a Join with an interval [0,20) of 7 whose selector returns 7, on a left a1 over [1,7) and b2
        // over [4,9) given as start and end edges.
        internal const string JoinedEdges = "1+:7, 4+:7, end 1-7:7, end 4-9:7";

        // The rows of a WhereNotExists with a point at 5, on the same left input.
        internal const string UnmatchedEdges = "1+:a1, 4+:b2, end 1-5:a1, end 4-5:b2, 6+:a1, 6+:b2, end 6-7:a1, end 6-9:b2";

        // a1 over [1,7) and b2 over [4,9) as start and end edges; each end edge carries its start edge's object. With
        // onePerBatch, a punctuation follows each event, so that each start edge and its end edge are in different batches.
        internal static IStreamable<Empty, T> Edges<T>(Func<string, int, T> make, bool onePerBatch = false)
        {
            var a = make("a", 1);
            var b = make("b", 2);
            return Ingress(onePerBatch, StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(4, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, b));
        }

        internal static IStreamable<Empty, T> Ingress<T>(bool onePerBatch, params StreamEvent<T>[] events)
            => (onePerBatch ? events.SelectMany(e => new[] { e, StreamEvent.CreatePunctuation<T>(e.IsEnd ? e.EndTime : e.StartTime) }) : events)
                .ToObservable().ToStreamable();

        // a1 over [1,7) as a start edge and an end edge that carries its object.
        internal static IStreamable<Empty, JoinPayload> OneEdge(bool onePerBatch = false)
        {
            var a = Plain("a", 1);
            return Ingress(onePerBatch, StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a));
        }

        // An input that ends without moving time forward, so the query never leaves the time of its last row.
        internal static IStreamable<Empty, T> IngressThatStops<T>(params StreamEvent<T>[] events)
            => events.ToObservable().ToStreamable(null, FlushPolicy.FlushOnPunctuation, null, OnCompletedPolicy.Flush);

        internal static IStreamable<Empty, int> Seven() => new[] { StreamEvent.CreateInterval(0, 20, 7) }.ToObservable().ToStreamable();

        internal static IStreamable<Empty, int> PointAtFive() => new[] { StreamEvent.CreatePoint(5, 0) }.ToObservable().ToStreamable();

        internal static JoinPayload Plain(string name, int value) => new JoinPayload { Name = name, Value = value };

        // The data rows, sorted by sync time and then ordinally: "S+" a start edge, "end S-E" an end edge, "S-E" an
        // interval, each followed by ":" and the payload's text.
        internal static string Rows<T>(IStreamable<Empty, T> query, Func<T, string> text)
            => string.Join(", ", query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData)
                .OrderBy(e => e.IsEnd ? e.EndTime : e.StartTime).ThenBy(e => Row(e, text), StringComparer.Ordinal).Select(e => Row(e, text)));

        internal static string Rows(IStreamable<Empty, int> query) => Rows(query, IntText);

        internal static string Rows(IStreamable<Empty, JoinPayload> query) => Rows(query, PlainText);

        internal static string IntText(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

        internal static string PlainText(JoinPayload p) => p == null ? "null" : p.Name + p.Value;

        internal static string Row<T>(StreamEvent<T> e, Func<T, string> text)
            => (e.IsStart ? e.StartTime + "+" : e.IsEnd ? "end " + e.StartTime + "-" + e.EndTime : e.StartTime + "-" + e.EndTime) + ":" + text(e.Payload);
    }

    // Join and WhereNotExists on class payloads, in each mode. Row mode is the oracle: every case here gives row
    // mode's rows, except that strict columnar mode refuses, when the query is built, a payload whose comparer columnar
    // code cannot use, as before. In none of these do the rows depend on matching an end edge to its start edge by a
    // comparer that compares references on converted rows.
    public abstract class JoinClassPayloadTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // Trill hashes a long key to its low 32 bits, so 0 and this key have the same hash code.
        private const long SameHashKey = 0x100000000L;

        private readonly bool strict;

        internal JoinClassPayloadTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.strict = strict;

        // Intervals and points have no end edges, so a comparer that compares references gives row mode's rows.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnIntervals()
            => Expect("1-7:7, 4-9:7", () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateInterval(1, 7, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateInterval(4, 9, JoinClassPayloadHelpers.Plain("b", 2)))
                .Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnIntervals()
            => Expect("1+:a1, 4+:b2, end 1-5:a1, end 4-5:b2, 6-7:a1, 6-9:b2", () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateInterval(1, 7, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateInterval(4, 9, JoinClassPayloadHelpers.Plain("b", 2)))
                .WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnIntervalsOnePerBatch()
            => Expect("1-7:7, 4-9:7", () => JoinClassPayloadHelpers.Ingress(true, StreamEvent.CreateInterval(1, 7, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateInterval(4, 9, JoinClassPayloadHelpers.Plain("b", 2)))
                .Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnIntervalsOnePerBatch()
            => Expect("1+:a1, 4+:b2, end 1-5:a1, end 4-5:b2, 6-7:a1, 6-9:b2", () => JoinClassPayloadHelpers.Ingress(true, StreamEvent.CreateInterval(1, 7, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateInterval(4, 9, JoinClassPayloadHelpers.Plain("b", 2)))
                .WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPoints()
            => Expect("1-2:7, 4-5:7, 7-8:7, 9-10:7", () => Points(false).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnPoints()
            => Expect("1-2:a1, 4-5:b2, 7-8:a1, 9-10:b2", () => Points(false).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPointsOnePerBatch()
            => Expect("1-2:7, 4-5:7, 7-8:7, 9-10:7", () => Points(true).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnPointsOnePerBatch()
            => Expect("1-2:a1, 4-5:b2, 7-8:a1, 9-10:b2", () => Points(true).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // Points made constant-duration: the stream's properties say it has no end edges.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnConstantDurationEvents()
            => Expect("1-4:7, 4-7:7", () => ConstantDuration().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnConstantDurationEvents()
            => Expect("1-4:a1, 4+:b2, end 4-5:b2, 6-7:b2", () => ConstantDuration().WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // Controls: start and end edges of payloads whose comparers compare values, which converted rows keep.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassWithEquals()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinValuedPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfAClassWithEquals()
            => Expect(JoinClassPayloadHelpers.UnmatchedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinValuedPayload { Name = n, Value = v }).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()),
                q => JoinClassPayloadHelpers.Rows(q, p => p.Name + p.Value), refusedWhenStrict: true);

        // The class also has a generic Equals<T>(object): the search for its Equals(object) override must not take the
        // two for one method.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassWithEqualsAndAGenericEquals()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinValuedAndGenericEqualsPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAnEquatableClass()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinEquatablePayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfAnEquatableClass()
            => Expect(JoinClassPayloadHelpers.UnmatchedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinEquatablePayload { Name = n, Value = v }).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()),
                q => JoinClassPayloadHelpers.Rows(q, p => p.Name + p.Value), refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAStruct()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinStructPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: false);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfAStruct()
            => Expect(JoinClassPayloadHelpers.UnmatchedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinStructPayload { Name = n, Value = v }).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()),
                q => JoinClassPayloadHelpers.Rows(q, p => p.Name + p.Value), refusedWhenStrict: false);

        // Control: a comparer that reads only fields, on edges converted to rows because only the left input is
        // columnar (the right payload cannot be held in columns). Converted rows keep the fields.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnConvertedEdgesWithAFieldComparer()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain)
                .SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<JoinPayload>((x, y) => x.Name == y.Name && x.Value == y.Value, x => x.Value))
                .Join(RowOnlySeven(), (l, r) => r.Value), JoinClassPayloadHelpers.Rows, refusedWhenStrict: false);

        // An end edge with no start edge finds nothing to match whatever the comparer. Only a comparer that compares
        // references on converted rows makes that an error; these comparers compare values, so nothing throws.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEndEdgeWithoutAStartOfAClassWithEquals()
            => Expect("1+:7, end 1-7:7, end 4-9:7", () => WithoutAStart((n, v) => new JoinValuedPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEndEdgeWithoutAStartWithAFieldComparer()
            => Expect("1+:7, end 1-7:7, end 4-9:7", () => WithoutAStart(JoinClassPayloadHelpers.Plain)
                .SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<JoinPayload>((x, y) => x.Name == y.Name && x.Value == y.Value, x => x.Value))
                .Join(RowOnlySeven(), (l, r) => r.Value), JoinClassPayloadHelpers.Rows, refusedWhenStrict: false);

        // In the next seven, the rows do not depend on whether an end edge ended a start edge, so they were row mode's
        // rows even when this class compared references. Here no right row has the left edges' join key.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesAndAnIntervalWithAnotherKey()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).Join(JoinClassPayloadHelpers.Seven(), l => 0, r => 1, (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnIntervalAndEdgesWithAnotherKey()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Seven().Join(JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain), l => 1, r => 0, (l, r) => l),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // The right start edge hides the left edges for good.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesUnderAStartEdgeThatStaysOpen()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).WhereNotExists(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(0, 0))),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // a1 starts at 1 and stays open; the end edge from 4 to 9 has no start edge, and a1's start time is not 4.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnOpenStartEdgeAndAnEndEdgeWithoutAStart()
            => Expect("1+:7, end 4-9:7, end 1-20:7", () => OpenStartAndEndWithoutStart(4).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnOpenStartEdgeAndAnEndEdgeWithoutAStart()
            => Expect("12+:a1", () => OpenStartAndEndWithoutStart(4).WhereNotExists(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateInterval(0, 12, 0))),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // As above with the end edge from 1 to 9, but a1's join key is 0 and the end edge's is SameHashKey, so its start
        // time is a1's but its key is not.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnOpenStartEdgeAndAnEndEdgeWithoutAStartOfAKeyWithTheSameHash()
            => Expect("1+:7, end 1-20:7", () => OpenStartAndEndWithoutStart(1).Join(JoinClassPayloadHelpers.Seven(), l => l.Value == 1 ? 0L : SameHashKey, r => 0L, (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnOpenStartEdgeAndAnEndEdgeWithoutAStartOfAKeyWithTheSameHash()
            => Expect("1+:a1", () => OpenStartAndEndWithoutStart(1).WhereNotExists(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreatePoint(20, 0)), l => l.Value == 1 ? 0L : SameHashKey, r => 5L),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // A null payload stays null on converted rows, so its end edge matches its start edge.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfANullPayload()
            => Expect("1+:7, end 1-7:7", () => NullEdges().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfANullPayload()
            => Expect("1+:null, end 1-5:null, 6+:null, end 6-7:null", () => NullEdges().WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // Classes that compare their fields, through an inherited override or as a record.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfASubclassOfAClassWithEquals()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinValuedDerivedPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfARecord()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinRecordPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // a1 starts at 1; an end edge from 1 to 7 carries b2, which these comparers tell apart from a1, so it matches no
        // start edge and a1 stays open. Its start time and key are a1's, but these comparers compare values, so nothing
        // throws.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEndEdgeOfAnotherValueOfAClassWithEquals()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => EndOfAnotherValue((n, v) => new JoinValuedPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEndEdgeOfAnotherValueOfASubclassOfAClassWithEquals()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => EndOfAnotherValue((n, v) => new JoinValuedDerivedPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEndEdgeOfAnotherValueWithAFieldComparer()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => EndOfAnotherValue(JoinClassPayloadHelpers.Plain)
                .SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<JoinPayload>((x, y) => x.Name == y.Name && x.Value == y.Value, x => x.Value))
                .Join(RowOnlySeven(), (l, r) => r.Value), JoinClassPayloadHelpers.Rows, refusedWhenStrict: false);

        // A right start edge at a1's end time hides a1, and the output ends a1 at that time.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeEndedAsARightEdgeStarts()
            => Expect("1+:a1, end 1-7:a1", () => JoinClassPayloadHelpers.OneEdge().WhereNotExists(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(7, 0))),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeEndedAsARightEdgeStartsOnePerBatch()
            => Expect("1+:a1, end 1-7:a1", () => JoinClassPayloadHelpers.OneEdge(onePerBatch: true).WhereNotExists(JoinClassPayloadHelpers.Ingress(true, StreamEvent.CreateStart(7, 0))),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // Only the left input is columnar, so strict columnar mode runs this query too.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeEndedAsARightEdgeStartsWhenOnlyTheLeftInputIsColumnar()
            => Expect("1+:a1, end 1-7:a1", () => JoinClassPayloadHelpers.OneEdge()
                .WhereNotExists(new[] { StreamEvent.CreateStart(7, new JoinRowOnlyPayload { Value = 0 }) }.ToObservable().ToStreamable()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: false);

        // Two start edges with one start time and key, both ended as the right start edge hides them.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnTwoEdgesEndedAsARightEdgeStarts()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            Expect("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(1, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(7, 1, b))
                .WhereNotExists(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(7, 0))), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);
        }

        // The other input's interval ends at the end edge's time. A Join ends intervals when it reaches a time, before
        // it reads that time's rows, so the interval's end ends the join with a1's start edge before a1's end edge is
        // read, and nothing joins the end edge afterwards.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEdgeEndedAsTheRightIntervalEnds()
            => Expect("1+:7, end 1-7:7", () => JoinClassPayloadHelpers.OneEdge().Join(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateInterval(0, 7, 7)), (l, r) => r),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEdgeOnTheRightEndedAsTheLeftIntervalEnds()
            => Expect("1+:7, end 1-7:7", () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateInterval(0, 7, 7)).Join(JoinClassPayloadHelpers.OneEdge(), (l, r) => l),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // Null stays null on converted rows, so an end edge that is not null did not end a null start edge, and a null
        // end edge did not end a start edge that is not null. These end edges have no start edge in row mode either,
        // and nothing throws.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnANullStartEdgeAndAnEndEdgeOfAnObject()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => NullStartAndEndOfAnObject().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAStartEdgeAndANullEndEdge()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => StartAndNullEnd().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnANullStartEdgeAndAnEndEdgeOfAnObjectOnTheRight()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => JoinClassPayloadHelpers.Seven().Join(NullStartAndEndOfAnObject(), (l, r) => l), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAStartEdgeAndANullEndEdgeOnTheRight()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => JoinClassPayloadHelpers.Seven().Join(StartAndNullEnd(), (l, r) => l), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnANullStartEdgeAndAnEndEdgeOfAnObject()
            => Expect("1+:null, end 1-5:null, 6+:null", () => NullStartAndEndOfAnObject().WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAStartEdgeAndANullEndEdge()
            => Expect("1+:a1, end 1-5:a1, 6+:a1", () => StartAndNullEnd().WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.Rows, refusedWhenStrict: true);

        // Converted rows keep the objects of a class with no columns of its own, so an end edge finds its start edge,
        // and one that carries another object has no start edge, as in row mode: nothing throws. Only the left input
        // is columnar, so that the operator reads converted rows.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEdgeOfAClassWithoutFields()
        {
            var a = new JoinFieldlessPayload();
            Expect("1+:7, end 1-7:7", () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a)).Join(RowOnlySeven(), (l, r) => r.Value),
                JoinClassPayloadHelpers.Rows, refusedWhenStrict: false);
        }

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEndEdgeOfAnotherObjectOfAClassWithoutFields()
            => Expect("1+:7, end 1-7:7, end 1-20:7", () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, new JoinFieldlessPayload()), StreamEvent.CreateEnd(7, 1, new JoinFieldlessPayload()))
                .Join(RowOnlySeven(), (l, r) => r.Value), JoinClassPayloadHelpers.Rows, refusedWhenStrict: false);

        // A null start edge at 1 that stays open, then an end edge from 1 to 7 that carries b2.
        private static IStreamable<Empty, JoinPayload> NullStartAndEndOfAnObject()
            => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart<JoinPayload>(1, null), StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("b", 2)));

        // a1 starts at 1 and stays open, then a null end edge from 1 to 7.
        private static IStreamable<Empty, JoinPayload> StartAndNullEnd()
            => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd<JoinPayload>(7, 1, null));

        // a1 starts at 1 and stays open; then an end edge for b2 from the given time to 9, with no start edge.
        private static IStreamable<Empty, JoinPayload> OpenStartAndEndWithoutStart(long endEdgeStart)
            => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd(9, endEdgeStart, JoinClassPayloadHelpers.Plain("b", 2)));

        private static IStreamable<Empty, JoinPayload> NullEdges()
            => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart<JoinPayload>(1, null), StreamEvent.CreateEnd<JoinPayload>(7, 1, null));

        private static IStreamable<Empty, T> EndOfAnotherValue<T>(Func<string, int, T> make)
            => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, make("a", 1)), StreamEvent.CreateEnd(7, 1, make("b", 2)));

        internal static IStreamable<Empty, JoinRowOnlyPayload> RowOnlySeven()
            => new[] { StreamEvent.CreateInterval(0, 20, new JoinRowOnlyPayload { Value = 7 }) }.ToObservable().ToStreamable();

        // a1 over [1,7) as a start and an end edge, then an end edge for b2 from 4 to 9 with no start edge.
        private static IStreamable<Empty, T> WithoutAStart<T>(Func<string, int, T> make)
        {
            var a = make("a", 1);
            return JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, make("b", 2)));
        }

        // a1 at 1, b2 at 4, a1 at 7, b2 at 9, as points.
        private static IStreamable<Empty, JoinPayload> Points(bool onePerBatch)
            => JoinClassPayloadHelpers.Ingress(onePerBatch, StreamEvent.CreatePoint(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreatePoint(4, JoinClassPayloadHelpers.Plain("b", 2)),
                StreamEvent.CreatePoint(7, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreatePoint(9, JoinClassPayloadHelpers.Plain("b", 2)));

        // a1 at 1 and b2 at 4, given a duration of 3.
        private static IStreamable<Empty, JoinPayload> ConstantDuration()
        {
            var input = JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreatePoint(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreatePoint(4, JoinClassPayloadHelpers.Plain("b", 2))).AlterEventDuration(3);
            Assert.IsTrue(input.Properties.IsConstantDuration);
            return input;
        }

        // Strict columnar mode refuses a payload comparer that columnar code cannot use when the query is built; every
        // other case gives the expected rows.
        private void Expect<T>(string expected, Func<IStreamable<Empty, T>> build, Func<IStreamable<Empty, T>, string> rows, bool refusedWhenStrict)
        {
            if (this.strict && refusedWhenStrict)
            {
                var thrown = Assert.ThrowsException<StreamProcessingException>(() => build());
                StringAssert.Contains(thrown.Message, "does not implement the interface IEqualityComparerExpression");
                return;
            }

            Assert.AreEqual(expected, rows(build()));
        }
    }

    [TestClass]
    public class JoinClassPayloadTestsRow : JoinClassPayloadTestsBase
    {
        public JoinClassPayloadTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class JoinClassPayloadTestsColumnar : JoinClassPayloadTestsBase
    {
        public JoinClassPayloadTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class JoinClassPayloadTestsColumnarStrict : JoinClassPayloadTestsBase
    {
        public JoinClassPayloadTestsColumnarStrict() : base(true, true) { }
    }

    // Start and end edges of class payloads with no Equals of their own. Rows converted from columnar batches carry a
    // new object for each edge. When such a class compared references, a converted end edge did not find its start
    // edge, and Join and WhereNotExists threw. It now compares its members, so a converted end edge finds its start
    // edge, and every mode gives row mode's rows; strict columnar mode refuses the comparer when the query is built, as
    // before. The check stays for a class that compares references (ClassByMembersSelfReferencePayloadTests).
    public abstract class JoinClassPayloadEdgeTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        private readonly bool columnar;
        private readonly bool strict;

        internal JoinClassPayloadEdgeTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        // Each end edge ends its start edge, so no left start edge is stored when the right interval ends.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdges()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnePerBatch()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain, onePerBatch: true).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText);

        // The edges on the right input of the Join; each end edge ends its start edge there too.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOnTheRight()
            => Expect("1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2", () => new[] { StreamEvent.CreateInterval(0, 20, 7) }.ToObservable().ToStreamable()
                .Join(JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain), (l, r) => r), JoinClassPayloadHelpers.PlainText);

        // After the end edges no start edge is stored, so a later row on the opposite input joins nothing, whether it
        // is a start edge, an interval or an end edge.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesThenARightStartEdge()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).Join(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(10, 7)), (l, r) => r),
                JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesThenARightInterval()
            => Expect(string.Empty, () => EdgesThenPunctuation().Join(JoinClassPayloadHelpers.Ingress(true, StreamEvent.CreateInterval(10, 12, 7)), (l, r) => r), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesDuringARightEdge()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain)
                .Join(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(0, 7), StreamEvent.CreateEnd(12, 0, 7)), (l, r) => r), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnALeftStartEdgeAfterEdgesOnTheRight()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(10, 7)).Join(JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain), (l, r) => r),
                JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnALeftIntervalAfterEdgesOnTheRight()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Ingress(true, StreamEvent.CreateInterval(10, 12, 7)).Join(EdgesThenPunctuation(), (l, r) => r), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnALeftEdgeAroundEdgesOnTheRight()
            => Expect("1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2", () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(0, 7), StreamEvent.CreateEnd(12, 0, 7))
                .Join(JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain), (l, r) => r), JoinClassPayloadHelpers.PlainText);

        // a1 and b2 are shown again at 6, after the right point, so each needs its end edge.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdges()
            => Expect(JoinClassPayloadHelpers.UnmatchedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()),
                JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOnePerBatch()
            => Expect(JoinClassPayloadHelpers.UnmatchedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain, onePerBatch: true).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()),
                JoinClassPayloadHelpers.PlainText);

        // a1 and b2 are hidden until the right interval ends at 12, after their end edges; then they would be shown.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesUnderARightIntervalThatEnds()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).WhereNotExists(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateInterval(0, 12, 0))),
                JoinClassPayloadHelpers.PlainText);

        // Only the left input is columnar: the operator converts it to rows without trying to generate code, also in
        // strict columnar mode, so strict mode runs the query too.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesWhenOnlyTheLeftInputIsColumnar()
            => ExpectRun(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).Join(JoinClassPayloadTestsBase.RowOnlySeven(), (l, r) => r.Value), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesWhenOnlyTheLeftInputIsColumnar()
            => ExpectRun(JoinClassPayloadHelpers.UnmatchedEdges, () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain)
                .WhereNotExists(new[] { StreamEvent.CreatePoint(5, new JoinRowOnlyPayload { Value = 0 }) }.ToObservable().ToStreamable()), JoinClassPayloadHelpers.PlainText);

        // Other classes with no Equals of their own, which compare their members.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfASubclass()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinDerivedPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassThatHidesEquals()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinHidingEqualsPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassWithOnlyGetHashCode()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinHashOnlyPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassWithOnlyATypedEquals()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinTypedEqualsPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassWithOnlyAGenericEquals()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadHelpers.Edges((n, v) => new JoinGenericEqualsPayload { Name = n, Value = v }).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText);

        // The other input's start edge is at a1's end edge's time. Every mode gives no rows: a1 ends as the other edge
        // starts.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnEdgeEndedAsARightEdgeStarts()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.OneEdge().Join(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(7, 7)), (l, r) => r), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnALeftEdgeStartingAsAnEdgeOnTheRightEnds()
            => Expect(string.Empty, () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(7, 7)).Join(JoinClassPayloadHelpers.OneEdge(), (l, r) => r), JoinClassPayloadHelpers.PlainText);

        // Only the right input is columnar: as with only the left, strict columnar mode runs the query too.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesWhenOnlyTheRightInputIsColumnar()
            => ExpectRun(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadTestsBase.RowOnlySeven().Join(JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain), (l, r) => l.Value), JoinClassPayloadHelpers.IntText);

        // A Join with key selectors, the form that runs on the scheduler's threads under StreamScheduler.OwnedThreads;
        // here with no scheduler. Only the left input is columnar.
        [TestMethod, TestCategory("Gated")]
        public void KeyedJoinOnEdgesWhenOnlyTheLeftInputIsColumnar()
            => ExpectRun(JoinClassPayloadHelpers.JoinedEdges, () => JoinClassPayloadSchedulerChild.KeyedJoinOnEdges(), JoinClassPayloadHelpers.IntText);

        // a1's end edge ends it at 7, before the right start edge at 9.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeThenARightStartEdge()
            => Expect("1+:a1, end 1-7:a1", () => JoinClassPayloadHelpers.OneEdge().WhereNotExists(JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(9, 0))), JoinClassPayloadHelpers.PlainText);

        // Both inputs end at a1's end edge's time without moving time forward, so the query never leaves that time.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeWhenBothInputsEndAtItsEndEdge()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            Expect("1+:a1, end 1-7:a1", () => JoinClassPayloadHelpers.IngressThatStops(StreamEvent.CreateStart(1, a), StreamEvent.CreateEnd(7, 1, a))
                .WhereNotExists(JoinClassPayloadHelpers.IngressThatStops(StreamEvent.CreatePunctuation<int>(7))), JoinClassPayloadHelpers.PlainText);
        }

        // As above, but the right input ends first and leaves a row at 9, which the query never reaches, in a batch
        // that stays queued. The batch must go back to its pool when both inputs have ended.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsReturnsAQueuedBatchWhenBothInputsEnd()
        {
            MemoryManager.Free(true);
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var left = new Subject<StreamEvent<JoinPayload>>();
            var rows = new List<string>();
            Exception thrown = null;
            var query = left.ToStreamable(null, FlushPolicy.FlushOnPunctuation, null, OnCompletedPolicy.Flush)
                .WhereNotExists(JoinClassPayloadHelpers.IngressThatStops(StreamEvent.CreatePoint(9, new JoinQueuedPayload { Value = 0 })));
            using (query.ToStreamEventObservable().Where(e => e.IsData).Subscribe(e => rows.Add(JoinClassPayloadHelpers.Row(e, JoinClassPayloadHelpers.PlainText)), e => thrown = e))
            {
                try
                {
                    left.OnNext(StreamEvent.CreateStart(1, a));
                    left.OnNext(StreamEvent.CreateEnd(7, 1, a));
                    left.OnCompleted();
                }
                catch (InvalidOperationException e)
                {
                    thrown = e;
                }
            }

            Assert.IsNull(thrown);
            Assert.AreEqual("1+:a1, end 1-7:a1", string.Join(", ", rows));

            var kept = MemoryManager.Leaked().Select(p => p.GetStatusReport()).Where(r => r.Contains(nameof(JoinQueuedPayload))).ToList();
            Assert.AreEqual(0, kept.Count, "pools that did not get the queued batch back: " + string.Join(" | ", kept));
        }

        // Two start edges with the same start time: a1 on rows converted from columns, b2 on rows that carry the
        // objects given. Each end edge finds its own start edge.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedAndAKeptEdgeEndedAsARightEdgeStarts() => MixedGives("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", false, 7);

        // The same with b2's end edge first.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAKeptAndAConvertedEdgeEndedAsARightEdgeStarts() => MixedGives("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", true, 7);

        // The right start edge at 0 hides both for good.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedAndAKeptEdgeUnderARightStartEdgeThatStaysOpen() => MixedGives(string.Empty, false, 0);

        // The right start edge comes later, at 9: each edge has its end edge at 7.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedAndAKeptEdgeThenARightStartEdge()
            => ExpectRun("1+:a1, 1+:b2, end 1-7:a1, end 1-7:b2", () => ConvertedEdge().Union(KeptEdge()).WhereNotExists(RightStartAt(9)), JoinClassPayloadHelpers.PlainText);

        // The same without b2: the Union still passes on that a1's rows were converted.
        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAConvertedEdgeAndNoKeptEdgeThenARightStartEdge()
            => ExpectRun("1+:a1, end 1-7:a1", () => ConvertedEdge().Union(KeptEdge(false)).WhereNotExists(RightStartAt(9)), JoinClassPayloadHelpers.PlainText);

        // Each end edge carries a new object equal to its start edge's, so it ends its start edge in every mode.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesWithNewEndObjects()
            => Expect(JoinClassPayloadHelpers.JoinedEdges, () => NewEndObjects(true).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnAnEdgeWithANewEndObject()
            => Expect("1+:a1, end 1-5:a1, 6+:a1, end 6-7:a1", () => NewEndObjects(false).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.PlainText);

        // a1 from 1 to 7 and, if asked, b2 from 4 to 9, where each end edge carries a new object with its start edge's
        // fields.
        private static IStreamable<Empty, JoinPayload> NewEndObjects(bool withB)
        {
            var a = new[] { StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("a", 1)) };
            var b = new[] { StreamEvent.CreateStart(4, JoinClassPayloadHelpers.Plain("b", 2)), StreamEvent.CreateEnd(9, 4, JoinClassPayloadHelpers.Plain("b", 2)) };
            return JoinClassPayloadHelpers.Ingress(false, withB ? new[] { a[0], b[0], a[1], b[1] } : a);
        }

        // The edges, then a punctuation at 11, so that the opposite input's row at 10 is joined (and flushed) before
        // the query reaches 12.
        private static IStreamable<Empty, JoinPayload> EdgesThenPunctuation()
        {
            var a = JoinClassPayloadHelpers.Plain("a", 1);
            var b = JoinClassPayloadHelpers.Plain("b", 2);
            return JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(4, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, b),
                StreamEvent.CreatePunctuation<JoinPayload>(11));
        }

        // a1 over [1,7) as a start and an end edge. In columnar mode the rows are converted from columns here, as an
        // operator converts a columnar input when its other input is not columnar.
        private static IStreamable<Empty, JoinPayload> ConvertedEdge() => JoinClassPayloadHelpers.OneEdge().ColumnToRow();

        // b2 over [1,7) as a start and an end edge (or no rows), selected from a payload that cannot be held in
        // columns: each edge carries the object given.
        private static IStreamable<Empty, JoinPayload> KeptEdge(bool given = true)
        {
            var b = new JoinRowOnlyHolder { Held = JoinClassPayloadHelpers.Plain("b", 2) };
            var events = given ? new[] { StreamEvent.CreateStart(1, b), StreamEvent.CreateEnd(7, 1, b) } : new StreamEvent<JoinRowOnlyHolder>[0];
            return events.ToObservable().ToStreamable().Select(h => h.Held);
        }

        private static IStreamable<Empty, int> RightStartAt(long time) => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(time, 0));

        // A WhereNotExists whose left input is the Union of a converted edge and a kept edge gives these rows. In the
        // columnar modes the two branches are checked too. Converted: its source is columnar and the stream after
        // ColumnToRow is rows (an explicit conversion makes no row-mode report). Kept: the stream it hands on reported
        // that it runs in rows because its payload type cannot be held in columns.
        private void MixedGives(string expected, bool keptFirst, long rightStart)
        {
            var reports = new ConcurrentQueue<RowModeReport>();
            Config.RowModeReporter = reports.Enqueue;
            try
            {
                var source = JoinClassPayloadHelpers.OneEdge();
                var converted = source.ColumnToRow();
                var kept = KeptEdge();
                var left = keptFirst ? kept.Union(converted) : converted.Union(kept);
                Assert.AreEqual(expected, JoinClassPayloadHelpers.Rows(left.WhereNotExists(RightStartAt(rightStart))));
                if (!this.columnar) return;
                Assert.IsTrue(source.Properties.IsColumnar && !converted.Properties.IsColumnar, "the converted branch was not converted from columns to rows");
                Assert.IsTrue(
                    reports.Any(r => ReferenceEquals(r.Operator, kept) && r.Reason == RowModeReason.TypeNotColumnar && r.NonColumnarType == typeof(JoinRowOnlyHolder)),
                    "the kept branch did not report that it runs in rows; the reports: " + string.Join("; ", reports));
            }
            finally
            {
                Config.RowModeReporter = null;
            }
        }

        // Strict columnar mode refuses the comparer when the query is built, as before; the other modes give row mode's
        // rows.
        private void Expect<T>(string expected, Func<IStreamable<Empty, T>> build, Func<T, string> text)
        {
            if (this.strict)
            {
                var refused = Assert.ThrowsException<StreamProcessingException>(() => build());
                StringAssert.Contains(refused.Message, "does not implement the interface IEqualityComparerExpression");
                return;
            }

            ExpectRun(expected, build, text);
        }

        // Every mode gives row mode's rows.
        private void ExpectRun<T>(string expected, Func<IStreamable<Empty, T>> build, Func<T, string> text) => Assert.AreEqual(expected, JoinClassPayloadHelpers.Rows(build(), text));
    }

    [TestClass]
    public class JoinClassPayloadEdgeTestsRow : JoinClassPayloadEdgeTestsBase
    {
        public JoinClassPayloadEdgeTestsRow() : base(false, false) { }

        // An end edge that carries a new object, equal in its fields to its start edge's, ends that start edge in row
        // mode too, as an end edge of JoinValuedPayload does.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesWithNewEndObjectsEndsTheirStartEdges()
        {
            var input = new[]
            {
                StreamEvent.CreateStart(1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateStart(4, JoinClassPayloadHelpers.Plain("b", 2)),
                StreamEvent.CreateEnd(7, 1, JoinClassPayloadHelpers.Plain("a", 1)), StreamEvent.CreateEnd(9, 4, JoinClassPayloadHelpers.Plain("b", 2)),
            }.ToObservable().ToStreamable();

            Assert.AreEqual(JoinClassPayloadHelpers.JoinedEdges, JoinClassPayloadHelpers.Rows(input.Join(JoinClassPayloadHelpers.Seven(), (l, r) => r)));
        }
    }

    [TestClass]
    public class JoinClassPayloadEdgeTestsColumnar : JoinClassPayloadEdgeTestsBase
    {
        public JoinClassPayloadEdgeTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class JoinClassPayloadEdgeTestsColumnarStrict : JoinClassPayloadEdgeTestsBase
    {
        public JoinClassPayloadEdgeTestsColumnarStrict() : base(true, true) { }
    }

    // Under StreamScheduler.OwnedThreads(2), a Join with key selectors runs on the scheduler's threads. JoinPayload
    // compares its members, so the end edges find their start edges and every mode gives the rows, to OnCompleted and
    // to ToEnumerable. Each case runs ten times in SchedulerErrorChild's child process.
    public abstract class JoinClassPayloadSchedulerTestsBase
    {
        private readonly string mode;

        internal JoinClassPayloadSchedulerTestsBase(string mode) => this.mode = mode;

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void KeyedJoinOnEdgesReachesOnCompleted()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("OnCompleted, rows [" + JoinClassPayloadHelpers.JoinedEdges + "]"),
                SchedulerErrorChild.Start(this.mode, JoinClassPayloadSchedulerChild.KeyedJoin));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void KeyedJoinOnEdgesReachesToEnumerable()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("rows [" + JoinClassPayloadHelpers.JoinedEdges + "]"),
                SchedulerErrorChild.Start(this.mode, JoinClassPayloadSchedulerChild.KeyedJoinEnumerable));
    }

    [TestClass]
    public class JoinClassPayloadSchedulerTestsRow : JoinClassPayloadSchedulerTestsBase
    {
        public JoinClassPayloadSchedulerTestsRow() : base("Row") { }
    }

    [TestClass]
    public class JoinClassPayloadSchedulerTestsColumnar : JoinClassPayloadSchedulerTestsBase
    {
        public JoinClassPayloadSchedulerTestsColumnar() : base("Columnar") { }
    }

    [TestClass]
    public class JoinClassPayloadSchedulerTestsColumnarStrict : JoinClassPayloadSchedulerTestsBase
    {
        public JoinClassPayloadSchedulerTestsColumnarStrict() : base("ColumnarStrict") { }
    }

    // The cases that SchedulerErrorChild.Run runs for the tests above, after it has set the scheduler.
    internal static class JoinClassPayloadSchedulerChild
    {
        public const string Prefix = "JoinClassPayload";
        public const string KeyedJoin = Prefix + "KeyedJoin";
        public const string KeyedJoinEnumerable = Prefix + "KeyedJoinEnumerable";

        public static string Run(string name) => name switch
        {
            KeyedJoin => Observe(KeyedJoinOnEdges(), JoinClassPayloadHelpers.IntText),
            KeyedJoinEnumerable => Enumerate(KeyedJoinOnEdges(), JoinClassPayloadHelpers.IntText),
            _ => throw new ArgumentException(name),
        };

        // a1 over [1,7) and b2 over [4,9) as edges, joined on a constant key with an interval [0,20) of 7 whose payload
        // cannot be held in columns: only the left input is columnar, so strict columnar mode runs the query too.
        public static IStreamable<Empty, int> KeyedJoinOnEdges()
            => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).Join(JoinClassPayloadTestsBase.RowOnlySeven(), l => 0, r => 0, (l, r) => r.Value);

        // The first terminal call the observer gets, with the first sentence of an exception's message, and the data
        // rows it got, sorted as JoinClassPayloadHelpers.Rows sorts them.
        private static string Observe<T>(IStreamable<Empty, T> query, Func<T, string> text)
        {
            var rows = new List<StreamEvent<T>>();
            var done = new ManualResetEventSlim();
            string terminal = null;
            try
            {
                query.ToStreamEventObservable().Subscribe(
                    e =>
                    {
                        if (e.IsData) lock (rows) rows.Add(e);
                    },
                    e =>
                    {
                        lock (rows) terminal ??= "OnError " + e.GetType().Name + " (" + FirstSentence(e.Message) + ")";
                        done.Set();
                    },
                    () =>
                    {
                        lock (rows) terminal ??= "OnCompleted";
                        done.Set();
                    });
            }
            catch (Exception e)
            {
                return "Subscribe throws " + e.GetType().Name + " (" + FirstSentence(e.Message) + ")";
            }

            if (!done.Wait(TimeSpan.FromSeconds(60))) return "no OnError or OnCompleted within 60 s";
            lock (rows)
            {
                return terminal + ", rows [" + Sorted(rows, text) + "]";
            }
        }

        // ToEnumerable disposes the observer's subscription when the query fails. A failure is given with the data
        // rows that came before it.
        private static string Enumerate<T>(IStreamable<Empty, T> query, Func<T, string> text)
        {
            var rows = new List<StreamEvent<T>>();
            try
            {
                foreach (var e in query.ToStreamEventObservable().ToEnumerable())
                {
                    if (e.IsData) rows.Add(e);
                }

                return "rows [" + Sorted(rows, text) + "]";
            }
            catch (Exception e)
            {
                return "throws " + e.GetType().Name + " (" + FirstSentence(e.Message) + "), rows [" + Sorted(rows, text) + "]";
            }
        }

        private static string Sorted<T>(List<StreamEvent<T>> rows, Func<T, string> text)
            => string.Join(", ", rows.OrderBy(e => e.IsEnd ? e.EndTime : e.StartTime)
                .ThenBy(e => JoinClassPayloadHelpers.Row(e, text), StringComparer.Ordinal).Select(e => JoinClassPayloadHelpers.Row(e, text)));

        private static string FirstSentence(string message)
        {
            int end = message.IndexOf(". ", StringComparison.Ordinal);
            return end < 0 ? message : message.Substring(0, end + 1);
        }
    }
}
