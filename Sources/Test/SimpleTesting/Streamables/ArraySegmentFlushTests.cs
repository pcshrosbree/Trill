// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct SegmentRow
    {
        public int A;
        public long B;
    }

    // The internal switch Config.ArraySegmentFlush, on the seven public array ingresses (atemporal ingress in both
    // timeline policies). With it on, a segment's rows reach egress at the end of the segment; with it off, ingress
    // sends a batch only when it is full, at a punctuation or at completion, as before.
    public abstract class ArraySegmentFlushTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal ArraySegmentFlushTestsBase(ConfigModifier modifier) : base(modifier) { }

        public enum Route
        {
            StreamEvent,
            TemporalStart,
            TemporalInterval,
            PartitionedStreamEvent,
            PartitionedStart,
            PartitionedInterval,
            AtemporalWallClock,
            AtemporalSequence,
        }

        // The partitioned StreamEvent route is checked at ingress instead (PartitionedEventIngressSendsItsBatchAtTheSegmentEnd):
        // downstream of that ingress, rows do not reach egress at a segment's end, with the switch on or off.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.StreamEvent)]
        [DataRow(Route.TemporalStart)]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.PartitionedStart)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalWallClock)]
        [DataRow(Route.AtemporalSequence)]
        public void SegmentReachesEgressAtItsEndWhenOn(Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true).Modify())
            {
                var h = new Harness(route);
                h.Push(5);
                Assert.AreEqual(5, h.Out.Count, "rows at egress before completion");
                h.Complete();
                Assert.AreEqual(5, h.Out.Count, "rows at egress after completion");
            }
        }

        // At the default row count of 1, a segment of one row is sent at its end: the count is inclusive.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.StreamEvent)]
        [DataRow(Route.TemporalStart)]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.PartitionedStart)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalWallClock)]
        [DataRow(Route.AtemporalSequence)]
        public void AOneRowSegmentReachesEgressAtTheDefaultRowCount(Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true).Modify())
            {
                var h = new Harness(route);
                h.Push(1);
                Assert.AreEqual(1, h.Out.Count, "rows at egress before completion");
                h.Complete();
                Assert.AreEqual(1, h.Out.Count, "rows at egress after completion");
            }
        }

        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.StreamEvent)]
        [DataRow(Route.TemporalStart)]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.PartitionedStreamEvent)]
        [DataRow(Route.PartitionedStart)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalWallClock)]
        [DataRow(Route.AtemporalSequence)]
        public void SegmentWaitsForCompletionWhenOff(Route route)
        {
            var h = new Harness(route);
            h.Push(5);
            Assert.AreEqual(0, h.Out.Count, "rows at egress before completion");
            h.Complete();
            Assert.AreEqual(5, h.Out.Count, "rows at egress after completion");
        }

        // SelectMany builds its own output batch and sends it on only when it is full or a flush reaches it, so this
        // fails if the segment's end sends ingress's batch on without flushing the query. One route per template.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.AtemporalSequence)]
        public void FlushReachesAnOperatorThatHoldsItsOutput(Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true).Modify())
            {
                var h = new Harness(route, s => s.SelectMany(p => Enumerable.Repeat(p, 1)));
                h.Push(5);
                Assert.AreEqual(5, h.Out.Count, "rows at egress before completion");
                h.Complete();
                Assert.AreEqual(5, h.Out.Count);
            }
        }

        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalSequence)]
        public void SmallSegmentsWaitForTheRowCount(Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true, 4).Modify())
            {
                var h = new Harness(route);
                h.Push(2);
                Assert.AreEqual(0, h.Out.Count, "after 2 of 4 rows");
                h.Push(2);
                Assert.AreEqual(4, h.Out.Count, "after 4 of 4 rows");
                h.Complete();
                Assert.AreEqual(4, h.Out.Count);
            }
        }

        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalWallClock)]
        public void ZeroAgeFlushesEveryNonEmptySegment(Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true, 1000, TimeSpan.Zero).Modify())
            {
                var h = new Harness(route);
                h.Push(2);
                Assert.AreEqual(2, h.Out.Count, "after the first segment");
                h.Push(0);
                Assert.AreEqual(2, h.Out.Count, "after an empty segment");
                h.Push(3);
                Assert.AreEqual(5, h.Out.Count, "after the third segment");
                h.Complete();
                Assert.AreEqual(5, h.Out.Count);
            }
        }

        // A full batch sent inside a segment starts the age again: the row left after it is only as old as that send.
        // Rows 1-2 wait 700 ms in an open batch; then rows 3-4 fill it and row 5 starts the next one, which must wait.
        // After another 700 ms, an empty segment's end sends row 5 by its age.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalSequence)]
        public void AFullBatchRestartsTheAge(Route route)
        {
            using (new ConfigModifier().DataBatchSize(4).ArraySegmentFlush(true, 1000, TimeSpan.FromMilliseconds(500)).Modify())
            {
                var h = new Harness(route);
                h.Push(2);
                Assert.AreEqual(0, h.Out.Count, "after the first segment");
                System.Threading.Thread.Sleep(700);
                h.Push(3);
                Assert.AreEqual(4, h.Out.Count, "after the second segment: the full batch only");
                System.Threading.Thread.Sleep(700);
                h.Push(0);
                Assert.AreEqual(5, h.Out.Count, "after an empty segment, once row 5 is older than the age");
                h.Complete();
                Assert.AreEqual(5, h.Out.Count);
            }
        }

        // Batches sent at segment ends and full batches carry the same partition hashes, so a grouped count over a
        // partitioned array ingress does not depend on the switch.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.PartitionedStreamEvent)]
        [DataRow(Route.PartitionedStart)]
        [DataRow(Route.PartitionedInterval)]
        public void PartitionedGroupCountIsTheSameWithTheSwitchOnAndOff(Route route)
        {
            static List<string> Run(Route route)
            {
                var output = new List<string>();
                var next = 0;
                Action<int> push;
                Action complete;
                Func<IStreamable<PartitionKey<int>, SegmentRow>, IDisposable> query = s => s
                    .TumblingWindowLifetime(1000)
                    .GroupAggregate(p => p.A % 3, w => w.Count(), (g, c) => new SegmentRow { A = g.Key, B = (long)c })
                    .ToTemporalObservable((k, start, end, p) => k + ":" + start + ":" + p.A + "=" + p.B)
                    .Subscribe(output.Add);
                if (route == Route.PartitionedStreamEvent)
                {
                    var input = new Subject<ArraySegment<PartitionedStreamEvent<int, SegmentRow>>>();
                    query(input.ToStreamable());
                    push = n =>
                    {
                        var events = new PartitionedStreamEvent<int, SegmentRow>[n];
                        for (var i = 0; i < n; i++, next++) events[i] = PartitionedStreamEvent.CreateInterval(next % 2, next * 10L, (next * 10L) + 1, new SegmentRow { A = next, B = next * 10L });
                        input.OnNext(new ArraySegment<PartitionedStreamEvent<int, SegmentRow>>(events));
                    };
                    complete = input.OnCompleted;
                }
                else
                {
                    var input = new Subject<ArraySegment<SegmentRow>>();
                    query(route == Route.PartitionedStart
                        ? input.ToPartitionedArrayStreamable(p => p.A % 2, p => p.B)
                        : input.ToPartitionedArrayStreamable(p => p.A % 2, p => p.B, p => p.B + 1));
                    push = n => input.OnNext(Payloads(ref next, n));
                    complete = input.OnCompleted;
                }

                var random = new Random(11);
                for (var i = 0; i < 120; i++) push(random.Next(0, 25));
                complete();
                return output.OrderBy(s => s, StringComparer.Ordinal).ToList();
            }

            using (new ConfigModifier().DataBatchSize(16).Modify())
            {
                var off = Run(route);
                List<string> on, rowReference;
                using (new ConfigModifier().ArraySegmentFlush(true).Modify()) on = Run(route);
                using (RowMode()) rowReference = Run(route);
                Assert.IsTrue(off.Count > 50, "rows " + off.Count);
                CollectionAssert.AreEqual(rowReference, off, "this mode against row mode, switch off");
                CollectionAssert.AreEqual(off, on, $"off [{string.Join(" ", off.Take(9))}] on [{string.Join(" ", on.Take(9))}]");
            }
        }

        // Segments of varied sizes, with punctuations or low watermarks inside some of them, and a batch size small
        // enough that full batches are sent inside segments too. The output after completion must not depend on the
        // switch or its settings.
        [TestMethod, TestCategory("Gated")]
        [DataRow(Route.StreamEvent)]
        [DataRow(Route.TemporalStart)]
        [DataRow(Route.TemporalInterval)]
        [DataRow(Route.PartitionedStreamEvent)]
        [DataRow(Route.PartitionedStart)]
        [DataRow(Route.PartitionedInterval)]
        [DataRow(Route.AtemporalWallClock)]
        [DataRow(Route.AtemporalSequence)]
        public void OutputIsTheSameWithTheSwitchOnAndOff(Route route)
        {
            using (new ConfigModifier().DataBatchSize(16).Modify())
            {
                var off = RunVaried(route);
                List<string> onEvery, onCounted, rowReference;
                using (new ConfigModifier().ArraySegmentFlush(true, 1, TimeSpan.Zero).Modify()) onEvery = RunVaried(route);
                using (new ConfigModifier().ArraySegmentFlush(true, 8).Modify()) onCounted = RunVaried(route);
                using (RowMode()) rowReference = RunVaried(route);

                Assert.IsTrue(off.Count > 1000, "rows " + off.Count);
                CollectionAssert.AreEqual(rowReference, off, "this mode against row mode, switch off");
                CollectionAssert.AreEqual(off, onEvery, "flush at every segment");
                CollectionAssert.AreEqual(off, onCounted, "flush at 8 rows");
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void OutputOfAWindowedCountIsTheSameWithTheSwitchOnAndOff()
        {
            static List<string> Run()
            {
                var h = new Harness(Route.TemporalInterval, s => s.TumblingWindowLifetime(50).Count().Select(c => new SegmentRow { A = (int)c }));
                foreach (var size in new[] { 3, 7, 1, 12, 5, 9, 2 }) h.Push(size);
                h.Complete();
                return h.Out;
            }

            var off = Run();
            List<string> on;
            using (new ConfigModifier().ArraySegmentFlush(true).Modify()) on = Run();
            Assert.IsTrue(off.Count > 0);
            CollectionAssert.AreEqual(off, on);
        }

        // A punctuation inside a segment still flushes what came before it, and the switch adds nothing when the
        // rows after it are below the row count.
        [TestMethod, TestCategory("Gated")]
        public void PunctuationInsideASegmentFlushesAsBefore()
        {
            static (List<string> Before, List<string> After) Run()
            {
                var input = new Subject<ArraySegment<StreamEvent<SegmentRow>>>();
                var output = new List<string>();
                using var sub = input.ToStreamable().ToStreamEventObservable().Where(e => e.IsData)
                    .Subscribe(e => output.Add(e.SyncTime + ":" + e.Payload.A));
                var events = new[]
                {
                    StreamEvent.CreateInterval(10, 11, new SegmentRow { A = 1, B = 10 }),
                    StreamEvent.CreateInterval(20, 21, new SegmentRow { A = 2, B = 20 }),
                    StreamEvent.CreateInterval(30, 31, new SegmentRow { A = 3, B = 30 }),
                    StreamEvent.CreatePunctuation<SegmentRow>(35),
                    StreamEvent.CreateInterval(40, 41, new SegmentRow { A = 4, B = 40 }),
                    StreamEvent.CreateInterval(50, 51, new SegmentRow { A = 5, B = 50 }),
                };
                input.OnNext(new ArraySegment<StreamEvent<SegmentRow>>(events));
                var beforeCompletion = output.ToList();
                input.OnCompleted();
                return (beforeCompletion, output);
            }

            var off = Run();
            (List<string> Before, List<string> After) on;
            using (new ConfigModifier().ArraySegmentFlush(true, 1000).Modify()) on = Run();
            CollectionAssert.AreEqual(new[] { "10:1", "20:2", "30:3" }, off.Before, "switch off, before completion");
            CollectionAssert.AreEqual(off.Before, on.Before, "switch on, rows after the punctuation below the row count");
            CollectionAssert.AreEqual(new[] { "10:1", "20:2", "30:3", "40:4", "50:5" }, off.After, "switch off, after completion");
            CollectionAssert.AreEqual(off.After, on.After, "switch on, after completion");
        }

        // The landing rests on this: with the switch off, ingress sends exactly the batches it sent before the switch
        // existed. Three segments of 3 rows with a batch size of 4 give two full batches and nothing else before
        // completion.
        [TestMethod, TestCategory("Gated")]
        public void WithTheSwitchOffIngressSendsOnlyFullBatches()
        {
            using (new ConfigModifier().DataBatchSize(4).Modify())
            {
                var input = new Subject<ArraySegment<SegmentRow>>();
                var sizes = new List<int>();
                using var sub = input.ToTemporalArrayStreamable(p => p.B, p => p.B + 1).ToStreamMessageObservable()
                    .Subscribe(m =>
                    {
                        sizes.Add(m.Count);
                        m.Free();
                    });
                var next = 0;
                for (var i = 0; i < 3; i++) input.OnNext(Payloads(ref next, 3));
                CollectionAssert.AreEqual(new[] { 4, 4 }, sizes, "batches before completion: " + string.Join(",", sizes));
                input.OnCompleted();
            }
        }

        // The partitioned StreamEvent ingress's own batches: with the switch on, the segment's rows leave ingress at the
        // segment's end; with it off, nothing leaves before completion.
        [TestMethod, TestCategory("Gated")]
        public void PartitionedEventIngressSendsItsBatchAtTheSegmentEnd()
        {
            static List<int> Run()
            {
                var input = new Subject<ArraySegment<PartitionedStreamEvent<int, SegmentRow>>>();
                var sizes = new List<int>();
                using var sub = input.ToStreamable().ToStreamMessageObservable().Subscribe(m =>
                {
                    sizes.Add(m.Count);
                    m.Free();
                });
                var events = Enumerable.Range(0, 5)
                    .Select(i => PartitionedStreamEvent.CreateInterval(i % 2, i * 10L, (i * 10L) + 1, new SegmentRow { A = i, B = i * 10L }))
                    .ToArray();
                input.OnNext(new ArraySegment<PartitionedStreamEvent<int, SegmentRow>>(events));
                var before = sizes.ToList();
                input.OnCompleted();
                return before;
            }

            var off = Run();
            List<int> on;
            using (new ConfigModifier().ArraySegmentFlush(true).Modify()) on = Run();
            CollectionAssert.AreEqual(Array.Empty<int>(), off, "switch off: " + string.Join(",", off));
            CollectionAssert.AreEqual(new[] { 5 }, on, "switch on: " + string.Join(",", on));
        }

        // Each test class runs one mode; a run inside this scope is the row-mode reference the other modes are checked against.
        private static IDisposable RowMode() => new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true).Modify();

        private static List<string> RunVaried(Route route)
        {
            var random = new Random(7);
            var h = new Harness(route);
            for (var i = 0; i < 300; i++)
            {
                h.Push(random.Next(0, 25), withPunctuation: i % 7 == 3);
            }

            h.Complete();
            return h.Out;
        }

        private static ArraySegment<SegmentRow> Payloads(ref int next, int count)
        {
            var rows = new SegmentRow[count + 1];
            for (var i = 0; i < count; i++, next++) rows[i + 1] = new SegmentRow { A = next, B = next * 10L };
            return new ArraySegment<SegmentRow>(rows, 1, count);
        }

        // One query over one route, fed one array segment at a time.
        // Out holds what egress has delivered so far.
        private sealed class Harness
        {
            private readonly Action<int, bool> push;
            private readonly Action complete;
            private int next;

            public Harness(Route route, Func<IStreamable<Empty, SegmentRow>, IStreamable<Empty, SegmentRow>> query = null)
            {
                query ??= s => s;
                var outList = this.Out;
                switch (route)
                {
                    case Route.StreamEvent:
                        {
                            var input = new Subject<ArraySegment<StreamEvent<SegmentRow>>>();
                            Temporal(query(input.ToStreamable()));
                            this.push = (n, punctuate) => input.OnNext(this.Events(n, punctuate, (t, r) => StreamEvent.CreateInterval(t, t + 1, r), StreamEvent.CreatePunctuation<SegmentRow>));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    case Route.TemporalStart:
                    case Route.TemporalInterval:
                        {
                            var input = new Subject<ArraySegment<SegmentRow>>();
                            var s = route == Route.TemporalStart ? input.ToTemporalArrayStreamable(p => p.B) : input.ToTemporalArrayStreamable(p => p.B, p => p.B + 1);
                            Temporal(query(s));
                            this.push = (n, _) => input.OnNext(this.Payloads(n));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    case Route.PartitionedStreamEvent:
                        {
                            var input = new Subject<ArraySegment<PartitionedStreamEvent<int, SegmentRow>>>();
                            Partitioned(input.ToStreamable());
                            this.push = (n, punctuate) => input.OnNext(this.Events(n, punctuate, (t, r) => PartitionedStreamEvent.CreateInterval(r.A % 2, t, t + 1, r), t => PartitionedStreamEvent.CreateLowWatermark<int, SegmentRow>(t)));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    case Route.PartitionedStart:
                    case Route.PartitionedInterval:
                        {
                            var input = new Subject<ArraySegment<SegmentRow>>();
                            Partitioned(route == Route.PartitionedStart
                                ? input.ToPartitionedArrayStreamable(p => p.A % 2, p => p.B)
                                : input.ToPartitionedArrayStreamable(p => p.A % 2, p => p.B, p => p.B + 1));
                            this.push = (n, _) => input.OnNext(this.Payloads(n));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    case Route.AtemporalWallClock:
                    case Route.AtemporalSequence:
                        {
                            var input = new Subject<ArraySegment<SegmentRow>>();
                            var policy = route == Route.AtemporalWallClock ? TimelinePolicy.WallClock() : TimelinePolicy.Sequence(100000);
                            var s = query(input.ToAtemporalArrayStreamable(policy, OnCompletedPolicy.EndOfStream));
                            s.ToStreamEventObservable().Where(e => e.IsData).Subscribe(e => outList.Add(e.Payload.A.ToString()));
                            this.push = (n, _) => input.OnNext(this.Payloads(n));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    default:
                        throw new ArgumentOutOfRangeException(nameof(route));
                }

                void Temporal(IStreamable<Empty, SegmentRow> s)
                    => s.ToStreamEventObservable().Where(e => e.IsData).Subscribe(e => outList.Add(e.SyncTime + ":" + e.Payload.A));

                void Partitioned(IStreamable<PartitionKey<int>, SegmentRow> s)
                    => s.ToTemporalObservable((k, start, end, p) => k + ":" + start + ":" + p.A).Subscribe(outList.Add);
            }

            public List<string> Out { get; } = new List<string>();

            public void Push(int count, bool withPunctuation = false) => this.push(count, withPunctuation);

            public void Complete() => this.complete();

            private ArraySegment<SegmentRow> Payloads(int count)
            {
                var rows = new SegmentRow[count + 1];
                for (var i = 0; i < count; i++, this.next++) rows[i + 1] = new SegmentRow { A = this.next, B = this.next * 10L };
                return new ArraySegment<SegmentRow>(rows, 1, count);
            }

            // Data rows at times 10 apart, with an optional punctuation (or low watermark) after the first half.
            private ArraySegment<T> Events<T>(int count, bool punctuate, Func<long, SegmentRow, T> data, Func<long, T> mark)
            {
                var list = new List<T> { default };
                for (var i = 0; i < count; i++, this.next++)
                {
                    if (punctuate && i == count / 2) list.Add(mark((this.next * 10L) - 5));
                    list.Add(data(this.next * 10L, new SegmentRow { A = this.next, B = this.next * 10L }));
                }

                return new ArraySegment<T>(list.ToArray(), 1, list.Count - 1);
            }
        }
    }

    [TestClass]
    public class ArraySegmentFlushTestsRow : ArraySegmentFlushTestsBase
    {
        public ArraySegmentFlushTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    [TestClass]
    public class ArraySegmentFlushTestsColumnarFallback : ArraySegmentFlushTestsBase
    {
        public ArraySegmentFlushTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }
    }

    [TestClass]
    public class ArraySegmentFlushTestsColumnarNoFallback : ArraySegmentFlushTestsBase
    {
        public ArraySegmentFlushTestsColumnarNoFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }

    internal static class SegmentRows
    {
        internal static ArraySegment<StreamEvent<SegmentRow>> Events(ref int next, int count)
        {
            var events = new StreamEvent<SegmentRow>[count + 1];
            for (var i = 0; i < count; i++, next++) events[i + 1] = StreamEvent.CreateInterval(next * 10L, (next * 10L) + 1, new SegmentRow { A = next, B = next * 10L });
            return new ArraySegment<StreamEvent<SegmentRow>>(events, 1, count);
        }
    }

    // Checkpoint and restore with the segment flush, checked for output only. These tests run without leak detection
    // because a restored query's ingress does not return one pooled batch (#380), with the switch on or off.
    public abstract class ArraySegmentFlushCheckpointTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        internal ArraySegmentFlushCheckpointTestsBase(ConfigModifier modifier) : base(modifier) { }

        // With a partial batch open at the checkpoint, checkpoint and restore give the output of an unbroken run, with
        // the switch on or off.
        [TestMethod, TestCategory("Gated")]
        [DataRow(true)]
        [DataRow(false)]
        public void CheckpointWithAnOpenBatchGivesTheSameOutput(bool on)
        {
            using (new ConfigModifier().ArraySegmentFlush(on, 4).Modify())
            {
                var before = new[] { 2, 3, 1 };
                var after = new[] { 2, 3 };
                var broken = new List<string>();
                var state = new MemoryStream();

                var c1 = new QueryContainer();
                var in1 = new Subject<ArraySegment<StreamEvent<SegmentRow>>>();
                var out1 = c1.RegisterOutput(c1.RegisterInput(in1));
                var recording1 = true;
                var done1 = out1.Where(e => e.IsData).ForEachAsync(e =>
                {
                    if (recording1) broken.Add(e.SyncTime + ":" + e.Payload.A);
                });
                var p1 = c1.Restore(null);
                var next = 0;
                foreach (var size in before) in1.OnNext(SegmentRows.Events(ref next, size));
                p1.Checkpoint(state);
                state.Seek(0, SeekOrigin.Begin);

                // The first query ends here: drain it so its open batch goes back to the pool, without recording rows
                // that the restored query delivers.
                recording1 = false;
                in1.OnCompleted();
                done1.Wait();

                var c2 = new QueryContainer();
                var in2 = new Subject<ArraySegment<StreamEvent<SegmentRow>>>();
                var out2 = c2.RegisterOutput(c2.RegisterInput(in2));
                var done2 = out2.Where(e => e.IsData).ForEachAsync(e => broken.Add(e.SyncTime + ":" + e.Payload.A));
                c2.Restore(state);
                foreach (var size in after) in2.OnNext(SegmentRows.Events(ref next, size));
                in2.OnCompleted();
                done2.Wait();

                var whole = new List<string>();
                var c3 = new QueryContainer();
                var in3 = new Subject<ArraySegment<StreamEvent<SegmentRow>>>();
                var out3 = c3.RegisterOutput(c3.RegisterInput(in3));
                var done3 = out3.Where(e => e.IsData).ForEachAsync(e => whole.Add(e.SyncTime + ":" + e.Payload.A));
                c3.Restore(null);
                next = 0;
                foreach (var size in before.Concat(after)) in3.OnNext(SegmentRows.Events(ref next, size));
                in3.OnCompleted();
                done3.Wait();

                Assert.AreEqual(11, whole.Count);
                CollectionAssert.AreEqual(whole, broken);
            }
        }

        // A batch that was already older than the age when it was checkpointed is sent at the first segment end after
        // the restore: a restore does not hold it for another interval. Row 0 waits 300 ms in an open batch (age 200 ms,
        // row count out of reach), the query is checkpointed and restored, and an empty segment's end must send row 0.
        // A row that arrives after that send waits for its own age.
        // The partitioned StreamEvent route is left out, as in SegmentReachesEgressAtItsEndWhenOn; its class comes
        // from the same template as the partitioned array routes.
        [TestMethod, TestCategory("Gated")]
        [DataRow(ArraySegmentFlushTestsBase.Route.StreamEvent)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalWallClock)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalSequence)]
        public void ARestoreDoesNotHoldABatchPastItsAge(ArraySegmentFlushTestsBase.Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true, 1000, TimeSpan.FromMilliseconds(200)).Modify())
            {
                var state = new MemoryStream();
                var next = 0;

                var first = new RestoreHarness(route, () => next++);
                var p1 = first.Container.Restore(null);
                first.Push(1);
                Assert.AreEqual(0, first.Out.Count, "after the first segment");
                System.Threading.Thread.Sleep(300);
                p1.Checkpoint(state);
                state.Seek(0, SeekOrigin.Begin);
                first.Complete();

                var second = new RestoreHarness(route, () => next++);
                second.Container.Restore(state);
                Assert.AreEqual(0, second.Out.Count, "at the restore");
                second.Push(0);
                Assert.AreEqual(1, second.Out.Count, "after the first segment end after the restore");
                second.Push(1);
                Assert.AreEqual(1, second.Out.Count, "a row after that send waits for its own age");
                second.Complete();
                Assert.AreEqual(2, second.Out.Count, "after completion");
            }
        }

        // A source can send rows as soon as a restore subscribes its input again, while later inputs may still be
        // restoring. The restore mark is not yet set at the end of that segment, so it does not send the restored batch:
        // row 0 (restored) and row 1 (sent during the restore) go at the first segment end after the restore. The age
        // is long, so only the mark can send them.
        [TestMethod, TestCategory("Gated")]
        [DataRow(ArraySegmentFlushTestsBase.Route.StreamEvent)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalWallClock)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalSequence)]
        public void ARestoredBatchIsNotMarkedUntilItsInputIsSubscribedAgain(ArraySegmentFlushTestsBase.Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true, 1000, TimeSpan.FromSeconds(30)).Modify())
            {
                var state = new MemoryStream();
                var next = 0;

                var first = new RestoreHarness(route, () => next++);
                var p1 = first.Container.Restore(null);
                first.Push(1);
                p1.Checkpoint(state);
                state.Seek(0, SeekOrigin.Begin);
                first.Complete();

                var second = new RestoreHarness(route, () => next++, atSubscribe: 1);
                second.Container.Restore(state);
                Assert.AreEqual(0, second.Out.Count, "during the restore");
                second.Push(0);
                Assert.AreEqual(2, second.Out.Count, "after the first segment end after the restore");
                second.Complete();
            }
        }

        // If rows sent while a restore subscribes the input again fill the restored batch, it is sent then, as without
        // the switch. The batch left open holds only a row that arrived during the restore, so it carries no restore
        // mark: it waits for the row count or its own age (long here), not the first segment end after the restore.
        [TestMethod, TestCategory("Gated")]
        [DataRow(ArraySegmentFlushTestsBase.Route.StreamEvent)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalWallClock)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalSequence)]
        public void ARestoredBatchSentDuringTheRestoreLeavesNoMark(ArraySegmentFlushTestsBase.Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true, 1000, TimeSpan.FromSeconds(30)).DataBatchSize(2).Modify())
            {
                var state = new MemoryStream();
                var next = 0;

                var first = new RestoreHarness(route, () => next++);
                var p1 = first.Container.Restore(null);
                first.Push(1);
                p1.Checkpoint(state);
                state.Seek(0, SeekOrigin.Begin);
                first.Complete();

                var second = new RestoreHarness(route, () => next++, atSubscribe: 2);
                second.Container.Restore(state);
                Assert.AreEqual(2, second.Out.Count, "the full batch, during the restore");
                second.Push(0);
                Assert.AreEqual(2, second.Out.Count, "a row that arrived during the restore waits");
                second.Complete();
                Assert.AreEqual(3, second.Out.Count, "after completion");
            }
        }

        // A checkpoint taken with no rows waiting restores no rows, so it leaves no mark, even if a row arrives while
        // the restore subscribes the input again: that row waits for the row count or its own age (long here).
        [TestMethod, TestCategory("Gated")]
        [DataRow(ArraySegmentFlushTestsBase.Route.StreamEvent)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedStart)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalWallClock)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalSequence)]
        public void ARestoreOfAnEmptyBatchLeavesNoMark(ArraySegmentFlushTestsBase.Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true, 1000, TimeSpan.FromSeconds(30)).Modify())
            {
                var state = new MemoryStream();
                var next = 0;

                var first = new RestoreHarness(route, () => next++);
                var p1 = first.Container.Restore(null);
                p1.Checkpoint(state);
                state.Seek(0, SeekOrigin.Begin);
                first.Complete();

                var second = new RestoreHarness(route, () => next++, atSubscribe: 1);
                second.Container.Restore(state);
                Assert.AreEqual(0, second.Out.Count, "during the restore");
                second.Push(0);
                Assert.AreEqual(0, second.Out.Count, "a row that arrived during the restore waits");
                second.Complete();
                CollectionAssert.AreEqual(new[] { "0" }, second.Out, "after completion");
            }
        }

        // With no age set, a restored batch still waits for its row count: a restore alone does not send it.
        [TestMethod, TestCategory("Gated")]
        [DataRow(ArraySegmentFlushTestsBase.Route.TemporalInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.PartitionedInterval)]
        [DataRow(ArraySegmentFlushTestsBase.Route.AtemporalSequence)]
        public void ARestoreWithNoAgeWaitsForTheRowCount(ArraySegmentFlushTestsBase.Route route)
        {
            using (new ConfigModifier().ArraySegmentFlush(true, 3).Modify())
            {
                var state = new MemoryStream();
                var next = 0;

                var first = new RestoreHarness(route, () => next++);
                var p1 = first.Container.Restore(null);
                first.Push(1);
                p1.Checkpoint(state);
                state.Seek(0, SeekOrigin.Begin);
                first.Complete();

                var second = new RestoreHarness(route, () => next++);
                second.Container.Restore(state);
                second.Push(0);
                Assert.AreEqual(0, second.Out.Count, "one row after the restore");
                second.Push(1);
                Assert.AreEqual(0, second.Out.Count, "two rows");
                second.Push(1);
                Assert.AreEqual(3, second.Out.Count, "three rows");
                second.Complete();
            }
        }

        // One query in its own container over one route; Out holds the data rows its egress has delivered. With
        // atSubscribe, the source sends that many rows as one segment as soon as the input subscribes to it, as a
        // restore does.
        private sealed class RestoreHarness
        {
            private readonly Action<int> push;
            private readonly Action complete;
            private readonly Func<int> nextRow;

            public RestoreHarness(ArraySegmentFlushTestsBase.Route route, Func<int> nextRow, int atSubscribe = 0)
            {
                this.nextRow = nextRow;
                var c = this.Container;
                var outList = this.Out;
                switch (route)
                {
                    case ArraySegmentFlushTestsBase.Route.StreamEvent:
                        {
                            var input = new Subject<ArraySegment<StreamEvent<SegmentRow>>>();
                            Func<int, ArraySegment<StreamEvent<SegmentRow>>> segment = n => new ArraySegment<StreamEvent<SegmentRow>>(Rows(n).Select(r => StreamEvent.CreateInterval(r.B, r.B + 1, r)).ToArray());
                            c.RegisterOutput(c.RegisterInput(Source(input, segment, atSubscribe))).Where(e => e.IsData).Subscribe(e => outList.Add(e.Payload.A.ToString()));
                            this.push = n => input.OnNext(segment(n));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    case ArraySegmentFlushTestsBase.Route.TemporalStart:
                    case ArraySegmentFlushTestsBase.Route.TemporalInterval:
                        {
                            var input = new Subject<ArraySegment<SegmentRow>>();
                            var source = Source(input, n => new ArraySegment<SegmentRow>(Rows(n)), atSubscribe);
                            var s = route == ArraySegmentFlushTestsBase.Route.TemporalStart
                                ? c.RegisterTemporalArrayInput(source, p => p.B)
                                : c.RegisterTemporalArrayInput(source, p => p.B, p => p.B + 1);
                            c.RegisterOutput(s).Where(e => e.IsData).Subscribe(e => outList.Add(e.Payload.A.ToString()));
                            this.push = n => input.OnNext(new ArraySegment<SegmentRow>(Rows(n)));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    case ArraySegmentFlushTestsBase.Route.PartitionedStart:
                    case ArraySegmentFlushTestsBase.Route.PartitionedInterval:
                        {
                            var input = new Subject<ArraySegment<SegmentRow>>();
                            var source = Source(input, n => new ArraySegment<SegmentRow>(Rows(n)), atSubscribe);
                            var s = route == ArraySegmentFlushTestsBase.Route.PartitionedStart
                                ? c.RegisterPartitionedArrayInput(source, p => p.A % 2, p => p.B)
                                : c.RegisterPartitionedArrayInput(source, p => p.A % 2, p => p.B, p => p.B + 1);
                            c.RegisterOutput(s).Where(e => e.IsData).Subscribe(e => outList.Add(e.Payload.A.ToString()));
                            this.push = n => input.OnNext(new ArraySegment<SegmentRow>(Rows(n)));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    case ArraySegmentFlushTestsBase.Route.AtemporalWallClock:
                    case ArraySegmentFlushTestsBase.Route.AtemporalSequence:
                        {
                            var input = new Subject<ArraySegment<SegmentRow>>();
                            var policy = route == ArraySegmentFlushTestsBase.Route.AtemporalWallClock ? TimelinePolicy.WallClock() : TimelinePolicy.Sequence(100000);
                            var source = Source(input, n => new ArraySegment<SegmentRow>(Rows(n)), atSubscribe);
                            c.RegisterOutput(c.RegisterAtemporalArrayInput(source, policy, OnCompletedPolicy.EndOfStream)).Where(e => e.IsData).Subscribe(e => outList.Add(e.Payload.A.ToString()));
                            this.push = n => input.OnNext(new ArraySegment<SegmentRow>(Rows(n)));
                            this.complete = input.OnCompleted;
                            break;
                        }

                    default:
                        throw new ArgumentOutOfRangeException(nameof(route));
                }
            }

            public QueryContainer Container { get; } = new QueryContainer();

            public List<string> Out { get; } = new List<string>();

            public void Push(int count) => this.push(count);

            public void Complete() => this.complete();

            private static IObservable<T> Source<T>(Subject<T> input, Func<int, T> segment, int atSubscribe)
                => atSubscribe == 0 ? input : Observable.Create<T>(o =>
                {
                    o.OnNext(segment(atSubscribe));
                    return input.Subscribe(o);
                });

            private SegmentRow[] Rows(int count)
            {
                var rows = new SegmentRow[count];
                for (var i = 0; i < count; i++)
                {
                    var a = this.nextRow();
                    rows[i] = new SegmentRow { A = a, B = a * 10L };
                }

                return rows;
            }
        }
    }

    [TestClass]
    public class ArraySegmentFlushCheckpointTestsRow : ArraySegmentFlushCheckpointTestsBase
    {
        public ArraySegmentFlushCheckpointTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    [TestClass]
    public class ArraySegmentFlushCheckpointTestsColumnarFallback : ArraySegmentFlushCheckpointTestsBase
    {
        public ArraySegmentFlushCheckpointTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }
    }

    [TestClass]
    public class ArraySegmentFlushCheckpointTestsColumnarNoFallback : ArraySegmentFlushCheckpointTestsBase
    {
        public ArraySegmentFlushCheckpointTestsColumnarNoFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }
}
