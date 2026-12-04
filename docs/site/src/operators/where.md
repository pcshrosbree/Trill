# Where

Keeps the events whose payload satisfies a predicate.

<div class="trill-marbles" data-op="where"></div>

Lifetimes pass through unchanged: an event either appears in the output with its own lifetime, or not at all.

In the diagram, `a:1` fails `Value > 1` and is dropped; `b:2` and `a:3` keep their lifetimes `[3,9)` and `[6,8)`.

> **Columnar mode differs on a null payload:** in row mode, a predicate that reads a field or property of a null payload, such as `e.Value > 1`, throws `NullReferenceException`. In columnar mode it may instead read a value from that member's column, and keep or drop the event with no error. Check for null in the predicate: `e != null && e.Value > 1`. A predicate that calls a method on a null payload throws in both modes. (#179)

**See also:** [Select](select.md), [Distinct](distinct.md), [SelectMany](select-many.md), [WhereNotExists](where-not-exists.md)
