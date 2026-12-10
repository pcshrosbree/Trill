# ClipEventDuration

Builds on `_temporal-model.md` (`M7` and the like), `Join.md` and `AlterEventDuration.md`.
`(inferred from ...)` marks a rule that the cited text implies but does not state.

## Signature

From `XML:ClipEventDuration`, three overloads.

**K1**, a constant: "Passes a truncated version of each event, where the event is truncated by a
maximum event length."

```csharp
public static IStreamable<TKey, TPayload> ClipEventDuration<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long limit)
```

**K2**, by a second stream: "Passes a truncated version of each event on the left, where the left
event is truncated by the first event on the right whose Vs occurs after the event on the left.
There is no restriction on join condition."

```csharp
public static IStreamable<TKey, TPayload> ClipEventDuration<TKey, TPayload, TClip>(
    this IStreamable<TKey, TPayload> source,
    IStreamable<TKey, TClip> clip)
```

**K3**, by a second stream with key selectors: the first sentence of K2, continued "whose join
condition is met, and where the keys for both streams match. A fast join key comparer is passed
in for efficiency."

```csharp
public static IStreamable<TKey, TLeft> ClipEventDuration<TKey, TLeft, TRight, TJoinKey>(
    this IStreamable<TKey, TLeft> left,
    IStreamable<TKey, TRight> right,
    Expression<Func<TLeft, TJoinKey>> leftKeySelector,
    Expression<Func<TRight, TJoinKey>> rightKeySelector)
```

Below, *left* is `source` or `left`, and *right* is `clip` or `right`. R1, R11 and R12 apply to
all overloads; R2 to K1; R3 to R5 and R8 to R10 to K2 and K3; R6 to K3; R7 to K2.

## Parameters

- `limit` (K1): "a maximum event length", in ticks. Values: A4. [XML:ClipEventDuration]
- `clip`, `right`: the stream whose events cut left events short. Same grouping key type.
- `leftKeySelector`, `rightKeySelector` (K3): "Like join, there are two selectors, one for the
  left stream and one for the right", "used in the equality predicate that matches events on the
  left and events on the right". [QWG p.13]

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

- **R1.** Each left event gives exactly one output event, with the same start, payload and
  grouping key; only its end can change, and only to an earlier time: "The output is all the
  events on the left, possibly with shorter lifetimes." [QWG p.13; XML:ClipEventDuration]
- **R2.** (K1.) For `limit > 0` with `Vs + limit` below `InfinitySyncTime`, the output lifetime
  of `[Vs, Ve)` is `[Vs, min(Ve, Vs + limit))`: an event no longer than `limit` is unchanged,
  and an unbounded one becomes `[Vs, Vs + limit)`. Other values of `limit`: A4. (inferred
  from "truncated by a maximum event length". CEDR07 p.11 defines a window operator of this form,
  with duration `min(Ve-Vs, wl)`, which "clips the validity interval of its input"; no source
  says that K1 is that operator.) [XML:ClipEventDuration; CEDR07 p.11]
- **R3.** (K2, K3.) A right event `r` *qualifies* for a left event `l = [ls, le)` when it has the
  same grouping key (R8), the join condition holds (R6 or R7), and `rs > ls`. Let `c(l)` be the
  smallest `rs` among the qualifying events. The output lifetime is `[ls, min(le, c(l)))`, and
  `[ls, le)` when none qualifies: the operator clips a lifetime "using the first qualifying
  event from a (potentially) different stream with a later timestamp", and events
  "remain unclipped, because there were no subsequent matching events". (That a qualifying event
  with `rs >= le` changes nothing is inferred from "possibly with shorter lifetimes" and from
  "the first subsequent event on the right whose lifetime overlaps".)
  [XML:ClipEventDuration; QWG p.13]
- **R4.** (K2, K3.) "Later" is strict. A right event with `rs = ls` does not clip `l`, and one
  with `rs < ls` does not either, even if it is still alive at `ls`: "whose Vs occurs after the
  event on the left"; "only events received on the right at a later timestamp can join to events
  received on the left. As a result, no right state must be maintained." (QWG p.13 Figures 29
  and 30 pass one stream as both inputs, and no event there is clipped by itself.)
  [XML:ClipEventDuration; INT p.15; QWG p.13]
- **R5.** (K2, K3.) Of a right event only its start time, its grouping key and (K3) its join key
  are used; its end and the rest of its payload are not. (inferred from "whose Vs occurs after"
  and "no right state must be maintained".) A right end edge does not clip: it ends an event
  whose `Vs` is unchanged, and is not an event with a later `Vs` (A2, withdrawn).
  [XML:ClipEventDuration; INT p.15; QWG p.26; model M5, M27]
- **R6.** (K3.) The join condition is that `leftKeySelector(l.payload)` equals
  `rightKeySelector(r.payload)`. Which equality: A1. [QWG p.13; XML:ClipEventDuration]
- **R7.** (K2.) There is no join condition: every right event with the same grouping key and a
  later start qualifies. [XML:ClipEventDuration]
- **R8.** (K2, K3.) Events qualify only when their grouping keys (`TKey`) are equal. (inferred
  from the signature and model M14, as `Join.md` R7.) [XML:ClipEventDuration; model M12, M14]
- **R9.** (K2, K3.) "we match each event on the left with at most one event on the right", but
  one right event may clip any number of left events: "All joining left events will be removed
  from the map and output an end edge." [QWG p.13; INT p.15]
- **R10.** (K2, K3.) A clip is permanent: a clipped event does not resume when the right event
  ends, and later right events do not affect it. Clip is for "permanently clipping an event
  received on the left when a future right event successfully joins with it". [INT p.15]
- **R11.** The operator is defined on events, not on snapshots: it reads start times, so
  snapshot-equivalent inputs need not give snapshot-equivalent outputs. (inferred from R2 to R4.)
  A left event given as a start edge and an end edge has the logical output of the same event
  given as an interval. (inferred from "specifying the input as edge events instead of interval
  events has no real impact on the query result".) [QWG p.26; model M5, M26, M27]
- **R12.** The output is in non-decreasing sync time order, and each output event starts when its
  input event starts (R1). Under K2 and K3 the start of an output event is output when its left
  event is processed: "As events are received on the left, the operator outputs a corresponding
  start edge". No source makes it wait for time on the right input to move past that start, as
  `WhereNotExists.md` R10 does. It is still not produced before time has reached that start on
  both inputs: "Output will not be produced unless data is received on both inputs". (the last
  sentence is inferred, as model M20 is.) [INT p.10, p.15; QWG p.27; model M6, M20, M32]

## Event form

- (K2, K3.) INT p.15 describes edges: a start edge when the left event is received, and an end
  edge, at `c(l)`, when a right event joins it. The logical end of every output event is fixed
  by R1 to R3; INT p.15 does not say which physical events carry it for a left interval event,
  at a left event's own end, or for an event never clipped: A3. [INT p.15]
- (K1.) No source describes the events emitted: A3.
- The operator never merges or splits events (R1). TRILL14 p.8 Table 2 lists Clip with "No
  variants".

## Edge cases

- **Empty input.** Empty left: no output. Empty right (K2, K3): every left event is unchanged.
- **Simultaneous timestamps.** A right event starting with a left event does not clip it (R4).
  Left events with the same start, the same grouping key and (K3) equal join keys are clipped
  at the same `c(l)`; under K3, left events whose join keys differ can have different ones,
  since the selectors are "used in the equality predicate that matches events on the left and
  events on the right" (R3, R6). Several qualifying
  right events with the same start give that one time.
- **Intervals touching at a boundary.** A qualifying right event that starts at `le` changes
  nothing (R3). Left events that meet stay separate, each with its own end (R1).
- **A single event.** Unchanged, also when the one stream is both inputs (R4); under K1, R2.
- **Punctuation only.** No output data events. Punctuations: A5.
- **Events that never end.** Clipped at `c(l)`, or left unbounded (R3); under K1 finite where
  R2 applies, and otherwise A4.
- **Extreme parameter values.** `limit` at least the event's length: unchanged (R2). `limit`
  zero, negative or very large: A4. `c(l) = ls + 1` gives a lifetime of one chronon.

## Ambiguities

- **A1. How are join keys compared?** (K3.) As `WhereNotExists.md` A1: the default equality of
  `TJoinKey`, a comparer the caller attached, or the stream's key equality comparer (`Join.md`
  R15, decided for Join only). These are candidates, not a complete list: the K3 summary's "A
  fast join key comparer is passed in for efficiency" comes with no comparer parameter and no
  rule for choosing one, and the sources exclude no other equality. So a residual reading
  stands beside them: an equality chosen in a way no source describes. Null keys: not said.
  Which input's comparer: `SetProperty.md` A3.
- **A2.** (withdrawn: settled as R5. It asked whether a right end
  edge clips. Reading (a) stands: only a right event's start counts, since the left event "is
  truncated by the first event on the right whose Vs occurs after the event on the left", and
  an end edge's time is no event's `Vs`. Reading (b), that any right physical event with a later
  sync time clips, an end edge included, is set aside: it would make the logical output depend
  on whether a right event is given as an interval or as edges, against "specifying the input as
  edge events instead of interval events has no real impact on the query result" (QWG p.26;
  model M27). Its one support was "As events are received on the right" (INT p.15), which does
  not name end edges.)
- **A3. Physical form.** Reading (a): every output event is a start edge, with an end edge where
  it ends. Reading (b): an interval where the end is known when the event is output (always,
  under K1 on interval input). No source says which physical events a left end edge causes. This
  is about encoding and delivery only: the logical end of every output event is fixed by R1 to
  R3, so an unclipped finite left event ends at its own end. Snapshot-equivalent.
- **A4. Values of `limit`.** Zero or negative gives `Ve <= Vs`, invalid by model M3: an error,
  or the event dropped. A third thing an engine might do, pass the event with that lifetime,
  is not a reading of the logical output: such an event is no valid logical event (model M3,
  `Vs < Ve`) and is in no snapshot, so it would be output that does not conform to the model.
  `Vs + limit` beyond `long` or at
  `InfinitySyncTime`: capped, an error, or wrapped. No source says. In both cases the outcomes
  listed are candidates, not a complete list: the K1 summary says only "truncated by a maximum
  event length", and the sources exclude no other handling. So a residual reading stands in
  each case: some other handling that no source describes.
- **A5. Punctuations.** Model MA4.
- **A6. Selectors.** As `Join.md` A7.

## Source differences

- **C1.** The K3 summary says "A fast join key comparer is passed in for efficiency"; no overload
  has a comparer parameter.
- **C2.** INT p.15 calls Clip "a restricted form of WhereNotExists". By R4 and R10 its output is
  not that of `WhereNotExists.md` R2 on the same inputs. The same page says of both operators
  that they "output only those events received on their left input that do not join with an
  event received on the right"; by R1 and R3 Clip outputs every left event, a joined one with
  the part of its lifetime before the clip. R3 and R10 follow that page's detailed account of
  Clip ("outputs a corresponding start edge", then "an end edge") and QWG p.13.
- **C3.** QWG p.13 adds "whose lifetime overlaps"; the XML summaries name only the right event's
  `Vs`. A right event that starts inside `[ls, le)` overlaps it, so the two agree.

## Sources consulted

- `XML:ClipEventDuration`, `XML:ClipByConstantPlanNode`, `XML:WhereNotExists`,
  `XML:ExtendLifetime`, `XML:EqualityComparer`.
- QWG p.12-14, p.20-22, p.25-27. INT p.10, p.14-15. TRILL14 p.7-8. CEDR07 p.10-11.
- `_temporal-model.md`, `Join.md`, `AlterEventDuration.md`.
