# TumblingWindowLifetime

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state. The sources say little about this operator. They do not
settle which window an event is assigned to (A1), what happens to an event that is not a point
event (A2), or where the windows lie (A3). R3, R7 and R9 are therefore stated in full only for
point events. A1 is now resolved by convention C1 (decided by the owner, 2026-11-22; a convention,
not a sourced rule). C1 names a boundary, and where the boundaries are is A3 (R4), which convention
RG3 answers (decided by the owner; Conventions, below): no rule from the sources fixes an output
lifetime. (The sentence before by the owner's word of 2026-12-20 00:15, on the question of
2026-12-19 15:17, option 2; it read: "No rule here fixes an output lifetime until A3 is ruled on as
well: C1 names a boundary, and where the boundaries are is A3 (R4).")

## Signature

From `XML:TumblingWindowLifetime`:

```csharp
public static IStreamable<TKey, TPayload> TumblingWindowLifetime<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long tumbleDuration,
    long offset = 0)
```

"Adjusts the lifetime of incoming events to implement, when used in combination with aggregates,
tumbling windows. In this implementation each incoming event results in a single outgoing event,
which means that subsequent aggregates only produce output when the input changes. For instance,
if a single point event is received and the tumbleDuration and offset are 100 and 0 respectively,
a single aggregate output is produced with a lifetime of 100 ticks."

## Parameters

- `source`: "Input stream".
- `tumbleDuration`: "Duration of the tumble", in ticks; `d` below. No restriction stated (A4).
- `offset`: "Offset from the start of time"; default 0; `o` below. No restriction stated (A3).

A *window boundary* is a time in a set `B` of times `d` apart, and a *window* is `[b, b + d)` for
a boundary `b`. Under reading (a) of A3, `B = { o + k*d : k an integer }`. No source states `B`
(A3).

## Rules

- **R1.** Each input event results in exactly one output event. None is dropped and none is added.
  [XML:TumblingWindowLifetime]
- **R2.** The output event has the payload and the grouping key of its input event. (inferred
  from "Adjusts the lifetime", which names nothing else as changed, and from the return type.)
  [XML:TumblingWindowLifetime; CEDR07 p.10 Def. 12]
- **R3.** For an input point event (model M28), the output event's lifetime is `d` ticks long:
  `[s', s' + d)`. (inferred from the summary's example, where one point event with
  `tumbleDuration` 100 and `offset` 0 gives one aggregate output with "a lifetime of 100 ticks";
  that the length is `d` for other values of `d` and `o` is part of the inference.) For an input
  that is not a point event the sources do not say: A2. [XML:TumblingWindowLifetime]
- **R4.** The output start `s'` is a window boundary. (inferred from "tumbling windows" and
  "Offset from the start of time"; QWG p.16-17 describes the like step for hopping window
  lifetimes, where the start is pushed "to the correct reporting time".) What the set of
  boundaries is rests on A3, and which boundary is A1, resolved by convention C1 (decided by
  the owner).
  [XML:TumblingWindowLifetime; QWG p.16-17]
- **R5.** (withdrawn: it said that `s'` depends only on the input's start time, `d` and `o`, and
  that events with the same start get the same output lifetime. That is reading (a) of A2 stated
  as a rule. Its one citation, QWG p.17, is about `HoppingWindowLifetime` and
  `AlterEventLifetime`; no source says it of this operator.)
- **R6.** The output is in non-decreasing sync time order. [INT p.2, p.10; model M6] (The draft
  also said that `s'` does not decrease as `s` increases. Each reading listed in A1 has that
  property, but ordered output does not prove it: an operator could hold events back and reorder
  them.)
- **R7.** For an input made only of point events: any two output lifetimes are identical or
  disjoint, and at any time `t` the output snapshot is the collection of (key, payload) of exactly
  the input events assigned to the one window containing `t`, constant over that window.
  (inferred from R3 and R4.) For other inputs this holds under reading (a) of A2 and not under
  its other readings. [XML:TumblingWindowLifetime; model M7]
- **R8.** The operator is defined on events, not snapshots, and snapshot-equivalent inputs need
  not give snapshot-equivalent outputs: CEDR07 says of windows built from `AlterLifetime` that
  they are not view update compliant. (That this operator is of that kind is inferred from
  "Adjusts the lifetime of incoming events".) Whether a given pair of inputs, such as one long
  event and the same lifetime chopped into several, gives different output snapshots depends on
  A2 and on model MA1. More output events (R1) do not by themselves make the snapshots differ.
  [CEDR07 p.10-11; XML:TumblingWindowLifetime; model M26]
- **R9.** An aggregate applied to the output produces, for each key, output only at times when
  that key's part of the output snapshot is not empty, and its value can change only when that
  part changes, except where a convention lets a value change at the start or the end of one of
  the aggregate's input events at which that part does not change (`Min.md` and `Max.md` R9,
  convention RG68). For an
  input made only of point events, or under reading (a) of A2, this means: output only for windows
  to which at least one of that key's events is assigned, and a value that can change only at a
  window boundary. (inferred from R7 and from the aggregate operator, which outputs only "for the
  non-empty aggregates" and "can only change its output value in response to a change in the input
  synopsis". For an aggregate over a filtered window see `Where.md` A4.) (Corrected by the
  advisor's adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18 18:38; it read:
  "An aggregate applied to the output produces, for each key, output only at times when that key's
  part of the output snapshot is not empty, and its value can change only when that part
  changes.") (The exception reworded in pin al's round 1 fold by the advisor's adjudication of
  2026-12-19 15:40 under the owner's word of 2026-12-18 18:38: "one of the aggregate's input
  events" in place of "an input event".) [INT p.13; TRILL14 p.7; UDA p.1;
  XML:TumblingWindowLifetime; `Count.md` R8]

## Conventions (decided by the owner)

Each entry is a rule that no source settles (C1, for A1), or a pointer to one (RG3, RG4, RG53).
Decided by the owner; the readings it set aside are kept in the ambiguity it resolves, so that a later
source can reopen them.
(The words "(C1, for A1), or a pointer to one (RG3, RG4, RG53)" added at the pin after pin at by the
advisor's adjudication of 2026-12-20 19:44 under the owner's word of 2026-12-18 18:38: three of the
section's four entries say "A pointer, not a restatement".)

- **C1. Which boundary is `s'` (A1): reading (b).** An input event that starts at `s` gets the
  output start `s'` = the least window boundary `>= s`. Decided by the owner, 2026-11-22. No source
  settles it: `XML:TumblingWindowLifetime` gives only the lifetime's length. Support: analogy
  with the `HoppingWindowLifetime` example of QWG p.16-19, where an event contributes to the
  period "which begins on or after" its start, and Figures 48 and 49 report an event starting at
  3600 in the period from 3600. The analogy is an inference: no source equates the two
  operators. Scenarios C1 fixes are consistency checks, not confirmation of correctness. Set
  aside (A1): (a) the greatest boundary `<= s`; (c) the least boundary `> s`. Boundaries: A3.
- **Convention RG3. Where the tumbling windows lie (A3): reading (a).** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG3 (Overrides), and it stays there; the
  readings are in A3. Ruled by the owner, 2026-11-23 (14:16, item 11), as a CONVENTION. Entered
  here by his ruling of 2026-12-03, ~20:25 (RG35), so that this section lists every
  convention of this definition. The entry changes nothing else of this definition: where
  its text and RG3 differ, RG3 governs, as before. [`RULINGS.md` RG3, RG35]
- **Convention RG4. An output's lifetime does not depend on the input's end (A2): reading
  (a).** A pointer, not a restatement: the wording is in `RULINGS.md` RG4 (Overrides), and it
  stays there; the readings are in A2. Ruled by the owner, 2026-11-23 (16:42, item 10), as a
  CONVENTION. Entered here by his ruling of 2026-12-03, ~20:25 (RG35), so that this section
  lists every convention of this definition. The entry changes nothing else of this
  definition: where its text and RG4 differ, RG4 governs, as before.
  [`RULINGS.md` RG4, RG35]
- **Convention RG53. Every time value t with 0 <= t <= 2^41 is within the time domain, at
  most `MaxSyncTime` (A4, in part). Added by ruling of 2026-12-12.** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG53 (heading, and Decides, items 1 and 2), and it
  stays there; the point it answers in part is A4. Ruled by the owner, 2026-12-12 (his ruling of 09:52,
  item 1), and a CONVENTION by that ruling, which is its ground (RG53, Basis). A4 stays open for
  a time above 2^41 or below 0, and in every other part (RG53, heading).
  [`RULINGS.md` RG53]

## Event form

- One output event for each input logical event (R1). For a point event its lifetime is
  `[s', s' + d)` (R3, R4). Events with the same output lifetime are not merged.
- Under reading (a) of A2 every output event has a finite end, provided `s' + d` does not pass
  the largest time value (A4), so it can be given as an interval event. Under the other readings
  an unbounded input may give an unbounded output. (inferred. TRILL14 p.6 says of a different
  operator, a sliding window of fixed length, that it turns start edges into intervals and drops
  end edges. No source says this of `TumblingWindowLifetime`.) [TRILL14 p.6]
- An input given as a start edge and an end edge is one logical event and gives one output event
  (R1, model M5). What the end edge's arrival causes is not stated (A2).
- Trill has stream properties named for such streams: `IsTumbling` ("the stream consists only of
  events with tumbling lifetimes"), `IsConstantHop` ("sync-times of events either stay the same
  or increment (hop) by a fixed amount"), `ConstantHopLength`, and `ConstantHopOffset` ("the
  offset (from 0) of the sync-time hops"). TRILL14 p.7 says `IsConstantHop` "allows us to optimize
  for tumbling windows". No source says which of them the output of this operator carries.
  [XML:IsTumbling; XML:IsConstantHop; XML:ConstantHopLength; XML:ConstantHopOffset; TRILL14 p.7]

## Edge cases

- **Empty input.** No output data events (R1).
- **Simultaneous timestamps.** Point events with the same start get the same output lifetime:
  the same length (R3), and the same start under each reading of A1. Other events: A2.
- **An event starting on a boundary, or between two.** On a boundary: readings (a) and (b) of A1
  leave its start where it is; (c) moves it to the next boundary. Strictly between two: (a) gives
  the earlier boundary; (b) and (c) the later one. Convention C1 takes (b) (decided by the owner).
- **Intervals touching at a boundary.** Under each reading of A1 an event is assigned by its own
  start. Whether its end matters too is A2; under reading (a) of A2, that two inputs met has no
  effect.
- **A single event.** A point event: one output event `d` ticks long starting on a boundary
  (R1, R3, R4). Any other event: one output event (R1), whose lifetime is A2.
- **Punctuation only.** No data output (R1). Punctuation timestamps: A5.
- **Empty windows.** No output event has that window's lifetime. For an input of point events the
  output snapshot is empty throughout it (R7).

## Ambiguities

- **A1. Which boundary is `s'`?** (resolved by convention C1: reading (b), decided by the owner,
  2026-11-22. The readings are kept.) For an input start `s`:
  - (a) the window containing `s`: the greatest boundary `<= s`;
  - (b) the next reporting time, a boundary staying put: the least boundary `>= s`;
  - (c) the next boundary strictly later: the least boundary `> s`.

  These are candidates; the sources exclude no other assignment. `XML:TumblingWindowLifetime`
  gives only the length of the lifetime, which fits all three.
  QWG p.16-17 describes hopping window lifetimes: each event "contributes to the result reported
  during the 3600 tick period which begins on or after" its start. It writes this as
  `AlterEventLifetime(origStartTime => (1 + ((origStartTime - 1) / 3600)) * 3600, 3600)` and
  gives `HoppingWindowLifetime(3600, 3600)` as the convenient form of the same thing. That is
  reading (b) for starts of 1 or more; for a start of 0 or less the formula's value depends on how
  integer division rounds, which the guide does not discuss. QWG p.22 (Figures 54 and 55) shows
  the results of `HoppingWindowLifetime(3600, 3600)` starting at the end of the period they
  cover, which fits (b) and (c). But the guide speaks of
  `HoppingWindowLifetime`, and no source says that `TumblingWindowLifetime(d, o)` is
  `HoppingWindowLifetime(d, d, o)`, though the two XML summaries are worded alike. CEDR07 p.11
  says only that hopping windows can be defined "using integer division". TRILL14 p.7 names
  tumbling windows without defining the assignment.
- **A2. Does the input's end time matter?** Reading (a): no; every output is `d` ticks long, and
  `s'` depends on the input's start alone (the withdrawn R5). This fits "a single outgoing event"
  and the constant duration that QWG p.17 gives for hopping window lifetimes. Reading (b): an
  input event spanning several windows contributes to each, through an output lifetime longer
  than `d`. Reading (c): the output's length depends on the input's end in some other way, for
  example a lifetime cut to less than a full window, as in the moving window of CEDR07 p.11,
  which keeps `min(Ve - Vs, wl)`. These are candidates; the sources exclude no other. The
  summary's example covers only "a single point event", which is why R3 and R7 are stated for
  point events.
- **A3. What does `offset` do?** Reading (a): boundaries are at `o + k*d`, counted from 0. Reading
  (b): they are counted from `MinSyncTime` ("the start of time"), not from 0. The summary says
  only "Offset from the start of time". `XML:ConstantHopOffset` speaks of "the offset (from 0) of
  the sync-time hops" of a constant-hop stream, and QWG p.20 of a `Chop(0, 3600)` "aligned to a
  chop on the 0th tick". Both fit (a), but neither is about this operator's `offset`, and the two
  wordings, "from the start of time" and "from 0", differ. No source says whether a negative
  offset, or one of `d` or more, is allowed.
- **A4. Values of `tumbleDuration`.** (Answered in part by convention RG53; this parenthesis is
  added by ruling of 2026-12-12. An output end `s' + d` with 0 <= `s' + d` <= 2^41 is within the
  time domain, not beyond `MaxSyncTime`: the wording is in `RULINGS.md` RG53 (Decides, items 1 and
  2), a CONVENTION by that ruling, which is its ground. It gives `MaxSyncTime` no value. This point
  stays open for a time above 2^41 or below 0, and in every other part. The text below is as it
  stood.) `XML:TumblingWindowLifetime` says of it only "Duration of
  the tumble". No source covers `d` zero or negative, or `s' + d` passing the largest time value
  (`MaxSyncTime`, model M29).
- **A5. Punctuations.** Whenever an output event starts at another time than its input, data and
  punctuations can fall out of order. Under reading (a) of A1 an output event can start earlier
  than its input, and so earlier than a punctuation that preceded that input. Under (b) and (c)
  an output event can start later than its input: if it is emitted at once, a later input
  punctuation or event with an earlier time cannot follow it unchanged; if it is held back until
  input time reaches `s'`, punctuations can be forwarded unchanged. To keep the order and the
  punctuation's promise (model M6, M17) the operator must hold events back, change punctuation
  timestamps, or withhold a punctuation that would otherwise be out of order. No source says what it does.

## Sources consulted

- `XML:TumblingWindowLifetime`, `XML:HoppingWindowLifetime`, `XML:AlterEventLifetime`,
  `XML:IsTumbling`, `XML:IsConstantHop`, `XML:ConstantHopLength`, `XML:ConstantHopOffset`,
  `XML:MaxSyncTime`, `XML:CreatePoint`.
- QWG p.16-20, p.22. TRILL14 p.6-7. CEDR07 p.10-11. INT p.2, p.10, p.13. UDA p.1.
- `_temporal-model.md`, `Count.md`, `Max.md`, `Min.md`, `RULINGS.md`, `Where.md`. (`Count.md`,
  `Max.md`, `Min.md`, `RULINGS.md` and `Where.md` added by the advisor's adjudication of 2026-12-20
  01:59 under the owner's word of 2026-12-18 18:38: this file cites them. The opening's "Builds on"
  list is left as it is.)
