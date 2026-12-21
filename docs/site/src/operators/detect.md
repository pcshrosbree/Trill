# Detect

Finds sequences of events that match a pattern within a maximum duration.

<div class="trill-marbles" data-op="detect"></div>

`Detect` runs an automaton (Trill's AFA) over the stream. `SingleElement(predicate)` steps match one event each, in order. A match is reported when its last event arrives, and it lives until the **first** event of the match plus `maxDuration`.

In the diagram the pattern is "an `a`, then a `b`, within 4". `a` at 1 and `b` at 2 give a match `[2,5)`: it starts at 2, when the `b` completes it, and ends at 1 + 4. `a` at 4 and `b` at 7 give `[7,8)`, ending at 4 + 4. The `a` at 9 has no `b` after it.

Drag the `b` at 7 to 9 and the second match disappears: a match starting with the `a` at 4 must complete before 4 + 4. Drag it to 10, 11 or 12 and a new match forms instead, with the `a` at 9. From 13 on, that match has expired too, and only the first match remains.

> **Columnar mode differs on comparing the payload with itself:** within one evaluation, a lambda's argument is one object, so for a class payload `ReferenceEquals(e, e)` is `true` in C#, and row mode agrees. Columnar mode stores a class payload with fields as one column per field, and builds a new object from those columns at each use of `e`. So in columnar mode the comparison is `false`: a step whose condition is `e => ReferenceEquals(e, e)` matches nothing, and a step's aggregator such as `(e, r) => ReferenceEquals(e, e) ? 1 : 2` gives `2` instead of `1`. Run such queries in row mode ([`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)) until this is fixed. (#111)

**Definition:** [Detect](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/Detect.md) in verification snapshot 3.

[!include[Overloads](../../generated/overloads/detect.md)]

**See also:** [DefinePattern](define-pattern.md), [FollowedByImmediate](followed-by-immediate.md), [AlterEventDuration](alter-event-duration.md), [Join](join.md)
