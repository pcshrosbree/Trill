// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // A class with no Equals of its own whose field can hold the class itself: Trill does not compare it by its members,
    // so its default comparer compares references.
    public sealed class ValueFallbackSelfHolding
    {
        public string Name;
        public int Value;
        public ValueFallbackSelfHolding Next;
    }

    // Checks the refusal when the query is built, the fallback report, and the rows against row mode, for the operators
    // that match payloads across start and end edges.
    public abstract class ValueComparerFallbackTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        private const string EqualityRefusal = "does not have a valid equality operator for columnar mode";
        private const string CodegenFailure = "Code Generation failed";

        private static readonly IEqualityComparerExpression<JoinPayload> ByReference
            = new EqualityComparerExpression<JoinPayload>((x, y) => ReferenceEquals(x, y), x => RuntimeHelpers.GetHashCode(x));

        private readonly bool columnar;
        private readonly bool strict;

        internal ValueComparerFallbackTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        // A class Trill compares by its members.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorOnAClassComparedByItsMembers()
            => this.EachGivesRowModesRows(() => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain), JoinClassPayloadHelpers.PlainText);

        // A class with its own Equals, which compares its fields.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorOnAClassWithItsOwnEquals()
            => this.EachGivesRowModesRows(() => JoinClassPayloadHelpers.Edges(Valued), ValuedText);

        // The same with a columnar operator upstream, so that the operator reads payloads rebuilt from columns.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorAfterAColumnarWhereOnAClassComparedByItsMembers()
            => this.EachGivesRowModesRows(() => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).Where(p => p.Value > 0), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void EachOperatorAfterAColumnarWhereOnAClassWithItsOwnEquals()
            => this.EachGivesRowModesRows(() => JoinClassPayloadHelpers.Edges(Valued).Where(p => p.Value > 0), ValuedText);

        // Each end edge carries a new object with its start edge's fields: a comparer that compares values matches them.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorOnNewEndObjectsOfAClassComparedByItsMembers()
            => this.EachGivesRowModesRows(() => NewEndObjects(JoinClassPayloadHelpers.Plain), JoinClassPayloadHelpers.PlainText);

        [TestMethod, TestCategory("Gated")]
        public void EachOperatorOnNewEndObjectsOfAClassWithItsOwnEquals()
            => this.EachGivesRowModesRows(() => NewEndObjects(Valued), ValuedText);

        // A comparer that reads only fields: columnar code uses it, so no operator refuses it. Chop (#224) and a negative
        // ExtendLifetime (#138) fall back anyway, because their generated code does not compile, or throw for that in
        // strict mode; for them the test checks only that the refusal is not the comparer's.
        [TestMethod, TestCategory("Gated")]
        public void NoOperatorRefusesAFieldComparer()
        {
            Assert.AreEqual(this.columnar, Fielded().Properties.IsColumnar, "the input's mode");
            foreach (var op in Operators<JoinPayload>())
            {
                var codegenFails = op.Name == "Chop" || op.Name == "ExtendLifetime(-1)";
                if (this.strict && codegenFails)
                {
                    var thrown = Assert.ThrowsException<InvalidOperationException>(() => op.Apply(Fielded()), op.Name);
                    StringAssert.Contains(thrown.Message, CodegenFailure, op.Name);
                    Assert.IsFalse(thrown.Message.Contains(EqualityRefusal), op.Name);
                    continue;
                }

                var run = Run(() => op.Apply(Fielded()), JoinClassPayloadHelpers.PlainText);
                Assert.AreEqual(0, run.Reports.Count(r => op.Reports(r) && Refuses(r)), op.Name + ": " + string.Join("; ", run.Reports));
                if (!codegenFails)
                {
                    Assert.AreEqual(0, run.Reports.Count(op.Reports), op.Name + ": " + string.Join("; ", run.Reports));
                    Assert.AreEqual(this.columnar, run.Query.Properties.IsColumnar, op.Name + ": the result's mode");
                }

                Assert.AreEqual(op.Rows, run.Rows, op.Name);
            }
        }

        // The default comparer of a class that can hold itself compares references.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorOnAClassThatCanHoldItself()
            => this.EachThrowsUnlessRowMode(() => JoinClassPayloadHelpers.Edges(SelfHolding), SelfHoldingText);

        // A comparer set on the input whose expressions use the payload itself.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorWithAReferenceComparerSetOnTheInput()
            => this.EachThrowsUnlessRowMode(() => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).SetProperty().PayloadEqualityComparer(ByReference), JoinClassPayloadHelpers.PlainText);

        // The default comparer of a type that is its own IEqualityComparer<T> calls that comparer.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorOnATypeThatIsItsOwnEqualityComparer()
            => this.EachThrowsUnlessRowMode(() => JoinClassPayloadHelpers.Edges((n, v) => new PayloadComparerSelfReferenceEquality { Name = n, Value = v }), p => p.Name + p.Value);

        // A type that is its own IEqualityComparerExpression<T>.
        [TestMethod, TestCategory("Gated")]
        public void EachOperatorOnATypeThatIsItsOwnComparerExpression()
            => this.EachThrowsUnlessRowMode(() => JoinClassPayloadHelpers.Edges((n, v) => new PayloadComparerSelfReference { Name = n, Value = v }), p => p.Name + p.Value);

        // A positive ExtendLifetime matches no edges, so it refuses no comparer, one that compares references included. Its
        // generated code does not compile (#138): it falls back for that, or throws for that in strict mode.
        [TestMethod, TestCategory("Gated")]
        public void PositiveExtendLifetimeRefusesNoComparer()
        {
            this.PositiveExtendLifetime(() => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain), JoinClassPayloadHelpers.PlainText);
            this.PositiveExtendLifetime(() => JoinClassPayloadHelpers.Edges(SelfHolding), SelfHoldingText);
        }

        // A left input with only start edges needs no matching, so Clip falls back even for a comparer that compares
        // references, unless fallback is off.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnStartEdgesOfAClassThatCanHoldItself()
        {
            Func<IStreamable<Empty, ValueFallbackSelfHolding>> build = () => JoinClassPayloadHelpers.Ingress(
                    false,
                    StreamEvent.CreatePoint(1, SelfHolding("a", 1)),
                    StreamEvent.CreatePoint(4, SelfHolding("b", 2)))
                .AlterEventDuration(StreamEvent.InfinitySyncTime)
                .ClipEventDuration(ClipIdentityHelpers.PointAt(8));
            if (this.ThrowsWhenStrict(build, "ClipEventDuration")) return;

            var run = Run(build, SelfHoldingText);
            if (this.columnar) Assert.AreEqual(1, run.Reports.Count(r => IsReportOf(r, "ClipJoinStreamable") && Refuses(r)), string.Join("; ", run.Reports));
            Assert.AreEqual("1+:a1, 4+:b2, end 1-8:a1, end 4-8:b2", run.Rows);
        }

        // A coalescing egress reaches the end-edge-free conversion.
        [TestMethod, TestCategory("Gated")]
        public void CoalescingEgressOnAClassComparedByItsMembers()
        {
            Func<IObservable<StreamEvent<JoinPayload>>> build
                = () => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges);
            if (this.ThrowsWhenStrict(build, "the coalescing egress")) return;

            string rows = null;
            var reports = Reported(() => rows = Rows(build(), JoinClassPayloadHelpers.PlainText));
            if (this.columnar) Assert.AreEqual(1, reports.Count(r => IsReportOf(r, "EndEdgeFreeOutputStreamable")), string.Join("; ", reports));
            Assert.AreEqual("1-7:a1, 4-9:b2", rows);
        }

        [TestMethod, TestCategory("Gated")]
        public void CoalescingEgressOnAClassThatCanHoldItself()
        {
            Func<IObservable<StreamEvent<ValueFallbackSelfHolding>>> build
                = () => JoinClassPayloadHelpers.Edges(SelfHolding).ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges);
            if (this.columnar)
            {
                var thrown = Assert.ThrowsException<InvalidOperationException>(() => build());
                StringAssert.Contains(thrown.Message, EqualityRefusal);
                return;
            }

            Assert.AreEqual("1-7:a1, 4-9:b2", Rows(build(), SelfHoldingText));
        }

        private static JoinValuedPayload Valued(string name, int value) => new JoinValuedPayload { Name = name, Value = value };

        private static string ValuedText(JoinValuedPayload p) => p.Name + p.Value;

        private static ValueFallbackSelfHolding SelfHolding(string name, int value) => new ValueFallbackSelfHolding { Name = name, Value = value };

        private static string SelfHoldingText(ValueFallbackSelfHolding p) => p.Name + p.Value;

        // a1 over [1,7) and b2 over [4,9) as start and end edges, with a comparer that reads only fields.
        private static IStreamable<Empty, JoinPayload> Fielded()
            => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).SetProperty().PayloadEqualityComparer(ClipIdentityHelpers.Fields);

        // a1 over [1,7) and b2 over [4,9), each end edge carrying a new object with its start edge's fields.
        private static IStreamable<Empty, T> NewEndObjects<T>(Func<string, int, T> make)
            => JoinClassPayloadHelpers.Ingress(
                false,
                StreamEvent.CreateStart(1, make("a", 1)),
                StreamEvent.CreateStart(4, make("b", 2)),
                StreamEvent.CreateEnd(7, 1, make("a", 1)),
                StreamEvent.CreateEnd(9, 4, make("b", 2)));

        // Each operator, row mode's rows for it on a1 over [1,7) and b2 over [4,9), and the name of its streamable.
        private static Op<T>[] Operators<T>()
            => new[]
            {
                new Op<T>("Chop", s => s.Chop(0, 3), "BeatStreamable", "1+:a1, 3+:a1, end 1-3:a1, 4+:b2, 6+:a1, 6+:b2, end 3-6:a1, end 4-6:b2, end 6-7:a1, end 6-9:b2"),
                new Op<T>("Stitch", s => s.Stitch(), "StitchStreamable", "1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2"),
                new Op<T>("ExtendLifetime(-1)", s => s.ExtendLifetime(-1), "ExtendLifetimeStreamable", "1+:a1, 4+:b2, end 1-6:a1, end 4-8:b2"),
                new Op<T>("ToEndEdgeFreeStream", s => s.ToEndEdgeFreeStream(), "EndEdgeFreeOutputStreamable", "1-7:a1, 4-9:b2"),
                new Op<T>("ClipEventDuration", s => s.ClipEventDuration(ClipIdentityHelpers.PointAt(8)), "ClipJoinStreamable", ClipIdentityHelpers.ClippedEdges),
            };

        private static bool IsReportOf(RowModeReport r, string streamable) => r.Operator.GetType().Name.StartsWith(streamable, StringComparison.Ordinal);

        private static bool Refuses(RowModeReport r) => r.Reason == RowModeReason.NotSupported && (r.Detail ?? string.Empty).Contains(EqualityRefusal);

        private static ConcurrentQueue<RowModeReport> Reported(Action run)
        {
            var reports = new ConcurrentQueue<RowModeReport>();
            Config.RowModeReporter = reports.Enqueue;
            try
            {
                run();
            }
            finally
            {
                Config.RowModeReporter = null;
            }

            return reports;
        }

        // Builds the query once and reads its rows, with the reporter installed throughout.
        private static Result<T> Run<T>(Func<IStreamable<Empty, T>> build, Func<T, string> text)
        {
            IStreamable<Empty, T> query = null;
            string rows = null;
            var reports = Reported(() =>
            {
                query = build();
                rows = JoinClassPayloadHelpers.Rows(query, text);
            });
            return new Result<T>(query, rows, reports);
        }

        // The data rows of an egress, in JoinClassPayloadHelpers.Rows' form and order.
        private static string Rows<T>(IObservable<StreamEvent<T>> events, Func<T, string> text)
            => string.Join(", ", events.ToEnumerable().Where(e => e.IsData)
                .OrderBy(e => e.IsEnd ? e.EndTime : e.StartTime)
                .ThenBy(e => JoinClassPayloadHelpers.Row(e, text), StringComparer.Ordinal)
                .Select(e => JoinClassPayloadHelpers.Row(e, text)));

        // Strict columnar mode throws, for the comparer, when the query is built.
        private bool ThrowsWhenStrict<TResult>(Func<TResult> build, string name)
        {
            if (!this.strict) return false;
            var thrown = Assert.ThrowsException<InvalidOperationException>(() => build(), name);
            StringAssert.Contains(thrown.Message, EqualityRefusal, name);
            return true;
        }

        // Each operator gives row mode's rows; in columnar mode it falls back and reports it once; in strict columnar mode
        // it throws.
        private void EachGivesRowModesRows<T>(Func<IStreamable<Empty, T>> input, Func<T, string> text)
        {
            Assert.AreEqual(this.columnar, input().Properties.IsColumnar, "the input's mode");
            foreach (var op in Operators<T>())
            {
                if (this.ThrowsWhenStrict(() => op.Apply(input()), op.Name)) continue;
                var run = Run(() => op.Apply(input()), text);
                if (this.columnar)
                {
                    var mine = run.Reports.Where(op.Reports).ToList();
                    Assert.AreEqual(1, mine.Count, op.Name + ": " + string.Join("; ", run.Reports));
                    Assert.IsTrue(Refuses(mine[0]), op.Name + ": " + mine[0]);
                    Assert.IsFalse(run.Query.Properties.IsColumnar, op.Name + ": the result's mode");
                }

                Assert.AreEqual(op.Rows, run.Rows, op.Name);
            }
        }

        // Row mode gives the rows; columnar mode, strict or not, throws when the query is built.
        private void EachThrowsUnlessRowMode<T>(Func<IStreamable<Empty, T>> input, Func<T, string> text)
        {
            Assert.AreEqual(this.columnar, input().Properties.IsColumnar, "the input's mode");
            foreach (var op in Operators<T>())
            {
                if (!this.columnar)
                {
                    Assert.AreEqual(op.Rows, JoinClassPayloadHelpers.Rows(op.Apply(input()), text), op.Name);
                    continue;
                }

                var thrown = Assert.ThrowsException<InvalidOperationException>(() => op.Apply(input()), op.Name);
                StringAssert.Contains(thrown.Message, EqualityRefusal, op.Name);
            }
        }

        private void PositiveExtendLifetime<T>(Func<IStreamable<Empty, T>> input, Func<T, string> text)
        {
            Assert.AreEqual(this.columnar, input().Properties.IsColumnar, "the input's mode");
            if (this.strict)
            {
                var thrown = Assert.ThrowsException<InvalidOperationException>(() => input().ExtendLifetime(1), typeof(T).Name);
                StringAssert.Contains(thrown.Message, CodegenFailure, typeof(T).Name);
                Assert.IsFalse(thrown.Message.Contains(EqualityRefusal), typeof(T).Name);
                return;
            }

            var run = Run(() => input().ExtendLifetime(1), text);
            Assert.AreEqual(0, run.Reports.Count(r => IsReportOf(r, "ExtendLifetimeStreamable") && Refuses(r)), string.Join("; ", run.Reports));
            Assert.AreEqual("1+:a1, 4+:b2, end 1-8:a1, end 4-10:b2", run.Rows, typeof(T).Name);
        }

        private sealed class Result<T>
        {
            public Result(IStreamable<Empty, T> query, string rows, ConcurrentQueue<RowModeReport> reports)
            {
                this.Query = query;
                this.Rows = rows;
                this.Reports = reports;
            }

            public IStreamable<Empty, T> Query { get; }

            public string Rows { get; }

            public ConcurrentQueue<RowModeReport> Reports { get; }
        }

        private sealed class Op<T>
        {
            private readonly Func<IStreamable<Empty, T>, IStreamable<Empty, T>> apply;
            private readonly string streamable;

            public Op(string name, Func<IStreamable<Empty, T>, IStreamable<Empty, T>> apply, string streamable, string rows)
            {
                this.Name = name;
                this.apply = apply;
                this.streamable = streamable;
                this.Rows = rows;
            }

            public string Name { get; }

            public string Rows { get; }

            public IStreamable<Empty, T> Apply(IStreamable<Empty, T> source) => this.apply(source);

            public bool Reports(RowModeReport r) => IsReportOf(r, this.streamable);
        }
    }

    [TestClass]
    public class ValueComparerFallbackTestsRow : ValueComparerFallbackTestsBase
    {
        public ValueComparerFallbackTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ValueComparerFallbackTestsColumnar : ValueComparerFallbackTestsBase
    {
        public ValueComparerFallbackTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ValueComparerFallbackTestsColumnarStrict : ValueComparerFallbackTestsBase
    {
        public ValueComparerFallbackTestsColumnarStrict() : base(true, true) { }
    }
}
