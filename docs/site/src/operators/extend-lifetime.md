# ExtendLifetime

Makes every event last longer by a fixed amount, keeping its start time.

<div class="trill-marbles" data-op="extend-lifetime"></div>

`ExtendLifetime(amount)` adds `amount` to each event's end time.

In the diagram (amount 2), `a:1 [1,5)` becomes `[1,7)`, `b:2 [3,9)` becomes `[3,11)`, and `a:3 [6,8)` becomes `[6,10)`.

A negative amount shortens each event instead. An event that would no longer outlast its start is dropped: with an amount of -3, `[1,5)` becomes `[1,2)`, while `[3,6)` and `[6,8)` disappear.

> **Runs in row mode for `Ev`:** on this page's payload, `ExtendLifetime` runs in [row mode](../row-mode.md#fallback-or-refusal) even when row mode is not forced, and gives the same events as row mode. With a positive amount, as in the diagram, its columnar code does not compile yet (#138), and `Config.RowModeReporter` reports `CodeGenerationFailed`. With a negative amount, when the payload is a class that Trill compares by its members, as `Ev` is here ([How Trill compares keys and payloads](../equality.md)), the report is `NotSupported` instead: the payload type "does not have a valid equality operator for columnar mode". With a payload comparer on the input whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`, a negative amount gives `CodeGenerationFailed` too (#138). With a negative amount on a stream that Trill knows to have a constant duration, as after `AlterEventDuration(n)`, the query has no `ExtendLifetime` operator and nothing falls back. The new duration is then the old one plus the amount. If it is positive, `ExtendLifetime` becomes `AlterEventDuration` with the new duration, which runs in columnar mode; otherwise it becomes a `Where` that keeps no event.

**Definition:** [ExtendLifetime](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/ExtendLifetime.md) in verification snapshot 2, not pinned by the snapshot's latest agreed pin ([README](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/README.md)).

[!include[Overloads](../../generated/overloads/extend-lifetime.md)]

**See also:** [AlterEventDuration](alter-event-duration.md), [AlterEventLifetime](alter-event-lifetime.md), [ShiftEventLifetime](shift-event-lifetime.md)
