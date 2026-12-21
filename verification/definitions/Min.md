# Min

Builds on `_temporal-model.md` (`M7` and the like), `Count.md`, `Sum.md` and `Aggregate.md`.
`(inferred from ...)` marks a rule that the cited text implies but does not state. The sources
give seven declarations with one-sentence summaries; no parameter is documented, and no source
shows a Min query or its result.

## Signature

From `XML:Min`. Four stream operators, **N1** to **N4** in this order:

```csharp
public static IStreamable<TKey, TPayload> Min<TKey, TPayload>( this IStreamable<TKey, TPayload> source)
public static IStreamable<TKey, T> Min<TKey, TPayload, T>( this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, T>> selector)
public static IStreamable<TKey, TPayload> Min<TKey, TPayload>( this IStreamable<TKey, TPayload> source, Expression<Comparison<TPayload>> comparer)
public static IStreamable<TKey, T> Min<TKey, TPayload, T>( this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, T>> selector, Expression<Comparison<T>> comparer)
```

and three aggregates, **N5** to **N7**, methods of `Window<TKey, TSource>` (inferred as in
`Sum.md`: UDA p.4), used inside `Aggregate`:

```csharp
public IAggregate<TSource, MinMaxState<TValue>, TValue> Min<TValue>(Expression<Func<TSource, TValue>> selector)
public IAggregate<TSource, MinMaxState<TValue>, TValue> Min<TValue>( Expression<Func<TSource, TValue>> selector, IComparerExpression<TValue> comparer)
public IAggregate<TSource, MinMaxState<TValue>, TValue> Min<TValue>(Expression<Func<TSource, TValue>> selector, Expression<Comparison<TValue>> comparer)
```

Summary of N1, N2, N3 and N5: "Computes a time-sensitive minimum aggregate using snapshot
semantics." Of N4, N6 and N7: the same, ending "with the provided ordering comparer." (N3 takes
a comparer but has the first summary.)

## Parameters

- `selector` (N2, N4 to N7): maps a payload to the value compared: a selector expression
  "specifies a function that maps the data type of the payload" to "the data type expected at
  the input of the aggregate" (UDA p.5). In N1 and N3 the value compared is the whole payload
  (R5, from the declared types).
- `comparer` (N3, N4, N7): an `Expression<Comparison<...>>`, read as in `PercentileDiscrete.md`
  Parameters: negative when the first argument sorts before the second, zero when the two are
  equal in the order, positive when it sorts after. No Trill source states this (A2). In N6 it is
  an `IComparerExpression<TValue>`, "A wrapper interface for an expression to compare two values
  of the given type.", whose `GetCompareExpr()` returns an `Expression<Comparison<T>>`: N6 wraps
  the form N7 takes. [XML:IComparerExpression; XML:GetCompareExpr]
- Both are fixed by the call and receive payloads or values only, not the key or the events'
  times (inferred from their types). There is no window parameter: none of the seven
  declarations has one (Signature), as for Count (`Count.md` Parameters). [XML:Min]

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Conventions (decided by the owner)

Each entry is a rule that no allowed source settles (C1, for A1), or a pointer to one (RG52,
RG68, RG83). An expectation fixed under any of them is a consistency check (PROCESS.md Step
5c). (Added by ruling of 2026-12-11: a second convention, RG52, entered after C1 as a pointer to
where its wording lives.) (The first sentence in place of "A rule that no allowed source settles
(A1).", and "any of them" in place of "it", at the pin after pin as by the advisor's
adjudication of 2026-12-20 13:58 under the owner's word of 2026-12-18 18:38: the opening was
written for C1 alone, and the section holds four entries. The note of 2026-12-11 counts the
entries as they then stood.)

- **C1. Ties.** Decided by the owner, 2026-11-23 16:42, in his words: "Where several payloads are
  equal under the comparer, which of them is the result is UNSPECIFIED by the model, since a
  snapshot carries no arrival order; the expectation is the set of tied payloads." For the rules
  (R4): where the least values of a snapshot are several different values that the order calls
  equal, the result at that snapshot is one of them, and which one is not defined. The
  expectation there is the set of those values; an output agrees with it when its value is a
  member. With a selector the things compared are the selected values, and C1 is read of those.
  Set aside: readings (b) to (d) of A1.
- **Convention RG52. For a value of type `int` or `long`, with no comparer supplied, Min uses
  ascending numeric order (A3: N1, N2 and N5, where the value compared is of type `int` or
  `long`). Added by ruling of 2026-12-11.** A pointer, not a restatement: the wording is in
  `RULINGS.md` RG52 (heading, and Decides, items 1 and 2), and it stays there; the point it
  answers is A3, and R3 points to it. Ruled by the owner, 2026-12-11 (his ruling of 23:12, item
  1b), and a CONVENTION by that ruling, which is its ground (RG52, Basis). A3 stays open for
  every other type, `double` and NaN among them, and where a comparer is set on the stream
  (RG52, heading and Does not decide). [`RULINGS.md` RG52]
- **Convention RG68. A value chosen under C1 may change at a time that is the start or the end
  of one of `k`'s input events, and at no other time. Added by ruling of 2026-12-17.** A pointer,
  not a restatement: the wording is in `RULINGS.md` RG68 (heading, and Decides, item 1), and it
  stays there; R9 points to it. A CONVENTION by the owner's ruling of 2026-12-16 17:19, not DERIVED. Over
  a filtered window, the start or the end of a rejected row is not decided. [`RULINGS.md` RG68]
- **Convention RG83, ruled by the owner on 2026-12-20 (08:40).** A pointer, not a restatement: the
  wording is in A6 and in `RULINGS.md` RG83, and it stays there. (Added at pin as by the advisor's
  adjudication of 2026-12-20 10:02 under the owner's word of 2026-12-18 18:38, as `RULINGS.md` RG35
  asks.)

## Rules

`S_k(t)` is the input snapshot of key `k` at time `t` (model M7). `v(p)` is `p` in N1 and N3, and
`selector(p)` in the others. `V_k(t)` is the multiset of the non-null `v(p)` over the elements
`p` of `S_k(t)` (R8). The null test is stated for `v(p)`; where `v(p)` is `selector(p)`, whether
a null `p` is left out, also when `selector(p)` is not null, is open (R8, A5). `a < b`: the
order puts `a` strictly before `b`.

For `w.Where(p)` in a G1 call (`Aggregate.md`), at a key and a time at which at least one row of
the key's snapshot passes `p`, the result is what R3 gives when it is taken over the rows that
pass `p` alone (inferred from `Where.md` R9). Where at least one row that passes `p` has a payload
and a `v(p)` that are not null, the output snapshot for that key at that time has exactly one
element (inferred from the sentence before, with R3). A snapshot of which no row passes `p`, or of
which every row that passes has a null `v(p)`: A6. A row that passes with a null payload and a
`selector(p)` that is not null: R8, A5. (The sentence "the result is what R3 gives …" and the
pointer "A snapshot of which no row passes `p`: A6." added by the advisor's adjudication of
2026-12-19 15:01 under the owner's word of 2026-12-18 18:38, on QH: three blind readers of two
families, each alone and each with its plant caught, found it established, as strong as `Where.md`
R9, an inferred rule, and no stronger.)
(The sentence "Where at least one row that passes `p` has a `v(p)` that is not null, …" added, and
"A snapshot of which no row passes `p`: A6." made "A snapshot of which no row passes `p`, or of
which every row that passes has a null `v(p)`: A6.", by the advisor's adjudications of 2026-12-19
17:39 and 17:58 under the owner's word of 2026-12-18 18:38, on QL: three blind readers of two
families, each alone and each with its plant caught, found it established. The words "a
payload and", with "is" made "are", and the pointer "A row that passes with a null payload and a
`selector(p)` that is not null: R8, A5.", added in round 1's fold by the advisor's adjudication of
2026-12-19 19:03 under the same word: two readers of that round found the sentence as it then read
not upheld where the passing row's payload is null.)
(The note on QL before this one, and the 15:01 note before that, reworded in round 2's fold of pin
am by the advisor's adjudication of 2026-12-19 19:20, and the QL note's opening and its "found it
established" by the advisor's adjudication of 2026-12-19 21:14, each under the owner's word of
2026-12-18 18:38. The 15:01 note read "and the pointer after it added by". The QL note read "found
the sentence established without its words "a payload and". Those words, and the pointer" and "found
the sentence without them not upheld"; until 21:14 it opened "(The sentence "Where at least one row
that passes `p` has a payload and a `v(p)` that are not null, …" added", and its "found it
established" read "found the sentence established as it then read, "Where at least one row that
passes `p` has a `v(p)` that is not null, …"". This note's opening, "(This note and the 15:01 note
before it reworded in round 2's fold", made "(The note on QL before this one, and the 15:01 note
before that, reworded in round 2's fold of pin am", and its "this note's opening" and "This note
read" made "the QL note's opening" and "The QL note read", by the advisor's adjudication of
2026-12-19 21:54 under the owner's word of 2026-12-18 18:38. The sentence before this one was
written in the round 2 fold of the pin after am by the advisor's adjudication of 2026-12-19 22:19
under the same word; it read: "This note's own "This note" and "it" made "the QL note" by the
advisor's adjudication of 2026-12-19 21:54.")

- **R1.** For every key `k` and time `t` at which `S_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element: Min is computed "using snapshot semantics", and an
  aggregate is "a reducing operation performed on snapshots in time". Stated for the unfiltered
  window (a filtered window: the opening of the Rules, A6). (The words "a filtered window: the
  opening of the Rules," added at the pin after pin as by the advisor's adjudication of 2026-12-20
  12:42 under the owner's word of 2026-12-18 18:38, as R8 words it.) [XML:Min; UDA p.1; model M9,
  M14; `Aggregate.md` R1, R5]
- **R2.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty. (inferred, as
  `Count.md` R2: the operator outputs "start-edges for the non-empty aggregates in
  HeldAggregates".) [TRILL14 p.7; INT p.13; `Aggregate.md` R4]
- **R3.** When `V_k(t)` is not empty, that element's payload is a least member of `V_k(t)`: a
  member `m` such that no member `x` has `x < m`. In N3, N4, N6 and N7 the order is the
  comparer's: `x < m` when `comparer(x, m)` is negative. In N1, N2 and N5 the order is not stated
  (A3; added by ruling of 2026-12-11: for a value of type `int` or `long` with no comparer
  supplied, A3 is answered by convention RG52, ascending numeric order, a pointer to `RULINGS.md`
  RG52). (inferred from "minimum aggregate" and "with the provided ordering comparer"; that the
  minimum is the end the comparer puts first is inferred from the word, and from the other end
  being the maximum in the guide's one `Max` query, `Max.md` R3.) **Depends on A2:** which
  member is least under a comparer rests on the comparer's sign convention, which no source
  states and A2 leaves open. R3 holds under the convention read in Parameters; under the
  opposite one the same comparer would make the member at the other end the least. Stated for a
  comparer that is a consistent total preorder (A2). `V_k(t)` empty: A5. [XML:Min; QWG p.21-22]
- **R4.** (Ties.) Where all least members are value-equal, the payload is that value. Where
  several different members are least, it is one of them; which is not defined. [R3; C1]
- **R5.** The output has the key of the events compared. Its payload has type `TPayload` in N1
  and N3 (a whole input payload) and `T` or `TValue` in the others: the selected value, not the
  payload it was selected from. (inferred from the declared types.) [XML:Min; model M12, M14]
- **R6.** Subject to R8 and A5, each event contributes `v(p)` once, and equal values are separate members: a least
  value stays until every event that carries it has ended. (inferred: the state holds "A sorted
  multiset of all values currently in state.") [XML:savedValues; model M11; `_temporal-model.md` C2]
- **R7.** Subject to R8 and A5, an event `[Vs, Ve)` contributes at `t` exactly when
  `Vs <= t < Ve`; where one event ends and another starts at the same time, only the one starting
  does. ("Subject to R8 and A5," added, as R6 opens, by the advisor's adjudication of 2026-12-19
  11:44 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 2, row 9.) [model M2, M7]
- **R8.** (Nulls.) Stated for the selected value `v(p)`: a null `v(p)` is not a member of
  `V_k(t)`. Min is one of the "built-in
  aggregates (i.e., Count, Sum, Average, Max, Min, TopK)", whose semantics "is to ignore null
  values", Count being the "one exception". A non-empty snapshot whose values are all null still
  has one output element (stated for the unfiltered window, as R1 is; a filtered window: the opening
  of the Rules, A6): such an aggregate "must also be prepared to return a value". Its payload is A5.
  (that the value tested is `v(p)` is inferred: a selector "specifies a function that maps the data
  type of the payload" to "the data type expected at the input of the aggregate" (Parameters, UDA
  p.5); A5. The quotation is corrected by ruling of 2026-12-17: it quoted the Max selector's text.)
  In N2 and N4 to N7, where `v(p)` is `selector(p)`, this rule does not say whether a null payload
  `p` is skipped, nor whether a null `p` whose `selector(p)` is not null contributes that value:
  both are the open question of A5. UDA p.6 speaks of "null values" and "null inputs" without saying
  whether the payload or the selected value is meant. `SkipNulls` "will not call accumulate and
  deaccumulate on null values", and `Wrap` gives "a new aggregate where all input values will go
  through the transform function before calling the underlying aggregate"; neither text says that
  Min uses the helper, or in which order. `XML:Min` says nothing of nulls.
  (The parenthesis "(stated for the unfiltered window, …)" added by the advisor's adjudication of
  2026-12-19 17:39 under the owner's word of 2026-12-18 18:38, on QL.)
  [UDA p.1, p.4, p.5-6; XML:SkipNulls; XML:Wrap; `Sum.md` R15; model M31]
- **R9.** For a key `k`, the output value can change only at the start or the end of one of
  `k`'s input events: "an aggregate can only change its output value in response to a change in
  the input synopsis". A value chosen under C1 may change at a time that is the start or the end
  of one of `k`'s input events, and at no other time; a time at which an event of `k` ends and an
  equal event starts is such a time (convention RG68). Over a filtered window, whether the start or
  the end of a row the filter rejects is such a time is not decided (RG68). (These two sentences are
  corrected by ruling of 2026-12-17, RG68: the sentence they replace read "So a value chosen under C1 holds until
  `k`'s snapshot next changes.")
  [UDA p.1; model M8; `RULINGS.md` RG68]
- **R10.** Where no tie of R4 arises, snapshot-equivalent inputs give snapshot-equivalent
  outputs; with a tie, each output is a member of the same tied set. CEDR07 names "max, min, and
  avg. These operators all follow view update" semantics. [CEDR07 p.10; model M9, M25]
- **R11.** N2 gives the output of `source.Aggregate(w => w.Min(selector))` (N5), and N4 that of
  N7; N6 takes the same comparer wrapped. N1 and N3 have no declared counterpart on `Window`.
  (inferred from the identical summaries and result types.) With other aggregates, on a grouped
  stream and inside `GroupApply`: `Aggregate.md` R2, R3, R12; an evaluation that fails in such a call:
  the whole call (`RULINGS.md` RG58, a pointer added by ruling of 2026-12-16). [XML:Min; XML:Aggregate]
- **R12.** Timing is `Aggregate.md` R8 (`Count.md` R11, R13). [TRILL14 p.7; INT p.13; model M32]

## Event form

As `Aggregate.md` Event form: for each key, output events with non-overlapping lifetimes that
together cover the times at which `S_k(t)` is not empty (under R1's condition, the unfiltered
window; a filtered window: the opening of the Rules, A6). ("the opening of the Rules," added by
the advisor's adjudication of 2026-12-19 15:40 under the owner's word of 2026-12-18 18:38.)
Whether a new event begins when the
snapshot changes and the minimum does not (an event that is not least starts or ends) is
`Count.md` A1; interval or edge pair is `Count.md` A2. Across a change that leaves a tie in
place, whether the output keeps its member is not defined (C1).

## Edge cases

Every case below is stated under R1's condition, the unfiltered window; a filtered window: the
opening of the Rules, A6. ("the opening of the Rules," added by the advisor's adjudication of
2026-12-19 15:40 under the owner's word of 2026-12-18 18:38.)

- **Empty input; punctuation only.** No output data events (R2). Punctuations: model MA4.
- **Simultaneous timestamps.** Events starting at `t` are compared together: one value for each
  key (R1). A null value is not compared (R8; all null: A5).
- **Intervals touching at a boundary.** For `[a, b)` and `[b, c)` of one key, of the two, only the
  second can contribute at `b` (R7); where no other event of the key is alive at `b`, the minimum
  at `b` is its value where that value is a member of `V_k(b)` (R3, R8); where it is not: R8, A5.
  (Corrected by the advisor's adjudication of 2026-12-19 12:20 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A,
  `Min.md` and `Max.md`; it read: "only the second contributes at `b` (R7)") (The pointer "part A,
  row 4" in the note before named by its heading by the advisor's adjudication of 2026-12-19 12:49
  under the owner's word of 2026-12-18 18:38, point 3.5.) ("where no other event of the key is
  alive at `b`," added by the advisor's adjudication of 2026-12-19 14:46 under the owner's word of
  2026-12-18 18:38.)
- **A single event** whose value is a member of `V_k(t)` (R8; otherwise: R8, A5): that value
  throughout `[Vs, Ve)`, nothing elsewhere (R1 to R3, R7).
- **A snapshot whose events all end.** Where no event starts at that time, the output ends
  there and nothing follows while the snapshot stays empty (R2); an event starting at that time
  (R7) or later gives output (R1). When only the least event ends, the value becomes the least
  of what remains in `V_k(t)`, where that is not empty (R3, R6, R8); where it is empty: R8, A5.
- **Ties.** Value-equal least members: that value. Different ones: one of them (R4, C1).

## Ambiguities

- **A1. Which of several different values, equal in the order, is the result.** Reading (a): any
  of those in the snapshot, unspecified. (b): the one that arrived first. (c): the one that
  arrived last. (d): the value the state keeps for the group, which no source says is still in
  the snapshot. `XML:Min` does not speak of equal values. The state's bag reports "the number of
  unique elements" apart from its total (`XML:UniqueCount`), and `XML:currentValue` is "The
  current value if the aggregate were to be computed immediately."; neither names the payload.
  **Decided by convention C1 (the owner, 2026-11-23 16:42): reading (a).**
- **A2. Comparers.** No Trill source states the sign convention of `comparer`, and none shows a
  Min result: the direction in R3 rests on the name and on `Max.md` R3. A comparer that is not a
  consistent total preorder is not covered.
- **A3. The order without a comparer (N1, N2, N5).** (Answered for a value of type `int` or
  `long` by convention RG52; this parenthesis is added by ruling of 2026-12-11. For a value of
  type `int` or `long`, with no comparer supplied, Min uses ascending numeric order: the wording
  is in `RULINGS.md` RG52 (heading, and Decides, items 1 and 2); in N1 the value is the whole
  payload. It is a CONVENTION by that ruling, which is its ground: two checkers found it not
  derived (RG52, Basis). The entry names no reading as chosen. This point stays open for every
  other type, `double` and NaN among them, and where a comparer is set on the stream (reading
  (c)). The text below is as it stood.) Reading (a): the type's own default order,
  ascending. (b): a comparer the type supplies ("For a schema-level comparer, implement the
  interface IComparerExpression."). (c): in N1, the stream's `PayloadComparer` property. (d):
  another order. No source says which Min consults, what happens for a type with no order (in
  N1, the whole payload), or where NaN sorts. [XML:PayloadComparer]
- **A4. The selector.** As `Sum.md` A8.
- **A5. Nulls.** The payload for a non-empty snapshot whose values are all null: (a) null; (b)
  another value. An error is not a reading: R1 and R8 give that snapshot one output element,
  since an aggregate that ignores nulls "must also be prepared to return a value for cases where
  a snapshot consists of only null values" (UDA p.6). Which value is open: the declared state is
  `MinMaxState<TValue>`, not the `NullOutputWrapper<TState>` of the null-output helpers, and no
  source gives Min's result over no values. A test for null on the payload alone conflicts with R8
  where a payload that is not null selects a null value: R8 excludes that value. Whether a null
  payload is skipped when its selected value is not null stays open. (The last two sentences: added
  by ruling of 2026-12-17, replacing "Also open: whether the null test is on `v(p)` (R8), on the
  payload, or on both.") [XML:Min; XML:MakeOutputNullableAndOutputNullWhenEmpty; UDA p.6]
- **A6. A filtered window.** `w.Where(p).Min(...)` is available because
  `FilteredWindow<TKey, TSource> : Window<TKey, TSource>`. For a non-empty snapshot of which no row
  passes `p`: no output, or one output with the payload of A5 (`Where.md` A4). Where at least one
  row passes `p` and every row that passes has a null `v(p)`: one output with the payload of A5, as
  R8 gives for the unfiltered window (a CONVENTION, the owner's: `RULINGS.md` RG83). (The sentences
  before added by the advisor's adjudications of 2026-12-19 17:39 and 17:58 under the owner's word
  of 2026-12-18 18:38.) (The second reading and the sentence "(Blind readers of two families split
  between the two, QL.)" taken out, and the words "(a CONVENTION, the owner's: `RULINGS.md` RG83)"
  added, at pin as by the owner's word of 2026-12-20 08:40, a CONVENTION, `RULINGS.md` RG83.) (The
  words "on one reading," before "one output" were also taken out at pin as; the note before does
  not name them. The second reading read: "on the other, whether there is an output is open, since
  R1 and R8 are stated for the unfiltered window." Recorded at pin as by the advisor's adjudication
  of 2026-12-20 10:02 under the owner's word of 2026-12-18 18:38, and the second reading's words at
  pin as by the advisor's adjudication of 2026-12-20 10:19 under the owner's word of 2026-12-18
  18:38.) [XML:FilteredWindow]

## Sources consulted

- `XML:Min`, `XML:Max`, `XML:MinMaxState`, `XML:savedValues`, `XML:currentValue`,
  `XML:currentTimestamp`, `XML:IComparerExpression`, `XML:GetCompareExpr`, `XML:PayloadComparer`,
  `XML:SortedMultiSet`, `XML:UniqueCount`, `XML:Window`, `XML:FilteredWindow`, `XML:SkipNulls`,
  `XML:MakeOutputNullableAndOutputNullWhenEmpty`, `XML:OutputDefaultWhenEmpty`,
  `XML:NullOutputWrapper`, `XML:Wrap`. The folder searched for "MinMaxState" and
  "ComparerExpression".
- UDA p.1-7. QWG p.16-22. TRILL14 p.6-7. INT p.13. CEDR07 p.10. All eight text sources searched
  for "min", "max", "comparer", "CompareTo".
- `_temporal-model.md`, `Count.md`, `Sum.md`, `Aggregate.md`, `PercentileDiscrete.md`, `TopK.md`,
  `RULINGS.md`, `Max.md`, `Where.md`. (`Max.md` added by the advisor's adjudication of 2026-12-19
  23:35 under the owner's word of 2026-12-18 18:38: R3 and A2 cite `Max.md` R3. The opening's
  "Builds on" list is left as it is.) (`Where.md` added by the advisor's adjudication of 2026-12-20
  00:48 under the owner's word of 2026-12-18 18:38: A6 cites `Where.md` A4.)
