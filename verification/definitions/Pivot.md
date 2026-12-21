# Pivot

Builds on `_temporal-model.md` (`M7` and the like) and on `GroupApply.md`. `(inferred from ...)`
marks a rule that the cited text implies but does not state.

**The sources do not describe this operator.** In `XML:Pivot` the summary, every parameter
description and the returns line are empty, and no prose source (QWG, INT, ING, BP, UDA, HA,
TRILL14, CEDR07) contains the word `pivot`. All that the sources give is the declaration, and
the entry of the operator declared beside it, `XML:Unpivot`. R1 and R3 to R6 state what the
declaration implies; R3 and R4 are inferences from its types. No rule here fixes an output
event: which events are output, with what payload and what lifetime, is A1 to A7, A10 and A11.
(R2 was withdrawn and R5 narrowed.)

## Signature

From `XML:Pivot`, one overload:

```csharp
public static IStreamable<TKey, TOutput> Pivot<TKey, TInput, TOutput, TGroupKey, TValue, TAggValue, TState>(
    this IStreamable<TKey, TInput> inputStreamable,
    Expression<Func<TOutput>> initializer,
    Expression<Func<TInput, TGroupKey>> keySelector,
    Expression<Func<TInput, string>> attributeSelector,
    Expression<Func<TInput, TValue>> valueSelector,
    Func<Window<CompoundGroupKey<TKey, TGroupKey>, TValue>, IAggregate<TValue, TState, TAggValue>> aggregate) where TOutput : new()
```

## Parameters

None has a description in `XML:Pivot`. What follows is each parameter's type, and what its name
suggests.

- `inputStreamable`: the input stream, with grouping key `TKey` and payload `TInput`.
- `initializer`: takes no argument and returns a `TOutput`. `TOutput` must have a parameterless
  constructor (`new()`).
- `keySelector`: from an input payload to a `TGroupKey`.
- `attributeSelector`: from an input payload to a `string`.
- `valueSelector`: from an input payload to a `TValue`.
- `aggregate`: from a window over `TValue`, keyed by `CompoundGroupKey<TKey, TGroupKey>`, to an
  aggregate that takes `TValue` and gives `TAggValue`.

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

- **R1.** The output stream has the grouping key type of the input and the payload type
  `TOutput`. [XML:Pivot]
- **R2.** (withdrawn in the fold: it said that every output payload is, or is built from, a
  value that `initializer` returns or that the parameterless constructor makes. The description
  of `initializer` in `XML:Pivot` is empty, and the sentence it leaned on is about `Unpivot`.
  The claim is now A10. What the declaration states of `initializer` and of `TOutput` is in
  Parameters.)
- **R3.** `keySelector` gives each input event a group key, and no aggregated value combines
  events that differ in the stream's grouping key or in the group key. (inferred from the type
  of `aggregate`: its window is keyed by `CompoundGroupKey<TKey, TGroupKey>`, a type that
  "Represents key value for a nested group apply branch", and only `keySelector` yields a
  `TGroupKey`. The grouping is then that of `GroupApply.md` R1 and R4.) Whether events of one
  group that have different attributes are aggregated together is A5.
  [XML:Pivot; XML:CompoundGroupKey]
- **R4.** What is aggregated is `valueSelector(p)`, and an aggregated value has type
  `TAggValue`. `aggregate` picks the aggregate from a window, the "Class representing a window
  within an aggregation operation", as the argument of `source.Aggregate(w => ...)` does, and
  the aggregate's own rules for its value and for nulls are those of its definition
  (`Count.md`, `Sum.md`, `Average.md`). (inferred from the types: the aggregate takes `TValue`,
  and only `valueSelector` yields one. That it is computed over snapshots, as `Aggregate`
  "Applies an aggregate to snapshot windows on the input stream", is not said of Pivot: A6.)
  [XML:Pivot; XML:Window; XML:Aggregate]
- **R5.** `attributeSelector` gives each input event a `string`. (narrowed in the fold: the
  draft also said that the string names the place in the output under which the event's value
  counts. No source says what the string is for; that is now A11.) [XML:Pivot]
- **R6.** The output is in non-decreasing sync time order. [INT p.2; model M6]

## Event form

No source says which events Pivot emits. If the aggregate of R4 is computed as the aggregate
operator of `Count.md` computes it, the output would have that operator's form, with a start
edge when time moves past a change and an end edge at the group's next change; no source says
that it is (A7).

## Edge cases

- **Empty input.** If the output is formed from groups and their aggregated values, as R3 and
  R4 infer and as each reading listed in A1 and A6 supposes, there are no output data events:
  there is no group and no value, and each aggregate defined in these files gives nothing for
  an empty input. This is conditional on that interpretation; it is not an established output
  rule, since `XML:Pivot` has an empty summary and an empty returns line.
- **Simultaneous timestamps; intervals touching at a boundary; events that never end.** The
  rules do not say: A6.
- **A single event.** One group (R3), one attribute string (R5) and one value (R4). The output
  event, its payload and its lifetime: A1 to A4, A6, A10, A11.
- **A column with no value.** A4. **Several values for one column.** A5.
- **Punctuation only.** No output data events, on the same condition as for an empty input and
  no more established than that. Punctuations emitted: model MA4.
- **Extreme parameter values.** There is no numeric parameter. Selectors and nulls: A8.

## Ambiguities

- **A1. What is one output event?** Reading (a): for each group and each time at which the
  group has a live event, one output element; its payload is a `TOutput` in which, for each
  attribute among the group's live events, the place that attribute names holds the aggregate
  of those events' values. That is the rotation of `XML:Unpivot` run backwards. Reading (b):
  one output element for each group and attribute. The name `Pivot` and the single output type
  `TOutput` fit (a); no source states either, and the sources exclude no other.
- **A2. How does an attribute string select a place in `TOutput`?** This arises under reading
  (a) of A11, where the string names a place. Not stated: whether it
  names a field or a property, whether the match is exact in case, what happens to an attribute
  that names no member (ignored, or an error), and what happens when the member's type is not
  `TAggValue`.
- **A3. Where is the group key in the output payload?** No parameter places it: there is no
  result selector, unlike `GroupApply`, and `initializer` takes no argument. Reading (a): in
  members of `TOutput` that have the names of the key's members. Reading (b): nowhere. Reading
  (c): in one member of `TOutput` whose type is `TGroupKey` (as reading (b) of `Unpivot.md`
  A2; added in the fold). No source says.
  **Decided by convention C1 (the owner, 2026-11-23): reading (a).** A result type with no member of
  a key member's name stays open (C1).
- **A4. A column with no value.** A member of `TOutput` whose attribute no live event of the
  group has. Reading (a): it keeps what `initializer` gave it. Reading (b): it holds the
  default of its type, or null. Also open: whether an output exists for a group none of whose
  live events has an attribute that names a member. No source says.
- **A5. Several values for one group and attribute alive at one time.** Reading (a): they are
  combined by `aggregate`, each attribute by itself; this is what the presence of the parameter
  suggests. Reading (b): `aggregate` runs over all the group's values whatever their attribute.
  Under (a), what an aggregate that gives no output for an empty snapshot (`Count.md` R2) means
  for a column with no value is A4. No source says.
- **A6. Time.** Reading (a): snapshot semantics. The output for a group at `t` depends only on
  the group's events alive at `t` (R3, R4 over model M7); events that start at one time enter
  together; of two events that touch at a boundary only the one starting counts there; and a
  change in one column ends the group's output event and begins another. Reading (b): some
  other rule of lifetimes, such as one output for each input event. The aggregates that the
  window offers describe themselves as "using snapshot semantics" (`XML:Average`), which fits (a);
  no source says it of Pivot.
- **A7. Physical form and timing.** Intervals or edges, when an output is produced, and whether
  an unchanged row gives a new event (`Count.md` A1, A2) are not stated.
- **A8. Selectors, nulls and key equality.** No source covers a null attribute string, a null
  value (the aggregate's own rule would apply under R4), a selector that throws or is not a
  pure function, or says when two group keys are equal (`GroupApply.md` A1). A null payload:
  model M31.
- **A9. Relation to `Unpivot`.** The names, and the words key, attribute and value in both
  declarations, suggest that each undoes the other. No source says so.
- **A10. Is every output payload made by `initializer`?** (was R2.) Reading (a): every output
  payload is, or is built from, a value that `initializer` returns. For: no other parameter
  yields a `TOutput`, and `XML:Unpivot` says of its parameter of the same name and type shape
  "A constructor describing how to create output values." Reading (b): some or all output
  payloads come from the parameterless constructor that `where TOutput : new()` requires, and
  `initializer` is used for the others or not at all. The description of `initializer` in
  `XML:Pivot` is empty, and the sentence in `XML:Unpivot` is about another operator; the
  sources exclude no other reading.
- **A11. What is the attribute string for?** (was part of R5.) Reading (a): it names a place in
  the output payload, a member of `TOutput`, under which the event's value counts; this goes
  with reading (a) of A1, and A2 then asks how the string is matched. Reading (b): it is itself
  output data, carried by an output row for a group and an attribute; this goes with reading
  (b) of A1. For (a) there is only the parameter's name and the "key-attribute-value triples"
  of `XML:Unpivot`. No source says either, and the sources exclude no other.

## Conventions (decided by the owner)

Each entry is a rule that no allowed source settles. Decided by the owner; the readings it set aside
are kept in the ambiguity it resolves, so that a later source can reopen them. It is
**TWO-FAMILY**: the panel that raised it had two model families. An expectation fixed under a
convention is a consistency check (PROCESS.md Step 5c). If upstream and fork master both differ
from a convention, in every mode and consistently across this operator's scenarios, that is a
CONVENTION-MISMATCH for the owner, and no verdict rests on the convention until he rules again.

- **C1. The group key in the output payload (A3): reading (a).** Decided by the owner, 2026-11-23
  10:12 PST. Each member of the group key is copied into the member of `TOutput` that has the
  same name. No source places the key (A3). Open, and to be measured: what happens when
  `TOutput` has no member of a key member's name. Not decided either: a key type with no members
  of its own (a key that is itself a number or a string); and a member of `TOutput` that both
  C1 and another rule would fill, namely a member named for a key member that is also named by
  an attribute (A1 (a) puts the aggregate there, C1 the key) or that A4 would leave at its
  initial value. Set aside (A3): (b) and (c).

## Sources consulted

- `XML:Pivot`, `XML:Unpivot`, `XML:Streamable`, `XML:CompoundGroupKey`, `XML:Window`,
  `XML:Aggregate`, `XML:GroupApply`, `XML:Average`. The `by-name` folder was searched for the word
  `pivot`; only the first three entries contain it.
- QWG, INT, ING, BP, UDA, HA, TRILL14 and CEDR07 were searched for the word `pivot`: no match.
  INT p.2 for the order of streams.
- `_temporal-model.md`, `GroupApply.md`, `Count.md`, `Sum.md`, `Average.md`, `RULINGS.md`,
  `Unpivot.md`. (`Average.md`, `RULINGS.md` and `Unpivot.md` added by the advisor's adjudication of
  2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites them. The opening's
  "Builds on" list is left as it is.)
