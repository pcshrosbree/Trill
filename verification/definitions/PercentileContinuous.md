# PercentileContinuous

Builds on `_temporal-model.md` (`M7` and the like), `Count.md` and `Aggregate.md`.
`(inferred from ...)` marks a rule that the cited text implies but does not state.

**The sources give no formula.** The only text on this aggregate is its two declarations and the
summary "Computes a percentile continuous aggregate." [XML:PercentileContinuous]. QWG, INT, ING,
BP, UDA, HA, TRILL14 and CEDR07 do not contain "percentile", "quantile" or "median" (searched).
So the rules below fix what enters the computation and when there is an output. The value itself
(A1), the scale and range of `percentile` (A2) and the default order (A3) are open. The owner has
since decided A1, A2 and the arithmetic of A6 by convention (C1 to C3, under "Conventions
(decided by the owner)" below); no source decides them.

## Signature

From `XML:PercentileContinuous`. Both carry the summary quoted above and nothing else.

**P1**

```csharp
public IAggregate<TSource, SortedMultiSet<double>, double> PercentileContinuous( double percentile, Expression<Func<TSource, double>> selector)
```

**P2**

```csharp
public IAggregate<TSource, SortedMultiSet<double>, double> PercentileContinuous( Expression<Comparison<double>> comparer, double percentile, Expression<Func<TSource, double>> selector)
```

Both are methods of `Window<TKey, TSource>`, used as
`source.Aggregate(w => w.PercentileContinuous(percentile, selector))` (P1) or
`source.Aggregate(w => w.PercentileContinuous(comparer, percentile, selector))` (P2). (inferred:
the XML locates both in `Windows/Window.cs`, and the argument of `Aggregate` has that type: "The
type of both a and b above are Research.Trill.Window<TKey, TSource>", UDA p.4.) ("(P1) or … (P2)"
added by the advisor's adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18
18:38.) The XML declares no stream operator `source.PercentileContinuous(...)`, no overload whose
selector is nullable, and no overload of its own on `FilteredWindow` (A5).

## Parameters

- `percentile`: a `double`. No source gives its meaning, its scale or its permitted values (A2).
- `selector`: maps a payload to a `double`. The type is not nullable. [XML:PercentileContinuous]
- `comparer` (P2): an expression of type `Comparison<double>`: it takes two `double` values and
  returns an `int`. No Trill source explains the result. This file reads it as the declared
  delegate type is defined: negative when the first argument sorts before the second, zero when
  the two are equal in the order, positive when it sorts after. QWG uses the same form with
  another aggregate: `.Max((l, r) => l.TotalTime.CompareTo(r.TotalTime))` (QWG p.22).
- There is no window parameter: the window is whatever lifetimes the input events have.
  [`Count.md` Parameters]

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

`S_k(t)` is the input snapshot of key `k` at time `t` (model M7). `V_k(t)` is the multiset of
`selector(p)` over the elements `p` of `S_k(t)`. (Where `comparer` calls different values equal:
R4, A4.) (The parenthesis before added by the advisor's adjudication of 2026-12-19 15:40 under
the owner's word of 2026-12-18 18:38.)

For `w.Where(p)` in a G1 call (`Aggregate.md`), with a `percentile` in the permitted range, at a key
and a time at which at least one row of the key's snapshot passes `p`, the result is what C1 gives
when it is taken over the rows that pass `p` alone (inferred from `Where.md` R9; C1 is a
convention). That sentence gives the value. Under its conditions the output snapshot for that key at
that time has exactly one element (a CONVENTION, the owner's: `RULINGS.md` RG82). A snapshot of
which no row passes `p`: A5. (Added by the advisor's adjudication of 2026-12-19 15:01 under the
owner's word of 2026-12-18 18:38, on QH: three blind readers of two families, each alone and each
with its plant caught, found it established, as strong as `Where.md` R9, an inferred rule, and no
stronger.) (The sentence "This gives the value where there is an output; …" added by the advisor's
adjudication of 2026-12-19 15:40 under the owner's word of 2026-12-18 18:38, on pin al's round 1:
three readers of two families, each alone and each with its plant caught, found it not decided;
moved before the pointer for a snapshot of which no row passes, and reworded, by the advisor's
adjudication of 2026-12-19 16:00 under the owner's word of 2026-12-18 18:38; it read: "This gives
the value where there is an output; whether there is one at such a snapshot is not decided (R1 is
stated for the unfiltered window).") (The words from "That sentence gives the value." to "RG82)" in
place of "That sentence gives the value where there is an output; whether there is one at a snapshot
where a row passes is not decided (R1 is stated for the unfiltered window).", at pin as by the
owner's word of 2026-12-20 08:40, a CONVENTION, `RULINGS.md` RG82. The notes of 2026-12-19 15:40 and
16:00 above quote the sentence as it then stood.)

- **R1.** For every key `k` and time `t` at which `S_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element, a `double`. An aggregate is "a reducing operation performed
  on snapshots in time", and `Aggregate` "Applies an aggregate to snapshot windows on the input
  stream." Its value: R2, A1. This is stated for the aggregate taken on the unfiltered window
  `w` and for a `percentile` that is permitted: a filtered window, `w.Where(p)`, is the opening of
  the Rules and A5, and a `percentile` outside the permitted range is A2. (The words "the opening of
  the Rules and" added at the pin after pin as by the advisor's adjudication of 2026-12-20 12:42
  under the owner's word of 2026-12-18 18:38: A5 covers only a snapshot of which no row passes.)
  [XML:PercentileContinuous; XML:Aggregate; UDA p.1; model M9, M14; `Aggregate.md` R1, R5]
- **R2.** That value depends only on `V_k(t)`, on `percentile` and, in P2, on `comparer`. It does
  not depend on the key, on the events' times, or on earlier snapshots. (inferred from R1's
  sources and model M9. It is stated for a `selector` that is a pure function and a `comparer`
  that calls only identical values equal; otherwise A4, A8.) [UDA p.1; model M9]
- **R3.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty. (inferred, as
  `Count.md` R2: the aggregate operator outputs only "start-edges for the non-empty aggregates in
  HeldAggregates".) [TRILL14 p.7; INT p.13; `Aggregate.md` R4]
- **R4.** Each event contributes `selector(p)` once, and identical values are separate elements of
  `V_k(t)`; where `comparer` calls two different values equal, which of them stands in `V_k(t)`,
  and whether both are counted, is A4. The declared state type is `SortedMultiSet<double>`, which
  "Represents an ordered mathematical bag, where elements can be added more than once and returned
  in sort order." (inferred from that type and from updates "in response to an event entering or
  leaving the synopsis".) (Corrected by the advisor's adjudication of 2026-12-19 14:46 under the
  owner's word of 2026-12-18 18:38; it read: "Each event contributes `selector(p)` once, and equal
  values are separate elements of `V_k(t)`.") [XML:PercentileContinuous; XML:SortedMultiSet; UDA
  p.2; model M11]
- **R5.** An event `[Vs, Ve)` contributes at `t` exactly when `Vs <= t < Ve`. Where one event
  ends and another starts at the same time, only the one starting contributes at that time.
  [model M2, M7; `Count.md` R4]
- **R6.** The computation takes the values of `V_k(t)` in sort order. In P2 the order is the one
  `comparer` defines. In P1 no order is stated (A3). (inferred from "returned in sort order" in
  the state type's summary, and from the parameter's name and type.)
  [XML:SortedMultiSet; XML:PercentileContinuous]
- **R7.** For a key `k`, the output value can change only at a time that is the start or the end
  of one of `k`'s input events: "an aggregate can only change its output value in response to a
  change in the input synopsis". [UDA p.1; model M8]
- **R8.** Snapshot-equivalent inputs give snapshot-equivalent outputs, under R2's conditions.
  (inferred from R2.) [CEDR07 p.10 Def. 11; model M25]
- **R9.** No null value enters `V_k(t)`: the selector's result type is `double`. The result type
  is `double` too, so the output is never null. (inferred from the declared types.) A null
  payload: model M31. [XML:PercentileContinuous]
- **R10.** `percentile` and `comparer` are fixed by the call: the same for every key and every
  snapshot. (inferred: they are arguments of the method that builds the aggregate, not of
  `selector`.) [XML:PercentileContinuous]
- **R11.** The XML declares no stream operator of this name (Signature). The aggregate is an
  `IAggregate` value built from a window, so it can be given to any operator whose parameter is
  a function from a window to an aggregate: `Aggregate`, and also `GroupAggregate` ("A function
  from a window to an aggregate object.") and `Pivot` (whose `aggregate` parameter has the type
  `Func<Window<CompoundGroupKey<TKey, TGroupKey>, TValue>, IAggregate<TValue, TState, TAggValue>>`).
  In `Aggregate`: alone, its value is the operator's output payload; with other aggregates, it
  is one argument of the merger (`Aggregate.md` R1 to R3); timing is `Aggregate.md` R8. Its use
  in `GroupAggregate` and `Pivot` is not defined in this file.
  [XML:PercentileContinuous; XML:Aggregate; XML:GroupAggregate; XML:Pivot; UDA p.4]
- **R12.** The declarations of `PercentileContinuous` and `PercentileDiscrete` are the same in
  every type; the sources state no difference between the two but the name and the word in the
  summary (`PercentileDiscrete.md` R12). [XML:PercentileContinuous; XML:PercentileDiscrete]

## Event form

As `Aggregate.md` Event form: for each key, output events with non-overlapping lifetimes that
together cover the times at which `S_k(t)` is not empty (under R1's conditions; a filtered window:
the opening of the Rules, A5; a `percentile` outside the permitted range: A2). ("(under R1's
conditions; …: A2)" added by the advisor's adjudication of 2026-12-19 14:46 under the owner's
word of 2026-12-18 18:38; "the opening of the Rules," added by the advisor's adjudication of
2026-12-19 15:40 under the owner's word of 2026-12-18 18:38.)
Whether a new event begins when the snapshot changes and the value does not, and interval or edge
pair, are `Count.md` A1 and A2.

## Edge cases

- **Empty input; punctuation only.** No output data events (R3). Punctuations: model MA4.
- **Simultaneous timestamps.** Events starting at `t` all contribute at `t` (R5; where `comparer`
  calls different values equal: R4, A4); one output value for each key (R1). (Corrected by the
  advisor's adjudication of 2026-12-19 17:19 under the owner's word of 2026-12-18 18:38; it read:
  "Events starting at `t` enter `V_k(t)` together; one output value for each key (R1).")
- **Intervals touching at a boundary.** For `[a, b)` and `[b, c)` of one key, of the two events,
  only the second contributes at `b` (R5; where `comparer` calls its value equal to a different
  one: R4, A4). One output event or two when the value is the same: `Count.md` A1. ("of the two
  events' values" added, and "the second's" in place of "the second event's value", by the
  advisor's adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18 18:38; the first
  sentence reworded in pin al's round 1 fold by the advisor's adjudication of 2026-12-19 15:40
  under the owner's word of 2026-12-18 18:38; it read: "For `[a, b)` and `[b, c)` of one key, of
  the two events' values, `V_k(b)` holds only the second's (R5)."; the words it read added by the
  advisor's adjudication of 2026-12-19 16:00 under the owner's word of 2026-12-18 18:38.)
- **A single event.** One output element throughout `[Vs, Ve)`, none elsewhere (R1, R3). The
  rules do not give its value; under readings (a) and (b) of A1, with `percentile` inside the
  range of A2, it is `selector(p)`.
- **A snapshot whose events all end.** Where no event starts at that time, any output ends there;
  nothing follows while the snapshot stays empty (R3). (Corrected by the advisor's adjudication of
  2026-12-19 14:46 under the owner's word of 2026-12-18 18:38; it read: "The output ends there;
  nothing follows (R3).")
- **Equal values.** Identical values are each counted (R4); different values that `comparer`
  calls equal: A4. (Corrected by the advisor's adjudication of 2026-12-19 15:14 under the owner's
  word of 2026-12-18 18:38; it read: "Each is counted (R4).")
- **Extreme `percentile`.** The lowest and highest permitted values, and any value outside
  them, are A2. The rules do not say.
- **NaN and infinite values.** A3, A6.

## Ambiguities

In A1, `x_1, ..., x_n` are the values of `V_k(t)` in the order of R6, and `q` is `percentile` as
a fraction of 1 (A2).

- **A1. The value.** No source defines it. Reading (a): linear interpolation between neighbours
  at position `h = 1 + q(n - 1)`, for `q` from 0 to 1, so that `1 <= h <= n`. With `i` the whole
  part of `h`: when `i < n` the value is `x_i + (h - i)(x_(i+1) - x_i)`; when `i = n`, which is
  `h = n` (`q` is 1, or the snapshot holds one value), the value is `x_n`, there being no
  `x_(n+1)` and nothing to add to `x_n`. `q` outside 0 to 1 is A2.
  Reading (b): linear interpolation at another position rule (for example `q(n + 1)` or
  `qn + 1/2`), held at `x_1` and `x_n` beyond the ends. Reading (c): a value not obtained by
  interpolating between neighbours. The only support for any reading is the word "continuous" in
  the name and summary; no source names another system as the model.
  **Decided by convention C1 (the owner, 2026-11-23): reading (a).** Its arithmetic: C3.
- **A2. `percentile`: scale and range.** Reading (a): a fraction, 0 to 1. Reading (b): a
  percentage, 0 to 100. Reading (c): another scale or range; (a) and (b) are examples, and the
  sources exclude no other. Outside the range, at any scale, and for NaN: an error when the
  query is built, an error when it runs, the nearest end value, an extrapolated value, or an
  unspecified value. Whether the end values themselves are permitted is open too. The sources
  give only the declaration `double percentile`, with no description. [XML:PercentileContinuous]
  **Decided by convention C2 (the owner, 2026-11-23): reading (a), a fraction from 0 to 1, both ends
  permitted.** Below 0, above 1 and NaN stay open (C2).
- **A3. The order without a comparer (P1).** Reading (a): ascending numeric order. Reading (b):
  another fixed order. Where NaN sorts, and whether `-0.0` and `0.0` are equal, is not stated
  under either. No source says.
- **A4. Comparers.** Not covered by any source: a comparer that is not a consistent total order;
  one that calls two different values equal (which of them then stands in `V_k(t)`, and whether
  both are counted); and one whose order is not numeric order, where A1's arithmetic between
  "neighbours" is taken in the comparer's order.
- **A5. A filtered window.** `w.Where(p).PercentileContinuous(...)` is available because
  `FilteredWindow<TKey, TSource> : Window<TKey, TSource>`. For a snapshot that holds rows of
  which none passes `p`: no output, or one output over no values. These are the readings of
  `Where.md` A4. The result type cannot hold null, and the declared state type is not the
  `NullOutputWrapper<TState>` of the null-output helpers. No source gives a value over no
  values. [XML:FilteredWindow; XML:MakeOutputNullableAndOutputNullWhenEmpty]
- **A6. Inexact arithmetic.** The declaration fixes the result type, `double`, and the type of
  the stored values (`SortedMultiSet<double>, double`). It does not fix the precision of the
  steps between: under A1 (a) or (b) they may be carried out in `double` or in a wider type and
  then rounded. No source gives the expression either, so two algebraically equal forms may
  differ in the last digits, and the result with infinite or NaN neighbours is not stated.
  [XML:PercentileContinuous]
  **Decided for finite values by convention C3 (the owner, 2026-11-23): the exact value, compared
  within a stated tolerance.** Infinite and NaN neighbours stay open.
- **A7. Event form.** `Count.md` A1 and A2.
- **A8. The selector.** As `Sum.md` A8: how often it is evaluated, and one that throws or is not
  pure, are not covered.

## Conventions (decided by the owner)

Each entry is a rule that no allowed source settles, or (C4) a pointer to one. Decided by the owner; the
readings it set aside are kept so that a later source can reopen them: for C1 to C3 in the entry's
own "Set aside" and in the ambiguity it resolves, where one lists the point, and for C4 in the dated
note of the paragraph before R1, which quotes the sentence the convention replaced. C1 to C3 are
**TWO-FAMILY**: the panel that raised them had two model families. ("C1 to C3" in place of "All
three", when C4 was added at pin as by the advisor's adjudication of 2026-12-20 10:02 under the
owner's word of 2026-12-18 18:38.) (The words ", or (C4) a pointer to one" added, and the words from
"kept so that" to "the convention replaced" in place of "kept in the ambiguity it resolves, so that
a later source can reopen them", at the pin after pin as by the advisor's adjudication of
2026-12-20 12:42 under the owner's word of 2026-12-18 18:38: C4 is a pointer, and its set-aside
sentence is kept in that note, not in an ambiguity.) (The quotation of the words replaced completed
in round 1 of the pin after pin as by the advisor's adjudication of 2026-12-20 14:51 under the
owner's word of 2026-12-18 18:38.)
An expectation fixed under a convention is a consistency check (PROCESS.md Step 5c). If
upstream and fork master both differ from a convention, in every mode and consistently across this
operator's scenarios, that is a CONVENTION-MISMATCH for the owner, and no verdict rests on the
convention until he rules again.

- **C1. The value (A1): reading (a).** Decided by the owner, 2026-11-23 10:12 PST. Linear
  interpolation at position `h = 1 + q(n - 1)`, as A1 (a) states it. No allowed source defines
  the value. External anchor, admitted by the owner: the SQL definition of `PERCENTILE_CONT`. Oracle
  Database 19c: "The result of PERCENTILE_CONT is computed by linear interpolation between values
  after ordering them. Using the percentile value (P) and the number of rows (N) in the
  aggregation group, you can compute the row number you are interested in after ordering the rows
  with respect to the sort specification. This row number (RN) is computed according to the
  formula RN = (1+(P*(N-1)). The final result of the aggregate function is computed by linear
  interpolation between the values from rows at row numbers CRN = CEILING(RN) and FRN =
  FLOOR(RN)." Then: "If (CRN = FRN = RN) then the result is (value of expression from row at RN)
  Otherwise the result is (CRN - RN) * (value of expression for row at FRN) + (RN - FRN) * (value
  of expression for row at CRN)". T-SQL: "The result is interpolated, and might not equal any of
  the specific values in the column." PostgreSQL: "This will interpolate between adjacent input
  items if needed." (Each quote VERIFIED against the published page by `[withheld: tools/check_quotes.py]`;
  `[withheld: reviews/conventions/sql-percentile-anchor.result.jsonl]`.) Oracle's `RN` is A1 (a)'s `h`, and
  its two terms are A1 (a)'s `x_i + (h - i)(x_(i+1) - x_i)` written another way. SQL is not a
  source for Trill, so this is an anchor, not a citation. Set aside (A1): (b) and (c).
- **C2. The scale of `percentile` (A2): reading (a), a fraction from 0 to 1, both ends
  permitted.** Decided by the owner, 2026-11-23. Anchor: Oracle, "must evaluate to a numeric value
  between 0 and 1"; T-SQL, "The value must range between 0.0 and 1.0."; PostgreSQL, "the fraction
  value must be between 0 and 1; an error is thrown if not." Not decided: `q` below 0, above 1,
  and NaN. What Trill does there is measured and reported under API CONTRACT as POLICY, and no
  expectation is fixed for those values. Set aside (A2): (b) and (c).
- **C3. The arithmetic (A6), for finite values: the exact value, compared within a stated
  tolerance.** Decided by the owner, 2026-11-23. The expected value `E` is computed exactly: `q` is
  taken as the shortest decimal that round-trips to the given `double` (as in
  `PercentileDiscrete.md` C3), each `x_j` is the exact value of its `double`, and `h`, `i` and
  the interpolation of C1 are computed in exact rational arithmetic. Trill's `double` result `R`
  agrees with `E` when `|R - E| <= 2^-40 * M`, where `M` is the larger of `|x_i|` and
  `|x_(i+1)|` (`|x_n|` when `h = n`); when `M` is 0, `R` must be 0. The tolerance, about
  `9.1e-13` of the larger neighbour, allows the rounding of a few `double` steps on `h` and on the
  interpolation for snapshots of up to a few thousand values. A result outside the tolerance is
  reported. Infinite and NaN neighbours are
  not decided (A6). Set aside: the comparison of `R` with a value computed in `double` by one
  chosen expression, which two algebraically equal expressions would make two readings.
- **C4. Convention RG82, ruled by the owner on 2026-12-20 (08:40).** A pointer, not a restatement:
  the wording is in the paragraph before R1 and in `RULINGS.md` RG82, and it stays there. (Added at
  pin as by the advisor's adjudication of 2026-12-20 10:02 under the owner's word of 2026-12-18
  18:38, as `RULINGS.md` RG35 asks.)

## Sources consulted

- `XML:PercentileContinuous`, `XML:PercentileDiscrete`, `XML:Aggregate`, `XML:Window`,
  `XML:FilteredWindow`, `XML:SortedMultiSet` and its members (`XML:Add`, `XML:Remove`,
  `XML:First`, `XML:Last`, `XML:GetEnumerable`, `XML:TotalCount`, `XML:UniqueCount`, `XML:key`),
  `XML:IAggregate`, `XML:Max`, `XML:Min`, `XML:MakeOutputNullableAndOutputNullWhenEmpty`,
  `XML:OutputDefaultWhenEmpty`, `XML:NullOutputWrapper`. A search of every file in the XML folder
  for "percentile" finds only the two percentile files. At the fold, in the v3 extract:
  `XML:GroupAggregate`, `XML:Pivot`.
- UDA p.1-7 (whole note). TRILL14 p.6-7. INT p.12-13. QWG p.16-18, p.21-22. CEDR07 p.10 (Def. 11,
  for R8). All eight text sources searched for "percentile", "quantile", "median". ("CEDR07 p.10
  (Def. 11, for R8)." added by the advisor's adjudication of 2026-12-19 14:46 under the owner's
  word of 2026-12-18 18:38.)
- `_temporal-model.md`, `Count.md`, `Sum.md`, `Where.md`, `Aggregate.md`, `PercentileDiscrete.md`,
  `RULINGS.md`. (`Aggregate.md`, `PercentileDiscrete.md` and `RULINGS.md` added by the advisor's
  adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites them.
  The opening's "Builds on" list is left as it is.)
