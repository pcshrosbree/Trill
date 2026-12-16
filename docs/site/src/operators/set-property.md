# SetProperty

Passes a stream's events through unchanged, but sets one of its properties.

<div class="trill-marbles" data-op="set-property"></div>

Call `SetProperty()`, then a setter such as `IsConstantDuration(true, 4)`, `IsSnapshotSorted(true)` or `PayloadEqualityComparer(comparer)`. The setter returns a stream with the same events and that property changed. Trill does not check the property against the events. Later operators trust it, and can give a wrong result when it is false.

In the diagram, `IsConstantDuration(true, 4)` says that every event lasts 4 ticks, but the input's events last 4, 6 and 2. `ExtendLifetime(1)` trusts the property and gives every event a duration of 5: `b:2 [3,9)` becomes `[3,8)`, not `[3,10)`, and `a:3 [6,8)` becomes `[6,11)`, not `[6,9)`. Without the property, [ExtendLifetime](extend-lifetime.md) adds 1 to each end.

**Definition:** [SetProperty](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/SetProperty.md) in verification snapshot 2.

[!include[Overloads](../../generated/overloads/set-property.md)]

**See also:** [SetProperties](set-properties.md), [GetProperties](get-properties.md), [ExtendLifetime](extend-lifetime.md)
