# PercentileDiscrete

Builds on `_temporal-model.md` (`M7` and the like), `Count.md`, `Aggregate.md` and
`PercentileContinuous.md`. `(inferred from ...)` marks a rule that the cited text implies but
does not state.

**The sources give no formula.** The only text on this aggregate is its two declarations and the
summary "Computes a percentile discrete aggregate." [XML:PercentileDiscrete]. QWG, INT, ING, BP,
UDA, HA, TRILL14 and CEDR07 do not contain "percentile", "quantile" or "median" (searched). So
the rules below fix what enters the computation and when there is an output. The value itself
(A1), the scale and range of `percentile` (A2) and the default order (A3) are open, and so is
every difference from the continuous form except the name (R12, A9). The owner has since decided A1
and A2, and the arithmetic of A1, by convention (C1 to C3, under "Conventions (decided by the
owner)" below); no source decides them.

## Signature

From `XML:PercentileDiscrete`. Both carry the summary quoted above and nothing else.

**D1**

```csharp
public IAggregate<TSource, SortedMultiSet<double>, double> PercentileDiscrete( double percentile, Expression<Func<TSource, double>> selector)
```

**D2**

```csharp
public IAggregate<TSource, SortedMultiSet<double>, double> PercentileDiscrete( Expression<Comparison<double>> comparer, double percentile, Expression<Func<TSource, double>> selector)
```

Both are methods of `Window<TKey, TSource>`, used as
`source.Aggregate(w => w.PercentileDiscrete(percentile, selector))`. (inferred: the XML locates
both in `Windows/Window.cs`, and the argument of `Aggregate` has that type: "The type of both a
and b above are Research.Trill.Window<TKey, TSource>", UDA p.4.) The XML declares no stream
operator `source.PercentileDiscrete(...)`, no overload whose selector is nullable, and no
overload of its own on `FilteredWindow` (A5).

## Parameters

- `percentile`: a `double`. No source gives its meaning, its scale or its permitted values (A2).
- `selector`: maps a payload to a `double`. The type is not nullable. [XML:PercentileDiscrete]
- `comparer` (D2): an expression of type `Comparison<double>`: it takes two `double` values and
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
`selector(p)` over the elements `p` of `S_k(t)`.

- **R1.** For every key `k` and time `t` at which `S_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element, a `double`. An aggregate is "a reducing operation performed
  on snapshots in time", and `Aggregate` "Applies an aggregate to snapshot windows on the input
  stream." Its value: R2, A1. This is stated for the aggregate taken on the unfiltered window
  `w` and for a `percentile` that is permitted: a filtered window, `w.Where(p)`, is A5, and a
  `percentile` outside the permitted range is A2. [XML:PercentileDiscrete; XML:Aggregate;
  UDA p.1; model M9, M14; `Aggregate.md` R1, R5]
- **R2.** That value depends only on `V_k(t)`, on `percentile` and, in D2, on `comparer`. It does
  not depend on the key, on the events' times, or on earlier snapshots. (inferred from R1's
  sources and model M9. It is stated for a `selector` that is a pure function and a `comparer`
  that calls only identical values equal; otherwise A4, A8.) [UDA p.1; model M9]
- **R3.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty. (inferred, as
  `Count.md` R2: the aggregate operator outputs only "start-edges for the non-empty aggregates in
  HeldAggregates".) [TRILL14 p.7; INT p.13; `Aggregate.md` R4]
- **R4.** Each event contributes `selector(p)` once, and equal values are separate elements of
  `V_k(t)`. The declared state type is `SortedMultiSet<double>`, which "Represents an ordered
  mathematical bag, where elements can be added more than once and returned in sort order."
  (inferred from that type and from updates "in response to an event entering or leaving the
  synopsis".) [XML:PercentileDiscrete; XML:SortedMultiSet; UDA p.2; model M11]
- **R5.** An event `[Vs, Ve)` contributes at `t` exactly when `Vs <= t < Ve`. Where one event
  ends and another starts at the same time, only the one starting contributes at that time.
  [model M2, M7; `Count.md` R4]
- **R6.** The computation takes the values of `V_k(t)` in sort order. In D2 the order is the one
  `comparer` defines. In D1 no order is stated (A3). (inferred from "returned in sort order" in
  the state type's summary, and from the parameter's name and type.)
  [XML:SortedMultiSet; XML:PercentileDiscrete]
- **R7.** For a key `k`, the output value can change only at a time that is the start or the end
  of one of `k`'s input events: "an aggregate can only change its output value in response to a
  change in the input synopsis". [UDA p.1; model M8]
- **R8.** Snapshot-equivalent inputs give snapshot-equivalent outputs, under R2's conditions.
  (inferred from R2.) [CEDR07 p.10 Def. 11; model M25]
- **R9.** No null value enters `V_k(t)`: the selector's result type is `double`. The result type
  is `double` too, so the output is never null. (inferred from the declared types.) A null
  payload: model M31. [XML:PercentileDiscrete]
- **R10.** `percentile` and `comparer` are fixed by the call: the same for every key and every
  snapshot. (inferred: they are arguments of the method that builds the aggregate, not of
  `selector`.) [XML:PercentileDiscrete]
- **R11.** The XML declares no stream operator of this name (Signature). The aggregate is an
  `IAggregate` value built from a window, so it can be given to any operator whose parameter is
  a function from a window to an aggregate: `Aggregate`, and also `GroupAggregate` ("A function
  from a window to an aggregate object.") and `Pivot` (whose `aggregate` parameter has the type
  `Func<Window<CompoundGroupKey<TKey, TGroupKey>, TValue>, IAggregate<TValue, TState, TAggValue>>`).
  In `Aggregate`: alone, its value is the operator's output payload; with other aggregates, it
  is one argument of the merger (`Aggregate.md` R1 to R3); timing is `Aggregate.md` R8. Its use
  in `GroupAggregate` and `Pivot` is not defined in this file.
  [XML:PercentileDiscrete; XML:Aggregate; XML:GroupAggregate; XML:Pivot; UDA p.4]
- **R12.** (Difference from the continuous form.) The sources state exactly two differences: the
  member's name, and the word in the summary, "Computes a percentile discrete aggregate." against
  "Computes a percentile continuous aggregate." Everything else declared is the same: the
  parameter lists, the selector's type `double`, the state type `SortedMultiSet<double>` and the
  result type `double`. So R1 to R11 here are R1 to R11 of `PercentileContinuous.md`, and no
  source states a case in which the two give different values, or one in which they give the
  same. [XML:PercentileDiscrete; XML:PercentileContinuous]

## Event form

As `Aggregate.md` Event form: for each key, output events with non-overlapping lifetimes that
together cover the times at which `S_k(t)` is not empty. Whether a new event begins when the
snapshot changes and the value does not, and interval or edge pair, are `Count.md` A1 and A2.

## Edge cases

- **Empty input; punctuation only.** No output data events (R3). Punctuations: model MA4.
- **Simultaneous timestamps.** Events starting at `t` enter `V_k(t)` together; one output value
  for each key (R1).
- **Intervals touching at a boundary.** For `[a, b)` and `[b, c)` of one key, `V_k(b)` holds only
  the second event's value (R5). One output event or two when the value is the same: `Count.md`
  A1.
- **A single event.** One output element throughout `[Vs, Ve)`, none elsewhere (R1, R3). The
  rules do not give its value; under readings (a) and (b) of A1, with `percentile` inside the
  range of A2, it is `selector(p)`.
- **A snapshot whose events all end.** The output ends there; nothing follows (R3).
- **Equal values.** Each is counted (R4).
- **Extreme `percentile`.** The lowest and highest permitted values, and any value outside
  them, are A2. The rules do not say.
- **NaN and infinite values.** A3.

## Ambiguities

In A1, `x_1, ..., x_n` are the values of `V_k(t)` in the order of R6, and `q` is `percentile` as
a fraction of 1 (A2).

- **A1. The value.** No source defines it. Reading (a): the first value in the order whose
  position share reaches `q`: `x_i` with `i` the smallest whole number such that `i / n >= q`,
  and `x_1` when `q` is 0. Reading (b): the value at position `1 + q(n - 1)` rounded to a whole
  number: to the nearest (and then how a half rounds), down, or up. Reading (c): another rule.
  The only support for any reading is the word "discrete" in the name and summary; no source
  names another system as the model.
  **Decided by convention C1 (the owner, 2026-11-23): reading (a).** Its arithmetic: C3.
- **A2. `percentile`: scale and range.** Reading (a): a fraction, 0 to 1. Reading (b): a
  percentage, 0 to 100. Reading (c): another scale or range; (a) and (b) are examples, and the
  sources exclude no other. Outside the range, at any scale, and for NaN: an error when the
  query is built, an error when it runs, the nearest end value, or an unspecified value. Whether
  the end values themselves are permitted is open too. The sources give only the declaration
  `double percentile`, with no description. [XML:PercentileDiscrete]
  **Decided by convention C2 (the owner, 2026-11-23): reading (a), a fraction from 0 to 1, both ends
  permitted.** Below 0, above 1 and NaN stay open (C2).
- **A3. The order without a comparer (D1).** Reading (a): ascending numeric order. Reading (b):
  another fixed order. Where NaN sorts, and whether `-0.0` and `0.0` are equal, is not stated
  under either. No source says.
- **A4. Comparers.** Not covered by any source: a comparer that is not a consistent total order,
  and one that calls two different values equal (which of them then stands in `V_k(t)` and can
  be returned, and whether both are counted).
- **A5. A filtered window.** `w.Where(p).PercentileDiscrete(...)` is available because
  `FilteredWindow<TKey, TSource> : Window<TKey, TSource>`. For a snapshot that holds rows of
  which none passes `p`: no output, or one output over no values. These are the readings of
  `Where.md` A4. The result type cannot hold null, and the declared state type is not the
  `NullOutputWrapper<TState>` of the null-output helpers. No source gives a value over no
  values. [XML:FilteredWindow; XML:MakeOutputNullableAndOutputNullWhenEmpty]
- **A6. Is the result always a member of `V_k(t)`?** Under A1 (a) and (b) it is, and under A1
  (a) and (b) of `PercentileContinuous.md` the continuous result need not be. That is what the
  two names suggest. No source states it.
- **A7. Event form.** `Count.md` A1 and A2.
- **A8. The selector.** As `Sum.md` A8: how often it is evaluated, and one that throws or is not
  pure, are not covered.
- **A9. Where the two forms agree.** Whether they give the same value when `V_k(t)` has one
  element, when all its values are equal, or at the ends of the range of `percentile`, depends
  on A1 and A2 of both files. No source says.

## Conventions (decided by the owner)

Each entry is a rule that no allowed source settles. Decided by the owner; the readings it set aside
are kept in the ambiguity it resolves, so that a later source can reopen them. All three are
**TWO-FAMILY**: the panel that raised them had two model families. An expectation fixed under a
convention is a consistency check (PROCESS.md Step 5c). If upstream and fork master both differ
from a convention, in every mode and consistently across this operator's scenarios, that is a
CONVENTION-MISMATCH for the owner, and no verdict rests on the convention until he rules again.

- **C1. The value (A1): reading (a).** Decided by the owner, 2026-11-23 10:12 PST. The value is `x_i`
  with `i` the smallest whole number from 1 to `n` such that `i / n >= q`; when `q` is 0 that is
  `x_1`. No allowed source defines the value. External anchor, admitted by the owner: the SQL
  definition of `PERCENTILE_DISC`. Oracle Database 19c: "For a given percentile value P,
  PERCENTILE_DISC sorts the values of the expression in the ORDER BY clause and returns the value
  with the smallest CUME_DIST value (with respect to the same sort specification) that is greater
  than or equal to P." Its `CUME_DIST` of a row r is "the number of rows with values lower than or
  equal to the value of r, divided by the number of rows being evaluated". T-SQL says the same of
  `PERCENTILE_DISC`. PostgreSQL says "the first value within the ordered set of aggregated argument
  values whose position in the ordering equals or exceeds the specified fraction." (Each quote
  VERIFIED against the published page by `[withheld: tools/check_quotes.py]`;
  `[withheld: reviews/conventions/sql-percentile-anchor.result.jsonl]`.) The SQL rule and C1 give the same
  value, ties included: the value at the smallest `i` with `i / n >= q` has a cumulative share of
  at least `i / n`, and every smaller value's share is below `q`. SQL is not a source for Trill,
  so this is an anchor, not a citation. Set aside (A1): (b) and (c).
- **C2. The scale of `percentile` (A2): reading (a), a fraction from 0 to 1, both ends
  permitted.** Decided by the owner, 2026-11-23. Anchor: Oracle, "must evaluate to a numeric value
  between 0 and 1"; T-SQL, "The value must range between 0.0 and 1.0."; PostgreSQL, "the fraction
  value must be between 0 and 1; an error is thrown if not." Not decided: `q` below 0, above 1,
  and NaN. What Trill does there is measured and reported under API CONTRACT as POLICY, and no
  expectation is fixed for those values. Set aside (A2): (b) and (c).
- **C3. The arithmetic of C1's comparison: reading (a).** This point is not listed among the
  ambiguities; the reference models found it. Decided by the owner, 2026-11-23. `q` is taken as the
  shortest decimal that round-trips to the given `double` (for the `double` written 0.07, the
  decimal 0.07, not the double's exact binary value), and `i / n >= q` is then decided in exact
  rational arithmetic. "Double arithmetic" is not one reading: `i / n >= q` and `i >= q * n`,
  each evaluated in `double`, can differ (for `q` = 0.28 and `n` = 25, the first gives `i` = 7 and
  the second 8, since `0.28 * 25` in `double` is 7.000000000000001). Set aside: (b) the comparison
  in `double`, in either form; (c) the exact fraction `i / n` against the exact binary value of
  the `double` (for `q` = 0.07 and `n` = 100, reading (a) gives `i` = 7 and (c) gives 8).

## Sources consulted

- `XML:PercentileDiscrete`, `XML:PercentileContinuous`, `XML:Aggregate`, `XML:Window`,
  `XML:FilteredWindow`, `XML:SortedMultiSet` and its members (`XML:Add`, `XML:Remove`,
  `XML:First`, `XML:Last`, `XML:GetEnumerable`, `XML:TotalCount`, `XML:UniqueCount`, `XML:key`),
  `XML:IAggregate`, `XML:Max`, `XML:Min`, `XML:MakeOutputNullableAndOutputNullWhenEmpty`,
  `XML:OutputDefaultWhenEmpty`, `XML:NullOutputWrapper`. A search of every file in the XML folder
  for "percentile" finds only the two percentile files. At the fold, in the v3 extract:
  `XML:GroupAggregate`, `XML:Pivot`.
- UDA p.1-7 (whole note). TRILL14 p.6-7. INT p.12-13. QWG p.16-18, p.21-22. All eight text
  sources searched for "percentile", "quantile", "median".
- `_temporal-model.md`, `Count.md`, `Sum.md`, `Where.md`.
