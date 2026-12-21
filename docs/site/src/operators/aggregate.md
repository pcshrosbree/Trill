# Aggregate (several aggregates)

Computes several aggregates over the events alive at each moment and combines their results into one payload.

<div class="trill-marbles" data-op="aggregate"></div>

`Aggregate(aggregate1, aggregate2, ..., resultSelector)` takes from two to fifteen aggregate arguments and a result selector. Each aggregate argument picks an aggregate from a window `w`, such as `w => w.Min(e => e.Value)` or `w => w.Count()`. The result selector receives the results in the order the aggregates are given. All of them start from the same events, the events alive at that moment, so the results always describe the same moment.

With a single aggregate, `Aggregate(w => w.Average(e => e.Value))` gives the same output as `Average(e => e.Value)`; the stream's own `Average`, `Sum` and similar operators are shorthands for it. Some aggregates exist only on the window, such as `StandardDeviation`, so `Aggregate` is how they are used.

In the diagram, `TumblingWindowLifetime(5)` puts the events at 1, 2 and 4 in `[5,10)`, where the values are 1, 2 and 3: the minimum is 1, the maximum 3 and the count 3. The window `[10,15)` holds 4 and 5, so the minimum is 4, the maximum 5 and the count 2.

> **Columnar mode differs on comparing the payload with itself:** within one evaluation, a lambda's argument is one object, so for a class payload `ReferenceEquals(e, e)` is `true` in C#, and row mode agrees. Columnar mode stores a class payload with fields as one column per field, and builds a new object from those columns at each use of `e`. So in columnar mode the comparison is `false`, and a selector inside an aggregate, such as `e => ReferenceEquals(e, e) ? 1 : 0` in `w.Sum(...)`, returns `0` instead of `1`. Run such queries in row mode ([`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)) until this is fixed. (#111)

**Definition:** [Aggregate](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/Aggregate.md) in verification snapshot 3, with its Haskell model [Aggregate.hs](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/formal/src/Trill/Formal/Aggregate.hs), whose comments cite forms G1–G15, rules R1–R13, and ambiguities A1–A6.

[!include[Overloads](../../generated/overloads/aggregate.md)]

**See also:** [GroupAggregate](group-aggregate.md), [Min (hopping window)](min.md), [Max](max.md), [Count (tumbling window)](count.md), [PercentileContinuous (tumbling window)](percentile-continuous.md)
