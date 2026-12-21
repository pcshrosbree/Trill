# ExtendLifetime

Builds on `_temporal-model.md` (`M7` and the like) and on `AlterEventDuration.md` (`AED`).
`(inferred from ...)` marks a rule that the cited text implies but does not state. The only
source for this operator's behaviour is one XML sentence, the method's summary (the extract's
other entry, `ExtendLifetime,`, adds "Extend the lifetime of the events in the stream" and
nothing more). QWG, INT, ING, BP, UDA, HA, TRILL14 and CEDR07 do not name it. (The words from
", the method's summary" to "and nothing more)" added at the pin after pin at by the advisor's
adjudication of 2026-12-20 21:12 under the owner's word of 2026-12-18 18:38: the admitted
extract `XML:ExtendLifetime` holds a second entry, `ExtendLifetime,`.)

## Signature

From `XML:ExtendLifetime`, the one public overload:

```csharp
public static IStreamable<TKey, TPayload> ExtendLifetime<TKey, TPayload>(
    this IStreamable<TKey, TPayload> stream,
    long duration)
```

"Create a stream that extends all event lifetimes by a fixed amount."

## Parameters

`XML:ExtendLifetime` describes no parameter.

- `stream`: the input stream.
- `duration`, `d` below: the "fixed amount", in ticks. No source restricts it. Zero: A2.
  Negative: A3. Infinite or very large: A4.

## Rules

`e` is an input logical event with lifetime `[Vs, Ve)`. The rules are stated for a finite
`d > 0`. For an event with a finite end they assume that `Ve + d` stays below
`InfinitySyncTime`; an event that never ends is covered by R5 and R7. Where a formula has an
earlier start (readings (b) and (c) of A1), it assumes that this start is not below
`MinSyncTime`; A4 covers the rest. A2 to A4 cover other values of `d`. Which end of the lifetime moves is not settled by the sources (A1): R3 was
withdrawn into A1 at the fold, and R5 to R8 and R10 say what holds under every reading and
what holds only under reading (a).

- **R1.** Each input logical event gives exactly one output event. None is dropped and none is
  added. (inferred from "all event lifetimes": each event's lifetime is extended, and nothing
  else is named.) [XML:ExtendLifetime]
- **R2.** The output event's lifetime is `d` ticks longer than that of `e`: its length is
  `(Ve - Vs) + d`. The amount is added to the lifetime the event has; it does not replace it.
  "extends all event lifetimes by a fixed amount". [XML:ExtendLifetime]
- **R3.** (withdrawn at the fold: it said that the start stays at `Vs` and the end moves later,
  so that the output lifetime is `[Vs, Ve + d)`. It is now reading (a) of A1, with its
  support.)
- **R4.** The output event has the payload and the grouping key of `e`. (inferred from the
  return type, which keeps `TKey` and `TPayload`, and from the summary, which names only
  lifetimes.) [XML:ExtendLifetime]
- **R5.** An event that never ends still never ends in the output: its end stays ∞. (inferred:
  ∞ is "a value beyond all other possible concrete time values", so no later end exists.) This
  speaks of the end only. Whether such an event's start moves is A1: under reading (a) the
  event stays `[Vs, ∞)`. (Folded: the draft gave that lifetime without the condition.)
  [XML:InfinitySyncTime; model M1, M5]
- **R6.** Output lifetimes differ in length where input lifetimes do: the operator does not
  make durations equal. This is its difference from `AlterEventDuration(c)`, where "The
  parameter passed to the operator is the new lifetime of the event". Under reading (a) of A1,
  for an input whose events all have the same finite length `L`, `ExtendLifetime(d)` and
  `AlterEventDuration(L + d)` give the same logical output; under the other readings of A1 they
  do not, since `AlterEventDuration` keeps each start (`AED` R2). (the first sentence is
  inferred from R2; the last from reading (a) of A1 and `AED` R4. Folded: the draft stated the
  equivalence without the condition.) [XML:ExtendLifetime; QWG p.12; `AED` R2, R4]
- **R7.** Under every reading of A1, an input event with a finite end is in the output snapshot
  at exactly `(Ve - Vs) + d` times (inferred from R1 and R2). Which times is A1. Under reading
  (a) the output snapshot at `t` holds the (key, payload) of each input event with
  `Vs <= t < Ve + d`, and of each unbounded one with `Vs <= t`; under reading (b), of each
  input event with `Vs - d <= t < Ve`. (Folded: the draft stated the formula of reading (a) as
  the rule.) [XML:ExtendLifetime; model M7]
- **R8.** The operator is defined on events, not on snapshots: snapshot-equivalent inputs need
  not give snapshot-equivalent outputs. Two events with the same key and the same payload whose
  lifetimes meet, `[a, b)` and `[b, c)`, and the one event `[a, c)` with that key and payload
  are snapshot-equivalent; by R2 the two events' output lifetimes have a total length of
  `(c - a) + 2d` and the one event's a length of `(c - a) + d`, so the outputs differ at some
  time under every reading of A1. Under reading (a) the two events overlap during `[b, b + d)`
  in the output, and the one event does not. (inferred from R2. That operators which rewrite
  lifetimes are of this kind: CEDR07, "windows, and the separation of inserts and deletes, are
  not view update compliant". Folded: the draft gave only the overlap `[b, b + d)`, which rests
  on reading (a).) (The words "the same key and the same payload" in place of "equal payloads",
  and the words "with that key and payload", added at the pin after pin at by the advisor's
  adjudication of 2026-12-20 21:12 under the owner's word of 2026-12-18 18:38: the snapshot
  holds the key with the payload (R7), so events of different keys are not snapshot-equivalent
  to one event.)
  [CEDR07 p.10; model M24, M26]
- **R9.** The logical output is the same whether `e` is given as an interval or as a start edge
  and an end edge: "specifying the input as edge events instead of interval events has no real
  impact on the query result". (inferred: that passage is general, and names no operator.) This
  rule holds subject to RG5's permitted refusal: the operator may instead refuse edge input with
  an error that names the cause (`RULINGS.md` RG5, Qualifies). (The sentence from "This rule
  holds subject to RG5's permitted refusal" to "RG5, Qualifies)." added, at the pin after pin av
  by the advisor's adjudication of 2026-12-21 03:51 under the owner's word of 2026-12-18 18:38:
  the rule states M27's guarantee for this operator without the exception, and by `RULINGS.md`
  RG5, Qualifies, a passage that states M27's guarantee for an operator without the exception
  holds subject to the permitted refusal, and "each passage is reworded when its definition is
  next reopened"; this file was reopened at the pin after pin at, and `Chop.md` R9, whose first
  sentence is this rule's up to "an end edge", takes the same sentence at the pin after pin av.)
  [QWG p.26; model M5, M27]
- **R10.** The output is in non-decreasing sync time order. Under reading (a) of A1, each
  output event starts at the sync time at which its input starts, and an output end edge, if
  one is emitted, has sync time `Ve + d`. (the second sentence is inferred from model M6 and
  reading (a) of A1. Folded: the draft stated it on R3.) [QWG p.23; model M6]

## Event form

- One output event for each input event (R1). The operator does not merge, split or coalesce.
- Under reading (a) of A1: for an input interval the new end is known at `Vs`, so the output
  can be an interval `[Vs, Ve + d)`; for an input start edge the end is not known until the
  end edge arrives at `Ve`, and the output's end, `Ve + d`, is then still in the future. No
  source says what the operator emits in either case, or when (A5).
- A start edge with no end edge gives an output event with no end (R5).
- `XML:ExtendLifetimePlanNode` names the operation: "A node in the query plan representing a
  lifetime extension ("ExtendLifetime") operation in the active, running query." It says nothing
  of event form. No source says which stream properties the output carries.

## Edge cases

- **Empty input; punctuation only.** No output data events (R1). Punctuations: A6.
- **Simultaneous timestamps.** Each event is treated on its own (R1); events with the same
  start and end get output lifetimes of the same length (R2).
- **Intervals touching at a boundary.** `[a, b)` and `[b, c)` overlap in the output for `d`
  ticks under readings (a) and (b) of A1 (R2, R8); under (a) they become `[a, b + d)` and
  `[b, c + d)` and overlap during `[b, b + d)`.
- **A single event.** One output event, `d` ticks longer (R1, R2). Under reading (a) of A1 it
  is `[Vs, Ve + d)`, and a point event `[t, t + 1)` becomes `[t, t + 1 + d)`.
- **Events that never end.** The end stays ∞ (R5); the start is A1.
- **A gap between events.** Under readings (a) and (b) of A1, two events of one key separated
  by a gap of `d` ticks or less meet or overlap in the output (R2).
- **Extreme values.** A2 to A4.

## Ambiguities

- **A1. Which end moves (the withdrawn R3).** The summary says only "extends all event
  lifetimes by a fixed amount".
  - (a) The start stays and the end moves later: `[Vs, Ve + d)`. Support: the summary names no
    change to the start, and the operator documented as moving the start is another one,
    `ShiftEventLifetime`, whose argument is "The amount to shift the Vs by".
  - (b) The end stays and the start moves earlier: `[Vs - d, Ve)`.
  - (c) Both ends move, by amounts that add up to `d`.

  Each formula is a candidate within the time domain only: the formula of (a), and the later
  end in (c), where the new end stays below `InfinitySyncTime`; the formula of (b), and the
  earlier start in (c), where the new start is not below `MinSyncTime`, "The minimum possible
  time value processed by the system." Outside those bounds no source says what the output
  is: A4.

  No source states (a), (b) or (c). On whether (b) is at odds with the order of sync times,
  the sources say only this: model M6 requires output in non-decreasing
  sync time order, moving every start by the same amount keeps the order of starts, and
  `ShiftEventLifetime` is itself a documented operator that moves starts ("Shifts the lifetime
  by the specified amount of time"). So no source excludes (b).
  [XML:ExtendLifetime; XML:ShiftEventLifetime; XML:MinSyncTime; model M6]
- **A2. `duration` of zero.** The rules are stated for `d > 0`. If R2's formula is taken at
  `d = 0`, every lifetime keeps its length, and under each reading of A1 it is then unchanged.
  No source says whether zero is permitted, what an accepted zero does, or that the output's
  physical form is then the input's. (The words from "The rules are stated" to "taken at
  `d = 0`," in place of "Under R2", and the words "what an accepted zero does,", added at the
  pin after pin at by the advisor's adjudication of 2026-12-20 21:12 under the owner's word of
  2026-12-18 18:38: the rules, R2 among them, are stated for a finite `d > 0`, so R2 does not
  speak of a zero `duration`.)
- **A3. A negative `duration`.** `XML:Negative`, a member the extract places in the file of
  `ExtendLifetimePlanNode`, reads: "States whether the "Negative" version of the operator was
  used". So a "Negative" version exists; no source says what selects it or what it does.
  Reading (a): a negative `d` shortens each lifetime by `-d` ticks (to `[Vs, Ve + d)` under
  reading (a) of A1). An event no longer than
  `-d` would then have an invalid lifetime (model M3): dropped, an error, or output as it
  stands; and an unbounded event either stays unbounded or is not defined. Reading (b): a
  negative `d` is an error, when the query is built or when it runs. Reading (c): "Negative"
  means something else. Reading (d): any other handling of a negative `d` that the sources do
  not exclude. (a) to (c) are examples, not a full list; with (d) the list is complete. The
  summary says only "extends".
- **A4. An infinite or very large `duration`.** A large `d` can take either end of the new
  lifetime out of the time domain, and which end depends on A1.
  - *The end* (readings (a) and (c) of A1): `d` = `InfinitySyncTime`, or a finite `d` with the
    new end at or beyond it. Reading (a): the end becomes ∞ and the lifetime is unbounded;
    with reading (a) of A1 it is `[Vs, ∞)`, and with reading (c) of A1 its start is open as
    below. Reading (b): the end is capped at `MaxSyncTime` (model M29) and stays finite.
    Reading (c): the sum is computed as a `long` and wraps. Reading (d): an error. Reading
    (e): any other behaviour that the sources do not exclude.
  - *The start* (readings (b) and (c) of A1): the new start would lie below `MinSyncTime`.
    Readings: the start is capped at `MinSyncTime`; the difference is computed as a `long` and
    wraps; an error; any other behaviour that the sources do not exclude.

  `AED` R6 gives the first reading for the end for another operator, on QWG p.12, and only for a
  duration of `InfinitySyncTime` itself (a finite duration whose sum reaches it is open there
  too: `AED` A2 (i)); no source speaks of this one, for either end. (The words from ", and only
  for a duration" to "`AED` A2 (i))" added at the pin after pin at by the advisor's adjudication
  of 2026-12-20 21:12 under the owner's word of 2026-12-18 18:38: `AED` R6 speaks of a duration
  of `InfinitySyncTime` only.) [XML:MinSyncTime; model M29; `AED` R6]
- **A5. Physical form and timing.** Interval or edge pair; what is emitted when a start edge
  and when an end edge arrives. The readings are snapshot-equivalent.
- **A6. Punctuations.** Model MA4. Under reading (a) of A1 starts do not move; no source says
  which punctuations are emitted.

## Source differences

- **C1. "duration".** Here the argument is an amount added to each lifetime. In
  `AlterEventDuration` the like-named argument is "the new lifetime of the event" (QWG p.12),
  and in `AlterEventLifetime` it is described as "Amount to alter the durations by" (`AED` C1).

## Sources consulted

- `XML:ExtendLifetime`, `XML:ExtendLifetimePlanNode`, `XML:Negative`, `XML:Kind`,
  `XML:ShiftEventLifetime`, `XML:AlterEventLifetime`, `XML:ClipEventDuration`,
  `XML:SessionTimeoutWindow`, `XML:MaxSyncTime`, `XML:InfinitySyncTime` (the
  `upstream-b3d6b9b-v3` extract at the fold).
- QWG p.12-17, p.23, p.25-27. CEDR07 p.10-11. TRILL14 p.6-7. BP p.3. Every source text was
  searched for "ExtendLifetime" and "lifetime extension"; nothing found.
- `_temporal-model.md`, `AlterEventDuration.md`.
