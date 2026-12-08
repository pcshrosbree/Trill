using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // The order census. C# looks for an extension method scope by scope, from the call outward, and in each scope
    // first among the types it declares, then among the namespaces it imports. The suite's files import System.Linq and
    // Microsoft.StreamProcessing at the top of the file, outside namespace SimpleTesting, so x.SequenceEqual(y) and
    // stream.ToStreamEventObservable() with at most a reshaping policy, written in this namespace or one nested in it,
    // bind to the methods below. Explicit static calls and code in other namespaces do not. With TRILL_ORDER_CENSUS
    // unset, empty or "strict", each method counts the call and hands it to LINQ's SequenceEqual or the library's
    // ToStreamEventObservable. A call on two arrays in a file that imports System bound before to MemoryExtensions'
    // span overload (C# 14); LINQ gives the same answer there, except that it throws on a null array where the span
    // overload read an empty span. The variable's other values:
    // - diagnostic: a SequenceEqual over stream events that fails on order alone is classified and logged, and passes
    //   if the difference is of kind (i), (ii) or both (OrderClassifier);
    // - record: as diagnostic, and every ToStreamEventObservable writes its output, in order, as a transcript;
    // - replay: as diagnostic, and every ToStreamEventObservable compares its output with the recorded transcript of the
    //   same call (TRILL_ORDER_CENSUS_BASE) and, for kinds (i) and (ii), hands it on in the recorded order.
    // Records and transcripts go to TRILL_ORDER_CENSUS_DIR.
    public static class OrderCensus
    {
        public const string ModeVariable = "TRILL_ORDER_CENSUS";
        public const string DirVariable = "TRILL_ORDER_CENSUS_DIR";
        public const string BaseVariable = "TRILL_ORDER_CENSUS_BASE";

        private static readonly object Gate = new object();
        private static long sequenceEqualCalls;
        private static long egressCalls;
        private static int ordinal;

        public static CensusMode Mode { get; } = ReadMode(Environment.GetEnvironmentVariable(ModeVariable));

        public static long SequenceEqualCalls => Interlocked.Read(ref sequenceEqualCalls);

        public static long EgressCalls => Interlocked.Read(ref egressCalls);

        public static CensusMode ReadMode(string value)
        {
            switch (value)
            {
                case null:
                case "":
                case "strict":
                    return CensusMode.Off;
                case "diagnostic":
                    return CensusMode.Diagnostic;
                case "record":
                    return CensusMode.Record;
                case "replay":
                    return CensusMode.Replay;
                default:
                    throw new InvalidOperationException(ModeVariable + " is '" + value + "'; expected strict, diagnostic, record or replay");
            }
        }

        public static bool SequenceEqual<T>(this IEnumerable<T> first, IEnumerable<T> second)
        {
            Interlocked.Increment(ref sequenceEqualCalls);
            if (Mode == CensusMode.Off)
            {
                return Enumerable.SequenceEqual(first, second);
            }

            return Compare(first, second, WriteRecord);
        }

        public static IObservable<StreamEvent<TPayload>> ToStreamEventObservable<TPayload>(
            this IStreamable<Empty, TPayload> stream,
            ReshapingPolicy reshapingPolicy = ReshapingPolicy.None)
        {
            Interlocked.Increment(ref egressCalls);
            var output = Streamable.ToStreamEventObservable(stream, reshapingPolicy);
            return Mode == CensusMode.Record || Mode == CensusMode.Replay ? Watch(output, Describe) : output;
        }

        public static IObservable<PartitionedStreamEvent<TKey, TPayload>> ToStreamEventObservable<TKey, TPayload>(
            this IStreamable<PartitionKey<TKey>, TPayload> stream,
            ReshapingPolicy reshapingPolicy = ReshapingPolicy.None)
        {
            Interlocked.Increment(ref egressCalls);
            var output = Streamable.ToStreamEventObservable(stream, reshapingPolicy);
            return Mode == CensusMode.Record || Mode == CensusMode.Replay ? Watch(output, Describe) : output;
        }

        // The diagnostic comparison: true when the sequences are equal, or differ in a way of kind (i), (ii) or both.
        // Every difference writes one record to SINK.
        public static bool Compare<T>(IEnumerable<T> first, IEnumerable<T> second, Action<string> sink)
        {
            if (first == null || second == null)
            {
                return Enumerable.SequenceEqual(first, second);
            }

            var a = first.ToList();
            var b = second.ToList();
            if (Enumerable.SequenceEqual(a, b))
            {
                return true;
            }

            var expected = Describe(a, b, out var actual);
            var verdict = expected == null ? new CensusVerdict(OrderClassifier.Unclassified, "untyped") : OrderClassifier.Classify(expected, actual);
            sink(Record("A", typeof(T), 0, CurrentTest(), verdict, expected, actual));
            return verdict.Allowed;
        }

        // The classifier's verdict on two sequences of StreamEvent or PartitionedStreamEvent, as Compare reaches it.
        public static CensusVerdict Classify<T>(IList<T> first, IList<T> second)
        {
            var expected = Describe(first.ToList(), second.ToList(), out var actual);
            return expected == null ? new CensusVerdict(OrderClassifier.Unclassified, "untyped") : OrderClassifier.Classify(expected, actual);
        }

        // The replay step: ARM in the order of the recorded BASE transcript when the two differ by kind (i), (ii) or
        // both; otherwise ARM as it is. Every difference, and a missing transcript, writes one record to SINK.
        public static IList<TEvent> Replay<TEvent>(IList<TEvent> arm, List<CensusEvent> armEvents, List<CensusEvent> baseEvents, int number, string test, Action<string> sink)
        {
            if (baseEvents == null)
            {
                sink(Record("B", typeof(TEvent), number, test, new CensusVerdict(OrderClassifier.Unclassified, "no-base-transcript"), null, armEvents));
                return arm;
            }

            OrderClassifier.AssignIdsBySignature(baseEvents, armEvents);
            string unmapped = MapBasePartitions(baseEvents, armEvents, KeyEquality(typeof(TEvent)));
            if (unmapped != null)
            {
                sink(Record("B", typeof(TEvent), number, test, new CensusVerdict(OrderClassifier.Unclassified, unmapped), baseEvents, armEvents));
                return arm;
            }

            var verdict = OrderClassifier.Classify(baseEvents, armEvents);
            if (verdict.Kind == OrderClassifier.Same)
            {
                return arm;
            }

            sink(Record("B", typeof(TEvent), number, test, verdict, baseEvents, armEvents));
            if (!verdict.Allowed)
            {
                return arm;
            }

            var queues = new Dictionary<int, Queue<TEvent>>();
            for (int i = 0; i < arm.Count; i++)
            {
                if (!queues.TryGetValue(armEvents[i].Id, out var queue))
                {
                    queue = new Queue<TEvent>();
                    queues.Add(armEvents[i].Id, queue);
                }

                queue.Enqueue(arm[i]);
            }

            return baseEvents.Select(e => queues[e.Id].Dequeue()).ToList();
        }

        public static string TranscriptText(IEnumerable<CensusEvent> events) => JsonSerializer.Serialize(Rows(events));

        public static List<CensusEvent> ParseTranscript(string text)
        {
            var events = new List<CensusEvent>();
            using (var document = JsonDocument.Parse(text))
            {
                foreach (var row in document.RootElement.EnumerateArray())
                {
                    events.Add(new CensusEvent
                    {
                        Sync = row[0].GetInt64(),
                        Other = row[1].GetInt64(),
                        Key = row[2].ValueKind == JsonValueKind.Null ? null : row[2].GetString(),
                        Kind = row[3].GetString()[0],
                        Text = row[4].GetString(),
                    });
                }
            }

            return events;
        }

        public static CensusEvent Describe<TPayload>(StreamEvent<TPayload> e) => new CensusEvent
        {
            Sync = e.SyncTime,
            Other = e.OtherTime,
            Kind = e.IsPunctuation ? CensusEvent.Punctuation : CensusEvent.Data,
            Text = e.IsPunctuation ? string.Empty : Show(e.Payload),
        };

        public static CensusEvent Describe<TKey, TPayload>(PartitionedStreamEvent<TKey, TPayload> e) => new CensusEvent
        {
            Sync = e.SyncTime,
            Other = e.OtherTime,
            Kind = e.IsLowWatermark ? CensusEvent.LowWatermark : e.IsPunctuation ? CensusEvent.Punctuation : CensusEvent.Data,
            Key = e.IsLowWatermark ? null : Show(e.PartitionKey),
            KeyValue = e.IsLowWatermark ? null : (object)e.PartitionKey,
            Text = e.IsData ? Show(e.Payload) : string.Empty,
        };

        private static List<CensusEvent> Describe<T>(List<T> first, List<T> second, out List<CensusEvent> actual)
        {
            actual = null;
            var type = typeof(T);
            if (!type.IsGenericType)
            {
                return null;
            }

            var definition = type.GetGenericTypeDefinition();
            if (definition != typeof(StreamEvent<>) && definition != typeof(PartitionedStreamEvent<,>))
            {
                return null;
            }

            var describe = typeof(OrderCensus).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(m => m.Name == nameof(Describe) && m.GetGenericArguments().Length == type.GetGenericArguments().Length)
                .MakeGenericMethod(type.GetGenericArguments());
            var ids = new Dictionary<T, int>(EqualityComparer<T>.Default);
            var expected = Events(first, describe, ids);
            actual = Events(second, describe, ids);
            AssignPartitions(expected, actual, e => e.KeyValue, KeyEquality(type));
            return expected;
        }

        private static List<CensusEvent> Events<T>(List<T> items, MethodInfo describe, Dictionary<T, int> ids)
        {
            var events = new List<CensusEvent>();
            foreach (var item in items)
            {
                var e = (CensusEvent)describe.Invoke(null, new object[] { item });
                if (!ids.TryGetValue(item, out int id))
                {
                    id = ids.Count;
                    ids.Add(item, id);
                }

                e.Id = id;
                events.Add(e);
            }

            return events;
        }

        // Numbers the partitions across both lists: two events share a partition when SAME holds for their keys. A
        // linear scan, so that SAME needs no hash to agree with it.
        private static void AssignPartitions(List<CensusEvent> first, List<CensusEvent> second, Func<CensusEvent, object> key, Func<object, object, bool> same)
        {
            var keys = new List<object>();
            foreach (var e in first.Concat(second))
            {
                if (e.Kind == CensusEvent.LowWatermark)
                {
                    e.Partition = -1;
                    continue;
                }

                var k = key(e);
                int p = keys.FindIndex(x => same(x, k));
                if (p < 0)
                {
                    p = keys.Count;
                    keys.Add(k);
                }

                e.Partition = p;
            }
        }

        // Replay's partitions: the tested build's events are grouped by the engine's key equality (SAME), and each base
        // event takes the partition of the build's events with the same key text. Returns why that fails, or null.
        private static string MapBasePartitions(List<CensusEvent> baseEvents, List<CensusEvent> armEvents, Func<object, object, bool> same)
        {
            AssignPartitions(armEvents, new List<CensusEvent>(), e => e.KeyValue, same);
            var byText = new Dictionary<string, int>();
            foreach (var e in armEvents.Where(x => x.Kind != CensusEvent.LowWatermark))
            {
                string text = e.Key ?? string.Empty;
                if (byText.TryGetValue(text, out int p) && p != e.Partition)
                {
                    return "key-text-in-two-partitions";
                }

                byText[text] = e.Partition;
            }

            foreach (var e in baseEvents)
            {
                if (e.Kind == CensusEvent.LowWatermark)
                {
                    e.Partition = -1;
                }
                else if (byText.TryGetValue(e.Key ?? string.Empty, out int p))
                {
                    e.Partition = p;
                }
                else
                {
                    return "key-text-not-in-the-build";
                }
            }

            return null;
        }

        // The equality the partitioned operators use for the key type: their tables take the engine's default comparer
        // for TKey (FastDictionary's parameterless constructor). A stream with no partitions has no keys.
        private static Func<object, object, bool> KeyEquality(Type eventType)
        {
            if (eventType.GetGenericTypeDefinition() != typeof(PartitionedStreamEvent<,>))
            {
                return (a, b) => Equals(a, b);
            }

            return (Func<object, object, bool>)typeof(OrderCensus).GetMethod(nameof(EngineEquality), BindingFlags.NonPublic | BindingFlags.Static)
                .MakeGenericMethod(eventType.GetGenericArguments()[0])
                .Invoke(null, null);
        }

        private static Func<object, object, bool> EngineEquality<TKey>()
        {
            var equals = EqualityComparerExpression<TKey>.DefaultEqualsFunction;
            return (a, b) => a == null || b == null ? a == null && b == null : equals((TKey)a, (TKey)b);
        }

        private static IObservable<TEvent> Watch<TEvent>(IObservable<TEvent> source, Func<TEvent, CensusEvent> describe)
        {
            var mode = Mode;
            string test = CurrentTest();
            return Observable.Create<TEvent>(observer =>
            {
                int number = Interlocked.Increment(ref ordinal);
                var seen = new List<TEvent>();
                return source.Subscribe(
                    e =>
                    {
                        seen.Add(e);
                        if (mode == CensusMode.Record)
                        {
                            observer.OnNext(e);
                        }
                    },
                    observer.OnError,
                    () =>
                    {
                        var events = seen.Select(describe).ToList();
                        if (mode == CensusMode.Record)
                        {
                            WriteTranscript(number, events);
                        }
                        else
                        {
                            foreach (var e in Replay(seen, events, ReadTranscript(number), number, test, WriteRecord))
                            {
                                observer.OnNext(e);
                            }
                        }

                        observer.OnCompleted();
                    });
            });
        }

        // A value whose ToString is the type's name is shown with its public fields and properties, by name. Replay
        // matches events by this text, so two payloads that differ only where the text does not show (a private field,
        // a member's own type name) look the same to it. Replay hands on the tested build's own events, so an assertion
        // on their content still sees them, though in the base build's order.
        private static string Show(object value)
        {
            if (value == null)
            {
                return "null";
            }

            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            var type = value.GetType();
            if (text != type.ToString())
            {
                return text;
            }

            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name + "=" + Member(f.GetValue(value)));
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .Select(p => p.Name + "=" + Member(p.GetValue(value)));
            return text + "{" + string.Join(",", fields.Concat(properties).OrderBy(m => m, StringComparer.Ordinal)) + "}";
        }

        private static string Member(object value) => value == null ? "null" : Convert.ToString(value, CultureInfo.InvariantCulture);

        private static string CurrentTest()
        {
            foreach (var frame in new StackTrace(false).GetFrames() ?? Array.Empty<StackFrame>())
            {
                var method = frame.GetMethod();
                if (method != null && method.GetCustomAttributes(typeof(TestMethodAttribute), true).Length > 0)
                {
                    return method.DeclaringType.FullName + "." + method.Name;
                }
            }

            return "?";
        }

        private static List<object[]> Rows(IEnumerable<CensusEvent> events)
            => events?.Select(e => new object[] { e.Sync, e.Other, e.Key, e.Kind.ToString(), e.Text }).ToList();

        private static string Record(string hook, Type type, int number, string test, CensusVerdict verdict, IEnumerable<CensusEvent> expected, IEnumerable<CensusEvent> actual)
            => JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["hook"] = hook,
                ["test"] = test,
                ["rowMode"] = Config.ForceRowBasedExecution,
                ["type"] = type.ToString(),
                ["ordinal"] = number,
                ["kind"] = verdict.Kind,
                ["reason"] = verdict.Reason,
                ["accepted"] = verdict.Allowed,
                ["expected"] = Rows(expected),
                ["actual"] = Rows(actual),
            });

        private static string Folder(string variable)
        {
            string folder = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrEmpty(folder))
            {
                throw new InvalidOperationException(ModeVariable + " is set, so " + variable + " must name a folder");
            }

            return folder;
        }

        private static void WriteRecord(string line)
        {
            lock (Gate)
            {
                string folder = Folder(DirVariable);
                Directory.CreateDirectory(folder);
                File.AppendAllText(Path.Combine(folder, "census-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture) + ".jsonl"), line + "\n");
            }
        }

        private static string TranscriptPath(string folder, int number) => Path.Combine(folder, "transcript-" + number.ToString("D5", CultureInfo.InvariantCulture) + ".json");

        private static void WriteTranscript(int number, List<CensusEvent> events)
        {
            string folder = Folder(DirVariable);
            Directory.CreateDirectory(folder);
            using (var stream = new FileStream(TranscriptPath(folder, number), FileMode.CreateNew))
            {
                var bytes = Encoding.UTF8.GetBytes(TranscriptText(events));
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        private static List<CensusEvent> ReadTranscript(int number)
        {
            string path = TranscriptPath(Folder(BaseVariable), number);
            return File.Exists(path) ? ParseTranscript(File.ReadAllText(path)) : null;
        }
    }

    public enum CensusMode
    {
        Off,
        Diagnostic,
        Record,
        Replay,
    }
}
