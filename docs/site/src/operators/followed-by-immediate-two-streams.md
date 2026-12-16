# FollowedByImmediate (two streams)

Finds an event on the left followed directly by an event on the right, within a time limit.

<div class="trill-marbles" data-op="followed-by-immediate-two-streams"></div>

> **Runs in row mode for `Ev`:** `FollowedByImmediate` clips the left stream with the right one. When the payload is a class that Trill compares by its members, as `Ev` is here ([How Trill compares keys and payloads](../equality.md)), that clip runs in [row mode](../row-mode.md#fallback-or-refusal) even when row mode is not forced, and the query finds the match shown. `Config.RowModeReporter` reports the fallback as `NotSupported`: the payload type "does not have a valid equality operator for columnar mode". With a payload comparer on both inputs whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`, the clip runs in columnar mode, and the query gives the same events as row mode. With this page's result selector, `(l, r) => new Out(l.Key, l.Value + "+" + r.Value)`, which contains the string literal `"+"`, the join inside `FollowedByImmediate` still runs in row mode, because Trill cannot generate its columnar code for it yet (#221). With `r.Key` in place of the literal, the query runs in columnar mode. With the result selector `(l, r) => l.Value * 10 + r.Value`, the query runs in columnar mode only with the comparer on both inputs: with the comparer on the left input only, the join runs in row mode, and on the right input only, the clip does.

This overload of `FollowedByImmediate` takes a second stream: `left.FollowedByImmediate(right, firstMatch, secondMatch, resultSelector, withinDuration)`. The first event comes from the left stream and must meet `firstMatch`. The second comes from the right stream, must meet `secondMatch`, and must be the next event on the right to start after the first. It must also start less than `withinDuration` after the first. Each result lives for one tick, at the start of the right event.

Only the right stream's events count for "directly": an event on the right that starts between the two prevents the match, but an event on the left does not.

In the diagram the pattern is "an `a` on the left, then an `a` on the right, within 4". The result is labelled `left+right` with the two values. `a:1` at 1 and `a:10` at 2 give `1+10` at 2. `a:3` at 6 has no match: the next event on the right, `a:30` at 10, starts 4 later, and 4 is not less than 4. Drag `a:30` to 9 and `3+30` appears at 9.

`withinDuration` must be at least 2, as for the one-stream form, and a negative value sets no time limit.

**Definition:** [Detect, FollowedByImmediate](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/Detect.md#followedbyimmediate) in verification snapshot 2. It is built from AlterEventDuration, ClipEventDuration, Multicast, Where, ShiftEventLifetime and Join.

[!include[Overloads](../../generated/overloads/followed-by-immediate-two-streams.md)]

**See also:** [FollowedByImmediate](followed-by-immediate.md), [ClipEventDuration](clip-event-duration.md), [Join](join.md)
