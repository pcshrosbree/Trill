# Where

Keeps the events whose payload satisfies a predicate.

<div class="trill-marbles" data-op="where"></div>

Lifetimes pass through unchanged: an event either appears in the output with its own lifetime, or not at all.

In the diagram, `a:1` fails `Value > 1` and is dropped; `b:2` and `a:3` keep their lifetimes `[3,9)` and `[6,8)`.

The predicate must not change the payload it is given: `Where` is defined on the payload's value, so what it does with a predicate that changes the payload is unspecified, in every mode. [#112](https://github.com/pcshrosbree/Trill/issues/112) is an example. See [Lambdas must not change their argument](../lambdas.md).

> **Columnar mode differs on a null payload:** if the payload can be null, guard it in the predicate: write `e != null && e.Value > 1`, not `e.Value > 1`. Without the guard, row mode throws `NullReferenceException`, and columnar mode may return events for the null payload, with no error. A predicate that calls a method on a null payload throws in both modes. (#179)

> **Columnar mode differs on checked arithmetic and generic methods:** in columnar mode, a predicate with a `checked` cast or `checked` arithmetic loses the check. For example, with a value of 40000, `checked((short)e.Value) == -25536` throws `OverflowException` in row mode, but in columnar mode the cast is dropped and the event is not kept, with no error (#155). A predicate that calls a generic method with a type argument, such as `H<int>(e.Value)`, can call a non-generic method of the same name, `H(int)`, instead (#156). Run such queries in row mode ([`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)) until these are fixed.

**Definition:** [Where](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/definitions/Where.md) in verification snapshot 2, with its Haskell model [Where.hs](https://github.com/pcshrosbree/Trill/blob/3ce586f8c6d21640c0e5cfb45255dbdea751adbb/verification/formal/src/Trill/Formal/Where.hs), whose comments cite rules R1–R7, R9 and R10, and ambiguities A1–A4.

**See also:** [Select](select.md), [Distinct](distinct.md), [SelectMany](select-many.md), [WhereNotExists](where-not-exists.md)
