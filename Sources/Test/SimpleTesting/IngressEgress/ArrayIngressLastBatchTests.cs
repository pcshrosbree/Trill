// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Internal;
using Microsoft.StreamProcessing.Internal.Collections;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct LastBatchRow
    {
        public int A;
        public long B;
    }

    // Keyless rows need hash 0; partitioned rows must keep their partition hash. Pooled batches can hold old hashes.
    public abstract class ArrayIngressLastBatchTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public enum Route
        {
            StreamEvent,
            Interval,
            Start,
            PartitionedStreamEvent,
            PartitionedInterval,
            PartitionedStart,
            AtemporalWallClock,
            AtemporalSequence,
        }

        public enum Send
        {
            FullBatch,
            Punctuation,
            Flush,
            Completion,
        }

        // Seven rows, A = i % 3. Intervals last 35 from 10i, so those with the same A overlap.
        private static readonly LastBatchRow[] Rows = Enumerable.Range(0, 7).Select(i => new LastBatchRow { A = i % 3, B = i }).ToArray();

        internal ArrayIngressLastBatchTestsBase(ConfigModifier modifier) : base(modifier) { }

        // Each case checks only the rows of batches sent one way.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.StreamEvent, Send.FullBatch)]
        [DataRow(Route.StreamEvent, Send.Punctuation)]
        [DataRow(Route.StreamEvent, Send.Flush)]
        [DataRow(Route.StreamEvent, Send.Completion)]
        [DataRow(Route.Interval, Send.FullBatch)]
        [DataRow(Route.Interval, Send.Flush)]
        [DataRow(Route.Interval, Send.Completion)]
        [DataRow(Route.Start, Send.FullBatch)]
        [DataRow(Route.Start, Send.Flush)]
        [DataRow(Route.Start, Send.Completion)]
        [DataRow(Route.PartitionedStreamEvent, Send.FullBatch)]
        [DataRow(Route.PartitionedStreamEvent, Send.Flush)]
        [DataRow(Route.PartitionedStreamEvent, Send.Completion)]
        [DataRow(Route.PartitionedInterval, Send.FullBatch)]
        [DataRow(Route.PartitionedInterval, Send.Flush)]
        [DataRow(Route.PartitionedInterval, Send.Completion)]
        [DataRow(Route.PartitionedStart, Send.FullBatch)]
        [DataRow(Route.PartitionedStart, Send.Flush)]
        [DataRow(Route.PartitionedStart, Send.Completion)]
        [DataRow(Route.AtemporalWallClock, Send.FullBatch)]
        [DataRow(Route.AtemporalWallClock, Send.Flush)]
        [DataRow(Route.AtemporalWallClock, Send.Completion)]
        [DataRow(Route.AtemporalSequence, Send.FullBatch)]
        [DataRow(Route.AtemporalSequence, Send.Punctuation)]
        [DataRow(Route.AtemporalSequence, Send.Flush)]
        [DataRow(Route.AtemporalSequence, Send.Completion)]
        public void EveryRowCarriesTheHashOfItsKey(Route route, Send send)
        {
            // With batch size 4, the first four rows make a full batch; otherwise no batch fills.
            using (new ConfigModifier().DataBatchSize(send == Send.FullBatch ? 4 : Config.DataBatchSize).Modify())
            {
                var punctuate = send == Send.Punctuation;
                var container = send == Send.Flush ? new QueryContainer() : null;
                List<string> got;
                List<string> expected;
                if (IsPartitioned(route))
                {
                    // The hash ordinary ingress gives each partition; two hashes for one partition would throw here.
                    var hashes = Sent(PartitionedInput(route, ordinary: true, null), null, null)
                        .Select(r => (partition: r.Substring(0, r.IndexOf(':')), hash: r.Substring(r.IndexOf('#') + 1)))
                        .Distinct().ToDictionary(p => p.partition, p => p.hash);
                    DirtyHashColumns();
                    got = Sent(PartitionedInput(route, ordinary: false, container), container, send);
                    expected = got.Select(r => r.Substring(0, r.IndexOf('#') + 1) + hashes[r.Substring(0, r.IndexOf(':'))]).ToList();
                }
                else
                {
                    DirtyHashColumns();
                    var input = route == Route.AtemporalWallClock || route == Route.AtemporalSequence
                        ? AtemporalInput(route, container, punctuate)
                        : TemporalInput(route, ordinary: false, container, punctuate);
                    got = Sent(input, container, send);
                    expected = got.Select(r => r.Substring(0, r.IndexOf('#') + 1) + "0").ToList();
                }

                // A full batch holds the first four rows; the StreamEvent punctuation follows three rows, and sequence
                // ingress punctuates after the third and sixth; a flush or completion sends all seven.
                var rows = send == Send.FullBatch ? 4 : send != Send.Punctuation ? Rows.Length : route == Route.StreamEvent ? 3 : 6;
                Assert.AreEqual(rows, got.Count, $"data rows sent by {send}");
                AssertSame(expected, got);
            }
        }

        // A flush of the query container sends each ingress's batch, however few rows it holds. Wall-clock ingress
        // is left out: its join gives no rows at a flush, with ordinary ingress too.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.StreamEvent)]
        [DataRow(Route.Interval)]
        [DataRow(Route.PartitionedStreamEvent)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalSequence)]
        public void JoinMatchesEveryRowAfterAFlush(Route route)
        {
            switch (route)
            {
                case Route.StreamEvent:
                case Route.Interval:
                    {
                        var expected = Join(c => TemporalInput(route, ordinary: true, c, false));
                        AssertSame(expected, Join(c => TemporalInput(route, ordinary: false, c, false), dirty: true));
                        break;
                    }

                case Route.PartitionedStreamEvent:
                case Route.PartitionedInterval:
                    {
                        var expected = Join(c => PartitionedInput(route, ordinary: true, c));
                        AssertSame(expected, Join(c => PartitionedInput(route, ordinary: false, c), dirty: true));
                        break;
                    }

                default:
                    {
                        // Atemporal ingress chooses the times, so only the joined payloads are compared: every pair
                        // of rows that share A, once each.
                        var expected = (from a in Rows from b in Rows where a.A == b.A select $"{Joined(a, b).A}/{Joined(a, b).B}")
                            .OrderBy(s => s, StringComparer.Ordinal).ToList();
                        var got = Join(c => AtemporalInput(route, c, false), dirty: true)
                            .Select(s => s.Substring(s.IndexOf(':') + 1)).OrderBy(s => s, StringComparer.Ordinal).ToList();
                        AssertSame(expected, got);
                        break;
                    }
            }
        }

        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.PartitionedStreamEvent, 0)]
        [DataRow(Route.PartitionedStreamEvent, 4)]
        [DataRow(Route.PartitionedInterval, 0)]
        [DataRow(Route.PartitionedInterval, 4)]
        [DataRow(Route.PartitionedStart, 0)]
        [DataRow(Route.PartitionedStart, 4)]
        public void GroupedCountOverPartitionedArrayIngressGivesTheRowsOfOrdinaryIngress(Route route, int batchSize)
        {
            using (new ConfigModifier().DataBatchSize(batchSize == 0 ? Config.DataBatchSize : batchSize).Modify())
            {
                List<string> Count(bool ordinary)
                {
                    var (input, push, complete) = PartitionedInput(route, ordinary, null);
                    var counts = input.GroupAggregate(p => p.A, w => w.Count(), (g, c) => new LastBatchRow { A = g.Key, B = (long)c });
                    return Collect(counts.ToStreamEventObservable().Where(e => e.IsData).Select(e => $"{e.PartitionKey}|{e.StartTime}-{e.EndTime}:{e.Payload.A}/{e.Payload.B}"), null, push, complete);
                }

                AssertSame(Count(ordinary: true), Count(ordinary: false));
            }
        }

        private static bool IsPartitioned(Route route)
            => route == Route.PartitionedStreamEvent || route == Route.PartitionedInterval || route == Route.PartitionedStart;

        private static void AssertSame(List<string> expected, List<string> got)
            => CollectionAssert.AreEqual(expected, got, $"expected [{string.Join(" ", expected)}] got [{string.Join(" ", got)}]");

        // The join's result, for the expected rows; the queries write it inline so that it compiles into generated code.
        private static LastBatchRow Joined(LastBatchRow a, LastBatchRow b) => new LastBatchRow { A = a.A, B = (a.B * 100) + b.B };

        // Takes more hash columns from each pool than these tests return to it, fills each with values no key gives,
        // and returns them, so every column the pool hands out next holds them. The values differ from column to
        // column, so that the two inputs of a join do not hold the same ones.
        private static void DirtyHashColumns()
        {
            foreach (var columnar in new[] { false, true })
            {
                Dirty(MemoryManager.GetMemoryPool<Empty, LastBatchRow>(columnar));
                Dirty(MemoryManager.GetMemoryPool<PartitionKey<int>, LastBatchRow>(columnar));
            }
        }

        private static void Dirty<TKey>(MemoryPool<TKey, LastBatchRow> pool)
        {
            var columns = new List<ColumnBatch<int>>();
            for (int i = 0; i < 32; i++)
            {
                pool.Get(out ColumnBatch<int> column);
                for (int j = 0; j < column.col.Length; j++) column.col[j] = 0x5EED + (i * 7919) + j;
                columns.Add(column);
            }

            foreach (var column in columns) column.Return();
        }

        // Each data row of the batches sent one way (all batches if send is null), as "partition:A#hash", in the
        // order sent. Full batches and punctuations are sent while the rows are pushed.
        private static List<string> Sent<TKey>((IStreamable<TKey, LastBatchRow>, Action, Action) input, QueryContainer container, Send? send)
        {
            var (stream, push, complete) = input;
            var phase = Send.Completion;
            var rows = new List<string>();
            var batches = container == null ? stream.ToStreamMessageObservable() : container.RegisterOutputAsStreamMessages(stream);
            using (batches.Subscribe(batch =>
            {
                for (int i = 0; i < batch.Count; i++)
                {
                    if ((batch.bitvector.col[i >> 6] & (1L << (i & 0x3f))) != 0) continue;
                    var partition = batch.key.col[i] is PartitionKey<int> p ? p.Key.ToString() : "-";
                    if (send == null || send == phase) rows.Add($"{partition}:{batch[i].A}#{batch.hash.col[i]}");
                }

                batch.Free();
            }))
            {
                var process = container?.Restore();
                phase = send == Send.Punctuation ? Send.Punctuation : Send.FullBatch;
                push();
                if (process != null)
                {
                    phase = Send.Flush;
                    process.Flush();
                }

                phase = Send.Completion;
                complete();
            }

            return rows;
        }

        // Both inputs of the join are registered in one container; with dirty, the right input is created after
        // the pools hold the other hash values.
        private static List<string> Join<TKey>(Func<QueryContainer, (IStreamable<TKey, LastBatchRow>, Action, Action)> input, bool dirty = false)
        {
            var container = new QueryContainer();
            var (left, pushLeft, completeLeft) = input(container);
            if (dirty) DirtyHashColumns();
            var (right, pushRight, completeRight) = input(container);
            var query = left.Join(right, a => a.A, b => b.A, (a, b) => new LastBatchRow { A = a.A, B = (a.B * 100) + b.B });
            IObservable<string> rows = typeof(TKey) == typeof(Empty)
                ? container.RegisterOutput((IStreamable<Empty, LastBatchRow>)(object)query).Where(e => e.IsData).Select(e => $"{e.StartTime}-{e.EndTime}:{e.Payload.A}/{e.Payload.B}")
                : container.RegisterOutput((IStreamable<PartitionKey<int>, LastBatchRow>)(object)query).Where(e => e.IsData).Select(e => $"{e.PartitionKey}|{e.StartTime}-{e.EndTime}:{e.Payload.A}/{e.Payload.B}");
            return Collect(rows, container, () => { pushLeft(); pushRight(); }, () => { completeLeft(); completeRight(); });
        }

        // With a container, the input is registered in it; without one, it is a plain streamable. With punctuate,
        // the StreamEvent route has a punctuation after its third row.
        private static (IStreamable<Empty, LastBatchRow>, Action, Action) TemporalInput(Route route, bool ordinary, QueryContainer container, bool punctuate)
        {
            var events = Rows.Select(p => route == Route.Start
                ? StreamEvent.CreateStart(p.B * 10, p)
                : StreamEvent.CreateInterval(p.B * 10, (p.B * 10) + 35, p)).ToList();
            if (punctuate) events.Insert(3, StreamEvent.CreatePunctuation<LastBatchRow>(25));
            if (ordinary)
            {
                var subject = new Subject<StreamEvent<LastBatchRow>>();
                return (container == null ? subject.ToStreamable() : container.RegisterInput(subject),
                    () => { foreach (var e in events) subject.OnNext(e); },
                    subject.OnCompleted);
            }

            if (route == Route.StreamEvent)
            {
                var subject = new Subject<ArraySegment<StreamEvent<LastBatchRow>>>();
                return (container == null ? subject.ToStreamable() : container.RegisterInput(subject),
                    () => subject.OnNext(new ArraySegment<StreamEvent<LastBatchRow>>(events.ToArray())),
                    subject.OnCompleted);
            }

            var rows = new Subject<ArraySegment<LastBatchRow>>();
            var stream = route == Route.Start
                ? (container == null
                    ? rows.ToTemporalArrayStreamable(p => p.B * 10)
                    : container.RegisterTemporalArrayInput(rows, p => p.B * 10))
                : (container == null
                    ? rows.ToTemporalArrayStreamable(p => p.B * 10, p => (p.B * 10) + 35)
                    : container.RegisterTemporalArrayInput(rows, p => p.B * 10, p => (p.B * 10) + 35));
            return (stream, () => rows.OnNext(new ArraySegment<LastBatchRow>(Rows)), rows.OnCompleted);
        }

        private static (IStreamable<PartitionKey<int>, LastBatchRow>, Action, Action) PartitionedInput(Route route, bool ordinary, QueryContainer container)
        {
            var events = Rows.Select(p => route == Route.PartitionedStart
                ? PartitionedStreamEvent.CreateStart(p.A % 2, p.B * 10, p)
                : PartitionedStreamEvent.CreateInterval(p.A % 2, p.B * 10, (p.B * 10) + 35, p)).ToArray();
            if (ordinary)
            {
                var subject = new Subject<PartitionedStreamEvent<int, LastBatchRow>>();
                return (container == null ? subject.ToStreamable() : container.RegisterInput(subject),
                    () => { foreach (var e in events) subject.OnNext(e); },
                    subject.OnCompleted);
            }

            if (route == Route.PartitionedStreamEvent)
            {
                var subject = new Subject<ArraySegment<PartitionedStreamEvent<int, LastBatchRow>>>();
                return (container == null ? subject.ToStreamable() : container.RegisterInput(subject),
                    () => subject.OnNext(new ArraySegment<PartitionedStreamEvent<int, LastBatchRow>>(events)),
                    subject.OnCompleted);
            }

            var rows = new Subject<ArraySegment<LastBatchRow>>();
            var stream = route == Route.PartitionedStart
                ? (container == null
                    ? rows.ToPartitionedArrayStreamable(p => p.A % 2, p => p.B * 10)
                    : container.RegisterPartitionedArrayInput(rows, p => p.A % 2, p => p.B * 10))
                : (container == null
                    ? rows.ToPartitionedArrayStreamable(p => p.A % 2, p => p.B * 10, p => (p.B * 10) + 35)
                    : container.RegisterPartitionedArrayInput(rows, p => p.A % 2, p => p.B * 10, p => (p.B * 10) + 35));
            return (stream, () => rows.OnNext(new ArraySegment<LastBatchRow>(Rows)), rows.OnCompleted);
        }

        // With punctuate, sequence ingress punctuates after every third row.
        private static (IStreamable<Empty, LastBatchRow>, Action, Action) AtemporalInput(Route route, QueryContainer container, bool punctuate)
        {
            var policy = route == Route.AtemporalWallClock ? TimelinePolicy.WallClock() : TimelinePolicy.Sequence(punctuate ? 3 : 100);
            var rows = new Subject<ArraySegment<LastBatchRow>>();
            return (container == null
                    ? rows.ToAtemporalArrayStreamable(policy, OnCompletedPolicy.EndOfStream)
                    : container.RegisterAtemporalArrayInput(rows, policy, OnCompletedPolicy.EndOfStream),
                () => rows.OnNext(new ArraySegment<LastBatchRow>(Rows)),
                rows.OnCompleted);
        }

        // Without a container, the rows are those given by completion. With one, they are those given by its flush.
        private static List<string> Collect(IObservable<string> rows, QueryContainer container, Action push, Action complete)
        {
            var got = new List<string>();
            List<string> taken = null;
            using (rows.Subscribe(r => { lock (got) got.Add(r); }))
            {
                var process = container?.Restore();
                push();
                if (process != null)
                {
                    process.Flush();
                    lock (got) taken = got.OrderBy(s => s, StringComparer.Ordinal).ToList();
                }

                complete();
            }

            return taken ?? got.OrderBy(s => s, StringComparer.Ordinal).ToList();
        }
    }

    [TestClass]
    public class ArrayIngressLastBatchTestsRow : ArrayIngressLastBatchTestsBase
    {
        public ArrayIngressLastBatchTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    // The default settings, where a failed code generation falls back to row mode.
    [TestClass]
    public class ArrayIngressLastBatchTestsColumnarFallback : ArrayIngressLastBatchTestsBase
    {
        public ArrayIngressLastBatchTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }
    }

    [TestClass]
    public class ArrayIngressLastBatchTestsColumnarNoFallback : ArrayIngressLastBatchTestsBase
    {
        public ArrayIngressLastBatchTestsColumnarNoFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }
}
