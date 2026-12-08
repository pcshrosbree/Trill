using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Text.Json;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // Controls for the order census. Each classifier case reaches one check of OrderClassifier first.
    [TestClass]
    public class OrderCensusControls
    {
        [TestMethod, TestCategory("Gated")]
        public void WithinTimeSwapIsKindI()
            => Verdict(OrderClassifier.KindI, "within-time", new[] { D(1, "a"), D(1, "b"), D(2, "c") }, new[] { D(1, "b"), D(1, "a"), D(2, "c") });

        [TestMethod, TestCategory("Gated")]
        public void InterleavingIsKindII()
            => Verdict(OrderClassifier.KindII, "interleaving", new[] { P(10, 15, 10), P(0, 25, 20), P(0, 45, 40), P(10, 35, 30) }, new[] { P(10, 15, 10), P(0, 25, 20), P(10, 35, 30), P(0, 45, 40) });

        [TestMethod, TestCategory("Gated")]
        public void WithinTimeAndInterleavingIsBoth()
            => Verdict(OrderClassifier.KindIAndII, "within-time-and-interleaving", new[] { P(1, 5, 1), P(1, 5, 2), P(2, 5, 3) }, new[] { P(2, 5, 3), P(1, 5, 2), P(1, 5, 1) });

        [TestMethod, TestCategory("Gated")]
        public void ChangedPayloadIsContent()
            => Verdict(OrderClassifier.KindIII, "content", new[] { D(1, "a"), D(2, "b") }, new[] { D(1, "a"), D(2, "x") });

        [TestMethod, TestCategory("Gated")]
        public void SwappedWatermarksAreBarrierOrder()
            => Verdict(OrderClassifier.KindIII, "barrier-order", new[] { W(5), W(7) }, new[] { W(7), W(5) });

        [TestMethod, TestCategory("Gated")]
        public void RowAcrossAWatermarkIsBarrierSegment()
            => Verdict(OrderClassifier.KindIII, "barrier-segment", new[] { P(1, 1, 1), W(5), P(2, 6, 2) }, new[] { W(5), P(1, 1, 1), P(2, 6, 2) });

        [TestMethod, TestCategory("Gated")]
        public void MovedPunctuationIsPunctuation()
            => Verdict(OrderClassifier.KindIII, "punctuation", new[] { D(5, "a"), StreamEvent.CreatePunctuation<string>(5) }, new[] { StreamEvent.CreatePunctuation<string>(5), D(5, "a") });

        [TestMethod, TestCategory("Gated")]
        public void SwapAcrossSyncTimesIsSyncRun()
            => Verdict(OrderClassifier.KindIII, "sync-run", new[] { D(1, "a"), D(2, "b") }, new[] { D(2, "b"), D(1, "a") });

        [TestMethod, TestCategory("Gated")]
        public void KeysEqualByValueAreOnePartition()
        {
            var first = PartitionedStreamEvent.CreatePoint(new ValueKey { V = 1 }, 1, 1);
            var second = PartitionedStreamEvent.CreatePoint(new ValueKey { V = 1 }, 2, 2);
            Verdict(OrderClassifier.KindIII, "sync-run", new[] { first, second }, new[] { second, first });
        }

        [TestMethod, TestCategory("Gated")]
        public void DiagnosticAcceptsBoth()
            => Assert.IsTrue(OrderCensus.Compare(new[] { P(1, 5, 1), P(1, 5, 2), P(2, 5, 3) }, new[] { P(2, 5, 3), P(1, 5, 2), P(1, 5, 1) }, new List<string>().Add));

        [TestMethod, TestCategory("Gated")]
        public void SequenceEqualBindsToTheCensus()
        {
            long before = OrderCensus.SequenceEqualCalls;
            Assert.IsTrue(new[] { 1, 2 }.SequenceEqual(new[] { 1, 2 }));
            Assert.IsTrue(OrderCensus.SequenceEqualCalls > before);
        }

        [TestMethod, TestCategory("Gated")]
        public void SequenceEqualIsStrictWhenOff()
        {
            if (OrderCensus.Mode != CensusMode.Off)
            {
                Assert.Inconclusive("This control checks SequenceEqual with the census off, and the census is on.");
            }

            Assert.AreEqual(CensusMode.Off, OrderCensus.Mode);
            Assert.IsFalse(new[] { D(1, "a"), D(1, "b") }.SequenceEqual(new[] { D(1, "b"), D(1, "a") }));
        }

        [TestMethod, TestCategory("Gated")]
        public void DiagnosticLogsAndAcceptsKindI()
        {
            var records = new List<string>();
            Assert.IsTrue(OrderCensus.Compare(new[] { D(1, "a"), D(1, "b") }, new[] { D(1, "b"), D(1, "a") }, records.Add));
            Assert.AreEqual(1, records.Count);
            using (var record = JsonDocument.Parse(records[0]))
            {
                Assert.AreEqual(OrderClassifier.KindI, record.RootElement.GetProperty("kind").GetString());
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void DiagnosticRejectsKindIII()
            => Assert.IsFalse(OrderCensus.Compare(new[] { D(1, "a"), D(2, "b") }, new[] { D(2, "b"), D(1, "a") }, new List<string>().Add));

        [TestMethod, TestCategory("Gated")]
        public void DiagnosticRejectsAnUntypedReordering()
            => Assert.IsFalse(OrderCensus.Compare(new[] { 1, 2 }, new[] { 2, 1 }, new List<string>().Add));

        [TestMethod, TestCategory("Gated")]
        public void EgressBindsToTheCensus()
        {
            long before = OrderCensus.EgressCalls;
            new[] { D(1, "a") }.ToObservable().ToStreamable().ToStreamEventObservable().ToEnumerable().ToList();
            Assert.IsTrue(OrderCensus.EgressCalls > before);
        }

        [TestMethod, TestCategory("Gated")]
        public void PartitionedEgressBindsToTheCensus()
        {
            long before = OrderCensus.EgressCalls;
            new[] { P(1, 1, 1) }.ToObservable().ToStreamable().ToStreamEventObservable().ToEnumerable().ToList();
            Assert.IsTrue(OrderCensus.EgressCalls > before);
        }

        [TestMethod, TestCategory("Gated")]
        public void ReplayLogsAndReordersAPlantedInterleaving()
        {
            var arm = new[] { P(10, 15, 10), P(0, 25, 20), P(10, 35, 30), P(0, 45, 40) };
            var planted = new[] { arm[0], arm[1], arm[3], arm[2] };
            var records = new List<string>();
            var output = Replay(arm, planted, records);
            Assert.IsTrue(Enumerable.SequenceEqual(planted, output));
            Assert.AreEqual(1, records.Count);
            using (var record = JsonDocument.Parse(records[0]))
            {
                Assert.AreEqual(OrderClassifier.KindII, record.RootElement.GetProperty("kind").GetString());
            }
        }

        // The planted transcript keeps the build's order and changes one payload, and the record must name the content
        // check (without it, the segment check would still call the difference kind (iii)).
        [TestMethod, TestCategory("Gated")]
        public void ReplayRejectsAPlantedWrongPayload()
        {
            var arm = new[] { P(10, 15, 10), P(0, 25, 20) };
            var planted = new[] { P(10, 15, 11), P(0, 25, 20) };
            var records = new List<string>();
            var output = Replay(arm, planted, records);
            Assert.IsTrue(Enumerable.SequenceEqual(arm, output));
            Assert.AreEqual(1, records.Count);
            using (var record = JsonDocument.Parse(records[0]))
            {
                Assert.AreEqual(OrderClassifier.KindIII + " content", record.RootElement.GetProperty("kind").GetString() + " " + record.RootElement.GetProperty("reason").GetString());
            }
        }

        // 0.0 and -0.0 are one partition to the engine but print as "0" and "-0".
        [TestMethod, TestCategory("Gated")]
        public void ReplayKeepsEngineEqualKeysInOnePartition()
        {
            var first = PartitionedStreamEvent.CreatePoint(0.0, 1, 1);
            var second = PartitionedStreamEvent.CreatePoint(-0.0, 2, 2);
            var arm = new[] { first, second };
            var planted = new[] { second, first };
            var transcript = OrderCensus.ParseTranscript(OrderCensus.TranscriptText(planted.Select(e => OrderCensus.Describe(e))));
            var records = new List<string>();
            var output = OrderCensus.Replay(arm, arm.Select(e => OrderCensus.Describe(e)).ToList(), transcript, 1, "control", records.Add);
            Assert.IsTrue(Enumerable.SequenceEqual(arm, output));
            Assert.AreEqual(1, records.Count);
            using (var record = JsonDocument.Parse(records[0]))
            {
                Assert.AreEqual("iii sync-run", record.RootElement.GetProperty("kind").GetString() + " " + record.RootElement.GetProperty("reason").GetString());
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ReplayRefusesABaseKeyNotInTheBuild()
            => ReplayUnclassified(new[] { P(1, 1, 1) }, new[] { P(2, 1, 1) }, "key-text-not-in-the-build");

        // Two keys that print alike but are two partitions to the engine (a class that compares references: its field is
        // read-only, so the engine does not compare it by its members).
        [TestMethod, TestCategory("Gated")]
        public void ReplayRefusesAKeyTextInTwoPartitions()
        {
            var arm = new[] { PartitionedStreamEvent.CreatePoint(new RefKey(1), 1, 1), PartitionedStreamEvent.CreatePoint(new RefKey(1), 2, 2) };
            ReplayUnclassified(arm, arm, "key-text-in-two-partitions");
        }

        [TestMethod, TestCategory("Gated")]
        public void ReplayRejectsAChangedFieldOfAPayloadWithoutToString()
        {
            var arm = new[] { StreamEvent.CreatePoint(1, new Opaque { A = 1 }) };
            var planted = new[] { StreamEvent.CreatePoint(1, new Opaque { A = 2 }) };
            var transcript = OrderCensus.ParseTranscript(OrderCensus.TranscriptText(planted.Select(e => OrderCensus.Describe(e))));
            var records = new List<string>();
            OrderCensus.Replay(arm, arm.Select(e => OrderCensus.Describe(e)).ToList(), transcript, 1, "control", records.Add);
            Assert.AreEqual(1, records.Count);
        }

        private static StreamEvent<string> D(long time, string payload) => StreamEvent.CreatePoint(time, payload);

        private static PartitionedStreamEvent<int, int> P(int key, long time, int payload) => PartitionedStreamEvent.CreatePoint(key, time, payload);

        private static PartitionedStreamEvent<int, int> W(long time) => PartitionedStreamEvent.CreateLowWatermark<int, int>(time);

        private static void Verdict<T>(string kind, string reason, T[] expected, T[] actual)
        {
            var verdict = OrderCensus.Classify(expected, actual);
            Assert.AreEqual(kind + " " + reason, verdict.Kind + " " + verdict.Reason);
        }

        private static void ReplayUnclassified<TKey>(PartitionedStreamEvent<TKey, int>[] arm, PartitionedStreamEvent<TKey, int>[] planted, string reason)
        {
            var transcript = OrderCensus.ParseTranscript(OrderCensus.TranscriptText(planted.Select(e => OrderCensus.Describe(e))));
            var records = new List<string>();
            var output = OrderCensus.Replay(arm, arm.Select(e => OrderCensus.Describe(e)).ToList(), transcript, 1, "control", records.Add);
            Assert.IsTrue(Enumerable.SequenceEqual(arm, output));
            Assert.AreEqual(1, records.Count);
            using (var record = JsonDocument.Parse(records[0]))
            {
                Assert.AreEqual(OrderClassifier.Unclassified + " " + reason, record.RootElement.GetProperty("kind").GetString() + " " + record.RootElement.GetProperty("reason").GetString());
            }
        }

        // The planted base transcript goes through the transcript's text form, as a recorded one does.
        private static IList<PartitionedStreamEvent<int, int>> Replay(PartitionedStreamEvent<int, int>[] arm, PartitionedStreamEvent<int, int>[] planted, List<string> records)
        {
            var transcript = OrderCensus.ParseTranscript(OrderCensus.TranscriptText(planted.Select(e => OrderCensus.Describe(e))));
            return OrderCensus.Replay(arm, arm.Select(e => OrderCensus.Describe(e)).ToList(), transcript, 1, "control", records.Add);
        }

        private struct Opaque
        {
            public int A;
        }

        public sealed class RefKey
        {
            public readonly int V;

            public RefKey(int v) => this.V = v;
        }

        // Equal by value through IEquatable only: object.Equals tells two instances apart, the engine does not.
        public sealed class ValueKey : IEquatable<ValueKey>
        {
            public int V;

            public bool Equals(ValueKey other) => other != null && other.V == this.V;
        }
    }
}
