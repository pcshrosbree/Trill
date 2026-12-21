# LeftOuterJoin

Builds on `_temporal-model.md` (`M7` and the like), `Join.md` and `WhereNotExists.md`.
`(inferred from ...)` marks a rule that the cited text implies but does not state. The sources
are thin: one summary sentence and the parameter lines. No prose source describes the operator.

## Signature

From `XML:LeftOuterJoin`. **L1**, defined here: "Macro to perform a left-outer-join operation."

```csharp
public static IStreamable<TKey, TResult> LeftOuterJoin<TKey, TLeft, TRight, TJoinKey, TResult>(
    this IStreamable<TKey, TLeft> left,
    IStreamable<TKey, TRight> right,
    Expression<Func<TLeft, TJoinKey>> leftKeySelector,
    Expression<Func<TRight, TJoinKey>> rightKeySelector,
    Expression<Func<TLeft, TResult>> outerResultSelector,
    Expression<Func<TLeft, TRight, TResult>> innerResultSelector)
```

**L2**, not defined here:

```csharp
public static IStreamable<TKey, TResult> LeftOuterJoin<TKey, TLeft, TRight, TJoinKey, TResult>(
    this IStreamable<TKey, TLeft> left,
    IStreamable<TKey, TRight> right,
    Expression<Func<TLeft, TJoinKey>> leftKeySelector,
    Expression<Func<TRight, TJoinKey>> rightKeySelector,
    Expression<Func<TLeft, TRight, bool>> postPredicate,
    Expression<Func<TLeft, TResult>> outerResultSelector,
    Expression<Func<TLeft, TRight, TResult>> innerResultSelector)
```

Its summary, as it stands, is empty, as is every parameter description. This file does not
define L2, because the sources give `postPredicate` only a name and a type
(`WhereNotExists.md` A2 finds the same for its W3). Every rule is for L1.

## Parameters

- `left`, `right`: "Left input stream", "Right input stream". Both have the grouping key type
  `TKey`, "Type of (mapping) key in the stream".
- `leftKeySelector`, `rightKeySelector`: "Selector for the left-side join key", "Selector for
  the right-side join key". Each computes a `TJoinKey` from a payload.
- `innerResultSelector`: "Selector for the result for joining tuples", from a left and a right
  payload. `outerResultSelector`: "Selector for the result for non-joining tuples", from a left
  payload only.

[XML:LeftOuterJoin] That entry states no restriction on any value. A null payload cannot enter
through the `ToStreamable` overloads that take stream events (model M31); one that reaches a
selector otherwise: A7.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there. Neither entry names this
operator: RG39's list of 21 definition files, which RG40 shares, does not hold this one. The
owner's words quoted in RG39 are wider: the rulings "set preconditions on the lambdas a query
passes to an operator", with a pointer "in the definition of every operator that takes a
lambda". RG48 is ruled "In `Join` and `GroupApply`" and does not name this operator; this file
does not extend it.

## Conventions (decided by the owner)

Two are entered for this operator, RG54 and RG55 below (this sentence and the two entries are
added by ruling of 2026-12-15; the sentence stood "None is entered for this operator, and this
file adds none."). In force for every stream: model C1
(for a payload type with no user-supplied comparer; MA8), C2 and C3 (`RULINGS.md` RG1, RG2). For key equality, pointers and not restatements: conventions
RG46, RG49 and RG50, for the key types they settle, worded in `RULINGS.md` and `Join.md`. Each
gives its reach as "Join A8; GroupApply A1", and none names this operator: A2.

- **Convention RG54. For the key-selector overload L1, with a join key of type `int` and no
  comparer supplied by the caller, two keys are equal exactly when they are the same integer
  value (A2; L1 and `int` only). Added by ruling of 2026-12-15.** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG54 (heading, and Decides, items 1 and 2), and it
  stays there. A CONVENTION by that ruling, which is its ground. A2 stays open for a null key,
  every other key type, a caller's comparer and L2; a result that depends on them is "not
  judged: A2". [`RULINGS.md` RG54]
- **Convention RG55. A1 is answered by reading (a), snapshot by snapshot; readings (b) and (c)
  are set aside. Added by ruling of 2026-12-15.** A pointer, not a restatement: the wording is
  in `RULINGS.md` RG55 (heading, and Decides, items 1 to 4), and it stays there. A CONVENTION by
  that ruling; its ground is the sentence of INT p.1 that A1 (a) quotes. It is not DERIVED.
  [`RULINGS.md` RG55]

## Rules

`l` is a logical event of `left` with lifetime `[ls, le)`; `r` is one of `right` with
`[rs, re)`. `r` *matches* `l` when R2 and R3 hold for the two.

R5 to R7 and the first sentence of R8 hold only under A1(a), the reading INT p.1 makes most
direct (A1 is answered by reading (a): convention RG55, a pointer added by ruling of
2026-12-15). R4 holds under A1(a) and A1(b); its count of one event for each pair is reading A9(a).
R1, R2 and R4 to R8 take each selector to be a function of the value it is given, with the same result
each time it runs; for one that is not: A7.

- **R1.** Every output payload is `innerResultSelector(l.payload, r.payload)` for one left and
  one right event (an *inner result*), or `outerResultSelector(l.payload)` for one left event
  (an *outer result*). A right event alone gives no output. (inferred from the signature: the
  two selectors are the only sources of a `TResult`, and neither takes a right payload alone.)
  [XML:LeftOuterJoin]
- **R2.** The join condition is that `leftKeySelector(l.payload)` equals
  `rightKeySelector(r.payload)`. (inferred: equality is the one condition the sources state
  between two join keys; Join's selectors are "for the left and right fields used in the
  equality predicate".) Which equality: A2 (for an `int` join key of L1 with no comparer
  supplied by the caller: convention RG54, a pointer added by ruling of 2026-12-15). [XML:LeftOuterJoin; QWG p.11; `Join.md` R5]
- **R3.** Events match only when their grouping keys (`TKey`) are equal, and an output event
  carries that key. (inferred from the signature, where both inputs and the result share
  `TKey`.) [XML:LeftOuterJoin; `Join.md` R7; model M12, M14]
- **R4.** Each pair in which `r` matches `l` and `max(ls, rs) < min(le, re)` gives one inner
  result, with lifetime `[max(ls, rs), min(le, re))`, counted by pair: what `Join.md` gives for
  J1 with `innerResultSelector` as its `resultSelector`, where J1 compares keys by the equality
  this operator uses (A2). This takes Join's rule for pairs, not Join's comparer: `Join.md` R15
  is not extended here. (inferred: "joining tuples" is read as the pairs for which Trill's join
  gives output, "When a payload from the two inputs has the same key and overlaps temporally,
  the join executes another delegate to generate output for the pair of payloads".)
  [XML:LeftOuterJoin; INT p.14; `Join.md` R1 to R3, R8]
- **R5.** For every key `k` and time `t`, the output snapshot for `k` at `t` is the multiset
  that holds `innerResultSelector(a, b)` for every `a` in the left snapshot and `b` in the right
  snapshot for `k` at `t` whose join keys are equal, and `outerResultSelector(a)` once for
  every `a` in the left snapshot for which the right snapshot holds no such `b`. (inferred: the
  summary names the relational left outer join, and "The query Q is logically executed over
  every snapshot".) [XML:LeftOuterJoin; INT p.1; model M7, M9, M11, M14]
- **R6.** A left event gives outer results for exactly the times `t` in `[ls, le)` at which no
  matching right event is alive (`rs <= t < re`): its whole lifetime, parts of it, or none.
  They are counted by left event, not by absent partner. (inferred from R5; compare
  `WhereNotExists.md` R3, R7.) [model M2, M7, M11]
- **R7.** The output is snapshot-equivalent to the inner results of R4 together with
  `outerResultSelector` applied to each output event of `WhereNotExists.md` W1 on the same
  inputs and key selectors. This is conditional: it is guaranteed where L1, J1 and W1 agree on
  which pairs match, under one key equality; no source says they do (A2). For a join key of type `int` with no comparer supplied by the
  caller, conventions RG54 (L1), RG46 (J1) and RG51 (W1) give the same equality of join keys;
  they do not decide the equality of grouping keys. Where they do not
  agree, it may hold or fail.
  (inferred from R5, `Join.md` R4 and `WhereNotExists.md` R2. No source says the macro is built
  so: A3.)
- **R8.** Snapshot-equivalent inputs give snapshot-equivalent outputs (inferred from R5). Where
  the same events are given once as intervals and once as edges and both forms deliver output,
  the outputs are snapshot-equal, which is defined only between well-formed outputs (RG6). The
  operator may instead refuse edge input with an error that names the cause; the refusal
  stands on its own, and where either form or both fail, RG5 governs as worded.
  [QWG p.26; model M25, M27; `RULINGS.md` RG5, RG6]
- **R9.** The rules state the complete logical output, produced once time has reached ∞ on
  both inputs, as on completion under `EndOfStream` (M21, M22); its delivery depends on the
  flush policy (M18; TRILL14 p.4 words the forcing of output without that condition: model
  MC1). One limit bears on when output appears, not on what it is: an output event with sync
  time `t` is not produced before time has reached `t` on both inputs. (inferred, as model M20:
  "Output will not be produced unless data is received on both inputs" is said of multi-input
  queries.) No source states this operator's timing (M32). When an outer result is produced,
  and all other timing: A8.
  [QWG p.27; TRILL14 p.4; model M18, M20 to M22, M32, MC1]
- **R10.** A punctuation on either input adds no event to the logical output and changes no
  output snapshot. It may let output that the data events already imply be produced or
  delivered (M18; R9). The output's data events and punctuations are in non-decreasing sync
  time order as delivered; on a partitioned stream this holds within each partition (RG23,
  which does not cover low watermarks).
  [model M6, M16, M18, M19; `RULINGS.md` RG23]

## Event form

No source describes the events this operator emits. R4 gives each inner result as one logical
event, as `Join.md` R3 does for Join, and under A1(a) outer results cover each uninterrupted
run of the times of R6. R5 fixes only the snapshots; whether events may be split into several
that meet, or coalesced, is not stated (model M24(b)): A9. Intervals or edges (model M24(a))
is a separate question: A4.

## Edge cases

- **Empty `left`; a right event with no left partner.** No output data events (R1).
- **Empty `right`; a left event with no right partner ever.** Outer results for the left
  event's whole lifetime, under A1(a) by R6 and under A1(b) by that reading. When: R9.
- **A partner that arrives or ends part-way.** An inner result on the overlap (R4). Under
  A1(a), outer results on `[ls, rs)` when `ls < rs` and on `[re, le)` when `re < le`, where no
  other partner is alive (R6); under A1(b), none.
- **Several partners.** One inner result for each (R4). Under A1(a), outer results only at
  times none covers (R6), so in any gap between partners; partners that meet at `t` leave none
  at `t`. Under A1(b), none.
- **Null keys.** Not stated: A2.
- **Simultaneous timestamps.** A partner that starts at `ls` matches from the first instant:
  under A1(a) no outer result at `ls` (R6); under A1(b) none at all. Order of outputs: A6.
- **Intervals touching at a boundary.** With `re = ls` or `rs = le` the pair gives no inner
  result (R4), and `r` removes no time from the outer results of `l`: under A1(a) by R6, under
  A1(b) because the lifetimes do not overlap.
- **Punctuation only.** Both inputs hold punctuations and no data event: no output data events
  (R10). Punctuations emitted: A5.
- **Events that never end.** An unbounded left event with no partner gives outer results
  without end. With an unbounded partner that starts at `rs`: under A1(a), outer results on
  `[ls, rs)` when `ls < rs`, where no other partner is alive, and none from `rs` on (R6); under
  A1(b), none.

## Ambiguities

- **A1. Over which times does a left event give outer results?** (Answered by convention RG55:
  reading (a); readings (b) and (c) are set aside. This parenthesis is added by ruling of
  2026-12-15; the wording is in `RULINGS.md` RG55, a CONVENTION, not DERIVED. The text below is
  as it stood.) The sources say only
  "non-joining tuples". The first reading is the one the sources make most direct.
  - (a) Snapshot by snapshot: at each time, a left payload that joins nothing alive at that
    time (R5, R6). For: INT p.1 speaks of every query, "A result is present in the output at
    timestamp T if it is the result of Q applied to data" alive at T. Not said: that this
    operator follows it; model M10's list names no outer join.
  - (b) Event by event: a left event whose lifetime overlaps no matching right event gives one
    outer result with its whole lifetime, and one with any partner gives inner results only.
    For: the parameter lines speak of "tuples", not times. Against: the output snapshot at `t`
    would depend on events not alive at `t`.
  - (c) Residual: another division, or inner results other than Join's. The list may be
    incomplete.

  (a) and (b) give the same snapshots for a left event whose partners cover all of its lifetime
  or none of it. Their events may differ: with no partner, (b) gives one outer result with the
  whole lifetime, and (a) allows several that meet (model M24(b)).
- **A2. How are join keys compared?** (Answered in part by convention RG54; this parenthesis is
  added by ruling of 2026-12-15. For L1, with a join key of type `int` and no comparer supplied
  by the caller, two keys are equal exactly when they are the same integer value: the wording
  is in `RULINGS.md` RG54. This point stays open for a null key, every other key type, a
  caller's comparer and L2, and a result that depends on them is "not judged: A2". The text
  below is as it stood.) No overload takes a comparer, and no source says which
  equality applies to `TJoinKey` or whether two null keys are equal. Which equality: the
  readings of `Join.md` A1 (a) to (c) and A8 (a), (b); residual, an equality no source
  describes. Which input's comparer, should the two differ: not said either (as
  `WhereNotExists.md` A1). Two null keys, as `Join.md` A1 (d) to (f): (d) they are equal and
  match; (e) a null key matches nothing; (f) a null key is an error, which is not an equality;
  residual, another treatment. `Join.md` R15, with its statement on null keys, was decided for
  Join and is not extended here. RG46, RG49 and RG50 state their own reach, "This answers Join
  A8 and GroupApply A1 for int only" (RG46; RG49 and RG50 likewise for their key types): they
  do not answer this point. What stays open is conditional: if this operator's joining is J1
  itself (A3(a)), its inner part takes J1's equality, R15 and those conventions with it,
  through Join and not by extending the entries; if not, nothing ties it to them.
  `WhereNotExists.md` records a separate convention, RG51, for its own `int` keys. The inner
  and the outer part may use different equalities; R5 to R7 assume one, and no source says so.
- **A3. What is the macro built from?** No source says. "Macro" stands in this summary, in
  `XML:FullOuterJoin` ("Macro to perform a full-outer-join operation.") and in one summary of
  `XML:Streamable`, "This static class contains helper macros to make Trill query authoring
  easier." None names a component. TRILL14 p.8 Table 2, "Physical operators in Trill", lists
  no outer join. INT p.14, "Outer join is implemented as an equijoin where all payloads have
  the same mapping key", describes a cross product (`Join.md` C1) and conflicts with this
  method's key selectors. Readings: (a) a composition of other operators: `Join.md` J1 with
  `innerResultSelector`, and `WhereNotExists.md` W1 followed by a projection with
  `outerResultSelector` (`Select.md`), merged as `Union.md` merges (the decomposition of R7);
  the parts' open points then carry over. (b) An operator of its own; it can give the same
  snapshots, so R7 does not tell (a) from (b). (c) Residual.
- **A4. Physical form.** Not stated. (a) Inner results as `Join.md` Event form, outer results
  as edges, as `WhereNotExists.md` Event form. (b) Intervals where the end is known. (c)
  Residual: any other mix with the same snapshots. QWG p.26 says only that consumers "must,
  therefore, be prepared to handle a combination of interval and edge events".
- **A5. Punctuations emitted.** Model MA4, with RG23's bound. No source names this operator's.
  On a partitioned stream a punctuation moves time forward for "a specific stream partition"
  (ING p.4), while low watermarks "set a lower bound on all partitions in the stream" (ING p.4;
  INT p.2). How this operator passes either on is not stated.
- **A6. Order of outputs with equal sync time.** Not stated (model MA5): determinism within a
  timestamp is "Currently only done for union" (`XML:DeterministicWithinTimestamp`).
- **A7. Selectors.** No source says how often one runs, or covers one that throws, is not
  pure, or receives a null payload (as `Join.md` A7). A key selector that returns null: A2.
  A result selector that returns null: no source says what follows. Readings: (a) the output
  event carries the null payload; (b) an error; residual: another outcome. (`RULINGS.md` RG48,
  item 10, decides (a) for `Join` only.) RG39 and RG40 govern the cases they name.
- **A8. When output appears, beyond R9.** No source fixes when an outer result is produced;
  R9's limit says only when an output event is not. Nor does any source fix it for an inner result (R4):
  readings (c) and (d) cover it, and whether the delay that model M32 names for Join applies is not
  stated. INT p.15 states a wait for WhereNotExists
  and for no outer join, and states it for "newly inserted left events" and their "initial
  start edge": "Only when time progresses on the right input". It states none for a start edge
  that follows the end of a partner. Where no timing is described, "only the promise of M22(a)
  applies" (model M32). The order of the readings is not a ranking.
  - (a) An outer result is not produced while the inputs could still continue, in an order
    their streams allow, so that no output the rules give would agree with the events produced
    so far, that one with them. The continuations are all that the streams allow: data events
    at any sync time not earlier than the time their input has reached (M17), not only at the
    result's start time. The events are taken as produced: an interval with its end, a start
    edge with none yet (M4). This reading takes A1(a), as R5 to R7 do; which outputs the rules
    give, and with which event boundaries: A9. (inferred: the rules give the output for the
    inputs as they will stand, M22.)
  - (b) The wait of `WhereNotExists.md` R10: for an outer result that starts at `ls`, as
    INT p.15 words it, with or without an extension that INT p.15 does not state, to one that
    starts where a partner ends.
  - (c) Nothing is fixed beyond R9 and M22(a).
  - (d) Residual: another timing.

  Under no reading is it stated for how long an outer result waits, or how soon after R9's
  limit anything is produced.
- **A9. Event boundaries.** Not stated. (a) One inner result for each pair, as `Join.md` R3
  (R4), and, under A1(a), one outer result for each uninterrupted run of R6, as
  `WhereNotExists.md` Event form. (b) Only the snapshots are fixed: an inner result, and under
  A1(a) an outer result, may be split into several that meet, and such events of equal key and
  payload that meet may be coalesced (model M24(b)). (c) Residual. Under A1(b) the outer
  results are outside (a) and (b): that reading gives one outer result with its whole lifetime
  for each left event with no partner, so none is split or coalesced with another event.
  M24(b) says that the two forms are snapshot-equivalent, not which this operator may give.

## Source differences

- **C1. Join key and grouping key.** INT p.14 says "The join key is the same as the grouping key
  associated with the stream", and INT p.15 that the operators it names "assume that the key of
  the stream is the equijoin attribute"; INT p.15 does not name this operator.
  `XML:LeftOuterJoin` keeps `TKey` and `TJoinKey` apart (as `Join.md` C2).

## Sources consulted

- `XML:LeftOuterJoin`, `XML:FullOuterJoin`, `XML:Join`, `XML:WhereNotExists`, `XML:Streamable`,
  `XML:JoinKind`, `XML:JoinPlanNode`, `XML:JoinExpressions`, `XML:DeterministicWithinTimestamp`,
  `XML:ToStreamable`.
- QWG p.10-11, p.25-28. INT p.1-2, p.14-16. ING p.3-4. TRILL14 p.2, p.4, p.7-8. CEDR07 p.10.
  All eight text sources searched for "outer", "macro", "inner", "non-joining" and
  "post-predicate": INT p.14, the heading "JOIN (INNER JOIN)" on QWG p.10 and, on TRILL14 p.2,
  "organization of inner per-batch loops in operators", which is not about joins, are all that
  was found.
- `_temporal-model.md`, `Join.md`, `WhereNotExists.md`, `Union.md`, `Select.md` (its opening),
  and the rulings extract in the parts cited.
- A sentence of this file that says no source states something rests on the searches recorded
  here, and no page is quoted for it.
- `RULINGS.md`. (`RULINGS.md` added by the advisor's adjudication of 2026-12-20 01:59 under the
  owner's word of 2026-12-18 18:38: this file cites it. The opening's "Builds on" list is left as it
  is.)
