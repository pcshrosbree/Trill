# Chop

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state. The sources are one XML sentence and QWG p.19-21, whose
only example has offset 0.

## Signature

From `XML:Chop`, the one public overload:

```csharp
public static IStreamable<TKey, TPayload> Chop<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long offset,
    long period)
```

"Performs the 'Chop' operator to chop (partition) long-lasting intervals and edges across beat
boundaries."

`offset` comes before `period`; the window lifetime operators put `offset` last.

## Parameters

`XML:Chop` describes no parameter.

- `source`: the input stream.
- `period`, `p` below: the distance between chop locations. "The chop locations are periodic and
  are specified using a period and an offset." [QWG p.20]
- `offset`, `o` below: where the locations are aligned. Of `Chop(0, 3600)`: "We then Chop these
  lifetimes every 3600 ticks aligned to a chop on the 0th tick." [QWG p.20]

No source restricts either value (A2). A *chop location* is a time in a set `L` (R3, A1, A6).

## Rules

`e` is an input logical event with lifetime `[Vs, Ve)`.

- **R1.** Each input event gives one or more output events, each with the payload of `e`: "Chop
  creates, from a single event, multiple events with identical payloads and consecutive lifetimes
  that, collectively, cover the entire lifetime of the original event." Each has the grouping key
  of `e`. (the key is inferred from the return type, which keeps `TKey`.) [QWG p.20; XML:Chop]
- **R2.** The output lifetimes of `e` are valid (model M3) and consecutive, each ending where the
  next starts; the first starts at `Vs`, the last ends at `Ve`, and together they are exactly
  `[Vs, Ve)`. (that nothing is added outside `[Vs, Ve)` is inferred from "(partition)".)
  [QWG p.20; XML:Chop; model M3]
- **R3.** With `o = 0`, tick 0 and every positive multiple of `p` are chop locations: "every
  3600 ticks aligned to a chop on the 0th tick". Whether the negative multiples of `p` are
  locations too is not stated, since the guide has no negative time: A6. Other offsets: A1.
  [QWG p.20]
- **R4.** `e` is cut only at chop locations `c` with `Vs < c < Ve`. Under reading (a) of A5 it
  is cut at every such location: with those locations `c1 < ... < cn`, the output lifetimes
  are `[Vs, c1)`, `[c1, c2)`, ..., `[cn, Ve)`; with none, the one output event is `[Vs, Ve)`.
  Under reading (b) of A5 an event that is not "long-lasting" is not cut, and its one output
  event is `[Vs, Ve)`. So for an event that crosses a location the result of this rule depends
  on A5, which is open. (inferred from R2 and from the locations being
  "specified using a period and an offset", so by nothing else; a location equal to `Vs` or `Ve`
  cuts nothing, since a piece of length zero is not a valid lifetime. QWG Figure 51 fits: extra
  rows appear at 3600, 7200 and 10800 only for events alive across those ticks, and none for an
  event that ends on one. "long-lasting": A5.) [QWG p.20 Figures 50-51; model M3]
- **R5.** The output snapshot equals the input snapshot at every time: the streams are
  snapshot-equivalent (model M23) and differ in event form as in M24(b). (inferred from R1 and
  R2.) `XML:Stitch` calls itself "the reverse of the 'Chop' operator" and says "mathemtically,
  the two should be identical". [QWG p.20; XML:Stitch; model M24]
- **R6.** Chop acts on each event alone. It merges nothing: not the pieces of different events,
  and not events with equal payloads whose lifetimes meet. (inferred from "from a single
  event".) [QWG p.20]
- **R7.** Each piece is a separate event for later operators, with its own start time: a
  selector that reads the start time after Chop gives the extra events "the beginning of the new
  lifetime after chopping". Operators that read lifetimes can therefore tell the output from the
  input. [QWG p.20; XML:Select; model M26]
- **R8.** An event that never ends, `[Vs, ∞)`, gives a piece starting at `Vs` and one starting at
  every chop location after `Vs`, without end: such rows "are repeated for all time, leading to
  a massive amount of output", and "This happens because these three lifetimes are not clipped".
  How much of this is produced: A3. [QWG p.21]
- **R9.** The logical output is the same whether `e` is given as an interval or as a start edge
  and an end edge. (inferred: the summary names "intervals and edges", and "specifying the input
  as edge events instead of interval events has no real impact on the query result".)
  [XML:Chop; QWG p.26; model M5, M27]
- **R10.** The output is in non-decreasing sync time order: "All sync times of all events, after
  dropping or adjusting, must be non-decreasing." The interval event or start edge of a piece
  that starts at `c` has sync time `c`. (the second sentence is inferred from model M6.)
  [QWG p.23; model M6]

## Event form

- The pieces of R4 are the output events. They are not coalesced (R6).
- Whether a piece is an interval event or a start edge and an end edge is not stated (A4).
  `XML:Stitch` acts "when it finds an END payload and a BEGIN payload at the same time"; that
  says what Stitch removes, not what Chop emits.
- No source says which stream properties the output carries.

## Edge cases

- **Empty input; punctuation only.** No output data events (R1). Punctuations: model MA4.
- **Simultaneous timestamps.** Each event is cut alone, at the same locations (R4, R6). The
  order of pieces with equal sync time is model MA5.
- **An event that starts or ends on a chop location.** No cut there (R4).
- **Intervals touching at a boundary.** `[a, b)` and `[b, c)` stay two events, whether or not
  `b` is a chop location (R6).
- **A single event.** R4. A point event is never cut: no time lies strictly inside `[t, t + 1)`.
- **An event that never ends.** R8 and A3.
- **Extreme values.** With period 1 every tick from 0 on is a location under R3 (ticks before
  0: A6). Under reading (a) of A5 an event `n` ticks long that starts at 0 or later then gives
  `n` pieces (R4), if that value is permitted; under reading
  (b) of A5 an event that is not "long-lasting" stays whole. Others: A2.

## Ambiguities

- **A1. Chop locations when `offset` is not 0.** Reading (a): `L = { o + k*p }` for every
  integer `k`, so there is a chop at tick `o`. Reading (b): only `k >= 0`, so nothing is cut
  before `o`. QWG p.20 has only `o = 0`, "aligned to a chop on the 0th tick", and non-negative
  times, which fits both. `XML:Offset` says only "The offset value in the beat operation." No
  source says whether an offset that is negative, or `p` or more, is allowed. Reading (c): any
  other set of periodic locations that the sources do not exclude. (a) and (b) are candidates,
  not a full account of non-zero offsets; with (c) the list is complete.
- **A2. Permitted values.** No source restricts `period` or `offset`, or covers a period of zero
  or less. Readings: an error when the query is built; an error when it runs; no chopping; or
  any other behaviour that the sources do not exclude. The first three are candidates, not a
  full list; with the last the list is complete. No source supports one.
- **A3. An event that never ends: when its pieces are produced.** The logical output is that
  of R8 and is not in question: the rows "are repeated for all time", and the guide bounds the
  input with a join "To avoid producing infinite output in this case" (QWG p.21). Open is only
  how far production goes, and when. Reading (a): a piece is produced as input time reaches
  its location, with no last one, so the output never completes once time moves to ∞ (model
  M21). Reading (b): pieces are produced for every location up to the largest time value,
  `MaxSyncTime`, "The maximum possible time value processed by the system", and no further. No
  source says which, or whether the piece starting at `c` is produced when time reaches `c` or
  when it passes `c`. (Folded: an earlier draft had a reading under which production stops and
  the last piece has no end. It was removed: it gave a different logical output from R8.)
  [QWG p.21; XML:MaxSyncTime; model M21, M29]
- **A4. Physical form and timing.** An input interval is known whole at `Vs`, but its later
  pieces have later sync times (R10); for a start edge the end is not yet known. Whether pieces
  are intervals or edge pairs, and when each is emitted, is not stated. The readings are
  snapshot-equivalent.
- **A5. "long-lasting".** Reading (a): descriptive; every event that crosses a location is cut
  (R4). Reading (b): only events longer than some length are cut. QWG gives the locations by
  period and offset alone; Figure 51 has no event shorter than the period that crosses one.
- **A6. Chop locations before tick 0, with `offset` 0.** R3 gives the locations from tick 0
  on. For times before 0:
  - (a) every negative multiple of `p` is a location too, so `L = { k*p }` for every integer
    `k`;
  - (b) there is no location before tick 0, so an event is not cut there;
  - (c) any other set of locations before tick 0 that the sources do not exclude.

  QWG p.20 says only "every 3600 ticks aligned to a chop on the 0th tick", and every time in
  its example (Figures 47 to 53) is 0 or more. No source gives an event or a chop at a
  negative time, or says that times before 0 are or are not chopped. This is the question of
  A1's readings (a) and (b), for offset 0. With (c) the list is complete. [QWG p.18-21]

## Source differences

- **C1.** `XML:BeatPlanNode`: "A node in the query plan representing breaking up each event
  timeline into equal intervals." Under R4 the first and last pieces can be shorter than the
  rest. No source says this node is Chop's; the link is "beat boundaries" in `XML:Chop`. R2
  follows QWG.

## Sources consulted

- `XML:Chop`, `XML:Stitch`, `XML:BeatPlanNode`, `XML:Period`, `XML:Offset`, `XML:Kind`,
  `XML:Select`, `XML:MaxSyncTime` (the `upstream-b3d6b9b-v3` extract at the fold).
- QWG p.16-23, p.25-27. CEDR07 p.10-11. TRILL14 p.6-7. INT, ING, BP, UDA, HA: no mention of
  chop or beat.
- `_temporal-model.md`, `TumblingWindowLifetime.md`, `AlterEventDuration.md`.
