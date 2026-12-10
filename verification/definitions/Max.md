# Max

Builds on `_temporal-model.md` (`M7` and the like), `Count.md`, `Sum.md`, `Aggregate.md` and
`Min.md`. `(inferred from ...)` marks a rule that the cited text implies but does not state. The
sources give seven declarations with one-sentence summaries and no documented parameter, one
query with its result (QWG p.21-22), one call inside `Aggregate` (UDA p.4) and one remark
(TRILL14 p.7). How Max differs from Min: R13.

## Signature

From `XML:Max`. Four stream operators, **X1** to **X4** in this order:

```csharp
public static IStreamable<TKey, TPayload> Max<TKey, TPayload>( this IStreamable<TKey, TPayload> source)
public static IStreamable<TKey, T> Max<TKey, TPayload, T>( this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, T>> selector)
public static IStreamable<TKey, TPayload> Max<TKey, TPayload>( this IStreamable<TKey, TPayload> source, Expression<Comparison<TPayload>> comparer)
public static IStreamable<TKey, T> Max<TKey, TPayload, T>( this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, T>> selector, Expression<Comparison<T>> comparer)
```

and three aggregates, **X5** to **X7**, methods of `Window<TKey, TSource>` (inferred as in
`Sum.md`: UDA p.4), used inside `Aggregate`:

```csharp
public IAggregate<TSource, MinMaxState<TValue>, TValue> Max<TValue>(Expression<Func<TSource, TValue>> selector)
public IAggregate<TSource, MinMaxState<TValue>, TValue> Max<TValue>(Expression<Func<TSource, TValue>> selector, IComparerExpression<TValue> comparer)
public IAggregate<TSource, MinMaxState<TValue>, TValue> Max<TValue>(Expression<Func<TSource, TValue>> selector, Expression<Comparison<TValue>> comparer)
```

Summary of X1, X2, X3 and X5: "Computes a time-sensitive maximum aggregate using snapshot
semantics." Of X4, X6 and X7: the same, ending "with the provided ordering comparer." (X3 takes
a comparer but has the first summary.)

## Parameters

- `selector` (X2, X4 to X7): maps a payload to the value compared, an "expression that
  specifies which field to perform the Max over" (UDA p.4). In X1 and X3 the value compared is
  the whole payload.
- `comparer` (X3, X4, X7): an `Expression<Comparison<...>>`, read as in `PercentileDiscrete.md`
  Parameters: negative when the first argument sorts before the second, zero when the two are
  equal in the order, positive when it sorts after (A2). In X6 it is an
  `IComparerExpression<TValue>`, whose `GetCompareExpr()` returns an `Expression<Comparison<T>>`:
  X6 wraps the form X7 takes. [XML:IComparerExpression; XML:GetCompareExpr]
- Both are fixed by the call and receive payloads or values only, not the key or the events'
  times (inferred from their types). There is no window parameter (`Count.md` Parameters).

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Conventions (decided by the owner)

A rule that no allowed source settles (A1). An expectation fixed under it is a consistency check
(PROCESS.md Step 5c).

- **C1. Ties.** Decided by the owner, 2026-11-23 16:42, in his words: "Where several payloads are
  equal under the comparer, which of them is the result is UNSPECIFIED by the model, since a
  snapshot carries no arrival order; the expectation is the set of tied payloads." For the rules
  (R4): where the greatest values of a snapshot are several different values that the order
  calls equal, the result at that snapshot is one of them, and which one is not defined. The
  expectation there is the set of those values; an output agrees with it when its value is a
  member. With a selector the things compared are the selected values, and C1 is read of those.
  Set aside: readings (b) to (d) of A1.

## Rules

`S_k(t)` is the input snapshot of key `k` at time `t` (model M7). `v(p)` is `p` in X1 and X3, and
`selector(p)` in the others. `V_k(t)` is the multiset of the non-null `v(p)` over the elements
`p` of `S_k(t)` (R8). The null test is stated for `v(p)`; where `v(p)` is `selector(p)`, whether
a null `p` is left out, also when `selector(p)` is not null, is open (R8, A5). `a < b`: the
order puts `a` strictly before `b`.

- **R1.** For every key `k` and time `t` at which `S_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element: Max is computed "using snapshot semantics", and an
  aggregate is "a reducing operation performed on snapshots in time". Stated for the unfiltered
  window (A6). [XML:Max; UDA p.1; model M9, M14; `Aggregate.md` R1, R5]
- **R2.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty. (inferred, as
  `Count.md` R2: the operator outputs "start-edges for the non-empty aggregates in
  HeldAggregates".) [TRILL14 p.7; INT p.13; `Aggregate.md` R4]
- **R3.** When `V_k(t)` is not empty, that element's payload is a greatest member of `V_k(t)`: a
  member `m` such that no member `x` has `m < x`. In X3, X4, X6 and X7 the order is the
  comparer's: `m < x` when `comparer(m, x)` is negative. In X1, X2 and X5 the order is not stated
  (A3). The guide's query is to "compute the maximum total consumed CPU for each 3600 tick
  period per process", by `.Max((l, r) => l.TotalTime.CompareTo(r.TotalTime))` (X3), and its
  Figure 55 names one process for each period. (inferred from "maximum aggregate", "with the
  provided ordering comparer" and that query. Derived here, not printed by the guide: by Figures
  53 and 54 the totals compared are 3360, 240, 1800 and 1800 in the first period and 3600, 1800
  and 1800 in the second, and Figure 55 shows 3360 and 3600, the member the comparer puts last.)
  **Depends on A2:** which member is greatest under a comparer rests on the comparer's sign
  convention, which no source states and A2 leaves open; the guide's query fixes one case, and
  that only given what `CompareTo` returns. R3 holds under the convention read in Parameters;
  under the opposite one the same comparer would make the member at the other end the greatest.
  Stated for a comparer that is a consistent total preorder (A2). `V_k(t)` empty: A5.
  [XML:Max; QWG p.21-22]
- **R4.** (Ties.) Where all greatest members are value-equal, the payload is that value. Where
  several different members are greatest, it is one of them; which is not defined. [R3; C1]
- **R5.** The output has the key of the events compared. Its payload has type `TPayload` in X1
  and X3, a whole input payload: the guide's query reads "ProcessName = payload.Name" from the
  result of X3. In the others it has type `T` or `TValue`: the selected value, not the payload
  it was selected from. (inferred from the declared types.) [XML:Max; QWG p.22; model M12, M14]
- **R6.** Each event contributes `v(p)` once, and equal values are separate members: a greatest
  value stays until every event that carries it has ended. (inferred: the state holds "A sorted
  multiset of all values currently in state.") [XML:savedValues; model M11;
  `_temporal-model.md` C2]
- **R7.** An event `[Vs, Ve)` contributes at `t` exactly when `Vs <= t < Ve`; where one event
  ends and another starts at the same time, only the one starting does. [model M2, M7]
- **R8.** (Nulls.) Stated for the selected value `v(p)`: a null `v(p)` is not a member of
  `V_k(t)`. Max is one of the "built-in
  aggregates (i.e., Count, Sum, Average, Max, Min, TopK)", whose semantics "is to ignore null
  values", Count being the "one exception". A non-empty snapshot whose values are all null still
  has one output element: such an aggregate "must also be prepared to return a value". Its
  payload is A5. (that the value tested is `v(p)` is inferred from the selector's description in
  Parameters; A5.) In X2 and X4 to X7, where `v(p)` is `selector(p)`, this rule does not say
  whether a null payload `p` is skipped, nor whether a null `p` whose `selector(p)` is not null
  contributes that value: both are the open question of A5. UDA p.6 speaks of "null values"
  and "null inputs" without saying whether the payload or the selected value is meant.
  `SkipNulls` "will not call accumulate and deaccumulate on null values", and `Wrap` gives "a
  new aggregate where all input values will go through the transform function before calling the
  underlying aggregate"; neither text says that Max uses the helper, or in which order.
  `XML:Max` says nothing of nulls.
  [UDA p.1, p.4, p.5-6; XML:SkipNulls; XML:Wrap; `Sum.md` R15; model M31]
- **R9.** For a key `k`, the output value can change only at the start or the end of one of
  `k`'s input events: "an aggregate can only change its output value in response to a change in
  the input synopsis". So a value chosen under C1 holds until `k`'s snapshot next changes.
  [UDA p.1; model M8]
- **R10.** Where no tie of R4 arises, snapshot-equivalent inputs give snapshot-equivalent
  outputs; with a tie, each output is a member of the same tied set. CEDR07 names "max, min, and
  avg. These operators all follow view update" semantics. [CEDR07 p.10; model M9, M25]
- **R11.** X2 gives the output of `source.Aggregate(w => w.Max(selector))` (X5), and X4 that of
  X7; X6 takes the same comparer wrapped. X1 and X3 have no declared counterpart on `Window`.
  (inferred from the identical summaries and result types.) With other aggregates, as in
  `input.Aggregate(a => a.Max(v => v.Field1), b => b.Count()`, on a grouped stream and inside
  `GroupApply`: `Aggregate.md` R2, R3, R12. [XML:Max; XML:Aggregate; UDA p.4]
- **R12.** Timing is `Aggregate.md` R8 (`Count.md` R11, R13). [TRILL14 p.7; INT p.13; model M32]
- **R13.** (Difference from Min.) The declarations differ only in the member's name, and the
  summaries only in the word "maximum" for "minimum"; parameter lists, state type and result
  types are the same. R3 and R4 take the greatest member where `Min.md` R3 and R4 take the
  least. Every other rule, C1, and A1 to A6 are those of `Min.md` with the names changed. So for
  one order, where all members of `V_k(t)` are equal in it, Max and Min have the same set of
  permitted results. Only Max has an example in the sources (R3, R5, R11).
  [XML:Max; XML:Min; XML:MinMaxState]

## Event form

As `Aggregate.md` Event form: for each key, output events with non-overlapping lifetimes that
together cover the times at which `S_k(t)` is not empty. Whether a new event begins when the
snapshot changes and the maximum does not (an event that is not greatest starts or ends) is
`Count.md` A1; interval or edge pair is `Count.md` A2. Across a change that leaves a tie in
place, whether the output keeps its member is not defined (C1).

## Edge cases

- **Empty input; punctuation only.** No output data events (R2). Punctuations: model MA4.
- **Simultaneous timestamps.** Events starting at `t` are compared together: one value for each
  key (R1).
- **Intervals touching at a boundary.** For `[a, b)` and `[b, c)` of one key, the maximum at `b`
  is the second event's value (R7).
- **A single event** with a non-null value: that value throughout `[Vs, Ve)`, nothing elsewhere.
- **A snapshot whose events all end.** The output ends there; nothing follows (R2). When only
  the greatest event ends, the value becomes the greatest of what remains (R3, R6).
- **No event ends.** The value at `t` is a greatest of all values started up to `t` (R3, R7):
  on a stream of start edges only, "a MAX operator can maintain just a single piece of state",
  "the maximum value seen up to now" (TRILL14 p.7).
- **Ties.** Value-equal greatest members: that value. Different ones: one of them (R4, C1).

## Ambiguities

- **A1. Which of several different values, equal in the order, is the result.** Reading (a): any
  of those in the snapshot, unspecified. (b): the one that arrived first. (c): the one that
  arrived last. (d): the value the state keeps for the group, which no source says is still in
  the snapshot. `XML:Max` does not speak of equal values, and the guide's query has no tie at
  the maximum (R3). The state's bag reports "the number of unique elements" apart from its total
  (`XML:UniqueCount`), and `XML:currentValue` is "The current value if the aggregate were to be
  computed immediately."; neither names the payload.
  **Decided by convention C1 (the owner, 2026-11-23 16:42): reading (a).**
- **A2. Comparers.** No Trill source states the sign convention of `comparer`. The guide's query
  (R3) fixes one case: with a comparer written `l.TotalTime.CompareTo(r.TotalTime)`, Max gives
  the greatest `TotalTime`. What `CompareTo` returns is not stated by a Trill source. A comparer
  that is not a consistent total preorder is not covered.
- **A3. The order without a comparer (X1, X2, X5).** Reading (a): the type's own default order,
  ascending. (b): a comparer the type supplies ("For a schema-level comparer, implement the
  interface IComparerExpression."). (c): in X1, the stream's `PayloadComparer` property. (d):
  another order. No source says which Max consults, what happens for a type with no order (in
  X1, the whole payload), or where NaN sorts. [XML:PayloadComparer]
- **A4. The selector.** As `Sum.md` A8.
- **A5. Nulls.** The payload for a non-empty snapshot whose values are all null: (a) null; (b)
  another value. An error is not a reading: R1 and R8 give that snapshot one output element,
  since an aggregate that ignores nulls "must also be prepared to return a value for cases where
  a snapshot consists of only null values" (UDA p.6). Which value is open: the declared state is
  `MinMaxState<TValue>`, not the `NullOutputWrapper<TState>` of the null-output helpers, and no
  source gives Max's result over no values. Also open: whether the null test is on `v(p)` (R8),
  on the payload, or on both. [XML:Max; XML:MakeOutputNullableAndOutputNullWhenEmpty; UDA p.6]
- **A6. A filtered window.** `w.Where(p).Max(...)` is available because
  `FilteredWindow<TKey, TSource> : Window<TKey, TSource>`. For a non-empty snapshot of which no
  row passes `p`: no output, or one output with the payload of A5 (`Where.md` A4).
  [XML:FilteredWindow]

## Sources consulted

- `XML:Max`, `XML:Min`, `XML:MinMaxState`, `XML:savedValues`, `XML:currentValue`,
  `XML:currentTimestamp`, `XML:IComparerExpression`, `XML:GetCompareExpr`, `XML:PayloadComparer`,
  `XML:SortedMultiSet`, `XML:UniqueCount`, `XML:Window`, `XML:FilteredWindow`, `XML:SkipNulls`,
  `XML:MakeOutputNullableAndOutputNullWhenEmpty`, `XML:OutputDefaultWhenEmpty`,
  `XML:NullOutputWrapper`, `XML:Wrap`. The folder searched for "MinMaxState" and
  "ComparerExpression".
- UDA p.1-7. QWG p.16-22. TRILL14 p.6-7. INT p.13. CEDR07 p.10. All eight text sources searched
  for "min", "max", "comparer", "CompareTo".
- `_temporal-model.md`, `Count.md`, `Sum.md`, `Aggregate.md`, `PercentileDiscrete.md`,
  `TopK.md`, `RULINGS.md`, `Min.md`.
