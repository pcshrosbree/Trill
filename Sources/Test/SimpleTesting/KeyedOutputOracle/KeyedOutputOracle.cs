using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

// StyleCop 1.0.2 predates tuple and positional-record syntax.
#pragma warning disable SA1008, SA1009, SA1313

namespace SimpleTesting
{
    // The keyed-output oracle. Each cell runs one keyed query and checks it against values computed here, in plain
    // C# over the input events with .NET's equality on the keys:
    // - rows: the same groups, and per group the same multiset of (start, end, payload);
    // - hashes: a data row's hash is the stream comparer's hash of its key; on a partitioned stream a
    //   punctuation's is its partition's and a low watermark's is 0; on a stream with no partitions a
    //   punctuation's is 0; a control row of any other kind is reported;
    // - punctuations: on a partitioned stream, each partition gets one per input punctuation, at the time the
    //   lifetime shape gives it (tumbling moves 15 to 20 and 25 to 30);
    // - row mode: the reports Config.RowModeReporter gets while the cell runs, by operator type and reason, are
    //   exactly the ones the cell expects (OracleReports).
    //
    // The one canonical form: an end edge and the open start edge of the same group, start time and payload become
    // the interval they stand for, and an open start edge ends at infinity. Nothing else is merged, so a split
    // group, two merged groups or a lost row changes some group's multiset; an end edge that closes nothing is
    // reported.
    public struct OracleEvent
    {
        public int Id;
        public int K;
        public int V;
        public int I;
        public long L;
        public string S;
    }

    public struct OracleStructKey
    {
        public int A;
        public int B;
    }

    public record struct OracleRecordStruct(int A, long B);

    public record OracleRecordClass(int A, string B);

    public struct OracleRow<TKey>
    {
        public TKey Key;
        public long Value;
    }

    public struct OracleInnerRow
    {
        public int Inner;
        public long Value;
    }

    public struct OracleNestedRow<TKey>
    {
        public TKey Outer;
        public int Inner;
        public long Value;
    }

    public struct OracleJoinRow
    {
        public int L;
        public int R;
    }

    public struct OracleMessageRow<TKey, TPayload>
    {
        public long Sync;
        public long Other;
        public TKey Key;
        public int Hash;
        public bool IsData;
        public TPayload Payload;
    }

    // Every key type is a one-to-one function of the event's key index K, so all types group the same events.
    // Long keys 2n and 2n + 1 differ only in the high half; struct and tuple keys pair up the same way.
    public static class OracleKeys
    {
        public static readonly OracleKey<int> Int = new OracleKey<int>(e => e.K, k => k.ToString(CultureInfo.InvariantCulture));

        public static readonly OracleKey<long> Long = new OracleKey<long>(e => e.L, k => "0x" + k.ToString("X", CultureInfo.InvariantCulture));

        public static readonly OracleKey<string> String = new OracleKey<string>(e => e.S, k => k);

        public static readonly OracleKey<OracleStructKey> Struct = new OracleKey<OracleStructKey>(
            e => new OracleStructKey { A = e.K / 2, B = e.K % 2 }, k => "(" + k.A + "," + k.B + ")");

        public static readonly OracleKey<ValueTuple<int, int>> Tuple = new OracleKey<ValueTuple<int, int>>(
            e => new ValueTuple<int, int>(e.K / 2, e.K % 2), k => k.ToString());

        public static readonly OracleKey<OracleRecordStruct> RecordStruct = new OracleKey<OracleRecordStruct>(
            e => new OracleRecordStruct(e.K, e.L), k => k.ToString());

        public static readonly OracleKey<OracleRecordClass> RecordClass = new OracleKey<OracleRecordClass>(
            e => new OracleRecordClass(e.K, e.S), k => k.ToString());
    }

    public sealed class OracleKey<TKey>
    {
        internal OracleKey(Expression<Func<OracleEvent, TKey>> selector, Func<TKey, string> show)
        {
            this.Selector = selector;
            this.Of = selector.Compile();
            this.Show = show;
        }

        public Expression<Func<OracleEvent, TKey>> Selector { get; }

        public Func<OracleEvent, TKey> Of { get; }

        public Func<TKey, string> Show { get; }
    }

    public struct OracleInterval
    {
        public int Partition;
        public long Start;
        public long End;
        public OracleEvent Payload;
    }

    public static class OracleInputs
    {
        public const int KeyCount = 6;

        public static readonly long[] PunctuationTimes = { 10, 20, 30 };

        // Each is 5 past a multiple of 10, and no event starts in the 4 ticks before one, so that under every
        // partitioned shape a punctuation moves its partition's time forward: the tumbling pipe forwards only a
        // punctuation that does.
        public static readonly long[] PartitionPunctuationTimes = { 15, 25 };

        public static readonly int[] Partitions = { 1, 2 };

        public static readonly OracleInterval[] Left = Generate(11, 0, 40, 0, new long[0]);

        public static readonly OracleInterval[] Right = Generate(29, 0, 40, 1000, new long[0]);

        public static readonly OracleInterval[] Partitioned = Generate(47, 1, 24, 2000, PartitionPunctuationTimes)
            .Concat(Generate(61, 2, 24, 3000, PartitionPunctuationTimes)).OrderBy(e => e.Start).ThenBy(e => e.Partition).ToArray();

        public static OracleEvent Event(int id, int k, int v, int i) => new OracleEvent
        {
            Id = id,
            K = k,
            V = v,
            I = i,
            L = ((long)(k % 2) << 32) | (uint)(k / 2),
            S = string.Concat("key", k.ToString(CultureInfo.InvariantCulture)),
        };

        // Events come in pairs with one key, the second starting while the first is alive; the pairs take the keys
        // in a shuffled order, every key once in each round of KeyCount pairs. A fixed linear congruential
        // generator, so that the input never depends on System.Random.
        private static OracleInterval[] Generate(uint seed, int partition, int count, int idBase, long[] gaps)
        {
            uint state = seed;
            int Next(int n)
            {
                state = unchecked((state * 1664525) + 1013904223);
                return (int)((state >> 8) % (uint)n);
            }

            var result = new OracleInterval[count];
            var order = new int[KeyCount];
            long t = 0;
            for (int n = 0; n < count; n++)
            {
                int pair = n / 2;
                if (n % 2 == 0 && pair % KeyCount == 0)
                {
                    for (int j = 0; j < KeyCount; j++) order[j] = j;
                    for (int j = KeyCount - 1; j > 0; j--)
                    {
                        int r = Next(j + 1);
                        (order[j], order[r]) = (order[r], order[j]);
                    }
                }

                t += Next(n % 2 == 0 ? 4 : 3);
                foreach (var p in gaps)
                {
                    if (p - 5 < t && t < p) t = p;
                }

                long duration = 3 + Next(10);
                result[n] = new OracleInterval { Partition = partition, Start = t, End = t + duration, Payload = Event(idBase + n, order[pair % KeyCount], 1 + Next(9), Next(2)) };
            }

            return result;
        }

        // The events in start-time order, with a punctuation at each of PunctuationTimes that the events pass.
        public static IStreamable<Empty, OracleEvent> Stream(OracleInterval[] input)
        {
            var events = new List<StreamEvent<OracleEvent>>();
            int next = 0;
            foreach (var e in input)
            {
                while (next < PunctuationTimes.Length && PunctuationTimes[next] <= e.Start)
                    events.Add(StreamEvent.CreatePunctuation<OracleEvent>(PunctuationTimes[next++]));
                events.Add(StreamEvent.CreateInterval(e.Start, e.End, e.Payload));
            }

            return events.ToObservable().ToStreamable();
        }

        // Each partition gets its own punctuations at PartitionPunctuationTimes; a low watermark follows the last event.
        public static IStreamable<PartitionKey<int>, OracleEvent> PartitionedStream()
        {
            var events = new List<PartitionedStreamEvent<int, OracleEvent>>();
            var next = Partitions.ToDictionary(p => p, p => 0);
            foreach (var e in Partitioned)
            {
                while (next[e.Partition] < PartitionPunctuationTimes.Length && PartitionPunctuationTimes[next[e.Partition]] <= e.Start)
                    events.Add(PartitionedStreamEvent.CreatePunctuation<int, OracleEvent>(e.Partition, PartitionPunctuationTimes[next[e.Partition]++]));
                events.Add(PartitionedStreamEvent.CreateInterval(e.Partition, e.Start, e.End, e.Payload));
            }

            events.Add(PartitionedStreamEvent.CreateLowWatermark<int, OracleEvent>(Partitioned.Max(e => e.Start) + 1));
            return events.ToObservable().ToStreamable();
        }

        // (partition, time) of each punctuation PartitionedStream() sends, after a shape: a lifetime shape moves a
        // punctuation's time as it moves a start time (as AlterEventLifetime's start-time selector does).
        public static List<(int Partition, long Time)> PartitionPunctuations(string shape = "none")
            => Partitions.SelectMany(p => PartitionPunctuationTimes.Where(t => t <= Partitioned.Where(e => e.Partition == p).Max(e => e.Start))
                .Select(t => (p, OracleModel.Shape(shape, t, t + 1).Start))).ToList();
    }

    public static class OracleModel
    {
        // Snapshot semantics per group: between two consecutive start or end times of the group's events, one row
        // whose value is the aggregate over the events alive there; no row where none is alive.
        public static List<(TGroup Group, long Start, long End, long Value)> Snapshot<TGroup>(IEnumerable<(TGroup Group, long Start, long End, long Weight)> lifetimes)
        {
            var result = new List<(TGroup, long, long, long)>();
            foreach (var g in lifetimes.GroupBy(l => l.Group))
            {
                var items = g.ToList();
                var times = items.Select(i => i.Start)
                    .Concat(items.Where(i => i.End != StreamEvent.InfinitySyncTime).Select(i => i.End))
                    .Distinct().OrderBy(t => t).ToList();
                for (int n = 0; n < times.Count; n++)
                {
                    long t = times[n];
                    var alive = items.Where(i => i.Start <= t && t < i.End).ToList();
                    if (alive.Count == 0) continue;
                    long end = n + 1 < times.Count ? times[n + 1] : StreamEvent.InfinitySyncTime;
                    result.Add((g.Key, t, end, alive.Sum(i => i.Weight)));
                }
            }

            return result;
        }

        public static List<(TKey Group, long Start, long End, (int L, int R) Pair)> Join<TKey>(OracleInterval[] left, OracleInterval[] right, Func<OracleEvent, TKey> key)
        {
            var result = new List<(TKey, long, long, (int, int))>();
            foreach (var l in left)
            {
                foreach (var r in right)
                {
                    if (!EqualityComparer<TKey>.Default.Equals(key(l.Payload), key(r.Payload))) continue;
                    long start = Math.Max(l.Start, r.Start);
                    long end = Math.Min(l.End, r.End);
                    if (start < end) result.Add((key(l.Payload), start, end, (l.Payload.Id, r.Payload.Id)));
                }
            }

            return result;
        }

        // The lifetime each partitioned shape gives an input interval.
        public static (long Start, long End) Shape(string shape, long start, long end)
        {
            switch (shape)
            {
                case "none": return (start, end);
                case "duration10": return (start, start + 10);
                case "hopping10by5": return (Ceiling(start, 5), Ceiling(start, 5) + 10);
                case "tumbling10": return (Ceiling(start, 10), Ceiling(start, 10) + 10);
                case "infinite": return (start, StreamEvent.InfinitySyncTime);
                default: throw new ArgumentException(shape);
            }
        }

        private static long Ceiling(long t, long period) => (t + period - 1) / period * period;
    }

    public static class OracleCheck
    {
        public static List<OracleMessageRow<TKey, TPayload>> Collect<TKey, TPayload>(IStreamable<TKey, TPayload> query)
        {
            var rows = new List<OracleMessageRow<TKey, TPayload>>();
            Exception failure = null;
            bool completed = false;
            try
            {
                using (query.ToStreamMessageObservable().Subscribe(b => Read(b, rows), e => failure = e, () => completed = true))
                {
                }
            }
            catch (Exception e)
            {
                failure = e;
            }

            if (failure != null) throw new OracleQueryException(Describe(failure), failure);
            if (!completed) throw new OracleQueryException("the query did not complete", null);
            return rows;
        }

        // Subscribes every stream before any row flows: a shuffle starts its source only when all its outputs
        // have subscribed.
        public static List<OracleMessageRow<TKey, TPayload>>[] CollectAll<TKey, TPayload>(IStreamable<TKey, TPayload>[] queries)
        {
            var rows = queries.Select(q => new List<OracleMessageRow<TKey, TPayload>>()).ToArray();
            var completed = new bool[queries.Length];
            Exception failure = null;
            var subscriptions = new List<IDisposable>();
            try
            {
                for (int n = 0; n < queries.Length; n++)
                {
                    int shard = n;
                    subscriptions.Add(queries[n].ToStreamMessageObservable().Subscribe(b => Read(b, rows[shard]), e => failure = e, () => completed[shard] = true));
                }
            }
            catch (Exception e)
            {
                failure = e;
            }
            finally
            {
                foreach (var s in subscriptions) s.Dispose();
            }

            if (failure != null) throw new OracleQueryException(Describe(failure), failure);
            if (!completed.All(c => c)) throw new OracleQueryException("a shard's query did not complete", null);
            return rows;
        }

        private static void Read<TKey, TPayload>(StreamMessage<TKey, TPayload> b, List<OracleMessageRow<TKey, TPayload>> rows)
        {
            for (int i = 0; i < b.Count; i++)
            {
                bool isData = (b.bitvector.col[i >> 6] & (1L << (i & 0x3f))) == 0;
                rows.Add(new OracleMessageRow<TKey, TPayload>
                {
                    Sync = b.vsync.col[i],
                    Other = b.vother.col[i],
                    Key = b.key.col[i],
                    Hash = b.hash.col[i],
                    IsData = isData,
                    Payload = isData ? b[i] : default,
                });
            }

            b.Free();
        }

        private static string Describe(Exception e)
        {
            while (e.InnerException != null && (e is AggregateException || e is System.Reflection.TargetInvocationException)) e = e.InnerException;
            var frame = (e.StackTrace ?? string.Empty).Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Contains("Microsoft.StreamProcessing")) ?? "(no engine frame)";
            return "threw " + e.GetType().Name + ": " + (e.Message ?? string.Empty).Split('\n')[0] + " " + frame;
        }

        // The canonical form described at the top of this file.
        public static List<(TGroup Group, long Start, long End, TFact Fact)> Canonical<TKey, TPayload, TGroup, TFact>(
            IEnumerable<OracleMessageRow<TKey, TPayload>> rows, Func<OracleMessageRow<TKey, TPayload>, (TGroup, TFact)> project, List<string> problems, Func<TGroup, string> show)
        {
            var result = new List<(TGroup, long, long, TFact)>();
            var open = new Dictionary<(TGroup, long, TFact), int>();
            foreach (var row in rows.Where(r => r.IsData))
            {
                var (group, fact) = project(row);
                if (row.Other == StreamEvent.InfinitySyncTime)
                {
                    open.TryGetValue((group, row.Sync, fact), out int c);
                    open[(group, row.Sync, fact)] = c + 1;
                }
                else if (row.Other > row.Sync)
                {
                    result.Add((group, row.Sync, row.Other, fact));
                }
                else if (open.TryGetValue((group, row.Other, fact), out int c) && c > 0)
                {
                    open[(group, row.Other, fact)] = c - 1;
                    result.Add((group, row.Other, row.Sync, fact));
                }
                else
                {
                    problems.Add("[rows] an end edge at " + row.Sync + " for group " + show(group) + " started at " + row.Other + " (" + fact + ") closes no start edge");
                }
            }

            foreach (var o in open)
            {
                for (int n = 0; n < o.Value; n++) result.Add((o.Key.Item1, o.Key.Item2, StreamEvent.InfinitySyncTime, o.Key.Item3));
            }

            return result;
        }

        // Equal group sets, and per group an equal multiset of rows.
        public static void SameRows<TGroup, TFact>(
            string where, IEnumerable<(TGroup Group, long Start, long End, TFact Fact)> expected, IEnumerable<(TGroup Group, long Start, long End, TFact Fact)> actual, Func<TGroup, string> show, List<string> problems)
        {
            // Keyed by a one-member tuple, so that a null group is a key like any other.
            var want = expected.GroupBy(r => r.Group).ToDictionary(g => new ValueTuple<TGroup>(g.Key), g => g.Select(r => (r.Start, r.End, r.Fact)).ToList());
            var got = actual.GroupBy(r => r.Group).ToDictionary(g => new ValueTuple<TGroup>(g.Key), g => g.Select(r => (r.Start, r.End, r.Fact)).ToList());
            foreach (var g in want.Keys.Where(k => !got.ContainsKey(k))) problems.Add("[rows] " + where + ": group " + show(g.Item1) + " is missing");
            foreach (var g in got.Keys.Where(k => !want.ContainsKey(k))) problems.Add("[rows] " + where + ": group " + show(g.Item1) + " is not expected");
            foreach (var g in want.Keys.Where(got.ContainsKey))
            {
                var missing = Minus(want[g], got[g]);
                var extra = Minus(got[g], want[g]);
                if (missing.Count > 0 || extra.Count > 0)
                {
                    problems.Add("[rows] " + where + ": group " + show(g.Item1) + " lacks " + Rows(missing) + " and has extra " + Rows(extra));
                }
            }
        }

        private static List<T> Minus<T>(List<T> a, List<T> b)
        {
            var left = b.GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());
            var result = new List<T>();
            foreach (var x in a)
            {
                if (left.TryGetValue(x, out int c) && c > 0) left[x] = c - 1;
                else result.Add(x);
            }

            return result;
        }

        private static string Rows<T>(List<(long Start, long End, T Fact)> rows)
            => rows.Count == 0 ? "nothing" : string.Join(" ", rows.OrderBy(r => r.Start).ThenBy(r => r.End).Select(r => "[" + r.Start + "," + (r.End == StreamEvent.InfinitySyncTime ? "inf" : r.End.ToString(CultureInfo.InvariantCulture)) + ")=" + r.Fact));

        // Data rows: the stream comparer's hash of the key. Control rows, by kind: a punctuation's hash is 0 on a
        // stream with no partitions; on a partitioned stream, a low watermark's hash is 0, and the punctuations are
        // the expected multiset of (partition, time), each with its partition's hash. A row whose bit is set but
        // whose other time is a data row's (0 or more) is a deleted row, which the egress skips (as
        // TemporalEgressPipe does), so it is not checked. Any other control row is an unknown kind.
        public static void Hashes<TKey, TPayload>(
            string where, IStreamable<TKey, TPayload> query, List<OracleMessageRow<TKey, TPayload>> rows, List<(int Partition, long Time)> partitionPunctuations, List<string> problems)
        {
            var hash = query.Properties.KeyEqualityComparer.GetGetHashCodeExpr().Compile();
            bool partitioned = typeof(TKey).IsGenericType && typeof(TKey).GetGenericTypeDefinition() == typeof(PartitionKey<>);
            var seen = new List<(int Partition, long Time)>();
            int dataBad = 0;
            string dataExample = null;
            foreach (var row in rows)
            {
                if (row.IsData)
                {
                    int want = hash(row.Key);
                    if (row.Hash != want)
                    {
                        dataBad++;
                        dataExample = dataExample ?? ("at " + row.Sync + " carries " + row.Hash + ", the comparer gives " + want);
                    }
                }
                else if (row.Other >= 0)
                {
                    continue;
                }
                else if (row.Other == StreamEvent.PunctuationOtherTime && !partitioned)
                {
                    if (row.Hash != 0) problems.Add("[control hash] " + where + ": the punctuation at " + row.Sync + " carries hash " + row.Hash + " on a stream with no partitions, not 0");
                }
                else if (row.Other == StreamEvent.PunctuationOtherTime)
                {
                    int p = ((PartitionKey<int>)(object)row.Key).Key;
                    seen.Add((p, row.Sync));
                    int want = hash(row.Key);
                    if (row.Hash != want) problems.Add("[punctuation hash] " + where + ": the punctuation of partition " + p + " at " + row.Sync + " carries hash " + row.Hash + ", the comparer gives " + want);
                }
                else if (row.Other == PartitionedStreamEvent.LowWatermarkOtherTime && partitioned)
                {
                    if (row.Hash != 0) problems.Add("[low watermark hash] " + where + ": the low watermark at " + row.Sync + " carries hash " + row.Hash + ", not 0");
                }
                else
                {
                    problems.Add("[control kind] " + where + ": a control row at " + row.Sync + " has other time " + row.Other + ", which is no punctuation" + (partitioned ? " or low watermark" : " on a stream with no partitions"));
                }
            }

            if (dataBad > 0) problems.Add("[data hash] " + where + ": " + dataBad + " data rows carry a hash that is not the comparer's; the first " + dataExample);
            if (partitioned && partitionPunctuations != null)
            {
                foreach (var p in partitionPunctuations.Select(x => x.Partition).Union(seen.Select(x => x.Partition)).OrderBy(p => p))
                {
                    var want = partitionPunctuations.Where(x => x.Partition == p).Select(x => x.Time).OrderBy(t => t).ToList();
                    var got = seen.Where(x => x.Partition == p).Select(x => x.Time).OrderBy(t => t).ToList();
                    if (want.Count != got.Count) problems.Add("[punctuation count] " + where + ": partition " + p + " gets " + got.Count + " punctuations, expected " + want.Count);
                    else if (!want.SequenceEqual(got)) problems.Add("[punctuation time] " + where + ": partition " + p + " gets punctuations at " + string.Join(" ", got) + ", expected " + string.Join(" ", want));
                }
            }
        }

        // The message opens with the count of each kind of problem, then shows the first few.
        public static void Pass(string cell, List<string> problems)
        {
            if (problems.Count == 0) return;
            var kinds = problems.GroupBy(p => p.Substring(0, p.IndexOf(']') + 1)).Select(g => g.Key + " x" + g.Count());
            Assert.Fail(cell + ": " + string.Join(", ", kinds) + ": " + string.Join(" | ", problems.Take(8)));
        }
    }

    // The row-mode reports made while a cell runs. The test classes capture them around each cell; the cell compares
    // them with the reports it expects, as multisets of (operator type, reason), never by message text. A shuffle
    // that picks a row pipe at Subscribe reports there while the stream's properties still say columnar, so the
    // output's IsColumnar alone does not show it.
    public static class OracleReports
    {
        public static readonly (Type Operator, RowModeReason Reason)[] None = { };

        // Known limit, not wanted behaviour (#234): a partitioned ingress from an observable runs in rows in every
        // mode, so in a columnar mode a cell over it reports that ingress. AlterEventDuration fuses into the ingress,
        // and the fused ingress reports too.
        public static readonly (Type Operator, RowModeReason Reason)[] PartitionedIngress =
        {
            (typeof(PartitionedStreamEventIngressStreamable<int, OracleEvent>), RowModeReason.PartitionedStream),
        };

        public static readonly (Type Operator, RowModeReason Reason)[] PartitionedIngressFused =
        {
            (typeof(PartitionedStreamEventIngressStreamable<int, OracleEvent>), RowModeReason.PartitionedStream),
            (typeof(PartitionedStreamEventIngressStreamableFused<int, OracleEvent, OracleEvent>), RowModeReason.PartitionedStream),
        };

        private static ConcurrentQueue<RowModeReport> captured;

        // Sets the hook until the result is disposed, then puts back the hook it replaced.
        public static IDisposable Capture()
        {
            var saved = Config.RowModeReporter;
            var queue = new ConcurrentQueue<RowModeReport>();
            captured = queue;
            Config.RowModeReporter = queue.Enqueue;
            return new Restore(saved);
        }

        // No reports are made under ForceRowBasedExecution, so a cell in row mode expects none.
        public static void Check(IEnumerable<(Type Operator, RowModeReason Reason)> expected, List<string> problems)
        {
            if (captured == null) throw new InvalidOperationException("no row-mode report capture is active");
            var got = captured.Select(r => (r.Operator.GetType(), r.Reason)).ToList();
            var want = expected.ToList();
            foreach (var k in got.Union(want))
            {
                int g = got.Count(x => x.Equals(k)), w = want.Count(x => x.Equals(k));
                if (g != w) problems.Add("[row mode] " + Name(k.Item1) + " (" + k.Item2 + ") reported " + g + " times, expected " + w);
            }
        }

        private static string Name(Type t)
        {
            if (!t.IsGenericType) return t.Name;
            return t.Name.Substring(0, t.Name.IndexOf('`')) + "<" + string.Join(",", t.GetGenericArguments().Select(Name)) + ">";
        }

        private sealed class Restore : IDisposable
        {
            private readonly Action<RowModeReport> saved;

            public Restore(Action<RowModeReport> saved) => this.saved = saved;

            public void Dispose()
            {
                Config.RowModeReporter = this.saved;
                captured = null;
            }
        }
    }

    public sealed class OracleQueryException : Exception
    {
        public OracleQueryException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
