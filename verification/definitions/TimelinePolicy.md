# TimelinePolicy

Builds on `_temporal-model.md` and on `Ingress.md`, whose forms F3 (`ToAtemporalStreamable`) and F4
(`ToAtemporalArrayStreamable`, `RegisterAtemporalArrayInput`) and whose terms (*supplied*, *delivered*,
*control item*) are used here. `(inferred from ...)` marks a rule that the cited text implies but does not
state.

No prose source (QWG, INT, ING, BP, UDA, HA, TRILL14, CEDR07) mentions `TimelinePolicy`, its `Sequence` and
`WallClock` methods, or atemporal ingress; INT p.3 only lists "Relational (atemporal) queries" among the
processing models. Every rule here rests on the XML entries quoted, and most questions are open.

## Members

From `XML:TimelinePolicy`, `XML:WallClock` and `XML:Sequence`:

```csharp
public class TimelinePolicy
public TimelinePolicy()
public static TimelinePolicy WallClock(TimeSpan punctuationInterval = default)
public static TimelinePolicy Sequence(int sampleSize)
```

- The class: "Specifies how to assign a monotonically increasing temporal component to intrinsically
  atemporal data."
- The constructor: "Empty constructor for serialization purposes."
- `WallClock`: "Create a new Timeline Policy based on assigning temporal values to events based on the time
  in the system clock."
- `Sequence`: "Create a new Timeline Policy based on assigning temporal values to events based on a
  monotonically increasing counter."

## Parameters

- `timelinePolicy` (of F3, F4, `RegisterAtemporalInput`): "Describes how to simulate a progression of time
  with the data." Declared default `null` (A9). [XML:ToAtemporalStreamable; XML:ToAtemporalArrayStreamable;
  XML:RegisterAtemporalArrayInput; XML:RegisterAtemporalInput]
- `sampleSize`: "Describes how many events will be given the same sequence value before incrementing it."
  An `int`; no range is stated (A2). [XML:Sequence]
- `punctuationInterval`: "Describes how much time should progress before creating a punctuation event and
  flushing contents." A `TimeSpan`, declared `= default`. No admitted source says what value `default` is
  (A6), nor whether leaving it at `default` is an error (A6). [XML:WallClock]

## Conventions (decided by the owner)

Two, entered in `RULINGS.md` and stated here as rules (a third, RG16, was withdrawn on 2026-11-27; see
below). Convention RG12: under `WallClock` the array form F4
emits no timed punctuation; the only punctuations it emits are those its `onCompletedPolicy` gives at
completion, so none at all when that argument is omitted (`None`) (R6; A7). It is the convention that
decision 4 ("Yes, a Step 5c convention (Recommended)") asked for; no source states it, and a comparison
against it is a consistency check, not a check against a source. Convention RG15 follows. Binding
from elsewhere: `RULINGS.md` RG1,
RG2, RG5 and RG6, convention RG10 (`Ingress.md` A8: a segment's elements are taken in increasing index
order), convention RG13 (`FlushPolicy.md` A4), convention RG14 (`Ingress.md` A1: in F3 and F4 each supplied
payload becomes exactly one data event, a start edge `[t, ∞)`), and the owner's decisions of 2026-11-25
listed in `Ingress.md`.

- **Convention RG15. A `Sequence` counter starts at 0 and rises by 1 (A1).** Under `Sequence(n)` the first
  group of `n` payloads gets time 0, and each later group the previous group's time plus 1 (R3). Decided by
  the owner, 2026-11-26 (answer recorded 15:00), by his label: "Start at 0, step 1 (Recommended)". No source
  settles it: `XML:Sequence` speaks of "a monotonically increasing counter" and of "incrementing it", and
  gives neither the first value nor the size of an increment. What supports it (a ground for the choice, not
  a source for the rule): "incrementing it" suggests a step of 1. Set aside: A1's reading (b), a start at 1;
  reading (c), another start or another step. A comparison against this convention is a consistency check,
  not a check against a source. [`RULINGS.md` RG15]
- **Convention RG16: withdrawn (2026-11-27).** Nothing of it is in force; A6 is open, for `default` as for
  zero or below. [`RULINGS.md` RG16]

## Rules

- **R1.** A timeline policy gives each supplied payload one time: the "temporal component", the "temporal
  values to events". That time is the event's start time, and so its sync time. (the second sentence is
  inferred: the policy supplies the only time the payload has. It holds for an interval event or a start
  edge, whose sync time is its start time; the sync time of an end edge is its end time, and no source says
  that an atemporal payload gives one (model M6; `XML:StreamEvent`: "the start time for a start edge or
  interval and the end time for an end edge").) By convention RG14, which decides `Ingress.md` A1, a
  payload becomes exactly one event: a start edge with that start time `t` and the lifetime `[t, ∞)`. So
  the event has no end edge, and its sync time is its start time. The number and the lifetime are the
  convention's; no source states them (`Ingress.md` R5).
  [XML:TimelinePolicy; XML:Sequence; XML:WallClock; XML:StreamEvent; `RULINGS.md` RG14]
- **R2.** The times a policy assigns are non-decreasing in supply order. (inferred from "monotonically
  increasing", read as non-strict because `Sequence` gives several events "the same sequence value", and
  from the order every stream must have (model M6).) [XML:TimelinePolicy; XML:Sequence; INT p.2]
- **R3.** `Sequence(n)`, for `n` of 1 or more (otherwise A2): times come from a counter, and `n` is "how many
  events will be given the same sequence value before incrementing it". The source counts events. Each
  supplied payload becomes exactly one event (convention RG14, which decides `Ingress.md` A1), so the first
  `n` supplied payloads
  get one value of the counter, the next `n` the next value, and so on: two payloads whose positions in
  supply order, counted from 0, are `i` and `j` get the same time exactly when `i div n = j div n` (`div` is
  integer division). (That the groups are consecutive in supply order is inferred.) The count holds for F4
  as for F3, and runs on across segments: each value of the counter but the last goes to exactly `n` events
  whatever the sizes of the segments, and a segment boundary neither ends a group nor starts one. A segment
  that supplies nothing gives no event and is not counted. (inferred: the sentence names no form, no segment
  and no exception; F4 takes the same `timelinePolicy` parameter as F3; and no source gives a reason to
  increment before `n` events have had the value.) In F4 the positions of the formula are counted over all
  segments in supply order. The payloads of one segment are counted in increasing index order (convention
  RG10, which decides `Ingress.md` A8), so which payloads of F4 share a value is fixed. The counter starts
  at 0 and rises by 1 (convention RG15, which decides A1): the first group of `n` payloads gets time 0, and
  each later group the previous group's time plus 1. So the payload at position `i` gets the time
  `i div n`, in F3 and in F4. (The formula follows from the convention and the grouping above; no source
  gives the first value or the size of an increment.)
  [XML:Sequence; XML:ToAtemporalArrayStreamable; `RULINGS.md` RG10, RG14, RG15]
- **R4.** `Sequence(n)`: a payload of a later group has a strictly later time than one of an earlier group.
  (inferred from "a monotonically increasing counter" and "incrementing it".) [XML:Sequence]
- **R5.** `WallClock`: each payload's time is taken from "the time in the system clock". The times are
  therefore not a function of the supplied input, and the definition fixes none of them; only R2 holds. A
  comparison under `WallClock` can check the payloads and R2, not the times. (the last two sentences
  are inferred.) Each payload gives exactly one event, a start edge `[t, ∞)` at its time `t` (convention
  RG14, which decides `Ingress.md` A1), so the number of data events is the number of supplied payloads.
  Unit, clock and instant of reading: A4. [XML:WallClock; `RULINGS.md` RG14]
- **R6.** `WallClock(interval)`: once `interval` of time has progressed, the policy creates a punctuation
  and flushes: `interval` is "how much time should progress before creating a punctuation event and flushing
  contents". Where that condition has been met, the punctuation must be created, that is, put into the
  stream; where it has not, this policy creates none. The source states creation, not delivery. A created
  punctuation is delivered as any item held in a batch is. Completion under `Flush` or `EndOfStream`
  delivers it (inferred: "Flush partial output (in batches within the system)" and "flush all output" make
  no exception for a control item, and punctuations are "inlined into the databatch"). Completion under
  `None` does "not flush partial output", so a created punctuation still
  held at the halt is not delivered (`OnCompletedPolicy.md` R9, R10). The flush that this policy
  itself causes delivers it (convention RG13, which decides `FlushPolicy.md` A4). Which runs meet the condition is not a function of the
  supplied input (R5), and its trigger, the punctuation's timestamp and, where more than one `interval` has
  passed, the number of punctuations are A5. So an expectation derived
  from the input alone can require no such punctuation and cannot forbid any. (the last sentence is
  inferred from R5. It is a limit on what a scenario can know; it gives the policy no leave to omit a
  punctuation that is due.) An `interval` of `default`, zero or below: A6, open (whether the ingress throws,
  and which punctuations, if any, it creates). The array form F4 is outside this
  rule's requirement: by convention RG12 (which decides A7, reading (b)) it emits no timed punctuation under
  `WallClock`, and its only punctuations are those its `onCompletedPolicy` gives at completion.
  [XML:WallClock; XML:Flush; XML:EndOfStream; XML:None; INT p.5; `RULINGS.md` RG12, RG13]
- **R7.** A punctuation that a timeline policy creates is a punctuation: it is not a data event and is in no
  snapshot (`Ingress.md` R9). F3 and F4 are not partitioned, so no low watermark arises.
  [XML:ToAtemporalStreamable; XML:ToAtemporalArrayStreamable; model M16]
- **R8.** Completion is governed by `OnCompletedPolicy.md` whatever the timeline policy is. (inferred: no
  entry ties the two parameters together.) [XML:ToAtemporalStreamable; XML:ToAtemporalArrayStreamable]

## Event form

- The sources give an atemporal event a start time (R1) and nothing else. By convention RG14 it is a start
  edge, `[t, ∞)`, one for each payload (`Ingress.md` R5, A1).
- A punctuation created under R6 has a timestamp that no source gives (A5).

## Edge cases

- **Empty input.** No payload, so no time is assigned. Completion: `OnCompletedPolicy.md`.
- **One item.** It gets one time, and gives one start edge (convention RG14). Under `Sequence(n)`, for `n`
  of 1 or more, that time is the counter's first value, 0 (convention RG15; A1).
- **`Sequence(1)`.** Where R3 applies, every payload has its own group, so times strictly increase (R3, R4):
  the payload at position `i` gets the time `i` (convention RG15).
- **An empty segment** (F4). It supplies no payload (`Ingress.md` R3), so no event, and the count of R3
  passes over it. Under `WallClock` it causes no punctuation (convention RG12; A7).
- **A segment with offset and count** (F4). Only the delimited payloads get times, in increasing index order
  (`Ingress.md` R3; convention RG10).
- **Completion with no data.** As empty input.
- **An explicit low watermark at the first item.** Cannot arise: F3 and F4 take payloads only, and no
  control item can be supplied.

## Ambiguities

- **A1. `Sequence`: the first value and the step. Decided by RG15, reading (a).** Convention RG15: under
  `Sequence(n)` the first group of `n` payloads gets time 0, and each later group the previous group's time
  plus 1; readings (b) and (c) are set aside (R3). Not decided by it: a `sampleSize` of 0 or less (A2). The
  question as it stood: Readings: (a) the counter starts at 0 and rises by 1;
  (b) it starts at 1; (c) it starts elsewhere, or rises by another amount. "incrementing it" suggests a step
  of 1. No source gives the first value.
- **A2. `Sequence` with `sampleSize` of 0 or less.** Readings: an error; treated as 1; every payload at one
  time. No source.
- **A3. `Sequence` across segments (F4): no longer open; settled by R3. The number is kept.** The question
  was whether, in F4, a segment boundary starts a new group, or each segment gets one value. The one
  sentence on the matter is that `sampleSize` is "how many events will be given the same sequence value
  before incrementing it". It names no form, no segment and no exception, and F4 takes the same
  `timelinePolicy` parameter as F3 [XML:ToAtemporalArrayStreamable]. Under either of those two readings a
  value would go to fewer or more than `n` events whenever a segment's size is not a multiple of `n`. No
  source states either, and none gives a reason to increment at a segment boundary, so neither is a
  reading of the sources: R3 states the count across segments as a rule. No source was found that leaves
  the count open. No prose source mentions `Sequence` or the array form, and the one other entry with a
  like parameter, an `Add` overload that takes `eventsPerSample`, says only "Currently for internal use
  only - do not use directly." and describes no parameter [XML:Add]. What was open for F4 elsewhere is
  since decided by convention: how many events a payload gives (`Ingress.md` A1, by RG14: one), and the
  first value and the step (A1, by RG15: 0 and 1). The order within
  a segment (`Ingress.md` A8) is decided by convention RG10: increasing index.
- **A4. `WallClock`: unit, clock and instant.** Which unit one tick of assigned time is, whether the clock
  is UTC or local, and whether the clock is read per payload, per segment or per batch. No source.
- **A5. `WallClock(interval)` in F3: which punctuations.** Readings for the timestamp: the clock time at
  creation; that time rounded down to a multiple of `interval`; the time of the latest payload. Readings for
  the trigger: on the arrival of the first payload after `interval` has passed; by a timer, with no payload
  arriving. Readings for the number, where more than one `interval` has passed before the trigger, as in a
  lull with no payload: one punctuation for all of that time; one for each `interval` that has passed. The
  parameter's sentence speaks of "creating a punctuation event" and of no such case. No source.
  A consequence of `RULINGS.md` RG23 (derived, not ruled) bounds these readings together and selects none. The
  step: a punctuation that R6 creates is, where it is delivered, an item of the delivered stream (R7), and F3 is
  not partitioned. So by RG23 its timestamp is not below the sync time of any item, data event or punctuation,
  delivered before it, and no item delivered after it has a sync time below its timestamp; equal sync times are
  allowed. A choice of timestamp, trigger and number under which a punctuation would be delivered out of that
  order is excluded. The consequence selects no timestamp, no trigger and no number, and it does not say of any
  one reading that it is excluded.
  A5 gives no reading for the instant from which the first `interval` is measured; that is a separate open
  point, A12. (This sentence was written on 2026-12-05, after pin o; it has not been read by a checker; it is
  to land in the next pin once read.)
- **A6. An interval of `default`, zero or below. Open.** Readings: (a) no punctuation is created; (b) one
  is created at every advance of time; (c) an error. No source says what `default` is or what such a value
  means. All three readings remain, for `default` as for zero or below, in F3 and in F4. In F4 neither (a)
  nor (b) gives a timed punctuation (convention RG12), so there the readings differ only in whether the
  ingress throws. (Convention RG16, on this question for `default`, was withdrawn on 2026-11-27;
  `RULINGS.md` RG16.)
- **A7. Which punctuations does the array form (F4) emit under `WallClock`? Decided by RG12, reading (b).**
  Convention RG12: under `WallClock`, F4 emits no timed punctuation; the only punctuations it emits are
  those its `onCompletedPolicy` gives at completion, so none at all when that argument is omitted (`None`).
  Readings (a) and (c) are set aside. What completion gives is `OnCompletedPolicy.md`'s, its A8 included;
  the convention does not decide it. The question as it stood: Readings: (a) as F3, whenever
  `interval` has passed (the wording of `punctuationInterval` names no form); (b) none but completion's, so
  none at all when `onCompletedPolicy` is omitted (`None`); (c) one for each segment. F4 declares no flush or
  punctuation policy, and no source describes it. It was marked to be settled by an owner's convention
  (PROCESS Step 5c), and RG12 is that convention.
- **A8. Does `Sequence` create punctuations?** Readings: (a) none; (b) one each time the counter is
  incremented. `XML:Sequence` mentions none. No source.
- **A9. A `null` policy.** The declarations give `timelinePolicy = null`, so an omitted argument is `null`
  [XML:ToAtemporalStreamable; XML:ToAtemporalArrayStreamable; XML:RegisterAtemporalArrayInput]. Readings:
  (a) it means `WallClock()`; (b) it means some `Sequence`; (c) an error. No source says what `null` means.
- **A10. `WallClock(interval)` together with `periodicPunctuationPolicy` (F3).** Both can create
  punctuations. No source says how they combine. With the periodic policy omitted (`None`,
  `FlushPolicy.md` R6) only R6 is in play.
- **A11. A system clock that goes back.** R2 requires non-decreasing times. Readings: the earlier time is
  raised to the latest assigned; an error; the assignment waits until the clock has caught up with the
  latest time assigned. The sources restrict it to none of these, and the list is not exhaustive. No source.
- **A12. `WallClock(interval)` in F3: from when the first `interval` is measured. Open.** R6 says that the
  policy creates a punctuation "once `interval` of time has progressed", and its source says that the
  parameter is "how much time should progress before creating a punctuation event and flushing contents"
  [XML:WallClock]. Neither says from which instant that time is measured, and A5 gives readings for the
  timestamp, the trigger and the number, and none for this. The readings below are candidates and not a
  complete list. Each is stated in the owner's words (the owner, 2026-12-05, answer read at 13:06: "Readings to
  state: from the start of the run; from the previous punctuation, with the first measured from the start;
  on multiples of the interval on the clock."). "The start of the run" and "the start" are his words, and
  this entry quotes them as his wherever it uses them:
  (a) "from the start of the run". No source says. `XML:WallClock` names no instant from which the time
  progresses, and no instant that is "the start".
  (b) "from the previous punctuation, with the first measured from the start". No source says it of
  `WallClock`. QWG p.28 says of another policy, `PeriodicPunctuationPolicy.Time(10)`, that "punctuations are
  generated whenever a period of 10 or more ticks occur after the prior punctuation (or from the beginning
  of the stream)". That sentence has the shape of (b), but it is about "periods of time in the data",
  counted in ticks of sync time, and not about `WallClock` or the system clock; no source carries it over
  to `WallClock`. It is a like case, not a source for (b).
  (c) "on multiples of the interval on the clock": a punctuation is due each time the system clock passes a
  multiple of `interval`, so the first can be due less than `interval` after "the start". No source says.
  (A5's reading of the timestamp as the clock time "rounded down to a multiple of `interval`" is a reading
  for the timestamp, itself without a source; it is not a source for (c).)
  Readings (a) and (b) measure the first `interval` from the same instant, by (b)'s own words: "with the
  first measured from the start".
  No source decides between the three readings: the parameter's sentence is the only one on the matter, and
  it names no starting instant.
  What the point decides: whether a punctuation created before `interval` has passed since "the start of
  the run" is against R6 ("where it has not, this policy creates none") turns on it. Under (a) and under (b)
  the condition has not then been met; under (c) it has been met if the clock has passed a multiple of
  `interval` since "the start". The point is open, so such a punctuation cannot be counted as a difference
  from R6: an open point backs no DIFF.
  What it does not decide: the punctuation's timestamp, the trigger and the number (A5); an `interval` of
  `default`, zero or below (A6); and anything for F4, which emits no timed punctuation under `WallClock`
  (convention RG12). R6's text stands as it is: where the condition has been met the punctuation must be
  created, under whichever reading says when that is.
  (This entry was written on 2026-12-05, after pin o; it has not been read by a checker; it is to land in
  the next pin once read.)

## Sources consulted

- XML: `TimelinePolicy`, `Sequence`, `WallClock`, `ToAtemporalStreamable`, `ToAtemporalArrayStreamable`,
  `RegisterAtemporalInput`, `RegisterAtemporalArrayInput`, `Add` (the `StreamMessage` overloads that take a
  segment, one of them with `eventsPerSample`; each says only "Currently for internal use only - do not use
  directly."), `Time`, `None`, `StreamEvent`, `Flush`, `EndOfStream`.
- INT p.5, for R6.
- QWG p.28 (section 13.4), for A12: one sentence about `PeriodicPunctuationPolicy.Time`, quoted there as a
  like case and not as a source for `WallClock`. For A12, INT sections 2.2.2, 4.1 and 7.1 to 7.4 and QWG
  section 13.4 were read where they speak of punctuations; none names an instant from which `WallClock`'s
  `interval` is measured. (This entry was written on 2026-12-05, after pin o; it has not been read by a
  checker; it is to land in the next pin once read.)
- ING, INT, QWG, BP, HA, UDA, TRILL14 and CEDR07, whole files: searched for "atemporal", "TimelinePolicy",
  "Sequence(", "WallClock", "wall clock", "system clock", "sampleSize" and "punctuationInterval". Three
  places matched, none about this policy: INT p.3 (quoted above); QWG p.4, where edge events are "presented
  to the system at different wall clock times"; and CEDR07's pattern operator `SEQUENCE`, which is not this
  method.
- `DOTNET:ArraySegment`, through `Ingress.md` R3.
- `_temporal-model.md`, `RULINGS.md`, `Ingress.md`, `FlushPolicy.md`, `OnCompletedPolicy.md`.
  (`FlushPolicy.md` and `OnCompletedPolicy.md` added by the advisor's adjudication of 2026-12-20
  01:59 under the owner's word of 2026-12-18 18:38: this file cites them. The opening's "Builds on"
  list is left as it is.)
