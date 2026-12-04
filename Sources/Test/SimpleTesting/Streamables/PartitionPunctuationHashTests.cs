using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

// StyleCop 1.0.2 predates records, so it misreads a positional record's parameters.
#pragma warning disable SA1313

namespace SimpleTesting
{
    public struct PunctuationHashEvent
    {
        public long K;
        public int V;
        public string S;
    }

    public record struct PunctuationHashRecordStruct(long A, int B);

    public sealed record PunctuationHashRecordClass(long A, int B);

    // Fork #208. A partitioned GroupApply gives each partition punctuation a compound key whose group part is the
    // group key type's default; each window shape below sends it through one partitioned snapshot-window pipe, which
    // must pass it on with its partition's key and hash. Tumbling is the control. On the parent the red cells are
    // the keys whose default does not hash to 0: the int key with a comparer (always), the ValueTuple key (.NET's
    // seeded hash) and the record class key (a null key that throws, fork #206). The comparer and ValueTuple cells
    // stay red if #206 is fixed first; the comparer cells also stay red if the tuple hash changes.
    public abstract class PartitionPunctuationHashTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private static readonly Shape PriorityQueue = s => s;
        private static readonly Shape Sliding = s => s.AlterEventDuration(10);
        private static readonly Shape Hopping = s => s.HoppingWindowLifetime(10, 5);
        private static readonly Shape Tumbling = s => s.TumblingWindowLifetime(10);
        private static readonly Shape StartEdge = s => s.AlterEventDuration(StreamEvent.InfinitySyncTime);

        private static readonly Func<PartitionKey<int>, int> PartitionHash
            = EqualityComparerExpression<PartitionKey<int>>.Default.GetGetHashCodeExpr().Compile();

        internal PartitionPunctuationHashTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict)) { }

        private delegate IStreamable<PartitionKey<int>, PunctuationHashEvent> Shape(IStreamable<PartitionKey<int>, PunctuationHashEvent> input);

        [TestMethod, TestCategory("Gated")]
        public void PriorityQueueIntKey() => Check(PriorityQueue, e => e.V);

        [TestMethod, TestCategory("Gated")]
        public void PriorityQueueIntKeyWithAComparer() => CheckWithAComparer(PriorityQueue);

        [TestMethod, TestCategory("Gated")]
        public void PriorityQueueStringKey() => Check(PriorityQueue, e => e.S);

        [TestMethod, TestCategory("Gated")]
        public void PriorityQueueValueTupleKey() => Check(PriorityQueue, e => new ValueTuple<long, int>(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void PriorityQueueRecordStructKey() => Check(PriorityQueue, e => new PunctuationHashRecordStruct(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void PriorityQueueRecordClassKey() => Check(PriorityQueue, e => new PunctuationHashRecordClass(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void SlidingIntKey() => Check(Sliding, e => e.V);

        [TestMethod, TestCategory("Gated")]
        public void SlidingIntKeyWithAComparer() => CheckWithAComparer(Sliding);

        [TestMethod, TestCategory("Gated")]
        public void SlidingStringKey() => Check(Sliding, e => e.S);

        [TestMethod, TestCategory("Gated")]
        public void SlidingValueTupleKey() => Check(Sliding, e => new ValueTuple<long, int>(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void SlidingRecordStructKey() => Check(Sliding, e => new PunctuationHashRecordStruct(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void SlidingRecordClassKey() => Check(Sliding, e => new PunctuationHashRecordClass(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void HoppingIntKey() => Check(Hopping, e => e.V);

        [TestMethod, TestCategory("Gated")]
        public void HoppingIntKeyWithAComparer() => CheckWithAComparer(Hopping);

        [TestMethod, TestCategory("Gated")]
        public void HoppingStringKey() => Check(Hopping, e => e.S);

        [TestMethod, TestCategory("Gated")]
        public void HoppingValueTupleKey() => Check(Hopping, e => new ValueTuple<long, int>(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void HoppingRecordStructKey() => Check(Hopping, e => new PunctuationHashRecordStruct(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void HoppingRecordClassKey() => Check(Hopping, e => new PunctuationHashRecordClass(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void TumblingIntKey() => Check(Tumbling, e => e.V);

        [TestMethod, TestCategory("Gated")]
        public void TumblingIntKeyWithAComparer() => CheckWithAComparer(Tumbling);

        [TestMethod, TestCategory("Gated")]
        public void TumblingStringKey() => Check(Tumbling, e => e.S);

        [TestMethod, TestCategory("Gated")]
        public void TumblingValueTupleKey() => Check(Tumbling, e => new ValueTuple<long, int>(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void TumblingRecordStructKey() => Check(Tumbling, e => new PunctuationHashRecordStruct(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void TumblingRecordClassKey() => Check(Tumbling, e => new PunctuationHashRecordClass(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void StartEdgeIntKey() => Check(StartEdge, e => e.V);

        [TestMethod, TestCategory("Gated")]
        public void StartEdgeIntKeyWithAComparer() => CheckWithAComparer(StartEdge);

        [TestMethod, TestCategory("Gated")]
        public void StartEdgeStringKey() => Check(StartEdge, e => e.S);

        [TestMethod, TestCategory("Gated")]
        public void StartEdgeValueTupleKey() => Check(StartEdge, e => new ValueTuple<long, int>(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void StartEdgeRecordStructKey() => Check(StartEdge, e => new PunctuationHashRecordStruct(e.K, e.V));

        [TestMethod, TestCategory("Gated")]
        public void StartEdgeRecordClassKey() => Check(StartEdge, e => new PunctuationHashRecordClass(e.K, e.V));

        private static long Fold(int a) => ((long)a << 32) | (uint)a;

        private static IStreamable<PartitionKey<int>, PunctuationHashEvent> Input() => new[]
        {
            PartitionedStreamEvent.CreateInterval(1, 0, 7, new PunctuationHashEvent { K = Fold(1), V = 1, S = "a" }),
            PartitionedStreamEvent.CreateInterval(2, 0, 9, new PunctuationHashEvent { K = Fold(2), V = 1, S = "a" }),
            PartitionedStreamEvent.CreateInterval(1, 3, 12, new PunctuationHashEvent { K = Fold(3), V = 2, S = "b" }),
            PartitionedStreamEvent.CreateInterval(2, 5, 6, new PunctuationHashEvent { K = Fold(4), V = 2, S = "b" }),
            PartitionedStreamEvent.CreatePunctuation<int, PunctuationHashEvent>(1, 20),
            PartitionedStreamEvent.CreatePunctuation<int, PunctuationHashEvent>(2, 21),
            PartitionedStreamEvent.CreateInterval(1, 25, 31, new PunctuationHashEvent { K = Fold(1), V = 1, S = "a" }),
            PartitionedStreamEvent.CreateInterval(2, 26, 40, new PunctuationHashEvent { K = Fold(2), V = 3, S = "c" }),
            PartitionedStreamEvent.CreatePunctuation<int, PunctuationHashEvent>(1, 45),
            PartitionedStreamEvent.CreatePunctuation<int, PunctuationHashEvent>(2, 46),
            PartitionedStreamEvent.CreateLowWatermark<int, PunctuationHashEvent>(60),
        }.ToObservable().ToStreamable();

        private static void Check<TKey>(Shape shape, Expression<Func<PunctuationHashEvent, TKey>> key)
            => CheckQuery(shape, s => s.GroupApply(key, g => g.Count(), (g, c) => c));

        // The comparer hashes the int key's default, 0, to 1.
        private static void CheckWithAComparer(Shape shape)
            => CheckQuery(shape, s => s.SetProperty().EqualityComparer(e => e.V, (a, b) => a == b, a => a + 1).GroupApply(e => e.V, g => g.Count(), (g, c) => c));

        // The query's punctuations must be the shaped input's, each with its partition key's hash.
        private static void CheckQuery(Shape shape, Func<IStreamable<PartitionKey<int>, PunctuationHashEvent>, IStreamable<PartitionKey<int>, ulong>> query)
        {
            Assert.AreEqual("1 1 2 2", Punctuations(shape(Input()), (k, t, h) => k.Key.ToString()));
            var expected = Punctuations(shape(Input()), (k, t, h) => $"P{k.Key}@{t}#{PartitionHash(k)}");
            Assert.AreEqual(expected, Punctuations(query(shape(Input())), (k, t, h) => $"P{k.Key}@{t}#{h}"));
        }

        // The punctuation rows of a query's output batches as key, time and hash, by partition and then in order.
        private static string Punctuations<TPayload>(IStreamable<PartitionKey<int>, TPayload> query, Func<PartitionKey<int>, long, int, string> format)
        {
            var batches = query.ToStreamMessageObservable().ToEnumerable().ToArray();
            var rows = batches.SelectMany(b => Enumerable.Range(0, b.Count)
                .Where(i => (b.bitvector.col[i >> 6] & (1L << (i & 0x3f))) != 0 && b.vother.col[i] == PartitionedStreamEvent.PunctuationOtherTime)
                .Select(i => new { Partition = b.key.col[i].Key, Text = format(b.key.col[i], b.vsync.col[i], b.hash.col[i]) })).ToArray();
            foreach (var b in batches) b.Free();
            return string.Join(" ", rows.OrderBy(r => r.Partition).Select(r => r.Text));
        }
    }

    [TestClass]
    public class PartitionPunctuationHashTestsRow : PartitionPunctuationHashTestsBase
    {
        public PartitionPunctuationHashTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class PartitionPunctuationHashTestsColumnar : PartitionPunctuationHashTestsBase
    {
        public PartitionPunctuationHashTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class PartitionPunctuationHashTestsColumnarStrict : PartitionPunctuationHashTestsBase
    {
        public PartitionPunctuationHashTestsColumnarStrict() : base(true, true) { }
    }
}
