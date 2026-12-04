# Select

Transforms each event's payload; lifetimes are unchanged.

<div class="trill-marbles" data-op="select"></div>

Each input event produces exactly one output event with the same lifetime and a new payload.

In the diagram every value is multiplied by ten. Move an input event and its output moves with it.

Three more overloads build a payload of a new type from the old one without listing every field. You pass the new type's constructor, such as `() => new Reading()`, and then either one or two pairs of a field of the new type and an expression for its value, or a dictionary from field name to expression. Public fields and properties with the same name in both types are copied, and the named fields are computed.

> **Columnar mode differs on checked arithmetic and generic methods:** in columnar mode, a selector with `checked` arithmetic or a `checked` cast loses the check. For example, with a value of 1, `checked(e.Value + int.MaxValue)` throws `OverflowException` in row mode, but in columnar mode it wraps to -2147483648, with no error (#155). A selector that calls a generic method with a type argument, such as `H<int>(e.Value)`, can call a non-generic method of the same name, `H(int)`, instead (#156). Run such queries in row mode (`Config.ForceRowBasedExecution = true`) until these are fixed.

**See also:** [Where](where.md), [Select (with start time)](select-start-time.md), [SelectMany](select-many.md), [SelectByKey](select-by-key.md)
