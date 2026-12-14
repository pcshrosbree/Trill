# Chop

Cuts every event at each multiple of a period, so that no piece crosses a boundary.

<div class="trill-marbles" data-op="chop"></div>

> **Columnar mode differs:** in columnar mode, Trill's default, `Chop` throws `InvalidOperationException` while the query is built when the payload is a class with fields and the default comparer, as `Ev` is here. The message names `Beat`, which `Chop` uses, and says the payload type "does not have a valid equality operator for columnar mode". Row mode, which the diagram uses, gives the events shown. To avoid the refusal, set on the input a payload comparer whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`. The query then builds and gives the same events as row mode, but `Beat` still runs in row mode, because its columnar code does not compile yet (#224). Alternatively, run the query in row mode with [`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode). (#164)

`Chop(offset, period)` cuts each event at every boundary inside it. The boundaries are `offset` plus each multiple of `period`. Each piece keeps the event's payload. The period must be positive: a period of 0 or less throws `ArgumentException` when `Chop` is called (#166).

In the diagram (offset 0, period 3), `a:1 [1,5)` is cut at 3 into `[1,3)` and `[3,5)`, and `b:2 [3,9)` is cut at 6 into `[3,6)` and `[6,9)`. `a:3 [6,8)` crosses no boundary and stays whole.

With offset 1 and the same period, the boundaries are 1, 4 and 7, so `b:2 [3,9)` becomes `[3,4)`, `[4,7)` and `[7,9)`.

[Stitch](stitch.md) joins the pieces back together.

**Definition:** [Chop](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/Chop.md) in verification snapshot 2, not pinned by the snapshot's latest agreed pin ([README](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/README.md)).

**See also:** [Stitch](stitch.md), [RepetitiveHoppingWindowLifetime](repetitive-hopping-window.md)
