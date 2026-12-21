# TopK

Builds on `_temporal-model.md` (`M7` and the like), `Count.md` and `Aggregate.md`.
`(inferred from ...)` marks a rule that the cited text implies but does not state.

**What the sources give.** The six declarations with one-sentence summaries, the three members of
`RankedEvent<T>`, and passing mentions in UDA p.1, p.4, p.5 and TRILL14 p.6. No source says which
end of the order is the top, how ranks are numbered, or what happens to equal ranking values.
Those are A1 to A4; further open points are A5 to A9. The owner has since decided A1, A3 and A4, and
part of A5 provisionally, by convention C4 (under "Conventions (decided by the owner)" below;
replaced on 2026-11-23 at 11:31); no source decides them. ("; further open points are A5 to A9"
in place of "; the rules fix the rest" by the advisor's adjudication of 2026-12-19 21:14 under
the owner's word of 2026-12-18 18:38; it read: "Those are A1 to A4; the rules fix the rest.")

## Signature

From `XML:TopK`. Four stream operators:

```csharp
public static IStreamable<TKey, List<RankedEvent<TPayload>>> TopK<TKey, TPayload>( this IStreamable<TKey, TPayload> source, int k)
public static IStreamable<TKey, List<RankedEvent<TPayload>>> TopK<TKey, TPayload, T>( this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, T>> selector, int k)
public static IStreamable<TKey, List<RankedEvent<TPayload>>> TopK<TKey, TPayload>( this IStreamable<TKey, TPayload> source, Expression<Comparison<TPayload>> comparer, int k)
public static IStreamable<TKey, List<RankedEvent<TPayload>>> TopK<TKey, TPayload, T>( this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, T>> selector, Expression<Comparison<T>> comparer, int k)
```

called **T1** to **T4** in that order, and two aggregates, **T5** and **T6**, methods of
`Window<TKey, TSource>` (inferred as in `Sum.md`: UDA p.4), used inside `Aggregate`:

```csharp
public IAggregate<TSource, SortedMultiSet<TSource>, List<RankedEvent<TSource>>> TopK<TOrderValue>(Expression<Func<TSource, TOrderValue>> orderer, int k)
public IAggregate<TSource, SortedMultiSet<TSource>, List<RankedEvent<TSource>>> TopK<TOrderValue>(Expression<Func<TSource, TOrderValue>> orderer, IComparerExpression<TOrderValue> comparer, int k)
```

Summary of T1, T2, T3 and T5: "Computes a time-sensitive top-k aggregate using snapshot semantics
based on a key selector." Of T4 and T6: the same, ending "based on a key selector with the
provided ordering comparer." No parameter is documented.

`FilteredWindow<TKey, TSource> : Window<TKey, TSource>` inherits T5 and T6, so
`w.Where(p).TopK(...)` is available; `XML:TopK` declares no TopK of its own on `FilteredWindow`
(A9). T5 and T6 can also be given to `GroupAggregate` and `Pivot`, whose `aggregate` parameters
are functions from a window to an aggregate; that use is not defined in this file.
[XML:FilteredWindow; XML:GroupAggregate; XML:Pivot]

`RankedEvent<T>` is a struct, "An event, coupled with a relative ranking within a group". Its
members: `public int Rank`, "The rank of the event within the current grouping";
`public T Payload`, "The actual event associated with the ranking"; and
`public override string ToString()`, "Provides a string representation of the ranked event." (The
third member added by the advisor's adjudication of 2026-12-19 11:54 under the owner's word of
2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-1154-qd-bound-before-any-item.md]`, point 5; it read:
"Its members: `public int Rank`, "The rank of the event within the current grouping", and
`public T Payload`, "The actual event associated with the ranking".") (The quotation's full stop
restored, as the source has it, by the advisor's adjudication of 2026-12-19 12:20 under the
owner's word of 2026-12-18 18:38,
`[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, `TopK.md`, item 5; it
read: "Provides a string representation of the ranked event", with the full stop outside the
quotation.) (The pointer "part A, row 5" in the note before named by its heading by the advisor's
adjudication of 2026-12-19 12:49 under the owner's word of 2026-12-18 18:38, point 3.5.)
[XML:RankedEvent; XML:Rank; XML:Payload; XML:ToString]

## Parameters

- `k`: an `int`, the parameter "that specifies the value ‘k’" (UDA p.4). No source restricts its
  values (A5).
- `selector` (T2, T4), `orderer` (T5, T6): maps a payload to its ranking value. The summaries
  call it a "key selector"; the grouping key is a different thing (model M13).
- `comparer`: orders payloads (T3) or ranking values (T4, T6). In T3 and T4 it is a
  `Comparison<...>` expression, read as in `PercentileContinuous.md` Parameters. In T6 it is an
  `IComparerExpression<TOrderValue>`, "A wrapper interface for an expression to compare two
  values of the given type." Its member `Expression<Comparison<T>> GetCompareExpr()` "Provides an
  expression to compare two values of the given type.": what T6 wraps is the form T4 takes
  directly. [XML:IComparerExpression; XML:GetCompareExpr]
- No window parameter: the window is whatever lifetimes the input events have.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

`S_k(t)` is the input snapshot of key `k` at time `t` (model M7). The ranking value `r(p)` of a
payload `p` is `p` itself in T1 and T3, and `selector(p)` or `orderer(p)` in the others
(inferred from the signatures).

- **R1.** For every key `k` and time `t` at which `S_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element, and its payload is one list, a
  `List<RankedEvent<TPayload>>`: not one element for each ranked payload. TRILL14 counts top-k
  among the "complex multi-valued aggregates", and an aggregate outputs a value "per time
  snapshot". This is stated for `k >= 1`, for a snapshot that holds at least `k` candidates, and
  for the unfiltered window. It is not stated for a snapshot with fewer than `k` candidates or
  for `k` of zero or below: whether there is then an output at all is A5. (A snapshot whose
  events are all ignored as null is R14.) `w.Where(p).TopK(...)` is A9. Which elements are
  candidates when a payload or a ranking value is null can depend on A6 (R6: in T1 and T3 it does
  not). (that `k >= 1` with at least `k` candidates is enough is inferred, as in R6: no source
  gives the permitted values of `k`.) (Corrected by the advisor's adjudication of 2026-12-19
  15:40 under the owner's word of 2026-12-18 18:38; it read: "Which elements are candidates when
  a payload or a ranking value is null depends on A6.") [XML:TopK; TRILL14 p.6; UDA p.1; model
  M9, M14; `Aggregate.md` R1, R5]
- **R2.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty: no empty list is
  output. (inferred, as `Count.md` R2.) [TRILL14 p.7; INT p.13; `Aggregate.md` R4]
- **R3.** Each entry of the list pairs one payload with an `int` rank. `Payload` is the whole
  input payload, "The actual event associated with the ranking", also where a selector is given:
  the entry type is `RankedEvent<TPayload>`, not `RankedEvent<T>`. `Rank` is that payload's rank
  among the candidates of `S_k(t)` (R8): "within the current grouping". (that the grouping is the
  candidates (R8) of key `k`'s snapshot at `t` is inferred from "using snapshot semantics" and
  R8.) Numbering: A3. ("the candidates of `S_k(t)` (R8)" in place of "the elements of `S_k(t)`":
  by the advisor's adjudication of 2026-12-19 11:44 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 2, row 1.) ("the candidates (R8) of"
  and "and R8" added to the inference note by the advisor's adjudication of 2026-12-19 14:46 under
  the owner's word of 2026-12-18 18:38; it read: "(that the grouping is key `k`'s snapshot at `t`
  is inferred from "using snapshot semantics".)") [XML:TopK; XML:RankedEvent; XML:Rank;
  XML:Payload]
- **R4.** Where `S_k(t)` has a candidate (R8), every entry's payload is the payload of a candidate
  of `S_k(t)`. Where a non-empty `S_k(t)` has none, neither this rule nor R3 says what the list
  holds: A6, A9. An element whose ranking value equals no other element's, in the order of R5,
  gives at most one entry. Candidates of `S_k(t)` (R8) with equal payloads are separate
  candidates: the state type `SortedMultiSet<TSource>` is "an ordered mathematical bag, where
  elements can be added more than once". (inferred.) For elements with equal ranking values this
  rule says nothing more: how many entries they give, and which payloads stand in those entries,
  is A4, and no reading of A4 is a rule of the sources. (Convention C4, below, decides A4 by the
  owner's choice.) (The first sentence and the sentence on equal payloads corrected by the
  advisor's adjudication of 2026-12-19 11:44 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 2, row 2; they read: "Every entry's
  payload is the payload of an element of `S_k(t)`." and "Elements with equal payloads are
  separate candidates".) (The first sentence made two, and the sentence on equal payloads
  reworded, by the advisor's adjudication of 2026-12-19 12:20 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, `TopK.md`,
  item 1; they read: "Every entry's payload is the payload of a candidate of `S_k(t)` (R8)." and
  "Events with equal payloads, neither ignored as null (R14), are separate candidates". The note
  before reworded by the same adjudication; it began: "The first and third sentences corrected
  by".) (The pointer "part A, row 1" in the note before named by its heading by the advisor's
  adjudication of 2026-12-19 12:49 under the owner's word of 2026-12-18 18:38, point 3.5.)
  [XML:TopK; XML:SortedMultiSet; model M11]
- **R5.** Candidates are ordered by `r(p)`: under `comparer` in T3, T4 and T6, and under an order
  the sources do not state in T1, T2 and T5 (A2). (inferred from the summaries and parameter
  names.) [XML:TopK]
- **R6.** In the unfiltered window, when `k >= 1`, every element of `S_k(t)` has a payload and a
  ranking value that are not null, `S_k(t)` has at least `k` elements, and no two of its ranking
  values are equal in the order of R5, the list has exactly `k` entries: the `k` elements at the
  top end of that order. Which end is the top is A1. (inferred from the name "top-k" and from `k`
  being "the value ‘k’".) Under the condition on nulls every element is a candidate under every
  reading of A6, so the rule as stated does not depend on A6. In T2, T4, T5 and T6, where some
  element's payload or ranking value is null, which elements are candidates can depend on A6, and
  the list with it: the rule then holds over the candidates of whichever reading of A6 is taken,
  and where the readings give different lists its result is not settled. In T1 and T3 the
  ranking value is the payload itself (the opening of
  the Rules), so every reading of A6 leaves out the same elements (R14), which elements are
  candidates does not depend on A6, and where some element is null the rule holds over those
  candidates. The sources do not choose: UDA p.6 says that the "built-in aggregates is to ignore
  null values", not which value TopK tests, and `XML:TopK` documents no parameter. Fewer than `k`
  candidates: A5. Equal values: A4. A filtered window: A9. ("In the unfiltered window," added
  before "When `k >= 1`", which began the rule, its "When" lowered to "when", and "A filtered
  window: A9." added, by the advisor's adjudication of 2026-12-19 12:20 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A,
  `TopK.md`, item 2.)
  (The pointer "part A, row 2" in the note before named by its heading by the advisor's
  adjudication of 2026-12-19 12:49 under the owner's word of 2026-12-18 18:38, point 3.5.) ("When
  `k >= 1`" in place of "when `k >= 1`", and "its "When" lowered to "when"," added, in the 12:20
  note above, by the advisor's adjudication of 2026-12-19 14:46 under the owner's word of
  2026-12-18 18:38.) ("In T2, T4, T5 and T6," and the sentence on T1 and T3 added by the advisor's
  adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18 18:38; it read: "Where
  some element's payload or ranking value is null, which elements are candidates depends on A6,
  …".) ("can depend" in place of "depends", and "where the readings give different candidates"
  added, by the advisor's adjudication of 2026-12-19 15:40 under the owner's word of 2026-12-18
  18:38; it read: "which elements are candidates depends on A6, …, and its result is not
  settled".) ("lists" in place of "candidates" by the advisor's adjudication of 2026-12-19 16:00
  under the owner's word of 2026-12-18 18:38; it read: "where the readings give different
  candidates its result is not settled".) (", and which elements" made ", which elements", and ",
  and where some element is null the rule holds over those candidates" added, by the advisor's
  adjudication of 2026-12-19 17:44 under the owner's word of 2026-12-18 18:38; it read: "…, and
  which elements are candidates does not depend on A6.") [XML:TopK; UDA p.4, p.6]
- **R7.** `k` is the same for every key and every snapshot: "all groups within a Group & Apply
  would use the same value of ‘k’". The selector and the comparer likewise. (the second sentence
  is inferred: they are arguments of the same call.) [UDA p.1; XML:TopK]
- **R8.** Among events not ignored as null (R14) and, in a filtered window, passing its filter
  (A9), an event `[Vs, Ve)` is a candidate at `t` exactly when `Vs <= t < Ve`; where one such
  event ends and another starts at the same time, only the one starting is. (Corrected by the
  advisor's adjudication of 2026-12-19 10:30 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1030-pinaj-r1-not-clean-texts.md]`, row 5; it read: "An event `[Vs, Ve)`
  is a candidate at `t` exactly when `Vs <= t < Ve`; where one event ends and another starts at
  the same time, only the one starting is.") ("and, in a filtered window, passing its filter (A9)"
  added by the advisor's adjudication of 2026-12-19 11:44 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 2, row 7.) [model M2, M7;
  `Count.md` R4]
- **R9.** For a key `k`, the list can change only at a time that is the start or the end of one
  of `k`'s input events: "an aggregate can only change its output value in response to a change
  in the input synopsis". [UDA p.1; model M8]
- **R10.** Under R6's conditions the entries' payloads depend only on `S_k(t)` and the
  parameters, so snapshot-equivalent inputs give lists with the same payloads at every `t`.
  (inferred from model M9; with equal ranking values the sources do not exclude a dependence on
  arrival order: A4.) [model M9, M25]
- **R11.** `source.TopK(selector, k)` (T2) and `source.Aggregate(w => w.TopK(selector, k))` (T5)
  give the same output. (inferred from the identical summaries and result types.) T4 and T6
  correspond in the same way but take the comparer in different types. T1 and T3 have no declared
  counterpart on `Window`. As one of several aggregates, the list is one argument of the merger
  (`Aggregate.md` R2, R3). [XML:TopK; XML:Aggregate]
- **R12.** Timing is `Aggregate.md` R8 (`Count.md` R11, R13). [TRILL14 p.7; INT p.13]
- **R13.** The selector and the comparer receive payloads or ranking values only: not the
  grouping key and not the events' times. (inferred from their types.) [XML:TopK; model M13]
- **R14.** A null input value is ignored: the event is not a candidate and
  gets no entry. UDA names the "built-in aggregates (i.e., Count, Sum, Average, Max, Min, TopK)"
  and says that the semantics used by the "built-in aggregates is to ignore null values", with
  one named exception: "the built-in Count aggregate is one exception as it does count null
  values". Which value is tested for null in TopK, the payload or the ranking value, is A6. A
  non-empty snapshot whose events are all ignored still has one output element, since an
  aggregate that ignores nulls "must also be prepared to return a value"; its list is A6 (stated
  for `k >= 1` and the unfiltered window, as R1 is; `k` of zero or below: A5; a filtered window:
  A9). (The parenthesis before added by the advisor's adjudication of 2026-12-19 15:40 under the
  owner's word of 2026-12-18 18:38; "and the unfiltered window" and "; a filtered window: A9"
  added by the advisor's adjudication of 2026-12-19 16:00 under the owner's word of 2026-12-18
  18:38.)
  [UDA p.1, p.6; model M31]

## Event form

As `Aggregate.md` Event form: for each key, output events with non-overlapping lifetimes that
together cover the times at which `S_k(t)` is not empty (under R1's conditions; with fewer than
`k` candidates, A5); each carries one list. Whether a new
event begins when the snapshot changes and the list's content does not is `Count.md` A1; interval
or edge pair is `Count.md` A2; see also A7.

## Edge cases

- **Empty input; punctuation only.** No output data events (R2). Punctuations: model MA4.
- **Simultaneous timestamps.** Events starting at `t` that are candidates (R8) are ranked together
  at `t`; one list for each key under R1's conditions (R1; fewer than `k` candidates, or `k` of zero
  or below: A5; a filtered window: A9). ("that are candidates (R8)" added by the advisor's
  adjudication of 2026-12-19 11:44 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 2, row 4.) ("under R1's conditions (R1;
  … A9)" in place of "(R1)" by the advisor's adjudication of 2026-12-19 21:54 under the owner's word
  of 2026-12-18 18:38; it read: "one list for each key (R1).")
- **Intervals touching at a boundary.** For `[a, b)` and `[b, c)` of one key, the first is not a
  candidate at `b`; the second is one where it is not ignored as null (R14) and, in a filtered
  window, passes its filter (R8). (Corrected by the advisor's adjudication of 2026-12-19 10:30
  under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1030-pinaj-r1-not-clean-texts.md]`, row 5; it read: "For `[a, b)` and
  `[b, c)` of one key, only the second is a candidate at `b` (R8).") (Corrected by the advisor's
  adjudication of 2026-12-19 12:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, `TopK.md`, item 3;
  it read: "For `[a, b)` and `[b, c)` of one key, neither ignored as null (R14), only the second
  is a candidate at `b` (R8).") (The pointer "part A, row 3" in the note before named by its
  heading by the advisor's adjudication of 2026-12-19 12:49 under the owner's word of 2026-12-18
  18:38, point 3.5.)
- **A single event** (payload and ranking value not null; the unfiltered window). With `k = 1`:
  one output element throughout `[Vs, Ve)`, none elsewhere (R1, R2); its list has one entry, the
  event's payload (R6); its rank is A3. With `k > 1`: whether there is an output, and its list, is
  A5. A filtered window: A9. ("; the unfiltered window" and "A filtered window: A9." added by the
  advisor's adjudication of 2026-12-19 12:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, `TopK.md`, item 4.)
  (The pointer "part A, row 4" in the note before named by its heading by the advisor's
  adjudication of 2026-12-19 12:49 under the owner's word of 2026-12-18 18:38, point 3.5.)
- **A snapshot whose events all end.** Where no event starts at that time, any output ends there;
  no empty list follows while the snapshot stays empty (R2). (Corrected by the advisor's
  adjudication of 2026-12-19 11:44 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 2, row 6; it read: "The output ends
  there; no empty list follows (R2).")
- **Equal ranking values.** A3, A4. The rules do not say; convention C4 decides them.
- **Extreme `k`.** Zero or negative: A5 (at an empty snapshot, R2 as well). 1 or more and larger
  than the number of candidates (R8): at a snapshot that holds a candidate, A5 as convention C4
  decides it provisionally; at a non-empty snapshot whose events are all ignored as null, R14 and
  A6; at an empty snapshot, R2. A filtered window: A9 (for `k` of zero or below, A5 as well). ("the
  number of candidates (R8)" in place of "the snapshot": by the advisor's adjudication of 2026-12-19
  11:44 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 2, row 5.)
  (Corrected by the advisor's adjudications of 2026-12-19 17:44 and 17:58 under the owner's word of
  2026-12-18 18:38; it read: "Zero, negative, or larger than the number of candidates (R8): A5."; of
  the 17:44 wording, 17:58 made "where every event is ignored as null" "at a non-empty snapshot
  whose events are all ignored as null". The clause on 17:58 added by the advisor's adjudication of
  2026-12-19 21:14 under the owner's word of 2026-12-18 18:38. "clause" in place of "sentence" by
  the advisor's adjudication of 2026-12-19 23:35 under the same word.)

## Ambiguities

- **A1. Which end is the top, and the list's order.** Reading (a): the top is the end that the
  order puts last (the greatest values). Reading (b): the end it puts first. Separately, the
  entries may stand in the list from the top downwards, the reverse, or in no stated order. The
  only text is the name "top-k". QWG p.22 shows `Max` with
  `.Max((l, r) => l.TotalTime.CompareTo(r.TotalTime))`; that is another aggregate.
  **Decided by convention C4 (the owner, 2026-11-23): reading (a), the greatest values, listed by rank
  from the top downwards; the order of entries that share a rank is UNSPECIFIED (C4 as replaced at
  11:31).** Set aside: reading (b); the reverse order; no stated order.
- **A2. The order without a comparer (T1, T2, T5).** Reading (a): the type's own default
  ordering, ascending. Reading (b): another order. No source says, or says what happens when the
  type (in T1 the whole payload) has no ordering.
- **A3. Rank numbering.** The first rank may be 1, or 0, or another `int`: the sources restrict
  neither the first rank nor the step from one rank to the next. `XML:Rank` gives only
  `public int Rank` and "The rank of the event within the current grouping". For equal ranking
  values: distinct consecutive ranks; one shared rank with the next rank skipping; one shared
  rank with the next rank consecutive; or another numbering. "a relative ranking within a group"
  fits all. [XML:Rank; XML:RankedEvent]
  **Decided by convention C4 (the owner, 2026-11-23 11:31): competition ranking. A candidate's rank is
  1 plus the number of candidates whose ranking value is strictly greater; equal values share a
  rank and the next rank skips (5, 5, 5, 4 gives 1, 1, 1, 4).** Set aside: "ranks 1, 2, 3, ...,
  one per entry, equal ranking values included" (C4 as first decided at 10:12, withdrawn by the owner
  at 11:31); a first rank of 0 or another `int`; one shared rank with the next rank consecutive;
  any other numbering.
- **A4. Equal ranking values.** Not stated: whether the list may exceed `k` entries when equal
  values straddle the `k`-th place (`k` entries, or `k` distinct values); which of the equal
  candidates are kept when it may not; and their order in the list. A further reading: the bag
  holds candidates that the order calls equal as one element with a count (`XML:UniqueCount`,
  "Returns the number of unique elements contained in the Sorted Multiset."; `XML:key`, "Returns
  the element count of the given lookup key."), so that different payloads with equal ranking
  values might be reported as one payload repeated. No source says which holds.
  **Decided by convention C4 (the owner, 2026-11-23 11:31): the list holds every candidate whose rank
  (A3) is at most `k`, so it may be longer than `k`. Each candidate appears once; a candidate is
  an event, so two events with equal payloads are two entries. The order of entries that share a
  rank is UNSPECIFIED.** Set aside, withdrawn by the owner at 11:31: C4 as first decided at 10:12 (for
  a snapshot with at least `k` candidates, which of the equal candidates at the `k`-th place are
  kept, and the order of equal values, UNSPECIFIED, an expectation being the set of lists C4
  accepted), with all its conditions: with `c` the ranking value of the `k`-th entry (the cut),
  a list was acceptable exactly when it had `k` entries; its ranks were 1 to `k`, consecutive,
  one per entry, in list order; its ranking values did not increase down the list; every
  candidate whose ranking value is strictly above `c` was in it; the entries whose ranking value
  is `c` were drawn from the candidates whose ranking value is `c` (the tied group), each
  candidate at most once; and no entry's ranking value was below `c`. Of these, "it has `k`
  entries", "each candidate at most once" (as then worded) and "no entry below `c`" were the
  authors' provisional conditions, the rest the owner's. Set aside too: `k` distinct values;
  equal candidates reported as one payload repeated.
- **A5. `k`, and too few candidates.** The sources give only the type `int`: no permitted
  range, and nothing on a snapshot with fewer than `k` candidates. For such a snapshot, not
  empty and with `k >= 1`: reading (a), one output whose list holds all the candidates; reading
  (b), one output with another list, which no source names; reading (c), an error; reading (d),
  no output. For `k` of zero or below: an error when the query is built, an error when it runs,
  one output with an empty list at each non-empty snapshot (an empty snapshot: R2), or no output.
  TRILL14 p.7 does not settle either case. It says that when time moves forward "we inline
  ComputeResult" and "output start-edges for the non-empty aggregates in HeldAggregates": the
  operator computes a result for each non-empty state. It does not say that TopK's computation of a
  result succeeds, or what it returns, for every `k` and every number of candidates. That `k >= 1`
  with at least `k` candidates gives an output (R1, R6) is itself inferred from the name. A snapshot
  with no candidate because every event is ignored as null: R14, A6. ("at each non-empty snapshot
  (an empty snapshot: R2)" added by the advisor's adjudication of 2026-12-19 17:44 under the owner's
  word of 2026-12-18 18:38.) [XML:TopK; TRILL14 p.7]
  **Decided provisionally by convention C4 (the owner, 2026-11-23 11:31), to be measured:** fewer than
  `k` candidates, not empty, `k >= 1`: reading (a), one output whose list holds all of them (the
  same rule as A4). `k` of zero or below stays open, under API CONTRACT.
- **A6. Nulls: which value, and the list when all are ignored.** R14 gives the general rule.
  Open is which value TopK tests. Reading (a): the payload, the aggregate's declared input
  (`IAggregate<TSource, SortedMultiSet<TSource>, ...>`). Reading (b): the ranking value.
  Reading (c): both. Open too is the list of a non-empty snapshot whose events are all ignored:
  an empty list, or a list no source describes. `XML:TopK` declares no null handling. A null
  payload at ingress: model M31. (The draft's reading that the general sentence does not reach
  TopK was withdrawn: UDA p.1 names TopK among the built-in aggregates and UDA p.6 names Count
  as the one exception.)
- **A7. The list as a payload.** No source says whether each output event carries its own list,
  or how an end edge's list is matched to its start edge (model convention C1 speaks of fields
  and properties, not of list contents).
- **A8. Selector and comparer.** As `Sum.md` A8; and a comparer that is not a consistent total
  preorder is not covered. ("preorder" in place of "order" by the advisor's adjudication of
  2026-12-20 01:17 under the owner's word of 2026-12-18 18:38, on QT: three blind readers of two
  families, each alone and each with its plant caught, found it established that this file says what
  the list is when two candidates have different ranking values that the comparer calls equal, by
  convention C4 read with R5 (inferred) and A4, and by no source. That C4's "Equal values" are
  values equal in the order of R5 is those readers' reading, not the owner's words.)
  (The owner's word of 2026-12-20 13:16, item 6, answers this where the overload takes a comparer:
  "Strictly greater" and "equal values" are in the comparer's order (C4). Added at the pin after
  pin as by that word, a CONVENTION
  (`[withheld: record/OWNER-WORDS-20261220-1316-six-items-seat-m29-rg59-empty-lifetime-k3-keys-c4.md]`).)
- **A9. A filtered window.** `w.Where(p).TopK(...)`, for a non-empty snapshot of which no row passes
  `p`. Reading (a): no output, as for `source.Where(p).TopK(...)`. Reading (b): one output, whose
  list is empty or is not described. These are the readings of `Where.md` A4; `XML:FilteredWindow`
  says only "additional semantics are applied when a filter is present", and `XML:Where` "Filter
  input rows with the specified filter." For `k` of zero or below, A5's readings for such a `k`
  reach this snapshot too, and no sentence says whether those readings or readings (a) and (b) of
  this entry govern there. (The sentence before added by the advisor's adjudications of 2026-12-19
  17:44 and 17:58 under the owner's word of 2026-12-18 18:38.) Where some rows pass, the candidates
  are the passing rows that are not ignored as null (R14, A6) (inferred from the second passage).
  (Corrected by the advisor's adjudication of 2026-12-19 10:30 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-1030-pinaj-r1-not-clean-texts.md]`, row 6; it read: "Where some
  rows pass, the candidates are the passing rows (inferred from the second passage).") In a G1 call
  (`Aggregate.md`) with `k >= 1`: where the rows that pass meet R6's conditions (each has a payload
  and a ranking value that are not null, there are at least `k` of them, and no two of their ranking
  values are equal in the order of R5), the list is what R6 gives when it is taken over the rows
  that pass alone: exactly `k` entries, the `k` of them at the top end of that order. At such a
  snapshot the output snapshot for that key at that time has exactly one element, a list (a
  CONVENTION, the owner's: `RULINGS.md` RG82). Where at least one and fewer than `k` candidates (R8)
  pass, the list is what A5 gives as convention C4 decides it provisionally, taken over the rows
  that pass alone. (the sentence on R6's conditions and the sentence on fewer than `k` candidates
  are inferred from `Where.md` R9 with this entry's sentence "Where some rows pass, the candidates
  are the passing rows that are not ignored as null (R14, A6)" and R8; the sentence on fewer than
  `k` candidates is as provisional as C4.) (Added by the advisor's adjudication of 2026-12-19 15:01
  under the owner's word of 2026-12-18 18:38, on QH: three blind readers of two families, each alone
  and each with its plant caught, found it established, as strong as `Where.md` R9, an inferred
  rule, and no stronger.) (The sentence "Whether there is an output at such a snapshot is not
  decided …" added by the advisor's adjudication of 2026-12-19 15:40 under the owner's word of
  2026-12-18 18:38, on pin al's round 1: three readers of two families, each alone and each with its
  plant caught, found it not decided.) (The inference parenthesis reworded by the advisor's
  adjudication of 2026-12-19 16:00 under the owner's word of 2026-12-18 18:38; it read: "(inferred
  from `Where.md` R9 with this entry's sentence … and R8; the second sentence is as provisional as
  C4.)".) (The sentence "At such a snapshot the output snapshot … RG82)." in place of "Whether there
  is an output at such a snapshot is not decided (R1 is stated for the unfiltered window).", at pin
  as by the owner's word of 2026-12-20 08:40, a CONVENTION, `RULINGS.md` RG82. The note of
  2026-12-19 15:40 above quotes the replaced sentence as it then stood.) Where rows pass and every
  row that passes is ignored as null (R14), no sentence says whether there is an output or what its
  list holds (R14's one output is stated for the unfiltered window). (The sentence before added by
  the advisor's adjudication of 2026-12-19 17:44 under the owner's word of 2026-12-18 18:38.)

## Conventions (decided by the owner)

Each entry is a rule that no allowed source settles, or (C5) a pointer to one. Decided by the owner; the
readings it set aside are kept so that a later source can reopen them: for C4 in the ambiguities it
resolves, A1, A3 and A4, as its "Set aside" says, and for C5 in the dated note of A9, which quotes
the sentence the convention replaced. C4 is **TWO-FAMILY**: the
panel that raised it had two model families. ("C4 is" in place of "It is", when C5 was added at pin
as by the advisor's adjudication of 2026-12-20 10:02 under the owner's word of 2026-12-18 18:38.)
(The words ", or (C5) a pointer to one" added, and the words from "kept so that" to "the convention
replaced" in place of "kept in the ambiguity it resolves, so that a later source can reopen them", at
the pin after pin as by the advisor's adjudication of 2026-12-20 12:42 under the owner's word of
2026-12-18 18:38: C5 is a pointer, and its set-aside sentence is kept in A9's note.) (The quotation
of the words replaced completed in round 1 of the pin after pin as by the advisor's adjudication of
2026-12-20 14:51 under the owner's word of 2026-12-18 18:38.)
An expectation fixed under a convention is a
consistency check (PROCESS.md Step 5c). If upstream and fork master both differ from a convention,
in every mode and consistently across this operator's scenarios, that is a CONVENTION-MISMATCH for
the owner, and no verdict rests on the convention until he rules again. (Numbered C4 because C1 to C3
below are source differences.)

- **C4. The top, the ranks, equal values and too few candidates (A1, A3, A4; A5 in part).**
  Decided by the owner, 2026-11-23, first at 10:12 PST and **replaced at 11:31 PST** (verbatim
  `[withheld: record/OWNER-RULINGS-20261123-1131.md]`, Part 2). [P1, a passage about the engine, moved out on 2026-12-15 by the owner's ruling of 2026-12-14 19:41, point 3d: see `verification/audit/engine-passages-moved-20261215.md`]
  C4 as first decided at 10:12 is kept as set-aside readings in A3 and A4. The convention now reads:
  - Greatest ranking values first (A1 (a)).
  - **Rank: competition ranking** (A3). A candidate's rank is 1 plus the number of candidates
    whose ranking value is strictly greater. Equal values share a rank and the next rank skips
    (5, 5, 5, 4 gives 1, 1, 1, 4).
    In the owner's words of 2026-12-20 13:16, item 6: "Strictly greater" and "equal values" are
    in the comparer's order where the overload takes a comparer. (This sentence added at the pin
    after pin as by that word, a CONVENTION
    (`[withheld: record/OWNER-WORDS-20261220-1316-six-items-seat-m29-rg59-empty-lifetime-k3-keys-c4.md]`).)
  - **Contents** (A4): the list holds every candidate whose rank is at most `k`, so it may be
    longer than `k`. Each candidate appears once; a candidate is an event, so two events with
    equal payloads are two entries.
  - **Fewer than `k` candidates** (A5, provisional, to be measured): the same rule gives all of
    them. `k` of zero or below stays open, under API CONTRACT.
  - **List order:** by rank, from the top down. The order of entries that share a rank is
    UNSPECIFIED: a snapshot carries no arrival order (model M7, M9), so arrival order is not
    adopted as a rule. The expectation for a tie scenario is one multiset of (rank, payload)
    entries, and two lists are equal when they differ only in the order of entries with the same
    rank (`[withheld: tools/compare.py]`, with tests and mutants).
  Not decided: the order without a comparer (A2); `k` of zero or below (A5); nulls (A6). [P2, a passage about the engine, moved out on 2026-12-15 by the owner's ruling of 2026-12-14 19:41, point 3d: see `verification/audit/engine-passages-moved-20261215.md`] the owner's POLICY ruling on the
  documentation (11:31), in his words: "the TopK page promises competition ranking and that every
  value tied at the cut is kept, so the list can exceed k. It promises nothing about order within
  a rank." He asked also to "note that RankedEvent's XML docs say none of it": they do not
  (`XML:RankedEvent`, `XML:Rank`, `XML:Payload` give only "An event, coupled with a relative
  ranking within a group", "The rank of the event within the current grouping" and "The actual
  event associated with the ranking").
  [P3, a passage about the engine, moved out on 2026-12-15 by the owner's ruling of 2026-12-14 19:41, point 3d: see `verification/audit/engine-passages-moved-20261215.md`]
  [P4, a passage about the engine, moved out on 2026-12-15 by the owner's ruling of 2026-12-14 19:41, point 3d: see `verification/audit/engine-passages-moved-20261215.md`] Set aside: A1 (b), and A1's other
  list orders (the reverse, or no stated order); the readings listed as set aside in A3 and A4.
- **C5. Convention RG82, ruled by the owner on 2026-12-20 (08:40).** A pointer, not a restatement:
  the wording is in A9 and in `RULINGS.md` RG82, and it stays there. (Added at pin as by the
  advisor's adjudication of 2026-12-20 10:02 under the owner's word of 2026-12-18 18:38, as
  `RULINGS.md` RG35 asks.)

## Source differences

- **C1.** The summaries of T1 and T3 say "based on a key selector"; neither takes a selector.
  T3 takes a comparer, but its summary lacks "with the provided ordering comparer".
- **C2.** UDA p.4 says TopK "takes two parameters"; `XML:TopK` declares one (T1) to three (T4,
  T6).
- **C3.** T4 takes `Expression<Comparison<T>>`; its aggregate form T6 takes
  `IComparerExpression<TOrderValue>`, which wraps an expression of that same form
  (`XML:GetCompareExpr`, v3 extract).

## Sources consulted

- `XML:TopK`, `XML:RankedEvent`, `XML:Rank`, `XML:Payload`, `XML:ToString`,
  `XML:IComparerExpression`, `XML:SortedMultiSet` and its members (`XML:Add`, `XML:Remove`,
  `XML:First`, `XML:Last`, `XML:GetEnumerable`, `XML:TotalCount`, `XML:UniqueCount`, `XML:key`),
  `XML:Aggregate`, `XML:Window`, `XML:Max`, `XML:Min`. The XML folder and all eight text sources
  searched for "top-k", "TopK", "rank". At the fold, in the v3 extract: `XML:GetCompareExpr`,
  `XML:FilteredWindow`, `XML:Where`, `XML:GroupAggregate`, `XML:Pivot`.
- UDA p.1-7 (whole note). TRILL14 p.6-7. INT p.12-13. QWG p.16-18, p.21-22.
- `_temporal-model.md`, `Count.md`, `Sum.md`, `Aggregate.md`, `Where.md`, `PercentileContinuous.md`,
  `RULINGS.md`. (`Aggregate.md`, `Where.md`, `PercentileContinuous.md` and `RULINGS.md` added by the
  advisor's adjudication of 2026-12-20 00:48 under the owner's word of 2026-12-18 18:38: R1 cites
  `Aggregate.md` R1 and R5; A9 cites `Where.md` A4; the Parameters cite `PercentileContinuous.md`'s
  Parameters and `RULINGS.md` RG39 and RG40. The opening's "Builds on" list is left as it is.)
