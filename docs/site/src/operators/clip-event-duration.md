# ClipEventDuration

Ends each left event when a right event with the same key starts.

<div class="trill-marbles" data-op="clip-event-duration"></div>

> **Runs in row mode for `Ev`:** when the left payload is a class that Trill compares by its members, as `Ev` is here ([How Trill compares keys and payloads](../equality.md)), `ClipEventDuration` runs in [row mode](../row-mode.md#fallback-or-refusal) even when row mode is not forced, and clips the events as shown. `Config.RowModeReporter` reports the fallback as `NotSupported`: the payload type "does not have a valid equality operator for columnar mode", and the message suggests the comparer below. With a payload comparer on the left input whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`, the query runs in columnar mode.

For each left event, the first right event with the same key that starts after the left event's start cuts it short: the left event ends there. Left events with no such right event keep their lifetime.

In the diagram, `a:1 [1,5)` is clipped by `a:10` at 2 and becomes `[1,2)`; `b:2 [3,9)` is clipped by `b:20` at 4 and becomes `[3,4)`; `a:3 [6,8)` keeps its lifetime, because the next `a` on the right starts at 10.

The clipped events are emitted as a **start edge and an end edge**: when the left event starts, Trill cannot yet know whether it will be clipped. See [reading the diagrams](../introduction.md#how-trill-emits-an-event-intervals-and-edges).

> **Columnar mode differs after a Join that falls back:** if a [Join](join.md) earlier in a columnar query falls back to row mode, `ClipEventDuration` can get payloads rebuilt from the columns as new objects. An eligible class (one with no `Equals` of its own that columnar mode can hold in columns) compares by its members, so its rebuilt end edges still find their start edges ([How Trill compares keys and payloads](../equality.md)). A class whose column members can hold the class again compares references, so Clip then cannot tell which start edge an end edge ends, and where its output depends on that, it throws `InvalidOperationException`. Row mode is not affected. To avoid it, give the payload type `Equals(object)` and `GetHashCode` that compare values, or implement `IEquatable<T>` with a matching `GetHashCode`, or run in row mode. #197 lists the cases this check does not cover. (#197)

## When you would use it

Use `ClipEventDuration` when each event holds until the next one of its kind replaces it: a machine's status until its next status change, or a price quote until the next quote for the same symbol. Give each event an open-ended lifetime, then clip the stream by itself, matching on the key. Each event ends where the next event with its key starts. If no later event has its key, it stays open-ended.

For example, take quotes keyed by their symbol, a string, with no comparer of your own. Quotes for one symbol start at 1, 4 and 9, each with an open-ended lifetime. After clipping, the first two have the lifetimes `[1,4)` and `[4,9)`. The quote at 9 stays open-ended, because the stream has no later quote for that symbol.

The situations and the example above are this fork's own. Microsoft's guide uses `ClipEventDuration` the same way, on a stream of context switches:

> Now we have brought all of our data together, but it is actually too much, since we only want to join consecutive context switches on the same core. We therefore make use of an operator called ClipEventDuration that clips an event’s lifetime using the first qualifying event from a (potentially) different stream with a later timestamp.
>
> — Microsoft, [*Trill Query Writing Guide*](https://github.com/pcshrosbree/Trill/blob/master/docs/microsoft-guides-2018/TrillQueryWritingGuide.pdf), section 6, "ClipEventDuration" (page 13 of the PDF).

**Definition:** [ClipEventDuration](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/ClipEventDuration.md) in verification snapshot 2.

[!include[Overloads](../../generated/overloads/clip-event-duration.md)]

**See also:** [AlterEventDuration](alter-event-duration.md), [WhereNotExists](where-not-exists.md)
