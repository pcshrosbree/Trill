# ExtendLifetime

Makes every event last longer by a fixed amount, keeping its start time.

<div class="trill-marbles" data-op="extend-lifetime"></div>

`ExtendLifetime(amount)` adds `amount` to each event's end time.

In the diagram (amount 2), `a:1 [1,5)` becomes `[1,7)`, `b:2 [3,9)` becomes `[3,11)`, and `a:3 [6,8)` becomes `[6,10)`.

A negative amount shortens each event instead. An event that would no longer outlast its start is dropped: with an amount of -3, `[1,5)` becomes `[1,2)`, while `[3,6)` and `[6,8)` disappear.

> **Columnar mode refuses a negative amount on a class payload:** in columnar mode, Trill's default, `ExtendLifetime` with a negative amount throws `InvalidOperationException` while the query is built when the payload is a class with fields and the default comparer, as `Ev` is here. The message says the payload type "does not have a valid equality operator for columnar mode". A positive amount, as in the diagram, does not refuse. A negative amount does not refuse either when Trill knows that the stream has a constant duration, as after `AlterEventDuration(n)`. The new duration is then the old one plus the amount. If it is positive, `ExtendLifetime` becomes `AlterEventDuration` with the new duration, which runs in columnar mode; otherwise it becomes a `Where` that keeps no event. To avoid the refusal, set on the input a payload comparer whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`. The query then builds and gives the same events as row mode, but `ExtendLifetime` still runs in row mode, because its columnar code does not compile yet (#138). Alternatively, run the query in row mode with [`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode). (#164)

**Definition:** [ExtendLifetime](https://github.com/pcshrosbree/Trill/blob/bb3aff25b8fb9b8e4d84831c755ac8ebd034c60b/verification/definitions/ExtendLifetime.md) in verification snapshot 1, not pinned by the snapshot's latest agreed pin ([README](https://github.com/pcshrosbree/Trill/blob/bb3aff25b8fb9b8e4d84831c755ac8ebd034c60b/verification/README.md)).

**See also:** [AlterEventDuration](alter-event-duration.md), [AlterEventLifetime](alter-event-lifetime.md), [ShiftEventLifetime](shift-event-lifetime.md)
