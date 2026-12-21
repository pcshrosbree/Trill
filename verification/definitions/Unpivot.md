# Unpivot

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state. The only source for this operator is its entry
`XML:Unpivot`: one summary sentence, a returns line and one line for each parameter. No prose
source (QWG, INT, ING, BP, UDA, HA, TRILL14, CEDR07) contains the word `pivot`. The entry says
what an output payload is. It does not say which data of an input payload become output events
(A1), so no rule here fixes how many events an input event gives.

## Signature

From `XML:Unpivot`, one overload:

```csharp
public static IStreamable<TKey, TResult> Unpivot<TKey, TInput, TPivotKey, TValue, TResult>(
    this IStreamable<TKey, TInput> inputStreamable,
    Expression<Func<TResult>> initializer,
    Expression<Func<TInput, TPivotKey>> keySelector,
    Expression<Func<TResult, string>> attributeSelector,
    Expression<Func<TResult, TValue>> valueSelector) where TResult : new()
```

"Rotates a stream of payload objects into a stream of key-attribute-value triples corresponding
to the data from the input payloads." It returns "A stream of key-attribute-value triples
corresponding to the original data stream."

## Parameters

- `inputStreamable`: "The source streamable to unpivot." `TKey` is "The type of the grouping key
  of the input streamable."
- `initializer`: "A constructor describing how to create output values." It takes no argument.
  `TResult`, "The type of the result.", must have a parameterless constructor (`new()`).
- `keySelector`: "A selector function returning the unpivot key." It takes an input payload.
- `attributeSelector`: "A selector function stating what field in the return type holds desired
  unpivoted attributes." It takes a `TResult` and returns a `string`.
- `valueSelector`: "A selector function stating what field in the return type holds desired
  unpivoted values." It takes a `TResult` and returns a `TValue`, "The type of the value
  component of the unpivot operation."

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

A *triple* is an output payload. For an input event `e` with payload `p`, `K(p)` is
`keySelector(p)`.

- **R1.** Every output payload is a triple of a key, an attribute and a value, of type
  `TResult`: the result is "A stream of key-attribute-value triples". [XML:Unpivot]
- **R2.** Every output payload is made by `initializer`: "A constructor describing how to create
  output values." [XML:Unpivot]
- **R3.** The key of a triple that comes from input payload `p` is `K(p)`: `keySelector` is "A
  selector function returning the unpivot key", and its parameter is the input payload. For a
  `keySelector` that is a pure function, all triples from one input event have the same key.
  (the second sentence is inferred from R5; a selector that is not pure: A6.) Where the key is
  held in `TResult` is A2. [XML:Unpivot]
- **R4.** `attributeSelector` and `valueSelector` name places in `TResult`; they are not applied
  to input payloads and compute nothing from the input. A triple's attribute, a `string`, is
  held in the field that `attributeSelector` names, and its value, a `TValue`, in the field
  that `valueSelector` names: each selector states "what field in the return type holds" them.
  (That they compute nothing from the input is inferred from their parameter type, `TResult`.)
  [XML:Unpivot]
- **R5.** Each triple carries one datum of one input payload: the triples are "corresponding to
  the data from the input payloads". The attribute says which datum it is, and the value is the
  datum. (inferred from "Rotates a stream of payload objects into a stream of
  key-attribute-value triples": what one payload object holds side by side comes out as several
  triples.) What the attribute string is, is A9 (narrowed in the fold: the draft took it, as
  part of this inference, to be the name of the field or property of `TInput` that holds the
  datum). Which data of a payload give a triple is A1. [XML:Unpivot]
- **R6.** Each output event comes from exactly one input data event and has that event's
  grouping key. (inferred from R5 and from the return type, `IStreamable<TKey, TResult>`, whose
  `TKey` is the input's.) An input with no data events gives no output data events.
  [XML:Unpivot; model M12]
- **R7.** Each output event has the lifetime of the input event it comes from. (inferred: the
  summary names a change of payloads only, and the output is said to be "corresponding to the
  original data stream"; no source says it.) So the output snapshot at `t` holds the triples of
  exactly the input events alive at `t`. [XML:Unpivot; model M7]
- **R8.** The operator acts on each event by itself: the triples of an event depend on its
  payload alone, and two input events with equal payloads each give their own triples. (inferred
  from R5 and from the per-payload wording, "the data from the input payloads".)
  [XML:Unpivot; model M11]
- **R9.** The output is in non-decreasing sync time order. [INT p.2; model M6]

## Event form

- By R7 the output events of an input event `[Vs, Ve)` each have the lifetime `[Vs, Ve)`. No
  source says in which physical form they come: whether an interval gives intervals, and
  whether a start edge and its end edge give, for each triple, a start edge and a matching end
  edge (A5).
- The operator is not said to merge or coalesce: equal triples from different input events are
  separate events (R8).

## Edge cases

- **Empty input.** No output data events (R6).
- **Simultaneous timestamps.** Each event gives its own triples (R8). Their order at one sync
  time is A3.
- **Intervals touching at a boundary.** Two events; the triples of each keep its lifetime (R7),
  so equal triples meet at the boundary and are not coalesced.
- **A single event.** Its triples, all with its lifetime and key (R3, R6, R7); how many is A1.
- **Punctuation only.** No output data events (R6). Punctuations emitted: A7.
- **Events that never end.** Their triples never end (R7).
- **A payload with a null or missing member.** A4.
- **Extreme parameter values.** There is no numeric parameter. Selectors: A6.

## Ambiguities

- **A1. Which data of an input payload become triples?** The summary says only "the data from
  the input payloads". Candidates, none stated by a source: (a) every public field and property
  of `TInput`; (b) those that `keySelector` does not read; (c) those whose type is `TValue`, or
  can be converted to it; (d) those among them that hold a value (A4). The number of output
  events for one input event is the number of such data, so it is open too. The sources
  exclude no other reading.
- **A2. Where is the key held in the output payload?** `attributeSelector` and `valueSelector`
  name the places of the attribute and the value; no parameter names a place for the key, and
  `initializer` takes no argument. Reading (a): in members of `TResult` that have the names of
  the key's members. Reading (b): in one member of type `TPivotKey`. No source says, and the
  sources exclude no other reading.
- **A3. Order.** Model MA5: no source orders the triples of one input event, or the events of
  several input events with one sync time. Readings: (a) not fixed; (b) the order in which
  `TInput` declares its members. No source says.
- **A4. A member that is null or missing.** Reading (a): a triple is output with a null value.
  Reading (b): no triple is output for it. A member whose type is not `TValue`: left out,
  converted, or an error. No source says.
- **A5. Physical form.** R7 fixes lifetimes only, and is itself inferred. Whether the triples
  of an edge event are edge events, and how an end edge's triples are matched to their start
  edges (model C1, MA2), is not stated.
- **A6. Selectors.** `attributeSelector` and `valueSelector` are said to state a field; no
  source covers one that is not a plain field or property access, or one that names the same
  field as the other. No source says how often `initializer` or `keySelector` is evaluated,
  whether members that `initializer` sets and no rule overwrites keep their values, or covers
  a selector that throws. A `keySelector` that is not a pure function is not covered either:
  if it is evaluated once for each triple, the triples of one input event can differ in their
  key (R3). A null payload: model M31.
- **A7. Punctuations.** Model MA4. Starts do not move under R7, so forwarding each input
  punctuation unchanged would keep the order; no source says that this happens.
- **A8. Relation to `Pivot`.** The two names, and the same words key, attribute and value in
  their parameters, suggest that each undoes the other. No source says so, or says for which
  inputs `Pivot` of `Unpivot` gives the input back.
- **A9. What is the attribute string?** (was part of R5.) Reading (a): the name of the field or
  property of `TInput` that holds the datum. Reading (b): some other string that identifies the
  datum. The entry speaks only of "desired unpivoted attributes" and never says how an
  attribute is written; (a) rests on the word `attribute` alone, and the sources exclude no
  other reading.

## Sources consulted

- `XML:Unpivot`, `XML:Pivot`, `XML:Streamable`. The `by-name` folder was searched for the word
  `pivot`; only these three entries contain it.
- QWG, INT, ING, BP, UDA, HA, TRILL14 and CEDR07 were searched for the word `pivot`: no match.
  INT p.2 for the order of streams.
- `_temporal-model.md`, `RULINGS.md`. (`RULINGS.md` added by the advisor's adjudication of
  2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites it. The opening's
  "Builds on" list is left as it is.)
