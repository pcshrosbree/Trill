# Join

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state.

## Signature

From `XML:Join`, three overloads.

**J1**, the equijoin: "Performs an equijoin between 2 streams where the join key is of type
TJoinKey and selectors are passed to extract join keys from payloads".

```csharp
public static IStreamable<TKey, TResult> Join<TKey, TLeft, TRight, TJoinKey, TResult>(
    this IStreamable<TKey, TLeft> left,
    IStreamable<TKey, TRight> right,
    Expression<Func<TLeft, TJoinKey>> leftKeySelector,
    Expression<Func<TRight, TJoinKey>> rightKeySelector,
    Expression<Func<TLeft, TRight, TResult>> resultSelector)
```

**J2**, the equijoin with a hint: the same summary and parameters, plus a last parameter
`OperationalHint joinOptions = OperationalHint.None`.

**J3**, the cross product: "Performs a cross-product between 2 streams".

```csharp
public static IStreamable<TKey, TResult> Join<TKey, TLeft, TRight, TResult>(
    this IStreamable<TKey, TLeft> left,
    IStreamable<TKey, TRight> right,
    Expression<Func<TLeft, TRight, TResult>> resultSelector)
```

R1 to R4, R7 to R11 and R14 apply to all three overloads. R5 and R15 apply to J1 and J2, R6 to
J3, R12 to J2, R13 to J1.

## Parameters

- `left`: the stream the method is called on. `right`: the other input, with the same grouping
  key type. [XML:Join; QWG p.11]
- `leftKeySelector`, `rightKeySelector` (J1, J2): the two halves of the join condition; each
  computes a join key of type `TJoinKey` from a payload. [XML:Join; QWG p.11]
- `resultSelector`: computes the output payload from the pair's two payloads, left first.
  [XML:Join; QWG p.11]
- `joinOptions` (J2): "Additional parameter that specifies more information about the join"; an
  `OperationalHint` "Gives a hint as to what methods should be used for an operator". ("Gives" in
  place of "gives", the quotation's first word as in its source, at pin ar by the advisor's
  adjudication of 2026-12-20 07:01 under the owner's word of 2026-12-18 18:38.) [XML:Join;
  XML:OperationalHint]

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there. The grain at which each open
user function is waived: `RULINGS.md` RG48 (ruled by the owner, 2026-12-08 and 2026-12-09).

## Conventions (decided by the owner)

One, entered in `RULINGS.md` and entered here as a pointer to where its wording lives: convention
RG46. (This section: added by ruling of 2026-12-05, for `RULINGS.md` RG35, Decides, item 1.)
(Added by ruling of 2026-12-11: two more conventions, RG49 and RG50, entered the same way, after RG46.)

- **Convention RG46. For a key of type `int`, with no comparer supplied by the caller, two keys
  are equal exactly when they are the same integer value (A8, for `int` keys only). Added by
  ruling of 2026-12-05.** A pointer, not a restatement: the wording is in `RULINGS.md` RG46
  (Decides, item 1), and it stays there; the point it answers is A8, and R15 points to it. Ruled
  by the owner, 2026-12-05 (his ruling of 16:18, point 5), and a CONVENTION by that ruling: both
  checkers found it not derived from the sources (RG46, Basis). A8 stays open for every other
  key type (RG46, Decides, item 2). [`RULINGS.md` RG46]
- **Convention RG49. For a key of type `string` that is not null, with no comparer supplied by
  the caller, two keys are equal exactly when they are the same sequence of UTF-16 code units
  (A8, for a non-null `string` key only). Added by ruling of 2026-12-11.** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG49 (heading, and Decides, items 1 and 2), and
  it stays there; the point it answers is A8, and R15 points to it. Ruled by the owner, 2026-12-11
  (his ruling of 11:48, item 1), and a CONVENTION by that ruling, which is its ground (RG49,
  Basis). A8 stays open for a null `string` key and for every other key type (RG49, heading).
  [`RULINGS.md` RG49]
- **Convention RG50. For a key whose type is a tuple, or a struct whose only state is public
  fields, each member (an item of the tuple, a public field of the struct) being of type `int`
  or `string`, with no comparer supplied by the caller and, for a struct, no equality defined by
  the struct itself, two keys are equal exactly when every member is equal, member by member: an `int`
  member as RG46 says, a `string` member as RG49 says (A8, for such keys only). Added by ruling
  of 2026-12-11.** A pointer, not a restatement: the wording is in `RULINGS.md` RG50 (heading,
  and Decides, items 1, 2, 3 and 5), and it stays there; the point it answers is A8, and R15
  points to it. Ruled by the owner, 2026-12-11 (his rulings of 11:48, item 2, and 17:57, item 2),
  and a CONVENTION by that ruling, which is its ground (RG50, Basis). A8 stays open for a struct
  with any other state, a property among them, and for every other key type (RG50, heading).
  [`RULINGS.md` RG50]

## Rules

A *pair* is one logical event `l` from `left` and one logical event `r` from `right`.

- **R1.** Every pair is considered, whichever event came first. A pair produces output exactly
  when the two events have the same grouping key, their lifetimes overlap (R2), and the join
  condition holds (R5 or R6). [QWG p.10; CEDR07 p.10 Def. 9; INT p.14]
- **R2.** Lifetimes `[ls, le)` and `[rs, re)` overlap exactly when `max(ls, rs) < min(le, re)`.
  Lifetimes that only meet (`le = rs` or `re = ls`) do not overlap. [CEDR07 p.10 Def. 9;
  QWG p.14-15]
- **R3.** A pair that produces output produces one logical output event, with lifetime
  `[max(ls, rs), min(le, re))`, payload `resultSelector(l.payload, r.payload)`, and the pair's
  common grouping key. [CEDR07 p.10 Def. 9; QWG p.11; XML:Join]
- **R4.** For every key `k` and time `t`, the output snapshot for `k` at `t` is the multiset of
  `resultSelector(a, b)` over all `a` in the left snapshot and `b` in the right snapshot for `k`
  at `t` that satisfy the join condition. (inferred from R1 to R3 and the definition of a
  snapshot.) [INT p.1; CEDR07 p.10; model M7, M9, M14]
- **R5.** (J1, J2.) The join condition is that `leftKeySelector(l.payload)` equals
  `rightKeySelector(r.payload)`. When two keys are equal is R15 (decided by the owner).
  [XML:Join; QWG p.10-11]
- **R6.** (J3.) The join condition always holds. [XML:Join; QWG p.10, p.21]
- **R7.** Events pair only when their grouping keys (`TKey`) are equal, in addition to the condition of R5 or R6, as applicable. On an
  ungrouped stream this is always so. (inferred from the signature, where both inputs and the
  output share `TKey`, and from TRILL14 p.7: a join in a grouped sub-query uses "a compound
  grouping key consisting of the original key and the equi-join attribute".) [XML:Join;
  TRILL14 p.7; INT p.2; model M12, M14]
- **R8.** Outputs are counted by pair: `m` left events and `n` right events that all satisfy R1
  with each other give `m * n` output events, also when payloads are equal. [QWG p.10; model M11]
- **R9.** An event in no output-producing pair contributes nothing: Join is an inner join. Outer
  joins are separate methods, `LeftOuterJoin` and `FullOuterJoin`, which take further selectors
  for the result for "non-joining tuples". [QWG p.10; XML:LeftOuterJoin; XML:FullOuterJoin]
- **R10.** `left` and `right` are treated alike except for the argument order of `resultSelector`
  and which key selector reads which payload. (inferred from the symmetry of R1 to R3.)
  [CEDR07 p.10 Def. 9; QWG p.11]
- **R11.** The output snapshots depend only on the input snapshots: snapshot-equivalent inputs
  give snapshot-equivalent outputs. (inferred from R4, by which the output snapshot at `t` is a
  function of the two input snapshots at `t`. CEDR07 states view update compliance only for
  streams without duplicate payloads whose lifetimes overlap, and QWG p.26 speaks only of edges
  against intervals; see model M25.) [CEDR07 p.10 Def. 11; QWG p.26; model M25]
- **R12.** (J2.) `joinOptions` does not change the output of R1 to R11; it selects how the join
  is carried out. (inferred from the word "hint", and from INT p.19, which describes the
  asymmetric variant chosen by "an optional parameter to the Join operator" only as another way
  of spreading the inputs over cores.) [XML:OperationalHint; INT p.19]
- **R13.** (J1.) A `join ... on ... equals ...` clause in LINQ comprehension syntax is this
  equijoin: join "can also be written using the comprehension syntax", which "adds no
  expressiveness to the query language". [QWG p.9, p.11-12]
- **R14.** Join takes its input events "in sync-time order across its two inputs", so an output
  event with sync time `t` is not produced before time has reached `t` on both inputs: "Output
  will not be produced unless data is received on both inputs". This limits when output appears,
  not the output that R1 to R4 define. (inferred; see model M20.) [INT p.14; QWG p.27;
  model M20]
- **R15.** (J1, J2.) Key matching, for R5: two keys match when the stream's key equality
  comparer says they are equal. Decided by the owner, 2026-11-22, with low confidence. No source
  states it; the readings it replaces are kept in A1. Open, with no answer: a comparer that is
  not an equivalence (reflexive, symmetric and transitive). This rule does not say what it gives
  under one, and no source does. (The last two sentences: clarified by ruling of 2026-12-09,
  `RULINGS.md` RG48.)

  What "the stream's key equality comparer" is for `TJoinKey`. The join is carried out on
  streams whose grouping key is the join key, or contains it: "The join key is the same as the
  grouping key associated with the stream" (INT p.14); GroupApply "sets the key of the stream to
  the join key" (INT p.15); the join operator runs "with stream grouping keys serving as the
  equi-join attributes", and within a GroupApply with "a compound grouping key consisting of the
  original key and the equi-join attribute" (TRILL14 p.7). A stream's comparer for its key is its
  `KeyEqualityComparer` property, the "Comparer for current key" (`XML:KeyEqualityComparer`). So
  the comparer of this rule is the key equality comparer of those streams, as it compares the
  two `TJoinKey` values. (inferred from the passages just quoted; `XML:Join` itself keeps `TKey`
  and `TJoinKey` apart: C2.) Which comparer that is where the caller has supplied none is not
  part of this rule: the owner's rule does not say it, and no source does. It is A8. (Added by
  ruling of 2026-12-05: for a key of type `int`, with no comparer supplied by the caller, A8 is
  answered by convention RG46: two keys are equal exactly when they are the same integer value.
  For every other key type A8 stays open. A pointer, not a restatement: the wording is in
  `RULINGS.md` RG46.) (Added by ruling of 2026-12-11: for a non-null `string` key, A8 is
  answered by convention RG49: two keys are equal exactly when they are the same sequence of
  UTF-16 code units. For a key that is a tuple, or a struct whose only
  state is public fields, with members of type `int` or `string`, it is answered by convention RG50:
  member by member. Each holds with no comparer supplied by the caller, and RG50, for a struct, also with no
  equality defined by the struct itself. Pointers, not restatements: the wording is in `RULINGS.md`
  RG49 and RG50.)

  With the default comparer two null keys match: reading (d) of A1. Decided by the owner, with low
  confidence: he gives it as a consequence of the rule ("with the default comparer that gives
  (d)"), not as a separate rule about null. The statement is conditional: it holds where the
  comparer of this rule is the default one, and whether it is the default one where the caller
  has supplied none is A8. The default comparer is `XML:Default`, "A default equality comparer";
  its equality is taken to be "the default equality function for the given type"
  (`XML:DefaultEqualsFunction`; inferred: neither entry names the other). No source says what
  the default equality function returns for two null keys.

  Because the confidence is low, the rule carries a restriction, decided by the owner: "No Part B
  verdict may rest on a null-key expectation alone."
  [INT p.14, p.15; TRILL14 p.7; XML:KeyEqualityComparer; XML:Default; XML:DefaultEqualsFunction;
  XML:Join]

## Event form

- An interval joined with an interval gives one interval event with the lifetime of R3, since
  "the exact duration of the join is known beforehand". [INT p.14]
- INT p.14 describes two cases. Where "The input has arbitrary events" (intervals and end edges
  can occur): when an event joins a start edge on the other input, output is delayed until time
  moves beyond the current timestamp, because the start edge "could always be ended by an end
  edge". When the first of the pair's two events is removed, by an end edge or by an interval
  reaching its end time, the operator outputs "a corresponding end edge"; so the first output
  for the pair is a start edge (this last clause is inferred). The later removal of the other
  event yields nothing for that output. (derived, not stated by INT p.14: the pair has one
  logical output event, with lifetime `[max(ls, rs), min(le, re))` (R3), and a start edge and
  its end edge denote one event (model M4, M5); so the output has one end edge, at
  `min(le, re)`. INT p.14 fits this: on a removal the operator searches "the alternate input's
  map", and the event removed first is by then out of its map.) This covers an interval joined
  with a start edge: only "an interval joining with an interval is handled specially". Where
  "The input has only start edges": a match is "a successful join for which the operator will
  generate output", and no such delay is stated. [INT p.14]
- When both inputs hold only start edges, nothing is ever removed. [INT p.14; TRILL14 p.7]
- An arriving start edge or interval is stored for later pairing only "if the other side has not
  reached its end-of-stream". [TRILL14 p.7]
- One output for each pair (R3): outputs are not coalesced, and chopped inputs give chopped
  outputs. (inferred from R3.)
- Output is in non-decreasing sync time order. [INT p.2, p.14]

## Edge cases

- **Empty input on either side.** No output data events (R1).
- **Simultaneous timestamps.** Events on the two sides that start at the same `t` overlap from
  `t` (R2; model M3). An event ending at `t` and one starting at `t` do not overlap.
- **Intervals touching at a boundary.** No output for the pair (R2).
- **A single event.** On one side only: no output. One on each side: one output or none (R1).
- **Punctuation only.** No output data events. Punctuations emitted: A4.
- **Empty windows.** Join has no windows. If both inputs went through the same tumbling window,
  two events pair only when their lifetimes are identical, and the output has that lifetime
  (R2, R3; `TumblingWindowLifetime.md` R7, which holds for point events and otherwise only under
  reading (a) of that file's A2).
- **Unbounded events.** If both events are unbounded the output is unbounded; otherwise it ends
  at the finite end (R3).

## Ambiguities

- **A1. How are join keys compared?** (resolved by rule R15: decided by the owner, 2026-11-22, with
  low confidence. The readings are kept, so that a later source can reopen them. What R15 leaves
  open, which comparer applies where the caller has supplied none, is A8.) The sources
  say "equality predicate" (QWG p.10) and "same key" (INT p.14). They do not say which notion of
  equality applies to `TJoinKey` or whether two null keys are equal, and no overload in
  `XML:Join` takes a comparer. There are two questions. Under each, the reading listed first is
  the one the sources make most direct. R5 holds under every reading; what differs is when two
  keys count as equal.

  Which equality. This question is replaced by R15, decided by the owner: "two keys match when the
  stream's key equality comparer says they are equal". R15 names the comparer of the stream's
  key, as (c) does, and reads it for `TJoinKey` through TRILL14 p.7 (C2). With the default
  comparer it gives the default equality of (a). Whether the default comparer is the one that
  applies where the caller has supplied none is not said by R15 or by any source: A8. The
  readings the question had:
  - (a) The default equality of the type `TJoinKey`: two keys match when the default equality
    function for that type says they are equal. For: the sources give Join one condition,
    equality, and pass it nothing that could change it; `XML:DefaultEqualsFunction` names "the
    default equality function for the given type", and `XML:Default` "A default equality
    comparer". It is first because it uses only what the caller passes to `Join`. Not said: what
    the default function is for a given type.
  - (b) A comparer that the caller has attached is used when there is one, and the default
    otherwise. Two ways to supply one without passing it to `Join` are documented.
    `XML:EqualityComparer` "Sets a selected-substream equality comparer for the stream. Multiple
    of these can be set for various selectors", so one can be set for the selector that is passed
    to `Join`. The same entry says "For a schema-level equality comparer, implement the interface
    IEqualityComparerExpression", which a key type can do. `XML:EqualityComparerExpression`
    documents how a comparer is built, from an equality function and a hash function, "to be used
    as an argument for many of the query methods"; it is not a way to attach one, and `XML:Join`
    takes no such argument. Against: no source says that Join consults a comparer supplied in
    either way.
  - (c) The comparer of the stream's grouping key decides. For: INT p.14 says "The join key is
    the same as the grouping key associated with the stream", and `XML:KeyEqualityComparer` is
    the "Comparer for current key", which the caller can set. Against: `XML:Join` keeps `TKey`
    and `TJoinKey` apart (C2), and that comparer is declared for `TKey`.

  Two null keys. Decided by the owner, with low confidence: no rule about null is added, and with
  the default comparer R15 gives (d). Readings (e) and (f) are set aside (decided by the owner), and
  "No Part B verdict may rest on a null-key expectation alone" (R15). The readings:
  - (d) They are equal, and the pair matches like any other pair of equal keys. It is first
    because the sources state the condition as equality and make no exception for null. No
    source says it of null.
  - (e) A null key matches nothing. For: QWG p.10 calls Join "an operator familiar to SQL and
    LINQ users"; the sources do not say what those users would expect of a null key.
  - (f) A null key is an error. For: only that ingress rejects a null payload (model M31), which
    is about payloads and not keys.
- **A2.** (withdrawn: settled. It asked whether "Outer join" on INT p.14 means that `Join` can
  output unmatched events. Outer joins are the separate methods `LeftOuterJoin` and
  `FullOuterJoin`, and the `Join` overloads are inner: R9. The sentence on INT p.14 is recorded
  as C1 below.)
- **A3. Values and effect of `joinOptions`.** The XML extract shows only `OperationalHint.None`.
  INT p.19 names an asymmetric variant for a left side much smaller than the right. Reading (a):
  no hint changes results (R12). Reading (b): a hint adds a condition on the inputs, outside
  which results are undefined. No source states such a condition.
- **A4. Output punctuations.** Model MA4. For Join the sources say only that output needs
  progress on both inputs (QWG p.27), and that the frequency of punctuations in its output can
  depend on "how many tuples join with a given input in Join" (INT p.16). No source makes one of
  the readings below more direct than the others, so their order is arbitrary.
  - (a) Join emits a punctuation only for time that both inputs have reached: when a punctuation
    on either input raises the lesser of the two inputs' times, Join emits one at that lesser
    time, and it adds none of its own. The sources bear only on the timestamp, and only as a
    limit: Join works "in sync-time order across its two inputs" (INT p.14), and "Output will not
    be produced unless data is received on both inputs" (QWG p.27), so a punctuation later than
    the lesser time could not be kept while earlier output remains possible or undelivered
    (inferred; R14, model M17; `RULINGS.md` RG23). BP p.2 says only that time
    moving forward is "reported at the output as well". No source states when Join emits a
    punctuation, or that it adds none of its own.
  - (b) Join forwards every punctuation of either input with its timestamp unchanged. Against: a
    punctuation at `T` from the input that is ahead, forwarded at once, could be followed by output
    with a sync time before `T` once the other input catches up, which breaks model M17.
  - (c) Join emits punctuations on some other plan: none at all, or its own in place of pairs it
    did not output. For the second: INT p.2 says punctuations "may be egressed where data events
    are filtered out by operators". No source says either of Join.
- **A5.** (withdrawn: settled by INT p.14. It asked whether an interval joined with a start edge
  could give one interval. INT p.14 keeps interval output for "an interval joining with an
  interval", and otherwise outputs "a corresponding end edge" when the first of the pair's two
  events is removed (R3; model M4, M5): see Event form.)
- **A6. Order of outputs with equal sync time.** Not stated (model MA5).
  `XML:DeterministicWithinTimestamp` says that making multi-input operators deterministic within
  a timestamp is "Currently only done for union". The reading listed first is the one the sources
  make most direct.
  - (a) The order is not fixed: Join outputs with equal sync time may come in any order, and are
    to be compared as an unordered collection. It is first because the entry just quoted says
    that the fixing is done only for union, and model M6 fixes only non-decreasing sync time.
  - (b) The order follows arrival: outputs come in the order in which the later event of each
    pair arrived, and, for one arriving event, in the order in which its partners were stored.
    For: INT p.14 has Join take each input event in turn and search the other input's map.
    Against: INT p.14 gives no order for that search, or between the two inputs at one sync time.
- **A7. Selectors.** `XML:Join` says only that the key selectors specify the two halves "of the
  join condition" and that `resultSelector` "describes how to create result instances". No source
  says how often a selector is evaluated, or covers one that throws or is not a pure function. A
  null payload cannot enter through the `ToStreamable` overloads that take stream events (model
  M31); no source says what a selector does with one that reaches it otherwise. There are three
  questions. Each says how its readings are ordered.

  How often a selector runs (no source makes either reading more direct; the order is
  arbitrary):
  - (a) Each key selector once for each physical input event, and `resultSelector` once for each
    pair that produces output. INT p.14 says what each delegate is for, not how many times it
    runs: delegates "to determine a mapping key for each payload", and for a matching pair "the
    join executes another delegate to generate output for the pair of payloads". "Once" is this
    reading's addition. Also not said: whether the end edge of an output runs `resultSelector`
    again.
  - (b) Any number of times, so that only a selector that is a pure function is covered. For:
    QWG p.8 says the expressions of Where and Select "should" be stateless; no source says it of
    Join's selectors.

  A selector that throws:
  - (c) The exception leaves the operator and the query fails. It is first because no source
    describes Join catching an exception or skipping an event. No source says it.
  - (d) The event or the pair is skipped. No source says it.

  A null payload that reaches a selector:
  - (e) The selector is applied to it as to any payload. It is first because R3 and R5 make no
    exception for null. No source says it.
  - (f) The event is dropped, or is an error, before any selector runs. No source says either.
- **A8. Which comparer is "the stream's key equality comparer" where the caller has supplied
  none?** (Answered for `int` keys by convention RG46; this parenthesis is added by ruling of
  2026-12-05. For a key of type `int`, with no comparer supplied by the caller, two keys are
  equal exactly when they are the same integer value: the wording is in `RULINGS.md` RG46
  (Decides, item 1). It is a CONVENTION by that ruling: both checkers found it not derived from
  the sources. By their finding reading (a) gives that equality, reading (b) does not establish
  it, and no reading gives a different equality for `int` (RG46, Does not decide). The entry
  names no reading as chosen. This point stays open for every other key type. The text below is
  as it stood.)
  (Answered also for a non-null `string` key by convention RG49, and for a key that is a tuple,
  or a struct whose only state is public fields, with members of type `int` or `string`, by
  convention RG50; this parenthesis is added by ruling of 2026-12-11. Each holds with no comparer
  supplied by the caller, and RG50, for a struct, also with no equality defined by the struct
  itself. The wording is in `RULINGS.md` RG49 and RG50 (headings, Decides and Does not decide).
  Each is a CONVENTION by that ruling, which is its ground. The entries name no reading of A8 as
  chosen (RG49 and RG50, Does not decide). This point stays open for a null `string` key, for a
  struct with any other state, a property among them, and for every other key type.)
  (J1, J2.) Left open by R15: the owner's rule names the comparer and does not say how it is
  chosen, and no source says it. A comparer is supplied in one of the documented ways: set on
  the stream ("Sets the KeyEqualityComparer property associated with the stream",
  `XML:KeyEqualityComparer`), set for a selector (`XML:EqualityComparer`), or implemented by
  the key type ("For a schema-level equality comparer, implement the interface
  IEqualityComparerExpression"). Whether Join consults a comparer supplied in one of those ways
  is A1, readings (b) and (c), and is not asked here. The word "comparer" occurs in none of the
  prose sources; only the XML entries speak of one. QWG p.11 shows a Join call that passes two
  key selectors and a result selector, and says of it "we are only producing output for pairs
  where the ProcessIds from the two streams match". R15 does not choose between the readings.
  The reading listed first is the one the sources make most direct.
  - (a) The default comparer for the key type: `XML:Default`, "A default equality comparer",
    whose equality is taken to be "the default equality function for the given type"
    (`XML:DefaultEqualsFunction`; inferred, as in R15). It is first because it is the only
    equality comparer in the sources that exists without the caller supplying it: every other
    entry that gives a stream one describes something the caller sets or implements. Not said:
    that a stream's `KeyEqualityComparer` property holds this comparer when none was set, or
    that Join uses it. `XML:Default` and `XML:DefaultEqualsFunction` describe defaults; neither says
    that Join, or a stream, selects them. Under (a) the conditional of R15 applies, and two null
    keys match (A1, reading (d)).
  - (b) A comparer that the system builds or carries for that stream, which need not be the
    default one of the type. For: "Each IStreamable carries with it a set of properties that
    propagate across operators in the logical plan" (INT p.10), so the comparer of the stream
    that Join runs on may come from an earlier stream or from the operator that set its key; and
    the shuffle "generates the grouping key and its associated hash function on the resulting
    stream" (INT p.17), which says that the system generates a hash function for a key, and says
    nothing of an equality function. Against: no source names such a comparer or says what its
    equality would be. Under (b) the conditional of R15 does not apply, and R15 fixes no result
    for two null keys.

## Source differences

- **C1. "Outer join" on INT p.14.** "Outer join is implemented as an equijoin where all payloads
  have the same mapping key". That describes the cross product J3. The API has outer joins as
  separate methods (R9).
- **C2. Join key and grouping key.** INT p.14 says "The join key is the same as the grouping key
  associated with the stream", and INT p.15 that Join and its relatives "assume that the key of
  the stream is the equijoin attribute". `XML:Join` keeps `TKey` and `TJoinKey` apart. TRILL14 p.7
  joins the two accounts: the join runs with "a compound grouping key consisting of the original
  key and the equi-join attribute" (R7).

## Sources consulted

- `XML:Join`, `XML:OperationalHint`, `XML:Reduce` (for the word "asymmetric"),
  `XML:LeftOuterJoin`, `XML:FullOuterJoin`, `XML:KeyEqualityComparer`,
  `XML:EqualityComparerExpression`, `XML:DeterministicWithinTimestamp`, `XML:ToStreamable`,
  `XML:EqualityComparer`, `XML:IEqualityComparerExpression`, `XML:Default`,
  `XML:DefaultEqualsFunction`, `XML:PayloadEqualityComparer`.
- QWG p.8-12, p.14-16, p.21-22, p.25-27. INT p.2, p.10, p.14-17, p.19. TRILL14 p.7. CEDR07 p.10.
  BP p.2.
- `_temporal-model.md`, `TumblingWindowLifetime.md`, `RULINGS.md`. (`RULINGS.md` added by the
  advisor's adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file
  cites it. The opening's "Builds on" list is left as it is.)
