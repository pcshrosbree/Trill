# Join

Pairs left and right events with equal keys whose lifetimes overlap; each pair lives for the overlap.

<div class="trill-marbles" data-op="join"></div>

For every left event and right event with the same join key, if their lifetimes overlap, the output has one event whose lifetime is the **intersection** of the two, with a payload made by the result selector.

In the diagram, `a:1 [1,5)` and `a:10 [2,4)` overlap in `[2,4)`; `b:2 [3,9)` and `b:20 [4,7)` overlap in `[4,7)`. `a:3 [6,8)` has no overlapping `a` on the right, so it produces nothing. Drag `a:30` left until it overlaps `a:3` to see a third pair appear.

To join events that happen within some span of each other, first give the inputs that span as their lifetime with [AlterEventDuration](alter-event-duration.md).

> **Columnar mode differs on start and end edges:** by default, Trill compares payloads of an eligible class (one with no `Equals` of its own that columnar mode can hold in columns) by their members, so an end edge rebuilt from columns finds its start edge ([How Trill compares keys and payloads](../equality.md)). Columnar code cannot use that comparison, because it tests the payload for null, so for such a class, as for the diagrams' payload class `Ev`, a columnar `Join` of two inputs of intervals falls back to row mode when [fallback to row mode is allowed](../row-mode.md), and then gives row mode's events. A class whose column members can hold the class again compares references instead. Columnar mode cannot use that comparison either, and it rebuilds such payloads from the columns as new objects, so a columnar `Join` cannot tell which start edge an end edge ends: when fallback is allowed, it throws `InvalidOperationException` where its output depends on that. Row mode, and inputs of intervals such as the diagram's, are not affected by that. Strict columnar mode refuses such a payload when the query is built, if both inputs are columnar. To avoid it, give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. (#196) A payload comparer that you set with `SetProperty().PayloadEqualityComparer`, and whose expressions use the payload itself rather than only its fields or properties, can compare references too; if it does, and the payload class is one that columnar mode holds in columns, a columnar `Join` on input with start and end edges falls back to row mode when fallback is allowed and throws `InvalidOperationException` where an end edge matches no start edge and its output depends on that. For such a comparer, give the input a comparer whose expressions read only the payload's fields or properties, or run in row mode. (#261)

**Definition:** [Join](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/Join.md) in verification snapshot 3.

[!include[Overloads](../../generated/overloads/join.md)]

**See also:** [LeftOuterJoin](left-outer-join.md), [WhereNotExists](where-not-exists.md), [AlterEventDuration](alter-event-duration.md)
