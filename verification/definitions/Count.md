# Count

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state.

## Signature

From `XML:Count` (the file also lists unrelated members named `Count` on internal collections;
these two are the operator):

```csharp
public static IStreamable<TKey, ulong> Count<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source)
```

```csharp
public IAggregate<TSource, ulong, ulong> Count()
```

Both carry the summary "Computes a time-sensitive count aggregate using snapshot semantics." The
second is a method of `Window<TKey, TSource>`, used as `source.Aggregate(w => w.Count())`.

## Parameters

- `source`: the input stream; the payload type is unrestricted.
- There is no other parameter. The window over which events are counted is not a parameter: it is
  whatever lifetimes the input events have. [QWG p.17; UDA p.1]

## Rules

`S_k(t)` is the input snapshot of key `k` at time `t` (model M7).

- **R1.** For every key `k` and time `t` at which `S_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element, whose payload is the number of elements of `S_k(t)`.
  [XML:Count; UDA p.1; TRILL14 p.6-7; INT p.1; model M9, M14]
- **R2.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty. `source.Count()`
  and `Aggregate(w => w.Count())` never output zero for a count within A5's range. (inferred: the
  aggregate operator outputs only "for the non-empty aggregates" and removes empty entries "to
  maintain empty-preserving semantics", and QWG p.18 shows an aggregate with no output for a
  period that held no data.) (Corrected by the advisor's adjudication of 2026-12-19 05:35 under
  the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0535-nextpin2-plan-and-merged-failure-withdrawn.md]`, item 4; it read:
  "never output zero.")
  This does not cover `w.Where(p).Count()`, which `FilteredWindow` inherits from `Window`: whether
  that gives zero for a snapshot whose rows all fail `p` is `Where.md` A4.
  [INT p.13; TRILL14 p.7; QWG p.18; XML:FilteredWindow]
- **R3.** Every event counts as one, whatever its payload. Events with equal payloads count
  separately, and an event with a null payload counts. A null payload cannot enter through the
  `ToStreamable` overloads that take stream events, which throw "if any payload is null" (model
  M31); this rule speaks of one that reaches Count otherwise.
  [UDA p.2, p.6; TRILL14 p.7; XML:ToStreamable; model M11]
- **R4.** An event `[Vs, Ve)` is counted at `t` exactly when `Vs <= t < Ve`. Where one event ends
  and another starts at the same time, the one ending is not counted and the one starting is.
  [INT p.1; QWG p.29-30; model M2, M7]
- **R5.** The output has the grouping key of the events it counts and a payload of type `ulong`.
  Keys are counted separately; an ungrouped stream is one group. [XML:Count; TRILL14 p.6; INT p.2;
  model M12, M14]
- **R6.** For a key `k`, the output value can change only at a time that is the start or the end
  of one of `k`'s input events. [UDA p.1; INT p.1; model M8]
- **R7.** The output snapshots depend only on the input snapshots: snapshot-equivalent inputs
  (intervals or edges; one event or the same lifetime chopped) give snapshot-equivalent outputs.
  [XML:Count; QWG p.26; CEDR07 p.10 Def. 11; model M25]
- **R8.** (After a tumbling window.) In `source.TumblingWindowLifetime(d, o).Count()`, for each
  key `k` and window `[b, b + d)`: if `n >= 1` of `k`'s events are assigned to the window, the
  output snapshot for `k` is the single value `n` at every `t` in the window, for `n` within A5's
  range (beyond it, A5); if none is, it is empty throughout the window. (inferred from R1 and R2:
  by `TumblingWindowLifetime.md` R7 the snapshot Count sees is constant over a window and holds
  exactly the events assigned to it.) (Corrected by the advisor's adjudication of 2026-12-19 05:35
  under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0535-nextpin2-plan-and-merged-failure-withdrawn.md]`, item 5; it read:
  "the single value `n` at every `t` in the window; if none is".)
  Like that R7, this holds for an input made only of point events, and for other inputs only
  under reading (a) of `TumblingWindowLifetime.md` A2. Where the windows lie is that file's A3,
  and which window an event is assigned to is its A1, resolved by its convention C1 (decided by
  the owner). [XML:TumblingWindowLifetime; UDA p.1]
- **R9.** (After a tumbling window.) When a single point event is the only input, one aggregate
  output is produced, with a lifetime of `d` ticks. (inferred: the source states this for
  `d = 100`, `o = 0`, and the rule extends it to other values.) [XML:TumblingWindowLifetime]
- **R10.** `source.Count()` and `source.Aggregate(w => w.Count())` give the same output.
  (inferred from the two overloads' identical summaries and from TRILL14 p.7, which gives the
  `Aggregate` form as how "the user can compute a streaming count".) [XML:Count; TRILL14 p.7]
- **R11.** Output for a time `t` is not produced before input time has reached `t`. If the input
  ends without time reaching ∞, the counts for later times, including the decreasing counts as
  already-seen events end, are not produced. Reaching `t` is not enough for the count that begins
  at `t`: R13. [QWG p.28-30; TRILL14 p.7; model M21, M22]
- **R12.** `w.Count()` can be one of several aggregates in one `Aggregate(...)` call, whose
  results are combined "on a per-snapshot basis" by a last, merging expression. The count it
  contributes for a snapshot is that of R1, taken for a filtered position over the rows that pass
  its filter (`Aggregate.md` R3), for a count within A5's range (beyond it, A5) (this sentence is
  inferred); for a filtered position at a non-empty snapshot where no row passes its filter, what
  it contributes in such a call is not this file's to say: `Aggregate.md` R3 and A4. (Corrected by
  the advisor's adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 2; it read: "The count it
  contributes for a snapshot is that of R1 (this sentence is inferred).") (The words "; for a
  filtered position at a non-empty snapshot where no row passes its filter, what it contributes in
  such a call is not this file's to say: `Aggregate.md` R3 and A4" added by the advisor's
  adjudication of 2026-12-19 11:44 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1144-plan-pin-after-aj.md]`, point 1.) ("taken for a filtered position
  over the rows that pass its filter (`Aggregate.md` R3)," added by the advisor's adjudication of
  2026-12-19 12:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, `Count.md` R12.)
  (The pointer "part A, row 5" in the note before named by its heading by the advisor's
  adjudication of 2026-12-19 12:49 under the owner's word of 2026-12-18 18:38, point 3.5.)
  [TRILL14 p.7; UDA p.4]
- **R13.** The count that begins at a time `T` is output once sync time has moved past `T`, not when
  it reaches `T`: the operator outputs the start edges for a sync time "When sync-time moves
  forward" (TRILL14 p.7; likewise INT p.13, "When time moves forward, we issue start-edges"). A
  punctuation at `T` does not move time past `T`. So when input time stops at `T`, the count that
  begins at `T` is not produced. The end at `T` of the key's earlier count is described differently:
  TRILL14 p.7 outputs "an end-edge for the old aggregate state" when an event for the key arrives at
  `T`. Once such an event has arrived at `T`, the output may hold that end edge and does not have to
  (a CONVENTION, the owner's: `RULINGS.md` RG84). (Added by the advisor's adjudication of 2026-12-19
  under the owner's word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0343-nextpin-texts.md]`, item
  4.) (The sentence "Once such an event has arrived at `T`, … RG84)." in place of one that read
  "Whether, once such an event has arrived at `T`, the output must already hold that end edge, or
  may hold it without having to, is not decided (the advisor's adjudication of 2026-12-19 03:10,
  point 6, which put the choice to the owner).", at pin as by the owner's word of 2026-12-20 08:40,
  a CONVENTION, `RULINGS.md` RG84.) [TRILL14 p.7; INT p.13; QWG p.27-29; model M32]

## Event form

- For each key, the output events have non-overlapping lifetimes and together cover exactly the
  times at which `S_k(t)` is not empty, for a count within A5's range (beyond it, A5). (inferred
  from R1, R2 and R6.) (Corrected by the advisor's adjudication of 2026-12-19 06:10 under the
  owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0610-nextpin2-r1-not-clean-10b-nullpayload.md]`, point 7: the clause on
  A5's range was added; it read: "the times at which `S_k(t)` is not empty.") [UDA p.1; INT p.13]
- The operator is described as issuing a start edge for a key's new value when time moves past
  the time of the change, and an end edge for the key's previous value when its state next
  changes. [TRILL14 p.7; INT p.13]
- After a tumbling window, when a single point event is the only input, the output is described
  as "a single aggregate output ... with a lifetime" of `d` ticks (R9; stated with `d = 100`,
  `o = 0`). (Corrected by the advisor's adjudication of 2026-12-19 09:57 under the owner's word
  of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0957-plan-pin-after-ai-and-formal-next.md]`, point
  C1; it read: "After a tumbling window, a non-empty window's output, for a count within A5's
  range (beyond it, A5), is described as "a single aggregate output ... with a lifetime" of `d`
  ticks (stated for a single point event with `d = 100`, `o = 0`: R9)." Its words "for a count
  within A5's range (beyond it, A5)" were added by the advisor's adjudication of 2026-12-19
  09:03 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0903-pinai-r2-h1-h8-round3-last.md]`, point 7.)
  [XML:TumblingWindowLifetime]
- Whether a new output event begins at a change that leaves the count the same is A1; interval or
  edge pair is A2.

## Edge cases

- **Empty input.** No output data events (R2).
- **Simultaneous timestamps.** Events starting at `t` are counted at `t` together: one value for
  each key, not one for each event, for a count within A5's range (R1; beyond it, A5).
  (Corrected by the advisor's adjudication of 2026-12-19 08:20 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 2; it read:
  "Events starting at `t` are counted at `t` together: one value for each key, not one for each
  event (R1).")
- **Intervals touching at a boundary.** For `[a, b)` and `[b, c)` of one key, of the two, the
  count at `b` includes only the second (R4). If the count is the same on both sides of `b`, one
  output event or two meeting at `b` is A1. ("of the two" added by the advisor's adjudication of
  2026-12-19 14:46 under the owner's word of 2026-12-18 18:38.)
- **A single event** `[Vs, Ve)`. Its key's output snapshot is the value 1 throughout `[Vs, Ve)`
  and empty elsewhere (R1, R2).
- **Punctuation only.** No output data events (R2). Punctuations emitted: model MA4.
- **Empty windows.** No output for the window; no zero-valued event (R2, R8).
- **Adjacent non-empty windows.** Each has its own value, for a count within A5's range (R8;
  beyond it, A5); if the values are equal, one event or two is A1. (Corrected by the advisor's
  adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 2; it read: "Each has its own
  value (R8); if the values are equal, one event or two is A1.")
- **Unbounded events.** Counted at every `t` with `Vs <= t < ∞` (R4), so that key's last output
  has no end, for counts within A5's range (beyond it, A5). (Corrected by the advisor's
  adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 2; it read: "Counted at every
  `t >= Vs` (R4), so that key's last output has no end.") (Corrected by the advisor's adjudication
  of 2026-12-19 12:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, heading "every
  `t >= Vs`"; it read: "Counted at every `t >= Vs` (R4)".) (The pointer "part A, row 10" in the
  note before named by its heading by the advisor's adjudication of 2026-12-19 12:49 under the
  owner's word of 2026-12-18 18:38, point 3.5.)

## Ambiguities

- **A1. Does a new output event begin when the input changes but the count does not?** This
  arises when as many of a key's events end as start at one time, or between adjacent windows
  holding equally many events. Reading (a): a new output event begins whenever the key's set of
  live events changes. Reading (b): only when the count's value changes. The general algorithm, as
  described, is (a): TRILL14 p.7 outputs an end edge for the old aggregate whenever an event for
  the key arrives at a new sync time, and outputs state "for each endpoint", with no test for an
  unchanged value. What stays open is whether the specialised forms of the operator do the same:
  INT p.13 says that they "simplify/elide certain parts of the code for efficiency", and TRILL14
  p.7 that `IsConstantHop` "allows us to optimize for tumbling windows".
  `XML:TumblingWindowLifetime` says aggregates "only produce output when the input changes",
  which fits (a) and does not exclude (b). UDA p.1 says an aggregate "can only change its output
  value in response to a change in the input synopsis", which fits both. `XML:Stitch` implies
  that a stream can hold a new event where a value did not change: Stitch exists so that "if a
  value in a signal doesn't change, then the stream won't have new events". The readings are
  snapshot-equivalent. (The word "only" taken out after "INT p.13 says", at the pin after pin at
  by the advisor's adjudication of 2026-12-20 22:20 under the owner's word of 2026-12-18 18:38:
  INT p.13 says more of the second case, a FIFO queue.)
- **A2. Interval or edge pair?** The general algorithm in TRILL14 p.7 and INT p.13 emits start
  edges and end edges. Whether the forms specialised for constant-duration or tumbling input emit
  intervals instead is not stated: `XML:TumblingWindowLifetime` and QWG p.17-18 speak of an output
  with a lifetime, which fits either, and TRILL14 p.7 mentions an optimization for tumbling
  windows without saying whether it changes the form.
- **A3.** (withdrawn: not an ambiguity. `XML:Count` declares the result as `ulong`, and R5 follows
  it. The difference from TRILL14 p.7 is recorded as C1 below.)
- **A4.** (withdrawn in round 2 of the fold: settled as R13. It asked whether the count for the
  current time `T` is produced when input time stops at `T`. TRILL14 p.7, INT p.13 and
  QWG p.27-29 say it waits until time moves past `T`, and no source states the opposite; see
  model M32.)
- **A5. Overflow.** No source says what happens if a snapshot holds more events than a `ulong`
  can count. R1 is stated for counts within its range. Reading (a): the count wraps round modulo
  `2^64`, so that `2^64` events count 0, as unchecked addition would in the `oldCount + 1` of
  TRILL14 p.7. (Corrected by the advisor's adjudication of 2026-12-19 08:20 under the owner's
  word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 7; it
  read: "Reading (a): the count wraps round to 0, as unchecked addition would in the
  `oldCount + 1` of TRILL14 p.7.") Reading (b): an error is
  raised. Reading (c): the count stays at the largest `ulong`. `XML:Count` gives only the type,
  and UDA p.3 only names "the risk of overflow" for a sum; no source supports one reading over
  another.

## Conventions (decided by the owner)

Each entry is a pointer to a rule that no allowed source settles, decided by the owner. (Section
added at pin as by the advisor's adjudication of 2026-12-20 10:02 under the owner's word of
2026-12-18 18:38, as `RULINGS.md` RG35 asks.)

- **C3. Convention RG84, ruled by the owner on 2026-12-20 (08:40).** A pointer, not a
  restatement: the wording is in R13 and in `RULINGS.md` RG84, and it stays there. (Numbered C3
  because C1 and C2 below are source differences.)

## Source differences

- **C1. The payload type.** `XML:Count` declares `ulong`. TRILL14 p.7 shows Count's state starting
  at `0L`, a signed `long`. R5 follows the XML declaration; the numeric value is the same.
- **C2. Null payloads.** UDA p.6 says the built-in Count "does count null values".
  `XML:ToStreamable` says ingress throws "if any payload is null". The two concern different
  stages (R3).

## Sources consulted

- `XML:Count`, `XML:CountNotNull`, `XML:Aggregate`, `XML:TumblingWindowLifetime`, `XML:Window`,
  `XML:FilteredWindow`, `XML:ToStreamable`, `XML:Stitch`.
- UDA p.1-7. QWG p.16-18, p.26-30. TRILL14 p.6-7. INT p.1-2, p.12-13. CEDR07 p.10.
- `_temporal-model.md`, `TumblingWindowLifetime.md`, `Aggregate.md`, `Where.md`, `RULINGS.md`.
  ("p.26-30" in place of "p.26, p.28-30", and "`Aggregate.md`, `Where.md`" added, by the advisor's
  adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18 18:38.) (`RULINGS.md` added
  at pin as by the advisor's adjudication of 2026-12-20 09:12 under the owner's word of 2026-12-18
  18:38: R13 cites RG84.)
