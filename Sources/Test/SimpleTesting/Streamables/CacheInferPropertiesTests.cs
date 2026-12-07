using System;
using System.Collections.Concurrent;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // The properties Cache(inferProperties: true) reports (#204, #207). Where the cache has no data row, inference
    // claims nothing and the cache keeps its input's properties.
    public abstract class CacheInferPropertiesTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private readonly bool columnar;
        private ConcurrentQueue<RowModeReport> reports;
        private Action<RowModeReport> savedReporter;

        internal CacheInferPropertiesTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.columnar = columnar;

        [TestInitialize]
        public void StartCollecting()
        {
            this.savedReporter = Config.RowModeReporter;
            var queue = new ConcurrentQueue<RowModeReport>();
            this.reports = queue;
            Config.RowModeReporter = queue.Enqueue;
        }

        [TestCleanup]
        public void StopCollecting() => Config.RowModeReporter = this.savedReporter;

        // #204: each batch ends with a punctuation row, which has its bit set.
        [TestMethod, TestCategory("Gated")]
        public void OneTickIntervalsEndOfStream() => Check(true, 1, () => OneTick(OnCompletedPolicy.EndOfStream));

        [TestMethod, TestCategory("Gated")]
        public void OneTickIntervalsFlush() => Check(true, 1, () => OneTick(OnCompletedPolicy.Flush));

        // None flushes nothing, so the cache is empty.
        [TestMethod, TestCategory("Gated")]
        public void OneTickIntervalsNone() => Check(false, null, () => OneTick(OnCompletedPolicy.None));

        // #207: the cache holds a flush message, which has no batch.
        [TestMethod, TestCategory("Gated")]
        public void StartEdgesEndOfStream() => Check(true, StreamEvent.InfinitySyncTime, () => StartEdges(OnCompletedPolicy.EndOfStream));

        [TestMethod, TestCategory("Gated")]
        public void StartEdgesFlush() => Check(true, StreamEvent.InfinitySyncTime, () => StartEdges(OnCompletedPolicy.Flush));

        [TestMethod, TestCategory("Gated")]
        public void EmptyStreamEndOfStream() => Check(false, null, () => NoEvents(OnCompletedPolicy.EndOfStream));

        [TestMethod, TestCategory("Gated")]
        public void EmptyStreamNone() => Check(false, null, () => NoEvents(OnCompletedPolicy.None));

        // The Where sets the bit of the three-tick row [3,6).
        [TestMethod, TestCategory("Gated")]
        public void DroppedRowEndOfStream()
            => Check(true, 1, () => Dropped(OnCompletedPolicy.EndOfStream, OnCompletedPolicy.EndOfStream));

        // Under Flush only the rows before the input's last time are promised, and those rows already decide the
        // answer, so this checks only the properties.
        [TestMethod, TestCategory("Gated")]
        public void DroppedRowFlushWithEmptyInputEndOfStream()
            => Check(true, 1, () => Dropped(OnCompletedPolicy.Flush, OnCompletedPolicy.EndOfStream));

        // The first duration comes from the first data row, not from row 0.
        [TestMethod, TestCategory("Gated")]
        public void FirstDurationAfterAPunctuationInRowZero() => Check(true, 1, RowZeroPunctuation);

        [TestMethod, TestCategory("Gated")]
        public void FirstDurationAfterADroppedRowInRowZero() => Check(true, 1, RowZeroDropped);

        [TestMethod, TestCategory("Gated")]
        public void DifferentLengthsHaveNoConstantDuration() => Check(false, null, DifferentLengths);

        // Isolates the bit skip: the cache's one batch holds a punctuation, and no flush message follows it.
        [TestMethod, TestCategory("Gated")]
        public void PunctuationInAFullBatchWithNoFlush()
        {
            using (new ConfigModifier().DataBatchSize(4).Modify())
                Check(true, 1, () => FullBatch(StreamEvent.CreatePunctuation<int>(3)));
        }

        // Its control: the same batch with an interval in place of the punctuation.
        [TestMethod, TestCategory("Gated")]
        public void IntervalsInAFullBatchWithNoFlush()
        {
            using (new ConfigModifier().DataBatchSize(4).Modify())
                Check(true, 1, () => FullBatch(StreamEvent.CreateInterval(3, 4, 4)));
        }

        [TestMethod, TestCategory("Gated")]
        public void AlterEventDurationWithoutCache()
        {
            var stream = OneTick(OnCompletedPolicy.EndOfStream).AlterEventDuration(1);
            Assert.AreEqual("True 1", Show(stream.Properties));
        }

        [TestMethod, TestCategory("Gated")]
        public void EmptyCacheKeepsTheInputProperties()
            => Check(true, 1, () => OneTick(OnCompletedPolicy.None).AlterEventDuration(1));

        private static IStreamable<Empty, int> OneTick(OnCompletedPolicy policy)
            => new[] { StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2), StreamEvent.CreateInterval(4, 5, 3) }
                .ToObservable().ToStreamable(onCompletedPolicy: policy);

        private static IStreamable<Empty, int> StartEdges(OnCompletedPolicy policy)
            => new[] { StreamEvent.CreateStart(1, 1), StreamEvent.CreateStart(2, 2) }.ToObservable().ToStreamable(onCompletedPolicy: policy);

        private static IStreamable<Empty, int> NoEvents(OnCompletedPolicy policy)
            => Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable(onCompletedPolicy: policy);

        // The Union keeps the Where out of the ingress, so the Where sets the row's bit instead of leaving the row out.
        private static IStreamable<Empty, int> Dropped(OnCompletedPolicy events, OnCompletedPolicy empty)
            => new[] { StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2), StreamEvent.CreateInterval(3, 6, 99), StreamEvent.CreateInterval(4, 5, 3) }
                .ToObservable().ToStreamable(onCompletedPolicy: events)
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable(onCompletedPolicy: empty))
                .Where(v => v != 99);

        // FlushPolicy.None keeps the punctuation in the batch with the intervals after it.
        private static IStreamable<Empty, int> RowZeroPunctuation()
            => new[] { StreamEvent.CreatePunctuation<int>(1), StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2), StreamEvent.CreateInterval(4, 5, 3) }
                .ToObservable().ToStreamable(flushPolicy: FlushPolicy.None);

        private static IStreamable<Empty, int> RowZeroDropped()
            => new[] { StreamEvent.CreateInterval(1, 4, 99), StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2), StreamEvent.CreateInterval(4, 5, 3) }
                .ToObservable().ToStreamable()
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable())
                .Where(v => v != 99);

        // Only a full batch leaves the ingress: FlushPolicy.None and OnCompletedPolicy.None send no flush message.
        private static IStreamable<Empty, int> FullBatch(StreamEvent<int> third)
            => new[] { StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2), third, StreamEvent.CreateInterval(4, 5, 3) }
                .ToObservable().ToStreamable(flushPolicy: FlushPolicy.None, onCompletedPolicy: OnCompletedPolicy.None);

        private static IStreamable<Empty, int> DifferentLengths()
            => new[] { StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 4, 2), StreamEvent.CreateInterval(4, 5, 3) }
                .ToObservable().ToStreamable();

        private static string Show(StreamProperties<Empty, int> p)
            => p.IsConstantDuration + " " + (p.ConstantDurationLength?.ToString() ?? "null");

        private void Check(bool constantDuration, long? length, Func<IStreamable<Empty, int>> input)
        {
            using (var cache = input().Cache(inferProperties: true))
            {
                Assert.AreEqual(this.columnar, cache.Properties.IsColumnar);
                Assert.AreEqual(constantDuration + " " + (length?.ToString() ?? "null"), Show(cache.Properties));
            }
            Assert.AreEqual(string.Empty, string.Join("; ", this.reports));
        }
    }

    [TestClass]
    public class CacheInferPropertiesTestsRow : CacheInferPropertiesTestsBase
    {
        public CacheInferPropertiesTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class CacheInferPropertiesTestsColumnar : CacheInferPropertiesTestsBase
    {
        public CacheInferPropertiesTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class CacheInferPropertiesTestsColumnarStrict : CacheInferPropertiesTestsBase
    {
        public CacheInferPropertiesTestsColumnarStrict() : base(true, true) { }
    }
}
