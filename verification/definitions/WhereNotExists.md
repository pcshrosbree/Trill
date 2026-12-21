# WhereNotExists

Builds on `_temporal-model.md` (`M7` and the like) and `Join.md`. `(inferred from ...)` marks a
rule that the cited text implies but does not state.

## Signature

From `XML:WhereNotExists`, three overloads.

**W1**, with key selectors: "Performs a left anti-semi join using the passed in predicate as the
join condition."

```csharp
public static IStreamable<TKey, TLeft> WhereNotExists<TKey, TLeft, TRight, TJoinKey>(
    this IStreamable<TKey, TLeft> left,
    IStreamable<TKey, TRight> right,
    Expression<Func<TLeft, TJoinKey>> leftKeySelector,
    Expression<Func<TRight, TJoinKey>> rightKeySelector)
```

**W2**, with no condition: "Performs a left anti-semi join without any join condition (join
condition is true)."

```csharp
public static IStreamable<TKey, TLeft> WhereNotExists<TKey, TLeft, TRight>(
    this IStreamable<TKey, TLeft> left,
    IStreamable<TKey, TRight> right)
```

**W3**, with a post-predicate: the parameters of W1 plus a last parameter
`Expression<Func<TLeft, TRight, bool>> postPredicate`. Its summary and every parameter
description are empty.

R1 to R3 and R6 to R11 apply to W1 and W2. R4 applies to W1, R5 to W2. For W3 only R1, R6, R10
and R11 are stated; its condition is A2.

## Parameters

- `left`: the stream whose events may come out. `right`: the stream that suppresses them. Both
  have the grouping key type `TKey`. [XML:WhereNotExists]
- `leftKeySelector`, `rightKeySelector` (W1, W3): each computes a join key of type `TJoinKey`
  from a payload: "Similar to join, the user provides delegates to determine a mapping key for
  each payload." [INT p.15; XML:WhereNotExists]
- `postPredicate` (W3): a function of a left and a right payload. Not described: A2.

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Conventions (decided by the owner)

Two, entered in `RULINGS.md` and entered here as pointers to where their wording lives: conventions
RG51 and RG71. (This section: added by ruling of 2026-12-11, for `RULINGS.md` RG35, Decides, item 1; RG71 added by
ruling of 2026-12-17.)

- **Convention RG51. For a join key of type `int`, with W1 and no comparer supplied by the
  caller, two keys are equal exactly when they are the same integer value, as RG46 says for
  Join (A1, for W1 and `int` keys only). Added by ruling of 2026-12-11.** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG51 (heading, and Decides, items 1 and 2), and
  it stays there; the point it answers is A1, and R4 points to it. Ruled by the owner, 2026-12-11
  (his ruling of 23:12, item 1a), and a CONVENTION by that ruling, which is its ground (RG51,
  Basis). A1 stays open for a null key, for every other key type and for W3 (RG51, heading); for a
  non-null `string` key with W1 and no comparer, RG71 has since answered it (added by ruling of 2026-12-17).
  [`RULINGS.md` RG51]
- **Convention RG71. For a join key of type `string` that is not null, with W1 and no comparer
  supplied by the caller, two keys are equal exactly when they are the same sequence of UTF-16 code
  units, as RG49 says for Join and GroupApply (A1, for W1 and a non-null `string` only). Added by
  ruling of 2026-12-17.** A pointer, not a restatement: the wording is in `RULINGS.md` RG71 (heading,
  and Decides, items 1 and 2), and it stays there; the point it answers is A1. A CONVENTION by the
  owner's ruling of 2026-12-17 08:15. [`RULINGS.md` RG71]

## Rules

A right event `r` *matches* a left event `l` when both have the same grouping key (R6) and the
join condition holds for the pair (R4 or R5).

- **R1.** The output holds left payloads only, unchanged, with the grouping key of their left
  event. No right payload reaches the output. WhereNotExists outputs "only those events received
  on their left input that do not join with an event received on the right".
  [INT p.15; XML:WhereNotExists]
- **R2.** For every key `k` and time `t`, the output snapshot for `k` at `t` is the sub-multiset
  of the left snapshot for `k` at `t` made of the payloads `a` for which no `b` in the right
  snapshot for `k` at `t` satisfies the join condition with `a`. (inferred from "left anti-semi
  join", from the join it negates, in which a pair joins when it "has the same key and overlaps
  temporally", and from model M9. The algorithm of INT p.15 gives the same: an end edge when the
  first matching right event arrives, a start edge when the count of matching right events
  "drops to zero".) [XML:WhereNotExists; INT p.14, p.15; model M7, M9]
- **R3.** A left event `[ls, le)` therefore comes out for exactly those times `t` in `[ls, le)` at
  which no matching right event is alive (`rs <= t < re`). It can come out whole, in part, in
  several separate parts, or not at all. (inferred from R2.) [INT p.15; model M2, M7]
- **R4.** (W1.) The join condition is that `leftKeySelector(l.payload)` equals
  `rightKeySelector(r.payload)`. (inferred: W1 takes two selectors and no predicate, and the
  selectors "determine a mapping key for each payload", as in Join.) Which equality: A1. (Added
  by ruling of 2026-12-11: for a join key of type `int`, with W1 and no comparer supplied by the
  caller, A1 is answered by convention RG51: two keys are equal exactly when they are the same
  integer value. A pointer, not a restatement: the wording is in `RULINGS.md` RG51.)
  [XML:WhereNotExists; INT p.15; `Join.md` R5]
- **R5.** (W2.) The join condition always holds: every right event with the same grouping key
  matches. [XML:WhereNotExists]
- **R6.** Events match only when their grouping keys (`TKey`) are equal. On an ungrouped stream
  this is always so. (inferred from the signature, where both inputs and the output share
  `TKey`, and from model M14.) [XML:WhereNotExists; `Join.md` R7; model M12, M14]
- **R7.** Only whether a matching right event is alive counts, not how many: the right input is
  kept in "a data structure that counts the number of occurrences of a mapping key", and a left
  event is output again only when "the resulting occurrence count drops to zero". Each left
  event is decided on its own, and left events with equal payloads stay separate. (the last
  sentence is inferred.) [INT p.15; model M11]
- **R8.** A matching right event suppresses from `rs`, included, to `re`, excluded. One that ends
  at `ls` does not suppress `l` at `ls`; one that starts at `le` has no effect on `l`; one that
  starts at `ls` suppresses `l` from its first instant. (inferred from R2 and model M7.)
  [model M2, M7; INT p.15]
- **R9.** The output snapshots depend only on the input snapshots: snapshot-equivalent inputs
  give snapshot-equivalent outputs, whether an input event is an interval or a pair of edges.
  (inferred from R2.) [QWG p.26; model M25, M27]
- **R10.** The first output for a left event that starts at `t` is not produced until time on the
  right input has moved past `t`: "Only when time progresses on the right input is a scan
  performed to search for any newly inserted left events that do not join with any event on the
  right to output an initial start edge." This limits when output appears, not what R2 defines.
  [INT p.15; model M20, M32]
- **R11.** The output is in non-decreasing sync time order. The order among output events with
  equal sync time is not fixed by any source. [INT p.10; model M6, MA5]

## Event form

- INT p.15 describes the output as edges: "an initial start edge" for a left event with no
  matching right event; "the output of an end edge" for the joining left events when a right
  start edge is "the first occurrence of that key"; "the output of a start edge" again when the
  count drops to zero. So each uninterrupted part of R3 is one output event with the left
  payload, and one left event can give several output events. (the last sentence is inferred.)
  [INT p.15]
- When a left event that is being output ends, R3 implies that its output ends at `le`. INT p.15
  does not describe this step, a left interval event, or a right interval event: A4.
- TRILL14 p.8 Table 2 lists WhereNotExists with "No variants": no stream property is said to
  select another form of the operator.

## Edge cases

- **Empty input.** Empty `left`: no output data events. Empty `right`: every left event comes out
  with its whole lifetime (R2).
- **Simultaneous timestamps.** A matching right event that starts with the left event suppresses
  it from the start (R8). Matching right events that meet at `t`, one ending and one starting,
  leave no gap at `t`: the right snapshot is non-empty at `t` and across the span the two cover
  (R2), and the left event contributes nothing at `t`
  (A3, withdrawn).
- **Intervals touching at a boundary.** R8.
- **A single event.** On the left only: it comes out whole. On the right only: no output.
- **Punctuation only.** No output data events. Punctuations emitted: A5.
- **Events that never end.** An unbounded left event with no matching right event gives an
  unbounded output event. A matching right event that never ends suppresses the left event from
  `max(ls, rs)` onwards for good (R3).
- **Extreme parameter values.** There is no numeric parameter. Null keys: A1.

## Ambiguities

- **A1. How are join keys compared?** (W1, W3.) (Answered for an `int` join key of W1 by
  convention RG51; this parenthesis is added by ruling of 2026-12-11. For a join key of type
  `int`, with W1 and no comparer supplied by the caller, two keys are equal exactly when they are
  the same integer value, as RG46 says for Join: the wording is in `RULINGS.md` RG51 (heading,
  and Decides, items 1 and 2). It is a CONVENTION by that ruling, which is its ground: two
  checkers found it not derived (RG51, Basis). The entry names no reading as chosen. This point
  stays open for a null key, for key types other than `int` and `string`, for a key for
  which the caller has supplied a comparer, and for W3. Answered for a non-null `string` join key
  of W1, with no comparer supplied by the caller, by convention RG71: two keys are equal exactly when they are the same sequence of UTF-16
  code units, as RG49 says for Join and GroupApply; the wording is in `RULINGS.md` RG71 (this sentence,
  and "key types other than `int` and `string`", which replaces "every other key type": added by ruling of
  2026-12-17).
  The text below is as it stood.)
  No overload takes a comparer, and no source says
  which equality applies to `TJoinKey` or whether two null keys are equal. Readings, as in
  `Join.md` A1: (a) the default equality of `TJoinKey`; (b) a comparer the caller attached, by
  `XML:EqualityComparer` ("Sets a selected-substream equality comparer for the stream") or on the
  key type; (c) the stream's key equality comparer, which `Join.md` R15 takes for Join. R15 was
  decided by the owner for Join and is not extended here. These readings are candidates, not a
  complete list: no source assigns an equality to this operator, and the sources exclude no
  other. So a residual reading stands beside them: (d) an equality chosen in a way no source
  describes. Which input's comparer: `SetProperty.md` A3.
- **A2. W3: what does `postPredicate` do?** This entry records the state of the sources, not a
  choice between sourced readings: the summary and the parameter's description are empty, and
  no prose source mentions the overload, so the sources do not define W3. One candidate
  semantics, (a): `r` matches `l` when the join keys are equal and
  `postPredicate(l.payload, r.payload)` is true; R2 and R3 then hold with that condition. For
  (a) there is only the parameter's name and type; the sources state no semantics for W3 and
  exclude none. `XML:LeftOuterJoin` has an overload with a parameter of the same name, also
  undescribed. While this is open, this file fixes no output of W3: R1, R6, R10 and R11 only
  bound it, and they rest on the general account of the operator on INT p.15, which does not
  mention W3.
- **A3.** (withdrawn: settled. It asked what is output at an
  instant `t` where two matching right events meet. Reading (a) stands: the left event
  contributes nothing at `t`, since the left event is suppressed at every time the two right events cover, `t` among
  them (R2). Reading (b), a start edge and an
  end edge at `t`, is set aside: that is an event `[t, t)`, which model M3 excludes (`Vs < Ve`),
  and an end edge cannot carry it: "When other-time is less than sync-time, it is an end-edge"
  (TRILL14 p.6). The order in which the operator handles the right end edge and the right start
  edge at `t` is still not stated (INT p.15; model MA5); under R2 it does not bear on the
  output.)
- **A4. Physical form.** INT p.15 speaks only of start and end edges. Reading (a): every output
  event is a start edge, with an end edge if it ends. Reading (b): an interval is output where
  the end is known. No source says whether parts that meet are coalesced. The readings are
  snapshot-equivalent. They are candidates, not a complete list: the sources exclude no other
  encoding with the same snapshots, so a residual reading stands beside them, (c) some other
  mix of intervals and edges. None of the readings is a delivery policy: when each physical
  event is produced is fixed only as far as R10 and R11 go.
- **A5. Punctuations.** Model MA4. No source says which punctuations WhereNotExists emits.
- **A6. Selectors and predicate.** No source says how often one is evaluated, or covers one that
  throws, is not a pure function, or receives a null payload (as `Join.md` A7).

## Source differences

- **C1.** The W1 summary speaks of "the passed in predicate"; W1 takes two key selectors and no
  predicate.
- **C2.** INT p.15 says these operators "assume that the key of the stream is the equijoin
  attribute"; `XML:WhereNotExists` keeps `TKey` and `TJoinKey` apart (as `Join.md` C2).
- **C3.** TRILL14 p.8 Table 2 names "WhereExists" beside WhereNotExists; the XML extract has no
  entry of that name.

## Sources consulted

- `XML:WhereNotExists`, `XML:LeftOuterJoin`, `XML:EqualityComparer`, `XML:KeyEqualityComparer`,
  `XML:DeterministicWithinTimestamp`.
- INT p.10, p.14-15. TRILL14 p.6-8. QWG p.10-11, p.25-26 (QWG does not mention WhereNotExists).
  CEDR07 p.10 (names "difference" without defining it). BP, UDA, HA, ING: searched; nothing found.
- `_temporal-model.md`, `Join.md`, `GroupApply.md`, `RULINGS.md`, `SetProperty.md`. (`RULINGS.md`
  and `SetProperty.md` added by the advisor's adjudication of 2026-12-20 01:59 under the owner's
  word of 2026-12-18 18:38: this file cites them. The opening's "Builds on" list is left as it is.)
