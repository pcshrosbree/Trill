# SelectMany

Turns each event into zero or more events, each with the input event's lifetime.

<div class="trill-marbles" data-op="select-many"></div>

The selector returns a sequence of payloads for each input payload. Each payload in the sequence becomes an output event with the input event's lifetime. An empty sequence drops the event, so `SelectMany` can filter as well as expand.

In the diagram, each event becomes as many events as its value: `a:1` gives one, `b:2` two and `a:3` three, all with their input's lifetime.

An overload takes `(start, payload)`, as [Select (with start time)](select-start-time.md) does. [SelectManyByKey](select-many-by-key.md) also passes the stream's key, as [SelectByKey](select-by-key.md) does.

> **Columnar mode differs on a null payload:** if the payload can be null, guard it in the selector and return an empty sequence for it: write `e == null ? Enumerable.Empty<int>() : Enumerable.Repeat(e.Value, 1)`, not `Enumerable.Repeat(e.Value, 1)`. Without the guard, row mode throws `NullReferenceException`, and columnar mode may return events for the null payload, with no error. A selector that calls a method on a null payload throws in both modes. (#179)

> **Columnar mode differs on comparing the payload with itself:** within one evaluation, a lambda's argument is one object, so for a class payload `ReferenceEquals(e, e)` is `true` in C#, and row mode agrees. Columnar mode stores a class payload with fields as one column per field, and builds a new object from those columns at each use of `e`. So in columnar mode the comparison is `false`, and a selector such as `e => Enumerable.Repeat(7, ReferenceEquals(e, e) ? 2 : 1)` gives one event instead of two. Run such queries in row mode ([`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)) until this is fixed. (#111)

> **Known fault in both modes:** a query can hang when a `Select` is directly followed by a `SelectMany` whose selector returns an array, and Trill fuses both into the ingress, as it does for operators that directly follow `ToStreamable()` on `StreamEvent`s. The query then returns the first element of the first non-empty array again and again. For example, straight after `ToStreamable()`, `Select(r => r.Arr).SelectMany(a => a)` hangs, and so does `Select(r => r).SelectMany(r => r.Arr)`. A `Where` before the `Select` does not prevent it. Until this is fixed, drop the `Select` and write `SelectMany(r => r.Arr)`, or write `Select(r => r.Arr.AsEnumerable()).SelectMany(a => a)`. (#245)

**Definition:** [SelectMany](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/SelectMany.md), forms O1 and O2, in verification snapshot 3.

[!include[Overloads](../../generated/overloads/select-many.md)]

**See also:** [Select](select.md), [Where](where.md), [SelectByKey](select-by-key.md), [SelectManyByKey](select-many-by-key.md)
