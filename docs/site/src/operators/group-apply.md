# GroupApply

Splits a stream by key, runs the same query on each group, and merges the results.

<div class="trill-marbles" data-op="group-apply"></div>

`GroupApply(keySelector, g => query, resultSelector)` runs `query` once per key and gives the result selector the group key, so each output can say which group it came from. This is how per-key windowed statistics are written.

In the diagram, `TumblingWindowLifetime(5)` puts the events at 1, 2 and 4 in `[5,10)` and those at 7 and 9 in `[10,15)`. Per key: `a` averages 1 and 3 to 2 in `[5,10)`; `b` has only 2 there; in `[10,15)` `b` is 4 and `a` is 5.

> **Columnar mode differs on comparing the payload with itself:** within one evaluation, a lambda's argument is one object, so for a class payload `ReferenceEquals(e, e)` is `true` in C#, and row mode agrees. Columnar mode stores a class payload with fields as one column per field, and builds a new object from those columns at each use of `e`. So in columnar mode the comparison is `false`, and a key selector such as `e => ReferenceEquals(e, e) ? 1 : 0` returns `0` instead of `1`. Run such queries in row mode ([`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)) until this is fixed. (#111)

## When you would use it

Use `GroupApply` when you want the same calculation done separately for each key, with all the results in one stream: an hourly total for each sensor, or a count of page views for each page every minute. You write the calculation once, for one group, and `GroupApply` runs it for every key that appears.

For example, the diagram above groups events by a string key and takes the average of each key's values in each five-tick window. In the first window, `[5,10)`, key `a` has two values, 1 and 3, so its average is 2. Key `b` has one value, 2, so its average is 2 too. The query's result selector puts each key beside its average, so the two outputs can be told apart.

The situations and the example above are this fork's own. Microsoft's guide reaches `GroupApply` after computing a total for one process on one core:

> In reality, we want to perform the same combination of HoppingWindowLifetime and Sum for each process-core combination. This is precisely what the GroupAndApply operation is for.
>
> — Microsoft, [*Trill Query Writing Guide*](https://github.com/pcshrosbree/Trill/blob/master/docs/microsoft-guides-2018/TrillQueryWritingGuide.pdf), section 10, "Group and Apply" (page 18 of the PDF). The guide's text calls the operator GroupAndApply; its code calls it `GroupApply`.

**Definition:** [GroupApply](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/GroupApply.md) in verification snapshot 3.

[!include[Overloads](../../generated/overloads/group-apply.md)]

**See also:** [Count (tumbling window)](count.md), [Sum (hopping window)](sum.md), [TumblingWindowLifetime](tumbling-window.md), [SelectByKey](select-by-key.md), [Map](map.md), [Reduce](reduce.md), [Pivot](pivot.md)
