// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Aggregates;
using Microsoft.StreamProcessing.Internal.Collections;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct WindowAggregateInput
    {
        public int K;
        public long V;
    }

    public struct WindowAggregateOutput
    {
        public long Sum;
        public long Twice;
    }

    // A user-defined sum.
    public sealed class WindowAggregateSum : IAggregate<WindowAggregateInput, long, WindowAggregateOutput>
    {
        public Expression<Func<long>> InitialState() => () => 0L;

        public Expression<Func<long, long, WindowAggregateInput, long>> Accumulate() => (s, t, p) => s + p.V;

        public Expression<Func<long, long, WindowAggregateInput, long>> Deaccumulate() => (s, t, p) => s - p.V;

        public Expression<Func<long, long, long>> Difference() => (l, r) => l - r;

        public Expression<Func<long, WindowAggregateOutput>> ComputeResult() => s => new WindowAggregateOutput { Sum = s, Twice = s * 2 };
    }

    // Columnar mode must give the rows of row mode.
    public abstract class WindowAggregateRowModeTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // Each picks a different snapshot-window operator (SnapshotWindowStreamable.cs 86-98).
        public enum Window
        {
            Tumbling,
            Hopping,
            ConstantDuration,
            VariableDuration,
        }

        internal WindowAggregateRowModeTestsBase(ConfigModifier modifier) : base(modifier) { }

        // countAndSum: the built-in overload that combines Count and Sum through a result selector, instead of a
        // user-defined aggregate.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Window.Tumbling, false)]
        [DataRow(Window.Hopping, false)]
        [DataRow(Window.ConstantDuration, false)]
        [DataRow(Window.VariableDuration, false)]
        [DataRow(Window.Tumbling, true)]
        [DataRow(Window.Hopping, true)]
        [DataRow(Window.ConstantDuration, true)]
        [DataRow(Window.VariableDuration, true)]
        public void GroupedAggregateGivesTheRowsOfRowMode(Window window, bool countAndSum)
        {
            using (new ConfigModifier().DataBatchSize(8).Modify())
            {
                List<string> expected;
                using (new ConfigModifier().ForceRowBasedExecution(true).Modify()) expected = Grouped(window, countAndSum);
                SeedLongColumns();
                var got = Grouped(window, countAndSum);
                Assert.IsTrue(expected.Count > 3 * 8, $"row mode gave only {expected.Count} rows: too few for this test");
                CollectionAssert.AreEqual(expected, got, $"expected [{string.Join(" ", expected.Take(12))}] got [{string.Join(" ", got.Take(12))}]");
            }
        }

        // With MapArity 1 and no outer grouping, a grouped aggregate over start edges takes another operator, so the
        // start-edge snapshot operator is reached here through an ungrouped one.
        [TestMethod, TestCategory("Gated")]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(false, true)]
        [DataRow(true, true)]
        public void UngroupedAggregateGivesTheRowsOfRowMode(bool startEdgeOnly, bool countAndSum)
        {
            using (new ConfigModifier().DataBatchSize(8).Modify())
            {
                List<string> expected;
                using (new ConfigModifier().ForceRowBasedExecution(true).Modify()) expected = Ungrouped(startEdgeOnly, countAndSum);
                SeedLongColumns();
                var got = Ungrouped(startEdgeOnly, countAndSum);
                Assert.IsTrue(expected.Count > 3 * 8, $"row mode gave only {expected.Count} rows: too few for this test");
                CollectionAssert.AreEqual(expected, got, $"expected [{string.Join(" ", expected.Take(12))}] got [{string.Join(" ", got.Take(12))}]");
            }
        }

        // One row for each of 40 groups, then one row at 150.
        private static List<string> Grouped(Window window, bool countAndSum)
        {
            var subject = new Subject<StreamEvent<WindowAggregateInput>>();
            IStreamable<Empty, WindowAggregateInput> input = subject.ToStreamable();
            if (window == Window.Tumbling) input = input.TumblingWindowLifetime(100);
            if (window == Window.Hopping) input = input.HoppingWindowLifetime(100, 50);
            if (window == Window.ConstantDuration) input = input.AlterEventDuration(100);
            var query = countAndSum
                ? input.GroupAggregate(p => p.K, w => w.Count(), w => w.Sum(p => p.V), (g, c, s) => new WindowAggregateInput { K = g.Key, V = (s * 1000) + (long)c })
                : input.GroupAggregate(p => p.K, w => new WindowAggregateSum(), (g, r) => new WindowAggregateInput { K = g.Key, V = (r.Sum * 1000) + r.Twice });
            return Collect(query.ToStreamEventObservable().Where(e => e.IsData).Select(e => $"{e.StartTime}-{e.EndTime}:{e.Payload.K}={e.Payload.V}"), () =>
            {
                // Variable durations, so that only the windowing above makes them constant.
                for (int k = 0; k < 40; k++) subject.OnNext(StreamEvent.CreateInterval(k, k + 100 + k, new WindowAggregateInput { K = k, V = (k * 10) + 1 }));

                subject.OnNext(StreamEvent.CreateInterval(150, 250, new WindowAggregateInput { K = 0, V = 7 }));
                subject.OnCompleted();
            });
        }

        // One row per time unit: with tumbling windows of 1 every row closes a window; with start edges every row
        // changes the sum.
        private static List<string> Ungrouped(bool startEdgeOnly, bool countAndSum)
        {
            var subject = new Subject<StreamEvent<WindowAggregateInput>>();
            var input = startEdgeOnly
                ? subject.ToStreamable().AlterEventDuration(StreamEvent.InfinitySyncTime)
                : subject.ToStreamable().TumblingWindowLifetime(1);
            var query = countAndSum
                ? input.Aggregate(w => w.Count(), w => w.Sum(p => p.V), (c, s) => new WindowAggregateOutput { Sum = s, Twice = (long)c })
                : input.Aggregate(w => new WindowAggregateSum());
            return Collect(query.ToStreamEventObservable().Where(e => e.IsData).Select(e => $"{e.StartTime}-{e.EndTime}:{e.Payload.Sum}/{e.Payload.Twice}"), () =>
            {
                for (int t = 0; t < 40; t++) subject.OnNext(StreamEvent.CreateInterval(t, t + 1, new WindowAggregateInput { K = t, V = (t * 10) + 1 }));
                subject.OnNext(StreamEvent.CreateInterval(150, 151, new WindowAggregateInput { K = 0, V = 7 }));
                subject.OnCompleted();
            });
        }

        private static void SeedLongColumns()
        {
            var pool = MemoryManager.GetMemoryPool<Empty, WindowAggregateInput>(true).longPool;
            var columns = new List<Microsoft.StreamProcessing.Internal.ColumnBatch<long>>();
            for (int i = 0; i < 32; i++)
            {
                pool.Get(out var column);
                for (int j = 0; j < column.col.Length; j++) column.col[j] = 0x5EED00 + i;
                columns.Add(column);
            }

            foreach (var column in columns) column.Return();
        }

        private static List<string> Collect(IObservable<string> rows, Action run)
        {
            var got = new List<string>();
            using (rows.Subscribe(got.Add)) run();
            return got.OrderBy(s => s, StringComparer.Ordinal).ToList();
        }
    }

    [TestClass]
    public class WindowAggregateRowModeTestsRow : WindowAggregateRowModeTestsBase
    {
        public WindowAggregateRowModeTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    // The default settings, where a failed code generation falls back to row mode.
    [TestClass]
    public class WindowAggregateRowModeTestsColumnarFallback : WindowAggregateRowModeTestsBase
    {
        public WindowAggregateRowModeTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }
    }

    [TestClass]
    public class WindowAggregateRowModeTestsColumnarNoFallback : WindowAggregateRowModeTestsBase
    {
        public WindowAggregateRowModeTestsColumnarNoFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }
}
