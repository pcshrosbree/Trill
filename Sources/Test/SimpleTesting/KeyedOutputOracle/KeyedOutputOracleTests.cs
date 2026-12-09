using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Sharding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

// StyleCop 1.0.2 predates tuple syntax.
#pragma warning disable SA1008, SA1009

namespace SimpleTesting
{
    public struct OracleStructKeyWithPrivateField
    {
        public int A;
        private readonly int b;

        public OracleStructKeyWithPrivateField(int a, int b)
        {
            this.A = a;
            this.b = b;
        }

        public override string ToString() => "(" + this.A + "," + this.b + ")";
    }

    public static class OracleCells
    {
        public static void GroupAggregateCount<TKey>(string cell, bool columnar, OracleKey<TKey> key)
            => Aggregated(
                cell,
                columnar,
                OracleInputs.Stream(OracleInputs.Left).GroupAggregate(key.Selector, w => w.Count(), (g, c) => new OracleRow<TKey> { Key = g.Key, Value = (long)c }),
                OracleModel.Snapshot(OracleInputs.Left.Select(e => (key.Of(e.Payload), e.Start, e.End, 1L))),
                key.Show);

        public static void GroupAggregateSum<TKey>(string cell, bool columnar, OracleKey<TKey> key)
            => Aggregated(
                cell,
                columnar,
                OracleInputs.Stream(OracleInputs.Left).GroupAggregate(key.Selector, w => w.Sum(e => e.V), (g, s) => new OracleRow<TKey> { Key = g.Key, Value = s }),
                OracleModel.Snapshot(OracleInputs.Left.Select(e => (key.Of(e.Payload), e.Start, e.End, (long)e.Payload.V))),
                key.Show);

        public static void GroupApplyCount<TKey>(string cell, bool columnar, OracleKey<TKey> key)
            => Aggregated(
                cell,
                columnar,
                OracleInputs.Stream(OracleInputs.Left).GroupApply(key.Selector, g => g.Count(), (g, c) => new OracleRow<TKey> { Key = g.Key, Value = (long)c }),
                OracleModel.Snapshot(OracleInputs.Left.Select(e => (key.Of(e.Payload), e.Start, e.End, 1L))),
                key.Show);

        public static void GroupApplySum<TKey>(string cell, bool columnar, OracleKey<TKey> key)
            => Aggregated(
                cell,
                columnar,
                OracleInputs.Stream(OracleInputs.Left).GroupApply(key.Selector, g => g.Sum(e => e.V), (g, s) => new OracleRow<TKey> { Key = g.Key, Value = s }),
                OracleModel.Snapshot(OracleInputs.Left.Select(e => (key.Of(e.Payload), e.Start, e.End, (long)e.Payload.V))),
                key.Show);

        // The outer key is the type under test; the inner key is an int. Rows compare by (outer, inner).
        public static void NestedGroupApplyCount<TKey>(string cell, bool columnar, OracleKey<TKey> key)
        {
            var query = OracleInputs.Stream(OracleInputs.Left).GroupApply(
                key.Selector,
                g => g.GroupApply(e => e.I, h => h.Count(), (h, c) => new OracleInnerRow { Inner = h.Key, Value = (long)c }),
                (g, r) => new OracleNestedRow<TKey> { Outer = g.Key, Inner = r.Inner, Value = r.Value });
            var expected = OracleModel.Snapshot(OracleInputs.Left.Select(e => ((key.Of(e.Payload), e.Payload.I), e.Start, e.End, 1L)));
            string Show((TKey Outer, int Inner) g) => key.Show(g.Outer) + "/" + g.Inner;

            var problems = new List<string>();
            var rows = Run(query, problems);
            if (rows != null)
            {
                Mode(query, columnar, problems);
                var actual = OracleCheck.Canonical(rows, r => ((r.Payload.Outer, r.Payload.Inner), r.Payload.Value), problems, Show);
                OracleCheck.SameRows("output", expected, actual, Show, problems);
                OracleCheck.Hashes("output", query, rows, null, problems);
            }

            OracleReports.Check(OracleReports.None, problems);
            OracleCheck.Pass(cell, problems);
        }

        // Each output row carries the ids of the left and right events it joins, so pairing is compared. A row is
        // grouped by its left event's key; a row whose left id is not in the left input is reported and left out.
        public static void Join<TKey>(string cell, bool columnar, OracleKey<TKey> key)
        {
            var query = OracleInputs.Stream(OracleInputs.Left).Join(
                OracleInputs.Stream(OracleInputs.Right), key.Selector, key.Selector, (l, r) => new OracleJoinRow { L = l.Id, R = r.Id });
            var expected = OracleModel.Join(OracleInputs.Left, OracleInputs.Right, key.Of);
            var keyOfLeft = OracleInputs.Left.ToDictionary(e => e.Payload.Id, e => key.Of(e.Payload));

            var problems = new List<string>();
            var rows = Run(query, problems);
            if (rows != null)
            {
                Mode(query, columnar, problems);
                foreach (var r in rows.Where(r => r.IsData && !keyOfLeft.ContainsKey(r.Payload.L)))
                {
                    problems.Add("[rows] output: a row at " + r.Sync + " joins left id " + r.Payload.L + ", which is not in the left input");
                }

                var known = rows.Where(r => !r.IsData || keyOfLeft.ContainsKey(r.Payload.L));
                var actual = OracleCheck.Canonical(known, r => (keyOfLeft[r.Payload.L], (r.Payload.L, r.Payload.R)), problems, key.Show);
                OracleCheck.SameRows("output", expected, actual, key.Show, problems);
                OracleCheck.Hashes("output", query, rows, null, problems);
            }

            OracleReports.Check(OracleReports.None, problems);
            OracleCheck.Pass(cell, problems);
        }

        // The five partitioned snapshot shapes: a partitioned stream, a lifetime shape, then GroupApply's Count per
        // key in each partition. Rows compare by (partition, key); each partition must get its own punctuations.
        // Partitioned ingress from an observable runs in rows in every mode (RowModeReason.PartitionedStream), so
        // the output's mode is not checked here, and in a columnar mode the cell expects that ingress's reports
        // (a known limit, #234; see OracleReports).
        public static void PartitionedSnapshot<TKey>(string cell, bool columnar, string shape, OracleKey<TKey> key)
        {
            var input = OracleInputs.PartitionedStream();
            IStreamable<PartitionKey<int>, OracleEvent> shaped;
            switch (shape)
            {
                case "none": shaped = input; break;
                case "duration10": shaped = input.AlterEventDuration(10); break;
                case "hopping10by5": shaped = input.HoppingWindowLifetime(10, 5); break;
                case "tumbling10": shaped = input.TumblingWindowLifetime(10); break;
                case "infinite": shaped = input.AlterEventDuration(StreamEvent.InfinitySyncTime); break;
                default: throw new ArgumentException(shape);
            }

            var query = shaped.GroupApply(key.Selector, g => g.Count(), (g, c) => new OracleRow<TKey> { Key = g.Key, Value = (long)c });
            var expected = OracleModel.Snapshot(OracleInputs.Partitioned.Select(e =>
            {
                var (start, end) = OracleModel.Shape(shape, e.Start, e.End);
                return ((e.Partition, key.Of(e.Payload)), start, end, 1L);
            }));
            string Show((int Partition, TKey Key) g) => "p" + g.Partition + "/" + key.Show(g.Key);

            var problems = new List<string>();
            var rows = Run(query, problems);
            if (rows != null)
            {
                var actual = OracleCheck.Canonical(rows, r => ((r.Key.Key, r.Payload.Key), r.Payload.Value), problems, Show);
                OracleCheck.SameRows("output", expected, actual, Show, problems);
                OracleCheck.Hashes("output", query, rows, OracleInputs.PartitionPunctuations(shape), problems);
            }

            bool fused = shape == "duration10" || shape == "infinite";
            OracleReports.Check(!columnar ? OracleReports.None : fused ? OracleReports.PartitionedIngressFused : OracleReports.PartitionedIngress, problems);
            OracleCheck.Pass(cell, problems);
        }

        // ReDistribute to two shards, Count per key on each shard, then the merge. Per shard: every row's hash, every
        // group on one shard only, and each group's rows; after the merge: the rows again.
        public static void Sharded<TKey>(string cell, bool columnar, OracleKey<TKey> key)
        {
            var expected = OracleModel.Snapshot(OracleInputs.Left.Select(e => (key.Of(e.Payload), e.Start, e.End, 1L)));
            var problems = new List<string>();

            var shards = ((ShardedStreamable<TKey, ulong>)OracleInputs.Stream(OracleInputs.Left).Shard(1).ReKey(key.Selector)
                .ReDistribute(new LocalLocationDescriptor(2)).Query(s => s.Count())).Streamables;
            List<OracleMessageRow<TKey, ulong>>[] rows = null;
            try
            {
                rows = OracleCheck.CollectAll(shards);
            }
            catch (OracleQueryException e)
            {
                problems.Add("[threw] shards: " + e.Message);
            }

            if (rows != null)
            {
                var groups = new List<HashSet<TKey>>();
                for (int n = 0; n < shards.Length; n++)
                {
                    Mode(shards[n], columnar, problems);
                    var actual = OracleCheck.Canonical(rows[n], r => (r.Key, (long)r.Payload), problems, key.Show);
                    var here = new HashSet<TKey>(actual.Select(r => r.Group));
                    groups.Add(here);
                    OracleCheck.SameRows("shard " + n, expected.Where(r => here.Contains(r.Group)), actual, key.Show, problems);
                    OracleCheck.Hashes("shard " + n, shards[n], rows[n], null, problems);
                }

                foreach (var g in groups[0].Intersect(groups[1])) problems.Add("[shard] group " + key.Show(g) + " is on both shards");
                foreach (var g in expected.Select(r => r.Group).Distinct().Where(g => !groups.Any(h => h.Contains(g)))) problems.Add("[shard] group " + key.Show(g) + " is on no shard");
            }

            var merged = OracleInputs.Stream(OracleInputs.Left).Shard(1).ReKey(key.Selector).ReDistribute(new LocalLocationDescriptor(2))
                .Query(s => s.Count()).SelectKey((k, c) => new OracleRow<TKey> { Key = k, Value = (long)c }).Unshuffle().Unshard();
            var mergedRows = Run(merged, problems);
            if (mergedRows != null)
            {
                Mode(merged, columnar, problems);
                var actual = OracleCheck.Canonical(mergedRows, r => (r.Payload.Key, r.Payload.Value), problems, key.Show);
                OracleCheck.SameRows("merged", expected, actual, key.Show, problems);
                OracleCheck.Hashes("merged", merged, mergedRows, null, problems);
            }

            OracleReports.Check(OracleReports.None, problems);
            OracleCheck.Pass(cell, problems);
        }

        // As Sharded on the tuple key, whose hash must not depend on the process (#147): every shard gets the same
        // groups with the same hashes in another process, which runs the same query in the same mode. The other process
        // prints its settings and its shards' modes, then a tab, then its shards.
        public static void ShardedTupleInAnotherProcess(string cell, bool columnar)
        {
            var problems = new List<string>();
            try
            {
                var (shards, here, groups) = ShardHashes(OracleKeys.Tuple);
                foreach (var shard in shards) Mode(shard, columnar, problems);
                int expected = OracleInputs.Left.Select(e => OracleKeys.Tuple.Of(e.Payload)).Distinct().Count();
                if (groups != expected) problems.Add("[groups] the shards hold " + groups + " distinct keys, expected " + expected);
                var settings = Settings(shards);
                var there = KeyedOutputOracleChild.Start();
                var parts = there.StartsWith("exit 0: ", StringComparison.Ordinal) ? there.Substring(8).Split('\t') : Array.Empty<string>();
                if (parts.Length != 2) problems.Add("[process] here: " + here + " | the other process: " + there);
                if (parts.Length == 2 && parts[0] != settings) problems.Add("[child mode] here: " + settings + " | the other process: " + parts[0]);
                if (parts.Length == 2 && parts[1] != here) problems.Add("[process] here: " + here + " | the other process: " + parts[1]);
            }
            catch (OracleQueryException e)
            {
                problems.Add("[threw] shards: " + e.Message);
            }

            OracleReports.Check(OracleReports.None, problems);
            OracleCheck.Pass(cell, problems);
        }

        // The shards; each shard's data rows as "shard N: KEY=HASH ...", distinct and in order; the number of keys.
        internal static (IStreamable<TKey, ulong>[] Shards, string Line, int Groups) ShardHashes<TKey>(OracleKey<TKey> key)
        {
            var shards = ((ShardedStreamable<TKey, ulong>)OracleInputs.Stream(OracleInputs.Left).Shard(1).ReKey(key.Selector)
                .ReDistribute(new LocalLocationDescriptor(2)).Query(s => s.Count())).Streamables;
            var data = OracleCheck.CollectAll(shards).Select(rows => rows.Where(r => r.IsData).ToList()).ToList();
            var line = string.Join("; ", data.Select((rows, n) => "shard " + n + ":"
                + string.Concat(rows.Select(r => " " + key.Show(r.Key) + "=" + r.Hash).Distinct().OrderBy(s => s, StringComparer.Ordinal))));
            return (shards, line, data.SelectMany(rows => rows.Select(r => r.Key)).Distinct().Count());
        }

        // This process's two mode settings, and whether each shard's output is columnar.
        internal static string Settings<TKey>(IStreamable<TKey, ulong>[] shards)
            => "ForceRowBasedExecution " + Config.ForceRowBasedExecution + ", DontFallBackToRowBasedExecution "
                + Config.CodegenOptions.DontFallBackToRowBasedExecution + ", columnar shards " + string.Join(" ", shards.Select(s => s.Properties.IsColumnar));

        // As Sharded, on the partitioned stream: ReDistribute, then GroupApply's Count per key in each partition.
        // The rows are compared over all shards together; each shard must get each partition punctuation once. In a
        // columnar mode the cell expects the partitioned ingress's report (a known limit, #234; see OracleReports).
        public static void ShardedPartitioned<TKey>(string cell, bool columnar, OracleKey<TKey> key)
        {
            var expected = OracleModel.Snapshot(OracleInputs.Partitioned.Select(e => ((e.Partition, key.Of(e.Payload)), e.Start, e.End, 1L)));
            string Show((int Partition, TKey Key) g) => "p" + g.Partition + "/" + key.Show(g.Key);
            var problems = new List<string>();

            var shards = ((ShardedStreamable<PartitionKey<int>, OracleRow<TKey>>)new ShardedStreamable<PartitionKey<int>, OracleEvent>(new[] { OracleInputs.PartitionedStream() })
                .ReDistribute(new LocalLocationDescriptor(2))
                .Query(s => s.GroupApply(key.Selector, g => g.Count(), (g, c) => new OracleRow<TKey> { Key = g.Key, Value = (long)c }))).Streamables;
            List<OracleMessageRow<PartitionKey<int>, OracleRow<TKey>>>[] rows = null;
            try
            {
                rows = OracleCheck.CollectAll(shards);
            }
            catch (OracleQueryException e)
            {
                problems.Add("[threw] shards: " + e.Message);
            }

            if (rows != null)
            {
                var all = new List<(ValueTuple<int, TKey> Group, long Start, long End, long Fact)>();
                for (int n = 0; n < shards.Length; n++)
                {
                    all.AddRange(OracleCheck.Canonical(rows[n], r => ((r.Key.Key, r.Payload.Key), r.Payload.Value), problems, Show));
                    OracleCheck.Hashes("shard " + n, shards[n], rows[n], OracleInputs.PartitionPunctuations(), problems);
                }

                OracleCheck.SameRows("all shards", expected, all, Show, problems);
            }

            OracleReports.Check(columnar ? OracleReports.PartitionedIngress : OracleReports.None, problems);
            OracleCheck.Pass(cell, problems);
        }

        private static void Aggregated<TKey>(string cell, bool columnar, IStreamable<Empty, OracleRow<TKey>> query, List<(TKey Group, long Start, long End, long Value)> expected, Func<TKey, string> show)
        {
            var problems = new List<string>();
            var rows = Run(query, problems);
            if (rows != null)
            {
                Mode(query, columnar, problems);
                var actual = OracleCheck.Canonical(rows, r => (r.Payload.Key, r.Payload.Value), problems, show);
                OracleCheck.SameRows("output", expected, actual, show, problems);
                OracleCheck.Hashes("output", query, rows, null, problems);
            }

            OracleReports.Check(OracleReports.None, problems);
            OracleCheck.Pass(cell, problems);
        }

        private static List<OracleMessageRow<TK, TP>> Run<TK, TP>(IStreamable<TK, TP> query, List<string> problems)
        {
            try
            {
                return OracleCheck.Collect(query);
            }
            catch (OracleQueryException e)
            {
                problems.Add("[threw] " + e.Message);
                return null;
            }
        }

        private static void Mode<TK, TP>(IStreamable<TK, TP> query, bool columnar, List<string> problems)
        {
            if (query.Properties.IsColumnar != columnar) problems.Add("[mode] the output is " + (columnar ? "not " : string.Empty) + "columnar");
        }
    }

    // Each cell is one operator, one key type, one mode: row, strict columnar, or columnar with fallback to rows
    // allowed. Each cell captures the row-mode reports made while it runs. A cell that would hit a known open fork
    // defect is switched off here, with its issue, and reports as inconclusive; the fix for that issue removes its
    // rows. The run parameter KeyedOutputOracleRunExcluded=1 runs them anyway. A row with no cell names a defect no
    // cell here can reach yet.
    public abstract class KeyedOutputOracleTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal static readonly (string Cell, int Issue, string Reason)[] Exclusions =
        {
            ("ShardedPartitionedInt", 154, "after ReDistribute, a partition punctuation carries the default partition key"),
            ("GroupAggregateCountRecordClassOrNull", 206, "the default comparer throws on a null key whose class implements IEquatable<T>"),
            (null, 149, "not written: the generated Shuffle runs only with reduce arity above 1, and every selector here is total"),
            (null, 145, "not written: columnar partitioned array ingress; the partitioned input here is an observable with int keys"),
        };

        private static readonly OracleKey<OracleStructKeyWithPrivateField> PrivateFieldKey = new OracleKey<OracleStructKeyWithPrivateField>(
            e => new OracleStructKeyWithPrivateField(e.K / 2, e.K % 2), k => k.ToString());

        private static readonly OracleKey<OracleRecordClass> RecordClassOrNullKey = new OracleKey<OracleRecordClass>(
            e => e.K == 0 ? null : new OracleRecordClass(e.K, e.S), k => k == null ? "null" : k.ToString());

        private readonly bool columnar;

        internal KeyedOutputOracleTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.columnar = columnar;

        public TestContext TestContext { get; set; }

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountInt() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountLong() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountString() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountStruct() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountTuple() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountRecordStruct() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountRecordClass() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateSumInt() => this.Cell(c => OracleCells.GroupAggregateSum(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateSumLong() => this.Cell(c => OracleCells.GroupAggregateSum(c, this.columnar, OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateSumString() => this.Cell(c => OracleCells.GroupAggregateSum(c, this.columnar, OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateSumStruct() => this.Cell(c => OracleCells.GroupAggregateSum(c, this.columnar, OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateSumTuple() => this.Cell(c => OracleCells.GroupAggregateSum(c, this.columnar, OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateSumRecordStruct() => this.Cell(c => OracleCells.GroupAggregateSum(c, this.columnar, OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateSumRecordClass() => this.Cell(c => OracleCells.GroupAggregateSum(c, this.columnar, OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplyCountInt() => this.Cell(c => OracleCells.GroupApplyCount(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplyCountLong() => this.Cell(c => OracleCells.GroupApplyCount(c, this.columnar, OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplyCountString() => this.Cell(c => OracleCells.GroupApplyCount(c, this.columnar, OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplyCountStruct() => this.Cell(c => OracleCells.GroupApplyCount(c, this.columnar, OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplyCountTuple() => this.Cell(c => OracleCells.GroupApplyCount(c, this.columnar, OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplyCountRecordStruct() => this.Cell(c => OracleCells.GroupApplyCount(c, this.columnar, OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplyCountRecordClass() => this.Cell(c => OracleCells.GroupApplyCount(c, this.columnar, OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplySumInt() => this.Cell(c => OracleCells.GroupApplySum(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplySumLong() => this.Cell(c => OracleCells.GroupApplySum(c, this.columnar, OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplySumString() => this.Cell(c => OracleCells.GroupApplySum(c, this.columnar, OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplySumStruct() => this.Cell(c => OracleCells.GroupApplySum(c, this.columnar, OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplySumTuple() => this.Cell(c => OracleCells.GroupApplySum(c, this.columnar, OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplySumRecordStruct() => this.Cell(c => OracleCells.GroupApplySum(c, this.columnar, OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupApplySumRecordClass() => this.Cell(c => OracleCells.GroupApplySum(c, this.columnar, OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void NestedGroupApplyCountInt() => this.Cell(c => OracleCells.NestedGroupApplyCount(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void NestedGroupApplyCountLong() => this.Cell(c => OracleCells.NestedGroupApplyCount(c, this.columnar, OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void NestedGroupApplyCountString() => this.Cell(c => OracleCells.NestedGroupApplyCount(c, this.columnar, OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void NestedGroupApplyCountStruct() => this.Cell(c => OracleCells.NestedGroupApplyCount(c, this.columnar, OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void NestedGroupApplyCountTuple() => this.Cell(c => OracleCells.NestedGroupApplyCount(c, this.columnar, OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void NestedGroupApplyCountRecordStruct() => this.Cell(c => OracleCells.NestedGroupApplyCount(c, this.columnar, OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void NestedGroupApplyCountRecordClass() => this.Cell(c => OracleCells.NestedGroupApplyCount(c, this.columnar, OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinInt() => this.Cell(c => OracleCells.Join(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinLong() => this.Cell(c => OracleCells.Join(c, this.columnar, OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinString() => this.Cell(c => OracleCells.Join(c, this.columnar, OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinStruct() => this.Cell(c => OracleCells.Join(c, this.columnar, OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinTuple() => this.Cell(c => OracleCells.Join(c, this.columnar, OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinRecordStruct() => this.Cell(c => OracleCells.Join(c, this.columnar, OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinRecordClass() => this.Cell(c => OracleCells.Join(c, this.columnar, OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotNoWindowInt() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "none", OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotNoWindowLong() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "none", OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotNoWindowString() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "none", OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotNoWindowStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "none", OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotNoWindowTuple() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "none", OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotNoWindowRecordStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "none", OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotNoWindowRecordClass() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "none", OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotDuration10Int() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "duration10", OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotDuration10Long() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "duration10", OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotDuration10String() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "duration10", OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotDuration10Struct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "duration10", OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotDuration10Tuple() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "duration10", OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotDuration10RecordStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "duration10", OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotDuration10RecordClass() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "duration10", OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotHoppingInt() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "hopping10by5", OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotHoppingLong() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "hopping10by5", OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotHoppingString() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "hopping10by5", OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotHoppingStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "hopping10by5", OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotHoppingTuple() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "hopping10by5", OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotHoppingRecordStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "hopping10by5", OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotHoppingRecordClass() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "hopping10by5", OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotTumblingInt() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "tumbling10", OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotTumblingLong() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "tumbling10", OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotTumblingString() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "tumbling10", OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotTumblingStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "tumbling10", OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotTumblingTuple() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "tumbling10", OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotTumblingRecordStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "tumbling10", OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotTumblingRecordClass() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "tumbling10", OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotInfiniteInt() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "infinite", OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotInfiniteLong() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "infinite", OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotInfiniteString() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "infinite", OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotInfiniteStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "infinite", OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotInfiniteTuple() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "infinite", OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotInfiniteRecordStruct() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "infinite", OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void SnapshotInfiniteRecordClass() => this.Cell(c => OracleCells.PartitionedSnapshot(c, this.columnar, "infinite", OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedInt() => this.Cell(c => OracleCells.Sharded(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedLong() => this.Cell(c => OracleCells.Sharded(c, this.columnar, OracleKeys.Long));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedString() => this.Cell(c => OracleCells.Sharded(c, this.columnar, OracleKeys.String));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedStruct() => this.Cell(c => OracleCells.Sharded(c, this.columnar, OracleKeys.Struct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedTuple() => this.Cell(c => OracleCells.Sharded(c, this.columnar, OracleKeys.Tuple));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedRecordStruct() => this.Cell(c => OracleCells.Sharded(c, this.columnar, OracleKeys.RecordStruct));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedRecordClass() => this.Cell(c => OracleCells.Sharded(c, this.columnar, OracleKeys.RecordClass));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedTupleInAnotherProcess() => this.Cell(c => OracleCells.ShardedTupleInAnotherProcess(c, this.columnar));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void ShardedPartitionedInt() => this.Cell(c => OracleCells.ShardedPartitioned(c, this.columnar, OracleKeys.Int));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountStructWithPrivateField() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, PrivateFieldKey));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void JoinStructWithPrivateField() => this.Cell(c => OracleCells.Join(c, this.columnar, PrivateFieldKey));

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void GroupAggregateCountRecordClassOrNull() => this.Cell(c => OracleCells.GroupAggregateCount(c, this.columnar, RecordClassOrNullKey));

        private void Cell(Action<string> run, [CallerMemberName] string name = null)
        {
            string cell = this.GetType().Name + "." + name;
            var exclusion = Exclusions.FirstOrDefault(x => x.Cell == name);
            if (exclusion.Cell != null && !this.RunExcluded())
            {
                Assert.Inconclusive(cell + ": excluded, #" + exclusion.Issue + ": " + exclusion.Reason);
            }

            using (OracleReports.Capture())
            {
                run(cell);
            }
        }

        private bool RunExcluded()
            => this.TestContext != null && this.TestContext.Properties.Contains("KeyedOutputOracleRunExcluded")
                && (this.TestContext.Properties["KeyedOutputOracleRunExcluded"] as string) == "1";
    }

    [TestClass]
    public class KeyedOutputOracleTestsRow : KeyedOutputOracleTestsBase
    {
        public KeyedOutputOracleTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class KeyedOutputOracleTestsColumnarStrict : KeyedOutputOracleTestsBase
    {
        public KeyedOutputOracleTestsColumnarStrict() : base(true, true) { }
    }

    // Columnar, with fallback to rows allowed: the same cells, which expect the same reports as in strict mode.
    [TestClass]
    public class KeyedOutputOracleTestsColumnarFallback : KeyedOutputOracleTestsBase
    {
        public KeyedOutputOracleTestsColumnarFallback() : base(true, false) { }
    }

    // The other process of ShardedTupleInAnotherProcess: this assembly, started through Program.Main with the cell's
    // mode. The cell waits for it with no time limit; a crash fails the cell.
    internal static class KeyedOutputOracleChild
    {
        public const string Flag = "--keyed-output-oracle-child";

        // ARGS[1] and ARGS[2] set ForceRowBasedExecution and DontFallBackToRowBasedExecution. Prints one line and exits.
        public static void RunChild(string[] args)
        {
            string line;
            try
            {
                using (new ConfigModifier().ForceRowBasedExecution(bool.Parse(args[1])).DontFallBackToRowBasedExecution(bool.Parse(args[2])).Modify())
                {
                    var (shards, hashes, _) = OracleCells.ShardHashes(OracleKeys.Tuple);
                    line = OracleCells.Settings(shards) + "\t" + hashes;
                }
            }
            catch (Exception e)
            {
                line = "threw " + e.ToString().Replace('\n', ' ');
            }

            Console.WriteLine(line);
            Console.Out.Flush();
            Environment.Exit(0);
        }

        // "exit CODE: LINE", or the child's whole stderr when it printed no line.
        public static string Start()
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add(typeof(KeyedOutputOracleChild).Assembly.Location);
            start.ArgumentList.Add(Flag);
            start.ArgumentList.Add(Config.ForceRowBasedExecution.ToString());
            start.ArgumentList.Add(Config.CodegenOptions.DontFallBackToRowBasedExecution.ToString());
            using var child = System.Diagnostics.Process.Start(start);
            var output = child.StandardOutput.ReadToEndAsync();
            var error = child.StandardError.ReadToEndAsync();
            child.WaitForExit();
            var line = output.Result.Trim();
            return "exit " + child.ExitCode + ": " + (line.Length == 0 ? "no line; " + error.Result.Trim() : line);
        }
    }

    // The input fixtures themselves, checked without Trill: every key appears, has overlapping events, and joins
    // at least twice at different times, so that a split, a merge, a lost row or a mis-pairing changes the rows.
    [TestClass]
    public class KeyedOutputOracleInputTests
    {
        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void EveryKeyHasOverlappingEvents()
        {
            foreach (var input in new[] { OracleInputs.Left, OracleInputs.Right, OracleInputs.Partitioned })
            {
                foreach (var g in input.GroupBy(e => (e.Partition, e.Payload.K)))
                {
                    Assert.IsTrue(g.Any(a => g.Any(b => a.Payload.Id != b.Payload.Id && a.Start <= b.Start && b.Start < a.End)), "key " + g.Key + " has no overlapping events");
                }

                foreach (var part in input.GroupBy(e => e.Partition))
                {
                    Assert.AreEqual(OracleInputs.KeyCount, part.Select(e => e.Payload.K).Distinct().Count(), "keys in partition " + part.Key);
                }
            }

            CollectionAssert.AreEquivalent(OracleInputs.Partitions, OracleInputs.Partitioned.Select(e => e.Partition).Distinct().ToArray());
        }

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void EveryKeyJoinsTwiceAtDifferentTimes()
        {
            var pairs = OracleModel.Join(OracleInputs.Left, OracleInputs.Right, e => e.K);
            for (int k = 0; k < OracleInputs.KeyCount; k++)
            {
                Assert.IsTrue(pairs.Where(p => p.Group == k).Select(p => p.Start).Distinct().Count() >= 2, "key " + k);
            }
        }

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void LongKeysPairUpOnTheirLowHalf()
        {
            for (int k = 0; k < OracleInputs.KeyCount; k += 2)
            {
                long a = OracleInputs.Event(0, k, 0, 0).L, b = OracleInputs.Event(0, k + 1, 0, 0).L;
                Assert.AreNotEqual(a, b);
                Assert.AreEqual((int)a, (int)b);
            }
        }

        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void EveryPartitionPunctuationMovesTimeForwardUnderEveryShape()
        {
            // Both schedules are non-empty, and every input passes every punctuation time.
            Assert.IsTrue(OracleInputs.PunctuationTimes.Length > 0 && OracleInputs.PartitionPunctuationTimes.Length > 0);
            Assert.IsTrue(new[] { OracleInputs.Left, OracleInputs.Right }.All(i => OracleInputs.PunctuationTimes.All(t => t <= i.Max(e => e.Start))));
            Assert.AreEqual(OracleInputs.Partitions.Length * OracleInputs.PartitionPunctuationTimes.Length, OracleInputs.PartitionPunctuations().Count);
            foreach (var shape in new[] { "none", "duration10", "hopping10by5", "tumbling10", "infinite" })
            {
                foreach (var p in OracleInputs.PartitionPunctuationTimes)
                {
                    Assert.IsTrue(OracleInputs.Partitioned.Where(e => e.Start < p).All(e => OracleModel.Shape(shape, e.Start, e.End).Start < p), shape + " " + p);
                }
            }
        }

        // In the fixtures, the string keys of one key index are equal by value but are distinct objects, and keys of
        // different indexes differ, in every input and across them.
        [TestMethod, TestCategory("Gated"), TestCategory("KeyedOutputOracle")]
        public void EqualStringKeysAreDistinctObjects()
        {
            var all = OracleInputs.Left.Concat(OracleInputs.Right).Concat(OracleInputs.Partitioned).ToList();
            foreach (var g in all.GroupBy(e => e.Payload.K))
            {
                var first = g.First().Payload.S;
                Assert.IsTrue(g.All(e => string.Equals(e.Payload.S, first, StringComparison.Ordinal)), "key " + g.Key + ": string keys differ by value");
                Assert.IsTrue(g.Any(e => !ReferenceEquals(e.Payload.S, first)), "key " + g.Key + ": string keys are one object");
            }

            Assert.AreEqual(OracleInputs.KeyCount, all.Select(e => e.Payload.S).Distinct(StringComparer.Ordinal).Count(), "distinct string keys");
        }
    }
}
