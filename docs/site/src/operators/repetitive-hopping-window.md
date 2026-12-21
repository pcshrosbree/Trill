# RepetitiveHoppingWindowLifetime

Like HoppingWindowLifetime, but cuts each event into one piece per hop, so an aggregate reports a result at every hop.

<div class="trill-marbles" data-op="repetitive-hopping-window"></div>

> **Runs in row mode for `Ev`:** the query ends with a [Chop](chop.md), which uses `Beat`. When the payload is a class that Trill compares by its members, as `Ev` is here ([How Trill compares keys and payloads](../equality.md)), `Beat` runs in [row mode](../row-mode.md#fallback-or-refusal) even when row mode is not forced, and the query gives the events shown. `Config.RowModeReporter` reports the fallback as `NotSupported`, naming `Beat`: the payload type "does not have a valid equality operator for columnar mode". With a payload comparer on the input whose equality and hash expressions only read the payload's fields or properties, such as `.SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))`, `Beat` still runs in row mode, and the report is `CodeGenerationFailed`, because its columnar code does not compile yet (#224).

In Trill's own tests on point events, `RepetitiveHoppingWindowLifetime(size, period)` gives the same events as [HoppingWindowLifetime](hopping-window.md) with the same arguments followed by [Chop](chop.md) at every multiple of `period`. The definition leaves open how many output events each input event gives, how long they are and where they lie (its A1), and HoppingWindowLifetime's conventions do not apply to it (its A2). In Trill, the size and the period must be positive: a value of 0 or less throws `ArgumentException` when the operator is called (#166).

In the diagram (size 4, period 2), HoppingWindowLifetime gives `a:1` and `b:2` the lifetime `[2,6)`, and Chop cuts it into `[2,4)` and `[4,6)`. Likewise `a:3` at 4 gives `[4,6)` and `[6,8)`, `b:4` at 7 gives `[8,10)` and `[10,12)`, and `a:5` at 9 gives `[10,12)` and `[12,14)`.

After HoppingWindowLifetime, an aggregate reports only when its result changes. After this operator, it reports at every hop, even when the result is the same.

**Definition:** [RepetitiveHoppingWindowLifetime](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/RepetitiveHoppingWindowLifetime.md) in verification snapshot 3.

[!include[Overloads](../../generated/overloads/repetitive-hopping-window.md)]

**See also:** [HoppingWindowLifetime](hopping-window.md), [Chop](chop.md), [Sum (hopping window)](sum.md)
