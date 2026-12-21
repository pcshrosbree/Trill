# Where

Keeps the events whose payload satisfies a predicate.

<div class="trill-marbles" data-op="where"></div>

Lifetimes pass through unchanged: an event either appears in the output with its own lifetime, or not at all.

In the diagram, `a:1` fails `Value > 1` and is dropped; `b:2` and `a:3` keep their lifetimes `[3,9)` and `[6,8)`.

The predicate must not change the payload it is given: `Where` is defined on the payload's value, so what it does with a predicate that changes the payload is unspecified, in every mode. [#112](https://github.com/pcshrosbree/Trill/issues/112) is an example. See [Lambdas must not change their argument](../lambdas.md).

> **Columnar mode differs on a null payload:** if the payload can be null, guard it in the predicate: write `e != null && e.Value > 1`, not `e.Value > 1`. Without the guard, row mode throws `NullReferenceException`, and columnar mode may return events for the null payload, with no error. A predicate that calls a method on a null payload throws in both modes. (#179)

In each example below, the `Where` comes directly after an ingress built with `ToStreamable()`, so Trill fuses it into the ingress ([Row mode](../row-mode.md#setting-the-hook)). With [fallback to row mode allowed](../row-mode.md), columnar mode runs each of these predicates in row mode, and [`Config.RowModeReporter`](../row-mode.md#setting-the-hook) reports `CodeGenerationFailed`. Both modes give the same outcome.

- **Checked cast:** with values 5 and 40000, `checked((short)e.Value) == -25536` throws `OverflowException`. With values 5 and 6, `checked((short)e.Value) == 5` falls back too, although neither overflows, and keeps the 5.
- **Checked arithmetic:** with a value of 1, `checked(e.Value + int.MaxValue) < 0` throws `OverflowException`.
- **A generic method beside a non-generic one of the same name:** with values 0, 1 and 2, `H<int>(e.Value) == 1` calls `H<int>`, not `H(int)`, and keeps the 0.

## When you would use it

Use `Where` when you can decide whether to keep an event by looking at its payload alone: the readings from one sensor, or the orders over a set amount.

For example, from a stream of temperature readings, keep those above 30 degrees: a reading of 31 stays, with the lifetime it had, and a reading of 25 is dropped.

The situations and the example above are this fork's own. Microsoft's guide uses `Where` for this question:

> What are the context switch events on cores 1 and 2?
>
> — Microsoft, [*Trill Query Writing Guide*](https://github.com/pcshrosbree/Trill/blob/master/docs/microsoft-guides-2018/TrillQueryWritingGuide.pdf), section 3, "Where and Select" (page 8 of the PDF), Figure 13.

**Definition:** [Where](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/Where.md) in verification snapshot 3, with its Haskell model [Where.hs](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/formal/src/Trill/Formal/Where.hs), whose comments cite rules R1–R7, R9 and R10, and ambiguities A1–A4.

[!include[Overloads](../../generated/overloads/where.md)]

**See also:** [Select](select.md), [Distinct](distinct.md), [SelectMany](select-many.md), [WhereNotExists](where-not-exists.md)
