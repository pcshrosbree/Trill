# AlterEventDuration

Gives every event a new duration, keeping its start time.

<div class="trill-marbles" data-op="alter-event-duration"></div>

For a positive `d` with `start + d` below `InfinitySyncTime`, `AlterEventDuration(d)` sets each event's lifetime to `[start, start + d)`. It is the usual way to turn one-tick events into intervals, so that later operators such as joins and patterns can see them overlap.

In the diagram each one-tick input becomes a three-tick interval: `a:1` at 1 becomes `[1,4)`.

> **Results can differ by path for very large durations:** `AlterEventDuration(d)` checks only that `d` is positive. Trill either fuses the operator into the ingress or runs it as its own operator. #267 ran both: directly after `ToStreamable()` on an observable of stream events, which is fused, and after a `Union`, which is not. If `d` is exactly `InfinitySyncTime`, both paths give a start edge. For other durations, if the event's start plus `d` equals `InfinitySyncTime`, the fused path gives a start edge. If the sum is larger but still fits in `long`, the fused path gives an interval ending past `InfinitySyncTime`. In both cases the unfused path throws `ArgumentOutOfRangeException`. If the sum overflows `long`, both paths turn the event into a punctuation or an end edge, with no error. Row and columnar modes agree. ([#267](https://github.com/pcshrosbree/Trill/issues/267))

**Definition:** [AlterEventDuration](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/AlterEventDuration.md) in verification snapshot 3.

[!include[Overloads](../../generated/overloads/alter-event-duration.md)]

**See also:** [ClipEventDuration](clip-event-duration.md), [TumblingWindowLifetime](tumbling-window.md), [Detect](detect.md)
