# Join

Pairs left and right events with equal keys whose lifetimes overlap; each pair lives for the overlap.

<div class="trill-marbles" data-op="join"></div>

For every left event and right event with the same join key, if their lifetimes overlap, the output has one event whose lifetime is the **intersection** of the two, with a payload made by the result selector.

In the diagram, `a:1 [1,5)` and `a:10 [2,4)` overlap in `[2,4)`; `b:2 [3,9)` and `b:20 [4,7)` overlap in `[4,7)`. `a:3 [6,8)` has no overlapping `a` on the right, so it produces nothing. Drag `a:30` left until it overlaps `a:3` to see a third pair appear.

To join events that happen within some span of each other, first give the inputs that span as their lifetime with [AlterEventDuration](alter-event-duration.md).

> **Columnar mode differs on start and end edges:** by default, Trill compares payloads of an eligible class (one with no `Equals` of its own that columnar mode can hold in columns) by their members, so an end edge rebuilt from columns finds its start edge ([How Trill compares keys and payloads](../equality.md)). Columnar code cannot use that comparison, because it tests the payload for null, so for such a class, as for the diagrams' payload class `Ev`, `Join` falls back to row mode, which gives row mode's events. A class whose column members can hold the class again compares references instead. Columnar mode cannot use that comparison either, so for such a class `Join` also falls back to row mode, on payloads rebuilt from the columns as new objects. It then cannot tell which start edge an end edge ends, and where its output depends on that, it throws `InvalidOperationException`. Row mode, and inputs of intervals such as the diagram's, are not affected. To avoid it, give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. (#196)

**See also:** [LeftOuterJoin](left-outer-join.md), [WhereNotExists](where-not-exists.md), [AlterEventDuration](alter-event-duration.md)
