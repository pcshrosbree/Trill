# RepetitiveHoppingWindowLifetime

Builds on `_temporal-model.md` (`M7` and the like) and on `HoppingWindowLifetime.md` (cited as
`HWL` with a rule number). `(inferred from ...)` marks a rule that the cited text implies but
does not state. The only source for this operator is its XML entry: the declaration, the
parameter lines, and the summary, whose one example is a
point event with window 100, period 2 and offset 0. No other allowed source names it. The
summary states the number of the operator's output events only as "arbitrary" and gives its
example in aggregate outputs, so how many output events there are, how long they are and where
they lie is an ambiguity (A1), not a rule: R3, R4 and R5 were withdrawn into it at the fold.
(The words "XML entry: the declaration, the parameter lines, and the summary," in place of "XML
summary,", at the pin after pin av by the advisor's adjudication of 2026-12-21 03:51 under the
owner's word of 2026-12-18 18:38: the file draws on the entry's declaration (Signature: "From
`XML:RepetitiveHoppingWindowLifetime`, the one public overload") and on its parameter lines,
each quoted under Parameters, as well as on its summary.)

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
  multiple of `p`, and differ then only in event form, as in model M24(b), where `w` is greater
  than `p`; at `w = p` each gives one output event for each point event, with the same key,
  payload and lifetime, and no source says that the two have the same physical form (A4; Edge
  cases, "Extreme values"). (Folded: the draft stated the equivalence as inferred from R4 and
  R5.) (The words from ", where `w` is greater than `p`;" to the pointer to the Edge cases added
  at the pin after pin at by the advisor's adjudication of 2026-12-20 21:12 under the owner's
  word of 2026-12-18 18:38: at `w = p` reading (a) of A1 gives one output event for each point
  event, so the two outputs are the same in event form too.) (The words from "each gives one
  output event" to "physical form (A4;" in place of "they do not differ (", at the pin after pin
  at by the advisor's adjudication of 2026-12-20 22:20 under the owner's word of 2026-12-18
  18:38: event form includes the physical form (model M23), and A4 leaves it open, so the reason
  of the note above, that the two outputs are the same in event form too, does not hold.)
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
  have increasing sync times, so an output event of another input event whose sync time lies
  strictly between those of two of them comes between them in the output (model M6); where sync
  times are equal, no source fixes the order (model MA5). (the second sentence holds under
  reading (a) of A1; R5, from which the draft inferred it, is withdrawn.) (The words "the output
  events of a later input event that begin before the last of them" in place of "those of later
  input events", at the pin after pin at by the advisor's adjudication of 2026-12-20 21:12 under
  the owner's word of 2026-12-18 18:38: a later input event's output events that begin after the
  last of them do not interleave with them.) (The words from "an output event of another input
  event" to "(model MA5)" in place of "they interleave with the output events of a later input
  event that begin before the last of them", and "MA5" added in the bracket, at the pin after
  pin at by the advisor's adjudication of 2026-12-20 22:20 under the owner's word of 2026-12-18
  18:38: model M6 fixes only non-decreasing sync time, and MA5 leaves events of equal sync time
  unordered, so "begin before the last of them" was neither enough (a tie at the first) nor all
  (a tie at the last).)
  [QWG p.23; model M6, MA5]

## Event form

- That one input event can give several output events is the operator's purpose (R1). How they
  are divided, and whether any are coalesced or merged with the output events of another input
  event, is A1: the summary says only "an arbitrary number of outgoing events" and gives no
  way of dividing them. Under reading (a) of A1 they are `w / p` separate events, none
  coalesced and none merged. (The words "That one input event can give several output events is"
  in place of "The several output events of one input event are", at the pin after pin au by the
  advisor's adjudication of 2026-12-21 00:31 under the owner's word of 2026-12-18 18:38: at
  `w = p` reading (a) of A1 gives one output event for each point event (Edge cases, "Extreme
  values"), and R1 says only that the number is "not fixed at one".)
- Under reading (a) of A1 every output end is known at its start, so each can be given as an
  interval. No source says that it is (A4).
- The summary's "50 identical aggregate outputs" is a source statement that an aggregate begins
  a new output event though its value does not change. That it does so where its input events
  change is not stated; it is so under reading (a) of A1, which A1 keeps open. It bears on
  `Count.md` A1 and `Sum.md` A1 for this input; it does not change those files. (The words from
  "though its value does not change." to "which A1 keeps open." in place of "when its input
  events change though its value does not.", at the pin after pin at by the advisor's
  adjudication of 2026-12-20 21:12 under the owner's word of 2026-12-18 18:38: the example shows
  new aggregate outputs with an unchanged value; that they fall where this operator's own events
  change is reading (a) of A1.)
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
  with the lifetime `HoppingWindowLifetime` gives it; its physical form is A4. Others: A3, A5.
  (The words "with the lifetime `HoppingWindowLifetime` gives it; its physical form is A4." in
  place of "so the output is that of `HoppingWindowLifetime` in event form too.", at the pin
  after pin at by the advisor's adjudication of 2026-12-20 22:20 under the owner's word of
  2026-12-18 18:38: event form includes the physical form (model M23), and A4 leaves it open.)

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
    `HoppingWindowLifetime` (R6), and gives the same logical events (model M2) as
    `HoppingWindowLifetime(w, p, o)` followed by `Chop(o, p)` (`Chop.md` R4) if Chop's locations
    are the reporting times and Chop cuts at every one that an event crosses (reading (a) of
    `Chop.md` A5); no source relates the two operators; the physical form is A4 here and
    `Chop.md` A4. (The words "and Chop cuts at every one that an event crosses (reading (a) of
    `Chop.md` A5)" added at the pin after pin at by the advisor's adjudication of 2026-12-20
    21:12 under the owner's word of 2026-12-18 18:38: under reading (b) of `Chop.md` A5 an event
    that is not "long-lasting" is not cut.) (The words "gives the same logical events (model M2)
    as" in place of "equals", and "; the physical form is A4 here and `Chop.md` A4" added at the
    end of the sentence, at the pin after pin au by the advisor's adjudication of 2026-12-21
    00:31 under the owner's word of 2026-12-18 18:38: event form includes the physical form
    (model M23), which A4 here and `Chop.md` A4 leave open, so "equals" claimed more than
    reading (a) gives.)
  - (b) The same number and length, consecutive from another reporting time, such as, where `s`
    is not a reporting time and a reporting time `<= s` exists, the greatest one `<= s`. (The
    words "where `s` is not a reporting
    time," added before "the greatest one `<= s`", at the pin after pin av by the advisor's
    adjudication of 2026-12-21 03:51 under the owner's word of 2026-12-18 18:38: where `s` is a
    reporting time, the greatest reporting time `<= s` is `s` itself, which is also the least
    reporting time `>= s`, `s'` ("Reporting times, `s` and `s'` are as in `HWL`"), where reading
    (a) begins, so the example would not be "another reporting time".) (The words "and a
    reporting time `<= s` exists" added after "where `s` is not a reporting time", at the pin
    after pin av, round 2, by the advisor's adjudication of 2026-12-21 05:23 under the owner's
    word of 2026-12-18 18:38: `HWL` defines a reporting time as "a time in a set `R` of times
    `p` apart", and its A1 (c) keeps open "any other set of reporting times `p` apart that the
    sources do not exclude"; no sentence of `HWL` says that such a set has no least member, and
    for an `s` below its least member no reporting time is `<= s`, so the example would name
    none. The fold after pin av also added the comma after "such as", which the note before this
    one does not name.)
  - (c) The same number and length, not consecutive.
  - (d) Another number or length of output events that still makes an aggregate produce the
    outputs of the example: the number of aggregate outputs does not fix the number of this
    operator's events.
  - (e) The same number and length, consecutive, beginning at a time that is not a reporting
    time, such as the input's own start where `s` is not a reporting time:
    `[s + i*p, s + (i + 1)*p)`. Reading (b) needs a
    reporting time, (c) is not consecutive and (d) changes the number or length, so (e) is none
    of them. (The words "(c) is not consecutive" in place of "(c) needs a gap", at the pin after
    pin au by the advisor's adjudication of 2026-12-21 00:31 under the owner's word of
    2026-12-18 18:38: events that are not consecutive may overlap, with no gap between them, and
    (c) says only "not consecutive".) (The words "where `s` is not a reporting time" added after
    "such as the input's own start", at the pin after pin av by the advisor's adjudication of
    2026-12-21 03:51 under the owner's word of 2026-12-18 18:38: (e) begins "at a time that is
    not a reporting time", and the input's own start `s` is such a time only where it is not a
    reporting time.)
  - (f) Any other number, length or placement of output events that the sources do not
    exclude. What they fix is only R1, R2 and the aggregate outputs of the one example (R7).

  With (f) the list is complete. The summary fixes no placement: it gives "50 identical
  aggregate outputs", "each with a lifetime of 2 ticks", and no time at which any begins. An
  input that is not a point event: A2. Other values of `w`: A3.
- **A2. The questions of `HoppingWindowLifetime`.** Its A1 (offset) and A2 (which reporting
  time) apply here through reading (a) of A1, and its A4 (an input that is not a point event)
  through reading (a) of A7, which takes reading (a) of A1 with reading (a) of `HWL` A4. In
  `HWL`, A1
  is open; A2 is decided by convention C2; A4 is decided in part, by C2 for the output start and
  by `RULINGS.md` RG63 for the end where `w = p`, and is open otherwise. Neither
  HoppingWindowLifetime's C2 nor RG63 is a convention or a ruling for this operator. A reading
  here that names the lifetime HoppingWindowLifetime gives (reading (a) of A1; reading (a) of
  A7) takes it as HoppingWindowLifetime.md stands, C2 and RG63 included, and stays open. Reading
  (a) of `HWL` A4 rests on QWG p.17, which is about `HoppingWindowLifetime`; no source says that
  this operator ignores the input's end. For an event given as edges the logical output is that
  for the same event given as an interval (model M27), subject to RG5's permitted refusal: the
  operator may instead refuse edge input with an error that names the cause (`RULINGS.md` RG5,
  Qualifies); what is emitted, and when, is A4. (The
  heading "The questions of `HoppingWindowLifetime`." in place of "Everything
  `HoppingWindowLifetime` leaves open.", and the words from "In `HWL`, A1 is open;" to "reaches
  this operator." added, at the pin after pin at by the advisor's adjudication of 2026-12-20
  22:20 under the owner's word of 2026-12-18 18:38: `HWL` A2 is decided by convention C2, and
  `HWL` A4 is answered by `RULINGS.md` RG63 where `w = p` and narrowed by C2.) (The words from
  "Neither HoppingWindowLifetime's C2" to "and stays open." in place of "No sentence says
  whether C2 or RG63 reaches this operator.", at the pin after pin au: the wording is the
  owner's, given for this file on 2026-12-21 01:04, for his item 2 of 2026-12-21 00:05. His
  words adopt no new behaviour; they say how far `HWL`'s C2 and RG63 reach. Recorded:
  `RULINGS.md` RG87, and the owner's words files of 2026-12-21 00:05 and 01:04.) (The words from
  "Its A1 (offset) and A2" to "reading (a) of `HWL` A4." in place of "Its A1 (offset), A2 (which
  reporting time) and A4 (an input that is not a point event) apply here through reading (a) of
  A1.", at the pin after pin au by the advisor's adjudication of 2026-12-21 02:12 under the
  owner's word of 2026-12-18 18:38: reading (a) of A1 is stated "For an input point event", and
  it is reading (a) of A7 that places an input that is not a point event "as under reading (a)
  of A1 with reading (a) of `HWL` A4".) (The words ", subject to RG5's permitted refusal: the
  operator may instead refuse edge input with an error that names the cause (`RULINGS.md` RG5,
  Qualifies)" added after "the same event given as an interval (model M27)", at the pin after
  pin av by the advisor's adjudication of 2026-12-21 03:51 under the owner's word of 2026-12-18
  18:38: the sentence states M27's guarantee for this operator without the exception, and by
  `RULINGS.md` RG5, Qualifies, a passage that states M27's guarantee for an operator without the
  exception holds subject to the permitted refusal, and "each passage is reworded when its
  definition is next reopened".)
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
  is (a) for that input if this operator's output events change at those times and at no other
  (A1). For the rest this is the question `Count.md` A1 leaves open, whose readings are that a
  new output event begins "whenever the key's set of live events changes" or "only when the
  count's value changes". INT p.13 describes the general algorithm and says of the forms used
  for other kinds of stream: "The first two cases simplify/elide certain parts of the code for
  efficiency." No source says which form an aggregate takes after this operator. (The words "if
  this operator's output events change at those times (A1)" added at the pin after pin at by the
  advisor's adjudication of 2026-12-20 21:12 under the owner's word of 2026-12-18 18:38: the
  example shows new aggregate outputs with an unchanged value; that they fall where this
  operator's own events change is reading (a) of A1, which is open.) (The words "and at no
  other" added, and the word "only" taken out after "other kinds of stream", at the pin after
  pin at by the advisor's adjudication of 2026-12-20 22:20 under the owner's word of 2026-12-18
  18:38: A6 (a) has a new aggregate output at every boundary, so if this operator's events also
  changed between those times the example would not be (a); and INT p.12-13 says more of those
  two cases than the sentence quoted.)
  [XML:RepetitiveHoppingWindowLifetime; INT p.13; `Count.md` A1]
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

  With (c) the list is complete. The summary's only example is of the case "if a single point
  event is received". CEDR07 p.10 says "windows, and the separation of inserts and deletes, are
  not
  view update compliant", of windows as a class; model M26 puts `AlterLifetime` and "the
  windows built from it" in that class. No source says how this operator is built, and none but
  its own XML entry names it. (The words "and none but its own XML entry names it" in place of
  "or names it", at the pin after pin au by the advisor's adjudication of 2026-12-21 00:31 under
  the owner's word of 2026-12-18 18:38: `XML:RepetitiveHoppingWindowLifetime`, this file's own
  source, names it.) (The words "The summary's only example is of the case" in place of "The
  summary speaks only of the case", at the pin after pin au by the advisor's adjudication of
  2026-12-21 02:12 under the owner's word of 2026-12-18 18:38: the summary also speaks of every
  input, in the words reading (b) of this same ambiguity quotes, "an arbitrary number of
  outgoing events".) [XML:RepetitiveHoppingWindowLifetime; CEDR07 p.10; model M24, M26]

## Sources consulted

- `XML:RepetitiveHoppingWindowLifetime`, `XML:HoppingWindowLifetime`,
  `XML:TumblingWindowLifetime`, `XML:QuantizeLifetime`, `XML:Chop` (the `upstream-b3d6b9b-v3`
  extract at the fold).
- QWG p.16-23 (it does not name this operator). CEDR07 p.10-11. TRILL14 p.6-7. No source text
  contains "repetitive".
- `_temporal-model.md`, `Count.md`, `Sum.md`, and the drafts `HoppingWindowLifetime.md` and
  `Chop.md` written with this file.
