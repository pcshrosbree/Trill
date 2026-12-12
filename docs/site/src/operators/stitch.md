# Stitch

Joins an event that ends to an event with an equal payload that starts at the same moment, which reverses Chop.

<div class="trill-marbles" data-op="stitch"></div>

> **Columnar mode differs:** in columnar mode, Trill's default, `Stitch` throws `InvalidOperationException` while the query is built when the payload is a class with fields and the default comparer, as `Ev` is here; in this query the [Chop](chop.md) before it refuses first. The message says the payload type "does not have a valid equality operator for columnar mode". Row mode, which the diagram uses, gives the events shown. To avoid the refusal, set on the input a payload comparer whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`. `Stitch` on its own then runs in columnar mode, but in this query the `Chop` before it still runs in row mode, because `Beat`'s columnar code does not compile yet (#224). With this comparer, `Stitch` joins pieces whose payloads are equal by value, in both modes, even when they are different objects. Alternatively, run the query in row mode with [`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode). (#164)

`Stitch()` looks for an event's end and the start of an event with an equal payload at the same time. It removes both, so the two events become one.

The diagram first [chops](chop.md) the input at every multiple of 3, then stitches the pieces. Each event comes back with its original lifetime: `a:1 [1,5)`, `b:2 [3,9)` and `a:3 [6,8)`.

The events come back as a **start edge and an end edge**. When an event starts, Stitch cannot yet know whether another piece will continue it. See [reading the diagrams](../introduction.md#how-trill-emits-an-event-intervals-and-edges).

**Definition:** none in verification snapshot 1.

**See also:** [Chop](chop.md)
