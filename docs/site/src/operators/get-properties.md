# GetProperties

Passes a stream through unchanged, and hands back what Trill knows about it.

<div class="trill-marbles" data-op="get-properties"></div>

`GetProperties(out var p)` returns the same stream, and sets `p` to the stream's properties: what Trill knows about the stream's events, such as whether they all last the same time, and the comparers it uses for keys and payloads. Operators read these properties to choose how to run. Among the members of `p` are `IsConstantDuration` and `ConstantDurationLength`, `IsStartEdgeOnly`, `IsTumbling` and `IsConstantHop`.

In the diagram, after `AlterEventDuration(2)` every event lasts 2 ticks, so `p.ConstantDurationLength` is 2. The `Select` adds it to each event's label.

In columnar mode, the diagram's `Select` falls back to row mode, because its lambda reads a member of `p`, a captured variable: one declared outside the lambda and used inside it. Trill turns a captured variable into a constant only when its type is `bool`, `char`, `string`, a number or an enum, and `p` is a `StreamProperties`. To keep the `Select` columnar, copy the value into a local first, `long length = p.ConstantDurationLength ?? 0;`, and use `length` in the lambda.

**Definition:** none in verification snapshot 3.

[!include[Overloads](../../generated/overloads/get-properties.md)]

**See also:** [SetProperties](set-properties.md), [SetProperty](set-property.md), [AlterEventDuration](alter-event-duration.md)
