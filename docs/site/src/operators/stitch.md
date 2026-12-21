# Stitch

Joins an event that ends to an event with an equal payload that starts at the same moment, which reverses Chop.

<div class="trill-marbles" data-op="stitch"></div>

> **Runs in row mode for `Ev`:** when the payload is a class that Trill compares by its members, as `Ev` is here ([How Trill compares keys and payloads](../equality.md)), `Stitch` on its own runs in [row mode](../row-mode.md#fallback-or-refusal) even when row mode is not forced, and gives the same events as row mode; `Config.RowModeReporter` reports the fallback as `NotSupported`: the payload type "does not have a valid equality operator for columnar mode". In this query the [Chop](chop.md) before it falls back at `Beat`, which `Chop` uses. The query gives the events shown, and the `Beat` fallback is the only one reported. With a payload comparer on the input whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`, `Stitch` on its own runs in columnar mode, but in this query the `Chop` before it still runs in row mode, because `Beat`'s columnar code does not compile yet (#224). With or without this comparer, `Stitch` joins pieces whose payloads are equal by value, in both modes, even when they are different objects.

`Stitch()` looks for an event's end and the start of an event with an equal payload at the same time. It removes both, so the two events become one.

The diagram first [chops](chop.md) the input at every multiple of 3, then stitches the pieces. Each event comes back with its original lifetime: `a:1 [1,5)`, `b:2 [3,9)` and `a:3 [6,8)`.

The events come back as a **start edge and an end edge**. When an event starts, Stitch cannot yet know whether another piece will continue it. See [reading the diagrams](../introduction.md#how-trill-emits-an-event-intervals-and-edges).

**Definition:** none in verification snapshot 3.

[!include[Overloads](../../generated/overloads/stitch.md)]

**See also:** [Chop](chop.md)
