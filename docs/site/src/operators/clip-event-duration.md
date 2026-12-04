# ClipEventDuration

Ends each left event when a right event with the same key starts.

<div class="trill-marbles" data-op="clip-event-duration"></div>

> **Columnar mode differs:** in columnar mode this query throws `InvalidOperationException` while it is built, because `Ev` is a class with default equality. Row mode, which the diagram uses, clips the events as shown. (#159)

For each left event, the first right event with the same key that starts after the left event's start cuts it short: the left event ends there. Left events with no such right event keep their lifetime.

In the diagram, `a:1 [1,5)` is clipped by `a:10` at 2 and becomes `[1,2)`; `b:2 [3,9)` is clipped by `b:20` at 4 and becomes `[3,4)`; `a:3 [6,8)` keeps its lifetime, because the next `a` on the right starts at 10.

The clipped events are emitted as a **start edge and an end edge**: when the left event starts, Trill cannot yet know whether it will be clipped. See [reading the diagrams](../introduction.md#how-trill-emits-an-event-intervals-and-edges).

> **Columnar mode also differs after a Join that falls back:** if a [Join](join.md) earlier in a columnar query falls back to row mode, `ClipEventDuration` can get payloads rebuilt from the columns as new objects. By default, Trill compares payloads of a class that neither overrides `Equals(object)` nor implements `IEquatable<T>` by reference, so Clip then cannot tell which start edge an end edge ends, and where its output depends on that, it throws `InvalidOperationException`. Row mode is not affected. To avoid it, give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. #197 lists the cases this check does not cover. (#197)

**See also:** [AlterEventDuration](alter-event-duration.md), [WhereNotExists](where-not-exists.md)
