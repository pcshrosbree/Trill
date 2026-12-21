# Where

Builds on `_temporal-model.md`; `M7` and the like refer to its statements. `(inferred from ...)`
marks a rule that the cited text implies but does not state.

## Signature

From `XML:Where`:

```csharp
public static IStreamable<TKey, TPayload> Where<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    Expression<Func<TPayload, bool>> predicate)
```

"Performs a filter over a streamable, excluding rows for which the predicate evaluates to false."

```csharp
public FilteredWindow<TKey, TSource> Where(Expression<Func<TSource, bool>> predicate)
```

"Filter input rows with the specified filter." This second overload is a method of
`Window<TKey, TSource>`, the object an aggregate is built from inside `Aggregate(...)`.

Rules R1 to R7 and R10 are for the first overload (the stream operator); R8 is withdrawn. R9 is
for the second.

## Parameters

- `source`: the input stream. Any well-formed stream.
- `predicate`: an expression that, "given a payload, evaluates to true or false". It receives the
  payload and not the event, so it "may not use any temporal event information". It should be
  stateless. The sources state no other restriction. [QWG p.8; XML:Where]

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Conventions (decided by the owner)

Entered in `RULINGS.md` and entered here as pointers to where their wording lives. (This section: added by
ruling of 2026-12-17.)

- **Convention RG67. Under reading (a) of A4 (and of `Sum.md` A7), one Count or one Sum over a
  filtered window admits, for data events, exactly the outputs that the same aggregate admits when
  applied after `Where(p)`, under the same readings of its own file. Added by ruling of 2026-12-17.**
  A pointer, not a restatement: the wording is in `RULINGS.md` RG67 (heading, and Decides, item 1),
  and it stays there; A4 points to it. A CONVENTION by the owner's ruling of 2026-12-16 16:42, not
  DERIVED. [`RULINGS.md` RG67]

## Rules

- **R1.** Each input data event whose payload makes `predicate` true is passed along. Each input
  data event whose payload makes it false is dropped. [QWG p.8; XML:Where; CEDR07 p.10 Def. 8]
- **R2.** A passed event keeps its lifetime `[Vs, Ve)` exactly. [CEDR07 p.10 Def. 8; QWG p.8;
  TRILL14 p.5]
- **R3.** A passed event keeps its payload and its grouping key exactly. [CEDR07 p.10 Def. 8;
  XML:Where; INT p.11]
- **R4.** For every key `k` and every time `t`, the output snapshot for `k` at `t` is the
  sub-multiset of the input snapshot for `k` at `t` made of the payloads for which `predicate` is
  true. (inferred from R1 to R3 and the definition of a snapshot.) [INT p.1; CEDR07 p.10 Def. 8;
  model M7, M9]
- **R5.** Whether an event passes depends on its payload alone: not on its key, its timestamps,
  its physical form, or any other event. [QWG p.8; XML:Where]
- **R6.** Where creates no data event. Each of several events with equal payloads is decided
  separately, so duplicates that pass stay duplicates. (inferred from the per-event wording of
  QWG p.8: "the event is passed along, otherwise it is dropped".) [QWG p.8; model M11]
- **R7.** Passed events leave in the order in which they arrived, so the output is in
  non-decreasing sync time order. (inferred from the description of the operator, which marks a
  failing row absent in place and forwards the batch.) [INT p.2, p.11; TRILL14 p.5]
- **R8.** (withdrawn: it said that the passage of time on the input reaches the output even when
  every data event is dropped. INT p.2 and p.15, its sources, do not settle that; it is now A1.)
- **R9.** (Window overload.) The aggregate built from the filtered window is computed over those
  input rows for which `predicate` is true. (inferred from "Filter input rows with the specified
  filter". `XML:ApplyFilter` describes a filter on the input of an aggregate in the same way: "Any
  values for which the filter predicate returns false will be dropped". No source says that the
  Window overload uses it.) [XML:Where; XML:ApplyFilter]
- **R10.** A `where` clause in LINQ comprehension syntax (`from e in s where ... select ...`) is
  this operator: the syntax "adds no expressiveness to the query language". [QWG p.9]

## Event form

- Where emits each passing physical event in the form in which it arrived: an interval event stays
  an interval event with the same `Vs` and `Ve`, a start edge stays a start edge, and an end edge
  stays an end edge. (inferred from TRILL14 p.5 and INT p.11: the operator only sets the absence
  bit of failing rows, and the timestamp columns are handed on untouched "since Where and Select
  are not temporal".) [TRILL14 p.5; INT p.11]
- An input end edge has its start edge's key and start time. With no user-supplied payload
  comparer, their payloads are value-equal (M4; model C1). A predicate that gives the same answer
  for value-equal payloads therefore passes both edges or drops both, leaving no unmatched end
  edge. With a user-supplied comparer, which payload equality identifies the matching start edge
  is open (MA8). Where the predicate gives the same answer on the two matching payloads, the same
  conclusion follows. Where it gives different answers, the treatment of the pair is open.
  (inferred from QWG p.25 and R5.) (Corrected by the advisor's adjudication of 2026-12-19 under
  the owner's word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`,
  item 4; it read: "An end edge carries the payload of its start edge. With a predicate that gives
  the same answer for the same payload, a start edge and its end edge therefore pass together or
  are dropped together, and no end edge is left without its start edge.") [QWG p.25]
- Where never merges, splits or coalesces events. The number of output data events is the number
  of input data events whose payload passes. [QWG p.8; CEDR07 p.10 Def. 8]

## Edge cases

- **Empty input.** The output has no data events (R1, R6).
- **Simultaneous timestamps.** Events with the same sync time are decided one by one (R5). The
  ones that pass keep their arrival order (R7). The sources do not order events of equal sync time
  in the input itself (model MA5).
- **Intervals touching at a boundary.** Two events whose lifetimes meet are separate events; each
  passes or is dropped on its own payload, and neither lifetime changes (R2). If both pass, they
  still meet in the output and are not coalesced.
- **A single event.** One output event identical to it, or none (R1 to R3).
- **Punctuation only, or every event fails.** No data output (R1, R6). Whether time still advances
  at the output, and which punctuation events are emitted, is A1.
- **Empty windows.** Where has no windows. Applied after a window operator, it filters the
  window-assigned events one by one; a window all of whose events fail contributes nothing to any
  output snapshot (R4).

## Ambiguities

- **A1. Does time reach the output when data is dropped, and which punctuations does Where emit?**
  (R8, now withdrawn, said that time always reaches the output.) Reading (a): every input
  punctuation is forwarded and none is added. Time carried only by data events that Where drops
  then does not reach the output until a later event passes or an input punctuation arrives.
  Reading (b): Where also emits punctuations of its own in place of data events it dropped, so
  that the output's time keeps up with the input's. For (a): INT p.15 says a Where that "filters
  out most (or all) events" leads "to lulls in its output stream", and INT p.11 and TRILL14 p.5
  describe an operator that marks failing rows absent and forwards the batch, and mention no
  punctuation of its own. For (b): INT p.2 says punctuations "may be egressed where data events
  are filtered out by operators", and QWG p.23 says Trill must "propagate that progress into the
  output". Common to both readings: an input punctuation passes through (inferred from INT p.16:
  with a punctuation every 1000 input events, "the result of a filter with selectivity 0.2 would
  have a punctuation every 200 events"). No source gives the timestamps. (See also model MA4.)
- **A2. A predicate that is not a pure function of the payload.** QWG p.8 says the expression
  "should" be stateless, and says nothing of what happens if it is not. The operator as described
  applies the predicate once to each valid physical row: it "iterates over each row in the
  DataBatch" (INT p.11), "For each entry in the data-batch" (TRILL14 p.5). That is once for an
  interval event, and once each for a start edge and its end edge. No source makes that count a
  promise of the API. With a predicate whose answer can differ between evaluations, an end edge
  could pass without its start edge, or the reverse; no source covers this.
- **A3. A predicate that throws, and null payloads.** `XML:ToStreamable` says that ingress from a
  sequence of stream events throws "if any payload is null" (model M31), so a null payload cannot
  enter that way. No source says what Where does with a null payload that reaches it otherwise,
  or with a predicate that throws.
- **A4. The Window overload and emptiness.** Three cases are separate: a snapshot that is empty
  before filtering (no output: `Count.md` R2); a snapshot that holds rows of which none passes;
  and what a given aggregate reports over no rows. `XML:FilteredWindow` says "additional semantics
  are applied when a filter is present" and does not say what they are. For the second case,
  reading (a): an aggregate over `w.Where(p)` gives the same output as the same aggregate applied
  after the stream operator `Where(p)`, so there is no output. For one Count or one Sum, RG67 applies
  this equivalence to data events at every snapshot, under the same readings of the aggregate's own
  file (a pointer added by ruling of 2026-12-17). Reading (b): the snapshot counts as
  non-empty because it holds a row, and the aggregate reports its value over zero passing rows.
  Two entries fit (b) for some aggregates. `XML:MakeOutputNullableAndOutputNullWhenEmpty`
  describes a wrapper that returns null "when the snapshot is empty. An empty snapshot is possible
  when some of the input values are dropped (either through dropping nulls or with a filter)". In
  `XML:Average` each `FilteredWindow` overload returns the nullable form of the type that the
  `Window` overload with the same selector type returns (`double?` for `double`, and likewise
  `float?`, `decimal?` and `Complex?`; `Average.md`, Signature). (Corrected by the advisor's
  adjudication of 2026-12-19 05:35 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0535-nextpin2-plan-and-merged-failure-withdrawn.md]`, item 7; it read:
  "In `XML:Average` the `FilteredWindow` overloads return a nullable type (`double?`) where the
  `Window` ones return `double`.") No source says which aggregates use the wrapper, and
  `XML:Count` lists no separate `Count` for `FilteredWindow`. The sources do not settle the second
  case for `Count`.

## Source differences

- **C1. Sense of the bit vector.** INT p.6 and TRILL14 p.4-5 say a bit of 0 means the row is
  present and 1 that it is absent. The pseudocode on INT p.11 reads
  `if (BitVector[i]) { BitVector[i] = predicate(input.Payload[i]); }`, the opposite sense. No rule
  here depends on it.

## Sources consulted

- QWG p.8-9 (section 3), p.23 (passage of time), p.25 (edge events).
- INT p.1-2 (model, punctuations), p.6 (bitvector), p.11 (section 6.1), p.15-16 (sections 7.1
  to 7.4).
- TRILL14 p.3-5 (running example and section 4.1.1).
- CEDR07 p.10 (Definition 8, selection; Definition 11).
- `XML:Where`, `XML:FilteredWindow`, `XML:Window`, `XML:ApplyFilter`, `XML:Average`,
  `XML:MakeOutputNullableAndOutputNullWhenEmpty`, `XML:ToStreamable`, `XML:Count`.
- `_temporal-model.md`, `Average.md`, `Count.md`, `RULINGS.md`, `Sum.md`. (`Average.md`, `Count.md`,
  `RULINGS.md` and `Sum.md` added by the advisor's adjudication of 2026-12-20 01:59 under the
  owner's word of 2026-12-18 18:38: this file cites them. The opening's "Builds on" list is left as
  it is.)
