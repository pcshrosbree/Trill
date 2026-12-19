# FullOuterJoin

Like LeftOuterJoin, but a right event also appears, through its own selector, for the times when nothing matches it.

<div class="trill-marbles" data-op="full-outer-join"></div>

The output covers the whole lifetime of every left event and every right event. Where a left event and a right event with the same key overlap, the inner selector makes the payload, as in [Join](join.md). For the times when no matching right event is alive, a left event goes through the left selector; for the times when no matching left event is alive, a right event goes through the right selector.

In the diagram, the left events are cut into time slices as in [LeftOuterJoin](left-outer-join.md). `a:10 [2,4)` and `b:20 [4,7)` overlap a matching left event for their whole lifetimes, so the right selector never applies to them. `a:30 [10,12)` has no `a` alive on the left, so it appears whole as `none+30 [10,12)`.

As in LeftOuterJoin, the first unmatched slice of `a:1` and of `b:2` is emitted as a **start edge and an end edge**.

`FullOuterJoin` is built from other operators: it [multicasts](multicast.md) both inputs, then takes the [Union](union.md) of three streams: a [WhereNotExists](where-not-exists.md) of the left input against the right through the left selector, the [Join](join.md), and a WhereNotExists of the right input against the left through the right selector. So it has the faults and limits of those operators, and the notes on their pages apply here too.

> **Columnar mode differs on start and end edges:** by default, a payload class that meets the rules in [A class with no Equals of its own](../equality.md#a-class-with-no-equals-of-its-own) compares by its members. For such a class, as for the diagram's payload class `Ev`, `FullOuterJoin` falls back to row mode when [fallback to row mode is allowed](../row-mode.md), and then gives row mode's events. A class that Trill compares by reference, such as one with no `Equals` of its own and a member that can hold the class again, loses its identity when columnar mode rebuilds it as a new object, so on input with start and end edges columnar mode may throw `InvalidOperationException` where row mode gives the events. Give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. (#196)

> **Columnar mode can throw with a payload comparer that compares references:** a payload comparer that you set with `SetProperty().PayloadEqualityComparer`, and whose expressions use the payload itself rather than only its fields or properties, can compare references too; if it does, and the payload class is one that columnar mode holds in columns, a columnar `FullOuterJoin` on input with start and end edges falls back to row mode when fallback is allowed and may throw `InvalidOperationException`. For such a comparer, give the input a comparer whose expressions read only the payload's fields or properties, or run in row mode. (#261)

**Definition:** none in verification snapshot 2. It is built from Multicast, WhereNotExists, Join and Union.

[!include[Overloads](../../generated/overloads/full-outer-join.md)]

**See also:** [Join](join.md), [LeftOuterJoin](left-outer-join.md), [WhereNotExists](where-not-exists.md)
