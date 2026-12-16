# GroupApply

Splits a stream by key, runs the same query on each group, and merges the results.

<div class="trill-marbles" data-op="group-apply"></div>

`GroupApply(keySelector, g => query, resultSelector)` runs `query` once per key and gives the result selector the group key, so each output can say which group it came from. This is how per-key windowed statistics are written.

In the diagram, `TumblingWindowLifetime(5)` puts the events at 1, 2 and 4 in `[5,10)` and those at 7 and 9 in `[10,15)`. Per key: `a` averages 1 and 3 to 2 in `[5,10)`; `b` has only 2 there; in `[10,15)` `b` is 4 and `a` is 5.

> **Columnar mode differs on comparing the payload with itself:** within one evaluation, a lambda's argument is one object, so for a class payload `ReferenceEquals(e, e)` is `true` in C#, and row mode agrees. Columnar mode stores a class payload with fields as one column per field, and builds a new object from those columns at each use of `e`. So in columnar mode the comparison is `false`, and a key selector such as `e => ReferenceEquals(e, e) ? 1 : 0` returns `0` instead of `1`. Run such queries in row mode ([`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)) until this is fixed. (#111)

**Definition:** [GroupApply](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/GroupApply.md) in verification snapshot 2.

[!include[Overloads](../../generated/overloads/group-apply.md)]

**See also:** [Count (tumbling window)](count.md), [Sum (hopping window)](sum.md), [TumblingWindowLifetime](tumbling-window.md), [SelectByKey](select-by-key.md), [Map](map.md), [Reduce](reduce.md), [Pivot](pivot.md)
