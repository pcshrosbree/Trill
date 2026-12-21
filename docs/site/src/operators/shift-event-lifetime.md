# ShiftEventLifetime

Moves every event in time, keeping its duration.

<div class="trill-marbles" data-op="shift-event-lifetime"></div>

For an `amount` of 0 or more, with the shifted times in range, `ShiftEventLifetime(amount)` adds `amount` to each event's start and to its end, and an event that never ends still never ends. The definition leaves open what a negative `amount` does, and what happens when a time is shifted out of range.

In the diagram (amount 2), `a:1 [1,5)` becomes `[3,7)`, `b:2 [3,9)` becomes `[5,11)`, and `a:3 [6,8)` becomes `[8,10)`.

A second overload, `ShiftEventLifetime(start => ...)`, takes a function of each event's start time, so each event can move by its own amount.

**Definition:** [ShiftEventLifetime](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/ShiftEventLifetime.md) in verification snapshot 3.

[!include[Overloads](../../generated/overloads/shift-event-lifetime.md)]

**See also:** [AlterEventLifetime](alter-event-lifetime.md), [AlterEventDuration](alter-event-duration.md)
