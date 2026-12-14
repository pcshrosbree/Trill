# ClipEventDuration

Ends each left event when a right event with the same key starts.

<div class="trill-marbles" data-op="clip-event-duration"></div>

> **Columnar mode differs:** in columnar mode, Trill's default, `ClipEventDuration` throws `InvalidOperationException` while the query is built when the left payload is a class with fields and the default comparer, as `Ev` is here. The message says the payload type "does not have a valid equality operator for columnar mode". When Trill knows that the left input holds only start edges, as after `AlterEventDuration(StreamEvent.InfinitySyncTime)`, and fallback to row mode is allowed, `ClipEventDuration` falls back to row mode instead of refusing. Row mode, which the diagram uses, clips the events as shown. To avoid the refusal, set on the left input a payload comparer whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`. The query then runs in columnar mode. Alternatively, run the query in row mode with [`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode). (#159)

For each left event, the first right event with the same key that starts after the left event's start cuts it short: the left event ends there. Left events with no such right event keep their lifetime.

In the diagram, `a:1 [1,5)` is clipped by `a:10` at 2 and becomes `[1,2)`; `b:2 [3,9)` is clipped by `b:20` at 4 and becomes `[3,4)`; `a:3 [6,8)` keeps its lifetime, because the next `a` on the right starts at 10.

The clipped events are emitted as a **start edge and an end edge**: when the left event starts, Trill cannot yet know whether it will be clipped. See [reading the diagrams](../introduction.md#how-trill-emits-an-event-intervals-and-edges).

> **Columnar mode also differs after a Join that falls back:** if a [Join](join.md) earlier in a columnar query falls back to row mode, `ClipEventDuration` can get payloads rebuilt from the columns as new objects. An eligible class (one with no `Equals` of its own that columnar mode can hold in columns) compares by its members, so its rebuilt end edges still find their start edges ([How Trill compares keys and payloads](../equality.md)). A class whose column members can hold the class again compares references, so Clip then cannot tell which start edge an end edge ends, and where its output depends on that, it throws `InvalidOperationException`. Row mode is not affected. To avoid it, give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. #197 lists the cases this check does not cover. (#197)

**Definition:** [ClipEventDuration](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/ClipEventDuration.md) in verification snapshot 2.

**See also:** [AlterEventDuration](alter-event-duration.md), [WhereNotExists](where-not-exists.md)
