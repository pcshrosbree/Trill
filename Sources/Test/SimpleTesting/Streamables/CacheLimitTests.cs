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
    // Cache(limit) stores the stream with the data events after the limit-th left out (fork #210, #232). Everything
    // else is stored as it arrives: punctuations and low watermarks before and after the cut, flushes and completion.
    // A row an earlier operator dropped is not counted and does not come back. Each input a Where filters before
    // Cache runs through a Union, so the Where drops rows in the batch Cache sees instead of fusing into the ingress.
    public abstract class CacheLimitTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private readonly bool columnar;

        internal CacheLimitTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.columnar = columnar;

        // #232: a split batch must not return the rows the Where dropped.
        [TestMethod, TestCategory("Gated")]
        public void DroppedRowsDoNotComeBack()
        {
            Assert.AreEqual("3 4", Data(Separate().Where(v => v > 2).Cache(2)));
            Assert.AreEqual("3 4 5 6", Data(Separate().Where(v => v > 2).Cache(4)));
        }

        // #232: AlterEventDuration drops each end edge in place; none may come back.
        [TestMethod, TestCategory("Gated")]
        public void DroppedEndEdgesDoNotComeBack()
            => Assert.AreEqual("1[1,6) 2[3,8)", Events(Edges().AlterEventDuration(5).Cache(2), false));

        // A punctuation copied from a split batch keeps its bit. The stored rows up to time 3 are shown; a punctuation
        // row without its bit is marked "!".
        [TestMethod, TestCategory("Gated")]
        public void ACopiedPunctuationStaysAPunctuation()
            => Assert.AreEqual("1 2 P@3 3", Stored(InlinePunctuation().Cache(3), bits: true, upTo: 3));

        // #210: places are used by data events only. Docs' two-batch case: the first batch (1 and 2 dropped, 3, 4 and
        // a punctuation at 5) fits whole into each limit, so no row of it is copied.
        [TestMethod, TestCategory("Gated")]
        public void PunctuationsAndDroppedRowsUseNoPlace()
        {
            Assert.AreEqual("3 4 5 6 7", Data(TwoBatches().Where(v => v > 2).Cache(5)));
            Assert.AreEqual("3 4 5 6 7 8", Data(TwoBatches().Where(v => v > 2).Cache(6)));
            Assert.AreEqual("3 4 5 6 7 8", Data(TwoBatches().Where(v => v > 2).Cache(7)));
        }

        // #210 with no Where: only the punctuation at 5 could use up a place.
        [TestMethod, TestCategory("Gated")]
        public void APunctuationUsesNoPlace()
        {
            Assert.AreEqual("1 2 3 4 5", Data(TwoBatches().Cache(5)));
            Assert.AreEqual("1 2 3 4 5 6", Data(TwoBatches().Cache(6)));
            Assert.AreEqual("1 2 3 4 5 6 7", Data(TwoBatches().Cache(7)));
            Assert.AreEqual("1 2 3 4 5 6 7 8", Data(TwoBatches().Cache(8)));
        }

        // Docs' full table for the two-batch case with the Where.
        [TestMethod, TestCategory("Gated")]
        public void TwoBatchTable()
        {
            var table = string.Join(" | ", new ulong[] { 3, 4, 5, 6, 7 }.Select(n => Data(TwoBatches().Where(v => v > 2).Cache(n))));
            Assert.AreEqual("3 4 5 | 3 4 5 6 | 3 4 5 6 7 | 3 4 5 6 7 8 | 3 4 5 6 7 8", table);
        }

        // A query after the cache gives a result for each stored event: time moves on past the last of them.
        [TestMethod, TestCategory("Gated")]
        public void CountGivesAResultForEachStoredEvent()
        {
            const string expected = "1[1, end 1[1,2) 1[2, end 1[2,3) P@inf";
            Assert.AreEqual(expected, Events(Six().Where(v => v <= 2).Count(), true));
            Assert.AreEqual(expected, CountOf(Six().Cache(2)));
        }

        // A limit at or above the number of data events stores the same as no limit.
        [TestMethod, TestCategory("Gated")]
        public void ALimitAtOrAboveTheEventsEqualsCache()
        {
            Assert.AreEqual("1 2 3 4 5 6 P@inf", Events(Six().Cache(), true));
            Assert.AreEqual(Events(Six().Cache(), true), Events(Six().Cache(6), true));
            Assert.AreEqual(Events(Six().Cache(), true), Events(Six().Cache(7), true));
            Assert.AreEqual("3 4 P@5 5 6 7 8 P@inf", Events(TwoBatches().Where(v => v > 2).Cache(), true));
            Assert.AreEqual(Events(TwoBatches().Where(v => v > 2).Cache(), true), Events(TwoBatches().Where(v => v > 2).Cache(6), true));
            Assert.AreEqual(Events(TwoBatches().Where(v => v > 2).Cache(), true), Events(TwoBatches().Where(v => v > 2).Cache(7), true));
        }

        // Punctuations after the cut are stored, in the cut batch and in later batches.
        [TestMethod, TestCategory("Gated")]
        public void PunctuationsAfterTheCutAreStored()
        {
            Assert.AreEqual("1 2 3 4 5 P@inf", Events(Six().Cache(5), true));
            Assert.AreEqual("1 2 3 P@5 P@inf", Events(TwoBatches().Cache(3), true));
        }

        // After the cut, a batch keeps only its punctuations: the later batch of the two stores one row.
        [TestMethod, TestCategory("Gated")]
        public void AfterTheCutABatchKeepsOnlyItsPunctuations()
            => Assert.AreEqual("1 2 3 P@5 | P@inf", Stored(TwoBatches().Cache(3), bits: false, upTo: long.MaxValue));

        // A cut batch holds no row an earlier operator dropped: 1 and 2 are not copied. Shown: the rows up to time 6.
        [TestMethod, TestCategory("Gated")]
        public void ACutBatchHoldsNoDroppedRow()
            => Assert.AreEqual("3 4", Stored(Separate().Where(v => v > 2).Cache(2), bits: false, upTo: 6));

        // Control: with no limit the batch is stored as it came, with its dropped rows.
        [TestMethod, TestCategory("Gated")]
        public void NoLimitKeepsTheDroppedRowsOfABatch()
            => Assert.AreEqual("-1 -2 3 4 5 6", Stored(Separate().Where(v => v > 2).Cache(), bits: false, upTo: 6));

        // After the limit is used up, a batch whose data rows were all dropped keeps only its punctuations: the later
        // batch of the two stores none of 5 to 8. Shown: the rows up to time 8 (the end punctuation is not shown).
        [TestMethod, TestCategory("Gated")]
        public void AfterTheLimitABatchKeepsNoDroppedRow()
            => Assert.AreEqual("1 2 3 4 P@5", Stored(TwoBatches().Where(v => v <= 4).Cache(4), bits: false, upTo: 8));

        // Control: with no limit the later batch is stored as it came, with its dropped rows.
        [TestMethod, TestCategory("Gated")]
        public void NoLimitKeepsADroppedBatch()
            => Assert.AreEqual("1 2 3 4 P@5 | -5 -6 -7 -8", Stored(TwoBatches().Where(v => v <= 4).Cache(), bits: false, upTo: 8));

        // On a partitioned stream, every partition punctuation and low watermark is stored with its own key and hash.
        // Shown: the stored rows that are marked as punctuations or low watermarks, as partition@time#hash.
        [TestMethod, TestCategory("Gated")]
        public void PartitionPunctuationsKeepTheirKeyAndHash()
            => Assert.AreEqual("P1@2#1 P2@4#2 W@5#0 W@inf#0", ControlRows(Partitioned().Cache(3)));

        // Controls: no limit stores every event and punctuation, the dropped rows staying dropped.
        [TestMethod, TestCategory("Gated")]
        public void NoLimitStoresEverything()
        {
            Assert.AreEqual("3 4 5 6 P@inf", Events(Separate().Where(v => v > 2).Cache(), true));
            Assert.AreEqual("1 2 3 4 P@5 5 6 7 8 P@inf", Events(TwoBatches().Cache(), true));
            Assert.AreEqual("1 2 P@3 3 4 5 6 P@inf", Events(InlinePunctuation().Cache(), true));
        }

        // Cache(limit, inferProperties: true) where the limit cuts a batch: the cut's kept rows hold a punctuation, which
        // keeps its bit, so inference skips it and finds the one-tick duration Cache() finds.
        [TestMethod, TestCategory("Gated")]
        public void InferredPropertiesWithAKeptPunctuationInTheCut()
        {
            Inferred("True 1", InlinePunctuation, 3);
            Inferred("True 1", InlinePunctuation, 4);
        }

        // A three-tick row the Where dropped: Cache(3) cuts the batch and does not copy it, and Cache(4) keeps the
        // batch whole, the row with its bit. Either way inference skips it.
        [TestMethod, TestCategory("Gated")]
        public void InferredPropertiesWithADroppedRowInTheCut()
        {
            Inferred("True 1", RemovedRow, 3);
            Inferred("True 1", RemovedRow, 4);
        }

        // Control: the same two inputs with no limit.
        [TestMethod, TestCategory("Gated")]
        public void InferredPropertiesWithNoLimit()
        {
            Inferred("True 1", InlinePunctuation, 0);
            Inferred("True 1", RemovedRow, 0);
        }

        // Control: the cut's kept rows are data rows only. The end punctuation, stored after the cut, keeps its bit.
        [TestMethod, TestCategory("Gated")]
        public void InferredPropertiesWithOnlyDataInTheCut() => Inferred("True 1", Separate, 3);

        // The values 1 to 6, each an interval of one tick, with a Union after the ingress.
        private static IStreamable<Empty, int> Separate() =>
            Enumerable.Range(1, 6).Select(v => StreamEvent.CreateInterval(v, v + 1, v))
                .ToObservable().ToStreamable()
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable());

        // 1 to 4, a punctuation at 5, then 5 to 8: two batches.
        private static IStreamable<Empty, int> TwoBatches() =>
            Enumerable.Range(1, 4).Select(v => StreamEvent.CreateInterval(v, v + 1, v))
                .Append(StreamEvent.CreatePunctuation<int>(5))
                .Concat(Enumerable.Range(5, 4).Select(v => StreamEvent.CreateInterval(v, v + 1, v)))
                .ToObservable().ToStreamable()
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable());

        // 1 and 2, a punctuation at 3, then 3 to 6, in one batch: the ingress does not flush on the punctuation.
        private static IStreamable<Empty, int> InlinePunctuation() =>
            Enumerable.Range(1, 2).Select(v => StreamEvent.CreateInterval(v, v + 1, v))
                .Append(StreamEvent.CreatePunctuation<int>(3))
                .Concat(Enumerable.Range(3, 4).Select(v => StreamEvent.CreateInterval(v, v + 1, v)))
                .ToObservable().ToStreamable(flushPolicy: FlushPolicy.None)
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable());

        // One-tick intervals at 1 to 4 and the three-tick [2,5) = 99 in one batch; the Where drops [2,5) in place.
        private static IStreamable<Empty, int> RemovedRow() =>
            new[]
            {
                StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2), StreamEvent.CreateInterval(2, 5, 99),
                StreamEvent.CreateInterval(3, 4, 3), StreamEvent.CreateInterval(4, 5, 4),
            }.ToObservable().ToStreamable(flushPolicy: FlushPolicy.None, onCompletedPolicy: OnCompletedPolicy.EndOfStream)
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable(onCompletedPolicy: OnCompletedPolicy.EndOfStream))
                .Where(v => v != 99);

        // Six one-tick events and the end punctuation, in one batch, with no Union.
        private static IStreamable<Empty, int> Six() =>
            Enumerable.Range(1, 6).Select(v => StreamEvent.CreateInterval(v, v + 1, v)).ToObservable().ToStreamable();

        // Start and end edges of 1, 2 and 3; AlterEventDuration(5) turns each start into an interval and drops each end.
        private static IStreamable<Empty, int> Edges() =>
            new[]
            {
                StreamEvent.CreateStart(1, 1), StreamEvent.CreateEnd(2, 1, 1),
                StreamEvent.CreateStart(3, 2), StreamEvent.CreateEnd(4, 3, 2),
                StreamEvent.CreateStart(5, 3), StreamEvent.CreateEnd(6, 5, 3),
            }.ToObservable().ToStreamable()
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable());

        // Two partitions with their punctuations and two low watermarks, in one batch.
        private static IStreamable<PartitionKey<int>, int> Partitioned() =>
            new[]
            {
                PartitionedStreamEvent.CreateInterval(1, 1, 2, 1), PartitionedStreamEvent.CreateInterval(2, 1, 3, 2),
                PartitionedStreamEvent.CreatePunctuation<int, int>(1, 2),
                PartitionedStreamEvent.CreateInterval(1, 2, 3, 3), PartitionedStreamEvent.CreateInterval(2, 3, 4, 4),
                PartitionedStreamEvent.CreatePunctuation<int, int>(2, 4),
                PartitionedStreamEvent.CreateLowWatermark<int, int>(5),
                PartitionedStreamEvent.CreateInterval(1, 5, 6, 5), PartitionedStreamEvent.CreateInterval(2, 6, 7, 6),
            }.ToObservable().ToStreamable(flushPolicy: PartitionedFlushPolicy.None);

        private static string Time(long t) => t == StreamEvent.InfinitySyncTime ? "inf" : t.ToString();

        // Each helper that takes a cache frees it when done.
        private static string Data(StreamCache<Empty, int> cache)
        {
            using (cache) return string.Join(" ", cache.ToStreamEventObservable().Where(e => e.IsData).ToEnumerable().Select(e => e.Payload));
        }

        private static string Events(StreamCache<Empty, int> cache, bool punctuations)
        {
            using (cache) return Events<int>(cache, punctuations);
        }

        private static string CountOf(StreamCache<Empty, int> cache)
        {
            using (cache) return Events(cache.Count(), true);
        }

        // Events as "v" for a one-tick interval at v, "v[s,e)" for another interval, "v[s," for a start edge,
        // "end v[s,e)" for an end edge and "P@t" for a punctuation.
        private static string Events<T>(IStreamable<Empty, T> s, bool punctuations)
            => string.Join(" ", s.ToStreamEventObservable().ToEnumerable().Where(e => punctuations || e.IsData).Select(e =>
                e.IsPunctuation ? "P@" + Time(e.StartTime)
                : e.IsInterval ? (e.EndTime == e.StartTime + 1 && e.Payload.ToString() == e.StartTime.ToString() ? $"{e.Payload}" : $"{e.Payload}[{e.StartTime},{e.EndTime})")
                : e.IsStart ? $"{e.Payload}[{e.StartTime},"
                : $"end {e.Payload}[{e.StartTime},{e.EndTime})"));

        // The cache's stored batches, row by row up to time upTo: "v" for an event, "-v" for a dropped row, "P@t" for a
        // punctuation and "W@t" for a low watermark; with bits, a punctuation or low watermark row whose bit is clear
        // ends in "!".
        private static string Stored(StreamCache<Empty, int> cache, bool bits, long upTo)
        {
            using var owned = cache;
            var batches = cache.ToStreamMessageObservable().ToEnumerable().ToArray();
            string Row(StreamMessage<Empty, int> b, int i)
            {
                var dropped = (b.bitvector.col[i >> 6] & (1L << (i & 0x3f))) != 0;
                var control = b.vother.col[i] == StreamEvent.PunctuationOtherTime ? "P@" : b.vother.col[i] == PartitionedStreamEvent.LowWatermarkOtherTime ? "W@" : null;
                return control != null ? control + Time(b.vsync.col[i]) + (bits && !dropped ? "!" : string.Empty)
                    : (dropped ? "-" : string.Empty) + b[i];
            }

            var text = string.Join(" | ", batches
                .Select(b => string.Join(" ", Enumerable.Range(0, b.Count).Where(i => b.vsync.col[i] <= upTo).Select(i => Row(b, i))))
                .Where(t => t.Length > 0));
            foreach (var b in batches) b.Free();
            return text;
        }

        // The stored rows marked as punctuations or low watermarks, as partition@time#hash ("W@time#hash").
        private static string ControlRows(StreamCache<PartitionKey<int>, int> cache)
        {
            using var owned = cache;
            var batches = cache.ToStreamMessageObservable().ToEnumerable().ToArray();
            var rows = batches.SelectMany(b => Enumerable.Range(0, b.Count)
                .Where(i => (b.bitvector.col[i >> 6] & (1L << (i & 0x3f))) != 0)
                .Select(i => b.vother.col[i] == PartitionedStreamEvent.PunctuationOtherTime
                    ? $"P{b.key.col[i].Key}@{Time(b.vsync.col[i])}#{b.hash.col[i]}"
                    : b.vother.col[i] == PartitionedStreamEvent.LowWatermarkOtherTime ? $"W@{Time(b.vsync.col[i])}#{b.hash.col[i]}"
                    : $"-{b[i]}")).ToArray();
            foreach (var b in batches) b.Free();
            return string.Join(" ", rows);
        }

        // Asserts the properties Cache(limit, inferProperties: true) reports, as "IsConstantDuration
        // ConstantDurationLength", that the cache runs in this class's mode, and that nothing fell back to row mode.
        private void Inferred(string expected, Func<IStreamable<Empty, int>> input, ulong limit)
        {
            var label = limit == 0 ? "Cache()" : $"Cache({limit})";
            var saved = Config.RowModeReporter;
            var reports = new ConcurrentQueue<RowModeReport>();
            Config.RowModeReporter = reports.Enqueue;
            try
            {
                using var cache = input().Cache(limit, inferProperties: true);
                Assert.AreEqual(this.columnar, cache.Properties.IsColumnar, label);
                var p = cache.Properties;
                Assert.AreEqual(expected, p.IsConstantDuration + " " + (p.ConstantDurationLength?.ToString() ?? "null"), label);
            }
            finally
            {
                Config.RowModeReporter = saved;
            }

            Assert.AreEqual(string.Empty, string.Join("; ", reports), label);
        }
    }

    [TestClass]
    public class CacheLimitTestsRow : CacheLimitTestsBase
    {
        public CacheLimitTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class CacheLimitTestsColumnar : CacheLimitTestsBase
    {
        public CacheLimitTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class CacheLimitTestsColumnarStrict : CacheLimitTestsBase
    {
        public CacheLimitTestsColumnarStrict() : base(true, true) { }
    }

    // Cache(limit) with Config.UseMultiString, as MultiStringTests sets it: in columnar mode a string field is then a
    // MultiString column, which a Select after a Union writes for data rows only. A punctuation after the batch's last
    // data row has no string. Each test gives the same result in row, columnar and strict columnar mode.
    public abstract class CacheLimitMultiStringTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private readonly bool columnar;

        internal CacheLimitMultiStringTestsBase(bool columnar, bool strict) : base(new ConfigModifier()
            .ForceRowBasedExecution(!columnar)
            .DontFallBackToRowBasedExecution(strict)
            .UseMultiString(true)
            .MultiStringTransforms(Config.CodegenOptions.MultiStringFlags.Wrappers | Config.CodegenOptions.MultiStringFlags.VectorOperations))
            => this.columnar = columnar;

        // Cache(3) keeps 1, 2, the punctuation at 3, 3 and the end punctuation, and copies the payload of data rows only.
        // The pools first hand out arrays with old values, so reading the end punctuation's string would read an old
        // start and length (ArgumentOutOfRangeException). Shown: the stored rows' times, "P@t" for a punctuation.
        [TestMethod, TestCategory("Gated")]
        public void AKeptPunctuationsPayloadIsNotRead()
        {
            FillIntAndShortPools();
            using var cache = SelectedAfterAUnion().Cache(3);
            Assert.AreEqual("1 2 P@3 3 P@inf", Times(cache));
        }

        // Control: with no limit the batch is stored as it came.
        [TestMethod, TestCategory("Gated")]
        public void NoLimitStoresTheSelectedBatchAsItCame()
        {
            FillIntAndShortPools();
            using var cache = SelectedAfterAUnion().Cache();
            Assert.AreEqual("1 2 P@3 3 4 P@inf", Times(cache));
        }

        // Cache(2) with two rows to a batch: the first batch fits, and the end punctuation's batch, after the limit, is
        // rebuilt. Replaying the cache clones each stored batch.
        [TestMethod, TestCategory("Gated")]
        public void ABatchRebuiltAfterTheLimitReplays()
        {
            using (new ConfigModifier().DataBatchSize(2).Modify())
            {
                using var cache = TwoNamed().Cache(2);
                Assert.AreEqual("n1 n2 P@inf", Replayed(cache));
            }
        }

        // Control: with no limit both batches are stored as they came.
        [TestMethod, TestCategory("Gated")]
        public void NoLimitReplaysTwoBatches()
        {
            using (new ConfigModifier().DataBatchSize(2).Modify())
            {
                using var cache = TwoNamed().Cache();
                Assert.AreEqual("n1 n2 P@inf", Replayed(cache));
            }
        }

        // Cache(3) cuts the one batch and rebuilds it; replaying the cache clones the rebuilt batch.
        [TestMethod, TestCategory("Gated")]
        public void ACutBatchReplays()
        {
            using var cache = FiveNamedWithAPunctuation().Cache(3);
            Assert.AreEqual("n1 n2 P@3 n3 P@inf", Replayed(cache));
        }

        // Control: with no limit the batch is stored as it came.
        [TestMethod, TestCategory("Gated")]
        public void NoLimitReplaysTheBatch()
        {
            using var cache = FiveNamedWithAPunctuation().Cache();
            Assert.AreEqual("n1 n2 P@3 n3 n4 n5 P@inf", Replayed(cache));
        }

        // 1 and 2, a punctuation at 3, then 3 and 4, in one batch; a Select after a Union adds the string.
        private static IStreamable<Empty, Named> SelectedAfterAUnion() =>
            new[]
            {
                StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2), StreamEvent.CreatePunctuation<int>(3),
                StreamEvent.CreateInterval(3, 4, 3), StreamEvent.CreateInterval(4, 5, 4),
            }.ToObservable().ToStreamable(flushPolicy: FlushPolicy.None)
                .Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable())
                .Select(v => new Named { Value = v, Name = "n" + v.ToString() });

        // Two one-tick events with strings, n1 and n2.
        private static IStreamable<Empty, Named> TwoNamed() =>
            new[] { StreamEvent.CreateInterval(1, 2, N(1)), StreamEvent.CreateInterval(2, 3, N(2)) }.ToObservable().ToStreamable();

        // n1 and n2, a punctuation at 3, then n3 to n5, in one batch.
        private static IStreamable<Empty, Named> FiveNamedWithAPunctuation() =>
            new[]
            {
                StreamEvent.CreateInterval(1, 2, N(1)), StreamEvent.CreateInterval(2, 3, N(2)), StreamEvent.CreatePunctuation<Named>(3),
                StreamEvent.CreateInterval(3, 4, N(3)), StreamEvent.CreateInterval(4, 5, N(4)), StreamEvent.CreateInterval(5, 6, N(5)),
            }.ToObservable().ToStreamable(flushPolicy: FlushPolicy.None);

        private static Named N(int v) => new Named { Value = v, Name = "n" + v.ToString() };

        private static string Time(long t) => t == StreamEvent.InfinitySyncTime ? "inf" : t.ToString();

        // Fills the next 64 arrays the int and short pools hand out (old values stay in a pooled array).
        private static void FillIntAndShortPools()
        {
            var ints = Enumerable.Range(0, 64).Select(_ =>
            {
                MemoryManager.GetColumnPool<int>().Get(out var c);
                Array.Fill(c.col, 1 << 28);
                return c;
            }).ToArray();
            var shorts = Enumerable.Range(0, 64).Select(_ =>
            {
                MemoryManager.GetColumnPool<short>().Get(out var c);
                Array.Fill(c.col, (short)1000);
                return c;
            }).ToArray();
            foreach (var c in ints) c.Return();
            foreach (var c in shorts) c.Return();
        }

        // The cache replayed, after checking it runs in this class's mode: each event's string, "P@t" for a punctuation.
        private string Replayed(StreamCache<Empty, Named> cache)
        {
            Assert.AreEqual(this.columnar, cache.Properties.IsColumnar);
            return string.Join(" ", cache.ToStreamEventObservable().ToEnumerable()
                .Select(e => e.IsPunctuation ? "P@" + Time(e.StartTime) : e.Payload.Name));
        }

        // The stored batches' rows as times, without reading a payload (row mode has the same time columns), after
        // checking the cache runs in this class's mode: "t" for a data row, "P@t" for a punctuation.
        private string Times<T>(StreamCache<Empty, T> cache)
        {
            Assert.AreEqual(this.columnar, cache.Properties.IsColumnar);
            return string.Join(" ", cache.messages.Where(m => m.Kind == MessageKind.DataBatch).SelectMany(m => Enumerable.Range(0, m.Message.Count)
                .Select(i => m.Message.vother.col[i] == StreamEvent.PunctuationOtherTime
                    ? "P@" + Time(m.Message.vsync.col[i])
                    : m.Message.vsync.col[i].ToString())));
        }

        public struct Named
        {
            public int Value;
            public string Name;
        }
    }

    [TestClass]
    public class CacheLimitMultiStringTestsRow : CacheLimitMultiStringTestsBase
    {
        public CacheLimitMultiStringTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class CacheLimitMultiStringTestsColumnar : CacheLimitMultiStringTestsBase
    {
        public CacheLimitMultiStringTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class CacheLimitMultiStringTestsColumnarStrict : CacheLimitMultiStringTestsBase
    {
        public CacheLimitMultiStringTestsColumnarStrict() : base(true, true) { }
    }
}
