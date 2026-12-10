# AlterEventDuration

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state.

## Signature

From `XML:AlterEventDuration`, three overloads.

**D1**, a constant: "Changes the Ve of each event according to the duration provided".

```csharp
public static IStreamable<TKey, TPayload> AlterEventDuration<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long duration)
```

**D2**, a function of the start time: "Changes the Ve of each event according to the
durationSelector, which is a function of start time".

```csharp
public static IStreamable<TKey, TPayload> AlterEventDuration<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    Expression<Func<long, long>> durationSelector)
```

**D3**, a function of the start and end times: "Changes the Ve of each event according to the
durationSelector, which is a function of start and end times".

```csharp
public static IStreamable<TKey, TPayload> AlterEventDuration<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    Expression<Func<long, long, long>> durationSelector)
```

R1 to R4 and R8 to R11 apply to all three overloads. R5 and R6 apply to D1, R7 to D2 and D3,
R12 to D1 and D2, R13 to D3.

## Parameters

- `source`: "Source stream".
- `duration` (D1): "the new lifetime of the event", in ticks. Its XML description is empty.
  `StreamEvent.InfinitySyncTime` is a documented value (R6). [QWG p.12; XML:AlterEventDuration]
- `durationSelector` (D2, D3): "Function which recomputes the event duration", from the event's
  start time (D2), or from "the initial start and end times of the transformed event" (D3).
  [XML:AlterEventDuration; QWG p.12]

The sources state no restriction on any value. Zero and negative durations: A1. Large ones: A2.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

For an input logical event `e` with lifetime `[Vs, Ve)`, the new duration `d(e)` is `duration`
(D1), `durationSelector(Vs)` (D2) or `durationSelector(Vs, Ve)` (D3).

- **R1.** Each input logical event gives exactly one output event. None is dropped and none is
  added. (inferred from "of each event"; the AlterLifetime of CEDR07 Def. 12 likewise maps each
  input event to one event.) This is stated for new lifetimes that are valid (A1).
  [XML:AlterEventDuration; CEDR07 p.10 Def. 12]
- **R2.** The output event starts at `Vs`: only the end changes. (inferred: the summary names only
  "the Ve", where `AlterEventLifetime` "Changes the Vs and Ve of each event" and is the operator
  that "can change both the start time and event duration".)
  [XML:AlterEventDuration; XML:AlterEventLifetime; QWG p.17]
- **R3.** The output event has the payload and the grouping key of its input event. (inferred
  from the return type and from the summary, which names nothing else as changed; CEDR07 Def. 12
  keeps `e.Payload`.) [XML:AlterEventDuration; CEDR07 p.10 Def. 12]
- **R4.** For a finite `d(e)`, the output lifetime is `[Vs, Vs + d(e))`. The value is a duration
  counted from the start. It replaces the event's old duration; it is not added to it, and it is
  not an end time. "The parameter passed to the operator is the new lifetime of the event"; with
  `AlterEventDuration(1)` "we change the lifetimes back to 1 chronon". (That the end is
  `Vs + d(e)` is inferred from the word "duration" and from CEDR07 Def. 12, whose output ends at
  the new start plus the computed duration: "the durations of the event lifetimes are computed
  from" its second function.) [QWG p.12, p.20; XML:AlterEventDuration; CEDR07 p.10 Def. 12]
- **R5.** (D1.) Every output event has the same duration, whatever duration its input event had:
  "this version of AlterEventDuration only allows constant lifetimes". A shorter, a longer and an
  unbounded input event all get `duration`. (the second sentence is inferred: the new end is set
  "according to the duration provided", with no reference to the old end.)
  [QWG p.12; XML:AlterEventDuration]
- **R6.** (D1, `duration` = `StreamEvent.InfinitySyncTime`.) The output lifetime is `[Vs, ∞)`:
  "we can extend the lifetime of every event so that every lifetime is infinitely long". The end
  is ∞ itself, not `Vs` plus the numeric value of `InfinitySyncTime`. (inferred from QWG p.12-13
  Figure 28, whose EndTime column reads `InfinitySyncTime` for every start time.)
  [QWG p.12-13; XML:InfinitySyncTime; model M1]
- **R7.** (D2, D3.) The selector receives the event's own times and nothing else: its start (D2),
  or its start and end (D3). So, for a selector that is a pure function of its arguments, `d(e)`
  does not depend on the payload, the key or any other event. (inferred from the selector's type
  and "a function of start time", "a function of start and end times". The type does not stop a
  selector from reading other state: A6.) An event that arrives as edges: R12 and A3.
  [XML:AlterEventDuration; QWG p.12]
- **R8.** The operator is defined on events, not on snapshots: snapshot-equivalent inputs need
  not give snapshot-equivalent outputs (one event, and the same lifetime chopped into several,
  give different outputs). CEDR07 says "windows, and the separation of inserts and deletes, are
  not view update compliant", and calls its lifetime operator (written both AdjustLifetime and
  AlterLifetime there) "our one non-view update compliant operator". (That this operator is of that kind is inferred from "Changes the Ve of each event"
  and from QWG p.14: it "modifies the time interval associated with each event".) Events with
  equal payloads stay separate events. [CEDR07 p.10; QWG p.14; model M11, M26]
- **R9.** Later operators see only the new lifetimes: the operator exists "to manipulate
  lifetimes, and therefore change how data is combined in subsequent computations". The output
  snapshot at `t` holds the (key, payload) of each input event with `Vs <= t < Vs + d(e)`, or
  with `Vs <= t` under R6. (the second sentence is inferred from R1 to R6.)
  [QWG p.12; model M7]
- **R10.** The output is in non-decreasing sync time order, and each output event starts at the
  sync time at which its input event starts (R2). The order among events with equal sync time
  is not fixed: "No source orders two events that have the same sync time" (model MA5).
  [INT p.2; model M6, MA5]
- **R11.** For a finite constant `c` that gives a valid lifetime (A1), D1 with `c` and D2 or D3
  with a selector that returns `c` for every event give the same logical output: R4 gives each
  event `[Vs, Vs + c)` in each case. This holds between D1 and D2 for every input, and between
  either of them and D3 for input events given as intervals. For D3 on an event given as edges
  it holds too wherever D3 gives a result at all: a selector that returns `c` returns it
  whatever end argument it receives, so readings (a) and (b) of A3 both give `[Vs, Vs + c)`,
  and only reading (c) of A3, under which D3 is not defined for edge input, gives none.
  (inferred from R4, whose `d(e)` is the selector's result, "Function which recomputes the
  event duration", and for edge input from R12, which covers D1 and D2 only. QWG p.12 compares
  the constant overload only with D3, in an example whose constant is `InfinitySyncTime`, and
  only on performance: "performance will be significantly better". No source says that the
  physical form is the same: A4.) For `c` = `InfinitySyncTime`: A2.
  [QWG p.12; XML:AlterEventDuration]
- **R12.** (D1, D2.) The logical output does not depend on whether an input event is given as an
  interval event or as a start edge and an end edge: for the event `[Vs, Ve)` it is that of R4
  or R6 in both cases. "specifying the input as edge events instead of interval events has no
  real impact on the query result"; and under D1 and D2 the new duration needs only `Vs`, which
  the start edge carries. An event whose start edge has no end edge is the event `[Vs, ∞)`,
  "semantically treated as having an unbounded lifetime", and is treated in the same way.
  (inferred from the passages quoted and from R4 to R6.) D3 is not covered here: no source speaks
  of the start-and-end overload on edge input; R13 gives its lifetime, on the owner's ruling. What is
  emitted for edge input, and when, is A3. [QWG p.25, p.26; model M5, M27]
- **R13. (D3 on edge input; ruled by the owner, 2026-11-22 17:15 PST.)** For an event given as a
  start edge and its end edge, the logical output under D3 equals the output for the same event
  given as the interval `[Vs, Ve)`: the selector gets the logical `Ve`. Derived from model M5:
  "A start edge and its end edge denote the one event `[Vs, Ve)`", so the event D3 is applied to is
  that interval. **Acceptable engine behaviour** (the owner's words): "produce that result, or refuse
  with a stated error. A different result is a defect." This settles the first question of A3; the readings it sets aside, (b) and (c), are kept
  there. The output's order is that of R10: non-decreasing sync time, with the order
  among equal sync times not fixed (model MA5). What is emitted at the start edge and at the end
  edge, and when, stays open (A3, second question). [model M5, M6; owner ruling]

## Event form

- **Infinite duration (R6).** The output events are start edges, and no end edge is output:
  `AlterEventDuration(StreamEvent.InfinitySyncTime)` is given as the way to "convert the events
  back to start edges (if you want)"; "When other-time is ∞, it is a start-edge"; and "The
  special case of constant duration=∞ indicates a start-edge-only stream". An input end edge
  therefore yields no output event (inferred from R6). [BP p.3; TRILL14 p.6, p.7]
- **Finite duration.** The end of each output event is known at its start, so it can be given as
  an interval event. TRILL14 p.6 describes such an operator, "the stateless Window operator": "It
  simply sets other-time to sync-time + 5mins", "it drops end-edges", and "start-edges get
  converted into intervals when we set other-time". No source says that `AlterEventDuration` is
  that operator: A4. [TRILL14 p.6]
- The operator never merges, splits or coalesces events (R1).
- No source says which stream properties (such as `IsConstantDuration`) the output carries.

## Edge cases

- **Empty input.** No output data events (R1).
- **Simultaneous timestamps.** Each event is treated on its own. Under D1 and D2, events with
  the same start get the same output lifetime; under D3 they may differ with their ends.
- **Intervals touching at a boundary.** `[a, b)` and `[b, c)` are two events, each with its own
  new end (R8). With a duration longer than `b - a` they overlap in the output; with a shorter
  one a gap opens.
- **A single event.** One output event: `[Vs, Vs + d(e))` (R4), or `[Vs, ∞)` (R6).
- **Punctuation only.** No output data events (R1). Punctuations emitted: A5.
- **A group whose events all end.** The operator acts per event, not per key (R5, R7): each event
  gets its new end whatever the other events of its key do. Under R6 no event of any key ends.
- **An unbounded input event.** Under D1 and D2 with a finite duration it becomes
  `[Vs, Vs + d(e))` (R4, R5, R12). Under D3 it is edge input, so A3; readings (a) and (b) of
  A3 both give the selector `InfinitySyncTime` as its end argument.

## Ambiguities

- **A1. A zero or negative duration.** The new lifetime would have `Ve <= Vs`, which model M3
  calls invalid. Readings: (a) an error; (b) the event is dropped; (c) the event is output with
  that lifetime (under the encoding of TRILL14 p.6 an other-time below the sync-time marks an end
  edge); (d) the absolute value is used, as CEDR07 Def. 12 writes its duration between bars. No
  Trill source says, for the constant or for a selector's result. Reading (d) covers only a
  negative duration: a duration of zero still gives `Ve = Vs`.
- **A2. Large durations.** (i) `Vs + d(e)` at or beyond `InfinitySyncTime`, or beyond the range
  of `long`: capped at ∞, which makes the lifetime unbounded; capped at `MaxSyncTime` ("The
  maximum possible time value processed by the system", `InfinitySyncTime - 1`), which keeps it
  finite; an error; or wrapped. No source says. (ii) A selector (D2, D3) that
  returns `InfinitySyncTime`: reading (a) the lifetime is infinite, as in R6; reading (b) the
  end is `Vs` plus that value. QWG p.12 states R6 only for the constant overload.
- **A3. An input event given as a start edge and an end edge.** Two questions.

  *D3: which lifetime?* **Settled by R13 (the owner's ruling, 2026-11-22 17:15 PST): reading (a).**
  R12 does not
  cover D3. Under D3 the end is not known when the start edge arrives. QWG p.25-26, read again
  in full, name neither this operator nor a duration that depends on an event's end; so the
  readings below are candidates, and the one listed first is the one the sources make most
  direct.
  - (a) The logical output is that of the interval `[Vs, Ve)`: the selector gets the logical
    `Ve`. It is first because it is what the one general passage gives: "specifying the input as
    edge events instead of interval events has no real impact on the query result" (QWG p.26;
    model M27). That passage is a remark about an input stream in the guide's example. When
    `Vs + d(e) < Ve`, the new end lies before the time at which the end edge arrives, so under
    (a) the event's output must be held back until its end edge arrives, or come out of sync
    time order; no source describes either.
  - (b) The selector is applied to the start edge with `InfinitySyncTime` as its end (QWG p.25:
    a start edge has "the provisional end time" of `InfinitySyncTime`), and again, with the end
    then known, when the end edge arrives. The result can differ from the interval's.
  - (c) D3 is not defined for edge input.

  For an event that never ends, (a) and (b) agree: the end argument is `InfinitySyncTime`. For
  a selector that does not use its end argument, (a) and (b) give the same lifetime (R11).

  No source states a rule for this overload on this input; R13 states one on the owner's ruling,
  derived from model M5.

  *All overloads: what is emitted, and when?* Under D1 and D2 the new end needs only `Vs`; what
  the end edge's arrival then causes is not stated (TRILL14 p.6, of its Window operator: "it
  drops end-edges"). No source says what any overload emits at the start edge or at the end
  edge.
- **A4. Physical form for a finite duration.** One interval event, or a start edge and an end
  edge. TRILL14 p.6 speaks of intervals, but of an operator it calls Window. The readings are
  snapshot-equivalent.
- **A5. Punctuations.** Model MA4. Starts do not move (R2), so forwarding each input punctuation
  unchanged would keep the order; no source says that this is what happens.
- **A6. The selector.** `XML:AlterEventDuration` says of it only "Function which recomputes the
  event duration". No source says how often it is evaluated, or covers one that throws or is
  not a pure function of its arguments.

## Source differences

- **C1. "Duration" as a new value or as an amount added.** `XML:AlterEventLifetime` describes
  its constant `duration` as "Amount to alter the durations by". QWG p.17 says of that call that
  it will "set the duration to 3600 ticks", and QWG p.12 says of this operator "the new lifetime
  of the event". R4 follows QWG. Adding to a lifetime is a separate method, `ExtendLifetime`:
  "Create a stream that extends all event lifetimes by a fixed amount."

## Sources consulted

- `XML:AlterEventDuration`, `XML:AlterEventLifetime`, `XML:ExtendLifetime`,
  `XML:ShiftEventLifetime`, `XML:ClipEventDuration`, `XML:InfinitySyncTime`, `XML:MaxSyncTime`,
  `XML:UtcTicks`, `XML:IsConstantDuration`, `XML:ConstantDurationLength`, `XML:DurationFunction`,
  `XML:AlterLifetimePlanNode`, `XML:IsIntervalFree`, `XML:IsStartEdgeOnly`.
- QWG p.12-17, p.20-22, p.25-26. BP p.3. TRILL14 p.6-8. CEDR07 p.10-11. INT p.1-2 (INT has no
  passage on altering lifetimes).
- `_temporal-model.md`, `TumblingWindowLifetime.md`.
