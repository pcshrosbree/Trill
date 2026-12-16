# Chop

Cuts every event at each multiple of a period, so that no piece crosses a boundary.

<div class="trill-marbles" data-op="chop"></div>

> **Runs in row mode for `Ev`:** when the payload is a class that Trill compares by its members, as `Ev` is here ([How Trill compares keys and payloads](../equality.md)), `Chop` runs in [row mode](../row-mode.md#fallback-or-refusal) even when row mode is not forced, and gives the events shown. `Config.RowModeReporter` reports the fallback as `NotSupported`, naming `Beat`, which `Chop` uses: the payload type "does not have a valid equality operator for columnar mode". With a payload comparer on the input whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`, `Beat` still runs in row mode, and the report is `CodeGenerationFailed`, because its columnar code does not compile yet (#224).

`Chop(offset, period)` cuts each event at every boundary inside it. The boundaries are `offset` plus each multiple of `period`. Each piece keeps the event's payload. The period must be positive: a period of 0 or less throws `ArgumentException` when `Chop` is called (#166).

In the diagram (offset 0, period 3), `a:1 [1,5)` is cut at 3 into `[1,3)` and `[3,5)`, and `b:2 [3,9)` is cut at 6 into `[3,6)` and `[6,9)`. `a:3 [6,8)` crosses no boundary and stays whole.

With offset 1 and the same period, the boundaries are 1, 4 and 7, so `b:2 [3,9)` becomes `[3,4)`, `[4,7)` and `[7,9)`.

[Stitch](stitch.md) joins the pieces back together.

**Definition:** [Chop](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/Chop.md) in verification snapshot 2, not pinned by the snapshot's latest agreed pin ([README](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/README.md)).

[!include[Overloads](../../generated/overloads/chop.md)]

**See also:** [Stitch](stitch.md), [RepetitiveHoppingWindowLifetime](repetitive-hopping-window.md)
