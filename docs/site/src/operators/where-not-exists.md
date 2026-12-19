# WhereNotExists

Keeps each left event only for the times when no right event with the same key is alive.

<div class="trill-marbles" data-op="where-not-exists"></div>

An anti-semi-join: the output is the left payload, alive for the parts of its lifetime not covered by any right event with an equal key. Trill has no `WhereExists` counterpart. A [Join](join.md) that projects the left payload comes close, but it emits one copy of the left event for each overlapping right event with the same key, where a semi-join would emit one.

In the diagram, `a:1 [1,5)` survives as `[1,2)` and `[4,5)` around `a:10 [2,4)`; `b:2 [3,9)` survives as `[3,4)` and `[7,9)` around `b:20 [4,7)`; `a:3 [6,8)` survives whole.

As with [LeftOuterJoin](left-outer-join.md), slices whose end Trill cannot know when they start are emitted as **start and end edges**.

> **Columnar mode differs on start and end edges:** by default, Trill compares payloads of an eligible class (one with no `Equals` of its own that columnar mode can hold in columns) by their members, so an end edge rebuilt from columns finds its start edge ([How Trill compares keys and payloads](../equality.md)). Columnar code cannot use that comparison, because it tests the payload for null, so for such a class, as for the diagrams' payload class `Ev`, `WhereNotExists` falls back to row mode when [fallback to row mode is allowed](../row-mode.md), and then gives row mode's events; strict columnar mode refuses it when both inputs are columnar. A class whose column members can hold the class again compares references instead. Columnar mode cannot use that comparison either, and it rebuilds such payloads from the columns as new objects, so a columnar `WhereNotExists` cannot tell which start edge an end edge ends: when fallback is allowed, it throws `InvalidOperationException` where its output depends on that. Row mode, and left inputs of intervals such as the diagram's, are not affected by that. Strict columnar mode refuses such a payload when the query is built, if both inputs are columnar. To avoid it, give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. (#196) A payload comparer that you set with `SetProperty().PayloadEqualityComparer`, and whose expressions use the payload itself rather than only its fields or properties, can compare references too; if it does, and the payload class is one that columnar mode holds in columns, a columnar `WhereNotExists` on input with start and end edges falls back to row mode when fallback is allowed and throws `InvalidOperationException` where an end edge on its left input matches no start edge and its output depends on that. For such a comparer, give the input a comparer whose expressions read only the payload's fields or properties, or run in row mode. (#261)

**Definition:** [WhereNotExists](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/WhereNotExists.md) in verification snapshot 2.

[!include[Overloads](../../generated/overloads/where-not-exists.md)]

**See also:** [Join](join.md), [LeftOuterJoin](left-outer-join.md), [ClipEventDuration](clip-event-duration.md)
