# SetProperties

Passes a stream's events through unchanged, but replaces its properties with others.

<div class="trill-marbles" data-op="set-properties"></div>

`SetProperties(p)` returns a stream with the same events and the properties `p`, which usually come from another stream's `Properties` or from [GetProperties](get-properties.md). Trill does not check them against the events. Later operators trust them, and can give a wrong result when they are false.

In the diagram, the properties come from `input.AlterEventDuration(4)`, so they say that every event lasts 4 ticks. The input's events last 4, 6 and 2 ticks. `ExtendLifetime(1)` trusts the properties and gives every event a duration of 5: `b:2 [3,9)` becomes `[3,8)`, not `[3,10)`, and `a:3 [6,8)` becomes `[6,11)`, not `[6,9)`. Without the `SetProperties`, [ExtendLifetime](extend-lifetime.md) adds 1 to each end.

**Definition:** none in verification snapshot 3.

[!include[Overloads](../../generated/overloads/set-properties.md)]

**See also:** [SetProperty](set-property.md), [GetProperties](get-properties.md), [ExtendLifetime](extend-lifetime.md)
