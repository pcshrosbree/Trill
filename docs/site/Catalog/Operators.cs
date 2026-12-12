// The operator catalogue: one entry per diagram. The query text a page shows is
// captured from the query lambda itself by [CallerArgumentExpression], so the
// text and the query that runs cannot drift apart.
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using Microsoft.StreamProcessing;

namespace TrillDocs;

/// <summary>Every diagram in the reference, in index order.</summary>
public static class Operators
{
    /// <summary>Category names, in index order.</summary>
    public static readonly string[] Categories =
        ["Filtering and projection", "Lifetimes and windows", "Combining streams", "Joins", "Aggregates", "Patterns",
         "Caching and properties"];

    // Shared inputs. Two keyed interval streams for the binary operators, and
    // one stream of one-tick events for windows, aggregates and patterns.
    static readonly EventDto[] Left = [I(1, 5, "a", 1), I(3, 9, "b", 2), I(6, 8, "a", 3)];
    static readonly EventDto[] Right = [I(2, 4, "a", 10), I(4, 7, "b", 20), I(10, 12, "a", 30)];
    static readonly EventDto[] Ticks = [P(1, "a", 1), P(2, "b", 2), P(4, "a", 3), P(7, "b", 4), P(9, "a", 5)];
    // Two overlapping events with the same key, for Distinct.
    static readonly EventDto[] Overlapping = [I(1, 6, "a", 1), I(3, 8, "a", 2), I(4, 7, "b", 3)];
    // An odd and an even a that end together, and a b, for Pivot.
    static readonly EventDto[] PivotInput = [I(1, 6, "a", 1), I(3, 6, "a", 2), I(4, 7, "b", 3)];

    /// <summary>The catalogue.</summary>
    public static readonly OperatorEntry[] All =
    [
        Unary("where", "Where", 0, Left,
            input => input.Where(e => e.Value > 1)),
        Unary("select", "Select", 0, Left,
            input => input.Select(e => new Ev { Key = e.Key, Value = e.Value * 10 })),
        Unary("select-start-time", "Select (with start time)", 0, Left,
            input => input.Select((start, e) => new Out(e.Key, e.Value + " at " + start))),
        Unary("select-many", "SelectMany", 0, Left,
            input => input.SelectMany(e => Enumerable.Range(1, e.Value).Select(i => new Out(e.Key, e.Value + "." + i)))),
        Unary("select-by-key", "SelectByKey", 0, Left,
            input => input.GroupApply(e => e.Key,
                g => g.SelectByKey((k, e) => new Out(k.InnerGroup, e.Value + " in " + k.InnerGroup)),
                (g, r) => r)),
        Unary("distinct", "Distinct", 0, Overlapping,
            input => input.Distinct(e => e.Key)),
        Unary("select-many-by-key", "SelectManyByKey", 0, Left,
            input => input.GroupApply(e => e.Key,
                g => g.SelectManyByKey((k, e) => Enumerable.Range(1, e.Value).Select(i => new Out(k.InnerGroup, e.Value + "." + i + " in " + k.InnerGroup))),
                (g, r) => r)),
        Unary("pivot", "Pivot", 0, PivotInput,
            input => input.Pivot(() => new Totals(), e => e.Key, e => e.Value % 2 == 0 ? "Even" : "Odd", e => e.Value,
                w => w.Sum(v => v))),
        Unary("unpivot", "Unpivot", 0, Left,
            input => input.Select(e => new Pair { Key = e.Key, Low = e.Value, High = e.Value * 10 })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value)),
        Unary("map", "Map", 0, Left,
            input => input.Map(s => s.Where(e => e.Value > 1)).Reduce()),
        Unary("reduce", "Reduce", 0, Overlapping,
            input => input.Map(s => s, e => e.Key).Reduce(g => g.Count(), (k, c) => new Out(k.Key, "count " + c))),

        Unary("alter-event-duration", "AlterEventDuration", 1, Ticks,
            input => input.AlterEventDuration(3)),
        Binary("clip-event-duration", "ClipEventDuration", 1, Left, Right,
            (left, right) => left.ClipEventDuration(right, l => l.Key, r => r.Key)),
        Unary("tumbling-window", "TumblingWindowLifetime", 1, Ticks,
            input => input.TumblingWindowLifetime(4)),
        Unary("hopping-window", "HoppingWindowLifetime", 1, Ticks,
            input => input.HoppingWindowLifetime(4, 2)),
        Unary("session-timeout-window", "SessionTimeoutWindow", 1, Ticks,
            input => input.SessionTimeoutWindow(3)),
        Unary("point-at-end", "PointAtEnd", 1, Left,
            input => input.PointAtEnd()),
        Unary("shift-event-lifetime", "ShiftEventLifetime", 1, Left,
            input => input.ShiftEventLifetime(2)),
        Unary("alter-event-lifetime", "AlterEventLifetime", 1, Ticks,
            input => input.AlterEventLifetime(start => start + 1, start => start)),
        Unary("extend-lifetime", "ExtendLifetime", 1, Left,
            input => input.ExtendLifetime(2)),
        Unary("quantize-lifetime", "QuantizeLifetime", 1, Left,
            input => input.QuantizeLifetime(4, 4)),
        Unary("progressive-quantize-lifetime", "ProgressiveQuantizeLifetime", 1, Left,
            input => input.ProgressiveQuantizeLifetime(4, 4, 2)),
        Unary("repetitive-hopping-window", "RepetitiveHoppingWindowLifetime", 1, Ticks,
            input => input.RepetitiveHoppingWindowLifetime(4, 2)),
        Unary("chop", "Chop", 1, Left,
            input => input.Chop(0, 3)),
        Unary("stitch", "Stitch", 1, Left,
            input => input.Chop(0, 3).Stitch()),
        Unary("sessionize", "Sessionize", 1, Ticks,
            input => input.Sessionize(e => e.Value <= 2, e => e.Value >= 4, e => e.Key,
                (start, end) => new Out(end.Key, start.Value + " to " + end.Value))),

        Binary("union", "Union", 2, Left, Right,
            (left, right) => left.Union(right)),
        Unary("multicast", "Multicast", 2, Left,
            input => input.Multicast(s => s.Where(e => e.Key == "a").Union(s.Where(e => e.Value > 2)))),
        Unary("publish", "Publish", 2, Left,
            input => input.Publish()),

        Binary("join", "Join", 3, Left, Right,
            (left, right) => left.Join(right, l => l.Key, r => r.Key,
                (l, r) => new Out(l.Key, l.Value + "+" + r.Value))),
        Binary("left-outer-join", "LeftOuterJoin", 3, Left, Right,
            (left, right) => left.LeftOuterJoin(right, l => l.Key, r => r.Key,
                l => new Out(l.Key, l.Value + "+none"),
                (l, r) => new Out(l.Key, l.Value + "+" + r.Value))),
        Binary("full-outer-join", "FullOuterJoin", 3, Left, Right,
            (left, right) => left.FullOuterJoin(right, l => l.Key, r => r.Key,
                l => new Out(l.Key, l.Value + "+none"),
                r => new Out(r.Key, "none+" + r.Value),
                (l, r) => new Out(l.Key, l.Value + "+" + r.Value))),
        Binary("where-not-exists", "WhereNotExists", 3, Left, Right,
            (left, right) => left.WhereNotExists(right, l => l.Key, r => r.Key)),

        Unary("count", "Count (tumbling window)", 4, Ticks,
            input => input.TumblingWindowLifetime(4).Count()),
        Unary("sum", "Sum (hopping window)", 4, Ticks,
            input => input.HoppingWindowLifetime(4, 2).Sum(e => e.Value)),
        Unary("group-apply", "GroupApply", 4, Ticks,
            input => input.TumblingWindowLifetime(5).GroupApply(e => e.Key,
                g => g.Average(e => e.Value),
                (g, avg) => new Out(g.Key, "avg " + avg))),
        Unary("group-aggregate", "GroupAggregate", 4, Ticks,
            input => input.TumblingWindowLifetime(5).GroupAggregate(e => e.Key,
                w => w.Count(),
                w => w.Sum(e => e.Value),
                (g, count, sum) => new Out(g.Key, "count " + count + ", sum " + sum))),
        Unary("aggregate", "Aggregate (several aggregates)", 4, Ticks,
            input => input.TumblingWindowLifetime(5).Aggregate(
                w => w.Min(e => e.Value),
                w => w.Max(e => e.Value),
                w => w.Count(),
                (min, max, count) => new Out(null, "min " + min + ", max " + max + ", count " + count))),
        Unary("average", "Average (tumbling window)", 4, Ticks,
            input => input.TumblingWindowLifetime(5).Average(e => e.Value)),
        Unary("min", "Min (hopping window)", 4, Ticks,
            input => input.HoppingWindowLifetime(4, 2).Min(e => e.Value)),
        Unary("max", "Max", 4, Overlapping,
            input => input.Max(e => e.Value)),
        Unary("top-k", "TopK (tumbling window)", 4, Ticks,
            input => input.TumblingWindowLifetime(5).TopK(e => e.Value, 2)),
        Unary("percentile-continuous", "PercentileContinuous (tumbling window)", 4, Ticks,
            input => input.TumblingWindowLifetime(5).Aggregate(
                w => w.PercentileContinuous(0.5, e => e.Value),
                w => w.PercentileDiscrete(0.5, e => e.Value),
                (cont, disc) => new Out(null, "cont " + cont + ", disc " + disc))),

        Unary("detect", "Detect", 5, Ticks,
            input => input.Detect(p => p
                    .SingleElement(e => e.Key == "a")
                    .SingleElement(e => e.Key == "b"),
                maxDuration: 4)),
        Unary("consecutive-pairs", "ConsecutivePairs", 5, Ticks,
            input => input.ConsecutivePairs((first, second) => new Out(second.Key, first.Value + "," + second.Value))),
        Unary("followed-by-immediate", "FollowedByImmediate", 5, Ticks,
            input => input.FollowedByImmediate(e => e.Key == "a", e => e.Key == "b",
                (first, second) => new Out(second.Key, first.Value + "," + second.Value), 4)),
        Binary("followed-by-immediate-two-streams", "FollowedByImmediate (two streams)", 5, Left, Right,
            (left, right) => left.FollowedByImmediate(right, l => l.Key == "a", r => r.Key == "a",
                (l, r) => new Out(l.Key, l.Value + "+" + r.Value), 4)),
        Unary("define-pattern", "DefinePattern", 5, Ticks,
            input => input.DefinePattern(100)
                .SingleElement(e => e.Key == "a", (e, r) => r + e.Value)
                .SingleElement(e => e.Key == "b", (e, r) => r + e.Value)
                .Detect(maxDuration: 4)),

        Unary("cache", "Cache", 6, Left,
            input => input.Cache(2)),
        Unary("get-properties", "GetProperties", 6, Left,
            input => input.AlterEventDuration(2).GetProperties(out var p)
                .Select(e => new Out(e.Key, e.Value + ", constant duration " + p.ConstantDurationLength))),
        Unary("set-properties", "SetProperties", 6, Left,
            input => input.SetProperties(input.AlterEventDuration(4).Properties).ExtendLifetime(1)),
        Unary("set-property", "SetProperty", 6, Left,
            input => input.SetProperty().IsConstantDuration(true, 4).ExtendLifetime(1)),
    ];

    /// <summary>Runs <paramref name="entry"/> over <paramref name="inputs"/> in row mode.</summary>
    // Columnar mode compiles C# with Roslyn from file-backed assembly
    // references, which browser WASM cannot supply. Row mode only compiles
    // expression trees, never with Roslyn, and the native tests use it too
    // so that both hosts run the same code.
    public static List<EventDto> Run(OperatorEntry entry, EventDto[][] inputs) => Run(entry, inputs, rowMode: true);

    /// <summary>
    /// Runs <paramref name="entry"/> over <paramref name="inputs"/> in row mode, or in columnar
    /// mode when <paramref name="rowMode"/> is false. Only the native tests run columnar mode.
    /// The setting is global: the caller restores it.
    /// </summary>
    public static List<EventDto> Run(OperatorEntry entry, EventDto[][] inputs, bool rowMode)
    {
        Config.ForceRowBasedExecution = rowMode;
        return entry.Query(inputs.Select(Ingress).ToArray());
    }

    /// <summary>Turns diagram input events (intervals only) into a Trill stream.</summary>
    public static IStreamable<Empty, Ev> Ingress(IEnumerable<EventDto> events) =>
        events.OrderBy(e => e.Start)
              .Select(e => StreamEvent.CreateInterval(e.Start, e.End ?? (e.Start + 1),
                  new Ev { Key = e.Key, Value = int.TryParse(e.Label, out var v) ? v : 0 }))
              .ToObservable()
              .ToStreamable();

    static OperatorEntry Unary<T>(string id, string title, int category, EventDto[] input,
        Func<IStreamable<Empty, Ev>, IStreamable<Empty, T>> query,
        [CallerArgumentExpression(nameof(query))] string code = "") =>
        new(id, title, Categories[category], Body(code), ["input"], [input], s => Collect(query(s[0])));

    static OperatorEntry Binary<T>(string id, string title, int category, EventDto[] left, EventDto[] right,
        Func<IStreamable<Empty, Ev>, IStreamable<Empty, Ev>, IStreamable<Empty, T>> query,
        [CallerArgumentExpression(nameof(query))] string code = "") =>
        new(id, title, Categories[category], Body(code), ["left", "right"], [left, right], s => Collect(query(s[0], s[1])));

    /// <summary>Strips the lambda's parameter list and the source indentation of continuation lines.</summary>
    static string Body(string lambda)
    {
        var body = lambda[(lambda.IndexOf("=>", StringComparison.Ordinal) + 2)..].Trim();
        var lines = body.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        var indent = lines.Skip(1).Where(l => l.Trim().Length > 0).Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
        return string.Join("\n", lines.Take(1).Concat(lines.Skip(1).Select(l => "    " + l[Math.Min(indent, l.Length)..])));
    }

    /// <summary>Runs <paramref name="query"/> and returns its data events as diagram events.</summary>
    // Subscribe, not ToEnumerable: single-threaded browser WASM throws on a
    // blocking wait, and array ingress completes synchronously.
    public static List<EventDto> Collect<T>(IStreamable<Empty, T> query)
    {
        var output = new List<EventDto>();
        query.ToStreamEventObservable().Where(e => e.IsData).Subscribe(e =>
        {
            var (key, label) = Describe(e.Payload);
            long? end = e.EndTime == StreamEvent.InfinitySyncTime ? null : e.EndTime;
            output.Add(new EventDto(e.Kind.ToString(), e.StartTime, end, key, label));
        });
        // A published stream sends nothing until it is connected, which must follow the subscription.
        (query as IConnectableStreamable<Empty, T>)?.Connect();
        return output;
    }

    static (string Key, string Label) Describe(object payload) => payload switch
    {
        Ev ev => (ev.Key, ev.Value.ToString()),
        Out o => (o.Key, o.Label),
        Totals t => (t.Key, $"odd {t.Odd}, even {t.Even}"),
        Triple t => (t.Key, $"{t.Attribute} {t.Value}"),
        // TopK's result: the ranked events, best first, as "rank. key:value".
        List<RankedEvent<Ev>> ranked => (null, string.Join(", ", ranked.Select(r => $"{r.Rank}. {r.Payload.Key}:{r.Payload.Value}"))),
        Empty => (null, "match"),
        // A string payload is a key on its own, such as Distinct's output: coloured by itself, no label.
        string s => (s, ""),
        _ => (null, payload?.ToString()),
    };

    static EventDto I(long s, long e, string k, int v) => new("Interval", s, e, k, v.ToString());

    static EventDto P(long t, string k, int v) => new("Interval", t, t + 1, k, v.ToString());
}
