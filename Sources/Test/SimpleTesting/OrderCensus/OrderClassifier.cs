using System.Collections.Generic;
using System.Linq;

namespace SimpleTesting
{
    // Sorts a difference between an expected and an actual sequence of events:
    // (i) rows with one sync time trade places inside one partition; (ii) the partitions interleave differently, each
    // keeping its own sequence; (i)+(ii) both; (iii) anything else. Each (iii) names the one check that found it.
    public static class OrderClassifier
    {
        public const string Same = "same";
        public const string KindI = "i";
        public const string KindII = "ii";
        public const string KindIAndII = "i+ii";
        public const string KindIII = "iii";
        public const string Unclassified = "unclassified";

        public static CensusVerdict Classify(IList<CensusEvent> expected, IList<CensusEvent> actual)
        {
            if (Enumerable.SequenceEqual(Ids(expected), Ids(actual)))
            {
                return new CensusVerdict(Same, "same");
            }

            if (!SameMultiset(Ids(expected), Ids(actual)))
            {
                return new CensusVerdict(KindIII, "content");
            }

            var expectedMarks = expected.Where(e => e.Kind == CensusEvent.LowWatermark).Select(e => e.Id);
            var actualMarks = actual.Where(e => e.Kind == CensusEvent.LowWatermark).Select(e => e.Id);
            if (!Enumerable.SequenceEqual(expectedMarks, actualMarks))
            {
                return new CensusVerdict(KindIII, "barrier-order");
            }

            var expectedSegments = Segments(expected);
            var actualSegments = Segments(actual);
            for (int s = 0; s < expectedSegments.Count; s++)
            {
                if (!SameMultiset(expectedSegments[s], actualSegments[s]))
                {
                    return new CensusVerdict(KindIII, "barrier-segment");
                }
            }

            bool partitionsKept = true;
            foreach (int p in expected.Where(e => e.Kind != CensusEvent.LowWatermark).Select(e => e.Partition).Distinct())
            {
                var e = expected.Where(x => x.Kind != CensusEvent.LowWatermark && x.Partition == p).ToList();
                var a = actual.Where(x => x.Kind != CensusEvent.LowWatermark && x.Partition == p).ToList();
                if (Enumerable.SequenceEqual(Ids(e), Ids(a)))
                {
                    continue;
                }

                partitionsKept = false;
                for (int i = 0; i < e.Count; i++)
                {
                    if ((e[i].Kind == CensusEvent.Punctuation || a[i].Kind == CensusEvent.Punctuation) && e[i].Id != a[i].Id)
                    {
                        return new CensusVerdict(KindIII, "punctuation");
                    }
                }

                for (int start = 0; start < e.Count;)
                {
                    int end = start;
                    while (end < e.Count && e[end].Sync == e[start].Sync)
                    {
                        end++;
                    }

                    if (!SameMultiset(Ids(e.GetRange(start, end - start)), Ids(a.GetRange(start, end - start))))
                    {
                        return new CensusVerdict(KindIII, "sync-run");
                    }

                    start = end;
                }
            }

            if (partitionsKept)
            {
                return new CensusVerdict(KindII, "interleaving");
            }

            return Enumerable.SequenceEqual(Labels(expected), Labels(actual))
                ? new CensusVerdict(KindI, "within-time")
                : new CensusVerdict(KindIAndII, "within-time-and-interleaving");
        }

        // Gives equal ids to equal signatures, across both lists (used where only the text of an event is known).
        public static void AssignIdsBySignature(IList<CensusEvent> first, IList<CensusEvent> second)
        {
            var ids = new Dictionary<string, int>();
            foreach (var e in first.Concat(second))
            {
                if (!ids.TryGetValue(e.Signature, out int id))
                {
                    id = ids.Count;
                    ids.Add(e.Signature, id);
                }

                e.Id = id;
            }
        }

        private static List<int> Ids(IEnumerable<CensusEvent> events) => events.Select(e => e.Id).ToList();

        private static IEnumerable<int> Labels(IEnumerable<CensusEvent> events) => events.Select(e => e.Kind == CensusEvent.LowWatermark ? -1 : e.Partition);

        private static List<List<int>> Segments(IList<CensusEvent> events)
        {
            var segments = new List<List<int>> { new List<int>() };
            foreach (var e in events)
            {
                if (e.Kind == CensusEvent.LowWatermark)
                {
                    segments.Add(new List<int>());
                }
                else
                {
                    segments[segments.Count - 1].Add(e.Id);
                }
            }

            return segments;
        }

        private static bool SameMultiset(List<int> first, List<int> second)
        {
            if (first.Count != second.Count)
            {
                return false;
            }

            var counts = new Dictionary<int, int>();
            foreach (int x in first)
            {
                counts.TryGetValue(x, out int c);
                counts[x] = c + 1;
            }

            foreach (int y in second)
            {
                if (!counts.TryGetValue(y, out int c) || c == 0)
                {
                    return false;
                }

                counts[y] = c - 1;
            }

            return true;
        }
    }

    // One event as the order census sees it. Two events get the same Id when they are equal: by the event's Equals in
    // SequenceEqual, by their text (Signature) in replay. Partition is the same for events of one partition key (0 on a
    // stream with no partitions); a low watermark belongs to no partition.
    public sealed class CensusEvent
    {
        public const char Data = 'd';
        public const char Punctuation = 'p';
        public const char LowWatermark = 'l';

        public long Sync;
        public long Other;
        public char Kind;
        public int Partition;
        public string Key;
        public object KeyValue;
        public string Text;
        public int Id;

        public string Signature => string.Join("\t", this.Sync, this.Other, this.Key ?? "-", this.Kind, this.Text);
    }

    public sealed class CensusVerdict
    {
        public CensusVerdict(string kind, string reason)
        {
            this.Kind = kind;
            this.Reason = reason;
        }

        public string Kind { get; }

        public string Reason { get; }

        public bool Allowed => this.Kind == OrderClassifier.KindI || this.Kind == OrderClassifier.KindII || this.Kind == OrderClassifier.KindIAndII;
    }
}
