# PointAtEnd

Builds on `_temporal-model.md` (`M5` and the like) and `RULINGS.md` (`RG5`). `(inferred from ...)`
marks a rule that the cited text implies but does not state.

**The sources are thin.** No prose source names this operator. All that is said of it is in three
XML summaries: the method's, its plan node's, and that node's `Kind`. Every rule rests on them and
on the model.

## Signature

From `XML:PointAtEnd`, one overload:

```csharp
public static IStreamable<TKey, TPayload> PointAtEnd<TKey, TPayload>(
    this IStreamable<TKey, TPayload> stream)
```

"Create a stream that reports all deaccumulations as an insert-only point stream (converts all
events into point events at end)."

`XML:PointAtEndPlanNode`: "A node in the query plan representing a lifetime transformation moving
the lifetime to a unit interval ("PointAtEnd") operation in the active, running query."
`XML:Kind`, for that node: "Indicates that the current node is an operation that adjusts every
event to be an interval of length 1 beginning at the end of its original interval."

## Parameters

- `stream`: the input stream. It has no description, and there is no other parameter.

## Conventions (decided by the owner)

None yet for this operator. Owner's rulings that bind: RG1 (model C2: duplicates are kept), RG2
(model C3: an end edge ends exactly one event), RG5 (M27 restated, with a permitted refusal and the
ENCODING-PARITY class) and RG6 (snapshot equality holds only between well-formed streams).

## Rules

For an input logical event `e` with key `k`, payload `p` and lifetime `[Vs, Ve)`:

- **R1.** Each input logical event with a finite `Ve` gives exactly one output event: the operator
  "converts all events" and "adjusts every event". (That it is exactly one is inferred from those
  words.) An event that never ends: A1. [XML:PointAtEnd; XML:Kind]
- **R2.** That output event has the lifetime `[Ve, Ve + 1)`: "an interval of length 1 beginning at
  the end of its original interval", a "point" event "at end", where a point event is "an interval
  event of length one". `Vs` plays no part in it. The largest finite end is no exception: for
  `Ve = MaxSyncTime` the lifetime is `[MaxSyncTime, InfinitySyncTime)`. (inferred: `MaxSyncTime`
  is declared as `InfinitySyncTime - 1` and "every event" is adjusted; no source speaks of this
  end.) In snapshot terms that is a point at `MaxSyncTime` like any other; its physical form is
  A4.
  [XML:Kind; XML:PointAtEnd; XML:CreatePoint; XML:InfinitySyncTime; model M28]
- **R3.** The output event has the payload and the grouping key of `e`. (inferred from the return
  type, whose `TKey` and `TPayload` are the input's, and from the summaries, which name only the
  lifetime as changed: "a lifetime transformation".) [XML:PointAtEnd; XML:PointAtEndPlanNode]
- **R4.** By input form (inferred from R1, R2 and the model). An interval event `[Vs, Ve)`: the
  point `[Ve, Ve + 1)`. A point event `[t, t + 1)` with `t` below `MaxSyncTime`: the point
  `[t + 1, t + 2)`, since its end is `t + 1`. With `t = MaxSyncTime` its end `t + 1` is
  `InfinitySyncTime`, which is not finite, so R1 and R2 do not cover it: A1. A start edge with
  its end edge: they are the one event `[Vs, Ve)` and give the one
  point `[Ve, Ve + 1)`. A start edge with no end edge is the event `[Vs, ∞)`: A1. An end edge is
  not an event of its own: it supplies the end of one start edge's event and gives no output
  beyond that event's point. [XML:InfinitySyncTime; model M5, M28, C3]
- **R5.** For every key `k` and time `t`, the output snapshot for `k` at `t` is the multiset of
  the payloads of the input events of key `k` with `Ve = t`. Several events with equal payloads
  that end at `t` give that many elements. (inferred from R1 to R3.) [model M7, M11, C2]
- **R6.** The operator is defined on events, not on snapshots: events that meet are told apart.
  `[a, b)` and `[b, c)` with one payload give points at `b` and at `c`; the one event `[a, c)`
  gives a point at `c` only. The output snapshot at `t` holds the elements that are in the input
  snapshot at `t - 1` and no longer in it at `t`, counted as multisets, and holds more than those
  only where an event with the same key and payload starts at `t`. "windows, and the separation
  of inserts and deletes, are not view update compliant". (That this operator is of that kind is
  inferred from "reports all deaccumulations": Deaccumulate is invoked "in response to an event
  entering or leaving the synopsis, respectively", for the leaving.)
  [CEDR07 p.10; UDA p.2; model M24, M26]
- **R7.** (Edge input; M27, RG5.) The same logical events given as intervals and as start and end
  edges give snapshot-equal output (R4): "specifying the input as edge events instead of interval
  events has no real impact on the query result". RG5 adds that PointAtEnd may instead refuse edge
  input with an error that names the cause; any other difference between the two encodings is an
  ENCODING-PARITY candidate where at least one form delivers output, as RG5 scopes that class (scope
  points 2 and 5); where both forms fail, the pair is outside it, and an error that does not name
  the cause is recorded as scope point 5 says. (The words from "where at least one form delivers
  output" to "as scope point 5 says" added at pin ar by the advisor's adjudication of 2026-12-20
  07:01 under the owner's word of 2026-12-18 18:38, as `Union.md` R7 has them.) The outputs compared
  must be well formed (RG6). [QWG p.26; model M5, M27; `RULINGS.md` RG5, RG6]
- **R8.** The output is in non-decreasing sync time order: "all operators in Trill process and
  produce tuples in this order". The sync time of an output point, here and in R9, is `Ve`, its
  start: that is the sync time of its interval event under A4(a), and of its start edge under
  A4(b). Under A4(b), where `Ve + 1` is finite, the point's end edge has the sync time `Ve + 1`
  (M6) and takes its place in the order there. For `Ve = MaxSyncTime` the point's end is
  `InfinitySyncTime` (R2) and it has no end edge: an end edge carries a finite end ("The end-edge
  provides the end time of the interval in case it is not ∞"; M4), and the start edge alone
  denotes `[MaxSyncTime, ∞)` (M5). The order among output events with equal sync time is not
  fixed by any source (model MA5). [INT p.1, p.2; model M4, M5, M6]
- **R9.** (When a point is emitted; inferred from R8 and M17.) For an event given as edges, the
  point's sync time is the one at which the end edge arrives. For an interval event, the point's
  sync time `Ve` is later than the event's own, `Vs`; the point may not leave before any output
  with a sync time below `Ve`, so it is held while a later input event could still give one. No
  source says when held output leaves: A3. When the input completes with `EndOfStream`, all the
  output of R1 is produced. [model M6, M17, M21, M22]
- **R10.** (Control items.) A punctuation or a low watermark gives no output data event. A
  punctuation is "a new type of non-data event"; it has a timestamp and no payload or lifetime
  (M16), so no end at which to place a point, and it "changes no snapshot" (M19). Data is a "start
  edge, end edge, or interval". (inferred; for a low watermark from `XML:CreateLowWatermark`, which
  takes a timestamp and no payload, and from INT p.5, which sets both apart from data events:
  "Punctuations and LowWatermarks are inlined into the databatch using sentinel OtherTime values".)
  Which control items the operator emits: A2.
  [QWG p.27; XML:IsData; XML:CreateLowWatermark; INT p.5; model M16, M19]

## Event form

- Under reading A4(a), and informational until A4 is settled: each output is one interval event
  of length one, not a start edge with an end edge, so the output holds no end edges. (inferred
  from "insert-only point stream" and "a point event (an interval event of length one)"; TRILL14
  calls a start edge an "insert into" and an end edge a "delete from" the database. No source
  defines "insert-only": A4.) [XML:PointAtEnd; XML:CreatePoint; TRILL14 p.6]
- Nothing is output for the start of an event (R2).
- The operator never merges or coalesces: events with equal key and payload that end together give
  separate points (R1, C2).

## Edge cases

- **Empty input.** No output data events (R1).
- **Simultaneous timestamps.** Events that end at one time give one point each, with equal
  lifetimes (R1, R5); their order is not fixed (R8). Events that start together and end apart give
  points at their own ends.
- **Intervals touching at a boundary.** Two points (R6).
- **A start edge with no end edge.** A1.
- **Punctuation only.** No output data events (R10). Control items emitted: A2.

## Ambiguities

- **A1. An event that never ends** (`[Vs, ∞)`: a start edge with no end edge). The summary's first
  clause, "reports all deaccumulations", gives nothing to report: such an event never leaves the
  synopsis. Its second clause, "converts all events into point events at end", and "every event"
  in `XML:Kind`, make no exception; the end is `InfinitySyncTime`, "a value beyond all other
  possible concrete time values". Reading (a): no output event. Reading (b): a point at
  `InfinitySyncTime`, which begins beyond `MaxSyncTime`, "The maximum possible time value
  processed by the system". Reading (c): an error. No source chooses, and none says that
  completion with `EndOfStream` ends an open event. An event with `Ve = MaxSyncTime` is not this
  case: its end is finite, and R2 gives its point. A point event at `MaxSyncTime` is this case:
  its end is `InfinitySyncTime` (R4).
- **A2. Punctuations and low watermarks emitted.** Model MA4. No source names this operator's.
  Reading (a): each one on the input is forwarded with its timestamp `T`, after every held point
  with a sync time below `T` (M17 and `RULINGS.md` RG23 require that order of a forwarded
  punctuation, within its partition on a partitioned stream; for a low watermark it is part of this
  reading only: the model leaves low watermarks out, RG23 decides nothing about them, and convention
  RG19, which puts a delivered low watermark after every data event with an earlier sync time, is
  decided for what ingress delivers (`Ingress.md` R11) and is not extended here; a point with sync
  time `T` may follow). Reading (b): forwarded with another timestamp. Reading (c): dropped. Reading
  (d): the operator adds its own. The general passages say only that time moving forward is
  "reported at the output as well" (BP p.2), and that a low watermark "informs downstream operators,
  and the query consumer, of a global minimum time" (INT p.16). (The parenthesis of reading (a) in
  place of one that read "(M17 requires that order of anything forwarded; a point with sync time `T`
  may follow)", at pin ar by the advisor's adjudications of 2026-12-20 07:01, 07:31 and 07:50 under
  the owner's word of 2026-12-18 18:38.)
- **A3. When a held point leaves** (R9). R9 gives only a bound: not before any output with a
  lower sync time. Reading (a): once input time has reached `Ve`. Reading (b): only once input
  time has moved past `Ve`, as M32 records for aggregates. Reading (c): earlier, as soon as no
  later input can give a point with a sync time below `Ve`; for input given as intervals, with no
  start edge open, that is once input time has reached `Ve - 1`, since a later interval starts at
  or after `Ve - 1` and so ends at or after `Ve`. Reading (d): later, on some other condition, as
  late as completion. The readings are not exhaustive. No source speaks of this operator; for one
  that rewrites lifetimes "the sources do not say how far the output is then complete" (M22).
  When the operator releases a point (this question) and when a flush delivers it (M30) are
  separate matters.
- **A4. "insert-only", and the physical form.** Reading (a): as in Event form. Reading (b): the
  phrase says only what a point stands for, and a point may leave as a start edge at `Ve` and an
  end edge at `Ve + 1`, where `Ve + 1` is finite. The readings are snapshot-equivalent (M24(a)).
  For `Ve = MaxSyncTime` the point's end is `InfinitySyncTime` (R2), which is also the
  "provisional end time" that a start edge carries (QWG p.25). Under (b) that point leaves as a
  start edge with no end edge: an end edge "establishes the (finite) end time" (QWG p.25; M4), so
  none can carry `InfinitySyncTime`. Under (a) no source says which form that point takes.

## Source differences

- **C1.** CEDR07 p.11 uses its lifetime operator to "easily get all inserts and deletes from a
  stream", and defines `Deletes(S)` with the new start computed from `Ve`. Its duration there is
  not length one (the extract prints the symbol as `!`, which elsewhere in it stands for ∞;
  inferred). CEDR07 does not name PointAtEnd: `Deletes(S)` is a related construction, not a
  competing definition of this operator. The rules follow the XML entries, which are Trill's own.

## Sources consulted

- `XML:PointAtEnd`, `XML:PointAtEndPlanNode`, `XML:Kind`, `XML:CreatePoint`, `XML:IsPoint`,
  `XML:IsData`, `XML:IsPunctuation`, `XML:CreatePunctuation`, `XML:CreateLowWatermark`,
  `XML:IsLowWatermark`, `XML:LowWatermarkOtherTime`, `XML:InfinitySyncTime`, `XML:MaxSyncTime`.
- QWG p.25-29. INT p.1-2, p.5, p.10, p.15-16. ING p.2-5. BP p.2. UDA p.1-2. TRILL14 p.4, p.6-7.
  CEDR07 p.10-11. All eight text sources searched for "PointAtEnd", "point at end", "deaccumulat"
  and "insert-only": the operator is named in none.
- `_temporal-model.md`, `RULINGS.md`, `Where.md`, `Select.md`, `AlterEventDuration.md`, `Join.md`,
  `Ingress.md`, `Union.md`; `PROCESS.md` sections 1 to 6 and `[withheld: SCHEMA.md]` for context only.
  (`Ingress.md` and `Union.md` added at pin ar by the advisor's adjudication of 2026-12-20 07:50
  under the owner's word of 2026-12-18 18:38: A2 cites `Ingress.md`, and R7's note cites
  `Union.md`.)
