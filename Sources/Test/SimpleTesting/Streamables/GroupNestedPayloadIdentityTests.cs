// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // Keyed operators and GroupApply on the partitioned array ingress, for a payload type that compares references
    // (PayloadComparerSelfReference). The nested grouping that the key selector or GroupApply adds cannot generate
    // columnar code for a partitioned stream, so in columnar mode it converts its input's batches to rows, with a new
    // object for each payload, and must say so in its stream's properties: an end edge then does not find its start
    // edge, and Join, WhereNotExists and ClipEventDuration inside the grouping throw where their rows would depend on
    // it. If the properties did not say so, they would give rows that row mode does not give, with no error. Row mode
    // is the oracle.
    public abstract class GroupNestedPayloadIdentityTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        // Where one stream holds both inputs, the other input's rows have a Value of at least OtherTag.
        private const int OtherTag = 100;

        private readonly bool columnar;
        private readonly bool strict;

        internal GroupNestedPayloadIdentityTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        // After the end edges no start edge is stored, so a later start edge of the other input joins nothing.
        [TestMethod, TestCategory("Gated")]
        public void KeyedJoinOnEdgesThenAStartEdge()
            => this.RowsOrCannotTell(
                "Join", string.Empty, () => Edges().Join(Ints(PartitionedStreamEvent.CreateStart(1, 10, 7)), l => 0, r => 0, (l, r) => r), IntText, refusedWhenStrict: true);

        // The other input's start edge at 12 comes after both end edges, so it hides nothing.
        [TestMethod, TestCategory("Gated")]
        public void KeyedWhereNotExistsOnEdgesThenAStartEdge()
            => this.RowsOrCannotTell(
                "WhereNotExists", "1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2",
                () => Edges().WhereNotExists(Ints(PartitionedStreamEvent.CreateStart(1, 12, 0)), l => 0, r => 0), Text, refusedWhenStrict: true);

        // Inside GroupApply, with both inputs from one stream: the other input's point at 12 comes after both end edges,
        // so it clips nothing.
        [TestMethod, TestCategory("Gated")]
        public void GroupedClipOnEdgesThenAPoint()
            => this.RowsOrCannotTell(
                "ClipEventDuration", "1+:a1, 4+:b2, end 1-7:a1, end 4-9:b2",
                () => Both(PartitionedStreamEvent.CreatePoint(1, 12, Make("x", OtherTag)))
                    .GroupApply(p => 0, g => g.Where(p => p.Value < OtherTag).ClipEventDuration(g.Where(p => p.Value >= OtherTag)), (k, v) => v),
                Text,
                refusedWhenStrict: false);

        private static PayloadComparerSelfReference Make(string name, int value) => new PayloadComparerSelfReference { Name = name, Value = value };

        private static string Text(PayloadComparerSelfReference p) => p.Name + p.Value;

        private static string IntText(int v) => JoinClassPayloadHelpers.IntText(v);

        // a1 over [1,7) and b2 over [4,9) in partition 1, as start and end edges; each end edge carries its start
        // edge's object.
        private static PartitionedStreamEvent<int, PayloadComparerSelfReference>[] EdgeEvents()
        {
            var a = Make("a", 1);
            var b = Make("b", 2);
            return new[]
            {
                PartitionedStreamEvent.CreateStart(1, 1, a), PartitionedStreamEvent.CreateStart(1, 4, b),
                PartitionedStreamEvent.CreateEnd(1, 7, 1, a), PartitionedStreamEvent.CreateEnd(1, 9, 4, b),
            };
        }

        private static IStreamable<PartitionKey<int>, PayloadComparerSelfReference> Edges() => Array(EdgeEvents());

        // The edges, then the other input's rows, which come after them.
        private static IStreamable<PartitionKey<int>, PayloadComparerSelfReference> Both(params PartitionedStreamEvent<int, PayloadComparerSelfReference>[] others)
            => Array(EdgeEvents().Concat(others).ToArray());

        private static IStreamable<PartitionKey<int>, int> Ints(params PartitionedStreamEvent<int, int>[] events) => Array(events);

        private static IStreamable<PartitionKey<int>, T> Array<T>(params PartitionedStreamEvent<int, T>[] events)
            => new[] { new ArraySegment<PartitionedStreamEvent<int, T>>(events) }.ToObservable().ToStreamable();

        // Row mode gives the rows. Strict columnar mode refuses the comparer of a keyed Join or WhereNotExists when the
        // query is built. Otherwise, in the columnar modes, the nested grouping over the payload type reports that it
        // runs in rows because its stream is partitioned, and the operator throws for lost payload identity.
        private void RowsOrCannotTell<T>(string operatorName, string rowModeRows, Func<IStreamable<PartitionKey<int>, T>> build, Func<T, string> text, bool refusedWhenStrict)
        {
            if (!this.columnar)
            {
                JoinPartitionedHelpers.Gives(rowModeRows, build(), text);
                return;
            }

            if (this.strict && refusedWhenStrict)
            {
                var refused = Assert.ThrowsException<StreamProcessingException>(() => build());
                StringAssert.Contains(refused.Message, "does not implement the interface IEqualityComparerExpression");
                return;
            }

            var reports = new ConcurrentQueue<RowModeReport>();
            Config.RowModeReporter = reports.Enqueue;
            Exception thrown = null;
            try
            {
                JoinPartitionedHelpers.Gives(rowModeRows, build(), text);
            }
            catch (Exception e)
            {
                thrown = e;
                while (thrown is AggregateException && thrown.InnerException != null)
                {
                    thrown = thrown.InnerException;
                }
            }
            finally
            {
                Config.RowModeReporter = null;
            }

            Assert.IsInstanceOfType(thrown, typeof(InvalidOperationException), thrown?.ToString() ?? "no exception");
            StringAssert.StartsWith(
                thrown.Message,
                operatorName + " cannot tell whether an end edge of payload type 'SimpleTesting.PayloadComparerSelfReference' ended a start edge",
                thrown.ToString());
            Assert.IsTrue(
                reports.Any(r => r.Reason == RowModeReason.PartitionedStream
                    && r.Operator.GetType().Name.StartsWith("GroupNestedStreamable", StringComparison.Ordinal)
                    && r.Operator.GetType().GetGenericArguments()[1] == typeof(PayloadComparerSelfReference)),
                "the nested grouping did not report that it runs in rows; the reports: " + string.Join("; ", reports));
        }
    }

    [TestClass]
    public class GroupNestedPayloadIdentityTestsRow : GroupNestedPayloadIdentityTestsBase
    {
        public GroupNestedPayloadIdentityTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class GroupNestedPayloadIdentityTestsColumnar : GroupNestedPayloadIdentityTestsBase
    {
        public GroupNestedPayloadIdentityTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class GroupNestedPayloadIdentityTestsColumnarStrict : GroupNestedPayloadIdentityTestsBase
    {
        public GroupNestedPayloadIdentityTestsColumnarStrict() : base(true, true) { }
    }
}
