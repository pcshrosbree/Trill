# SelectMany

Builds on `_temporal-model.md` (`M5` and the like), `Select.md` and `RULINGS.md` (`RG5` and the
like). `(inferred ...)` marks a rule that the cited text implies but does not state.

## Signature

From `XML:SelectMany`, **O1** and **O2**, each "This select many is used for generating many
payloads out of one":

```csharp
public static IStreamable<TKey, TResult> SelectMany<TKey, TPayload, TResult>(
    this IStreamable<TKey, TPayload> source,
    Expression<Func<TPayload, IEnumerable<TResult>>> selector)
public static IStreamable<TKey, TResult> SelectMany<TKey, TPayload, TResult>(
    this IStreamable<TKey, TPayload> source,
    Expression<Func<long, TPayload, IEnumerable<TResult>>> selector)
```

**O3**, "This select many is used for joins derived from the comprehension syntax as well as
non-empty reducers in Group and Apply", and **O4**, "This is here to make the comprehension syntax
happy. Consider using GroupApply instead.":

```csharp
public static IStreamable<TKey, TResult> SelectMany<TKey, TLeft, TRight, TResult>(
    this IStreamable<TKey, TLeft> left, Func<Empty, IStreamable<TKey, TRight>> right,
    Expression<Func<TLeft, TRight, TResult>> resultSelector)
public static IStreamable<TOuterKey, TOutput>
    SelectMany<TOuterKey, TInnerKey, TPayload, TResult, TBind, TOutput>(
    this IMapDefinition<TOuterKey, TPayload, TPayload, TInnerKey, TResult> groupDefinition,
    Func<IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TResult>,
         IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TBind>> apply,
    Expression<Func<GroupSelectorInput<TInnerKey>, TBind, TOutput>> resultSelector)
```

This file defines O1 and O2. It does not define O3, O4 or `SelectManyByKey`.

For an input logical event `e` with key `k`, payload `p` and lifetime `[Vs, Ve)`, the sequence
`s(e)` is `selector(p)` (O1) or `selector(Vs, p)` (O2), with elements `x1, ..., xn`, `n >= 0`.
The rules assume a payload `p` that is not null (A7 (1)), a selector that is a function of its
arguments and does not throw, and a sequence that is not null, has no null element, is finite,
gives the same elements each time it is enumerated and is enumerated without throwing (A6, A7).

## Parameters

- `source`: no description. A well-formed stream in the model's scope (`_temporal-model.md`,
  opening: not partitioned); edge input may be refused (RG5; R10).
- `selector`: no description. By its type it returns a sequence of output payloads. The sources
  state no restriction: QWG p.8's "should, like Where, be stateless" is said of Select.
  [XML:SelectMany; QWG p.8]

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there. Neither entry names SelectMany:
RG39's list of definitions ("There are 21") has no `SelectMany.md`. They reach this file only by
RG39's general words, "every definition whose operator takes a lambda".

## Conventions (decided by the owner)

One is entered for this operator, RG60 below (this sentence and the entry are added by ruling of 2026-12-16;
the sentence stood "None for this operator."). Binding from elsewhere: model C1, C2 and C3 (`RULINGS.md` RG1, RG2), and
the owner's rulings RG5 and RG6. RG23 is DERIVED, and RG39 and RG40 are preconditions: not
conventions.

- **Convention RG60. A1 is answered by reading (a), for O1 and O2; readings (b) and (c) are set
  aside. Added by ruling of 2026-12-16.** A pointer, not a restatement: the wording is in
  `RULINGS.md` RG60 (heading, and Decides, items 1 to 3), and it stays there. A CONVENTION by that
  ruling, entered as RG55 was for `LeftOuterJoin.md` A1. It is not DERIVED. [`RULINGS.md` RG60]

## Rules

- **R1.** Each input logical event gives exactly `n` output events, with payloads `x1, ..., xn`,
  one each, and no others: "one row is converted into zero or more rows by a user-defined
  function". (One event for each element is inferred from the types: elements and output payloads
  are both `TResult`.) [XML:SelectMany; TRILL14 p.10]
- **R2.** An empty sequence gives no output event. (inferred from R1 with `n = 0`; "zero or more
  rows" allows zero.) [TRILL14 p.10]
- **R3.** Equal elements of one sequence give separate output events. (inferred from R1: no source
  compares or merges elements.) [XML:SelectMany; model M11, C2]
- **R4.** Each output event keeps the lifetime `[Vs, Ve)` exactly: reading (a) of A1. (inferred;
  no source states it: A1. The selector returns "payloads" and no time; and a row-to-rows function
  in a query that "is logically executed over every snapshot" gives results alive exactly when
  their row is. The second ground fixes which payloads are alive at each time, not the event
  boundaries (M24(b)), and needs O1 to follow M9; M10 does not list SelectMany. O2: the first
  ground only, which alone does not establish the lifetime.)
  [XML:SelectMany; TRILL14 p.10; INT p.1; model M9]
- **R5.** Each output event keeps the key `k`. (inferred from the return type's `TKey`; from
  per-key processing, "All our operators are designed to accept and produce such grouped
  streams"; and from a selector that returns no key.)
  [XML:SelectMany; TRILL14 p.6; model M12, M13, M14]
- **R6.** O1's selector is given the payload only; O2's the payload and one `long`. Neither is
  given the key or another event. (inferred from the types.) Which time the `long` is rests on
  R7 and, for an invocation at an end edge, on A4; not on its type. [XML:SelectMany]
- **R7.** (O2.) The `long` is `Vs`, the logical event's start on entering, whatever its physical
  form, as in `Select.md` R6: not the physical sync time, which is `Vs` on an interval or a start
  edge and `Ve` on an end edge. For an invocation at an end edge this is reading (a) of A4. Model M27
  and RG5 exclude another value only where its result changes a snapshot or leaves an end edge that
  ends no event (RG6). (inferred; `XML:SelectMany` does not describe it. The SelectMany
  plan node "States whether the expression in the selector has access to the start edge of
  events"; Select's overload of this shape takes an "Expression over StartTime and Payload".
  Whether the selector is invoked at an end edge, and with what: A4.)
  [XML:IncludesStartEdge; XML:Select; INT p.1]
- **R8.** (O1.) For every key and time, the output snapshot is the multiset sum of the elements of
  `selector(p)` over the elements `p` of the input snapshot. (inferred from R1 to R5; R4 is A1
  (a), and (b) keeps (a)'s snapshots, so this holds under A1 (a) and (b), not under (c).)
  [model M7, M9, C2]
- **R9.** (O2.) It is defined on events, not snapshots: it can tell inputs of kind M24(b) apart.
  Under R4 and R7, a selector returning the one element `Vs` gives different snapshots at time 1
  for `[0, 2)` and for its pieces `[0, 1)` and `[1, 2)`; one that ignores the `long` does not.
  [model M24, M26]
- **R10.** (Edge input.) An event given as a start edge and an end edge gives well-formed output
  snapshot-equal to that of the interval `[Vs, Ve)`: "specifying the input as edge events instead
  of interval events has no real impact on the query result". An output end edge that ends no
  event fails this (RG6). Under R4 the logical events are the same `n`, and a start edge with no
  end edge gives `n` events `[Vs, ∞)`. RG5 permits instead a refusal of edge input, with an error
  naming the cause: true of the input, and telling the caller what the operator cannot handle.
  Differing results, or an error that does not name the cause, are ENCODING-PARITY candidates
  where at least one form delivers output, as RG5 scopes that class (scope points 2 and 5); where
  both forms fail, the pair is outside it, and an error that does not name the cause is recorded
  as scope point 5 says. [QWG p.26; model M5, M27; `RULINGS.md` RG5, RG6]
- **R11.** Each finite output event of `e` that leaves as a start edge is ended by exactly one
  end edge, which carries that event's key and start time (under R4, `Vs`) and a payload
  value-equal to its start edge's (C1; with a user-supplied comparer, MA8); `m` such events
  take `m` end edges (C3). An output interval has no end edge, nor has an event that never
  ends: "Start edges are not required to have matching end edges". Forms may be mixed (A2).
  (inferred from M4, M5, C1, C3.)
  [QWG p.25, p.26; model MA8; `RULINGS.md` RG2, RG6]
- **R12.** The output is in non-decreasing sync time order: an output interval or start edge at
  its start, an output end edge at its end; under R4, `Vs` and `Ve`. [INT p.10; model M6]
- **R13.** A selector that always returns exactly one element, `f(p)` (O1) or `f(Vs, p)` (O2),
  gives the logical output of `Select.md` S1 (S2) with `f`. (inferred from R1, R4, R5, R7 and
  `Select.md` R1 to R4; so under A1 (a); for edge input, where neither operator refuses it
  (RG5) and, for O2 and S2, the result at an end edge agrees with the evaluation at `Vs`, as
  under A4 (a) or (d).) [XML:SelectMany; XML:Select]
- **R14.** (Progress.) R1 to R13 give the complete logical output (M22). Lifetimes are kept under
  R4, so once input time has reached `T`, the output for times before `T` is promised (M22(a));
  the sources describe no timing for SelectMany, so by M32 only that promise applies. It is of
  completeness only: delivery follows the flush policy (M22(b), M30), a produced event may reach
  beyond `T` (M22(c)), and `EndOfStream` takes input time to ∞ (M21). (inferred.)
  [model M17 to M22, M30, M32]

## Event form

No source describes the physical events SelectMany emits. The sources give the row expansion
(TRILL14 p.10), "No variants (supports arbitrary HLL expressions)" (TRILL14 p.8 Table 2),
"generating many payloads out of one" (`XML:SelectMany`) and a selector "used to generate output
events" (`XML:Selector`). The rules fix the logical events (R1 to R5; lifetimes under R4), the
pairing of edges (R11) and the sync time order (R12). Physical form: A2. Order at equal sync
time: A3. SelectMany never merges or coalesces logical events (R1, R3; R4); physical repackaging
is open (A2).

## Edge cases

- **Empty input.** No output data events (R1).
- **An empty sequence.** That event gives nothing (R2). Time at the output: A5.
- **Simultaneous timestamps.** Each event is expanded on its own (R1). Order: A3.
- **Intervals touching at a boundary.** Each gives its own logical events (R1); none is
  coalesced. Under R4 each output event has its input's lifetime; A1 (b) can instead place the
  boundary between outputs of equal key and payload elsewhere. O2 hands each its own start (R7).
- **A single event.** `n` events with its key (R1, R5) and its lifetime (R4, A1).
- **Punctuation only.** No output data events (R1). Punctuations: A5.
- **Events that never end.** `n` events (R1); under R4 each is `[Vs, ∞)` (A1; R10). An output
  event that never ends has no end edge (R11).

## Ambiguities

- **A1. The output lifetime.** (Answered by convention RG60: reading (a), for O1 and O2;
  readings (b) and (c) are set aside. This parenthesis is added by ruling of 2026-12-16; the wording is in
  `RULINGS.md` RG60, a CONVENTION, not DERIVED. The text below is as it stood.) No source states it. Reading (a): R4. Reading (b): the snapshots
  of (a) with other event boundaries, within R1; R4's snapshot ground does not exclude it. R1 and
  R3 do not depend on the reading: the count is the selector's, "one row is converted into zero or
  more rows by a user-defined function" (TRILL14 p.10). So (b) has no output event given as
  several that meet and none coalesced with another, the two directions of M24(b). It leaves
  other boundaries only among output events of equal key and payload from different input
  events: for `[0, 2)` and `[2, 4)` that each return `[x]`, the outputs `[0, 1)` and `[1, 4)`.
  Reading (c), residual: another lifetime. For (a), by analogy: projection gives "(e.Vs, e.Ve,
  f(e.Payload))" (CEDR07 p.10 Def. 7). `XML:SelectMany` speaks of payloads, TRILL14 p.10 of rows;
  TRILL14 p.8 Table 2 lists SelectMany with "No variants (supports arbitrary HLL expressions)"
  and no more. Every statement made "under R4" depends on (a) (A1 is answered by reading (a):
  convention RG60, a pointer added by ruling of 2026-12-16).
- **A2. Physical form.** Reading (a): the input's form (an interval gives `n` intervals, a start
  edge `n` start edges, an end edge `n` end edges). Reading (b): another form, or a mix of forms,
  with the same logical events (M24(a)); output may be "a combination of interval and edge
  events" (QWG p.26). Under either, an event that never ends has no end edge (R11). No source
  says.
- **A3. Order at equal sync time.** Reading (a): the sequence's order, input events in arrival
  order. Reading (b): any order. Reading (c): the sequence's order within an expansion, with the
  expansions of equal-time input events reordered or interleaved. A punctuation's place at equal
  sync time is open too (RG23). No source says (MA5); no snapshot depends on it.
- **A4. O2 at an end edge.** Reading (a): `Vs` (R7). Reading (b): its sync time `Ve`. Reading (c):
  edge input is refused (RG5; R10); an event given with no end, as an interval with no end or as a start
  edge that no end edge follows, is not edge input for RG5, and (c) does not reach it (`RULINGS.md` RG61, a pointer added by ruling of 2026-12-16). Reading (d): no invocation at the end edge; results
  established at the start edge end the output events (A6). For (a): `XML:IncludesStartEdge`;
  `XML:CreateEnd`, "Original start timestamp of the event". For (b): no source. M27 and RG5 bind
  the result, not the evaluation: a value other than `Vs` is excluded only where its result
  changes a snapshot or leaves an end edge that ends no event (RG6; R10, R11); a sequence
  differing only in order does neither. Residual: the `long` is another value.
- **A5. Punctuations.** Model MA4, under RG23's bound: no output punctuation at `T` while
  SelectMany can still produce a data event below `T`, one already caused and undelivered
  included. Before any input item has been delivered, the bound is taken over every continuation
  of the empty input (inferred from MA4: "under any continuation of its inputs consistent with the
  progress they have delivered"). (The sentence before added by the advisor's adjudication of
  2026-12-19 14:46 under the owner's word of 2026-12-18 18:38; "(MA4)" replaced by the inference
  note by the advisor's adjudication of 2026-12-19 15:14, before any read of it.) Reading (a): each
  input punctuation is forwarded and none is added. Reading (b):
  SelectMany also emits its own where empty sequences drop data. Reading (c), residual: anything
  else under the bound, such as another count, input punctuations suppressed, replaced or
  consolidated, none emitted, other triggers or other timestamps. Punctuations "may be egressed
  where data events are filtered out by operators" (INT p.2); no source names SelectMany's.
- **A6. Evaluation and enumeration counts.** No source gives a count: `XML:Selector` says only
  "The expression that is used to generate output events in this operator". Two questions.
  (1) How often the selector is invoked: once for each physical row; once for each logical event,
  its results kept for the end edge (A4 (d)); any number; the list may be incomplete. (2) How
  often one returned sequence is enumerated. Outside the rules' domain, two separate cases could
  break R11, and no source covers them: a selector that returns another sequence on another call,
  as by reading other state; and a sequence that differs on a second enumeration. RG39 settles
  only a lambda that changes its payload; it leaves open "how often a lambda is evaluated" and
  "one that reads other state, or one that answers differently on a second evaluation".
  [XML:SelectMany; XML:Selector; `RULINGS.md` RG39]
- **A7. Null, failure, no end.** No source says what follows in these cases; each is its own
  question, with a residual of another outcome. (1) A null input payload arising inside a query
  (M31's exception "if any payload is null" is of ingress; inside a query M31 gives a rule only
  for a null value that reaches an aggregate): whether it reaches the selector at all is open
  (RG40), so the rules, R1 and R6 among them, do not cover that event. (2) A null
  sequence: an error; counted as empty; not defined. (3) A null element: a null output payload;
  an error; not defined. (4) The selector throws, or enumeration throws part-way: an error; not
  defined; whether elements already read become output is open. (What the query delivers before the
  error: `RULINGS.md` RG59, Decides 5, a pointer added at the pin after pin as.) (5) A sequence that
  never ends: not defined; whether a prefix becomes output is open. RG40 decides, and removes from
  these choices: a failure from reading through a null payload gives an UNSPECIFIED result; a
  failure that the query's text asks for is the expected result where no null read is established;
  where
  one is established, the result is UNSPECIFIED even if the requested failure is reached. Its
  entry says the ruling "does not say when a lambda is evaluated", so it does not place a failure
  during enumeration.

## Source differences

- **D1.** `XML:IncludesKey` has the summary of `XML:IncludesStartEdge` word for word, here as on
  Select's plan node (`Select.md`, Source differences C1); `SelectManyByKey` is the form whose
  selector takes a `TKey`. So it is no further ground for R7, which also cites `XML:Select`.
- **D2.** Shared differences that bear here: model MC1 and MC3 (R14), MC2 (R12), MC4 (R3 and R8,
  which take C2).

## Sources consulted

- `XML:SelectMany`, `XML:SelectManyByKey`, `XML:SelectManyPlanNode`, `XML:Selector`,
  `XML:IncludesStartEdge`, `XML:IncludesKey`, `XML:Kind`, `XML:Select`, `XML:SelectPlanNode`,
  `XML:StartTime`, `XML:CreateEnd`.
- TRILL14 p.5-8, p.10. QWG p.8-9, p.20, p.25-28. INT p.1-2, p.9-11, p.15-16. CEDR07 p.10.
  All eight texts searched for "SelectMany": TRILL14 only.
- `_temporal-model.md`, `Select.md`, `Where.md`, `AlterEventDuration.md` (outline only),
  `[withheld: record/RULINGS-extract.md]`.
- A sentence of this file that says no source states something rests on the searches recorded
  here, and no page is quoted for it.
- `LeftOuterJoin.md`, `RULINGS.md`. (`LeftOuterJoin.md` and `RULINGS.md` added by the advisor's
  adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites them.
  The opening's "Builds on" list is left as it is.)
