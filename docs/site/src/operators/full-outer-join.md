# FullOuterJoin

Like LeftOuterJoin, but a right event also appears, through its own selector, for the times when nothing matches it.

<div class="trill-marbles" data-op="full-outer-join"></div>

The output covers the whole lifetime of every left event and every right event. Where a left event and a right event with the same key overlap, the inner selector makes the payload, as in [Join](join.md). For the times when no matching right event is alive, a left event goes through the left selector; for the times when no matching left event is alive, a right event goes through the right selector.

In the diagram, the left events are cut into time slices as in [LeftOuterJoin](left-outer-join.md). `a:10 [2,4)` and `b:20 [4,7)` overlap a matching left event for their whole lifetimes, so the right selector never applies to them. `a:30 [10,12)` has no `a` alive on the left, so it appears whole as `none+30 [10,12)`.

As in LeftOuterJoin, the first unmatched slice of `a:1` and of `b:2` is emitted as a **start edge and an end edge**.

`FullOuterJoin` is built from other operators: it [multicasts](multicast.md) both inputs, then takes the [Union](union.md) of three streams: a [WhereNotExists](where-not-exists.md) of the left input against the right through the left selector, the [Join](join.md), and a WhereNotExists of the right input against the left through the right selector. So it has the faults and limits of those operators, and the notes on their pages apply here too.

> **Columnar mode differs on start and end edges:** by default, a payload class that meets the rules in [A class with no Equals of its own](../equality.md#a-class-with-no-equals-of-its-own) compares by its members. For such a class, as for the diagram's payload class `Ev`, `FullOuterJoin` falls back to row mode when fallback to row mode is allowed, and then gives row mode's events. A class that Trill compares by reference, such as one with no `Equals` of its own and a member that can hold the class again, loses its identity when columnar mode rebuilds it as a new object, so on input with start and end edges columnar mode may throw `InvalidOperationException` where row mode gives the events. Give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. (#196)

> **Columnar mode can give wrong events with a payload comparer that compares references:** in columnar mode, when you set such a comparer with `SetProperty().PayloadEqualityComparer` on a payload class that columnar mode holds in columns, and fallback to row mode is allowed, `FullOuterJoin` falls back to row mode and can give events that differ from row mode's, with no error. This was measured with start and end edges on both inputs, and with start and end edges on the left input and intervals on the right. The fallback rebuilds each payload as a new object, so an end edge may no longer find its start edge. Row mode is right, and so is a comparer that compares values. #261 is open, and no fix has been merged. (#261)

**See also:** [Join](join.md), [LeftOuterJoin](left-outer-join.md), [WhereNotExists](where-not-exists.md)
