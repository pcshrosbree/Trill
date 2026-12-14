# RepetitiveHoppingWindowLifetime

Like HoppingWindowLifetime, but cuts each event into one piece per hop, so an aggregate reports a result at every hop.

<div class="trill-marbles" data-op="repetitive-hopping-window"></div>

> **Columnar mode differs:** in columnar mode, Trill's default, this query throws `InvalidOperationException` while it is built when the payload is a class with fields and the default comparer, as `Ev` is here. The query ends with a [Chop](chop.md), which uses `Beat`. The message names `Beat` and says the payload type "does not have a valid equality operator for columnar mode". Row mode, which the diagram uses, gives the events shown. To avoid the refusal, set on the input a payload comparer whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`. The query then builds and gives the same events as row mode, but `Beat` still runs in row mode, because its columnar code does not compile yet (#224). Alternatively, run the query in row mode with [`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode). (#164)

`RepetitiveHoppingWindowLifetime(size, period)` is [HoppingWindowLifetime](hopping-window.md) with the same arguments, followed by [Chop](chop.md) at every multiple of `period`. The size and the period must be positive: a value of 0 or less throws `ArgumentException` when the operator is called (#166).

In the diagram (size 4, period 2), HoppingWindowLifetime gives `a:1` and `b:2` the lifetime `[2,6)`, and Chop cuts it into `[2,4)` and `[4,6)`. Likewise `a:3` at 4 gives `[4,6)` and `[6,8)`, `b:4` at 7 gives `[8,10)` and `[10,12)`, and `a:5` at 9 gives `[10,12)` and `[12,14)`.

After HoppingWindowLifetime, an aggregate reports only when its result changes. After this operator, it reports at every hop, even when the result is the same.

**Definition:** [RepetitiveHoppingWindowLifetime](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/RepetitiveHoppingWindowLifetime.md) in verification snapshot 2, not pinned by the snapshot's latest agreed pin ([README](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/README.md)).

**See also:** [HoppingWindowLifetime](hopping-window.md), [Chop](chop.md), [Sum (hopping window)](sum.md)
