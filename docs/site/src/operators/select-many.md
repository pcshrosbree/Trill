# SelectMany

Turns each event into zero or more events, each with the input event's lifetime.

<div class="trill-marbles" data-op="select-many"></div>

The selector returns a sequence of payloads for each input payload. Each payload in the sequence becomes an output event with the input event's lifetime. An empty sequence drops the event, so `SelectMany` can filter as well as expand.

In the diagram, each event becomes as many events as its value: `a:1` gives one, `b:2` two and `a:3` three, all with their input's lifetime.

An overload takes `(start, payload)`, as [Select (with start time)](select-start-time.md) does. [SelectManyByKey](select-many-by-key.md) also passes the stream's key, as [SelectByKey](select-by-key.md) does.

> **Columnar mode differs on a null payload:** in row mode, a selector that reads a field or property of a null payload, such as `e.Value`, throws `NullReferenceException`. In columnar mode it may instead read a value from that member's column, and return events for the null payload with no error. Check for null in the selector, and return an empty sequence for a null payload: `e == null ? Enumerable.Empty<int>() : Enumerable.Repeat(e.Value, 1)`. A selector that calls a method on a null payload throws in both modes. (#179)

**See also:** [Select](select.md), [Where](where.md), [SelectByKey](select-by-key.md), [SelectManyByKey](select-many-by-key.md)
