# HoppingWindowLifetime

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state. The sources give two examples, both of point events with
offset 0: `XML:HoppingWindowLifetime` (window 100, period 2) and QWG (window = period = 3600).

## Signature

From `XML:HoppingWindowLifetime`, the one public overload:

```csharp
public static IStreamable<TKey, TPayload> HoppingWindowLifetime<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long windowSize,
    long period,
    long offset = 0)
```

"Adjusts the lifetime of incoming events to implement, when used in combination with aggregates,
hopping windows. In this implementation each incoming event results in a single outgoing event,
which means that subsequent aggregates only produce output when the input changes. For instance,
if a single point event is received and the windowSize, period, and offset are 100, 2, and 0
respectively, a single aggregate output is produced with a lifetime of 100 ticks."

## Parameters

- `source`: "Input stream".
- `windowSize`, `w` below: "Window size".
- `period`, `p` below: "Period (or hop size)" (C1).
- `offset`, `o` below: "Offset from the start of time"; default 0.

No source restricts any value (A5). A *reporting time* is a time in a set `R` of times `p`
apart (R4, A1). `s` is an input event's start and `s'` its output start.

## Rules

- **R1.** Each input event results in exactly one output event. [XML:HoppingWindowLifetime]
- **R2.** The output event has the payload and the grouping key of its input event. (inferred
  from "Adjusts the lifetime", which names nothing else as changed.) [XML:HoppingWindowLifetime]
- **R3.** For an input point event (model M28) the output lifetime is `w` ticks long:
  `[s', s' + w)`. (inferred from the summary's example, one aggregate output "with a lifetime of
  100 ticks" for `w` = 100, and from the guide's example, where the technique is to "set the
  duration to 3600 ticks" for `w` = 3600; other values are part of the inference.) `w` not a
  multiple of `p`: A3. [XML:HoppingWindowLifetime; QWG p.17]
- **R4.** `s'` is a reporting time: results "are produced every hop period units of time", and
  the guide's technique is to "push forward the start time to the correct reporting time". With
  `o = 0` the reporting times are the multiples of `p`. (the last sentence is inferred from QWG
  Figures 44, 46 and 49, where the results of `HoppingWindowLifetime(3600, 3600)` start at 3600
  and 7200.) Other offsets: A1. The guide shows this for point events; for an input event that
  is not a point event it is inferred, and it need not hold under reading (e) of A4.
  [QWG p.17-19] (Since convention C2, it holds for every event: C2 fixes every output start.)
- **R5.** `s'` is the least reporting time `>= s`. Each event "contributes to the result
  reported during the 3600 tick period which begins on or after" its start; in Figures 48 and 49
  events starting at 3600 and 7200 are reported in the periods beginning at 3600 and 7200. The
  guide states this for its example: `w = p = 3600`, `o = 0`, starts above 0, and point events
  ("each event in Figure 39"). (for other `w`, `p` and `o` it is inferred; for `s <= 0` see A2;
  for an input event that is not a point event it is inferred too, and it need not hold under
  reading (e) of A4.) [QWG p.16, p.19] (Since convention C2, R5 holds for every start and every
  event, by the owner's decision rather than by inference.)
- **R6.** (withdrawn at the fold: it said that an input event of any length gets the lifetime a
  point event with the same start gets. The guide and the XML summary show point events only.
  It is now reading (a) of A4, with its support.)
- **R7.** (Windows; an input made only of point events; `w` a multiple of `p`.) At a reporting
  time `r` the output snapshot holds the (key, payload) of exactly the input events with
  `r - w < s <= r`, and it stays the same until `r + p`. So each event is in `w / p`
  consecutive reports. (inferred from R3 to R5.) The guide: "something is computed using all
  the data from the last hop size amount of time". For other inputs, with `w` a multiple of `p`,
  this holds under reading (a) of A4 and not under its other readings. (Corrected by the
  advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0105-cpin-r1-twins-and-roundb-r3.md]`, item 3; it read: "For other
  inputs this holds under reading (a) of A4 and not under its other readings.") [QWG p.17; model
  M7]
- **R8.** (Relation to `TumblingWindowLifetime`.) With `w = p` and an input made only of point
  events, any two output lifetimes are identical or disjoint, and each is one period
  `[r, r + p)`. (inferred from R3 to R5; for other inputs it holds under reading (a) of A4.)
  The guide's example is this case: "In our example, the hop size and hop period are the same,
  but not necessarily so." No source says that `HoppingWindowLifetime(d, d, o)` is
  `TumblingWindowLifetime(d, o)`; the two XML summaries differ only in the window's name and
  the parameters. Under R3 to R5 here and R3, R4 and convention C1 there, a point event gets
  the same lifetime from both, if that file's boundaries (its A3, decided by `RULINGS.md` RG3:
  `o + k*d`, counted from 0) are the reporting times here (A1).
  [QWG p.17; XML:TumblingWindowLifetime; `TumblingWindowLifetime.md`]
- **R9.** The operator is defined on events, not snapshots: snapshot-equivalent inputs need not
  give snapshot-equivalent outputs. CEDR07: "windows, and the separation of inserts and deletes,
  are not view update compliant". (that this operator is of that kind is inferred from "Adjusts
  the lifetime of incoming events".) [CEDR07 p.10; XML:HoppingWindowLifetime; model M26]
- **R10.** An aggregate applied to the output produces no new output at a reporting time where
  its input events do not change: "subsequent aggregates only produce output when the input
  changes". For a single point event, where the aggregate gives one output
  throughout the resulting lifetime under its own conditions, that output is `w` ticks long (R3), where
  `w` is a multiple of `p` (corrected by ruling of 2026-12-17). For an input made
  only of point events and `w` a multiple of `p`, its value can change only at reporting times
  (inferred from R7, with R7's conditions; for other inputs, with `w` a multiple of `p`, this
  holds under reading (a) of A4 and is otherwise open). ("for other inputs, with `w` a multiple
  of `p`": corrected by the advisor's adjudication of 2026-12-19 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0105-cpin-r1-twins-and-roundb-r3.md]`, item 3; it
  read: "for other inputs this holds under reading (a) of A4 and is otherwise open".) Empty windows give no output (`Count.md` R2); for an aggregate over a
  filtered window see `Where.md` A4 (added at pin y, as `TumblingWindowLifetime.md` R9 has it).
  [XML:HoppingWindowLifetime; `Count.md` R2]
- **R11.** The output is in non-decreasing sync time order. Under R5, `s'` does not decrease as
  `s` increases. (the second sentence is inferred.) [QWG p.23; model M6]

## Event form

- One output event for each input logical event (R1). Events with the same output lifetime are
  not merged.
- For a point event, and for any event under reading (a) of A4, the output end is known at its
  start where `w` is a multiple of `p` (R3), and otherwise A3, so the event can be given as an
  interval. ("where `w` is a multiple of `p` (R3), and otherwise A3": corrected by the advisor's
  adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "For a point event, and
  for any event under reading (a) of A4, the output end is known at its start".) TRILL14 p.6
  says of a fixed-length window operator that "it drops end-edges"; no source says it of this
  operator. What is emitted when
  an input end edge arrives: A4.
- No source says which stream properties (`IsConstantHop`, `ConstantHopLength`,
  `ConstantHopOffset`, `IsTumbling`) the output carries.

## Edge cases

- **Empty input; punctuation only.** No output data events (R1). Punctuations: A6.
- **Simultaneous timestamps.** Point events with the same start get the same output lifetime
  (R3 to R5) where `w` is a multiple of `p`, and otherwise A3; they stay separate events.
  (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-0105-cpin-r1-twins-and-roundb-r3.md]`, item 4; it read: "Point
  events with the same start get the same output lifetime (R3 to R5) and stay separate events.")
  Other events: A4.
- **An event starting on a reporting time, or between two.** For a point event, and for any
  other event under readings (a) to (d) of A4: on one, its start stays; between two, it moves
  to the later one (R5). Under reading (e) of A4 the output start of an event that is not a
  point event was open; convention C2 now fixes it by R5 for every event.
- **Intervals touching at a boundary.** For point events, and for other events under readings
  (a) to (d) of A4, each event's output starts by its own start (R5); under reading (e) of A4
  the output start of an event that is not a point event was open, and convention C2 now fixes
  it by R5 for every event. Whether its end matters is A4.
- **A single event.** One output event (R1); for a point event, `[s', s' + w)` where `w` is a
  multiple of `p` (R3), and otherwise A3. Any other event: A4. ("where `w` is a multiple of `p`
  (R3), and otherwise A3": corrected by ruling of 2026-12-17.)
- **An event that never ends.** One output event (R1); its lifetime is A4.
- **Empty windows.** No output event has that lifetime.
- **Extreme values.** `w < p`: A3. Others: A5.

## Ambiguities

- **A1. What `offset` does.** Reading (a): `R = { o + k*p }`, counted from 0. Reading (b):
  counted from `MinSyncTime`. The summary says "Offset from the start of time";
  `XML:ConstantHopOffset` says "the offset (from 0) of the sync-time hops", of a stream
  property. No source covers an offset that is negative or `p` or more. Reading (c): any other
  set of reporting times `p` apart that the sources do not exclude. (a) and (b) are
  candidates; with (c) the list is complete. (Added at pin y: (a) and (b) coincide, since
  `MinSyncTime` is 0; `RULINGS.md` RG3, Note, records this of the same value. A1 stays open
  between them and (c).)
- **A2. Which reporting time.** R5 follows the guide's prose. Its formula (quoted in A4) agrees
  for starts of 1 or more; for `s <= 0` its value depends on how integer division rounds, which the guide
  does not discuss. Two other readings, the greatest reporting time `<= s` and the least `> s`,
  fit the XML summary, which gives only a length; they do not fit Figures 48 and 49, which
  cover only the guide's example. `XML:QuantizeLifetime` sets itself apart from "a hopping
  lifetime expression" in that its "start edges are either moved earlier or stay the same",
  which speaks against the first of them. So outside the guide's example the readings are: the
  least reporting time `>= s` (R5); the greatest `<= s`; the least `> s`; or any other choice
  of reporting time that the sources do not exclude. The first three are candidates; with the
  last the list is complete.
  **Decided by convention C2 (the owner, 2026-11-23): the least reporting time `>= s`, for every
  start.**
- **A3. `w` not a multiple of `p`, or less than `p`.** Reading (a): `[s', s' + w)`, whose end
  is not a reporting time. Reading (b): the end is moved to a reporting time. Reading (c): not
  permitted. Reading (d): any other behaviour that the sources do not exclude. (a) to (c) are
  candidates; with (d) the list is complete. Both examples have `w` a multiple of `p`.
- **A4. Does the input's end matter (the withdrawn R6)?** (Where `w = p`, answered: an input
  event starting at `s` has the lifetime `[s', s' + w)`, whatever its end, a RULING resting on
  conventions C3 and RG4, not DERIVED; `RULINGS.md` RG63, a pointer added by ruling of 2026-12-16. Every
  other case below stays open.) For an input event that is not a
  point event. Readings (a) to (d) keep the output start `s'` of R4 and R5 and differ in the
  end; reading (e) leaves the start open as well (narrowed by convention C2: see below).
  - (a) No: the output lifetime depends only on `s`, `w`, `p` and `o`, and is the one a point
    event starting at `s` gets (`[s', s' + w)` by R3 to R5, where `w` is a multiple of `p` (R3),
    and otherwise A3). ("where `w` is a multiple of `p` (R3), and otherwise A3": corrected by
    the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
    `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "the one a point event
    starting at `s` gets (`[s', s' + w)` by R3 to R5)".) Support: QWG p.17, "this technique
    is frequently used for lifetime reassignment, called hopping window lifetimes", where the
    technique is
    `AlterEventLifetime(origStartTime => (1 + ((origStartTime - 1) / 3600)) * 3600, 3600)`,
    whose new start is a function of the old start alone ("Function which recomputes the event
    start time", `XML:AlterEventLifetime`) and whose duration is a constant; and
    `XML:HoppingWindowLifetime`'s "a single outgoing event" (R1). (Corrected by the advisor's
    adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
    `[withheld: record/ADVISOR-RULING-20261219-0343-nextpin-texts.md]`, item 2; it read: "and R1's "a single outgoing
    event"".) The guide applies it to point events only (Figure 39).
  - (b) An event spanning several windows gets a lifetime from `s'` that is longer than `w`.
  - (c) The lifetime from `s'` is cut short, as in the moving window of CEDR07 p.11.
  - (d) The start moves as in R5 and the event keeps its own duration:
    `[s', s' + (e - s))` for an input `[s, e)`. This is neither (a), (b) nor (c). Where R3
    fixes a point event's output length (`w` a multiple of `p`; otherwise A3), a point event keeps
    its duration only where `w = 1` (R3: its output is `w` ticks long; M28: a point event lasts
    one tick), so there, for `w != 1`, (d) would treat
    other events differently from point events; no source excludes that, since
    `XML:HoppingWindowLifetime` speaks only of the case "if a single point event is received"
    and the guide's inputs are point events (QWG p.16, Figure 39).
  - (e) Any other output lifetime that the sources do not exclude, with any start. What the
    sources fix for such an event is only R1 and R2: one output event, with its payload and
    key. R4 and R5 are worded for every event, but the guide states them of point events
    ("each event in Figure 39 contributes to the result reported during the 3600 tick period
    which begins on or after the context switch", QWG p.16); their reach to other events is an
    inference, which (a) to (d) keep and (e) does not.

  With (e) the list is complete. **Narrowed by convention C2 (the owner, 2026-11-23): the output
  start is `s'` for every event, so (e) keeps only its freedom in the end; which end holds stays
  open.** (For `w = p`, see C3's note, added at pin y.) `XML:QuantizeLifetime` says it "is
  similar to a hopping lifetime expression, except that all start edges are either moved
  earlier or stay the same, and all end edges either move later or stay the same"; that does
  not say what the hopping expression does with an end.

  *Edge input.* Whichever reading holds, the logical output for an event given as a start edge
  and an end edge is the one for the same event given as an interval: "No operator's logical
  result depends on difference M24(a)" (model M27), and "specifying the input as edge events
  instead of interval events has no real impact on the query result" (QWG p.26). Both hold subject
  to RG5's permitted refusal: the operator may instead refuse edge input with an error that names
  the cause (`RULINGS.md` RG5, Qualifies; this sentence added at pin y). What stays
  open for edge input is physical only: what is emitted when the start edge and when the end
  edge arrives. [QWG p.17, p.26; XML:AlterEventLifetime;
  XML:QuantizeLifetime; CEDR07 p.11; model M5, M27]
- **A5. Permitted values.** (Answered in part by convention RG53; this parenthesis is added by
  ruling of 2026-12-12. An output end `s' + w` with 0 <= `s' + w` <= 2^41 is within the time
  domain, not beyond `MaxSyncTime`: the wording is in `RULINGS.md` RG53 (Decides, items 1 and 2), a
  CONVENTION by that ruling, which is its ground. It gives `MaxSyncTime` no value. This point stays
  open for a time above 2^41 or below 0, and in every other part. The text below is as it stood.)
  No source covers `w` or `p` zero or negative, or `s' + w` beyond
  `MaxSyncTime` (model M29), or says whether any is an error.
- **A6. Punctuations.** An output event can start later than its input (R5). The output must
  still keep the order of model M6 and the promise of M17 for whatever it emits. Readings:
  - (a) the operator holds each event back until input time reaches `s'` and forwards
    punctuations unchanged;
  - (b) it emits each event at once and changes the timestamps of punctuations;
  - (c) it emits each event at once and does not forward a punctuation that would then be out
    of order;
  - (d) any other handling that keeps M6 and M17.

  No source says which: "No source gives the timestamps of output punctuations for any
  operator, or says whether each input punctuation yields one output punctuation" (model MA4).
  Nothing requires that every input punctuation is forwarded. With (d) the list is complete.
  [model M6, M17, MA4]

## Conventions (decided by the owner)

Each entry is a rule that no allowed source settles, or (RG53) a pointer to one. Decided by the owner;
the readings it set aside are kept in the ambiguity it resolves, so that a later source can reopen
them. C2 and C3 are
**TWO-FAMILY**: the panel that raised them had two model families. An expectation fixed under a
convention is a consistency check (PROCESS.md Step 5c). A result that differs from a convention
is reported "against CONVENTION" and goes to the owner before it counts as a defect; where upstream
and fork master both differ, in every mode and consistently across this operator's scenarios,
that is its strongest case, CONVENTION-MISMATCH (`RULINGS.md` RG34, Decides, item 7; RG35,
Decides, item 4; reworded at pin y, which brings this file into a pin).
(Numbered from C2 because C1 below is a source difference.)
(The words ", or (RG53) a pointer to one" added at the pin after pin as by the advisor's
adjudication of 2026-12-20 12:42 under the owner's word of 2026-12-18 18:38: the entry for RG53 is a
pointer.)

- **C2. Which reporting time (A2): the least reporting time `>= s`.** Decided by the owner,
  2026-11-23 10:12 PST. An event moves to the least reporting time at or after its start, for
  every start, `s <= 0` included, and for every `w`, `p` and `o` for which a reporting time is
  defined (A1, A5 unchanged). This extends R5 beyond the guide's example. The owner's words name "an
  event", not a point event, so the convention also fixes the output start of an event that is
  not a point event at `s'`: A4's reading (e) is narrowed to the output's end, and A4's question
  of the end stays open. Support: R5's passage ("which begins on or after"), which covers only
  that example. Set aside (A2): the greatest reporting time `<= s`; the least `> s`; any other
  choice.
- **C3. Consistency with `TumblingWindowLifetime`.** Decided by the owner, 2026-11-23, as an explicit
  consistency rule: `TumblingWindowLifetime(size, offset)` gives the same output as
  `HoppingWindowLifetime(size, size, offset)`. It is tested by running both on the same
  generated streams in every mode and comparing Trill's two outputs with each other. For point
  events it agrees with `TumblingWindowLifetime.md` C1 and with C2 of this file, when the
  tumbling boundaries (`RULINGS.md` RG3) and the reporting times are the same set; no source
  equates the two operators. (Added at pin y: `TumblingWindowLifetime.md` now also carries
  convention RG4, that an output's lifetime there does not depend on the input's end. Both
  reviewers of pin y's planted round read C3 with RG4 and RG3 as constraining the case `w = p`:
  there an event that is not a point event would get `[s', s' + w)`, whatever its end. This file
  does not fold that reading: whether C3, a consistency rule tested by comparing the two
  operators' outputs, fixes this operator's own output is the owner's to rule. A4 is otherwise
  as written. Ruled on 2026-12-16: where `w = p`, C3 with RG4 fixes this operator's own output;
  `RULINGS.md` RG63, a pointer added by ruling of 2026-12-16.)
- **Convention RG53. Every time value t with 0 <= t <= 2^41 is within the time domain, at
  most `MaxSyncTime` (A5, in part). Added by ruling of 2026-12-12.** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG53 (heading, and Decides, items 1 and 2), and it
  stays there; the point it answers in part is A5. Ruled by the owner, 2026-12-12 (his ruling of 09:52,
  item 1), and a CONVENTION by that ruling, which is its ground (RG53, Basis). A5 stays open for
  a time above 2^41 or below 0, and in every other part (RG53, heading).
  [`RULINGS.md` RG53]

## Source differences

- **C1. "Hop size".** QWG p.17: "In this example, the two parameters are the hop size and period
  respectively", and "every second (hop period), the resources consumed over the last day (hop
  size)": hop size is the first argument. `XML:HoppingWindowLifetime` calls the second "Period
  (or hop size)", and TRILL14 p.9 has a windowed count "with a window size of 1 hour and hop
  size of 10 minutes". This file says window size and period.

## Sources consulted

- `XML:HoppingWindowLifetime`, `XML:TumblingWindowLifetime`, `XML:QuantizeLifetime`,
  `XML:ProgressiveQuantizeLifetime`, `XML:AlterEventLifetime`, `XML:IsConstantHop`,
  `XML:ConstantHopLength`, `XML:ConstantHopOffset`, `XML:IsTumbling`, `XML:Offset` (the
  `upstream-b3d6b9b-v3` extract at the fold).
- QWG p.16-23. TRILL14 p.6-7, p.9. CEDR07 p.10-11. INT, ING, BP, UDA, HA: no mention of
  hopping windows.
- `_temporal-model.md`, `TumblingWindowLifetime.md`, `Count.md`, `Sum.md`, `RULINGS.md`, `Where.md`.
  (`RULINGS.md` and `Where.md` added by the advisor's adjudication of 2026-12-20 01:59 under the
  owner's word of 2026-12-18 18:38: this file cites them. The opening's "Builds on" list is left as
  it is.)
