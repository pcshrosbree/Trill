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

Preconditions on the lambdas a query passes to it (K3; K1 and K2 take none): `RULINGS.md` RG39, RG40
(ruled by the owner, 2026-12-04). A pointer, not a restatement: the wording is there. (The
parenthesis "(K3; K1 and K2 take none)" added at pin ar by the advisor's adjudication of 2026-12-20
07:01 under the owner's word of 2026-12-18 18:38.)

## Conventions (decided by the owner)

Two, entered in `RULINGS.md` and entered here as pointers to where their wording lives:
conventions RG85 and RG86. (This section added at the pin after pin as by the advisor's
adjudication of 2026-12-20 13:58 under the owner's word of 2026-12-18 18:38, as `RULINGS.md` RG35
asks.)

- **Convention RG85, ruled by the owner on 2026-12-20 (13:16).** A pointer, not a restatement: the
  wording is in A4 and in `RULINGS.md` RG85, and it stays there.
- **Convention RG86, ruled by the owner on 2026-12-20 (13:16).** A pointer, not a restatement: the
  wording is in `RULINGS.md` RG86, and it stays there; the point it answers is A1.

## Rules

- **R1.** Each left event gives exactly one output event, with the same start, payload and grouping
  key; only its end can change, and only to an earlier time (under K1, for the values of `limit`
  that A4 covers, A4's readings instead): "The output is all the events on the left, possibly with
  shorter lifetimes." (The parenthesis "(under K1, for the values of `limit` that A4 covers, A4's
  readings instead)" added at pin ar by the advisor's adjudication of 2026-12-20 07:01 under the
  owner's word of 2026-12-18 18:38.) [QWG p.13; XML:ClipEventDuration]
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
  `rightKeySelector(r.payload)`. Which equality: A1. (Added at the pin after pin as by the owner's
  word of 2026-12-20 13:16, item 5, a CONVENTION: for a join key of type `int`, or a non-null join
  key of type `string`, with K3 and no comparer supplied by the caller, A1 is answered by
  convention RG86: two `int` keys are equal exactly when they are the same integer value, and two
  non-null `string` keys exactly when they are the same sequence of UTF-16 code units. A pointer,
  not a restatement: the wording is in `RULINGS.md` RG86.) [QWG p.13; XML:ClipEventDuration]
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
  input event starts (R1; under K1, for the values of `limit` that A4 covers, A4's readings
  instead). Under K2 and K3 the start of an output event is output when its left event is processed:
  "As events are received on the left, the operator outputs a corresponding start edge". No source
  makes it wait for time on the right input to move past that start, as `WhereNotExists.md` R10
  does. It is still not produced before time has reached that start on both inputs: "Output will not
  be produced unless data is received on both inputs". (the last sentence is inferred, as model M20
  is.) (That the start of the output event for a left event is given when the operator processes
  that event rests on INT p.15 and model M32. Its limits: this rule's last sentence and model M20's
  gate are inferred, and QWG p.27's "output may be delayed while batches are forming" is about
  delivery through the system, not about when output is produced.) (The note from "That the start of
  the output" to "when output is produced." added by the advisor's adjudication of 2026-12-20 07:20
  under the owner's word of 2026-12-18 18:38, on QV: three blind readers of two families, each alone
  and each with its plant caught, found that the sources fix when the output for a left event is
  given.) (The words "the start of the output event" in place of "the output" in the note's first
  sentence, and the note's range begun at "That the start of the output", by the advisor's
  adjudication of 2026-12-20 07:50 under the owner's word of 2026-12-18 18:38.) (The words "; under
  K1, for the values of `limit` that A4 covers, A4's readings instead" added to the first sentence
  at pin as by the advisor's adjudication of 2026-12-20 09:12 under the owner's word of 2026-12-18
  18:38, as R1 has them.) [INT p.10, p.15; QWG p.27; model M6, M20, M32]

## Event form

- (K2, K3.) INT p.15 describes edges: a start edge when the left event is received, and an end
  edge, at `c(l)`, when a right event joins it. The logical end of every output event is fixed
  by R1 to R3; INT p.15 does not say which physical events carry it for a left interval event,
  at a left event's own end, or for an event never clipped: A3. [INT p.15]
- (K1.) No source describes the events emitted: A3.
- The operator never merges or splits events (R1; under K1, for the values of `limit` that A4
  covers, A4's readings instead). TRILL14 p.8 Table 2 lists Clip with "No variants". (The words ";
  under K1, for the values of `limit` that A4 covers, A4's readings instead" added at pin as by the
  advisor's adjudication of 2026-12-20 09:12 under the owner's word of 2026-12-18 18:38, as R1 has
  them.)

## Edge cases

- **Empty input.** Empty left: no output (under K1 with a `limit` of zero or below, A4: an error
  when the query is built is one of its readings). Empty right (K2, K3): every left event is
  unchanged. (The parenthesis added at pin ar by the advisor's adjudication of 2026-12-20 07:01
  under the owner's word of 2026-12-18 18:38.)
- **Simultaneous timestamps.** A right event starting with a left event does not clip it (R4). Left
  events with the same start, the same grouping key and (K3) equal join keys have the same `c(l)`
  (each is clipped there only if its own end is later, R3); under K3, left events whose join keys
  differ can have different ones, since the selectors are "used in the equality predicate that
  matches events on the left and events on the right" (R3, R6). Several qualifying right events with
  the same start give that one time. (The words "have the same `c(l)` (each is clipped there only if
  its own end is later, R3)" in place of "are clipped at the same `c(l)`", by the advisor's
  adjudication of 2026-12-20 07:50 under the owner's word of 2026-12-18 18:38.)
- **Intervals touching at a boundary.** A qualifying right event that starts at `le` changes nothing
  (R3). Left events that meet give separate output events, each ending where R1 to R3 end it (under
  K1, for the values of `limit` that A4 covers, A4's readings instead). (The sentence "Left events
  that meet give separate output events, …" in place of "Left events that meet stay separate, each
  with its own end (R1).", at pin as by the advisor's adjudication of 2026-12-20 09:12 under the
  owner's word of 2026-12-18 18:38: "its own end" was read as the left event's first end.)
- **A single event.** Unchanged, also when the one stream is both inputs (R4); under K1, R2.
- **Punctuation only.** No output data events (under K1 with a `limit` of zero or below, A4).
  Punctuations: A5. (The parenthesis added at pin ar by the advisor's adjudication of 2026-12-20
  07:01 under the owner's word of 2026-12-18 18:38.)
- **Events that never end.** Clipped at `c(l)`, or left unbounded (R3); under K1 finite where
  R2 applies, and otherwise A4.
- **Extreme parameter values.** `limit` at least the event's length: unchanged (R2) where
  `Vs + limit` is below `InfinitySyncTime`; otherwise A4. `limit` zero or negative, or with
  `Vs + limit` at or beyond `InfinitySyncTime` or beyond the range of `long`: A4. `c(l) = ls + 1`
  gives a lifetime of one chronon. (The words "where `Vs + limit` is below `InfinitySyncTime`;
  otherwise A4" added at pin ar by the advisor's adjudication of 2026-12-20 07:01 under the owner's
  word of 2026-12-18 18:38.) (The words from "`limit` zero or negative, or with" to "beyond the
  range of `long`: A4." in place of "`limit` zero, negative or very large: A4.", by the advisor's
  adjudication of 2026-12-20 07:50 under the owner's word of 2026-12-18 18:38.)

## Ambiguities

- **A1. How are join keys compared?** (K3.) (Answered by convention RG86, with no comparer from
  the caller, for a join key of type `int` and for a non-null `string` join key: RG51 and RG71
  extend to K3. A pointer, not a restatement: the wording is in `RULINGS.md` RG86. This point stays
  open for a null key, for every other key type and for a key for which the caller has supplied a
  comparer. This parenthesis added at the pin after pin as by the owner's word of 2026-12-20 13:16,
  item 5, a CONVENTION
  (`[withheld: record/OWNER-WORDS-20261220-1316-six-items-seat-m29-rg59-empty-lifetime-k3-keys-c4.md]`). The text
  below is as it stood.) As `WhereNotExists.md` A1: the default equality of
  `TJoinKey`, a comparer the caller attached, or the stream's key equality comparer (`Join.md`
  R15, decided for Join only). These are candidates, not a complete list: the K3 summary's "A
  fast join key comparer is passed in for efficiency" comes with no comparer parameter and no
  rule for choosing one, and the sources exclude no other equality. So a residual reading
  stands beside them: an equality chosen in a way no source describes. Null keys: not said.
  Which input's comparer: `SetProperty.md` A3.
- **A2.** (withdrawn: settled as R5. It asked whether a right end
  edge clips. Reading (a) stands: only a right event's start counts, since the left event "is
  truncated by the first event on the right whose Vs occurs after the event on the left", and
  an end edge is no event's start: where its time is also another right event's `Vs`, as for
  events that meet (model M24 (b)), that event's start is what counts (R3). Reading (b), that any
  right physical event with a later
  sync time clips, an end edge included, is set aside: it would make the logical output depend
  on whether a right event is given as an interval or as edges, against "specifying the input as
  edge events instead of interval events has no real impact on the query result" (QWG p.26;
  model M27). Its one support was "As events are received on the right" (INT p.15), which does
  not name end edges. (The words from "an end edge is no event's start" to "(R3)" in place of "an
  end edge's time is no event's `Vs`", at the pin after pin as by the advisor's adjudication of
  2026-12-20 12:42 under the owner's word of 2026-12-18 18:38: by model M24 (b) an end edge's time
  can be another event's `Vs`.))
- **A3. Physical form.** Reading (a): every output event is a start edge, with an end edge where it
  ends. Reading (b): an interval where the end is known when the event is output (always, under K1
  on interval input). No source says which physical events a left end edge causes. This is about
  encoding and delivery only: the logical end of every output event is fixed by R1 to R3, so an
  unclipped finite left event ends at its own end, except under K1 for the values of `limit` that A4
  covers, where the logical output is open among A4's readings. Readings (a) and (b) give the same
  logical events (R1); an encoding that merges output events that meet, or splits one, is not among
  them (R1; Event form). (K2, K3.) Whether an output event may be given as one interval is not
  decided: on one reading, the start of the output for a left event is given when that event is
  processed (R12), and by model M20, which is inferred, the end of an event longer than one tick is
  not then known; on the other, no source says what the operator knows of the right input at that
  step, or which form it may use when the end is known. (Blind readers of two families split between
  the two, QV.) Whether an event one tick long may be given as one interval is not decided either:
  no reader found it established or excluded. (K1.) No source describes the events emitted, and
  neither form is established or excluded. (The sentences from "The readings give the same logical
  events" to "neither form is established or excluded." in place of one that read
  "Snapshot-equivalent." by the advisor's adjudications of 2026-12-20 07:20 and 07:26 under the
  owner's word of 2026-12-18 18:38, on QV: three blind readers of two families, each alone and each
  with its plant caught, found that the sources exclude an encoding that merges or splits output
  events, split on whether a K2 or K3 output event may be one interval, and did not agree that
  either form is established under K1.) (The words "the start of the output for a left event is
  given when that event is processed" in place of "the output for a left event is given when it is
  processed", and the parenthesis "(under K1, for the values of `limit` that A4 covers, by A4's
  readings)", by the advisor's adjudication of 2026-12-20 07:50 under the owner's word of 2026-12-18
  18:38.) (That parenthesis removed, and the words "; under K1, for the values of `limit` that A4
  covers, the logical output is open among A4's readings" added after "ends at its own end", by the
  advisor's adjudication of 2026-12-20 08:05 under the owner's word of 2026-12-18 18:38.) (The words
  ", except under K1 for the values of `limit` that A4 covers, where" in place of "; under K1, for
  the values of `limit` that A4 covers,", at pin as by the advisor's adjudication of 2026-12-20
  09:12 under the owner's word of 2026-12-18 18:38; the note of 08:05 above quotes the words as they
  then stood.) (The words "Readings (a) and (b)" in place of "The readings", at pin as by the
  advisor's adjudication of 2026-12-20 09:12 under the owner's word of 2026-12-18 18:38: the nearest
  readings before them were A4's. The notes of 07:20 and 07:26 above quote the sentence's first
  words as they then stood.)
- **A4. Values of `limit`.** Zero or negative gives `Ve <= Vs`, invalid by model M3: an error, when
  the query is built or when it runs, or the event dropped. A third thing an engine might do, pass
  the event with that lifetime, is not a reading of the logical output: such an event is no valid
  logical event (model M3, `Vs < Ve`) and is in no snapshot, so it would be output that does not
  conform to the model (`RULINGS.md` RG85, a CONVENTION, the owner's). For `limit > 0`,
  `Vs + limit` at or beyond `InfinitySyncTime`, or beyond the range of `long`, for an event that
  ends, which is shorter than `limit` there, as for one that never ends: capped at ∞, which leaves
  the end at `Ve`; capped at `MaxSyncTime` (model M29), which gives the end `min(Ve, MaxSyncTime)`
  (for `Vs = MaxSyncTime` that end is `Vs`: an empty lifetime, invalid by model M3; delivering it
  is no reading of the logical output, and the cap's outcome for that event stays open, RG85); an
  error; or wrapped. No source says. In both cases the outcomes listed are
  candidates,
  not a complete list: the K1 summary says only "truncated by a maximum event length", and the
  sources exclude no other handling. So a residual reading stands in each case: some other handling
  that no source describes. (What the query delivers before an error: `RULINGS.md` RG59, Decides 5,
  a pointer added at the pin after pin as.) (The words "when the query is built or when it runs",
  and the words from "for an event no longer than `limit`" to "an error; or wrapped." in place of
  "capped, an error, or wrapped.", at pin ar by the advisor's adjudication of 2026-12-20 07:01 under
  the owner's word of 2026-12-18 18:38.) (The words "at or beyond `InfinitySyncTime`, or beyond the
  range of `long`" in
  place of "beyond `long` or at `InfinitySyncTime`", the parenthesis "(for `Vs = MaxSyncTime` that
  end is `Vs`: an empty lifetime, invalid by model M3)", and the end of the note before given as "an
  error; or wrapped.", by the advisor's adjudication of 2026-12-20 07:50 under the owner's word of
  2026-12-18 18:38.) (The words "For `limit > 0`," added at the start of the second case by the
  advisor's adjudication of 2026-12-20 08:05 under the owner's word of 2026-12-18 18:38.)
  (The words "an event that ends, which is shorter than `limit` there, as for one that never ends"
  in place of "an event no longer than `limit` as for a longer one", at the pin after pin as by the
  advisor's adjudication of 2026-12-20 12:42 under the owner's word of 2026-12-18 18:38: with
  `Vs + limit` at or beyond `InfinitySyncTime`, only an event that never ends is longer than
  `limit`. The note of 2026-12-20 07:01 above quotes the words as they then stood.)
  (The words "(`RULINGS.md` RG85, a CONVENTION, the owner's)" and "; delivering it is no reading
  of the logical output, and the cap's outcome for that event stays open, RG85" added at the pin
  after pin as by the owner's word of 2026-12-20 13:16, item 4, a CONVENTION, `RULINGS.md` RG85
  (`[withheld: record/OWNER-WORDS-20261220-1316-six-items-seat-m29-rg59-empty-lifetime-k3-keys-c4.md]`).)
- **A5. Punctuations.** Model MA4.
- **A6. Selectors.** (K3.) As `Join.md` A7. (The mark "(K3.)" added at pin ar by the advisor's
  adjudication of 2026-12-20 07:01 under the owner's word of 2026-12-18 18:38.)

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
- `_temporal-model.md`, `Join.md`, `AlterEventDuration.md`, `RULINGS.md`, `SetProperty.md`,
  `WhereNotExists.md`. (`RULINGS.md`, `SetProperty.md` and `WhereNotExists.md` added by the
  advisor's adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file
  cites them. The opening's "Builds on" list is left as it is.)
