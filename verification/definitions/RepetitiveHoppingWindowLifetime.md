# RepetitiveHoppingWindowLifetime

Builds on `_temporal-model.md` (`M7` and the like) and on `HoppingWindowLifetime.md` (cited as
`HWL` with a rule number). `(inferred from ...)` marks a rule that the cited text implies but
does not state. The only source for this operator is its XML summary, whose one example is a
point event with window 100, period 2 and offset 0. No other allowed source names it. The
summary states the number of the operator's output events only as "arbitrary" and gives its
example in aggregate outputs, so how many output events there are, how long they are and where
they lie is an ambiguity (A1), not a rule: R3, R4 and R5 were withdrawn into it at the fold.

## Signature

From `XML:RepetitiveHoppingWindowLifetime`, the one public overload:

```csharp
public static IStreamable<TKey, TPayload> RepetitiveHoppingWindowLifetime<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long windowSize,
    long period,
    long offset = 0)
```

"Adjusts the lifetime of incoming events to implement, when used in combination with aggregates,
repetitive hopping windows. In this implementation each incoming event results in an arbitrary
number of outgoing events. For instance, if a single point event is received and the windowSize,
period, and offset are 100, 2, and 0 respectively, 50 identical aggregate outputs are produced,
each with a lifetime of 2 ticks."

## Parameters

- `source`: "Input stream".
- `windowSize`, `w` below: "Window size".
- `period`, `p` below: "Period (or hop size)".
- `offset`, `o` below: "Offset from the start of time"; default 0.

The parameters and their descriptions are those of `HoppingWindowLifetime`, word for word. No
source restricts any value (A5). Reporting times, `s` and `s'` are as in `HWL`.

## Rules

- **R1.** Each input event results in a number of output events that is not fixed at one: "an
  arbitrary number of outgoing events". [XML:RepetitiveHoppingWindowLifetime]
- **R2.** Each output event has the payload and the grouping key of its input event. (inferred
  from "Adjusts the lifetime", which names nothing else as changed.)
  [XML:RepetitiveHoppingWindowLifetime]
- **R3.** (withdrawn at the fold: it said that an input point event gives `w / p` output
  events, each `p` ticks long. It is now part of reading (a) of A1.)
- **R4.** (withdrawn at the fold: it said that the output events of one input event are
  consecutive and together are the lifetime `HoppingWindowLifetime` gives that event. It is
  now part of reading (a) of A1.)
- **R5.** (withdrawn at the fold: it gave the output lifetimes as `[s' + i*p, s' + (i + 1)*p)`.
  It rested on R3 and R4. It is now the formula of reading (a) of A1.)
- **R6.** (How it differs from `HoppingWindowLifetime`.) The stated difference is the number of
  output events for each input event, here "an arbitrary number of outgoing events" and there
  "a single outgoing event", and with it what an aggregate then produces (R7). The signature
  and the parameter descriptions do not differ. No source says that the two outputs are
  snapshot-equivalent: they are under reading (a) of A1, for point events and `w` a positive
  multiple of `p`, and differ then only in event form, as in model M24(b). (Folded: the draft
  stated the equivalence as inferred from R4 and R5.)
  [XML:RepetitiveHoppingWindowLifetime; XML:HoppingWindowLifetime; model M24]
- **R7.** (Aggregates; the stated example.) When a single point event is the only input and
  `w`, `p` and `o` are 100, 2 and 0, an aggregate applied to the output produces 50 outputs
  with identical values, each 2 ticks long: "50 identical aggregate outputs are produced, each
  with a lifetime of 2 ticks". After `HoppingWindowLifetime` with the same arguments it
  produces one: "a single aggregate output is produced with a lifetime of 100 ticks". For other
  inputs and other values no source states the aggregate's outputs. Under two assumptions
  together, an aggregate produces a separate output `[r, r + p)` for each reporting time `r` at
  which its key's snapshot is not empty, even when the value does not change. The first is
  reading (a) of A1, which puts a boundary between output events at every reporting time. The
  second is reading (a) of A6, the aggregate-emission assumption: that the aggregate begins a
  new output event at every such boundary though its value is unchanged. Reading (a) of A1
  alone fixes where this operator's events begin and end, not how an aggregate divides its
  output. (Folded: the draft stated the general sentence as the rule.)
  [XML:RepetitiveHoppingWindowLifetime; XML:HoppingWindowLifetime; `Count.md` A1]
- **R8.** Whether snapshot-equivalent inputs can give outputs that are not snapshot-equivalent
  is open: A7. They can under reading (a) of A7, which takes reading (a) of A1 together with
  reading (a) of `HWL` A4 (through A2): one event `[a, c)` then gets output lifetimes of total
  length `w`, and the same lifetime given as two events `[a, b)` and `[b, c)` gets a total of
  `2w`, so the two outputs differ at some time. (The draft stated this without the condition,
  as inferred like `HWL` R9. The question arises only for an input that has an event that is
  not a point event, since a point event cannot be divided, and for such an input no source
  states this operator's output: A2. CEDR07 says of a class, "windows, and the separation of
  inserts and deletes, are not view update compliant"; it does not name this operator.)
  [CEDR07 p.10; model M24, M26]
- **R9.** The output is in non-decreasing sync time order. The output events of one input event
  have increasing sync times, so they interleave with those of later input events. (the second
  sentence holds under reading (a) of A1; R5, from which the draft inferred it, is withdrawn.)
  [QWG p.23; model M6]

## Event form

- The several output events of one input event are the operator's purpose (R1). How they are
  divided, and whether any are coalesced or merged with the output events of another input
  event, is A1: the summary says only "an arbitrary number of outgoing events" and gives no
  way of dividing them. Under reading (a) of A1 they are `w / p` separate events, none
  coalesced and none merged.
- Under reading (a) of A1 every output end is known at its start, so each can be given as an
  interval. No source says that it is (A4).
- The summary's "50 identical aggregate outputs" is a source statement that an aggregate begins
  a new output event when its input events change though its value does not. It bears on
  `Count.md` A1 and `Sum.md` A1 for this input; it does not change those files.
- No source says which stream properties the output carries.

## Edge cases

- **Empty input; punctuation only.** No output data events (R1, R2). Punctuations: `HWL` A6.
- **Simultaneous timestamps.** Each output event has the payload and key of its own input
  event (R2). Under reading (a) of A1, point events with the same start get the same output
  lifetimes and their output events stay separate. Under the other readings of A1, whether the
  output events of different input events stay separate or are merged is open (Event form).
- **An event starting on a reporting time, or between two.** Under reading (a) of A1, as
  `HWL` R5. Otherwise A1.
- **Intervals touching at a boundary.** A2.
- **A single event.** A point event with the summary's values: R7 for the aggregate after it;
  its own output events are A1. Any other event: A1 and A2.
- **An event that never ends.** A2.
- **Empty windows.** Under reading (a) of A1, no output event lies in a period for which no
  input event is in the window.
- **Extreme values.** `w = p`: under reading (a) of A1, one output event for each point event,
  so the output is that of `HoppingWindowLifetime` in event form too. Others: A3, A5.

## Ambiguities

- **A1. The output events of one input event: how many, how long, and where.** The summary
  says of the operator's own events only "an arbitrary number of outgoing events". Its example
  counts aggregate outputs, "50 identical aggregate outputs are produced, each with a lifetime
  of 2 ticks", not this operator's events. For an input point event and `w` a positive
  multiple of `p`:
  - (a) `w / p` output events, each `p` ticks long and consecutive:
    `[s' + i*p, s' + (i + 1)*p)` for `i = 0, ..., w / p - 1`, where `[s', s' + w)` is the
    lifetime `HoppingWindowLifetime` gives the event with the same arguments (`HWL` R3 to R5).
    Support for the number and length: an aggregate over one input event's output events can
    begin a new output only where those events change (`XML:HoppingWindowLifetime`: a single
    outgoing event "means that subsequent aggregates only produce output when the input
    changes"), so 50 aggregate outputs of 2 ticks need output events that change every 2 ticks,
    50 times. Support for the place: the two summaries give the same example and differ in the
    result, there "a single aggregate output is produced with a lifetime of 100 ticks", here 50
    of 2 ticks, and 50 × 2 = 100. Under (a) the output is snapshot-equivalent to that of
    `HoppingWindowLifetime` (R6), and equals `HoppingWindowLifetime(w, p, o)` followed by
    `Chop(o, p)` (`Chop.md` R4) if Chop's locations are the reporting times; no source relates
    the two operators.
  - (b) The same number and length, consecutive from another reporting time, such as the
    greatest one `<= s`.
  - (c) The same number and length, not consecutive.
  - (d) Another number or length of output events that still makes an aggregate produce the
    outputs of the example: the number of aggregate outputs does not fix the number of this
    operator's events.
  - (e) The same number and length, consecutive, beginning at a time that is not a reporting
    time, such as the input's own start: `[s + i*p, s + (i + 1)*p)`. Reading (b) needs a
    reporting time, (c) needs a gap and (d) changes the number or length, so (e) is none of
    them.
  - (f) Any other number, length or placement of output events that the sources do not
    exclude. What they fix is only R1, R2 and the aggregate outputs of the one example (R7).

  With (f) the list is complete. The summary fixes no placement: it gives "50 identical
  aggregate outputs", "each with a lifetime of 2 ticks", and no time at which any begins. An
  input that is not a point event: A2. Other values of `w`: A3.
- **A2. Everything `HoppingWindowLifetime` leaves open.** Its A1 (offset), A2 (which reporting
  time) and A4 (an input that is not a point event) apply here through reading (a) of A1.
  Reading (a) of `HWL` A4 rests on QWG p.17, which is about `HoppingWindowLifetime`; no source
  says that this operator ignores the input's end. For an event given as edges the logical
  output is that for the same event given as an interval (model M27); what is emitted, and
  when, is A4.
- **A3. `w` not a multiple of `p`, or less than `p`.** The number of output events and the
  length of the last are not stated: "an arbitrary number" speaks of the operator's events
  without a formula, and the example's 50 counts aggregate outputs for one divisible case.
  Readings: `w / p` rounded down; rounded up; a shorter last event; not permitted; or any
  other behaviour that the sources do not exclude, as in reading (f) of A1. These are
  candidates; with the last the list is complete.
- **A4. Physical form and timing.** Under reading (a) of A1, one input event's later output
  events have later sync times. Whether output events are intervals or edge pairs, and when
  each is emitted, is not stated. The readings are snapshot-equivalent.
- **A5. Permitted values.** No source covers `w` or `p` zero or negative, or times beyond
  `MaxSyncTime` (model M29), or says whether any is an error.
- **A6. Does an aggregate begin a new output event at a boundary between this operator's
  output events when its value does not change?** (Added in round 2; R7's general sentence
  depends on it.)
  - (a) Yes, for every aggregate and every input.
  - (b) No: a new output event begins only when the value changes.
  - (c) It depends on the aggregate, or on the form of the aggregate operator that the input
    stream selects.
  - (d) Any other division of the aggregate's output that the sources do not exclude.

  The summary settles one case only: for a single point event with `w`, `p` and `o` of 100, 2
  and 0, "50 identical aggregate outputs are produced, each with a lifetime of 2 ticks", which
  is (a) for that input. For the rest this is the question `Count.md` A1 leaves open, whose
  readings are that a new output event begins "whenever the key's set of live events changes"
  or "only when the count's value changes". INT p.13 describes the general algorithm and says
  of the forms used for other kinds of stream only: "The first two cases simplify/elide certain
  parts of the code for efficiency." No source says which form an aggregate takes after this
  operator. [XML:RepetitiveHoppingWindowLifetime; INT p.13; `Count.md` A1]
- **A7. Do snapshot-equivalent inputs give snapshot-equivalent outputs?** (R8 depends on it.)
  The inputs in question are those of model M24(b): one event, and the same lifetime given as
  several events that meet. At least one of them has an event that is not a point event.
  - (a) Not always: the operator places each input event by its start, as under reading (a) of
    A1 with reading (a) of `HWL` A4, so one long event and the same lifetime in pieces give
    different outputs (R8).
  - (b) Always: the operator treats each tick of an input event's lifetime as a point event's
    contribution, so the output snapshots depend only on the input snapshots. This fits the
    summary's example, which has a single point event, and "an arbitrary number of outgoing
    events".
  - (c) Any other treatment of an event that is not a point event that the sources do not
    exclude.

  With (c) the list is complete. The summary speaks only of the case "if a single point event
  is received". CEDR07 p.10 says "windows, and the separation of inserts and deletes, are not
  view update compliant", of windows as a class; model M26 puts `AlterLifetime` and "the
  windows built from it" in that class. No source says how this operator is built, or names
  it. [XML:RepetitiveHoppingWindowLifetime; CEDR07 p.10; model M24, M26]

## Sources consulted

- `XML:RepetitiveHoppingWindowLifetime`, `XML:HoppingWindowLifetime`,
  `XML:TumblingWindowLifetime`, `XML:QuantizeLifetime`, `XML:Chop` (the `upstream-b3d6b9b-v3`
  extract at the fold).
- QWG p.16-23 (it does not name this operator). CEDR07 p.10-11. TRILL14 p.6-7. No source text
  contains "repetitive".
- `_temporal-model.md`, `Count.md`, `Sum.md`, and the drafts `HoppingWindowLifetime.md` and
  `Chop.md` written with this file.
