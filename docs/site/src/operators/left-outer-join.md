# LeftOuterJoin

Like Join, but a left event also appears, through a separate selector, for the times when nothing matches it.

<div class="trill-marbles" data-op="left-outer-join"></div>

The output covers each left event's whole lifetime. Where a matching right event overlaps it, the inner selector makes the payload; for the times when no matching right event is alive, the outer selector does. A left event is therefore cut into time slices.

In the diagram, `a:1 [1,5)` becomes `a:1+none [1,2)`, `a:1+10 [2,4)` and `a:1+none [4,5)`; `b:2 [3,9)` becomes `[3,4)` unmatched, `[4,7)` matched and `[7,9)` unmatched; `a:3 [6,8)` is unmatched throughout.

The first unmatched slice of `a:1` and of `b:2` is emitted as a **start edge and an end edge**: when it starts, Trill cannot yet know when a match will arrive.

> **Columnar mode differs on start and end edges:** `LeftOuterJoin` combines a [Join](join.md) with a [WhereNotExists](where-not-exists.md), so the notes on those pages apply here too. An eligible payload class (one with no `Equals` of its own that columnar mode can hold in columns) compares by its members ([How Trill compares keys and payloads](../equality.md)), and is not affected when [fallback to row mode is allowed](../row-mode.md). With a payload class whose column members can hold the class again, which compares references, on input with start and end edges, columnar mode may throw `InvalidOperationException` where row mode gives the events. Give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. (#196) A payload comparer that you set with `SetProperty().PayloadEqualityComparer`, and whose expressions use the payload itself rather than only its fields or properties, can compare references too, in which case columnar mode, falling back to row mode when fallback is allowed, may throw `InvalidOperationException` on input with start and end edges. For such a comparer, give the input a comparer whose expressions read only the payload's fields or properties, or run in row mode. (#261)

**Definition:** [LeftOuterJoin](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/LeftOuterJoin.md), form L1, in verification snapshot 3.

[!include[Overloads](../../generated/overloads/left-outer-join.md)]

**See also:** [Join](join.md), [WhereNotExists](where-not-exists.md)
