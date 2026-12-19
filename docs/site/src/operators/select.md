# Select

Transforms each event's payload; lifetimes are unchanged.

<div class="trill-marbles" data-op="select"></div>

Each input event produces exactly one output event with the same lifetime and a new payload.

In the diagram every value is multiplied by ten. Move an input event and its output moves with it.

Three more overloads build a payload of a new type from the old one without listing every field. You pass the new type's constructor, such as `() => new Reading()`, and then either one or two pairs of a field of the new type and an expression for its value, or a dictionary from field name to expression. Public fields and properties with the same name in both types are copied, and the named fields are computed.

> **Columnar mode differs on some selectors:** in the next three cases, columnar mode gives a different value, with no error and no report of a fallback to row mode. An anonymous object created in the selector, such as `new { A = e.Value }`, has in columnar mode a different type from one with the same properties that your own code created, so `Equals` between them returns `false` (#240). A selector that reads a field through a derived class that hides it with a private field of the same name reads the private field instead (#241). `typeof(int[][,])` becomes `typeof(int[,][])`, so its `GetArrayRank()` gives 2 instead of 1 (#242). Run such queries in row mode ([`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)) until these are fixed.

In each example below, the `Select` comes directly after an ingress built with `ToStreamable()`, so Trill fuses it into the ingress ([Row mode](../row-mode.md#setting-the-hook)). With [fallback to row mode allowed](../row-mode.md), columnar mode runs each of these selectors in row mode, and [`Config.RowModeReporter`](../row-mode.md#setting-the-hook) reports `CodeGenerationFailed`. Both modes give the same outcome.

- **Checked arithmetic:** with a value of 1, `checked(e.Value + int.MaxValue)` throws `OverflowException`. `checked(e.Value + 1)` falls back too, although it does not overflow, and gives 2.
- **Checked cast:** with a value of 40000, `checked((short)e.Value)` throws `OverflowException`.
- **A generic method beside a non-generic one of the same name:** with a value of 0, `H<int>(e.Value)` calls `H<int>`, not `H(int)`, and gives 1.
- **An array created with a size:** with a value of 3, `new int[e.Value].GetLength(0)` gives 3.

**Definition:** [Select](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/Select.md) in verification snapshot 2, with its Haskell model [Select.hs](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/formal/src/Trill/Formal/Select.hs), which covers form S1, a selector of the payload only, on interval input.

[!include[Overloads](../../generated/overloads/select.md)]

**See also:** [Where](where.md), [Select (with start time)](select-start-time.md), [SelectMany](select-many.md), [SelectByKey](select-by-key.md)
