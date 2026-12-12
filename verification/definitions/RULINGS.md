# Rulings made after a definition was pinned

A register of the owner's rulings that bear on a definition whose text is pinned (agreed by two families), kept here
instead of reopening that definition (the owner, 2026-11-23 14:16, item 9: "Create definitions/RULINGS.md, a register of
rulings made after a definition was pinned, each entry naming the definition, the rule or ambiguity it overrides, and
the ruling."). **Where an entry and a definition's text differ, the entry governs.** An entry is folded into the
definition's text the next time that definition is reopened for any other reason, and is then marked folded here.

This file is given to every reviewer, panellist and model writer alongside the definitions. Each new entry is
confirmed by two reviewing models, each reading it independently, before anything rests on it; the two are of one
family, which is not the author's. Its status says whether it has been.

Each entry: the definition, what it overrides (a rule, an ambiguity, or a sentence that calls something open), the
ruling in the owner's words, and where the decision itself is recorded.

## RG1. Duplicate events are kept (MA1)

- **Definitions:** `TumblingWindowLifetime.md` R8 ("depends on A2 and on model MA1"), and any other definition that
  still presents `_temporal-model.md` MA1 as open. (`Where.md` R6, "duplicates that pass stay duplicates", already
  takes the multiset reading and does not call MA1 open; it agrees with this entry.)
- **Overrides:** the open status of MA1 wherever a definition relies on it. Reading (a) of MA1 holds: streams are
  multisets. A definition's dependence on MA1 is a dependence on that reading; nothing else in it changes. In
  `TumblingWindowLifetime.md` R8, whether two inputs give different output snapshots still depends on A2.
- **Ruling** (the owner, 2026-11-23 12:31, item 6): "MA1: confirmed. Duplicate events are kept; two events with equal
  payloads are two elements of the snapshot."
- **Recorded:** `_temporal-model.md` convention C2.
- **Status:** confirmed by two reviewing models of one family, not the author's
  (`[withheld: reviews/conventions/CONFIRM-1302.md]`).

## RG2. An end edge ends exactly one event (MA2)

- **Definitions:** `Unpivot.md` A5 ("how an end edge's triples are matched to their start edges (model C1, MA2), is
  not stated"), and any other definition that still presents `_temporal-model.md` MA2 as open.
- **Overrides:** the open status of MA2. Where several identical start edges are open, one end edge ends one of them,
  and it does not matter which; ending `n` identical events takes `n` end edges. `Unpivot.md` A5's other questions
  (whether an edge event's triples are edge events) stay open.
- **Ruling** (the owner, 2026-11-23 12:31, item 5): "MA2: an end edge ends exactly one event. A start edge and its end
  edge are one event (M5) and a snapshot is a multiset, so where several identical start edges are open, one end edge
  ends one of them and it does not matter which. Ending n identical events takes n end edges. Record it as derived
  from M5 and the multiset rule".
- **Recorded:** `_temporal-model.md` convention C3.
- **Status:** confirmed by two reviewing models of one family, not the author's
  (`[withheld: reviews/conventions/CONFIRM-1302.md]`).

## RG3. Where the tumbling windows lie (TumblingWindowLifetime A3): reading (a), a CONVENTION

- **Definition:** `TumblingWindowLifetime.md`: its header ("No rule here fixes an output lifetime until A3 is ruled
  on as well"), R4 ("What the set of boundaries is rests on A3"), the Parameters line on `offset`, and A3.
- **Overrides:** A3 is decided: the set of boundaries is `B = { o + k*d : k an integer }`, counted from time 0, with
  `o` the `offset` and `d` the `tumbleDuration`. With convention C1 (the least boundary `>= s`), R3, R4 and R7 now fix
  the output lifetime of an input point event: `[s', s' + d)` with `s'` the least `o + k*d >= s`. (This lifetime is
  derived, not ruled; marked on the ruling of 2026-12-02. The step: R3 gives a point event the lifetime
  `[s', s' + d)`; R4 makes `s'` a window boundary; C1 makes it the least boundary `>= s`; the ruling gives the
  boundaries as `o + k*d`.) A3's reading (b) (counted from `MinSyncTime`) is set aside. A3's last sentence (no
  source says whether a negative offset, or one of `d` or more, is allowed) is not decided by this ruling.
- **Ruling** (the owner, 2026-11-23 14:16, item 11): "TumblingWindowLifetime A3. ... Ruling, a CONVENTION: reading (a),
  boundaries at offset + k * tumbleDuration for integer k, counted from time 0."
- **Note, as the owner asked ("Check whether the XML extract gives MinSyncTime's value; if it is 0, record that readings
  (a) and (b) coincide"); its ground is by ruling of 2026-12-02.** It has two parts, kept apart.
  1. The XML extract gives `MinSyncTime` only as an expression: `public static readonly long MinSyncTime =
     DateTimeOffset.MinValue.UtcTicks` (`XML:UtcTicks`, `StreamEventStatic.cs:25`; `XML:MinSyncTime`: "The minimum
     possible time value processed by the system."). It gives no number.
  2. By the admitted page `DOTNET:DateTimeOffset.UtcTicks`, Remarks (quote VERIFIED): "The value of the UtcTicks
     property represents the number of 100-nanosecond intervals that have elapsed since 12:00:00 midnight on
     January 1, 0001 (the value of MinValue)." So that expression is 0. (The 0 is DERIVED in one step from the
     quote, not quoted: `UtcTicks` counts from `MinValue`, so at `MinValue` the count is 0.) The page is admitted
     for this one fact; the value comes from the .NET platform, not from a Trill source.

  So readings (a) and (b) coincide: both count the boundaries from 0. RG3's rule is unchanged and does not depend
  on this note.
- **Recorded:** here (the definition is not reopened, on the owner's word). For the note's ground and the mark on the
  point-event lifetime, the owner's records are
  `[withheld: record/RULING-20261202-1035-pin-e-rg11-rg18-rg3.md]` (Q3) and
  `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]`.
- **Status:** confirmed by two reviewing models of one family, not the author's
  (`[withheld: reviews/conventions/CONFIRM-1302.md]`). The 2026-12-02 marks:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`).

## RG4. An output's lifetime does not depend on the input's end (TumblingWindowLifetime A2): reading (a), a CONVENTION

- **Definition:** `TumblingWindowLifetime.md`: A2 ("Does the input's end time matter?"), the withdrawn R5, and the
  passages that leave events other than point events to A2: R3 and R7 (stated for point events), the "A single
  event" and "Intervals touching at a boundary" cases.
- **Overrides:** A2 is decided: reading (a). Every output event is `tumbleDuration` (`d`) ticks long, and its start
  `s'` depends only on the input's start, for every input event, not only point events. With C1 and RG3, an input
  event starting at `s` has the output lifetime `[s', s' + d)`, with `s'` the least `o + k*d >= s`, whatever its end.
  Readings (b) and (c) of A2 are set aside.
- **Ruling** (the owner, 2026-11-23 16:42, item 10): "TumblingWindowLifetime A2: reading (a), a CONVENTION: every output
  event is tumbleDuration long, and its start depends only on the input's start. Enter it in RULINGS.md."
- **Recorded:** here (the definition is not reopened).
- **Status:** confirmed by two reviewing models of one family, not the author's
  (`[withheld: reviews/conventions/CONFIRM-1642.md]`).

## RG5. M27 restated, with a permitted refusal and the ENCODING-PARITY class

- **Definitions:** `_temporal-model.md` M27, and through it every operator definition.
- **Restates:** M27, unchanged: "No operator's logical result depends on difference M24(a)" (M24(a): one event set
  gives an event as an interval, the other as a start edge and an end edge). That is: for every operator, the same
  logical events given as intervals and as start and end edges give snapshot-equal output.
- **Adds two things, and only these:**
  1. **A permitted refusal.** An operator may instead refuse edge input with an error that names the cause.
  2. **The ENCODING-PARITY class.** A scenario where the two encodings give different results, or where one throws
     with an error that does not name the cause, is an ENCODING-PARITY defect (a candidate until the models say
     which encoding is wrong). The class holds for any scenario. Its scope beyond the sweep is by ruling of
     2026-12-02; item 3b of 2026-11-23, quoted below, named the sweep.
- **Scope of the two additions** (a RULING of 2026-12-03: the owner's reading of additions 1 and 2, not DERIVED.
  It is not a third addition. It adds no rule and no class; it says how far the two additions reach, so "Adds
  two things, and only these" stands). Five points, each with the part of the ruling it comes from. In points 1
  to 4, "the note" is the note to the answer recorded by 03:42. Point 5, and the carrying of both parts of the
  test in point 4, come from the answer recorded by 04:06 the same day:
  1. **The permitted refusal stands on its own** (the option chosen, and the note's first line). Addition 1 does
     not depend on the interval form succeeding. Where the interval form of a scenario fails with an error that
     names its cause, and the edge form is refused with an error that names its cause, the refusal is permitted,
     and the pair is not an ENCODING-PARITY defect. Whether the interval form's failure is right is not a parity
     question.
  2. **ENCODING-PARITY concerns pairs where at least one form delivers output** (the note's item 1). Two such
     pairs are still a parity difference. One: the interval form fails with a named cause and the edge form
     delivers output. The other is the reverse, the edge form fails with a named cause and the interval form
     delivers output, where that failure is not a refusal of edge input. (Where it is a refusal of edge input,
     it is addition 1's.)
  3. **Where both forms fail with errors that name their causes, there is no parity question** (the note's
     item 2). Addition 2 does not reach such a pair. A difference in which error is raised is an API CONTRACT
     note. Those words are the owner's: this register has no API CONTRACT class and no entry on one, and this
     entry defines none.
  4. **The test for "names its cause" has two parts: the message must be true of the input, and it must tell
     the caller what the operator cannot handle.** This is the owner's test of 2026-11-24, quoted under Ruling.
     It is the standing test for "names its cause" under this entry, both parts (the answer recorded by 04:06,
     Q2). The note's item 3 names its first part ("As before"). The test is not new and is not changed now: it
     has applied since 2026-11-24, and this register lacked it until 2026-12-03.
  5. **Where both forms fail and one of the errors does not name its cause, the pair is outside
     ENCODING-PARITY** (the answer recorded by 04:06, Q1: the option chosen, and its note). Neither form
     delivers output (point 2), and no output from either form means no ENCODING-PARITY question, even with an
     unnamed error. Addition 2's words "where one throws with an error that does not name the cause" do not
     reach such a pair, and this entry assigns the unnamed error no class. By the owner's note, the error that
     does not name its cause is still recorded: as a MISLEADING-ERROR candidate against the operator and form
     that raised it, in that operator's own class, not under ENCODING-PARITY; and RG5 says nothing about it
     either way. The name MISLEADING-ERROR is the owner's: this register has no MISLEADING-ERROR class and no
     entry on one, and this entry defines none.
- **Ruling** (the owner, 2026-11-23 22:10, item 3a): "New model rule, derived from M5, to go through both checkers: for
  every operator, the same logical events given as intervals and as start and end edges must give snapshot-equal
  output, or the operator must refuse edge input with an error that names the cause. Enter it in RULINGS.md." And
  item 3b: "Under that rule, every scenario in the sweep where the two encodings give different results, or where one
  throws without naming the cause, is a candidate ENCODING-PARITY defect as it stands. Which encoding is wrong is
  then for the models." And (the owner, 2026-11-23 22:16, item 4): "RG5: word it as restating M27 and adding two things
  only, the permitted refusal with an error naming the cause, and the ENCODING-PARITY class." And (the owner,
  2026-12-02, answer recorded 10:49, D4, on the class holding for any scenario and not only for the sweep's):
  "Accepted, as a ruling of 2026-12-02."
  For the scope of the two additions (the owner, 2026-12-03, answer recorded by 03:42, Q1; the pair asked about: the
  interval form of a scenario fails with an error that names its cause, and the edge form is refused with an
  error that names its cause, a different failure), the option chosen, "Permitted": "The edge refusal stands on
  its own; RG5 and 3a do not make it depend on the interval form succeeding. Whether the interval failure is
  right is not a parity question." His note: "RG5 reading: permitted. The edge refusal stands on its own." And:
  "Record the scope so it is not over-read:" Item 1: "ENCODING-PARITY concerns pairs where at least one form
  delivers output. If the interval form fails with a named cause and the edge form delivers output, or the
  reverse without a refusal of edge input, that is still a parity difference." Item 2: "Where both forms fail
  with errors that name their causes, there is no parity question. A difference in which error is raised is an
  API CONTRACT note." Item 3: "As before, "names its cause" requires the message to be true of the input."
  The standing test for "names its cause", which "As before" points to (the owner, 2026-11-24 ~23:50,
  ENCODING-PARITY call 1): "The test for "names its cause" under RG5 has two parts: the message must be true of
  the input, and it must tell the caller what the operator cannot handle." That this entry carries both parts
  (the owner, 2026-12-03, answer recorded by 04:06, Q2), the first sentence of the option chosen, "Both parts":
  "Record your 11-24 two-part test in RG5 as the standing test for 'names its cause': it is your ruling, applied
  since 11-24, and the register only lacked it."
  For a pair where both forms of a scenario fail and one of the two errors does not name its cause (the owner,
  2026-12-03, answer recorded by 04:06, Q1), the first two sentences of the option chosen, "Outside parity": "As
  both checkers read item 1: no output from either form means no ENCODING-PARITY question, even with an unnamed
  error. RG5 assigns that unnamed error no class here." His note: "Outside parity, as both checkers read item 1."
  And: "The error that does not name its cause is still recorded: as a MISLEADING-ERROR candidate against the
  operator and form that raised it, in that operator's own class, not under ENCODING-PARITY. RG5 says nothing
  about it either way." ("Item 1" there is item 1 of the note recorded by 03:42, quoted above.)
- **Note, as the owner asked** (2026-11-23 22:16, item 4): "Note in the record that the three candidates already break
  M27, which was agreed before the sweep."
- **Qualifies** (derived, not ruled; marked on the ruling of 2026-12-02. It is a consequence of addition 1 that the
  register records, not a third addition; the authors' derivation from the ruling, not the owner's words. The
  step: addition 1 permits a refusal; a passage that states M27's guarantee without that exception would forbid
  it; so each such passage holds subject to the refusal): the passages below state M27's guarantee for one
  operator without the exception. By this register's rule the entry governs, so each now holds subject to the
  permitted refusal: the operator either accepts edge input, and the passage holds as written, or refuses edge
  input with an error that names the cause.
  - `Detect.md`: R37; the Event form sentence that rests on it ("Inputs that differ only as an interval against its
    edge pair give the same matches (R37)"); and the last sentence of A4, which withdrew reading (c) "so far as it
    would accept an interval and refuse the same event given as a start edge and an end edge: R37 excludes that as
    well (model M27)". A refusal of edge input with an error that names the cause is no longer excluded; edge input
    treated differently in any other way still is.
  - `SessionTimeoutWindow.md` A5 ("it is the same for the logical event `[Vs, Ve)` however it is given").
  - `AlterEventDuration.md` R12.
  - `Count.md` R7, `Sum.md` R7 and `Join.md` R11, only so far as they cover difference M24(a). What they say of
    difference M24(b) is not touched.
  - `TumblingWindowLifetime.md`, Event form: "An input given as a start edge and an end edge is one logical event and
    gives one output event (R1, model M5)."
  - Any other passage that states M27's guarantee for an operator without the exception.

  This changes nothing about results when both encodings are accepted: successful results must still be
  snapshot-equal, and an end edge is still not an extra logical event (M5; RG2). So the withdrawal of reading (b) in
  `Detect.md` A4 stands, and so does the last sentence of `SessionTimeoutWindow.md` A5. It does not say that any
  operator refuses edge input. No definition's text is changed now; each passage is reworded when its definition is
  next reopened.
- **Sources:** M27 rests on QWG p.26 (giving the input as edges rather than intervals "has no real impact on the
  query result"); M5 gives the one event `[Vs, Ve)` that both encodings denote.
- **Recorded:** here. For the two marks of 2026-12-02, the owner's record is
  `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]` (D4, and the paragraph on consequences).
  For the scope of the two additions (2026-12-03), the owner's record is
  `[withheld: record/RULING-20261203-0342-rg5-refusal-a6-compound.md]` (Q1). For the test of
  2026-11-24 that its item 3 points back to:
  `[withheld: record/RULING-20261124-2350-encoding-plant-3c.md]` (ENCODING-PARITY call 1). For scope
  point 5 (both forms fail, one error does not name its cause) and for the decision to carry both parts of that
  test (2026-12-03), the owner's record is
  `[withheld: record/RULING-20261203-0406-rg5-both-fail-1124-test.md]` (Q1 and Q2).
- **Status:** confirmed by two reviewing models of one family, not the author's, as folded
  (`[withheld: reviews/definitions/CONFIRM-rg56.md]`, 2026-11-25). The 2026-12-02 marks:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`). The scope of the two additions
  (2026-12-03), with the test of 2026-11-24 quoted for it: confirmed by two reviewing models of one family, not
  the author's (2026-12-03, pin i, two planted rounds; records
  `[withheld: record/work/defcheck-pini-20261203.RESULT.md]` and
  `[withheld: record/work/defcheck-pini2-20261203.RESULT.md]`): scope points 1 to 3 in the first round, and
  the quotation, which the first round could not check, found exact in the second. The two changes of the answer
  recorded by 04:06 on 2026-12-03 (scope point 5; both parts of the test of 2026-11-24 as the standing test,
  scope point 4): confirmed by two reviewing models of one family, not the author's (2026-12-03, pin i, the
  second planted round; record `[withheld: record/work/defcheck-pini2-20261203.RESULT.md]`).

## RG6. Snapshot equality holds only between well-formed streams (RG5's test, clarified)

- **Definitions:** RG5 (its snapshot-equality test, the encoding sweep's rule 3a), and through it every operator
  definition whose output is compared across the two encodings.
- **Clarifies:** what "snapshot-equal output" in RG5 compares. Snapshot equality is defined only between well-formed
  streams. An output that contains an end edge that ends no event is not well formed (RG2, `_temporal-model.md` C3 for
  MA2: an end edge ends exactly one event), and a twin whose output is not well formed fails RG5's test, whatever a
  comparison tool reports for it.
- **Ruling** (the owner, 2026-11-24 ~23:50, ENCODING-PARITY call 2, item 2): "Rule 3a, clarified. Enter in RULINGS.md and
  have both checkers confirm it from the model, citing MA2 (an end edge ends exactly one event): snapshot equality is
  defined only between well-formed streams. An output containing an end edge that ends no event is not well formed,
  and a twin producing one fails 3a whatever the comparison tool reports. If either checker finds the model does give
  such a stream a defined snapshot, stop and tell me."
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261124-2350-encoding-plant-3c.md]`.
- **Status:** confirmed from the model, citing MA2 / C3, by two reviewing models of one family, not the author's:
  the model gives no defined snapshot to such a stream (`[withheld: reviews/definitions/CONFIRM-rg56.md]`, 2026-11-25). Not
  decided by it: how ill-formed **input** is processed (`_temporal-model.md` MA7), and whether an end edge matches
  its start under a user-supplied comparer (MA8). RG6 applies once an end edge is established to end no event.

## RG7. SessionTimeoutWindow: a point event given as edges (P1), DERIVED from M27; partial

- **Definition:** `SessionTimeoutWindow.md`: the Terms, R3 to R5, conventions C1 and C2, and A5.
- **Decides:** a point event `[t, t + 1)` given as a start edge at `t` and an end edge at `t + 1` gets the windows of
  the same point event given as an interval. It arrives at `t`. Its end edge is no arrival and does not renew `L`; it
  holds no window open past `L + T`; it opens no window. C1 and C2 (rules K1 to K4) apply with the start edges as the
  arrivals. The output for the edge form is snapshot-equal to the output for the interval form: the event's payload is
  alive, under its key, over exactly the span that A1 gives the point interval, whatever A1 turns out to be.
- **Does not decide:** A1 itself; how many output events carry that output or in what physical form (A7, A8), so an
  end edge that only cuts the output into adjacent pieces is not excluded (S-E4 (c-ii)); anything for events that are
  not point events (A5).
- **Parameter domain:** `T >= 1`, and `maxDuration` either 0 or greater than `T`. A6 leaves the rest without an
  expectation: a zero or negative `timeout`, a negative `maxDuration`, a non-zero `maxDuration` at or below the
  timeout, and any sum that passes the largest time value (model M29).
- **Basis:** DERIVED from M27. C1 and C2 fix the windows of the interval case for point events; M5 and M28 make the
  edge pair that one point event; M27 gives it snapshot-equal output. It covers S-E1, S-E2 and the window part of S-E4
  for point events, and for S-E3 only the snapshot equality of the two forms. It is subject to RG5's permitted refusal
  (S-E5, which stays open). It is not a SINGLE outcome: it chooses among no surviving readings.
- **Ruling** (the owner, 2026-11-25 ~15:55, 3c decision 2, the option chosen): "Enter both (Recommended)": "Enter both,
  each marked DERIVED from M27 and partial (not a SINGLE outcome), with their 'does not decide' lists."
- **Recorded:** the 3c markings, `[withheld: record/work/3c-m27-filter-20261125-r3.md]` (P1); the owner's record
  is `[withheld: record/RULING-20261125-1555-3c-harness-r2.md]`.
- **Status:** confirmed by two reviewing models of one family, not the author's, on markings revision 2, wording
  unchanged since; a reviewing model of a third family also found it right on revision 3.

## RG8. What M27 excludes, question by question, DERIVED from M27; partial

- **Definitions:** `Detect.md` R37 and A4; `SessionTimeoutWindow.md` A5.
- **Decides:** an operator that accepts edge input gives it output that is snapshot-equal to the output for the same
  events given as intervals. So an end edge has no effect on any output snapshot that the end of the same event given
  as an interval would not have. For `Detect`: an end edge is not a further element that matches (D-E1 (d)); no
  `transfer` result of its own becomes the register, and a start edge's provisional end of ∞ does not reach the
  register where the interval's `Ve` would (D-E2 (d)); it adds nothing to an accumulator, and its timestamp alone takes
  no multi-element arc (D-E3 (d)); it neither ends nor restarts an instance (D-E4 (d)). For `SessionTimeoutWindow`: an
  end edge does not renew `L` (S-E1 (c)); an open start edge holds a window exactly as the interval does (S-E2 (d));
  the span over which an event's output is alive is cut at the event's end in both forms or in neither (S-E3 (c)); an
  end edge opens no window and adds no output that changes a snapshot (S-E4 (c-i)). Each holds unless the end of the
  same event given as an interval does the same thing.
- **Does not decide:** output event form, or execution that leaves no trace in an output. An end edge may cut an
  output into adjacent pieces (S-E4 (c-ii); `SessionTimeoutWindow.md` A7 and A8), and a call whose result is discarded
  is not excluded. It chooses among no surviving readings.
- **Basis** (restated by ruling of 2026-12-02): DERIVED from M27, which rests on QWG p.26: "specifying the input as
  edge events instead of interval events has no real impact on the query result". The step: by that sentence,
  through M27, an end edge may do to an output snapshot only what the end of the same event given as an interval
  does. Each exclusion above is that sentence, through M27, applied to one question: an element that matches, the
  register, the accumulator and its arcs, an instance, the clock `L`, a held window, the span of an output, a new
  window. No other premise is used. It extends to the register, the accumulator and instances what `Detect.md` A4
  already says of elements, and it spells out `SessionTimeoutWindow.md` A5's constraint. Subject to RG5's permitted
  refusal.
- **Ruling:** as RG7 (3c decision 2). For the Basis (the owner, 2026-12-02, answer recorded 10:49, D6): "Accepted:
  option (a). Write the derivation step and have both checkers confirm it uses no premise beyond the quote and M27.
  The markings reference moves to AUDIT." Option (a) was: an admitted source, QWG p.26 with that quote, through M27.
- **Recorded:** the owner's record is `[withheld: record/RULING-20261125-1555-3c-harness-r2.md]` (3c
  decision 2). For the Basis, it is `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]` (D6).
- **Status:** confirmed by two reviewing models of one family, not the author's, its wording unchanged since; a
  reviewing model of a third family also found it right. The 2026-12-02 marks:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`).

## RG9. SessionTimeoutWindow: an end edge opens no window (3c question S-E4, reading (a)), a RULING; an interval's end, DERIVED at output level

- **Definition:** `SessionTimeoutWindow.md` R3 (an arrival opens a window) and A5, in the edge-input question S-E4 ("Can
  an end open a window or yield an output event?").
- **Overrides:** S-E4 is decided for windows: an end edge opens no window and gives no window of its own (ruled,
  2026-11-25). (A window opened at a checking point under convention C2, with no arrival, is not affected.) The end
  of an interval is covered at output level (DERIVED; the next item): it adds nothing to an output snapshot that
  the same event's end edge would not. S-E4's reading (b) (under S-E1 (b), an
  end at or after the close opens a window with no event) is set aside, for an end edge by the ruling and for the
  end of an interval so far as such a window would change an output snapshot; since (b) was stated for both forms,
  this also narrows A5 for interval input, to that extent. **Not decided:** whether one logical event's output is
  carried by one output event or by adjacent pieces with equal snapshots (S-E4 (c-ii)); that is
  `SessionTimeoutWindow.md` A7, with A8. S-E1 (b) (an end renews the clock) is not itself excluded.
- **The reach to an interval's end is DERIVED at output level, from QWG p.26 through M27** (ruling of 2026-12-02,
  answer recorded ~12:00): "The end of an interval adds nothing to an output snapshot that the same event's end edge
  would not." The step: an end edge opens no window (ruled); by QWG p.26 ("specifying the input as edge events
  instead of interval events has no real impact on the query result"), through M27, the output for an event given
  as an interval is snapshot-equal to the output for the same event given as a start edge and an end edge; so the
  interval's end adds nothing to an output snapshot that the end edge would not. Whether an interval's end opens a
  window that changes no output snapshot is UNOBSERVABLE; the definition says nothing about it, and no expectation
  may depend on it. That is not an open point, and it is not part of A5's open list. The label given earlier on
  2026-12-02 (D5), DERIVED for the whole clause, was too wide: QWG p.26 and M27 bear on output only. One reviewer
  objected to the step on that ground, and the owner upheld the objection.
- **What stays open in `SessionTimeoutWindow.md` A5 after this entry,** for events that are not point events: (1)
  whether an event's end is data for the timeout clock, that is, whether it renews `L` (A5's first clause; S-E1,
  reading (b) included); (2) whether a key with an event still alive counts as having "no data" (A5's second
  clause; S-E2); (3) whether an input event's own end affects its output (A5's third clause, with A1; S-E3);
  cutting the output at the event's end is one example of such an effect, not the whole question. Each answer is
  the same in both encodings (A5; M27; RG8), subject to RG5's permitted refusal.
  Closed in A5 by this entry: under every answer, an end edge opens no window, and the end of an interval adds
  nothing to an output snapshot that the same event's end edge would not. (That file is not reworded now; this
  entry governs.)
- **Ruling** (the owner, 2026-11-25 ~15:55, 3c decision 1, the option chosen): "Accept S-E4 only", of the recommendation
  "S-E4 (can an end edge add output): (a) no end opens a window, with the one-event-or-adjacent-pieces choice left to
  SessionTimeoutWindow.md A7." D-E5 and S-E5 (may the operator refuse edge input) stay open. And (the owner, 2026-12-02,
  answer recorded 10:49, D5): "Accepted for both encodings, recorded as DERIVED and not as a new choice: my ruling
  covered end edges, and M27 requires an interval's end to behave the same." And (the owner, 2026-12-02, answer
  recorded ~12:00, which narrows D5): "DERIVED at output level, from QWG p.26 through M27. The end of an interval
  adds nothing to an output snapshot that the same event's end edge would not." And: "whether an interval's end
  opens a window that changes no output snapshot is UNOBSERVABLE; the definition says nothing about it, and no
  expectation may depend on it. Do not add it to A5's open list." He also had it recorded that his D5 label of
  DERIVED for the whole clause was too wide.
- **Recorded:** here; the owner's records are `[withheld: record/RULING-20261125-1555-3c-harness-r2.md]`,
  for D5 `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]`, and for the output-level wording
  `[withheld: record/RULING-20261202-1200-rg9-output-level.md]`.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, two rounds; record
  `[withheld: record/work/confirm-rg7-13-20261126.RESULT.md]`). The 2026-12-02 marks:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`).

## RG10. The order of a segment's elements (Ingress A8): increasing index, a CONVENTION

- **Definition:** `Ingress.md` A8, and through it the order of a segment's elements of equal sync time (A2) and, in
  the atemporal array form F4, which payloads `TimelinePolicy.md` R3 counts first.
- **Overrides:** A8 is decided: a segment's elements are taken from `Offset` up to `Offset + Count - 1`, in increasing
  index order (forms F2, F4, F5). (The list of forms is derived, not ruled; marked on the ruling of 2026-12-02. The
  step: A8 concerns the elements of a segment, and the forms that take segments are these three.) A8's reading (b)
  is set aside. What else A2 leaves open (the order among items of equal sync time that come from different
  segments or inputs) is not decided by this entry.
- **Ruling** (the owner, answer recorded 2026-11-26 07:45): "Increasing index (Recommended)". The option read: "A
  convention: elements are taken from Offset up to Offset+Count-1, in index order."
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261126-0745-ingress-conventions.md]`.
  For the mark of 2026-12-02: `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]`.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, two rounds; record
  `[withheld: record/work/confirm-rg7-13-20261126.RESULT.md]`). Folded into `Ingress.md` Conventions, R3,
  A2, A8 and the "segment with offset and count" edge case, and `TimelinePolicy.md` R3, A3 and the same edge
  case, on 2026-11-26. The 2026-12-02 mark:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`).
  Changed 2026-12-04, after pin l (`AGREED-ingress-20261204l-2fam`, definitions as of commit `93afadf1d`):
  `Ingress.md` gains form F7, which takes segments of `StreamEvent<TPayload>` values. By the step given under
  Overrides, the forms that take segments are now four, and the derived list is F2, F4, F5 and F7. This is derived,
  not ruled, as the list was: the ruling names no form. Nothing else of the entry is changed. Folded into
  `Ingress.md` R3 and A8 on 2026-12-04. Not read by a checker, and not yet seen by the owner: neither this paragraph
  nor that text. They land in the next pin, pin m, once read.
  Added 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`): the
  statement above that the paragraph and that text are not read by a checker is superseded; it was true when it was
  written. Both checkers read them in the planted read for pin m, round 1 (2026-12-04, every plant caught; record
  `[withheld: record/work/defcheck-pinm-20261204.RESULT.md]`), whose one real finding was elsewhere (RG42 and
  `Cache.md` A2). They are pinned in pin m (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`, recorded at
  commit `eafd54a1c`). This addition says nothing of whether the owner has seen them. Not read by a checker: this
  addition. It lands in the next pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the addition written after pin m is not read by a checker is superseded; it was true when it
  was written. Both checkers read that addition in the planted read for pin n, round 1 (2026-12-04, every plant
  caught; record `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`), whose one real finding was
  elsewhere (`Ingress.md` A14). Round 2 (`defcheck-pinn2-20261204`) was a delta read of `Ingress.md` A14, and not
  of this entry. What round 1 read here is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). Not read by a
  checker: this paragraph. It lands in the next pin once read.

## RG11. Controls on the partitioned stream-event array form are delivered item for item (Ingress A9, A10): a CONVENTION

- **Definition:** `Ingress.md` A9 and A10 (form F2), and the control-item rules and table that depend on them (R11, R13).
- **Overrides:** A9 and A10 are decided, reading (a) of each: each supplied low watermark, and each supplied
  punctuation of a partition, that advances time is delivered once, as itself, at the timestamp supplied (a
  punctuation of a partition after every data event of that partition with an earlier sync time; this clause was
  added by ruling of 2026-12-02 and is not part of the ruling of 2026-11-26). Readings (b) are set aside. Not
  decided: a supplied control item that does not advance time (A5), and the order against other partitions' data
  (A3). The added clause says nothing of a data event with the same sync time as the punctuation: that order is
  UNSPECIFIED. UNSPECIFIED here means that this entry does not decide that order, and any other rule that does
  still stands: where another rule orders items of equal sync time (RG10, Ingress A2), that rule stands (sentence
  added by ruling of 2026-12-02, answers recorded 17:42, Q2).
- **Ruling** (the owner, answer recorded 2026-11-26 07:45): "Item for item (Recommended)". The option read: "A
  convention: each supplied low watermark or punctuation that advances time is delivered once, as itself, at its
  timestamp." For the added clause (the owner, 2026-12-02, answer recorded 10:35, Q1): "Ruling, 2026-12-02: within a
  partition, a punctuation is delivered after every data event of that partition with an earlier sync time." And:
  "The clause says nothing about a data event with the SAME sync time as the punctuation. That order is
  UNSPECIFIED." For the sentence on UNSPECIFIED (the owner, 2026-12-02, answers recorded 17:42, Q2, his note; the
  sentence it names is quoted in RG23's Ruling): "Apply the same sentence wherever a 12-02 ruling says equal sync
  times are UNSPECIFIED (RG11, RG17, RG19): it means that rule does not decide the order, and any other rule that
  does still stands." For the Basis of the added clause (the owner, 2026-12-02, answers recorded ~18:15, Q2, his note,
  item 2): "For RG11 and RG17: the ordering clause's Basis now reads "follows from RG23", replacing the CONVENTION
  basis I gave this morning. Keep the mark that the clause was added by ruling of 2026-12-02, and keep
  item-for-item delivery as a CONVENTION."
- **Basis of the added clause:** follows from RG23 (a consequence of RG23: derived, not ruled). This replaces, by
  the ruling of 2026-12-02 (answers recorded ~18:15, Q2), the CONVENTION basis that the owner gave the clause
  earlier that day (answer recorded 10:49, D1). The step: by RG23 the sync times of a partition's delivered items
  (data events and punctuations) are non-decreasing in delivered order. If a data event of the partition with a
  sync time earlier than a punctuation's timestamp were delivered after that punctuation, the sync time would
  decrease there. So every such data event that is delivered is delivered before the punctuation, and that is the
  clause. A difference against the clause is therefore a difference against RG23. What RG23 does not give: that
  each supplied control item that advances time is delivered at all, once, as itself, at the timestamp supplied.
  That item-for-item delivery stays a CONVENTION (the ruling of 2026-11-26), and the clause keeps its mark as
  added by ruling of 2026-12-02. The three passages that the replaced Basis gave as support (QWG p.27; INT p.15;
  INT p.16) are quoted in RG23's Basis. The replaced text is kept in `[withheld: AUDIT.md]`, "Moved out of the definitions
  (2026-12-02, before pin h)".
- **Recorded:** as RG10. For the added clause, the owner's records are
  `[withheld: record/RULING-20261202-1035-pin-e-rg11-rg18-rg3.md]` (Q1) and
  `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]` (D1). For the sentence on UNSPECIFIED:
  `[withheld: record/RULING-20261202-1742-punct-order-answers.md]` (Q2). For the Basis of the added
  clause: `[withheld: record/RULING-20261202-1815-pinh-rg21-consequences-m20.md]` (Q2).
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, two rounds; record
  `[withheld: record/work/confirm-rg7-13-20261126.RESULT.md]`). Folded into `Ingress.md` Conventions, R10,
  R11, R12, R13 (table row F2), A9, A10 and the "explicit low watermark" edge case, `FlushPolicy.md` R4, R9
  and its "explicit low watermark" edge case, and `OnCompletedPolicy.md`'s "explicit low watermark" edge case,
  on 2026-11-26. The 2026-12-02 marks:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`). The sentence on UNSPECIFIED (17:42):
  confirmed by two reviewing models of one family, not the author's (2026-12-02, pin h, the first planted round;
  record `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`). The Basis of the added clause as
  "follows from RG23" (~18:15), with its step: confirmed by the same two (2026-12-02, pin h, the second planted
  round; record `[withheld: record/work/defcheck-pinh2-20261202.RESULT.md]`). That RG23 implies the clause,
  and not the item-for-item delivery, was found by the same two reviewing
  models before it was written here (record `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`).

## RG12. The atemporal array form emits only completion's punctuation under WallClock (TimelinePolicy A7): a CONVENTION

- **Definition:** `TimelinePolicy.md` A7 (marked there "To be settled by an owner's convention (PROCESS Step 5c)").
- **Overrides:** A7 is decided, reading (b): under `WallClock`, the atemporal array form F4 emits no timed
  punctuation; the only punctuations it emits are those its `onCompletedPolicy` gives at completion, so none at all
  when that argument is omitted (`None`). Readings (a) and (c) are set aside. What completion gives is
  `OnCompletedPolicy.md`'s, A8 included; this entry does not decide it. A comparison against this convention is a
  consistency check, not a check against a source.
- **Ruling** (the owner, answer recorded 2026-11-26 07:45): "(b) completion only (Recommended)"; asked for as a Step 5c
  convention in his harness-design answer Q2 of 2026-11-25 ("Yes, a Step 5c convention (Recommended)").
- **Recorded:** as RG10.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, two rounds; record
  `[withheld: record/work/confirm-rg7-13-20261126.RESULT.md]`). Folded into `TimelinePolicy.md`
  Conventions, R6, A6, A7 and the "empty segment" edge case, and `Ingress.md` R13 (table row F4) and A4, on
  2026-11-26.

## RG13. The control item that causes a flush is delivered by that flush (FlushPolicy A4): a CONVENTION

- **Definition:** `FlushPolicy.md` A4, and R9 where it leaves A4's effect under `OnCompletedPolicy.None` open.
- **Overrides:** A4 is decided, reading (a): the control item that causes a flush is in the batch that the flush
  forces out. Reading (b) is set aside.
- **Ruling** (the owner, answer recorded 2026-11-26 07:45): "(a) delivered (Recommended)". The option read: "A
  convention: the triggering item is in the flushed batch."
- **Recorded:** as RG10.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, two rounds; record
  `[withheld: record/work/confirm-rg7-13-20261126.RESULT.md]`). Folded into `FlushPolicy.md` Conventions,
  R4, R5, R9, A4 and the "explicit low watermark" edge case, `TimelinePolicy.md` R6, and `Ingress.md` R13
  (table row F3), on 2026-11-26.

## RG14. An atemporal payload becomes one start edge (Ingress A1): readings (i) and (a), a CONVENTION

- **Definition:** `Ingress.md` A1 (forms F3 and F4), and every rule and sentence that leaves the number or the
  lifetime of the events an atemporal payload gives open (R5, the Event form paragraph, `TimelinePolicy.md` R1).
- **Overrides:** A1 is decided, reading (i) for the number and reading (a) for the lifetime: each supplied payload
  becomes exactly one data event, a start edge with the time the timeline policy gives it, `[t, ∞)`. Readings (ii),
  (b) and (c) are set aside. No source states this; a comparison against it is a consistency check, not a check
  against a source.
- **Ruling** (the owner, answer recorded 2026-11-26 15:00): "Start edge [t, ∞) (Recommended)".
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261126-1500-ingress-conventions.md]`.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, one round; record
  `[withheld: record/work/confirm-rg14-16-20261126.RESULT.md]`). Folded into `Ingress.md` Conventions,
  R5, the Event form paragraph, A1 and the "one item" edge case, and `TimelinePolicy.md` Conventions, R1,
  R3, R5, A3, the Event form paragraph and the "one item" edge case, on 2026-11-26.

## RG15. A Sequence counter starts at 0 and rises by 1 (TimelinePolicy A1): reading (a), a CONVENTION

- **Definition:** `TimelinePolicy.md` A1, and R3 where it leaves the first value and the step open.
- **Overrides:** A1 is decided, reading (a): under `Sequence(n)` the first group of `n` payloads gets time 0, and each
  later group the previous group's time plus 1. Readings (b) and (c) are set aside. No source gives the first value;
  a comparison against this convention is a consistency check.
- **Ruling** (the owner, answer recorded 2026-11-26 15:00): "Start at 0, step 1 (Recommended)".
- **Recorded:** as RG14.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, one round; record
  `[withheld: record/work/confirm-rg14-16-20261126.RESULT.md]`). Folded into `TimelinePolicy.md`
  Conventions, R3, A1, A3 and the "one item" and "`Sequence(1)`" edge cases, and `Ingress.md` Conventions,
  on 2026-11-26.

## RG16. WITHDRAWN (2026-11-27): TimelinePolicy A6, interval `default`

- **Status: WITHDRAWN** by the owner on 2026-11-27. Nothing of this entry is in force: `TimelinePolicy.md` A6 is
  open for an interval of `default`, reading (c), an error, included.
- **Recorded:** the owner's record is `[withheld: record/RULING-20261127-1310-withdraw-rg16.md]`. The
  withdrawn text and the reason for the withdrawal are recorded in `[withheld: AUDIT.md]` ("Conventions that rest on the
  owner's choice").

## RG17. RG11 covers the partitioned single-event form too (Ingress A13): reading (a), a CONVENTION

- **Definition:** `Ingress.md` A13 (form F6), and the control-item rules and table that leave it open (R10, R11,
  R12, R13 table row F6, and the "explicit low watermark" edge case); `FlushPolicy.md` R9 and its "explicit low
  watermark" edge case, and `OnCompletedPolicy.md`'s, where they cite A13.
- **Overrides:** A13 is decided, reading (a), for punctuations and low watermarks alike: RG11's rule holds for F6 as
  for F2. Each supplied low watermark, and each supplied punctuation of a partition, that advances time is delivered
  once, as itself, at the timestamp supplied (a punctuation of a partition after every data event of that partition
  with an earlier sync time; this clause was added by ruling of 2026-12-02 and is not part of the ruling of
  2026-11-26). Readings (b) are set aside. Not decided, as in RG11: a supplied control item that does not advance
  time (A5), and the order against other partitions' data (A3). As in RG11, the added clause says nothing of a data
  event with the same sync time as the punctuation: that order is UNSPECIFIED. UNSPECIFIED here means that this
  entry does not decide that order, and any other rule that does still stands: where another rule orders items of
  equal sync time (RG10, Ingress A2), that rule stands (sentence added by ruling of 2026-12-02, answers recorded
  17:42, Q2). RG11 itself is unchanged. A
  comparison against this convention is a consistency check, not a check against a source.
- **Ruling** (the owner, answer recorded 2026-11-26 15:45): "Extend RG11 to F6 (Recommended)". The option read, in part:
  "Same control items, same rule." The question put to him: F6's input carries the same punctuations and low
  watermarks as F2, RG11's heading names F2 only, and "Should RG11 also cover F6?" For the added clause: as RG11
  (the owner, 2026-12-02, Q1, item 2: "Keep the clause in RG11 and RG17, each marked "added by ruling of 2026-12-02"").
  For the sentence on UNSPECIFIED: as RG11 (the owner, 2026-12-02, answers recorded 17:42, Q2, his note, which names
  RG17). For the Basis of the added clause: as RG11 (the owner, 2026-12-02, answers recorded ~18:15, Q2, his note,
  item 2, which names RG17).
- **Basis of the added clause:** as RG11's, for F6 as for F2: follows from RG23 (a consequence of RG23: derived,
  not ruled), by the same step, replacing the CONVENTION basis of earlier that day. A difference against the
  clause is a difference against RG23. That RG11's item-for-item delivery holds for F6 stays this entry's
  CONVENTION, and the clause keeps its mark as added by ruling of 2026-12-02. The replaced text is kept in
  `[withheld: AUDIT.md]`, "Moved out of the definitions (2026-12-02, before pin h)".
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261126-1545-rg11-f6-panel-rerun.md]`.
  For the added clause, for the sentence on UNSPECIFIED, and for the Basis of the added clause: as RG11.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, one round; record
  `[withheld: record/work/confirm-rg17-20261126.RESULT.md]`). Folded into `Ingress.md` Conventions, R10,
  R11, R12, R13 (table row F6), R20, A13 and the "explicit low watermark" edge case, `FlushPolicy.md` R9 and
  its "explicit low watermark" edge case, and `OnCompletedPolicy.md`'s "explicit low watermark" edge case, on
  2026-11-26. The 2026-12-02 marks:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`). The sentence on UNSPECIFIED (17:42):
  confirmed, as in RG11. The Basis of the added clause as "follows from RG23" (~18:15): confirmed, as in RG11
  (2026-12-02, pin h; the records named in RG11's Status).

## RG18. Completion's control items on a partitioned stream are at InfinitySyncTime (OnCompletedPolicy A1): decided in part, a CONVENTION

- **Definition:** `OnCompletedPolicy.md` A1 (`EndOfStream` on a partitioned stream: F2, F5, F6) and R5, which cites
  it.
- **Overrides:** A1 is decided in part. R5 governs the time: every control item that `EndOfStream` adds on a
  partitioned stream "carries the move to ∞" (R5), so its timestamp is `InfinitySyncTime`. A1's open list ("the
  readings are not exhaustive") is about the item's form only: which kind (a low watermark, a punctuation for each
  partition that has appeared, both) and how many, or none (reading (d)). No reading puts such an item at a time
  other than `InfinitySyncTime`. This holds for F2, F5 and F6 alike (F2 and F5 added by ruling of 2026-12-02; the
  answer of 2026-11-26 was given for F6. Ground: R5's wording, which names no form). For F2 and F5: ruled, not
  checked: while `Ingress.md` A4 is open, a control item a form adds unasked may come at any time, so a scenario
  cannot tell a completion item at another time from one. (That clause is the record of pin e. Note of 2026-12-02,
  for the next pin: convention RG20 decides A4 for F2 and F5, reading (a), so no control item is added unasked
  there, and this entry becomes checked for F2 and F5 once RG20 is pinned.) Not decided: which of the forms holds.
  (Note of 2026-12-02, for pin g: convention RG22 decides that in part, for the delivered output under
  `EndOfStream`: once at least one partition has appeared, reading (d), no item at all, is set aside, and which
  of the other three forms is delivered is UNSPECIFIED. This entry's rule on the time is unchanged.)
  Control items
  other than completion's (`Ingress.md` A4, for F2 and F5) are not covered by this entry. A comparison against this
  convention is a consistency check, not a check against a source.
- **Ruling** (the owner, answer recorded 2026-11-26 16:38): "Only at ∞ (Recommended)". The option read, in part: "R5
  governs the time and A1 only the form." The question put to him: in F6 under `EndOfStream`, "may the control
  items that completion adds come at any time, or only at InfinitySyncTime?" For F2 and F5 (the owner, 2026-12-02,
  answer recorded 10:35, Q2): "Ruling, 2026-12-02: my 11-26 16:38 answer, given for F6, is extended to F2 and F5. R5
  governs the time of completion's control items in every partitioned form; A1 governs only their form." And
  (answer recorded 10:49, D3): "A4 stays open, RG18 stays as worded", and "Mark RG18 for F2 and F5 as "ruled, not
  checked"." And, with RG20 (answers recorded ~12:29, A4): "RG18 for F2 and F5 becomes checked once this is
  pinned."
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261126-1638-f6-completion-flush-punct.md]`. For F2 and F5:
  `[withheld: record/RULING-20261202-1035-pin-e-rg11-rg18-rg3.md]` (Q2) and
  `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]` (D3). For the note on RG20:
  `[withheld: record/RULING-20261202-1229-a1-a4-comparator.md]` (A4). For the note on RG22:
  `[withheld: record/RULING-20261202-1347-a1-line-formal-pinf-2b.md]` (item 1) and
  `[withheld: record/RULING-20261202-1402-rg22-details-haskell-go.md]` (Q1).
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-11-26, one round; record
  `[withheld: record/work/confirm-rg18-20261126.RESULT.md]`). Folded into `OnCompletedPolicy.md` Conventions,
  R5 and A1, on 2026-11-26. The 2026-12-02 marks:
  confirmed by two reviewing models of one family, not the author's (2026-12-02, two planted rounds; records
  `[withheld: record/work/defcheck-ingress-pine2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ingress-pine3-20261202.RESULT.md]`). The note on RG20: confirmed by two
  reviewing models of one family, not the author's (2026-12-02, pin f, two planted rounds; records
  `[withheld: record/work/defcheck-pinf-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-pinf2-20261202.RESULT.md]`). The note on RG22: confirmed by two reviewing
  models of one family, not the author's (2026-12-02, pin g, two planted rounds; records
  `[withheld: record/work/defcheck-ping-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ping2-20261202.RESULT.md]`).

## RG19. A low watermark is delivered after every data event with an earlier sync time (Ingress R11): a CONVENTION

- **Definition:** `Ingress.md` R11 (forms F2 and F6). R11 states the input side: after a supplied low watermark at
  `T`, a data event of any partition with an earlier sync time is out of order. By conventions RG11 and RG17 a
  supplied low watermark that advances time is delivered once, as itself, at the timestamp supplied. Neither says
  where the delivered low watermark stands against data events with earlier sync times.
- **Overrides:** that open point is decided: a low watermark is delivered after every data event, of any partition,
  with an earlier sync time. Not decided: its order against a data event with the same sync time, which is
  UNSPECIFIED, as for RG11. UNSPECIFIED here means that this entry does not decide that order, and any other rule
  that does still stands: where another rule orders items of equal sync time (RG10, Ingress A2), that rule stands
  (sentence added by ruling of 2026-12-02, answers recorded 17:42, Q2). RG11, RG17 and `Ingress.md` A5 are
  unchanged. A comparison against this convention is a
  consistency check, not a check against a source.
- **Ruling** (the owner, 2026-12-02, answer recorded 10:49, D2): "The rule is adopted, as a ruling of 2026-12-02: a low
  watermark is delivered after every data event, of any partition, with an earlier sync time. CONVENTION, with
  Internals p.16 as support." And: "A data event with the SAME sync time: order UNSPECIFIED, as for RG11." For the
  sentence on UNSPECIFIED: as RG11 (the owner, 2026-12-02, answers recorded 17:42, Q2, his note, which names RG19).
- **Basis:** CONVENTION, decided by the owner. No source states it. Support, not ground: INT p.16, "Low Watermarks
  set a lower bound on all partitions in the stream, and any event ingressed before that lower bound will be
  considered out of order". The step: the bound covers all partitions, so a data event of any partition with a
  sync time earlier than the low watermark's is in order only if it comes before the low watermark. The source
  says this of the items ingressed; the convention says it of the items delivered.
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261202-1049-pin-e-d1-d6.md]` (D2).
  For the sentence on UNSPECIFIED: `[withheld: record/RULING-20261202-1742-punct-order-answers.md]` (Q2).
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-12-02; the records named in
  RG18's Status). Folded into `Ingress.md` R11 (one sentence) and its Conventions paragraph on 2026-12-02. The
  sentence on UNSPECIFIED (17:42): confirmed by two reviewing models of one family, not the author's (2026-12-02,
  pin h, the first planted round; record `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`); it is
  also in `Ingress.md` R11, and confirmed there by the same round.

## RG20. On F2 and F5 no control item is delivered other than completion's and those supplied (Ingress A4): reading (a), a CONVENTION; extended to F7, a part "ruled, not checked" (added by ruling of 2026-12-04)

- **Definition:** `Ingress.md` A4 (control items a form adds unasked), for forms F2 and F5; R13 and the rows F2
  and F5 of its table.
  Added by ruling of 2026-12-04, for the extension to F7: `Ingress.md` A4, for form F7; R13, in its sentences on
  F7 and the row F7 of its table; R21; and the section "Conventions (decided by the owner)", whose opening
  paragraph names the extension and which gains the entry "Convention RG20, as extended to F7", a pointer to this
  entry. Nothing that `Ingress.md` said of F2, F4 or F5 is changed.
  Added by ruling of 2026-12-04 (~14:48, item 3), for what "those supplied" means on F7: `Ingress.md` A14, which
  gains a dated addition; and, each by a pointer to it, the entry "Convention RG20, as extended to F7" of the
  Conventions section, R13 (a sentence on F7 and the row F7 of its table) and R21. A14 stays open, and nothing
  that `Ingress.md` said of F2, F4 or F5 is changed.
- **Overrides:** A4 is decided for F2 and F5, reading (a): on F2 and F5 no control item is delivered other than
  completion's and those supplied. Reading (b) (some item added unasked) is set aside and marked UNSOURCED: no
  source gives any such item, and the two examples that A4 gave for it had no source and are removed. Not decided
  by this entry: F4, which the ruling does not name (under `WallClock`, convention RG12 decides it; otherwise A4
  stays open for F4); which control items completion adds, and in which form (`OnCompletedPolicy.md` A1, A2); a
  supplied control item that does not advance time (`Ingress.md` A5). A comparison against this convention is a
  consistency check, not a check against a source: a difference against it is reported as "against CONVENTION"
  and comes to the owner before it is counted as a defect.
  Added by ruling of 2026-12-04, the extension to F7. A4 is decided for F7 too, reading (a): on F7 no control item
  is delivered other than completion's and those supplied. Reading (b) is set aside for F7 as for F2 and F5. F7 is
  the form of `Ingress.md` that takes segments of `StreamEvent<TPayload>` values on a stream that is not
  partitioned, added to `Ingress.md` on 2026-12-04. The extension is labelled "ruled, not checked" until an F7
  scenario checks it. A difference against it is reported "against CONVENTION", with its pattern, and comes to the
  owner before it counts. F4 stays as it is: under `WallClock` convention RG12 decides it, and otherwise A4 stays
  open for F4. Not decided by the extension: whether a punctuation supplied to F7 is delivered as its own
  punctuation (`Ingress.md` A14, which ruling B of the same message keeps open, and where that ruling is written);
  which control items completion adds on F7 (`OnCompletedPolicy.md`); a supplied control item that does not advance
  time (`Ingress.md` A5).
  Three things in the text folded for F7 are the fold's, and not the owner's words. First, that reading (b) is set
  aside for F7: the ruling chooses reading (a) and does not name (b). Second, where the label "ruled, not checked"
  is written for F7: in the heading of this entry, and in `Ingress.md` in the Conventions section, R13 and the row
  F7 of its table, R21 and A4. The ruling says to label the extension and names no place for the label. Third, a
  limit, which the fold records and does not settle. `Ingress.md` A14 is open, and its reading (b) allows a
  punctuation delivered at a timestamp that no supplied punctuation has. Neither ruling says whether such an item
  is among "those supplied" in this entry's sense.
  Added by ruling of 2026-12-04 (~14:48, item 3): what "those supplied" means on F7. The third of the three
  things above, the limit that the fold recorded and did not settle, is superseded; it was true when it was
  written, and the owner has since ruled on it. On F7, "those supplied" means the supplied items as delivered,
  whatever their timestamp. A moved or repeated punctuation is a matter for `Ingress.md` A14 only: it is reported
  as informational, and it is no difference against this entry. ("Moved" and "repeated" are his words. The fold
  reads them as A14 has them: delivered with another timestamp, and delivered more than once.) The extension to
  F7 still binds in two cases. First, in a scenario that supplies no punctuation, every delivered control item
  other than completion's is against it. Second, a low watermark delivered on F7 is against it in any scenario,
  because F7 cannot be supplied one (`Ingress.md` R21). The fold reads "in two cases" as naming every case in
  which the extension binds: so, in a scenario that supplies at least one punctuation, no delivered punctuation is
  against it, whatever its timestamp and however often it is delivered. (That consequence is the fold's, not his
  words. His earlier wording of the same day, named under Recorded, has it for "a delivered punctuation at a
  timestamp no supplied punctuation has".) Not changed by this: `Ingress.md` A14 stays open, and none of its
  readings is chosen; any other rule that decides something about a delivered punctuation still stands, as ruling
  B has it (quoted in A14), and RG23 is one (the fold's example); a difference against the extension is reported
  "against CONVENTION", with its pattern, and comes to the owner before it counts; and the extension is labelled
  "ruled, not checked" until an F7 scenario checks it. What "those supplied" means on F7 is revisited when A14 is
  ruled.
- **Ruling** (the owner, 2026-12-02, answers recorded ~12:29, A4): "Reading (a), as a CONVENTION decided by me, for the
  next pin: on F2 and F5 no control item is delivered other than completion's and those supplied. Ground:
  parsimony. No source authorises any other item, and these overloads declare no policy that could add one." And:
  "Remove both of reading (b)'s examples to AUDIT as unsourced, and mark (b) UNSOURCED." And: "A difference against
  this rule is reported as "against CONVENTION" and comes to me before it is counted as a defect."
  Added by ruling of 2026-12-04, the extension to F7 (the owner, 2026-12-04, a message received ~13:56 PST, its
  ruling A; by the record it came as pasted text, recorded word for word, which the session reads as his own and
  acts on as his). Ruling A, whole: "Ingress.md A4 for F7: reading (a), as a CONVENTION decided by me. On F7 no
  control item is delivered other than completion's and those supplied. Ground, the same as RG20's: parsimony. No
  source authorises any other item, and F7 declares no policy that could add one (R21). Extend RG20 to F7 and mark
  the extension "added by ruling of 2026-12-04", labelled "ruled, not checked" until an F7 scenario checks it.
  Change every place where Ingress.md says A4 is open for F7 (A4, R13 and its table, R21) and add the pointer in
  its Conventions section. F4 stays as it is. A difference against the extension is reported "against CONVENTION",
  with its pattern, and comes to me before it counts." The message holds other matter, which is in the record and
  is not quoted here; its ruling B, on `Ingress.md` A14, is quoted in part in A14.
  Added by ruling of 2026-12-04, on what "those supplied" means on F7 (the owner, 2026-12-04, a message received
  ~14:48 PST, its item 3; by the record it came as pasted text, recorded verbatim). Item 3, in two parts: "RG20 on
  F7: option (i). "Those supplied" means the supplied items as delivered, whatever their timestamp. A moved or
  repeated punctuation is an A14 matter only: informational, no DIFF. Ground: no output can tell a supplied
  punctuation delivered at another timestamp from one added unasked, and a rule that no output can distinguish is
  not a rule. RG20's F7 part still binds in two cases. In a scenario that supplies no punctuation, every delivered
  control item other than completion's is against it". And: "And a low watermark delivered on F7 is against it in
  any scenario, because F7 cannot be supplied one (R21). Record this in RG20's F7 extension and in A14, "added by
  ruling of 2026-12-04". It is revisited when A14 is ruled." Between the two parts one clause is not quoted: it is
  not about what is delivered, and it is in the record. "Option (i)" names an option of the question as it was put
  to him, which is not quoted here; what this entry takes from the item is what the item itself says. The
  message's other items are in the record and are not quoted here.
- **Basis:** CONVENTION, decided by the owner. Ground, as he wrote it: parsimony; "No source authorises any other
  item, and these overloads declare no policy that could add one." What the overloads' documentation says, given
  as that and not as support: the summaries of F2 and F5 each carry the sentence "The punctuation policy specifies
  whether and how punctuations are created and injected into the resulting stream.", and neither overload
  declares a punctuation policy or a low watermark policy [XML:ToStreamable; XML:ToPartitionedArrayStreamable].
  Added by ruling of 2026-12-04: the extension to F7 is a CONVENTION too, by the owner's own label, decided by him.
  Ground, as he wrote it: "the same as RG20's: parsimony. No source authorises any other item, and F7 declares no
  policy that could add one (R21)." It is no reading of a source. What `Ingress.md` says of F7's documentation,
  given as that and not as support: F7 declares `onCompletedPolicy` and no other policy (R21), and its summary
  speaks of "The punctuation policy" as those of F2 and F5 do (A4; D2).
  Added by ruling of 2026-12-04 (~14:48, item 3): what "those supplied" means on F7 is the owner's statement of
  what the words of his own convention mean. It is no reading of a source, and no source states it. Ground, as he
  wrote it: "no output can tell a supplied punctuation delivered at another timestamp from one added unasked, and
  a rule that no output can distinguish is not a rule."
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261202-1229-a1-a4-comparator.md]` (A4).
  For the extension to F7 (added by ruling of 2026-12-04): the owner's record is
  `[withheld: record/RULING-20261204-1356-f2-record-points-a4-a14.md]` (ruling A; ruling B, on
  `Ingress.md` A14, is in the same record).
  For what "those supplied" means on F7 (added by ruling of 2026-12-04): the owner's record is
  `[withheld: record/RULING-20261204-1448-rump-admitted-bound-zones-rg20-same.md]` (item 3). His
  earlier wording of the same point, in a message received ~14:45 PST the same day, is in
  `[withheld: record/RULING-20261204-1445-null-end-rg20-a14-margins.md]` (item 2). The text here follows
  item 3 of ~14:48; the fold finds no difference of substance between the two on this point.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-12-02, pin f, two planted
  rounds; records `[withheld: record/work/defcheck-pinf-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-pinf2-20261202.RESULT.md]`). Folded into `Ingress.md` Conventions, R13 (its
  text and the rows F2 and F5 of its table) and A4, and noted in RG18, on 2026-12-02.
  Changed 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`), by the
  fold of the owner's rulings of 2026-12-04 ~13:56: the extension to F7 is added, by ruling of 2026-12-04. The
  heading, Definition, Overrides, Ruling, Basis and Recorded each gain text marked as added by that ruling, and
  nothing that the entry said before is removed or reworded. The part for F7 is "ruled, not checked" until an F7
  scenario checks it. Folded into `Ingress.md` (Conventions, R13 and the row F7 of its table, R21 and A4) on
  2026-12-04. Ruling B of the same message, which keeps `Ingress.md` A14 open, is written in A14 and has no entry
  of its own in this register. Not read by a checker: neither the extension nor that text. They land in the next
  pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the extension and that text are not read by a checker is superseded; it was true when it was
  written. Both checkers read them in the planted read for pin n, round 1 (2026-12-04, every plant caught; record
  `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`). Its one real finding was not in the extension:
  it was in `Ingress.md` A14, in the sentence on when the owner rules on A14. Round 2, the planted delta read of
  that sentence as refolded (2026-12-04, every plant caught, no real finding; record
  `[withheld: record/work/defcheck-pinn2-20261204.RESULT.md]`), read nothing else. The extension and that text
  are pinned in pin n (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`).
  The reads were of the text and exercised no scenario: the part for F7 is "ruled, not checked" as before. This
  paragraph says nothing of the text on what "those supplied" means on F7, which was written after pin n and is
  given next. Not read by a checker: this paragraph. It lands in the next pin once read.
  Changed 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, recorded at commit `85f9a72d4`), by the fold
  of item 3 of the owner's ruling of 2026-12-04 ~14:48: what "those supplied" means on F7 is added, by ruling of
  2026-12-04. Definition, Overrides, Ruling, Basis and Recorded each gain text marked as added by that ruling. In
  Overrides one passage is marked superseded and kept. Nothing that the entry said before is removed or reworded,
  and the heading is as it was. The part for F7 is "ruled, not checked" as before. Folded into `Ingress.md` (A14;
  and, by pointers, the Conventions entry, R13 and the row F7 of its table, and R21) on 2026-12-04. Not read by a
  checker: this addition and that text. They land in the next pin once read.
- **Number:** the number RG20 was earlier proposed for a different entry, declined on 2026-12-02. RG20 stays the
  number of this entry. (Line added on 2026-12-02 at the owner's word; his record is
  `[withheld: record/RULING-20261202-1347-a1-line-formal-pinf-2b.md]`, item 4. Confirmed in pin g's
  first planted round, `[withheld: record/work/defcheck-ping-20261202.RESULT.md]`.)

## RG21. Delivered low watermarks do not decrease (Ingress R11): a CONVENTION

- **Definition:** `Ingress.md` R11 (forms F2 and F6). With conventions RG11, RG17 and RG19, R11 says that a supplied
  low watermark that advances time is delivered once, as itself, at the timestamp supplied, after every data event
  with an earlier sync time. None of them says how delivered low watermarks stand among themselves.
- **Overrides:** that open point is decided: delivered low watermarks do not decrease. No delivered low watermark
  is at a timestamp earlier than that of a low watermark delivered before it. A low watermark at the same
  timestamp as the one before it is allowed by this entry: the ruling's words are "do not decrease". Whether a
  supplied low watermark that does not advance time is delivered at all stays `Ingress.md` A5, with one
  consequence (derived, not ruled; the step: A5's reading "delivered as supplied", for a supplied low watermark
  below one already delivered, would deliver a decrease): that reading is excluded for such a low watermark, and
  A5's other readings for it stay open. RG11, RG17 and RG19 are unchanged. A comparison against this convention
  is a consistency check, not a check against a source.
- **Ruling** (the owner, 2026-12-02, answers recorded ~12:29, Comparator): "Low watermarks among themselves: CONVENTION,
  decided by me, for the next pin: delivered low watermarks do not decrease. Internals p.15 as support." For the
  reclassification (the owner, 2026-12-02 16:32, item 5): "Say whether, on the same ground, RG21 could be recorded as
  DERIVED as well. Change nothing in RG21 yet." And (the owner, 2026-12-02, answers recorded 17:42, Q3), the option
  chosen: "DERIVED, next fold". His note, in full: "RG21:
  reclassify as DERIVED in the next fold, rule text unchanged, with one condition. The Basis must state why the
  "all streams" premise orders low watermarks across the whole stream when it orders data and punctuations only
  within a partition. Both checkers confirm that the step, as written, does not also imply that data events of
  different partitions are in sync-time order. If either finds that it does, the step is unsound and RG21 stays a
  CONVENTION." The reclassification was written and checked, and it did not hold (Status). Then (the owner,
  2026-12-02, answers recorded ~18:15, Q1), the option chosen, "Stays CONVENTION (Recommended)": "Same standard as
  item 4: one checker does not confirm Step 2. RG21 keeps CONVENTION; its Basis records Step 1 (low watermarks
  are stream items, confirmed by both) as support and Step 2 as the convention's step."
- **Basis:** CONVENTION, decided by the owner, and kept by him on 2026-12-02 (answers recorded ~18:15, Q1) after a
  reclassification as DERIVED, on the ground of RG23, did not hold (Status). No source states the rule of low
  watermarks. Support, not ground: INT p.15 (P1 below). Of the two steps below, step 1 is support, and step 2 is
  the convention's step. Until 2026-12-02 the Basis gave one step and ended: "The source's sentence speaks of data
  events; reading it of low watermarks is the convention's step." What that sentence called the convention's step
  is divided here: reading P1 of low watermarks is step 1, and ordering them across the whole stream is step 2.
  - **Premises, quoted.** (P1) The order: INT p.15, "all streams are in non-decreasing sync time order". (P2) A
    low watermark is an item of a partitioned stream, an event of its own kind, with a timestamp: INT p.5,
    "Punctuations and LowWatermarks are inlined into the databatch using sentinel OtherTime values";
    `XML:CreateLowWatermark`, "Create a low watermark.", "Timestamp of low watermark" and "An event instance";
    `XML:LowWatermark`, "Low watermark event kind". (P3) Scope: INT p.16, "For partitioned streams, punctuations
    apply to a specific partition in the stream, indicated by the key in the punctuation event." and "For
    partitioned streams, Low Watermarks set a lower bound on all partitions in the stream, and any event ingressed
    before that lower bound will be considered out of order. This informs downstream operators, and the query
    consumer, of a global minimum time". The declarations agree: `XML:CreateLowWatermark` takes a time and no
    partition key, where `XML:CreatePunctuation` for a partitioned stream takes a key, "The partition to which the
    event belongs", and a partitioned data event has one, "The partition key value to which this event belongs."
    [XML:PartitionedStreamEvent].
  - **Step 1, support** (RG23's step, taken for low watermarks). "streams" in P1 covers the control items of a
    stream and not only its data events. A low watermark is such an item (P2). So P1 bears on low watermarks, each
    placed by its timestamp. This does not by itself say across which items P1 orders them.
  - **Step 2, the convention's step** (why across the whole stream, when RG23 orders data events and punctuations
    only within a partition). The step's own premise is stated by no source, and that is what makes the step the
    convention's: whatever else P1 orders, it orders the items that mark one and the same time. P3 says which
    partitions each control item concerns; it does not say that P1 orders items by that scope. With the premise,
    the step runs as follows. A partitioned stream has more than one such time: one for each partition, and one
    lower bound for the whole stream (P3). A punctuation marks the time of
    one partition, the one its key names (P3). A data event carries the key of its partition in the same way,
    and it marks that partition's time as a punctuation does (INT p.15, quoted in RG23's Basis: data events
    "serve as implicit punctuations until the sync time of the event"). So P1 orders these among the items of
    that partition at the least, and RG23 claims no more than that. A low watermark marks the lower bound "on all
    partitions in the stream" and carries no partition key (P3). So it is an item of no single partition, and
    the items that mark that bound are the low watermarks of the stream, all of them. On the premise, P1 orders
    the low watermarks among themselves across the whole stream: none is at a timestamp earlier than that of one
    before it.
  - **What step 2 does not give.** It reaches across partitions only for an
    item whose scope is all partitions, and by P3 only a low watermark is such an item. It puts no data event and
    no punctuation into the sequence it orders, since each of those marks the time of its own partition. So it
    gives no order between data events, or between punctuations, of different partitions. That stays `Ingress.md`
    A3: the step neither uses nor excludes either of A3's readings. It gives no order between a low watermark
    and a data event either: that is RG19 and `Ingress.md` R11, which rest on the bound in P3. P1 is not read
    here as putting all the items of a partitioned stream, low watermarks among them, into one order: step 2
    does not need that reading, and this entry does not claim it and does not exclude it.
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261202-1229-a1-a4-comparator.md]` (Comparator). For the reclassification:
  `[withheld: record/RULING-20261202-1632-punct-order.md]` (item 5) and
  `[withheld: record/RULING-20261202-1742-punct-order-answers.md]` (Q3). That it did not hold, and that
  the entry stays a CONVENTION: `[withheld: record/RULING-20261202-1815-pinh-rg21-consequences-m20.md]`
  (Q1). The checks: before the reclassification was written, that the entry could be DERIVED on RG23's ground,
  `[withheld: record/work/confirm-punct-order-20261202.RESULT.md]`; of the reclassification as written,
  `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`.
- **Status:** the rule, as a CONVENTION: confirmed by two reviewing models of one family, not the author's
  (2026-12-02, pin f, two planted
  rounds; records `[withheld: record/work/defcheck-pinf-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-pinf2-20261202.RESULT.md]`); its consequence for `Ingress.md` A5 confirmed
  as derived by both. Folded into `Ingress.md` R11 (one sentence) and its Conventions paragraph on 2026-12-02, and
  pointed to from A5. The reclassification as DERIVED (answers recorded 17:42, Q3) was written on 2026-12-02 and
  checked by the same two reviewing models (record `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`).
  It did not hold. Both confirmed step 1. One confirmed step 2; the other did not, finding that the sources do
  not establish its premise. Both found that step 2, as written, does not imply that data events of different
  partitions are in sync-time order. Both found that a conclusion which the Basis then drew from ING p.4's formula
  for the timestamp of a generated low watermark did not follow: that page computes from the highest time
  ingressed, "before any buffering", and says nothing of delivered order. That conclusion is removed, and the
  formula with it, since nothing else in this entry uses it. The owner kept CONVENTION (2026-12-02, answers
  recorded ~18:15, Q1). The rule did not change at any point. The Basis as rewritten for that ruling: confirmed
  by the same two (2026-12-02, pin h, the second planted round; record
  `[withheld: record/work/defcheck-pinh2-20261202.RESULT.md]`): both found the earlier fault fixed, and the
  entry a CONVENTION as ruled.

## RG22. Under EndOfStream on a partitioned stream, the delivered output shows time at infinity for every partition that has appeared (OnCompletedPolicy A1): a CONVENTION

- **Definition:** `OnCompletedPolicy.md` A1 (`EndOfStream` on a partitioned stream: F2, F5, F6) and R5, which cites
  it; `Ingress.md` R13 and the rows F2, F5 and F6 of its table, where they name A1 as open at completion.
- **Overrides:** A1 is decided for `EndOfStream` on a partitioned stream, this far: the delivered output shows time
  at infinity for every partition that has appeared, by one low watermark (reading (a)), or by a punctuation for
  each such partition (reading (b)), or by both (reading (c)). Which of the three is UNSPECIFIED: each satisfies
  this entry, and it requires none of them over the others. Reading (d), no item at all, is set aside: once at
  least one partition has appeared, it does not satisfy this entry. Three details, each decided (answers recorded
  14:02). Where no partition has appeared, nothing is required: the rule speaks of the partitions that have
  appeared, and none has. A completion item may still be delivered there, and RG18 then gives its time,
  `InfinitySyncTime`. The rule is about the delivered output, whoever supplied the item: a supplied low watermark
  at `InfinitySyncTime` satisfies it, and completion need add nothing further; a supplied punctuation at
  `InfinitySyncTime` does the same for the partition it names; as far as RG11 (in F6, RG17, which extends it)
  reaches, each is still delivered once, as itself. RG11 and RG17 bind only a supplied item that advances time: a
  supplied item at `InfinitySyncTime` that does not advance time (a second low watermark there, for one) stays
  under `Ingress.md` A5, which this entry does not decide. "One" low watermark means at least one: extra
  completion items at `InfinitySyncTime` are allowed and are not a difference. RG11 is unchanged.
  A fourth detail, decided (answer recorded 16:10): a partition has appeared when the delivered output contains a
  data event with its key. A key seen only in a punctuation, or only in data events that ingress did not deliver,
  has not appeared. Completion items at `InfinitySyncTime` for other partitions are allowed and not required, and
  RG18 applies to them. So where the delivered output holds no data event, no partition has appeared and nothing
  is required.
  An item shows time at infinity only if its timestamp is `InfinitySyncTime` (a step, not the
  ruling's words; the readings give that timestamp, and for an item that completion adds RG18 does). Relation to
  RG18: RG18 fixes the time of completion's control items where they are delivered; this entry says that, once a
  partition has appeared, at least one of the three forms must be delivered under `EndOfStream`. RG18 is
  unchanged. Not decided by this entry:
  completion under `Flush` on a partitioned stream (`OnCompletedPolicy.md` A2) and under `None` (its R9); a stream
  that is not partitioned (its R4, A4). A comparison against this convention is a consistency check, not a check
  against a source: a difference against it is reported as "against CONVENTION" and comes to the owner before it
  is counted as a defect.
- **Ruling** (the owner, 2026-12-02, answer recorded 13:47, item 1): "Ruling, a CONVENTION decided by me, by analogy
  with the unpartitioned case (QWG p.29): under EndOfStream on a partitioned stream, the delivered output shows
  time at infinity for every partition that has appeared, by one low watermark, or a punctuation for each such
  partition, or both. Which is UNSPECIFIED. No item at all does not satisfy it." And: "Record that both checkers
  found the sources do not require this; that is why it is a CONVENTION and not DERIVED." And: "A difference
  against it is reported as "against CONVENTION" and comes to me before it is counted as a defect." For the three
  details (the owner, 2026-12-02, answers recorded 14:02, Q1 to Q3). Q1: "RG22, empty input: nothing is required. The
  rule quantifies over partitions that have appeared, and none has. "No item at all does not satisfy it" applies
  only when at least one partition has appeared. A completion item may still be delivered; if one is, RG18
  applies and its time is infinity. Record this as decided, not as open." Q2: "RG22: a supplied low watermark at
  infinity satisfies the rule, and completion need add nothing further. Under RG11 it is still delivered once, as
  itself. The same holds for supplied punctuations at infinity, for the partitions they name." Q3: "RG22: "one"
  means at least one. Extra completion items at infinity are allowed and are not a difference. RG11 is unchanged:
  each supplied item is still delivered once, as itself." For "appeared" (the owner, 2026-12-02, answer recorded
  16:10): "RG22, "appeared": a partition has appeared when the delivered output contains a data event with its
  key. A key seen only in a punctuation, or only in data events that ingress did not deliver, has not appeared."
  And: "Completion items at infinity for other partitions are allowed and not required. RG18 still applies to
  them." And: "Record this as decided, with the ground: RG22 concerns the delivered output, and only a partition
  with delivered data has output to flush."
- **Basis:** CONVENTION, decided by the owner. Both checkers found that the sources do not require this, which is
  why it is a CONVENTION and not DERIVED: `XML:EndOfStream`, "Move time to infinity and flush all output before
  completion.", names no delivered item, and no source says which control item is generated at the completion of
  a partitioned stream, or that one must be (`OnCompletedPolicy.md` A1). Ground: the owner's decision, by analogy
  with the case of a stream that is not partitioned. The analogy, which is not a source for the partitioned case:
  QWG p.29, "Trill actually provides a straightforward way, through OnCompletedPolicy to request the generation of
  an infinite final punctuation upon query completion, shown in Figure 69." QWG says this of a stream that is not
  partitioned, where that punctuation must be delivered (`OnCompletedPolicy.md` R4); it does not speak of a
  partitioned stream. For "appeared": decided by the owner. Ground, as he wrote it: "RG22
  concerns the delivered output, and only a partition with delivered data has output to flush."
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261202-1347-a1-line-formal-pinf-2b.md]` (item 1); for the three details,
  `[withheld: record/RULING-20261202-1402-rg22-details-haskell-go.md]` (Q1 to Q3); for "appeared",
  `[withheld: record/RULING-20261202-1610-rg22-appeared.md]`. The checkers' finding:
  `[withheld: record/work/a1-questions-20261202.RESULT.md]`.
- **Status:** confirmed by two reviewing models of one family, not the author's (2026-12-02, pin g, two planted
  rounds; records `[withheld: record/work/defcheck-ping-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-ping2-20261202.RESULT.md]`); its marked step confirmed by both in both
  rounds. Folded into `OnCompletedPolicy.md` Conventions, R5, Event form, the "empty input"
  and "explicit low watermark" edge cases and A1; into `Ingress.md` Conventions and R13 (its text and the rows F2, F5 and F6 of its
  table); pointed to from `FlushPolicy.md` R5, R7 and D1; and noted in RG18, on 2026-12-02.

## RG23. In a stream, the sync times of its items (data events and punctuations) do not decrease in delivered order (model M6, M17, MA4): DERIVED

- **Definitions:** `_temporal-model.md` M6 (it gives a sync time to data events only, and its order sentence speaks
  of a stream's "events"), M17 (it states a punctuation's promise for later data events) and MA4 (which
  punctuations an operator emits); `Ingress.md` R6 (the order, with its inference stated for data events), R10 (a
  supplied punctuation's place among data events) and A3 (the order of the delivered stream on a partitioned
  stream, as far as one partition goes). Through M6 it reaches each operator definition's rule that its output is
  in non-decreasing sync time order, and through MA4 each one's ambiguity on the punctuations it emits. None of
  the operator definitions is reworded now. Its consequences (below) are written at RG11 and RG17 (the Basis of
  the added clause), `Ingress.md` A5, `OnCompletedPolicy.md` A6, A8 and A9, and `TimelinePolicy.md` A5; MA4
  points to the bound on output punctuations.
- **Decides:** in any stream, the sync times of its items (data events and punctuations) are non-decreasing in
  delivered order. On a partitioned stream this holds within each partition. A punctuation's sync time is its
  timestamp (the Basis quotes QWG p.27, which speaks of punctuations' "sync time"). Equal sync times: the order is
  UNSPECIFIED, as in RG11. UNSPECIFIED here means that this entry does not decide that order, and any other rule
  that does still stands: where another rule orders items of equal sync time (RG10, Ingress A2), that rule stands.
  Scope: this is a condition on a stream, whether delivered by ingress or produced by an operator. It is not a
  condition on the sequence of arrivals supplied to ingress, which may contain an item that does not advance time.
  ("Delivered order", for a stream that an operator produces, is read as the order in which that stream presents
  its items; that reading is a step, not the ruling's words.) MA4 stands: the rule constrains the order of output
  punctuations, hence their timestamps relative to one another, not which timestamps an operator emits. (A bound
  on the timestamp at which an operator may deliver an output punctuation follows from the rule and is given under
  Consequences; below that bound MA4 is unchanged.) Low
  watermarks are not covered by this rule; RG19 and RG21 govern them.
- **Does not decide:** the order across partitions, that is, between items of different partitions of a
  partitioned stream (`Ingress.md` A3); what becomes of a supplied item that does not advance time (`Ingress.md`
  A5): the rule binds what is delivered and is no condition on what is supplied; the order among items of equal
  sync time (model MA5; `Ingress.md` A2); which punctuations an operator emits, how many, and at which timestamps
  (MA4); anything about low watermarks. What follows from the rule for some of these points is under
  Consequences: each consequence narrows a point, and none closes a point whole. One case of
  `OnCompletedPolicy.md` A6 is closed by a consequence (confirmed: Status); A6 stays open in its other case.
  Within that other case, in the compound case (Consequences), a consequence gives a bound and chooses no
  reading; what reading (a) means there is the owner's reading (Ruling, 2026-12-03), not a consequence.
- **Ruling** (the owner, 2026-12-02 16:32, "Punctuation order in the model core: reading (a), with this wording.").
  Item 1: "Rule: in any stream, the sync times of its items (data events and punctuations) are non-decreasing in
  delivered order. On a partitioned stream this holds within each partition. Equal sync times: order UNSPECIFIED,
  as in RG11." Item 2: "Scope: this is a condition on a stream, whether delivered by ingress or produced by an
  operator. It is not a condition on the sequence of arrivals supplied to ingress, which may contain an item that
  does not advance time." Item 3: "MA4 stands. The rule constrains the order of output punctuations, not their
  timestamps." Item 4: "Ground: Internals p.15 ("all streams are in non-decreasing sync time order"), Internals
  p.16 (punctuations are called punctuation events), and QWG p.23. Both checkers confirm, from verified quotes,
  that the step holds: that "events" and "streams" in those passages cover punctuations. If both confirm, record
  it as DERIVED. If either does not, it is a CONVENTION decided by me." Item 5: "Low watermarks are not covered by
  this rule; RG19 and RG21 govern them." And (the owner, 2026-12-02, answers recorded 17:42). Q1, on item 3's wording,
  the option chosen, "Clarify (Recommended)": "Keep your words verbatim in the Ruling, and the entry says: it
  constrains their order, hence their timestamps relative to one another, not which timestamps an operator emits
  (MA4)." Q2, on equal sync times, the option chosen, "Add the sentence": "'Where another rule orders items of
  equal sync time (RG10, Ingress A2), that rule stands.' No change to RG10, RG11 or A2." His note to Q2: "Apply
  the same sentence wherever a 12-02 ruling says equal sync times are UNSPECIFIED (RG11, RG17, RG19): it means
  that rule does not decide the order, and any other rule that does still stands." (By that note the sentence is
  added to RG11, RG17 and RG19, and nothing else in them changes; RG10 and `Ingress.md` A2 are not changed.)
  For the consequences (the owner, 2026-12-02, answers recorded ~18:15). Q2, on five consequences of this rule that
  were not yet written, the option chosen, "Fold all five"; his note: "Fold all five, as marked consequences of
  RG23 (derived, not ruled), each with its step. 1. If a consequence leaves an open point with exactly one
  reading, do not close the point in the fold. Bring it to me: a point that closes by derivation is still one I
  want to see. 2. For RG11 and RG17: the ordering clause's Basis now reads "follows from RG23", replacing the
  CONVENTION basis I gave this morning. Keep the mark that the clause was added by ruling of 2026-12-02, and keep
  item-for-item delivery as a CONVENTION." Q3, asked about M20's gate and output punctuations: "M20 and output
  punctuations: none of (a), (b), (c). The bound follows from RG23. 1. Rule, to be recorded as a consequence of
  RG23 (derived, not ruled) once both checkers confirm the step: an operator may deliver an output punctuation at
  T only if no data event it can still produce, under any continuation of its inputs consistent with the progress
  they have delivered, has a sync time below T. 2. For an operator whose output events never have a sync time
  earlier than the input item that caused them, this gives M20's gate. For an operator that moves sync times, the
  bound moves with them; the author derives it from that operator's definition. 3. MA4 is unchanged below the
  bound: which punctuations an operator emits, and their timestamps, stay open. 4. The author's code stands if it
  matches 1 and 2. Its citation changes from M20 to RG23, and M20's own text is not widened. 5. If either checker
  does not confirm the step, bring it back to me with the objection. Do not fall back to a parameter in the
  meantime."
  After the check of the consequences (the owner, 2026-12-02, answers recorded 18:59); neither checker had confirmed
  the bound as worded at ~18:15 (Status). Q1, on the bound on output punctuations, the option chosen, "Record what
  is derived": "Record the bound per partition (DERIVED from RG23), and M20's gate as a sufficient condition for
  it, necessary only where a lagging input can still produce output below T. The formal author formalises that
  bound for output punctuations, citing RG23, not M20's unconditional gate." His note: "Record that my 18:15
  wording was too wide in two respects, as both checkers found: the bound is per partition, and M20's gate is a
  sufficient condition for it, not the bound itself." Q2, on `OnCompletedPolicy.md` A6, in the case where the
  punctuation at p was delivered before completion's punctuation, the option chosen, "Close that case": "In that
  case only, A6 is decided as reading (b), recorded as a consequence of RG23 (derived, not ruled); where p has not
  been delivered when completion acts, A6 stays open with both readings." His note: "Close A6 in that case as
  reading (b), recorded as a consequence of RG23 (derived, not ruled). State the step in two parts: RG23 excludes
  any time below p; of A6's readings, only (b) then remains. Both checkers confirm that A6's two readings are
  exhaustive for this case. If either finds a third reading the text admits, the case stays open with the bound
  "not below p" recorded."
  On the compound case of `OnCompletedPolicy.md` A6 (the owner, 2026-12-03, answer recorded by 03:42, Q2; the case
  as asked: the data's latest sync time is 2, a punctuation at 4 has been delivered, and a punctuation at 5 is
  still undelivered when completion acts), the option chosen, "4 or 5, derived": "Combine the two: the delivered
  punctuation counts (RG23, reading (b) for it), the undelivered one stays open (A6). Readings become (a) the
  latest delivered sync time, 4; (b) 5." His note: "A6 compound case: option 1, with the labels separated."
  Item 1: "DERIVED from RG23: completion's punctuation is not below the latest delivered sync time, here 4."
  Item 2: "My reading, recorded as such and not as derived: A6's reading (a) means the latest delivered sync
  time. Where no punctuation past the data has been delivered, that is the data's latest sync time, as (a) is
  worded now. Reading (b) is unchanged: the supplied punctuation's time, here 5." Item 3: "A6 stays open between
  (a) and (b). The formal layer carries it as one parameter. The author's code admits both 4 and 5." Item 4:
  "RG11 still requires the supplied punctuation at 5 to be delivered as itself. Say whether the definitions fix
  its place relative to completion's punctuation. If they do not, list that as open; do not decide it in the
  code." (Item 2 is a RULING, the owner's reading; it is not part of what this entry derives. For item 4: the
  definitions fix that place only where completion's punctuation is at an earlier time, and the rest is listed
  as open, in `OnCompletedPolicy.md` A9.)
- **Basis:** DERIVED, under item 4: both checkers confirmed the step.
  - **Premises, quoted.** (P1) INT p.15: "Data events in Trill also serve as implicit punctuations until the sync
    time of the event because of the property that all streams are in non-decreasing sync time order." (P2) QWG
    p.23: "All sync times of all events, after dropping or adjusting, must be non-decreasing." (P3) INT p.16: "For
    partitioned streams, punctuations apply to a specific partition in the stream, indicated by the key in the
    punctuation event."
  - **The step, stated as a step:** "streams" in P1 and "events" in P2 cover punctuations, and not only data
    events. No source says so in those words. What supports it: a punctuation is an event of the stream. ING p.1:
    "a stream is a sequence of stream events: each stream event is either a data value (tagged with timestamps) or
    else a punctuation". QWG p.27: "a new type of non-data event, called a punctuation". P3 calls it "the
    punctuation event". `XML:CreatePunctuation` returns "An event instance". INT p.5 puts it in the batch with the
    data: "Punctuations and LowWatermarks are inlined into the databatch using sentinel OtherTime values". It has
    a sync time: QWG p.27, "punctuations produce output for times prior to their sync time". And the sources place
    it against data by that time: QWG p.27, "any data which follows the punctuation but has a sync time earlier
    than the punctuation’s timestamp is considered out-of-order"; QWG p.28, "a punctuation is received, followed
    by an interval event with the same sync time"; `XML:ToStreamEventObservable`, "Produces events that are sync
    time ordered." With the step, P1 and P2 give the rule for a stream that is not partitioned.
  - **Within each partition.** P3 ties a punctuation to one partition, and ING p.4 says a punctuation moves time
    forward "for a partitioned stream, a specific stream partition". So on a partitioned stream the entry claims
    the order only among the items of one partition. Whether items of different partitions are ordered too is
    `Ingress.md` A3, and the claim within a partition holds under either of A3's readings.
  - **Scope.** P2's "after dropping or adjusting" puts the order on the stream that ingress delivers, not on the
    arrivals supplied to it. P1's "all streams" covers a stream that an operator produces: the same passage (INT
    p.15) goes on to "an operator such as Where that filters out most (or all) events leading to lulls in its
    output stream".
  - **Counterweight, weighed.** TRILL14 p.4: "We support two kinds of messages: data-batch and punctuation", and
    "Events in a batch occur in strictly non-decreasing sync-time order." There the punctuation is a message apart
    from the batch, and the order is stated of the events in a batch; on that page alone the order would not reach
    punctuations. Set against it: INT p.5, quoted above, puts punctuations inside the batch (`Ingress.md` D4
    records that difference between the two documents). And TRILL14's sentence states the order of the events in
    a batch; it does not speak of a punctuation's place in that order, and so does not say that a punctuation may
    stand outside it. The page therefore says less than P1 and P2, and does not contradict them. ("strictly
    non-decreasing" is read as non-decreasing: model MC2.)
- **Consequences (derived, not ruled).** Each follows from the rule above by the step given with it. None is the
  owner's ruling, and none chooses among the readings that an open point keeps. Where a consequence leaves a
  point, or a case of it, with one reading only, the fold does not close it: it is brought to the owner (the
  ruling of ~18:15, Q2, item 1). One case was brought to him so, that of `OnCompletedPolicy.md` A6 below; he
  closed it at 18:59 (Q2), as a consequence and on a condition.
  - **The bound on output punctuations.** The bound is per partition (the owner's answer of 18:59, Q1). On a
    stream that is not partitioned: an operator may deliver an output punctuation at `T` only if no data event it
    can still produce, under any continuation of its inputs consistent with the progress they have delivered, has
    a sync time below `T`. On a partitioned stream: an operator may deliver an output punctuation of a partition
    at `T` only if no data event of that partition that it can still produce, under any such continuation, has a
    sync time below `T`. The wording of ~18:15 (Ruling, Q3, item 1) names no partition and was wider than what
    follows from the rule. The rule gives no bound from the data events of another partition: it does not
    exclude a data event of another partition, delivered after the punctuation, with a sync time below `T`.
    Whether anything else excludes it is the order across partitions, which the rule does not decide
    (`Ingress.md` A3). The step: the stream that an operator produces is under the rule (Scope), on a
    partitioned stream within each partition. So once the operator has delivered a punctuation at `T`, it can
    deliver no data event with a sync time below `T` (on a partitioned stream, none of the punctuation's
    partition): the sync times of its output, or of that partition of it, would decrease. An operator's
    definition states the output for the input it is given (model M22), and the operator does not choose what its
    inputs deliver next. So if, under some continuation of its inputs, its definition has it produce such a data
    event with a sync time below `T`, a punctuation at `T` delivered now would under that continuation be followed
    by that event, against the rule, or the event would be withheld, against the definition. Hence the bound. Two
    readings in it are steps and not the owner's words. A data event that the input delivered so far has already
    caused, and that is not yet delivered itself, counts as one the operator can still produce. A continuation
    "consistent with the progress they have delivered" is one that the order of a stream allows after the items
    each input has delivered (M6, M17 and the rule above).
    M20's gate is a sufficient condition for the bound; it is not the bound itself (the owner's answer of 18:59,
    Q1). The wording of ~18:15 (Ruling, Q3, item 2: "this gives M20's gate") was wider than what follows. The
    gate, taken for an output punctuation at `T`: time has reached `T` on every input, and no data event below `T`
    that is already caused is still undelivered. Its first half is what M20 states for an output event of an
    operator with two inputs ("it does not produce an output event with sync time `t` before time has reached `t`
    on both"). Its second half is not in M20's words: it is the reading above, by which a data event already
    caused counts as one the operator can still produce. Sufficient, for an operator whose output events never
    have a sync time earlier than that of the input item that caused them. The step: an item still to come on an
    input has a sync time not below the time that input has reached (M6, M17), so no data event that such an item
    causes has a sync time below that time. Once time has reached `T` on every input, no data event still to be
    caused has a sync time below `T`; with none below `T` already caused and undelivered, the bound is met. That
    every input has reached `T` is necessary only where a lagging input can still produce output below `T`. The
    step: while an input that has not reached `T` can still cause a data event with a sync time below `T`, the
    bound is not met, so that input must first reach `T`. Where no lagging input can cause such a data event, the
    bound can be met while an input has not reached `T`, and the rule then does not ask that every input has
    reached `T`. M20 states its gate without that condition ("on both"). The consequence does not give that
    unconditional gate for an output punctuation. So the bound for an output punctuation is cited as RG23, not
    as M20's gate, and M20's own text is not widened. M20 is written without mention of partitions. On a
    partitioned stream the gate is taken for the punctuation's partition: "every input has reached `T`" then
    means that no input item still to come that can cause a data event of that partition has a sync time below
    `T`, and which input items those are is derived from the operator's definition. For an operator that moves
    sync times the bound moves with them, and it is derived from that operator's definition; no operator
    definition is reworded now. MA4 is unchanged below the bound: which punctuations an operator emits, and their
    timestamps, stay open.
  - **RG11 and RG17, the clause added on 2026-12-02** (a punctuation of a partition is delivered after every data
    event of that partition with an earlier sync time). The clause follows from the rule; the step is in RG11's
    Basis of the added clause. That each supplied control item that advances time is delivered once, as itself,
    does not follow from the rule, and stays those entries' CONVENTION.
  - **`Ingress.md` A5** (a supplied control item that does not advance time). For a supplied punctuation below
    the sync time of an item already delivered (on a partitioned stream, an item of its partition), the reading
    "delivered as supplied" is excluded; an equal sync time is not excluded; the other readings stay open. The
    step is in A5.
  - **`OnCompletedPolicy.md` A6** (the latest sync time under `Flush`). One case is closed, as reading (b): the
    case where a punctuation at `p`, later than the latest data sync time `d`, has been delivered before
    completion's punctuation. There completion's punctuation is at `p`. This is a consequence of the rule
    (derived, not ruled), recorded so by the owner's answer of 18:59 (Q2). The step, in two parts: the rule
    excludes any time below `p` for completion's punctuation; of A6's readings, only (b) then remains. It is
    written out in A6. CONFIRMED: the closure stood only if both checkers confirmed that A6's two readings
    are exhaustive for this case (the owner's condition of 18:59, Q2). Both confirmed it, so the condition is met
    and the closure stands (Status). Had either found a third reading that the text admits, the case would have
    stayed open, with the bound "not below `p`" recorded; neither found one. Where the punctuation at `p` has not
    been delivered when completion acts, A6 stays open with both readings.
    The compound case (2026-12-03): a punctuation later than every data event has been delivered, at `q > d`,
    and a later one, at `p > q`, has not been delivered when completion acts. A consequence of the rule there
    (derived, not ruled; the owner gives it that label in his answer of 2026-12-03, Q2, item 1): completion's
    punctuation is not below the latest delivered sync time, here `q`. The step: completion's punctuation is an
    item of the delivered stream, so its timestamp is not below the sync time of any item delivered before it.
    It is written out in A6. The consequence chooses neither reading. What reading (a) means in this case is
    not a consequence of the rule, and this heading's label does not cover it: it is the owner's reading
    (Ruling, 2026-12-03, Q2, item 2), by which reading (a) means the latest delivered sync time, here `q`; A6
    records it as his reading. Reading (b) is unchanged, `p`, and A6 stays open between the two.
    Where the punctuation at `p` then stands against completion's punctuation is `OnCompletedPolicy.md` A9. The
    rule fixes it where completion's punctuation is at a time below `p`: the punctuation at `p`, where it is
    delivered, is delivered after completion's punctuation (the step is in A9). Where both are at `p` the rule
    leaves the order UNSPECIFIED (Decides), and A9 lists it as open.
  - **`OnCompletedPolicy.md` A8, reading (b)** (another control item from completion under `Flush`). The reading
    is bounded and not excluded: such a punctuation is delivered with no decrease of sync time, and an equal sync
    time stays possible. The step is in A8.
    A drafting slip in that step, corrected on 2026-12-03 (RG24). This consequence was first written at its
    place by the second fold for pin h, of 2026-12-02 (commit `728937e2e`), which marked this entry's
    consequences where they bear. In A8's step that fold wrote "(on a partitioned stream, any item of its
    partition)". A8 concerns R8's punctuation, and R8 is of a stream that is not partitioned, so the words
    suggested that A8 reaches partitioned streams. It does not (RG24). The words entered A8 with that fold: no
    earlier text of A8 has them. They are recorded here, at the owner's word, as a drafting slip of that fold,
    with the rule he gives: "A fold that records a consequence must not change the scope of the point it
    annotates." The parenthesis in A8 now says that the step is of any item of the stream, and that this
    entry's clause for the partitions of a partitioned stream does not arise there. The consequence itself is
    unchanged.
  - **`TimelinePolicy.md` A5** (the punctuations of `WallClock(interval)`). The readings are bounded together: a
    delivered punctuation stands in the non-decreasing order of the delivered stream. No timestamp, trigger or
    number is selected. The step is in A5.
- **Recorded:** here; the owner's records are `[withheld: record/RULING-20261202-1632-punct-order.md]`
  (items 1 to 5) and `[withheld: record/RULING-20261202-1742-punct-order-answers.md]` (Q1, Q2). The
  checkers' confirmation of the step: `[withheld: record/work/confirm-punct-order-20261202.RESULT.md]`. For
  the consequences, the owner's record is
  `[withheld: record/RULING-20261202-1815-pinh-rg21-consequences-m20.md]` (Q2, Q3); the question that Q3
  answers is in `[withheld: record/work/formal-s1b1-check2-20261202.RESULT.md]`. The check of this entry as
  first written: `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`. The check of the consequences as
  first written: `[withheld: record/work/defcheck-pinh2-20261202.RESULT.md]`. The owner's record of his
  answers to it, on the bound and on `OnCompletedPolicy.md` A6:
  `[withheld: record/RULING-20261202-1859-bound-a6.md]` (Q1, Q2). For the compound case of
  `OnCompletedPolicy.md` A6 (2026-12-03), the owner's record is
  `[withheld: record/RULING-20261203-0342-rg5-refusal-a6-compound.md]` (Q2).
- **Status:** the step (that "events" and "streams" in those passages cover punctuations) confirmed by two
  reviewing models of one family, not the author's (2026-12-02; record
  `[withheld: record/work/confirm-punct-order-20261202.RESULT.md]`). They had TRILL14 p.4 before them as the
  counterweight, and that record says that both judged it does not override the passages of the step. The entry
  as first written was then read by the same two (2026-12-02, one planted round; record
  `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`): both confirmed the step again and found the new
  quotations exact; both found that a sentence in the Basis gave the reviewers' judgment of the counterweight as
  if it were a ground, and it is taken out of the Basis (the source comparison stays there; who judged what is
  here). Five consequences that were then not written were found by both to follow; they are now under
  Consequences. The Consequences as first written were then read by the same two (2026-12-02, a second planted
  round; record `[withheld: record/work/defcheck-pinh2-20261202.RESULT.md]`). Both found this entry's earlier
  fault fixed, and the five consequences marked, each with its step. For the bound on output punctuations the
  owner had asked that both confirm the step; if either did not, it was to go back to him with the objection, with
  no parameter standing in for it meanwhile (~18:15, Q3, item 5). Neither confirmed the bound as worded at ~18:15.
  Both found, independently, that the rule gives the bound only for the data events of the punctuation's partition
  (on a stream that is not partitioned, the whole stream), and that the step shows M20's gate to be sufficient,
  and necessary only where a lagging input can still cause output below `T`. It went back to the owner, who
  answered at 18:59 (Q1): his wording of ~18:15 was too wide in those two respects, and what is derived is
  recorded. The bound on output punctuations: DERIVED, confirmed per partition by both (that record), as recorded
  at 18:59. Both also found the narrowing of `OnCompletedPolicy.md` A6 sound in the case named above, where one
  reading only is left. That case was brought to the owner under Q2, item 1, and he closed it at 18:59 (Q2) as
  reading (b), on the condition that both confirm A6's two readings to be exhaustive for it. The entry as
  rewritten for the answers of 18:59 was then read by the same two (2026-12-02, a third planted round; record
  `[withheld: record/work/defcheck-pinh3-20261202.RESULT.md]`). Both confirmed that A6's two readings are
  exhaustive for that case, and neither found a third reading that the text admits: the condition of 18:59 is
  met. The closure of that case: confirmed by both (that record). The entry's text as it now stands, with the
  Consequences as rewritten for the answers of 18:59: confirmed by two reviewing models of one family, not the
  author's (2026-12-02, pin h, three planted rounds; records
  `[withheld: record/work/defcheck-pinh-20261202.RESULT.md]`,
  `[withheld: record/work/defcheck-pinh2-20261202.RESULT.md]` and
  `[withheld: record/work/defcheck-pinh3-20261202.RESULT.md]`); the third round found no fault in it.
  The text of 2026-12-03 on the compound case of `OnCompletedPolicy.md` A6 (the bound as a consequence; the
  owner's reading of reading (a), kept apart from it; and the consequence written at `OnCompletedPolicy.md` A9):
  confirmed by two reviewing models of one family, not the author's (2026-12-03, pin i, the first planted round;
  record `[withheld: record/work/defcheck-pini-20261203.RESULT.md]`). What is confirmed is the text and its
  steps; the owner's reading stays his reading, and the bound and the consequence at A9 stay derived.
  The record of the drafting slip in A8's step (Consequences), written on 2026-12-03 with RG24: read by both
  checkers, who found it faithful and found no fault in its text; one marked its provenance not evidenced by an
  admitted source (2026-12-03, before pin j; the account follows). That account, given below as not read, was
  read in its turn by the planted delta read of folds 8 to 10 (2026-12-03, both checkers, both controls caught;
  record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in it. One
  checker marked the account not evidenced by the summary that it was given of the check of folds 1 to 7; the
  account was then matched to that check's two full reports, and it holds: a limit of the evidence given, not a
  fault of the text. The record was read by the planted check of folds 1 to 7 (2026-12-03, both checkers, both
  controls caught;
  record `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`). What it found of the record. Both
  checkers found it faithful to the owner's instruction of ~13:12 (RG24, Ruling, item 2). One marked it
  supported. The other marked it not supported, on one count: that the words entered A8 with the fold of
  2026-12-02, at the commit named, and that no earlier text of A8 has them, is reported by the record of the
  fold that wrote this record down, on 2026-12-03, and is not evidenced by an admitted source. That is a limit
  of the evidence that the checkers were given. Neither checker found a fault in the record's text, and the
  record is unchanged. Not read: this addition to the Status, written the same day by a later fold.
  Pointed to from `_temporal-model.md` M6, M17 and MA4, and from `Ingress.md` Conventions, R6, R10 and A3, on
  2026-12-02.

## RG24. OnCompletedPolicy A8 concerns R8's punctuation on a stream that is not partitioned: a RULING on its scope

- **Definition:** `OnCompletedPolicy.md` A8 (under `Flush`, may completion deliver a control item besides R8's
  punctuation?), with the step of RG23's consequence that is written in it.
- **Overrides:** nothing in A8's question or in its readings. The entry fixes how far A8 reaches: it concerns
  R8's punctuation on a stream that is not partitioned (F1, F3, F4), and it does not reach a partitioned stream
  (F2, F5, F6). For `Flush` on a partitioned stream, `Ingress.md` R13 and RG20 govern which control items
  completion may deliver. (RG20 names F2 and F5. R13's table has the rows F2, F5 and F6, and names
  `OnCompletedPolicy.md` A2 as what is open at completion under `Flush`.) R13's table is unchanged: its rows
  F1, F3 and F4 name A8 as open at completion, and its rows F2, F5 and F6 do not. One parenthesis in A8's
  paragraph on RG23 suggested that A8 reaches partitioned streams. It is reworded, and it is recorded as a
  drafting slip of the fold that wrote it (RG23, Consequences, at A8).
- **Ruling** (the owner, 2026-12-03, answer recorded ~13:12, Q1; the question as asked: does `OnCompletedPolicy.md`
  A8 reach F2, F5 and F6?), the option chosen, "No, unpartitioned only (Recommended)": "A8: unpartitioned only."
  Item 1, of the fold: A8 is "to say it concerns R8's punctuation on an unpartitioned stream", and the fold
  "adjusts the RG23 parenthetical so it does not suggest otherwise. R13's table is unchanged." Item 2: "Say
  whether the "on a partitioned stream" wording entered A8 with the 12-02 fold of RG23's consequences. If it
  did, record it as a drafting slip of that fold. A fold that records a consequence must not change the scope
  of the point it annotates." Item 3, of the check of the fold by the two checkers: "If either still holds that
  A8 reaches the partitioned forms on text other than that parenthetical, bring me the text they cite." Item 4:
  "For partitioned Flush, R13 and RG20 govern which control items completion may deliver. No repair to the
  models." (Items 1 and 3 are quoted in part: each names who folds or who checks, and this register does not
  name them. The owner's record has his words whole.)
- **Answer to item 2:** it did. The words "(on a partitioned stream, any item of its partition)" entered A8
  with the second fold for pin h, of 2026-12-02 (commit `728937e2e`), in the paragraph that fold added to A8 for
  RG23's consequence. The slip is recorded at RG23, Consequences, at A8.
- **Basis:** a RULING, the owner's, on the scope of A8. His answer gives no ground. What the definition's own
  text says, given as that and not as his ground: R8 is headed "`Flush` on a stream that is not partitioned (F1,
  F3, F4)", and it sends the two questions to different points: "A partitioned stream: A2. Whether completion
  may deliver another control item at or before that time: A8".
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-1312-u3-a8-a2b-rg22-keys.md]` (Q1).
- **Status:** read by both checkers (written 2026-12-03, before pin j). Folded into `OnCompletedPolicy.md` A8 on
  2026-12-03. Read since, with that text, by the planted check of folds 1 to 7 (2026-12-03, both checkers, both
  controls caught; record `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`). The entry is a ruling
  on scope and has no step for the check to confirm. What the fold of that check's results added to this Status
  the same day was read by the planted delta read of folds 8 to 10 (2026-12-03, both checkers, both controls
  caught; record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in it.
  In the check of folds 1 to 7, one checker marked the provenance that "Answer to item 2" gives not evidenced by
  an admitted source: a limit of the evidence, as at RG23 (Status), not a fault of the text.

## RG25. OnCompletedPolicy A2, reading (b): the kind and the partition of its control item are not said: a RULING on the reading

- **Definition:** `OnCompletedPolicy.md` A2 (`Flush` on a partitioned stream: F2, F5, F6), reading (b).
- **Overrides:** nothing of A2's question: A2 stays open among its readings (a), (b) and (c). The entry says what
  reading (b) covers. Reading (b) is one control item at the latest sync time of the whole input, and its kind
  and partition are not said: the item may be a low watermark, or a punctuation for any partition that has
  appeared. "Appeared" is RG22's sense: the delivered output contains a data event with the partition's key.
  Only that sense is used; RG22 is unchanged and does not reach `Flush`. As it stood, reading (b) read "one
  control item at the latest sync time of the whole input" and said nothing of the item's kind or partition.
  That was an ambiguity in the reading, which a blind derivation exposed: one derivation listed the item more
  narrowly. It is resolved by this fold and is not counted as an error. Not folded into A2: item 2 of the
  answer, which is a rule for the comparison tool and not a reading of A2. It is quoted under Ruling, and it is
  for the tool's own rules to carry. Which time "the latest sync time of the whole input" is, when the input
  supplies control items later than its last data event, is OPEN, like `OnCompletedPolicy.md` A6, under the
  owner's ruling of 2026-12-04 (Ruling); the readings are written in `OnCompletedPolicy.md` A2, under reading
  (b).
- **Ruling** (the owner, 2026-12-03, answer recorded ~13:12, Q2; the question as asked: does A2(b) allow a
  punctuation for any partition that has appeared?), the option chosen, "Any partition (Recommended)": "A2(b):
  any partition that has appeared." Item 1: "The item at the latest sync time of the whole input may be a low
  watermark, or a punctuation for any partition that has appeared (in RG22's sense)."; the fold adds "kind and
  partition not said" to A2(b). Item 2: "A punctuation at that time for a key that has not appeared: the
  comparator reports it as informational, not as allowed and not as a difference." Item 3, of one derivation's
  narrower list: it is recorded "as an ambiguity in A2(b) that the panel exposed, now resolved by the fold. Do
  not count it as a panel error. The scenario is re-derived under the clarified text." (Items 1 and 3 are quoted
  in part, for the reason given in RG24. The owner's record has his words whole.)
  And (the owner, 2026-12-04, answer recorded ~08:50 PST; from the question as asked, of "the latest sync time of
  the whole input": "What is that time when the input also supplies control items later than its last data
  event? Example: data up to 4, a supplied punctuation at 6, a supplied low watermark at 7."), the option
  chosen, "Open, like A6". His note: "Option 3: open, like A6. Fold the ambiguity point into A2(b) with both
  readings. The comparer stays as v5h has it until I rule." Then: "Before it comes back to me, I want three
  things:". Item 1: "Quote QWG's sentence with the sentences around it, and quote my 2026-12-03 restatement of
  A6 reading (a) as folded. My record of that restatement is "the latest delivered sync time". Say what time
  each of the two gives in the example (data to 4, supplied punctuation at 6, supplied low watermark at 7), and
  whether the restatement really matches "data only"." Item 2: "Have both checkers answer, from the definitions
  and RULINGS.md alone: once the supplied low watermark at 7 is delivered, do RG21 and RG23 permit a later
  punctuation at 4, for a key that has appeared and for one that has not? If they do not, say which readings of
  A2(b) survive." Item 3: "Split the example. Give the same answers for a supplied punctuation at 6 with no low
  watermark, and for a low watermark at 7 with no punctuation. A punctuation belongs to one partition and a low
  watermark to the whole stream, so the two may differ." Then: "Standing point, to record now: "informational"
  under A2(b) excuses a punctuation only from A2(b). Any other rule that forbids it, RG23 included, still
  applies." Then: "Findings only, as before: no engine changes, nothing pushed or filed."
  (The record gives the answer as the option's label, then the option's description as the session wrote it in
  the question, then his note, which begins at "Option 3:". Only the note is quoted here as his. The options
  offered were "Data only (Recommended)", "Every supplied item", "Open, like A6" and "Leave it for now".)
  By that answer, which time reading (b) names is OPEN, like `OnCompletedPolicy.md` A6, and the point is written
  in A2, under reading (b), with the two readings that the question named and a third that is the session's
  step (A2 says which). The comparison tool keeps the candidate times it has until he rules: "v5h" is the
  version of the tool in use on 2026-12-04, and by the question as put it "took all three candidates (4, 6,
  7)". The standing point is, like item 2 of the answer of 2026-12-03, a rule for the comparison tool and not a
  reading of A2: it is quoted here, it is not folded into A2, and it is for the tool's own rules to carry.
  Items 1 to 3 decide nothing. They ask for work before the point comes back to him: the session answered item
  1, and both checkers answered items 2 and 3 (Recorded; Status).
- **Basis:** a RULING, the owner's, on what reading (b) covers. No source bears on it: A2 has no source for any
  of its readings (`XML:Flush` and ING p.5 "name no control item", A2).
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-1312-u3-a8-a2b-rg22-keys.md]` (Q2). For the ruling of
  2026-12-04: `[withheld: record/RULING-20261204-0850-a2b-latest-time-open.md]`. The session's note
  on his item 1: `[withheld: record/work/a2b-latest-time-item1-20261204.md]`. The checkers' answers to his
  items 2 and 3, and the session's record of them:
  `[withheld: record/work/a2b-question-20261204.RESULT.md]`.
- **Status:** read by both checkers (written 2026-12-03, before pin j). Folded into `OnCompletedPolicy.md` A2 on
  2026-12-03. Read since, with that text, by the planted check of folds 1 to 7 (2026-12-03, both checkers, both
  controls caught; record `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`). The entry is a ruling
  on a reading and has no step for the check to confirm. What the fold of that check's results added to this
  Status the same day was read by the planted delta read of folds 8 to 10 (2026-12-03, both checkers, both
  controls caught; record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no
  defect in it.
  Changed 2026-12-04, after pin k (`AGREED-ingress-20261203k-2fam`, definitions as of commit `96130c92b`), and
  not part of that pin: the ruling of 2026-12-04 was added under Ruling and under Recorded, and the point it
  opens was folded into `OnCompletedPolicy.md` A2 the same day. Overrides was changed too, by a second fold of
  the same day: the sentence that closes it was added, which says that the time is open and where its readings
  are written. Not read by a checker: neither what was added
  here nor that text of A2. What both checkers did read on 2026-12-04 is the owner's items 2 and 3, as a
  planted question put on the definitions of pin k (both controls caught). Their answers agree in every case,
  and both marked every step of them INFERRED, conditional on delivery. The consequences written in A2 are
  drawn from those answers; the wording of the consequences is the fold's and has not been read. The session's
  note on item 1 is the session's reading and was not checked by a second model.

## RG26. SUPERSEDED IN PART (2026-12-03, by RG28): Sum C3's zero holds where the history is exact; after an inexact history the value is open under A4 (Sum C3, A4, A5): a CONVENTION, its scope restated

- **Superseded in part** by the owner's ruling of 2026-12-03, ~13:52 (RG27, RG28), the same day this entry was
  written. Withdrawn, and not in force: the restated scope of C3, that is, the condition that the history be exact,
  with everything in this entry that rests on it (in Overrides, the first paragraph; in the Ruling, item 1).
  His words: "My 13:30 item 1 is withdrawn", and, of the condition, "superseded by my M9 ruling of 13:52". C3
  now holds for every type and after any history (RG28). Still in force: item 2, the corrected sentence of A4
  and the example with its arithmetic (in Overrides, the second paragraph). Item 3, the question, has been
  answered, and the ruling on the answers is RG27. The entry's text below is kept as it was written, as the
  record; only its Status has a sentence added.
- **Definition:** `Sum.md` convention C3 (the value for a non-empty snapshot whose values are all null: zero),
  A5, which C3 decides, and A4 (inexact types).
- **Overrides:** C3's scope, and one sentence of A4.
  C3 as pinned gave zero with no condition. Restated: C3's zero holds for a non-empty all-null snapshot where
  the history is exact. That is always so for the integer types. For the inexact types (`float`, `double`,
  `Complex`, as A4 names them) it is so while every addition and subtraction so far has been exact. After an
  inexact history C3 does not decide the value: it stays open under A4, between A4's readings. A5's heading
  and A4 say the same.
  A4 as pinned said that its readings (a) and (b) "can differ in the last digits, and after a NaN or an
  infinite value has entered and left". They also differ after ordinary rounding, and A4 now says so. The
  owner's example is recorded in A4, for `double`: 0.1 on `[0, 1)`, 0.2 on `[0, 1)` and null on `[0, 2)`. On
  `[1, 2)` the snapshot is all null, and the running total is 2.7755575615628914e-17. The order of the
  operations is stated there: from a total of zero, add 0.1, add 0.2, subtract 0.1, subtract 0.2 (0.1, then
  0.30000000000000004, then 0.20000000000000004, then 2.7755575615628914e-17). Either order of the two additions
  with either order of the two subtractions gives that total, where the values are subtracted one at a time.
  Where the two leaving values are first added together and their subtotal is subtracted once, the path that
  A4 describes from UDA p.2, the total is 0. Those figures are a calculation in IEEE 754 double arithmetic,
  made at the fold; they are a step, and no source states them.
  Not part of this entry: how the formal layer carries the open value (the ruling's "carried as a relation in
  sumOpen"), and item 3 of the answer, a question put to both checkers with "nothing changed yet".
- **Ruling** (the owner, 2026-12-03, answer recorded ~13:30; the options offered: "Open after inexact
  (Recommended)", "C3 always"): "Sum, C3 and A4: option 1, with the condition restated." Item 1: "C3's zero holds
  for an all-null snapshot where the history is exact: always for integer types, and for inexact types while
  every addition and subtraction so far has been exact. After an inexact history the value stays open under A4,
  carried as a relation in sumOpen. The author changes Sum.hs accordingly." Item 2: "Correct A4's sentence that
  the readings differ "after a NaN or an infinite value has entered and left". They also differ after ordinary
  rounding. Example to record, for double: 0.1 on [0,1), 0.2 on [0,1), null on [0,2). On [1,2) the snapshot is
  all null; the running total is 2.7755575615628914e-17. Both checkers verify the arithmetic." Item 3: "Question
  for both checkers, answered separately, nothing changed yet: does any M rule make an operator's output at
  time t a function of the input snapshot at t alone? If so, say whether A4's running-total reading conflicts
  with it, quoting the rule. Bring me the answers as a question about A4."
- **Basis:** CONVENTION, decided by the owner, as C3 is; the restated scope is his decision. No allowed source
  gives the value (`Sum.md` C3, A5), and none defines the value for the inexact types (`Sum.md` A4).
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261203-1330-sum-c3-a4.md]`
  (items 1 and 2). The calculation: `[withheld: record/work/fold-pin-j-20261203-arith.py]`.
- **Status:** read by both checkers (written 2026-12-03, before pin j); the arithmetic, which both checkers
  were to verify (item 2), was recalculated by both, who found the figures to agree, as said below. What is
  given below as not read, the addition to this Status, was read by the planted delta read of folds 8 to 10
  (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in it. One checker
  marked the recalculation not evidenced by the summary that it was given of the check of folds 1 to 7; it was
  then matched to that check's two full reports, and it holds: a limit of the evidence given, not a fault of
  the text. Folded into `Sum.md` C3, A4 and A5 on 2026-12-03.
  SUPERSEDED IN PART on 2026-12-03 (~13:52; RG28): the condition on C3 was taken out of `Sum.md` C3, A5 and A4
  again by the fold that wrote RG27 to RG29. The corrected sentence and the example stay in A4.
  Read since, with `Sum.md` A4, by the planted check of folds 1 to 7 (2026-12-03, both checkers, both controls
  caught; record `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`). The entry has no step. The
  arithmetic of the example (item 2): both checkers recalculated it, under the assumption that A4 states for
  `double`, and found the figures to agree. Not read: this addition to the Status, written the same day by the
  fold of that check's results.

## RG27. A running-total reading is set aside wherever it makes an aggregate's value depend on values that have left (Sum A4, reading (b); Average A5): DERIVED from M9

- **Definitions:** `Sum.md` A4 (inexact types), reading (b), with its further path; `Average.md` A5 (inexact
  accumulators), which reads "As `Sum.md` A4". No other definition leaves a running-total reading open for an
  inexact type: `Aggregate.md`, `Count.md`, `Min.md`, `Max.md`, `TopK.md`, `PercentileContinuous.md`,
  `PercentileDiscrete.md`, `GroupApply.md` and `Pivot.md` were read for one, and none is changed. (`Aggregate.md`
  A5 is of a user-defined aggregate whose own expressions do not make its result a function of the snapshot.
  That file states no rule for such an aggregate, and it holds no reading of a built-in aggregate open.)
- **Decides:** `Sum.md` A4's reading (b), the running total after every addition and subtraction so far, is set
  aside wherever it makes the value depend on values that have left. It stays in A4, marked as set aside.
  `Average.md` A5 has the same treatment for the sum that the mean is formed from. What is set aside is the
  dependence, not the keeping of a running total: a running total whose value at every `t` is a function of the
  snapshot at `t` alone is untouched. Covered by it: rounding left behind by values that have left, the residue of
  the owner's example included; reading (b)'s further path (leaving values added into a temporary total that is
  subtracted once), wherever that path makes the value depend on values that have left; and the total after a NaN
  or an infinite value has entered and left.
- **Does not decide:** the order in which reading (a) adds a snapshot's own values, which no source gives and which
  stays open in A4; `Sum.md` A3 and `Average.md` A4 (RG29); the wording of R1 and R7 in either definition, which is
  unchanged. Not folded: item 3 of the answer, a rule of comparison for inexact aggregates that is still to be
  proposed to the owner. It is quoted under Ruling, it is no reading of A4, and it is for the comparison tool's own
  rules to carry once he has ruled. (He ruled on the proposed rule at ~14:05 the same day; RG30 cites it.)
- **Basis:** DERIVED from M9. The ground, each quoted from its file. `_temporal-model.md` M9: "For a relational
  operator `O`, the output snapshot at `t` equals `O` applied to the input snapshots at `t`, for every `t`."
  `_temporal-model.md` M10: "The operators that follow M9 are selection, projection, join, union, difference,
  grouping and aggregates." `XML:Sum`, of each overload: "using snapshot semantics" (for instance "Computes a
  time-sensitive sum aggregate over nullable doubles using snapshot semantics."); `XML:Average` likewise ("Computes
  a time-sensitive average aggregate over doubles using snapshot semantics."). The step: by those passages the
  output for a key at `t` is the aggregate applied to the key's snapshot at `t`, so two inputs that have the same
  snapshot at `t` have the same output at `t`. A value that has left is not in the snapshot. Where reading (b)
  makes the value at `t` depend on one, two inputs with the same snapshot at `t` (one in which that value entered
  and left, one in which it never entered) have different values at `t` under (b). M9 gives them the same output,
  so (b) cannot hold there. No other premise is used. The owner's example is the instance written in A4: with 0.1
  on `[0, 1)`, 0.2 on `[0, 1)` and null on `[0, 2)`, reading (b) with one value subtracted at a time gives
  2.7755575615628914e-17 on `[1, 2)`; the input that holds only the null event has the same snapshot there and,
  under (b), the zero it started from. That figure assumes that `double` arithmetic is IEEE 754 binary64, rounding
  to the nearest value, as A4 now says where it gives the example. It is an assumption of the example, not a fact
  from an admitted source: none gives the arithmetic of `double`. The step does not use the figure.
- **Ruling** (the owner, 2026-12-03, answer recorded ~13:52, Q1; the question as asked: "How should A4 stand against
  M9?"; the options offered: "M9 governs (Recommended)", "A4 stays open"): "A4 against M9: M9 governs." Item 1:
  "A4's reading (b) is set aside wherever it makes the value depend on values that have left. It stays in A4,
  marked as set aside, with the checkers' quotes of M9, M10 and XML:Sum as the ground. Record this as DERIVED from
  M9." Item 2 is quoted at RG28. Item 3: "Before the comparator changes, bring me a proposed comparison rule for
  inexact aggregates under M9. It should separate: - a result that is the snapshot's values added in some order,
  or within a stated rounding bound of that: no difference; - a residue beyond the bound, or a NaN or infinity
  where every ordering of the snapshot gives a finite value: a finding against M9. Say what bound you propose and
  why. Until I rule, such cases are reported as informational." Item 4: "List every other aggregate whose
  definition leaves a running-total reading open (Average and any others over inexact types). Apply the same
  treatment to them in the same fold, and tell me which they were." And: "Findings only, as before: no engine
  changes, nothing pushed or filed."
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261203-1352-a4-m9-c3-a3.md]`
  (Q1). The calculations: `[withheld: record/work/fold-pin-j-20261203-arith.py]` and
  `[withheld: record/work/fold-pin-j2-20261203-arith.py]`.
- **Status:** the step from M9 confirmed by both checkers, DERIVED, as said below (written 2026-12-03, before
  pin j). What is given below as not read, the change to this Status, was read by the planted delta read of
  folds 8 to 10 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in it. One checker
  marked that confirmation not evidenced by the summary that it was given of the check of folds 1 to 7; it was
  then matched to that check's two full reports, and it holds: a limit of the evidence given, not a fault of
  the text. The owner's question of ~13:30 (RG26, item 3)
  was answered by each of two reviewing models separately, and each named M9 and found that reading (b) conflicts
  with it; their reports are named in the owner's record. Folded into `Sum.md` A4 and `Average.md` A5 on
  2026-12-03. This entry's text and its step were read since, with that text, by the planted check of folds 1 to
  7 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`). The step from M9: confirmed by both checkers,
  each of whom found that it follows from M9; DERIVED. Not read: this change to the Status, written the same day
  by the fold of that check's results.

## RG28. Sum C3's zero holds for every non-empty all-null snapshot, for every type and after any history (Sum C3, A5, A4): a CONVENTION; RG26's condition withdrawn

- **Definition:** `Sum.md` convention C3, A5 (which C3 decides), and A4's paragraph on the all-null snapshot.
- **Overrides:** RG26's restated scope of C3, which is withdrawn. C3: a non-empty snapshot whose values are all
  null outputs zero, for every type and after any history. No type is listed apart, `decimal` included. Taken out
  of `Sum.md`: the condition "where the history is exact" in C3's heading and text and in A5's heading and text,
  and A4's paragraph that left the value open after an inexact history. C3 and A5 read as they did before RG26,
  with the words "for every type and after any history" added. Not his ground, but how this stands with the rest
  of `Sum.md`: zero for an all-null snapshot is a value fixed by the snapshot alone; the residue of A4's example
  is what reading (b) would give, and RG27 sets it aside; and the sum of an all-null snapshot is a sum over no
  values, so A3, which is now of a snapshot whose own sum is out of range (RG29), does not arise for it. Not part
  of this entry: what the formal layer carries (the ruling's sentences on `Sum.hs`).
- **Ruling** (the owner, 2026-12-03, answers recorded ~13:52). Q1, item 2: "C3's zero holds for every all-null
  snapshot. My 13:30 item 1 is withdrawn: Sum.hs does not carry that case as an open relation. If the author has
  already changed it, the change is reverted." Q2 (the question as asked: "Should C3's condition be stated by
  operation rather than by type?"; the options offered: "By operation (Recommended)", "As folded"): "C3's
  condition: superseded by my M9 ruling of 13:52. Neither option." Item 1: "C3: a non-empty snapshot whose values
  are all null outputs zero, for every type and after any history. Remove the exactness condition from the fold.
  Decimal needs no separate listing." Item 5: "Fold 1 to 3 together with the A4 changes, in one pass." (Items 2
  to 4 are quoted at RG29.)
- **Basis:** CONVENTION, decided by the owner, as C3 is. No allowed source gives the value (`Sum.md` C3, A5).
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261203-1352-a4-m9-c3-a3.md]`
  (Q1, item 2; Q2, item 1).
- **Status:** read by both checkers (written 2026-12-03, before pin j). Folded into `Sum.md` C3, A5 and A4 on
  2026-12-03. Read since, with that text, by the planted check of folds 1 to 7 (2026-12-03, both checkers, both
  controls caught; record `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`). The entry is a
  convention and has no step for the check to confirm. What the fold of that check's results added to this
  Status the same day was read by the planted delta read of folds 8 to 10 (2026-12-03, both checkers, both
  controls caught; record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no
  defect in it.

## RG29. Sum A3, in two parts on two grounds: for the integer types it is open only for a snapshot whose exact sum is out of range, and a wrapping reading does not conflict with M9 (Sum A3; Average A4): part 1 (history) DERIVED from M9; part 2 (partial sums), which governs the integer types only (RG30), a CONVENTION

- **Definitions:** `Sum.md` A3 (overflow), in its second question: "a running value may leave the range while the
  snapshot's own sum is within it". `Average.md` A4 (overflow), which reads "as `Sum.md` A3, including a running
  sum that leaves the range while the snapshot's sum is in it". `Count.md` A5 is not changed: it is already
  stated of a snapshot that "holds more events than a `ulong` can count", and it leaves no reading open for a
  snapshot whose own count is within the range.
- **Decides:** A3 stays open only for a snapshot whose exact sum is out of the range. (Since the owner's ~15:05
  answer that holds as written for the integer types, which part 2 governs; for the other four types see RG30,
  Decides, item 4. The sentence is item 4 of his ~14:30 answer. By his 15:54 answer (RG31) it was worded for
  every type and holds for the integer types only.) The exact sum of a snapshot is the sum of its values as
  numbers, one number whatever the order of adding. Within that, two parts stand, on separate grounds.
  Part 1, history: every reading under which a running value that has left the range changes the output for the
  same snapshot is set aside, as conflicting with M9. A running value is a value of the running sum that A3
  describes, to which a value is added when its event enters and from which it is subtracted when its event
  leaves. Part 1 is of every type.
  Part 2, partial sums, governs the integer types only (the owner's ~15:05 answer, item 1; RG30 lists the
  types). For those types, every reading under which a partial sum of the snapshot's own values stays at the
  limit or raises an error, while the snapshot's exact sum is within the range, is set aside. Where, for one of
  those types, the exact sum of the snapshot's values is representable in the type, the output is that value.
  `Average.md` A4 has the same two parts, for its sum and for its count, and stays open only for a snapshot whose
  own exact sum, or whose own count, is out of its range. For its sum, part 2 governs the integer accumulators
  only (`long`, `ulong` and `BigInteger`; RG30, and for `BigInteger` the owner's 15:54 answer, RG31). For the
  count part 2 says only that the count is the
  number of the snapshot's values where that number is within the count's range: a count of a snapshot's own
  values passes through no greater number.
  A wrapping reading is set aside by neither part (the arithmetic fact, below).
- **Does not decide:** which of A3's readings (a) to (d) holds for a snapshot whose exact sum is out of the range;
  whether `BigInteger` has a range (an admitted excerpt has spoken of it since; RG31 quotes it, with what
  follows); the value of a non-empty snapshot whose values are all null, which is C3's
  (RG28); anything of part 2 for `float`, `double`, `Complex` and `decimal`, which it does not govern (RG30;
  `Sum.md` A4); for `Average.md`, how the quotient is formed (its A3); the wording of R1, which is unchanged.
  Answered by the owner on 2026-12-03 (~15:05; RG30), and closed: the case that this entry first recorded as
  "Not folded, and to be put to the owner". The case was this. For `float`, `double` and `Complex`, a snapshot
  whose exact sum is representable in the type while a partial sum of its own values is rounded, or becomes
  infinite under A3's reading (d). The sentence of part 2, read by its words, gave the exact sum there. `Sum.md`
  A4's reading (a), which stands (RG27), gives "the snapshot's values added in some order", and that can be
  another value. An instance for `double`, under the assumption of IEEE 754 binary64 arithmetic that A4's example
  states: the snapshot 0.1, 0.2 and `-0.1` has the exact sum 0.2; added in that order its values give
  0.20000000000000004, and in the order 0.1, `-0.1`, 0.2 they give 0.2. The ~14:30 answer names partial sums
  that "saturate or raise" and no reading of A4. His answer of ~15:05: "A3 part 2 and the inexact types: not as
  either option." Item 1: "Part 2 governs the integer types only. Their additions are exact unless they
  overflow." Item 2: "Float, double and Complex: A4's reading (a) stands, and the 14:05 comparison rule applies,
  including for snapshots holding a NaN or an infinity." Item 5: "Fold 1 to 3 in one pass and close RG29's open
  case with it." So in that case reading (a) governs, and the sentence of part 2 is of the integer types only.
  The whole answer, and what was folded for it, are at RG30.
- **Basis, part 1:** DERIVED from M9, on the ground quoted in RG27 (M9, M10, and "using snapshot semantics" in
  `XML:Sum` and `XML:Average`). The step, as A3 writes it: by that ground two inputs that have the same snapshot
  for a key at `t` have the same output for it at `t`. Which values the running sum has taken before `t` is fixed
  by the key's history, that is, by the events that have left and by the order in which events entered and left,
  and the snapshot at `t` holds none of that. A reading of the kind set aside gives, for one snapshot, one output
  after one history and a different output after another. M9 gives one output. The step is of a reading that does
  give two outputs for one snapshot; it does not say that every reading which limits the running value does. The
  instance in A3, for `sbyte`: 100 on `[0, 1)`, 100 on `[0, 1)` and 1 on `[0, 2)`, against 1 on `[0, 2)` alone. On
  `[1, 2)` both snapshots are the one value 1. Staying at the limit, applied to the running value with one value
  subtracted at a time, gives `-73` for the first input (100, 127, 127, 27, `-73`) and 1 for the second. A second
  instance there has no value that leaves: 100, 100 and `-100` entering one at a time give 100, 127 and 27 in that
  order, and 100, 0 and 100 in the order 100, `-100`, 100. The `sbyte` figures here and below take the range of
  `sbyte` to be `-128` to 127. That is an assumption of the instances, not a fact from an admitted source: none
  gives it.
- **Basis, part 2:** not M9. Part 2 is a CONVENTION decided by the owner, by item 2 of his ~14:30 answer: "Both
  checkers confirm this step separately. If either does not, it is a CONVENTION decided by me." One checker
  confirmed the step that follows on its stated premise, and the other refused it (Status). So part 2 is not
  labelled DERIVED. The ground that the owner named for it, and that the step sets out, is the mathematical
  definition of a sum, with `XML:Sum`. The rule of part 2 is unchanged.
  Why it needs a ground of its own: a reading can compute its value from the snapshot alone and still not give
  the exact sum. For `sbyte`, the snapshot 100, 100 and `-100`, added in a fixed order, the largest first, with
  partial sums that stay at the limit, gives 100, 127 and then 27. That is a function of the snapshot alone, so M9
  does not exclude it, and part 1 does not reach it; the exact sum is 100. With partial sums that raise an error
  the same order raises one at 200.
  The step, as A3 writes it. `XML:Sum` says what the operator computes, "Computes a time-sensitive sum aggregate
  over ints using snapshot semantics.", and what it returns, "A stream of data whose payloads have been summed
  acccording to snapshot semanics." So the value output for a key at `t` is the sum of the values of its snapshot
  at `t` (`Sum.md` R1). `XML:Sum` does not say what a sum is, and the step takes the word in its mathematical
  definition: the sum of finitely many numbers is the one number that adding them gives, the same in whatever
  order and grouping they are added, since the addition of numbers is associative and commutative. The definition
  has no partial sum in it, and no limit on one. So where that number is a value of the type, the sum that
  `XML:Sum` names is that value, and the output is that value; a reading that gives such a snapshot another value,
  or an error and no value, does not give its sum. That the sum is taken over the snapshot's values is R1's, from
  "using snapshot semantics"; what this step adds, that the sum is the exact one, does not come from M9. Its one
  premise that no source states is that the word "sum" in `XML:Sum` has its mathematical definition. For
  `Average.md` A4 the step has one premise more, which is `Average.md` R1's: that the
  average is the sum divided by the count. `XML:Average` names an average and no sum. Since the owner's 15:54
  answer (RG31) R1 gives that premise a ground of its own, the mathematical definition of a mean, with
  `XML:Average`. The step of that ground is confirmed by both checkers (RG31, Status), and R1's inference from
  the accumulator, on which the premise first stood, is kept as support only. Part 2 of `Average.md` A4 rests on
  part 2 here, and is a CONVENTION likewise.
  The step is written of any type and is left as it was. By the owner's ~15:05 answer, item 1, its conclusion is
  applied to the integer types only (RG30).
- **The arithmetic fact** (item 4 of the ~13:52 answer; a step, whose confirmation is under Status): under
  wrap-around addition the running total equals the wrapped sum of the current snapshot. For an integer type of
  `n` bits, wrap-around addition and subtraction are addition and subtraction modulo `2^n`. Addition modulo
  `2^n` is a group operation (associative and commutative, every value having an inverse), so subtracting a
  value that was added restores the total, whatever was added or subtracted in between and in whatever order.
  Every value subtracted was added earlier, an event that leaves being one that entered. So the running total at
  `t` is the initial total plus the sum, modulo `2^n`, of the values of the events alive at `t`; from a total of
  zero that is the wrapped sum of the snapshot. It is a function of the snapshot alone, so a wrapping reading
  does not conflict with M9. The same holds where leaving values are first added into a temporary total, wrapping
  too, that is subtracted once. Premises: the type's wrap-around is reduction modulo `2^n`; the initial total is
  the same in every history; and the value subtracted for an event is the value that was added for it (`Sum.md`
  A8). In the first `sbyte` instance of part 1 wrapping gives 100, `-56`, `-55`, 101 and then 1. The fact holds
  also of the
  partial sums of a snapshot's own values, a history in which nothing leaves: added with wrap-around in any order
  they end at the wrapped sum of the snapshot, which is its exact sum where that is within the range. So part 2
  does not set a wrapping reading aside. In part 2's instance, the largest first, wrapping gives 100, `-56` and
  then 100.
- **Ruling** (the owner, 2026-12-03, answer recorded ~13:52, Q2). Item 2: "A3, by the same ground as A4: readings
  under which a running value leaving the range changes the output while the snapshot's own sum is within range
  are set aside, as conflicting with M9. Record it as DERIVED from M9 once both checkers confirm the step." Item
  3: "A3 stays open only for a snapshot whose own sum is out of range." Item 4: "Both checkers confirm one
  arithmetic fact for the record: under wrap-around addition the running total equals the wrapped sum of the
  current snapshot, so a wrapping reading does not conflict with M9." (The head of the answer and items 1 and 5
  are quoted at RG28.)
  Then (the owner, 2026-12-03, answer recorded ~14:30; the options offered: "Item 3 as a ruling (Recommended)", "Only
  what M9 excludes"): "Sum A3, and Average with it: both parts stand, on separate grounds." Item 1: "History: as
  both checkers confirmed, a reading where a running value that left the range changes the output for the same
  snapshot is set aside. DERIVED from M9." Item 2: "Partial sums: a reading where partial sums of the snapshot's
  own values saturate or raise while the snapshot's sum is within range is set aside. Ground: the mathematical
  definition of a sum, which is the NUMERIC class's oracle, with XML:Sum. Where the exact sum of the snapshot's
  values is representable in the type, the output is that value. Both checkers confirm this step separately. If
  either does not, it is a CONVENTION decided by me." Item 3: "Record that my 13:55 item 2 attributed part 2 to M9
  and that both checkers correctly refused it, with their counterexample." Item 4: "A3 stays open only for a
  snapshot whose exact sum is out of range." Item 5: "Average: the same for its sum and its count." (His "13:55
  item 2" is item 2 of the ~13:52 answer, quoted above.) Where the two answers differ, the later governs: part 2
  no longer rests on M9, and "own sum" is now "exact sum".
  Then (the owner, 2026-12-03, answer recorded ~15:05), item 1, which limits part 2: "Part 2 governs the integer
  types only. Their additions are exact unless they overflow." The answer is quoted whole at RG30, with its
  record.
  Then (the owner, 2026-12-03, answer recorded 15:54, Q1), of item 4 of the ~14:30 answer: "Confirmed. Record it as a
  consequence of my 15:05 item 1 (derived, not ruled), and note that my 14:30 item 4 was worded for every type
  and holds for the integer types only." The "it" is the consequence of RG30, Decides, item 4. The answer is
  quoted whole at RG31, with its record.
- **Recorded:** here; the owner's records are `[withheld: record/RULING-20261203-1352-a4-m9-c3-a3.md]`
  (Q2, items 2 to 4) and `[withheld: record/RULING-20261203-1430-sum-a3-two-grounds.md]`. The
  calculations: `[withheld: record/work/fold-pin-j2-20261203-arith.py]` and
  `[withheld: record/work/fold-pin-j3-20261203-arith.py]`.
  Recorded by the owner's direction (item 3 of the ~14:30 answer). His ~13:52 answer, Q2 item 2, attributed part
  2 to M9: it set the readings aside "as conflicting with M9", and with item 3 this entry and `Sum.md` A3, as
  first folded that day, drew from M9 that a snapshot whose own sum is within the range outputs that sum. Both
  checkers, each reading that text separately on 2026-12-03, refused the attribution, with the same
  counterexample: for `sbyte`, the snapshot 100, 100 and `-100` recomputed in a fixed order with partial sums
  that stay at the limit gives 100, 127 and 27, a function of the snapshot alone, which M9 allows, and not the
  sum, 100, which is within the range. The owner then gave part 2 a ground of its own, the mathematical
  definition of a sum, with `XML:Sum` (the ~14:30 answer, item 2).
- **Status:** read as an entry by both checkers, with what they found given below by step: the step of part 1
  confirmed by both, DERIVED from M9; the arithmetic fact confirmed by both; the step of part 2 confirmed by one
  and refused by the other, so that part 2 is a CONVENTION decided by the owner (written 2026-12-03, before pin
  j; rewritten the same day for the ~14:30 answer). What is given below as not read, here and in `Sum.md` A3 and
  `Average.md` A4, was read by the planted delta read of folds 8 to 10 (2026-12-03, both checkers, both controls
  caught; record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in it.
  One checker marked the recalculation of the `sbyte` figures not evidenced by the summary that it was given of
  the check of folds 1 to 7; it was then matched to that check's two full reports, and it holds: a limit of the
  evidence given, not a fault of the text. What the delta read noted of `PROCESS.md` is at RG34, Status.
  Part 1: DERIVED from M9. On 2026-12-03 both checkers, each reading the
  entry as first written, confirmed its step for a reading that gives one snapshot different outputs after
  different histories, and both confirmed the arithmetic fact under its stated premises; their reports are named
  in the owner's record of ~14:30. Part 1 is restated here in the words of that answer. Folded into `Sum.md` A3
  and `Average.md` A4 on 2026-12-03. Part 2 was limited to the integer types by the owner's ~15:05 answer
  (RG30). The limit was written into this entry's heading, Decides, Does not decide and Basis, part 2, and folded
  into `Sum.md` A3 and `Average.md` A4, the same day. For the owner's 15:54 answer (RG31) notes were added the
  same day to Decides, Does not decide, Basis, part 2, and Ruling.
  All of that was read since by the planted check of folds 1 to 7 (2026-12-03, both checkers, both controls
  caught; record `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`). What it found, by step.
  Part 1, as now worded: its step confirmed by both checkers; DERIVED from M9.
  The arithmetic fact, with its extension to the partial sums of a snapshot's own values: confirmed by both
  checkers, under its stated premises. Both recalculated the `sbyte` figures and found them to agree.
  Part 2: a CONVENTION decided by the owner, by his word "Both checkers confirm this step separately. If either
  does not, it is a CONVENTION decided by me." One checker confirmed the step on its stated premise, that the
  word "sum" in `XML:Sum` has its mathematical definition. The other refused it: that the word fixes the output
  where a partial sum overflows while the exact sum is representable is a semantic premise added to the sources,
  and none of them states it. The rule of part 2 is unchanged. Part 2 of `Average.md` A4, which rests on it, is a
  CONVENTION likewise.
  Not read: the wording written the same day by the fold of that check's results. Here that is the end of the
  heading, the opening of Basis, part 2, with its sentences on `Average.md` A4, and this Status; in `Sum.md` A3
  and `Average.md` A4, the sentences that give part 2 its label.
  How a result against part 2 is reported (the owner's answer of ~20:06 the same day; RG34): an engine result
  that departs from part 2, in `Sum.md` A3 or in `Average.md` A4, is reported as "against CONVENTION" and goes to
  the owner before it is counted as a defect. Folded into both points the same day. Not read: those sentences,
  and this note.

## RG30. Part 2 of RG29 governs the integer types only; for `float`, `double` and `Complex` Sum A4's reading (a) stands as written; `decimal` is not assumed exact and follows reading (a) with the owner's sufficient test (Sum A3, A4; Average A4, A5): a RULING; whether `decimal` addition rounds or raises is NOT ESTABLISHED

- **Definitions:** `Sum.md` A3 (part 2, and "What this leaves") and A4 (from "Reading (a) and the exact sum" to
  the end of the point); `Average.md` A4 (part 2) and A5 (from "The reading that stands and the exact sum" to the
  end of the point). The entry answers the case that RG29 first recorded as "Not folded, and to be put to the
  owner", and RG29 now records it as closed.
- **Decides:**
  1. Part 2 of RG29 governs the integer types only. In `Sum.md` those are `sbyte`, `byte`, `short`, `ushort`,
     `int`, `uint`, `long`, `ulong` and `BigInteger`: the 13 types of its Signature less `float`, `double`,
     `decimal` and `Complex`. In `Average.md`, for the sum, they are the accumulators `long`, `ulong` and
     `BigInteger`; the count stays as RG29 has it. `BigInteger` is named in neither answer. It was first put
     with the integer types by the fold, because items 2 and 3 of the ~15:05 answer name the four types that are
     taken out, and it is not one of them, and because `Average.md` R1 already lists it as an integer
     accumulator. Since the owner's 15:54 answer it is an integer type under part 2 by his ruling (RG31). Part 1
     of RG29 is not touched: it stands for every type.
  2. For `float`, `double` and `Complex`, `Sum.md` A4's reading (a) stands as written: the value is the snapshot's
     values added in some order. That is so also where a partial sum of the snapshot's own values is rounded, or
     becomes infinite under A3's reading (d), while the exact sum is representable in the type, and also for a
     snapshot that holds a NaN or an infinite value. A result for these types is compared under the owner's
     comparison rule for inexact aggregates (his ~14:05 answer, cited under Ruling). The definitions cite that
     rule; they do not restate its bound or its cases.
  3. `decimal` is not assumed exact, and part 2 does not govern it. The definitions state the fact: whether
     `decimal` addition rounds or raises when a result is in range but not representable is NOT ESTABLISHED from
     the admitted sources. `decimal` follows reading (a), with the owner's sufficient test, which `Sum.md` A4
     quotes in his words. Outside the test a result that differs from the exact sum is informational.
  4. A consequence, written into "What this leaves" of `Sum.md` A3. For the four types that it does not govern,
     part 2 sets no reading aside, so what a partial sum of a snapshot's own values does when it leaves the
     range is A3's first question for them. Item 4 of the ~14:30 answer (RG29), "A3 stays open only for a
     snapshot whose exact sum is out of range.", so holds as written for the integer types only. The fold drew
     this from item 1 of the ~15:05 answer, which does not state it. It is a consequence of that item and not a
     ruling: DERIVED from it, by a step that both checkers confirmed (Basis, item 4, below; Status). The owner
     confirmed it as such
     on 2026-12-03 (15:54; RG31), so it is no longer his to confirm. By the same answer his item 4 of ~14:30 was
     worded for every type and holds for the integer types only.
  `Average.md` A4 and A5 have the same, for the sum that the mean is formed from.
- **Does not decide:** the order in which reading (a) adds a snapshot's values, which no source gives; which of
  A3's readings holds where a sum, or a partial sum in the four types of item 4, leaves the range; whether
  `decimal` addition rounds, which stays NOT ESTABLISHED; whether the average is the sum divided by the count,
  which is `Average.md` R1's (since the owner's 15:54 answer on a ground of its own, the mathematical definition
  of a mean, with `XML:Average`, its step confirmed by both checkers: RG31), and so what any of this gives for a
  mean; how
  a quotient is formed
  (`Average.md` A3); the wording of R1 and R7 in either definition, which is unchanged. Not folded, because they
  are not readings of a definition: the comparison rule itself, which is the comparison tool's to carry, with the
  checks of its bound, its controls and its review before first use (items 4, 5 and 7 of the ~14:05 answer); and
  the two notes for KNOWN-LIMITS (item 6 of the ~14:05 answer; item 2 of the 15:34 answer). Item 4 of the ~15:05
  answer, the correction of the proposed rule's sentence on `decimal`, is made in the proposal file by a note
  dated ~15:10; no definition carried that sentence.
- **Basis, items 1 and 2:** a RULING, the owner's. For item 1 he gives one reason, "Their additions are exact
  unless they overflow." No admitted source gives the arithmetic of the integer types, and no step of the
  definitions rests on that sentence. Nothing in items 1 to 3 of Decides is DERIVED.
- **Basis, item 4 of Decides:** a consequence, not a ruling: DERIVED from item 1 of the ~15:05 answer, by a step
  that both checkers confirmed on 2026-12-03 (Status). The owner's 15:54 answer (RG31) gives it that standing.
  The step, as "What this leaves" of
  `Sum.md` A3 writes it. Part 1 of RG29 sets aside readings of a running value only: a reading that computes its
  value from the snapshot alone is not reached by it (RG29, Basis, part 2). Part 2 is the part that sets aside
  readings of a partial sum of a snapshot's own values, and by item 1 it does not govern `float`, `double`,
  `Complex` and `decimal`. So for those types no reading of such a partial sum is set aside, and what such a
  partial sum does when it leaves the range is A3's first question for them. That the owner confirmed the
  consequence was not a confirmation of this step. Both checkers have confirmed it since (Status; RG31, Status).
- **Basis, the `decimal` fact:** the finding of both checkers from an admitted source, `DOTNET:Decimal`
  (`[withheld: record/sources/dotnet/Decimal.txt]`). The excerpt is admitted under the owner's .NET ruling of
  2026-12-02 (answer recorded 10:49): "admitted, as proposed, for facts about a .NET type or member that a
  definition names, each with a verified quote, never as a ground for what Trill does". Each checker answered the
  owner's question separately on 2026-12-03, from that excerpt alone, and each returned "DECIMAL ROUNDS: NOT
  ESTABLISHED". The passages, by the excerpt's lines. Line 12: the values range "from positive
  79,228,162,514,264,337,593,543,950,335 to negative 79,228,162,514,264,337,593,543,950,335". Line 16: "The
  binary representation of a `Decimal` value is 128-bits consisting of a 96-bit integer number, and a 32-bit set
  of flags representing things such as the sign and scaling factor used to specify what portion of it is a
  decimal fraction."; and "-(2^96^-1) is equal to MinValue, and 2^96^-1 is equal to MaxValue". Line 20: the
  scaling factor "is a number from 0 to 28 that represents the number of decimal digits". Of
  `Decimal.Add(Decimal, Decimal)`, line 24: "Adds two specified Decimal values."; line 26: "The sum of `d1` and
  `d2`."; line 28: "The sum of `d1` and `d2` is less than Decimal.MinValue or greater than Decimal.MaxValue."
  What both found: the excerpt gives the representation, what `Add` returns and one condition of its exception.
  It does not say that the condition is the only one. It does not say that `Add` returns a value when a sum in
  range cannot be represented, or which value. Its sentence "The Decimal type does not eliminate the need for
  rounding." is of the type in general and names no operation. Both also found that line 16 writes the form with
  the end points "-2^96^ to 2^96^", which does not agree with the extrema it gives; both used the extrema.
  The form of a value that the step uses, a whole number of at most `2^96 - 1` in size divided by a power of ten
  from `10^0` to `10^28`, is inferred from the passages, as each checker marked it.
  Two things in the definitions' text are the fold's, and the checkers had not read them when this was written
  (they have since: Status). First, the excerpt
  gives the three paragraphs of `Add` no headings. The definitions read the second as the return and the third
  as the exception's condition, as both checkers did, and say that no word of the excerpt says which each is.
  Second, the step is written without the owner's example, by his direction (15:34, item 1). In its place
  `Sum.md` A4 gives the general case: a number that is not whole and is greater in size than `(2^96 - 1)/10` is
  not a `decimal` value, and the exact sum of two `decimal` values can be such a number within the range. The
  step has been read since, and both checkers found "NOT ESTABLISHED" fair (Status).
- **Basis, the sufficient test:** the owner's (his ~15:05 answer, item 3). Both checkers returned "SUFFICIENT
  TEST: SOUND", as a test of representability. Their step, as `Sum.md` A4 writes it: at the largest scale
  present every value is a whole number divided by that power of ten; if the sum of the absolute values of those
  whole numbers is at most `2^96 - 1`, every partial sum, in every order, is a whole number of at most that size
  divided by the same power of ten, and so a value of the type. The qualifications both named: the inputs are
  valid `decimal` values, the largest scale is at most 28, and the bound is computed in exact integers. Both
  added that a representable result is not by itself a statement of what the arithmetic does. So the words of
  the test "every partial sum is exact" rest on one premise more than the checkers confirmed: that the type's
  addition gives the exact result wherever that result is a value of the type. The definitions say so.
  Both checkers, reading this entry and the excerpt again on 2026-12-03 (Status), found that the excerpt does
  not state that premise: it does not say that `Decimal.Add` returns the exact result when that result is
  representable. A finding under the test rests on that unstated premise.
- **Ruling** (the owner, 2026-12-03, answer recorded ~15:05; the options offered: "Exact types only (Recommended)",
  "All types"): "A3 part 2 and the inexact types: not as either option." Item 1: "Part 2 governs the integer
  types only. Their additions are exact unless they overflow." Item 2: "Float, double and Complex: A4's reading
  (a) stands, and the 14:05 comparison rule applies, including for snapshots holding a NaN or an infinity." Item
  3: "Decimal is not assumed exact. Both checkers answer from the admitted .NET reference, with verified quotes:
  can decimal addition round? I expect yes; example to test: 7e28, 0.5, -7e28. - If it can round: decimal follows
  A4's reading (a). A result equal to the exact sum passes. A result that differs is a finding only where no
  order of addition can round, for which this is a sufficient test: scale every value to the largest scale
  present; if the sum of the absolute values then fits the type's 96-bit integer, every partial sum is exact.
  Otherwise the difference is informational. - If the reference shows it cannot round: decimal joins the integer
  types under part 2." Item 4: "Correct the 14:05 rule's statement that decimal stays an exact comparison, to
  match 3." Item 5: "Fold 1 to 3 in one pass and close RG29's open case with it."
  Then (the owner, 2026-12-03, answer recorded 15:34, after both checkers had answered item 3; the options offered:
  "A4(a) + test (Recommended)", "Admit C# spec, re-ask", "Treat as exact (part 2)"): "Decimal: option 1." Item 1:
  "The definition states the fact as the checkers found it: whether decimal addition rounds or raises when a
  result is in range but not representable is NOT ESTABLISHED from the admitted sources. My expectation that it
  rounds, and my example, are not grounds and do not enter the definition." Item 2: "KNOWN-LIMITS: outside the
  sufficient test, a difference from the exact sum is informational, so a real defect there would be missed.
  Note that the C# specification's decimal section could settle the fact if this ever matters." His
  expectation and his example, in item 3 of ~15:05, are quoted here as his words only: by item 1 of 15:34 they
  are no ground, and no definition carries them. Neither branch of item 3 was met as he wrote it, the reference
  showing neither that `decimal` addition can round nor that it cannot; his 15:34 answer chose the first.
  The comparison rule that item 2 of ~15:05 names (the owner, 2026-12-03, answer recorded ~14:05; the options
  offered: "Accept as proposed (Recommended)", "Exact cases only", "Tighter bound"): "Comparison rule for
  inexact aggregates: accepted, with these changes." The rule and the seven items of his answer are in the
  records named below and are not restated here. Two of the items bear on the definitions. Item 3: "Average: state the
  assumption that the value is the sum divided by the count, and cite where Average's definition says so. If the
  definition does not say so, tell me before building the rule." `Average.md` R1 says it as an inference: "That
  the average is the sum divided by the count is inferred: no source gives the arithmetic of the built-in."
  Whether that meets item 3 was the owner's to say, and he has answered (15:54; RG31): the value is the arithmetic
  mean, on a ground of its own, and R1's inference is kept as support only. Item 7: "One planted review before
  first use. Until then, cases the rule would call findings stay informational."
- **Recorded:** here; the owner's records are
  `[withheld: record/RULING-20261203-1505-a3-part2-exact-types-decimal.md]`,
  `[withheld: record/RULING-20261203-1534-decimal-a4a.md]` and
  `[withheld: record/RULING-20261203-1405-m9-inexact-compare.md]`. The rule that the ~14:05 answer
  accepts: `[withheld: record/work/proposal-m9-inexact-compare-20261203.md]`, with its correction note for
  item 4 of ~15:05. The checkers' answers on `decimal` are named in
  `[withheld: record/work/decimal-question-20261203.RESULT.md]`, which the 15:34 record names. The
  calculation: `[withheld: record/work/fold-pin-j4-20261203-arith.py]`.
- **Status:** read by both checkers, with what they found given below by step: the step of the consequence of
  Decides, item 4, confirmed by both, DERIVED from item 1 of the ~15:05 answer; "NOT ESTABLISHED" found fair by
  both for the `decimal` fact; the sufficient test found sound by both as a test of representability, and found
  by both to need a further premise, which the excerpt does not state (written 2026-12-03, before pin j). What
  is given below as not read, here and in `Sum.md` A3 and A4 and `Average.md` A5, was read by the planted delta
  read of folds 8 to 10 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in it. One checker
  marked what this Status says of the `decimal` fact and of the sufficient test as not evidenced by the summary
  that it was given of the check of folds 1 to 7; it was then matched to that check's two full reports, and it
  holds: a limit of the evidence given, not a fault of the text. What was read first: the
  owner's question on `decimal`, answered by both checkers separately from the excerpt, each on a question that
  held one planted error, which each caught. Folded into `Sum.md` A3 and A4 and `Average.md` A4 and A5 on
  2026-12-03. For the owner's 15:54 answer (RG31) this entry was changed the same day in Decides, items 1 and 4,
  in Does not decide, in the Basis of items 1 and 2, in the new Basis of item 4 and in Ruling.
  Read since by the planted check of folds 1 to 7 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`): this entry as it stood after those changes;
  the text folded for it into `Sum.md` A3 and A4 and `Average.md` A4 and A5; the two things named above as the
  fold's; and the consequence of Decides, item 4. What it found, by step.
  The consequence of Decides, item 4: its step confirmed by both checkers; DERIVED from item 1 of the ~15:05
  answer.
  The `decimal` fact: both checkers found "NOT ESTABLISHED" fair.
  The sufficient test: both found it sound as a test of representability, and both found that the excerpt does
  not state that `Decimal.Add` returns the exact result when that result is representable (Basis, the
  sufficient test).
  Not read: the wording written the same day by the fold of that check's results. Here that is the label in
  Decides, item 4, in Does not decide and in the Basis of item 4; two sentences in the Basis of the `decimal`
  fact; the end of the Basis of the sufficient test; and this Status. In `Sum.md` A3 it is the label of the
  consequence under "What this leaves"; in `Sum.md` A4 and `Average.md` A5, the two sentences on what the
  excerpt does not state.

## RG31. Average's value is the arithmetic mean of the values that count, their sum divided by their number (Average R1, A3, A4, A5): DERIVED from the mathematical definition of a mean, with `XML:Average`; `BigInteger` is an integer type under part 2 of RG29 (Sum A3; Average A4): a RULING, and that no `BigInteger` snapshot has an exact sum out of a range is DERIVED from `DOTNET:BigInteger`; RG30's consequence for the four other types (Sum A3) is DERIVED from item 1 of the ~15:05 answer

- **Definitions:** `Sum.md` A3: the parenthesis after "if it has none, A3 does not arise for it."; in part 2, the
  parenthesis on `BigInteger`; and under "What this leaves", the three paragraphs on `BigInteger` and the
  paragraph that begins "One thing follows for this point." `Average.md` R1 (from "The ground of that value" to
  "kept here as it was written."), A3 (the paragraph that begins "Two things are still open"; its end
  was rewritten for RG32 and again for RG33, whose text follows it to the end of the point), A4 (in part 2,
  the parenthesis on `BigInteger` and the sentences on R1's premise) and A5 (its last paragraph, from "All of
  this is of the sum."). Notes were added to RG29 and RG30, and each names this entry.
- **Decides:**
  1. (Q1.) RG30's Decides, item 4, stands as a consequence of item 1 of the ~15:05 answer, derived and not
     ruled: for `float`, `double`, `Complex` and `decimal`, what a partial sum of a snapshot's own values does
     when it leaves the range is A3's first question. Its label is DERIVED from that item, by a step that both
     checkers confirmed (Status). The owner has confirmed it as such a consequence, so it is no longer his to
     confirm. Item 4 of
     his ~14:30 answer (RG29), "A3 stays open only for a snapshot whose exact sum is out of range.", was worded
     for every type and holds for the integer types only.
  2. (Q2.) `BigInteger` is an integer type, under part 2 of RG29. That is now the owner's ruling; in RG30 it was
     the fold's choice. A consequence, derived and not ruled: the type has no range, so no `BigInteger` snapshot
     has an exact sum out of a range, and the case for which A3 stays open for the integer types does not arise
     for it. The consequence is of the type's range only, and claims no more than the excerpt gives (Basis,
     item 2). A sentence of `Sum.md` A3 that was written before the excerpt was admitted is left as it was: "No
     source gives the range behaviour of any of the 13 types, or says whether `BigInteger` has a range at all;
     if it has none, A3 does not arise for it." A parenthesis after it points to the excerpt, and for
     `BigInteger` this entry governs.
  3. (Q3, items 1 and 2.) The value of Average is the arithmetic mean of the values that count: their sum
     divided by their number. `Average.md` R1 cites as its ground the mathematical definition of a mean, with
     `XML:Average`, and writes the step. R1's inference from the accumulator is kept, in the words it had, as
     support only and not as the ground. Where the folds for RG29 and RG30 called sum divided by count R1's
     inferred premise (`Average.md` A4 and A5; RG29, Basis, part 2; RG30, Does not decide), the text now names
     this ground.
  4. (Q3, item 4.) Two things are listed as still open, in `Average.md` A3. First, what an Average over an
     integer type returns when the mean is not an integer. The definition already says the type of that result
     and not its value: the result is a `double` in V1 and V3 and a `double?` in V2, V4 and V5 (`Average.md`,
     the table of its Signature, and R5), R1 is
     stated only where the count divides the sum, and for any other input the three readings of A3 stand.
     Second, how a `decimal` division rounds: A3 says that no source gives the division for `decimal`. (Since
     the owner's 16:14, 16:26 and ~16:57 answers, RG32 and RG33: the three readings no longer all stand.
     Reading (c) is set aside for the 45 overloads with an integer accumulator, by the owner's convention
     (RG33, which governs), and for them the first of the two things is narrower. For the other 20 overloads
     nothing is set aside (RG32, Decides, item 6).)
  5. (Q3, first paragraph.) `Average.md` A5 says only that how a difference in the result of an Average over
     `decimal` is judged is not decided by the definition. That such a difference is informational is a rule of
     the comparison and is not folded (Does not decide).
- **Does not decide:** which of the readings of `Sum.md` A3 holds for a snapshot of an integer type whose exact
  sum is out of the range, or for a partial sum in the four other types; what Sum outputs where a `BigInteger`
  value is too large to be held (Basis, item 2); how the quotient of an Average is formed in the result type,
  the three readings of `Average.md` A3 standing (reading (c) has since been set aside for 45 overloads: RG33);
  the two things of Decides, item 4; the wording of R1's rule sentence and of R5, which is unchanged.
  Not decided either, and for the owner to say: whether the ground of item 3, once its step is confirmed, sets a
  reading of `Average.md` A3 aside. Part 2 of RG29 draws such a conclusion for a sum, in the owner's words of
  ~14:30: "Where the exact sum of the snapshot's values is representable in the type, the output is that value."
  The 15:54 answer states none for a mean, and its item 4 lists as open a case that one would bear on: for an
  Average over an integer type whose mean is not an integer, reading (c) of A3 drops the fraction, and so does
  not give the arithmetic mean. So the fold wrote the step as one of numbers and drew no such conclusion. (The
  owner has since answered, at 16:14, at 16:26 and at ~16:57. RG32 records the first two answers and RG33 the
  third, which governs: the ground of item 3 does not by itself set reading (c) aside, and (c) is set aside for
  the 45 overloads with an integer accumulator by a convention of his. The question put here no longer waits on
  him.)
  Not folded, because they are not readings of a definition: that a difference in a `decimal` Average result is
  informational, with its note for KNOWN-LIMITS (Q3, first paragraph); and item 3 of Q3, that the ~14:05
  comparison rule can be built for Average over `float`, `double` and `Complex`, which is the comparison tool's.
- **Basis, item 1:** DERIVED from item 1 of the ~15:05 answer, "Part 2 governs the integer types only.", by a
  step that both checkers confirmed (Status). The step is written at RG30, Basis, item 4 of Decides, and under
  "What this leaves" of `Sum.md` A3. The owner's confirmation gives the consequence its standing; it did not
  confirm the step.
- **Basis, item 2:** that `BigInteger` is an integer type under part 2 is a RULING, the owner's. The consequence
  is DERIVED from an admitted source, `DOTNET:BigInteger` (`[withheld: record/sources/dotnet/BigInteger.txt]`),
  by a step that both checkers confirmed (Status). The excerpt is admitted under the owner's .NET ruling of
  2026-12-02 (answer
  recorded 10:49): "admitted, as proposed, for facts about a .NET type or member that a definition names, each
  with a verified quote, never as a ground for what Trill does". `Sum.md` and `Average.md` name the type in their
  Signatures. The passages, by the excerpt's lines. Line 12: "Represents an arbitrarily large signed integer."
  Line 16: "The BigInteger type is an immutable type that represents an arbitrarily large integer whose value in
  theory has no upper or lower bounds."; and "This type differs from the other integral types in .NET, which have
  a range indicated by their `MinValue` and `MaxValue` properties." Line 18: "Because the BigInteger type is
  immutable (see Mutability) and because it has no upper or lower bounds, an OutOfMemoryException can be thrown
  for any operation that causes a BigInteger value to grow too large."
  The step, as `Sum.md` A3 writes it. The values of a `BigInteger` snapshot are integers (line 12), and the exact
  sum of finitely many integers is an integer. By lines 12 and 16 the type sets, in theory, no upper and no lower
  bound on the integer that a value represents, and it has no range of the kind that the other integral types
  have. So the exact sum of such a snapshot is never out of a range of the type, the type having none, and the
  case for which A3 is open for the integer types does not arise for it.
  What the excerpt does not give. The owner's words for the consequence are "its exact sum is always
  representable". The excerpt says that the bounds are absent "in theory" (line 16), and line 18 says that an
  exception can be thrown for an operation that causes a value "to grow too large"; it does not say how large
  that is. So the definitions write "representable" in one sense only: the type has no range for the sum to
  leave. They do not say that an addition of `BigInteger` values always returns a value, and the excerpt gives
  no such statement. What Sum outputs where a sum, a partial sum or a running value of `BigInteger` values is
  too large to be held is said by no source and is not decided; `Sum.md` A3 says that the sentence of part 2 is
  not read as giving an output there. This limit is the fold's reading of the excerpt beside the owner's words.
  It was put to him, and he accepted it as it is written (2026-12-03, answer recorded 16:14: "Accept the limit
  (Recommended)"; RG32). It no longer waits on him.
- **Basis, item 3:** DERIVED from the mathematical definition of a mean, with `XML:Average` (the owner's item
  1), by the step that follows. His word for it was "Both checkers confirm the step separately. If either does
  not, it is a CONVENTION decided by me." Both confirmed it (Status), so the value does not stand as a
  convention.
  The step, as R1 writes it. `XML:Average` says what the operator computes, "Computes a time-sensitive average
  aggregate over ints using snapshot semantics.", and what it returns, "A stream of data whose payloads have been
  averaged acccording to snapshot semanics." So the value output for a key at `t` is the average of the values of
  its snapshot at `t` that count; with a nullable selector those are the non-null values, since "nulls have no
  affect on the average". `XML:Average` does not say what an average is, and the step takes the word in its
  mathematical definition, the arithmetic mean: the mean of finitely many numbers, at least one of them, is their
  sum divided by their number. So the average that `XML:Average` names is the sum of those values, as numbers,
  divided by their number. Its one premise that no source states is that the word "average" in `XML:Average` has
  that definition. The step is of numbers. It does not say how the quotient is formed in the result type
  (`Average.md` A3), or what the sum is in the accumulator where an addition is not exact or leaves the range
  (`Average.md` A4, A5).
  Two things in R1's text are the fold's. First, the owner's words are "the snapshot's non-null values". R1
  writes "the values that count", its `N_k(t)`: with a nullable selector the non-null values, and on a filtered
  window (V5) those of the rows that pass. The answer does not name the filtered window, and R13 infers that
  case. Second, R1's inference from the accumulator is kept word for word, after the step, under the words
  "Support only, and not the ground". So its sentence "That the average is the sum divided by the count is
  inferred: no source gives the arithmetic of the built-in." still stands in R1, as support.
- **Ruling** (the owner, 2026-12-03, answer recorded 15:54; three questions, which the record gives as they were put).
  Q1, on RG30's Decides, item 4 (the options offered: "Confirm (Recommended)", "No: keep 14:30 item 4"):
  "Confirmed. Record it as a consequence of my 15:05 item 1 (derived, not ruled), and note that my 14:30 item 4
  was worded for every type and holds for the integer types only."
  Q2, on `BigInteger` (the options offered: "Integer type (Recommended)", "Treat like decimal"): "BigInteger: an
  integer type, under part 2." Item 1: "Cite the admitted .NET reference for the fact that BigInteger is an
  arbitrarily large integer, with a verified quote." Item 2: "State the consequence: its exact sum is always
  representable, so A3's open question about an out-of-range sum does not arise for BigInteger. Mark this as
  derived, not ruled."
  Q3, on a `decimal` Average and on Average's value (the options offered: "Informational (Recommended)", "Sum
  test, then exact division"): "Decimal Average: informational, as you propose, recorded in KNOWN-LIMITS." And:
  "Average's value, ruling on the question pending since 14:10:" Item 1: "The value of Average is the arithmetic
  mean of the snapshot's non-null values: their sum divided by their count. Ground: the mathematical definition
  of a mean, the NUMERIC class's oracle, with XML:Average. Both checkers confirm the step separately. If either
  does not, it is a CONVENTION decided by me." Item 2: "Average R1 cites this ground. Its inference from the
  accumulator is kept as support only, not as the ground." Item 3: "With 1 in place, the 14:05 comparison rule
  for Average over float, double and Complex can be built as accepted." Item 4: "Still open, and listed as such:
  what an integer-typed Average returns when the mean is not an integer, if the definition does not already say;
  and how a decimal division rounds." The question that he calls pending arose from item 3 of his ~14:05 answer,
  quoted at RG30; by the record of 15:54 he was told at 14:10 that R1 infers the value.
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-1554-a3-scope-biginteger-average.md]`. The excerpt
  `DOTNET:BigInteger` is `[withheld: record/sources/dotnet/BigInteger.txt]`, admitted on 2026-12-03 under the
  owner's .NET ruling of 2026-12-02 (answer recorded 10:49), at the request of Q2, item 1. By its header it is
  from Microsoft Learn, "BigInteger Struct" (view net-11.0), fetched on 2026-12-03 at about 15:57, with its
  paragraphs verbatim and link targets dropped. The four passages quoted from it were matched by script on
  2026-12-03, each to its line of the excerpt and to the fetched page kept beside it
  (`raw-biginteger-20261203.txt`, link targets dropped):
  `[withheld: record/work/fold-pin-j5-20261203-rawcheck.py]`. The other quotations of this fold:
  `[withheld: record/work/fold-pin-j5-20261203-check.py]`.
- **Status:** read as an entry by both checkers, with what they found given below by step: the mean step (item
  3) confirmed by both, DERIVED; the step of the consequence for `BigInteger` (item 2) confirmed by both,
  DERIVED from `DOTNET:BigInteger`; the step of item 1's consequence confirmed by both, DERIVED from item 1 of
  the ~15:05 answer (written 2026-12-03, before pin j). What is given below as not read, here and in `Sum.md` A3
  and `Average.md`, was read by the planted delta read of folds 8 to 10 (2026-12-03, both checkers, both
  controls caught; record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no
  defect in it. One checker marked the statement that both found the quotations of `DOTNET:BigInteger` exact as
  not evidenced by the summary that it was given of the check of folds 1 to 7; the statement was then matched
  to that check's two full reports, and it holds: a limit of the evidence given, not a fault of the text.
  Folded into `Sum.md` A3 and
  `Average.md` R1, A3, A4 and A5 on 2026-12-03. For the owner's 16:14
  answer (RG32) notes were added the same day to Definitions, to Decides, item 4, to Does not decide and to
  Basis, item 2. The notes in Decides, item 4, and in Does not decide were then
  brought into line with the owner's 16:26 answer (RG32), the same day.
  Read since by the planted check of folds 1 to 7 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`): this entry as it then stood, with those
  notes; the text folded for it into `Sum.md` A3 and `Average.md` R1, A3, A4 and A5; the notes in RG29 and
  RG30; and the quotations of `DOTNET:BigInteger`, which both checkers found exact. What it found, by step.
  The step of item 3, the mean step: confirmed by both checkers; DERIVED. One confirmed it in that check. The
  other confirmed it on a second, narrower reading, of the step alone, the same day (the record names it): in
  the check its copy held the planted error in that step, which it caught. Both confirmed it as a step of
  numbers. Its premise that the word "average" in `XML:Average` is the arithmetic mean is the step's own; it is
  stated in the step, and no source states it, as before.
  The step of item 2's consequence, for `BigInteger`: confirmed by both checkers; DERIVED from
  `DOTNET:BigInteger`.
  The step of item 1's consequence (RG30, Basis, item 4 of Decides): confirmed by both checkers; DERIVED from
  item 1 of the ~15:05 answer.
  Both checkers found that Decides, item 4, gave the result of an Average over an integer type as "a `double`",
  without the `double?` of V2, V4 and V5. It is corrected there and in `Average.md` A3.
  Not read: the wording written the same day by the fold of that check's results. Here that is the labels in
  the heading, in Decides, item 1, and in the Basis of items 1 to 3; in Decides, item 4, the result types and
  the note; one phrase in Definitions; the two notes in Does not decide; and this Status. In `Sum.md` A3 it is
  the labels of the two consequences; in `Average.md`, the label in R1, A4 and A5, and what was written for
  RG33.

## RG32. SUPERSEDED IN PART (2026-12-03, by RG33): Average A3: reading (c) is set aside for the 45 overloads with an integer accumulator only, once the mean step of R1 is settled: PENDING on that step, then DERIVED from it if the step to (c) is confirmed too, open and to the owner if that step is refused, and otherwise by the owner's CONVENTION; for the other 20 overloads (c) and (a) are the same reading; the limit of RG31's consequence for `BigInteger` is accepted as written (Sum A3): a RULING

- **Superseded in part** by the owner's ruling of 2026-12-03, ~16:57 (RG33), the same day this entry was
  written. The scheme of Decides, items 2 and 7, with the Basis of item 2, has run its course, and RG33 governs
  in its place. Both checkers confirmed the mean step, and one of them refused the step of Basis, item 2
  (Status). That is the case of item 7: (c) went to the owner with that checker's reasons. He upheld the
  refusal and set (c) aside for the 45 by a convention of his own (RG33). So (c) is not set aside as DERIVED.
  Nor is it set aside by the convention that item 2 names: that would have been the value of RG31, had its step
  not been confirmed, and the step was confirmed. Item 5 is overtaken with items 2 and 7: the case of item 7 was
  met, and (c) is set aside for the 45 all the same, by RG33, so the first of the two things is narrower (RG33,
  Decides, item 6). Still in force: item 1, the limit for `BigInteger`; item 3, the result types; item 4, that
  readings (a) and (b) stand; item 6, the other 20 overloads; and item 8. The entry's text below is kept as it was
  written, as the record of the 16:14 and 16:26 answers, but for three places: one sentence of Basis, item 2,
  which said that `Average.md` A3 writes the step; Recorded; and Status. The paragraphs of `Average.md` A3 that
  Definitions names by their first words were rewritten for RG33, and RG33's Definitions names them as they now
  are.
- **Definitions:** `Average.md` A3: the last sentence of the paragraph that begins "Two things are still open", and
  the paragraphs after it, from "Reading (c), pending" to the end of the point. For the owner's 16:26 answer four
  places of that text were rewritten: that last sentence; the paragraph "Reading (c), pending"; in the paragraph
  "What the step does not reach", the sentences on the 20 overloads, from "So for these overloads" to its end;
  and the paragraph "What is still open after this". `Sum.md` is not changed: its
  paragraph "What that consequence does not claim." stands as it was written, and item 1 below accepts it. Notes
  were added to RG31, and each names this entry. Two of them, in RG31's Decides, item 4, and in its Does not
  decide, said that reading (c) is set aside once the step is settled. They were rewritten the same day for the
  owner's 16:26 answer, and they now point to items 2, 6 and 7 below, which govern.
- **Decides:**
  1. (Q1 of 16:14.) The limit that RG31 wrote for its consequence for `BigInteger` is accepted by the owner as it is
     written (RG31, Basis, item 2, "What the excerpt does not give"; `Sum.md` A3, "What that consequence does not
     claim."). `BigInteger` has no range for a sum to leave, so the case for which A3 is open for the integer
     types does not arise for it. What Sum outputs where a sum of `BigInteger` values is too large to be held in
     memory is left undecided by the definitions, and part 2 of RG29 gives no output for it. The limit no longer
     waits on the owner. No definition's text is changed for this item.
  2. (Q2 of 16:14; Q1 of 16:26.) Reading (c) of `Average.md` A3 is set aside for the 45 overloads whose
     accumulator is an integer type, and for those only, once the mean step is settled. The mean step is the
     step of `Average.md` R1 (RG31, Basis, item 3). The setting aside is PENDING on it and is not in force: this
     entry was written before that step was read. Its label follows the mean step's own. If both checkers
     confirm the mean step, and both confirm the step of Basis, item 2, which one checker refused (Status), (c)
     is set aside for the 45 as DERIVED from the mean step; the label DERIVED is on the step of Basis, item 2.
     If both confirm the mean step and either refuses the step of Basis, item 2: item 7. If the mean step ends
     as the owner's CONVENTION, (c) is set aside for the 45 by that convention: a result that matches reading
     (c) is then reported as "against CONVENTION" and comes to the owner before it is counted as a defect. Until
     the mean step is settled, the three readings of A3 stand.
  3. (Q2 of 16:14, item 1.) The result type of each of the 65 overloads is stated in `Average.md` A3 from `XML:Average`,
     by the line of each entry's heading. An Average over an integer type returns `double` (V1, V3) or `double?`
     (V2, V4, V5). The result types of the 65 are `double`, `float`, `decimal` and `Complex`, and their nullable
     forms. No overload returns an integer type. So there is no overload for which (c) is kept on that account,
     and none goes to the owner under his item 1.
  4. Readings (a) and (b) of A3 stand. They differ from each other only by rounding, and this entry does not
     decide between them.
  5. The first of the two things that RG31, Decides, item 4, lists as still open is narrower once the mean step
     is settled and (c) is set aside for the 45 (item 2): for an Average over an integer type whose mean is not
     an integer, what stays open is which of (a) and (b) holds. In the case of item 7 it is not narrower. The
     second, how a `decimal` division rounds, is unchanged.
  6. (Q1 of 16:26.) For the other 20 overloads, whose accumulator is `float`, `double`, `decimal` or `Complex`,
     readings (c) and (a) of A3 are the same reading. Nothing is set aside for them, whatever the end of the
     mean step, and no label is given there.
  7. (Q2 of 16:26.) If both checkers confirm the mean step but either refuses the step of Basis, item 2, which
     sets (c) aside, (c) is not set aside: it stays open, and it goes to the owner with the checkers' reasons.
     The three readings of A3 then stand for the 45.
  8. (Q1 of 16:26.) The owner's 16:14 wording, "Set reading (c) aside once the mean step is confirmed.", covered
     every overload, and its ground reaches the 45. He calls it his 16:13 wording; it is the answer recorded at
     16:14, Q2 (Ruling). Item 2 followed that wording when it was first written: it set (c) aside "for every
     overload whose result type is not an integer type". Items 2 and 6, as they now stand, replace that.
- **Does not decide:** which of readings (a) and (b) holds; how a `decimal` division rounds; what a conversion to
  the result type gives for a sum that the result type does not hold to within rounding, which a `BigInteger`
  sum may be; what Sum outputs where a `BigInteger` value is too large to be held; the wording of R1, which is
  unchanged.
  Five things in the folded text are the fold's, and not the owner's words. First, his 16:14 answer opens "once
  the mean step is confirmed", and his item 2 gives a label for either end of that step; so the text says "once
  the mean step is settled". Second, his 16:26 answer names the label DERIVED for the 45; that the setting aside
  by the CONVENTION is of the 45 only as well is the fold's reading of his words "for the 45 integer-accumulator
  overloads only". Third, the ground of item 8 is read as the fraction that (c) drops, from the question as it
  was put to him: "But (c)'s defect, the dropped fraction, exists only for the 45 overloads with an integer
  accumulator." Fourth, two things in the step are stated by no admitted source and are not the mean
  step's: that a `double` holds values that are not integers, 1.5 among them; and the line that the step draws,
  that a value may differ from the mean by what the result type cannot hold, which is rounding and is left to
  (a) and (b), and not by a fraction dropped before the result type is reached. Fifth, that `double`, `float`,
  `decimal` and `Complex` are not integer types is taken from the owner's ~15:05 answer, by which part 2 of RG29
  governs the integer types only and does not govern these four (RG30); no admitted source is cited for it.
  One thing that this entry first gave as the fold's is withdrawn: that setting (c) aside for the 20 overloads
  "removes no division that (a) does not keep". It was put to the owner, and items 2 and 6 are his answer. For
  item 6 the text keeps one fact, from the table of the Signature: for the 20 the accumulator type is the result
  type, less its `?`, so the division of (c) is done in the result type, as that of (a) is. That a division in a
  nullable type gives, for values that are not null, what the division in the type itself gives is stated by no
  admitted source; item 6 stands on the owner's word.
  Not folded, because it is not a reading of a definition: that a scenario in which a `BigInteger` sum is too
  large for memory is informational. It is in the option that the owner chose for Q1, and it is the comparison's.
  Not folded either, on the same account: that in the case of item 7 "a result matching (c) stays informational
  until you rule". It is in the option that the owner chose for Q2 of 16:26, and it is the comparison's.
- **Basis, item 1:** a RULING, the owner's, on a limit that RG31 wrote from `DOTNET:BigInteger` (RG31, Basis, item
  2, which quotes the excerpt). The acceptance adds no source and confirms no step: the step of RG31's
  consequence for `BigInteger` was then still to be read, and both checkers have confirmed it since (RG31,
  Status).
- **Basis, item 2:** PENDING on the mean step. If that step is confirmed, and the step that follows is confirmed
  too: DERIVED from the mean step, by the step that follows, which one checker refused (Status); the label is on that
  step and is of the 45 overloads only. If the mean step is confirmed and either checker refuses the step that
  follows: nothing is set aside and there is no label; (c) stays open and goes to the owner with the checkers'
  reasons (Decides, item 7). If the mean step is not confirmed: the owner's CONVENTION (RG31, Basis, item 3), and
  the setting aside has no label of its own.
  The step, as `Average.md` A3 wrote it until the fold for RG33, which took it out of that point; it is kept
  here as the record, and one checker refused it (Status). It is of the 45 overloads whose accumulator is an
  integer type (`long`,
  `ulong` or `BigInteger`), with a result of `double` or `double?`. By the mean step the average that
  `XML:Average` names is the sum of the values that count, as numbers, divided by their number. Where the count
  does not divide the sum, that average is not an integer. Under (c) the division is done in the accumulator
  type, and A3 says of (c) "for integers that drops the fraction"; so (c) then gives an integer, converted to
  the result type, which is a value other than the average. For the values 1 and 2 the average is 1.5, and (c)
  gives 1. The result type does not account for the difference: it is not an integer type, and the fraction is
  dropped in the accumulator type, before the value reaches the result type. For an overload that returned an
  integer type the fraction could not be output, the step would not go through, and (c) would not be set aside
  for that overload. So (c) does not give the arithmetic mean, though the result type can hold a value that is
  not an integer; it does not give the average that `XML:Average` names, and it cannot hold. Readings (a) and
  (b) are not reached: where either gives a value other than the mean, the difference is made in the result
  type.
- **Basis, item 3:** `XML:Average`, the heading of each of its 65 entries; the result type is the last type
  argument of the type that the heading returns. The headings of the `int` members, by their lines in the
  extract: `IStreamable<TKey, double>` (V1, line 35), `IStreamable<TKey, double?>` (V2, line 243),
  `IAggregate<TSource, AverageState<long>, double>` (V3, line 584),
  `IAggregate<TSource, AverageState<long>, double?>` (V4, line 727) and
  `IAggregate<TSource, AverageState<long>, double?>` (V5, line 441, a `new` method). The lines of all 65 are in
  `Average.md` A3. The table of the Signature of `Average.md` gives the same result types in its columns
  "result: V1, V3" and "result: V2, V4, V5".
- **Basis, items 6 to 8:** a RULING, the owner's (his 16:26 answer). Item 6 gives no label: nothing is set aside
  by it. The one fact that the text gives for it is from the table of the Signature of `Average.md`: for `float`,
  `double`, `decimal` and `Complex` the accumulator is the result type, less its `?`. Those are four selector
  types in each of V1 to V5, 20 overloads. Item 7 adds no step and confirms none.
- **Ruling** (the owner, 2026-12-03, answer recorded 16:14; two questions, which the record gives as they were put).
  Q1, on the limit of RG31's consequence for `BigInteger` (the options offered: "Accept the limit
  (Recommended)", "As I worded it"): "Accept the limit (Recommended)". The option that he chose reads, in the
  record: "BigInteger has no range for a sum to leave, so A3's out-of-range question does not arise. A sum too
  large for memory (OutOfMemoryException) is left undecided by the definitions, and a scenario that hits it is
  informational. This matches what the admitted page says."
  Q2, on reading (c) of `Average.md` A3 (the options offered: "Set (c) aside (Recommended)", "Keep all open"):
  "Set reading (c) aside once the mean step is confirmed." Item 1: "The step depends on the result type. State,
  with the source, that an integer Average returns double. If any overload returns an integer type, (c) is not
  set aside for that overload, and it comes to me." Item 2: "The label follows the mean ruling's own label. If
  both checkers confirm the mean step, (c) is set aside as DERIVED from it. If the mean step ends as a
  CONVENTION, (c) is set aside by that convention, and an engine result matching (c) is reported "against
  CONVENTION" and comes to me before it is counted as a defect."
  A second answer (the owner, 2026-12-03, answer recorded 16:26; two questions, which the record gives as they were
  put). Q1, on the scope of the setting aside (the options offered: "Accept (Recommended)", "Only the 45"):
  "Only the 45", with the text of that option, "Reword so that (c) is set aside only for the 45
  integer-accumulator overloads. For the other 20, (c) is described as the same as (a).", and then: "Set (c)
  aside for the 45 integer-accumulator overloads only, with the DERIVED label on that step. For the other 20,
  state that (c) and (a) are the same reading. Record that my 16:13 wording covered every overload and that its
  ground reaches the 45." The record notes that his "16:13 wording" is his answer recorded at 16:14, Q2.
  Q2, on the case in which both checkers confirm the mean step and one or both refuse the step that sets (c)
  aside (the options offered: "(c) stays open, to you (Recommended)", "Set aside by convention"): "(c) stays
  open, to you (Recommended)". The option that he chose reads, in the record: "(c) is not set aside. It comes to
  you with the checkers' reasons, and a result matching (c) stays informational until you rule. This is the same
  pattern as your 14:30 rule for Sum A3 part 2."
- **Recorded:** here; the owner's records are
  `[withheld: record/RULING-20261203-1614-biginteger-limit-average-c.md]` and, for the 16:26 answer,
  `[withheld: record/RULING-20261203-1626-average-c-scope.md]`. The extract of `XML:Average`
  whose lines `Average.md` A3 and this entry give is
  `[withheld: record/sources/xmldoc/upstream-b3d6b9b-v5/by-name/Average.md]`. The 65 headings were listed by
  script on 2026-12-03, each with its line, its selector type and its result type, and matched to the table of
  the Signature: `[withheld: record/work/fold-pin-j6-20261203-overloads.py]`. The quotations of the fold
  that first wrote this entry, for the 16:14 answer, and the lines written into A3:
  `[withheld: record/work/fold-pin-j6-20261203-check.py]`. The quotations added by the fold for the 16:26
  answer, and the count of the 45 and the 20: `[withheld: record/work/fold-pin-j7-20261203-check.py]`.
- **Status:** read as an entry by both checkers, with what they found given below by step: the step of Basis,
  item 2, from the mean step to (c), confirmed by one, on its stated premises, and refused by the other, so that
  (c) went to the owner, who set it aside by a convention of his own (RG33); the result types of Decides, item
  3, found by both to match `XML:Average` (written 2026-12-03, before pin j). What is given below as not read,
  here and in `Average.md` A3, was read by the planted delta read of folds 8 to 10 (2026-12-03, both checkers,
  both controls caught; record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no
  defect in it. One checker marked the statement that both verified the 65 result types as not evidenced by the
  summary that it was given of the check of folds 1 to 7; the statement was then matched to that check's two
  full reports, and it holds: a limit of the evidence given, not a fault of the text. Two clauses outside this
  Status said that the step of Basis, item 2, was still to be confirmed: one in Decides, item 2, and one in the
  opening of Basis, item 2. Each now says that one checker refused the step, and nothing else there is changed.
  These two places are in addition to the three that the bullet "Superseded in part" names as changed. The
  entry was SUPERSEDED IN PART by RG33
  the same day. Folded into `Average.md` A3 on 2026-12-03. Rewritten the same day for the owner's 16:26 answer:
  here, in `Average.md` A3 (the four places that Definitions names) and in RG31's two notes (its Decides, item
  4, and its Does not decide).
  Read since by the planted check of folds 1 to 7 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`): this entry as so rewritten; the text folded
  for it into `Average.md` A3; the notes in RG31; and the lines given for the 65 headings of `XML:Average`. What
  it found, by step.
  The step of Basis, item 2, from the mean step to (c): not confirmed by both. One checker confirmed it,
  conditionally on its stated premises. The other refused it. Its reasons: no admitted source says that a
  `double` holds 1.5, or that the contract forbids losing a representable fraction before conversion; and the
  mean step does not by itself separate rounding in the result type from truncation earlier. The mean step was
  confirmed by both (RG31, Status). So the case of Decides, item 7, was met. (c) went to the owner with those
  reasons, and he answered at ~16:57 (RG33): the refusal is upheld, and (c) is set aside for the 45 by his
  convention. The setting aside of Decides, item 2, as DERIVED is not in force.
  The result types of Decides, item 3: both checkers found that the 65 result types and the lines of their
  headings match `XML:Average`, and that no overload returns an integer type.
  Not read: the wording written the same day by the fold of that check's results. Here that is the head of the
  heading, the bullet "Superseded in part", one sentence of Basis, item 2, one sentence of Recorded, and this
  Status; in `Average.md` A3, what was written for RG33.

## RG33. SUPERSEDED IN PART (2026-12-03, by RG34): The only permitted departure of Average's output from the exact mean is rounding in the result type; under it reading (c) of Average A3 is set aside for the 45 overloads with an integer accumulator (Average A3; RG32): a CONVENTION, and not DERIVED

- **Superseded in part** by the owner's ruling of 2026-12-03, ~20:06 (RG34), the same day this entry was
  written. Two things are superseded. First, the words of the convention: those of Decides, item 1, and of this
  heading are his words of ~16:57, and he has reworded the convention so that its scope is in its words (RG34,
  Decides, item 1). By his word of ~20:06 the wording of ~16:57 "was wider than its intent". Second, the first
  of the four things that Does not decide lists as the fold's: how far the convention reaches is no longer open.
  It governs `Average.md` A3 only, and A4 and A5 keep their own readings and rulings (RG34, Decides, items 2
  and 3). Still in force: that it is a CONVENTION and not DERIVED; Decides, items 2 to 6, and so the setting
  aside of reading (c) for the 45; and Basis. The entry's text below is kept as it was written, as the record of
  the ~16:57 answer, but for a note under Does not decide and an addition to Status. The paragraph of
  `Average.md` A3 that gives the convention, and the section "Conventions (decided by the owner)", were rewritten
  for RG34, and RG34's Definitions names them.
- **Definition:** `Average.md` A3, from the end of the paragraph that begins "Two things are still open" to the
  end of the point: that paragraph's end; the paragraphs "Reading (c), set aside for 45 overloads by CONVENTION"
  and "How it came to be a convention"; and, after the paragraph on the result type of each overload, which is
  unchanged, the paragraphs "How reading (c) falls under the convention", "What the setting aside does not
  reach" and "What is still open after this". They replace the text that RG32 names. Also the section
  "Conventions (decided by the owner)" of `Average.md`, which is new and states the convention as a rule. Notes
  were added to RG31 and RG32, and each names this entry.
- **Decides:**
  1. (Item 1.) The convention, in the owner's words: "the only permitted departure of Average's output from the
     exact mean is rounding in the result type. A fraction that the result type can hold is not dropped before
     conversion."
  2. (Item 2.) Under it, reading (c) of `Average.md` A3 is set aside for the 45 overloads whose accumulator is
     an integer type (`long`, `ulong` or `BigInteger`; `Average.md` A3 counts them), and for those only. In his
     words, "it truncates before conversion, which is not rounding in the result type". The setting aside is a
     CONVENTION and not DERIVED. Readings (a) and (b) stand, and are compared under his comparison rule of
     ~14:05 (RG30 cites it).
  3. (Item 3.) One checker's refusal of the step from the mean step to (c) (RG32, Basis, item 2) is upheld, with
     the owner's reason: "the mean step alone does not separate rounding in the result type from truncation
     earlier, and that is why 1 is a CONVENTION and not DERIVED". The step is taken out of `Average.md` A3 and
     is kept in RG32, as the record.
  4. (Item 4.) A result that matches reading (c) is reported as "against CONVENTION" and comes to the owner
     before it is counted as a defect.
  5. For the other 20 overloads, whose accumulator is `float`, `double`, `decimal` or `Complex`, RG32, Decides,
     item 6, stands: (c) and (a) are the same reading, and nothing is set aside for them.
  6. The first of the two things that RG31, Decides, item 4, lists as still open is narrower: for an Average
     over an integer type whose mean is not an integer, what stays open is which of (a) and (b) holds. The
     second, how a `decimal` division rounds, is unchanged.
- **Does not decide:** which of readings (a) and (b) holds; how a `decimal` division rounds; what a conversion to
  the result type gives for a sum that the result type does not hold to within rounding, which a `BigInteger`
  sum may be; the wording of R1, which is unchanged.
  Not folded, because it is not a reading of a definition: item 5 of the answer, "The 14:05 comparison rule for
  Average cites 1 as the ground for its tolerance." It is the comparison's to carry. `Average.md` A3 says only
  that the rule's tolerance for Average cites this convention.
  Four things in the folded text are the fold's, and not the owner's words. First, how far item 1 reaches. It
  is worded of Average's output, with no limit. The answer is headed "Average, reading (c), for the 45
  integer-accumulator overloads: set aside by CONVENTION, worded as follows.", and the question was of (c) for
  the 45. The fold has written the convention as the owner's answer on `Average.md` A3, how the quotient is
  formed from the sum and the count, and has left A4 and A5 as they were: a snapshot whose own exact sum or
  count is out of its range (A4), the sum in an inexact accumulator, and a snapshot that holds a NaN or an
  infinite value (A5). Read by its words alone, the first sentence of item 1 would bear on those points too.
  Whether it does is not decided here, and it is for the owner to say. (He has said, at ~20:06 the same day:
  the convention reaches A3 only, A4 and A5 are unchanged, and the convention is reworded. So what this entry
  left as the fold's reading is now his ruling; RG34.) Second, item 6 of Decides is the fold's
  consequence of item 2 and of RG32, Decides, item 5; the answer does not state it. Third, the answer says
  "the result type is double"; for the 45 the result type is `double` in V1 and V3 and `double?` in V2, V4 and
  V5 (RG32, Decides, item 3), and the definition writes both. Fourth, `Average.md` A3 still gives the instance
  of the values 1 and 2, and says that no admitted source states that a `double` holds 1.5. It says that this
  is not the premise of a step: the setting aside for the 45 is item 2 of the answer itself.
- **Basis:** CONVENTION, decided by the owner. No source settles it. `Average.md` A3 says of the two passages
  that show a division "Both passages are examples, not the built-in", and "no source gives the division for
  `BigInteger`, `decimal` or `Complex`". The mean step (RG31, Basis, item 3), which both checkers confirmed, is
  of numbers: as `Average.md` R1 writes it, it "does not say how the quotient is formed in the result type".
  Why the convention is not DERIVED is item 3 of the answer, quoted under Decides, item 3. The reasons of the
  checker that refused the step are in RG32, Status.
- **Ruling** (the owner, 2026-12-03, answer recorded ~16:57; the question, by the record: "How should (c) stand for
  the 45 integer-accumulator overloads?"; three options were offered, "Set aside by convention (Recommended)",
  "Keep (c) open", and one to admit a source and ask again the checker that had refused, whose label names that
  checker). The answer, as the record gives it: "Set aside by convention", and then "Your CONVENTION: for the
  45, (c) is set aside, because Average's value is the mean and the result type is double. An engine result
  matching (c) is reported 'against CONVENTION' and comes to you before it counts as a defect. Readings (a) and
  (b) stand, differing only by rounding. No new source needed." Then: "Average, reading (c), for the 45
  integer-accumulator overloads: set aside by CONVENTION, worded as follows." Item 1: "CONVENTION, decided by
  me: the only permitted departure of Average's output from the exact mean is rounding in the result type. A
  fraction that the result type can hold is not dropped before conversion." Item 2: "Under 1, reading (c) is
  set aside for the 45: it truncates before conversion, which is not rounding in the result type. Readings (a)
  and (b) stand and are compared under the 14:05 rule." Item 3, which names the checker that refused the step:
  that checker's "refusal as upheld: the mean step alone does not separate rounding in the result type from
  truncation earlier, and that is why 1 is a CONVENTION and not DERIVED." Item 4: "An engine result matching (c)
  is reported "against CONVENTION" and comes to me before it is counted as a defect." Item 5: "The 14:05
  comparison rule for Average cites 1 as the ground for its tolerance." (Item 3 is quoted in part, and one
  option is described and not quoted, for the reason given in RG24: each names a checker, and this register does
  not. The owner's record has his words whole. The paragraph that opens "Your CONVENTION" speaks to the owner,
  where the numbered items speak as him; the record gives both under his answer and does not mark the one from
  the other.)
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-1657-average-c-convention.md]`. The check whose results the
  question put to him: `[withheld: record/work/defcheck-pinj7-20261203.RESULT.md]`. The quotations of the
  fold that wrote this entry: `[withheld: record/work/fold-pin-j8-20261203-check.py]`.
- **Status:** read by both checkers, who marked it supported by the owner's answer of ~16:57: the label
  CONVENTION, and not DERIVED, and the refusal of the step recorded as upheld (written 2026-12-03, before pin j,
  by the fold of the results of the planted check of folds 1 to 7). The read was the planted delta read of folds
  8 to 10 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in the entry. Read by
  it as well: the text folded for it into `Average.md` A3 and into its section "Conventions (decided by the
  owner)", the notes in RG31 and RG32, and what is given below as not read, written for RG34. Folded into
  `Average.md` on 2026-12-03.
  SUPERSEDED IN PART by RG34 the same day (~20:06), in the two things that the bullet "Superseded in part"
  names. Not read either: the head of the heading, that bullet, the note under Does not decide and this
  addition, all written for RG34.
  Added 2026-12-05, a pointer to RG43. By the owner's ruling of 2026-12-05, ~14:00, the convention gains a sentence
  after its two sentences as RG34 reworded them, on a departure in the division that the C# specification permits
  (RG43, Decides, item 8). By his answer of ~14:06 the same day the reporting rule of Decides, item 4, is qualified
  (RG43, Decides, item 11). His words are in RG43. This entry's text above is not rewritten. Not read by a checker:
  this note.

## RG34. The convention of RG33 governs Average A3 only, and is reworded so that its scope is in its words; an engine result that departs from part 2 of Sum A3 or of Average A4 is reported "against CONVENTION" and goes to the owner before it counts as a defect, as for every rule labelled CONVENTION (Average A3, A4, A5; Sum A3; RG33, RG29): a CONVENTION reworded, with a RULING on its scope and a RULING on reporting

- **Definitions:** `Average.md` A3: the paragraph "Reading (c), set aside for 45 overloads by CONVENTION", which
  now gives the convention in the owner's words of ~20:06 and says that it governs A3 only; the last sentence of
  the paragraph "Two things are still open", which now names this entry; and, in the paragraph "How it came to
  be a convention", the parenthesis on the owner's "1". The section "Conventions (decided by the owner)" of
  `Average.md`, rewritten in its opening and in its last sentences. `Average.md` A4, part 2, and `Sum.md` A3,
  part 2, each of which gains two sentences on how a result against it is reported. Nothing else of
  `Average.md` A4 and nothing of A5 is changed. Notes were added to RG29 (Status) and to RG33 (the head of its
  heading, the bullet "Superseded in part", Does not decide and Status), and each names this entry.
- **Decides:**
  1. (Q1.) The convention of RG33, in the owner's words of ~20:06, which take the place of his words of ~16:57
     (RG33, Decides, item 1): "In forming the quotient from the sum and the count, the only permitted departure
     from the exact quotient is rounding in the result type. A fraction that the result type can hold is not
     dropped before conversion."
  2. (Q1.) The convention governs `Average.md` A3 only, how the quotient is formed. In his words: "The
     convention reaches A3 only."
  3. (Q1.) `Average.md` A4 (overflow) and A5 (inexact accumulators, NaN, infinity) are not reached by it. In
     his words: "A4 (overflow) and A5 (inexact accumulators, NaN, infinity) are unchanged and keep their own
     readings and rulings." Those rulings are RG27, RG29, RG30 and RG31.
  4. (Q1.) His wording of ~16:57 was wider than its intent: "Record that my 16:57 wording was wider than its
     intent." That wording was of Average's output and the exact mean, with no limit, and read by its words
     alone its first sentence would have borne on A4 and A5 (RG33, Does not decide).
  5. Under the convention as reworded, reading (c) of `Average.md` A3 stays set aside for the 45 overloads
     whose accumulator is an integer type, and for those only. RG33, Decides, items 2 to 6, stand as they are
     written.
  6. (Q2.) An engine result that departs from part 2 of `Sum.md` A3, for example a partial sum that stays at
     the limit or raises an error where the exact sum is within the range, is reported as "against CONVENTION"
     and goes to the owner before it is counted as a defect. Part 2 of `Average.md` A4 has the same rule. In
     his words: "Same rule for Sum A3 part 2 and Average A4 part 2."
  7. (Q2.) That is a standing rule, for every rule labelled CONVENTION. In his words: "an engine result that
     differs from any rule labelled CONVENTION is reported "against CONVENTION" and comes to me before it is
     counted as a defect." It is kept in `PROCESS.md`, and the two points of item 6 point to it there.
- **Does not decide:** which of readings (a) and (b) of `Average.md` A3 holds; how a `decimal` division rounds;
  anything of `Average.md` A4 or A5, or of `Sum.md` A3 or A4, other than how a result against part 2 is
  reported; the rule of part 2 itself, in either definition, which is unchanged; the wording of R1.
  Not folded, because it is not a reading of a definition: the text of the standing rule, which is
  `PROCESS.md`'s; the list that the owner asks for with it ("List the conventions this now covers, so I can see
  that none was missed."), which goes with that text; and how a comparison marks a result as "against
  CONVENTION", which is the comparison's to carry. For the other rules labelled CONVENTION no definition is
  changed here: the standing rule covers them from `PROCESS.md`.
  Four things in the folded text are the fold's, and not the owner's words. First, item 5 of Decides. The
  answer says "The fold stands." and names no item of RG33; that (c) stays set aside for the 45 under the new
  words is the fold's reading of that sentence and of the convention's second sentence, which is unchanged.
  Second, `Average.md` says that A4 and A5 are of "that sum and that count", the sum and the count from which
  the convention's quotient is formed. The answer does not say which sum and which count the convention names.
  Third, the instance given in the two points of item 6 is in the definitions' terms, a partial sum that "stays
  at the limit or raises an error" where the exact sum "is within the range"; the answer has "a saturated or
  raised partial sum where the exact sum fits". For `Average.md` A4 the instance is of a result formed from
  such a partial sum, the output there being a mean. Fourth, the first paragraph of the answer to Q1 has
  "overflow stays an open A3/A4 question" and "the inexact accumulator follows A4(a) under the 14:05 rule".
  The fold reads "A3/A4" as `Sum.md` A3 with `Average.md` A4, and "A4(a)" as reading (a) of `Sum.md` A4, which
  `Average.md` A5 follows; `Average.md` A4 has no reading (a). Nothing is folded from that paragraph but that
  A4 and A5 keep their own readings and rulings.
- **Basis:** items 1 to 4, a CONVENTION decided by the owner, and his own statement of how far it reaches. He
  gives no ground beyond that the scope is to be in the convention's words. No source settles what the
  convention decides (RG33, Basis). Items 6 and 7, a RULING, the owner's, on how a result is reported. It is no
  reading of a source and gives no ground. He had given the same rule, convention by convention, for RG20 and
  RG22 (their Rulings) and for reading (c) (RG33, Decides, item 4); item 7 makes it one rule for all.
- **Ruling** (the owner, 2026-12-03, answers recorded ~20:06, two questions, each with two options).
  Q1, headed "Convention". The question, by the record, ends: "Read by its words alone, your item 1 would also
  reach A4 and A5. For example, an overflowed long accumulator, or a NaN, would be a departure that isn't
  rounding. How far does the convention reach?" The options: "A3 only (Recommended)" and "All of Average". The
  answer, as the record gives it: "A3 only", and then "The convention governs how the quotient is formed (A3).
  A4 and A5 keep their own readings and rulings: overflow stays an open A3/A4 question, and the inexact
  accumulator follows A4(a) under the 14:05 rule. The fold stands." Then: "The convention reaches A3 only.
  Reword it so the scope is in its words:" Then, in quotation marks of its own: "In forming the quotient from
  the sum and the count, the only permitted departure from the exact quotient is rounding in the result type. A
  fraction that the result type can hold is not dropped before conversion." Then: "A4 (overflow) and A5
  (inexact accumulators, NaN, infinity) are unchanged and keep their own readings and rulings. Record that my
  16:57 wording was wider than its intent."
  Q2, headed "Sum part 2". The question said that part 2 of Sum A3 is now the owner's CONVENTION, and that item
  4 of his ~16:57 answer gave reading (c) a reporting rule; it ends: "Nothing says this for Sum A3 part 2.
  Should a result against it get the same rule?" The options: "Same rule (Recommended)" and "Count as defect".
  The answer, as the record gives it: "Same rule", and then "An engine result that departs from Sum A3 part 2
  (for example a saturated or raised partial sum where the exact sum fits) is reported 'against CONVENTION' and
  comes to you before it counts as a defect. Average A4 part 2 gets the same rule. Added in the status fold
  before pin j." Then: "Same rule for Sum A3 part 2 and Average A4 part 2." Then: "Make it standing, in
  PROCESS.md: an engine result that differs from any rule labelled CONVENTION is reported "against CONVENTION"
  and comes to me before it is counted as a defect. List the conventions this now covers, so I can see that
  none was missed."
  (The opening of the question of Q2 is described and not quoted, for the reason given in RG24: it names a
  checker, and this register does not. The owner's record has it whole. In each answer the paragraph after the
  option's name is the text that the record gives for that option, and in Q2 it speaks to the owner; the
  paragraphs after it speak as him. The record gives both under his answer and does not mark the one from the
  other, as RG33 notes of the ~16:57 answer.)
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-2006-convention-scope-reporting.md]`. The standing rule of
  Decides, item 7, and the list of the conventions it covers: `PROCESS.md`. The quotations of the fold that
  wrote this entry: `[withheld: record/work/fold-pin-j9-20261203-check.py]`.
- **Status:** read by both checkers, who found the ruling and the answers that it quotes to match the owner's
  answer of ~20:06: the convention reworded and scoped to A3 only, and the reporting rule (written 2026-12-03,
  before pin j). The read was the planted delta read of folds 8 to 10 (2026-12-03, both checkers, both controls
  caught; record `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`). It found no defect in the
  entry; its one count against the entry, given next, is a limit of the evidence given, not a fault of the
  text. One checker marked the entry not supported on that count, and the other noted it too. The entry says
  that `PROCESS.md` holds the standing rule and the list of the conventions it covers. That file was not among
  those that the checkers were given, and the records of the folds, which they were given, said that the work
  was still to do. `PROCESS.md` holds both, since commit `a809e9963`. Read by the delta read as well: the text
  folded for it into `Average.md` A3, A4 and its section "Conventions (decided by the owner)", and into
  `Sum.md` A3; the notes in RG29 and RG33; and the four entries and the line that are given below as not read.
  Both checkers also noted that the questions which the Ruling quotes could not be certified against the files
  of the owner's words that they were given, which summarise the questions; neither counted it against the
  entry. What they confirmed is the answers and the text, as said above, and not the wording of the questions.
  Folded into `Average.md` and `Sum.md` on 2026-12-03.
  Since the owner's answer of ~20:25 the same day (RG35), the two conventions of Decides, item 6, each have a
  pointer entry in the section "Conventions (decided by the owner)" of their definition, as RG3 and RG4 now have
  in `TumblingWindowLifetime.md`. Not read: those four entries, and this line.
  Added 2026-12-05, a pointer to RG43. The convention's two sentences of Decides, item 1, stay as they are, and by
  the owner's ruling of 2026-12-05, ~14:00, a sentence is added after them (RG43, Decides, item 8). The scope of
  Decides, item 2, is unchanged by that ruling, in his words: "Scope is unchanged." (RG43, Decides, item 9.) This
  entry's text above is not rewritten. Not read by a checker: this note.

## RG35. Every convention in force has an entry in its definition's Conventions section, as a pointer where its wording lives elsewhere (Sum A3; Average A4; TumblingWindowLifetime A2, A3; RG29, RG3, RG4); and the reporting rule of RG34 is the general rule, the older rule of `PROCESS.md` Step 5c naming its strongest case: a RULING on listing and a RULING on reporting

- **Definitions:** three, each in its section "Conventions (decided by the owner)". `Sum.md` gains the entry
  "Convention RG29, part 2", for part 2 of its A3. `Average.md` gains the entry "Convention RG29, part 2", for
  part 2 of its A4, and the sentence that opens its section now counts two entries where it counted one.
  `TumblingWindowLifetime.md` gains the entries "Convention RG3" and "Convention RG4". Each of the four is a
  pointer: it gives the convention's name, where its wording lives, and the date the owner ruled it, and it
  restates no rule. Nothing else in a definition is changed: no rule, no label and no ambiguity point. A line
  was added to RG34 (Status), and it names this entry.
- **Decides:**
  1. (Q2.) Every convention in force has an entry in the section "Conventions (decided by the owner)" of its
     definition. The four that had none get one. In his words: "Option 1: list all four, in the status fold
     before pin j."
  2. (Q2.) What such an entry is. In his words: "Each new entry is a pointer, not a restatement: the
     convention's name, where its wording lives (the RG entry or the ambiguity point), and the date I ruled it.
     The wording stays in one place."
  3. (Q2.) What the fold of those entries may change. In his words: "The fold changes status text only. No
     rule, label or ambiguity point changes meaning. Have the checkers confirm that before pin j."
  4. (Q1.) How the reporting rule of RG34 (Decides, item 7) stands with the older rule of `PROCESS.md` Step 5c.
     In his words: "New rule is general; CONVENTION-MISMATCH is kept as the name for the strongest case." And:
     "When a result comes to me as "against CONVENTION", say which pattern it is: one engine or mode only, which
     points at the engine; or upstream and fork master both, in every mode, consistently, which is
     CONVENTION-MISMATCH and points at the convention." Both rules are kept in `PROCESS.md`.
- **Does not decide:** any rule, label or ambiguity point of a definition; which conventions are in force, or
  their number; the wording of any convention, which stays where it was.
  Not folded, because it is not a reading of a definition: item 4 of Decides, which is `PROCESS.md`'s; the
  line for each pointer that item 3 of the answer to Q2 asks for, which is the fold's report's; and the
  inventory of item 4 of that answer, with its count, which goes with `PROCESS.md`'s list (RG34, Does not
  decide).
  Five things in the folded text are the fold's, and not the owner's words. First, the name "Convention RG29,
  part 2" of the entries in `Sum.md` and `Average.md`: those two conventions have no number of their own, and
  the entries are named for the part of RG29 that records them. Second, the dates of those two entries. Item 1
  of the answer asks for "the date I ruled it". Each entry gives the date of his ~14:30 answer, that of his
  ~15:05 answer, which limits part 2, and the date from which part 2 is labelled a CONVENTION, as RG29 has
  them. Third, the sentences of the entry in `Average.md` that say which convention it is: the rule of `Sum.md`
  A3, part 2, carried to the sum of an Average, and not convention RG33. They are drawn from `Average.md` A4,
  from RG29 (Basis, part 2) and from RG34 (Decides, items 2 and 3). Fourth, the last sentence of each entry in
  `TumblingWindowLifetime.md`, that where the definition's text and the entry of this register differ, the
  entry governs: that is this register's own rule, in its opening lines, and the entries add nothing to it.
  Fifth, that `TumblingWindowLifetime.md` is not reopened by these two entries. This register says, in its
  opening lines, that an entry "is folded into the definition's text the next time that definition is reopened
  for any other reason", and RG3 and RG4 each say that the definition is not reopened. The fold reads item 3
  of Decides as ruling that out here: nothing of RG1, RG3 or RG4 is folded into the text of
  `TumblingWindowLifetime.md`, which still presents A2 and A3 as open, and RG3 and RG4 are not marked folded.
  Whether that is what the owner means is his to say.
- **Basis:** a RULING, the owner's, in both parts: on where the conventions are listed, and on how a result
  that differs from one is reported. It is no reading of a source. For the listing the answer gives its purpose:
  "Each definition's Conventions section is then complete, and PROCESS.md's inventory matches it entry for
  entry."
- **Ruling** (the owner, 2026-12-03, answers recorded ~20:25, two questions, each with two options).
  Q1, headed "Two rules". The question, by the record: "Your 20:06 standing rule ('an engine result that
  differs from any rule labelled CONVENTION is reported "against CONVENTION" and comes to me before it is
  counted as a defect') meets an older rule in PROCESS.md Step 5c, yours from 11-23 10:12. Under that rule,
  CONVENTION-MISMATCH applies only when upstream and fork master BOTH differ from a convention, in every mode,
  consistently across the operator's scenarios; it is then brought to you, and no DEFECT, FIX WRONG or NOT A
  DEFECT verdict resting on it is issued. Your new rule covers any single differing result. How should they
  stand together in PROCESS.md?" The options: "New is general (Recommended)" and "Replace the old rule". The
  answer, as the record gives it: "New is general", and then "Every result that differs from a convention is
  reported 'against CONVENTION' and comes to you before any verdict rests on it. CONVENTION-MISMATCH is kept as
  the name for the strongest case: upstream and fork master both differ, consistently, which suggests the
  convention itself may be wrong. Nothing that the old rule held back is released." Then: "New rule is general;
  CONVENTION-MISMATCH is kept as the name for the strongest case." Then: "When a result comes to me as "against
  CONVENTION", say which pattern it is: one engine or mode only, which points at the engine; or upstream and
  fork master both, in every mode, consistently, which is CONVENTION-MISMATCH and points at the convention."
  Q2, headed "Listing". The question, by the record: "The 36 conventions now in force are not all in their
  definitions' Conventions sections. Sum A3 part 2 and Average A4 part 2 are labelled CONVENTION only inside
  their ambiguity points. TumblingWindowLifetime's RG3 and RG4 appear only in RULINGS.md. Since you want to see
  that none is missed, should every convention also be listed in its definition's Conventions section, as a
  pointer to its RG entry?" The options: "List all four (Recommended)" and "PROCESS.md list only". The answer,
  as the record gives it: "List all four", and then "Add pointer entries for Sum A3 part 2, Average A4 part 2,
  and TumblingWindowLifetime RG3 and RG4 to their Conventions sections, in the status fold before pin j. Each
  definition's Conventions section is then complete, and PROCESS.md's inventory matches it entry for entry."
  Then: "Option 1: list all four, in the status fold before pin j." Then four numbered items. Item 1: "Each new
  entry is a pointer, not a restatement: the convention's name, where its wording lives (the RG entry or the
  ambiguity point), and the date I ruled it. The wording stays in one place." Item 2: "The fold changes status
  text only. No rule, label or ambiguity point changes meaning. Have the checkers confirm that before pin j."
  Item 3: "For each of the four pointers, give me one line saying which convention it is, in words. In
  particular, say which convention sits at Average A4 part 2: my record has the quotient convention scoped to
  A3." Item 4: "When the fold is done, show me the inventory: all 36 conventions, each with its definition and
  its Conventions-section entry. If any convention belongs to no definition, mark it so rather than leaving it
  out. Confirm the count in PROCESS.md equals the count across the definitions." Then: "Findings only, as
  before: no engine changes, nothing pushed or filed."
  (In each answer the paragraph after the option's name is the text that the record gives for that option, and
  in Q1 it speaks to the owner; the paragraphs after it speak as him. The record gives both under his answer and
  does not mark the one from the other, as RG34 notes of the ~20:06 answer.)
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-2025-convention-rules-listing.md]`. The rules of Decides, item 4,
  and the inventory of the conventions: `PROCESS.md`. The quotations of the fold that wrote this entry:
  `[withheld: record/work/fold-pin-j10-20261203-check.py]`.
- **Status:** read by both checkers (written 2026-12-03, before pin j), by the planted delta read of folds 8 to
  10 (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pinj10-20261203.RESULT.md]`), which found no defect in the entry. Read by
  it as well: the four pointer entries in `Sum.md`, `Average.md` and `TumblingWindowLifetime.md`, the sentence
  that opens the section "Conventions (decided by the owner)" of `Average.md`, and the line added to RG34
  (Status). That the fold which wrote them changed status text only, as the ~20:25 answer asks (Q2, item 2):
  confirmed by both checkers. One answered that the fold is status only. The other found that the four pointers
  comply, each taken alone, and answered no on the planted error in its copy alone, which is in a line that an
  earlier fold wrote. Of `PROCESS.md`, which this entry names for the two rules and the inventory: as at RG34,
  Status.
  Both checkers noted that the questions which the Ruling quotes could not be certified against the files of
  the owner's words that they were given, which summarise the questions; neither counted it against the entry.
  That limit is of the questions only: both matched the answers that the entry quotes to the owner's words.

## RG36. IN FORCE at every fork commit that contains `a9423fc`; it reached fork master with `54e5158` on 2026-12-04, as the owner named it on 2026-12-04; not in force at `1eef503` (status added 2026-12-04; until then PENDING: decided, not yet merged; not in force until the owner names the merge commit): the fork's default ordering of strings becomes ordinal, comparison by UTF-16 code unit and not code-point order; culture order becomes opt-in per query, by passing a comparer; a null string sorts first; equality and hashing of strings do not change (no definition is changed): a CONVENTION, "ruled 2026-12-03, in force from the merge commit"

- **Definitions:** none is changed by this entry, and none is to be changed until the owner says that the change
  has merged. In his words: "It is not part of pin j and no definition changes until I say it has merged." The
  definitions that it may bear on once it is in force are given under "What it will touch", from the session's
  survey.
- **Decides:**
  1. The fork's default ordering of strings. In his words: "the fork's default ordering for strings becomes
     ordinal: comparison by UTF-16 code unit. This is not code-point order."
  2. Culture order. In his words: "Culture order becomes opt-in per query, by passing a comparer."
  3. A null string. In his words: "A null string sorts first."
  4. What does not change. In his words: "Equality and hashing of strings do not change."
  5. The label, and from when it is in force. In his words: "Record this in RULINGS.md as a pending entry under
     the next free number, labelled CONVENTION, "ruled 2026-12-03, in force from the merge commit"."
  6. It is pending. In his words: "Status: decided, not yet merged. Fork master still orders strings by the
     thread's current culture, as upstream does. I will tell you when the change merges and at which commit."
     The merge commit is the owner's to name, and this entry names none.
  7. Until it is in force, no definition changes (his words, quoted under Definitions), and nothing is judged
     against it.
  8. Once it is in force, how a difference from it is reported (his item 4). In his words: "Upstream differing
     from this convention is a recorded divergence by design. It is not a finding against the fork and it is
     not CONVENTION-MISMATCH. The fork differing from it is "against CONVENTION" and comes to me as usual."
     "against CONVENTION" is the standing rule of `PROCESS.md` (RG34, Decides, item 7; RG35, Decides, item 4).
  9. One point is open (his item 5). In his words: "One point is still open: strings inside tuples and other
     composite types. I have asked the hashing session to test it. Until I rule, treat the order of such values
     as OPEN."
- **Does not decide:** the order of strings inside tuples and other composite types, which is OPEN until the
  owner rules (Decides, item 9); which commit is the merge commit; any rule, label or ambiguity point of any
  definition, none of which is changed; which ambiguity points of which definitions it will settle once it is
  in force, and what text they will then carry, which is for the fold that follows the owner's word that the
  change has merged.
  Not folded, because it is not a reading of a definition: how `PROCESS.md` is to carry item 8 of Decides. By
  the session's reading, which the owner's record gives under "Reading", the standing rule of `PROCESS.md` will
  need a line for it when the entry is in force, and nothing there changes before. Not folded either: the
  answers to items 2 and 3 of the message, which ask the session what the change touches and which culture the
  harness runs under. They go to the owner from the session.
  Five things in this entry are the fold's, and not the owner's words. First, the number. The message asks for
  "the next free number"; RG35 was the last entry, and so this is RG36. Second, the second half of item 7 of
  Decides, that nothing is judged against the entry until it is in force. The message does not say it in those
  words. It is read from "in force from the merge commit", from the heading "Once it is in force:" over his
  items 4 and 5, and from "Nothing to act on in the engine or the corpus yet." With it goes this: the rule in
  this register's opening lines, that an entry governs where it and a definition's text differ, is not applied
  to this entry while it is pending. Third, where item 9 of Decides stands. The message puts its item 5 under
  the heading "Once it is in force:", and the entry leaves it there; it does not say whether the order of such
  values is to be treated as OPEN before then as well. Fourth, the entry gives no more of what "ordinal" means
  than the message does, which names no method and no comparer type. Fifth, the decision was made elsewhere:
  by the message, "in the hashing session's design loop". The fold was not given a record of that loop, and
  the entry rests on the message alone.
- **Basis:** a CONVENTION, by the owner's own label, decided by him. The message gives no ground for it. It is
  no reading of a source: by the message, fork master orders strings "by the thread's current culture, as
  upstream does", and once the entry is in force the fork is to differ from upstream by design (Decides, item
  8).
- **What it will touch** (the session's survey, and not a checked finding): section 1 of the survey names
  `Min.md` (R3, R4, C1, A2, A3), `Max.md` (the same points), `TopK.md` (R5, R6, A2, C4, A4, and the order of
  entries within a rank, which C4 leaves UNSPECIFIED) and `SetProperty.md` (R13, A8, R4) as the definitions in
  which something is ordered that could be a string or hold one, and the survey reports that it found no
  scenario whose recorded expectation or engine result would change. The survey is the session's, made
  read-only on 2026-12-03 and not checked by a reader. This entry points to it and confirms none of it; its
  section 4 lists what it did not determine.
- **Ruling** (the owner, 2026-12-03, a message received ~20:54 PST; by the message, the decision was made the same
  day). The message, as the record gives it: "For your records: a decision from another session that will
  change the fork's behaviour. Nothing to act on in the engine or the corpus yet." Then: "On 2026-12-03 I
  ruled, in the hashing session's design loop, that the fork's default ordering for strings becomes ordinal:
  comparison by UTF-16 code unit. This is not code-point order. Culture order becomes opt-in per query, by
  passing a comparer. A null string sorts first. Equality and hashing of strings do not change." Then: "Status:
  decided, not yet merged. Fork master still orders strings by the thread's current culture, as upstream does.
  I will tell you when the change merges and at which commit." Then: "What I want from you now:" and three
  numbered items. Item 1: "Record this in RULINGS.md as a pending entry under the next free number, labelled
  CONVENTION, "ruled 2026-12-03, in force from the merge commit". It is not part of pin j and no definition
  changes until I say it has merged." Item 2: "Tell me which definitions and which existing scenarios it
  touches: every place where an output depends on the order of strings (Min, Max, TopK, SingleOrDefault,
  ordered keys, sorted-stream properties). For the scenarios, say which use strings that culture order and
  ordinal order rank differently, such as mixed case or non-ASCII." Item 3: "Tell me which culture the harness
  runs under, and whether any result recorded so far depends on it." Then: "Once it is in force:" and two
  numbered items. Item 4: "Upstream differing from this convention is a recorded divergence by design. It is
  not a finding against the fork and it is not CONVENTION-MISMATCH. The fork differing from it is "against
  CONVENTION" and comes to me as usual." Item 5: "One point is still open: strings inside tuples and other
  composite types. I have asked the hashing session to test it. Until I rule, treat the order of such values
  as OPEN." Then: "Findings only, as before: no engine changes, nothing pushed or filed."
- **In force** (added 2026-12-04, after pin m; a dated addition, and the text above and below it is kept as it
  was written, as history). The owner named the commit on 2026-12-04, at about 14:09 PST. In his words: "RG36: I
  name the commit, and it is not 54e5158 alone. #205 reached fork master by a fast-forward of two commits. There
  is no merge commit. a9423fc ("feat!: order strings ordinally by default", parent 2d897d5) changes the order.
  54e5158 (parent a9423fc) is where master moved to. Record it as: RG36 is in force at every fork commit that
  contains a9423fc, and it reached master with 54e5158 on 2026-12-04. Confirm both parents on git before the
  fold." "#205" is fork PR #205.
  So this entry is in force at every fork commit that contains `a9423fc`, and it reached fork master with
  `54e5158` on 2026-12-04. There is no merge commit. Where the earlier text of this entry speaks of one (the
  label "in force from the merge commit"; Decides, items 5 and 6; Does not decide; Status), his naming stands in
  its place.
  It is not in force at fork commit `1eef503`, which does not contain `a9423fc`. So no result checked at
  `1eef503` is checked against it. (His answer says this in a sentence that the entry gives in its own words;
  the record has his.)
  Confirmed on git by the session before the fold, as he asked, and again by the fold: each of the two commits
  has one parent; the parent of `a9423fcad` is `2d897d5e7`, and the parent of `54e5158cb` is `a9423fcad`; and
  `a9423fcad` is not an ancestor of `1eef503`.
  What this addition supersedes, each true when it was written: "PENDING" in the heading, which is changed; the
  last sentence of Decides, item 6, that this entry names no merge commit; "which commit is the merge commit",
  under Does not decide; and, under Status, that the entry is PENDING and not in force. Two things that the fold
  of 2026-12-03 tied to the pending state end with it, by that fold's own words "until it is in force" and "while
  it is pending" (Does not decide, the second of its five things): that nothing is judged against the entry, and
  that the rule of this register's opening lines, by which an entry governs, is not applied to it. Both end at
  the fork commits where the entry is in force, and at no other. Decides, item 8, on how a difference is
  reported, applies at those commits.
  No definition is changed by this addition. Which points of which definitions the entry settles where it is in
  force, and what text they are to carry, stays for a later fold (Does not decide); "What it will touch" is the
  session's survey, unchecked, as before. Decides, item 9, is unchanged: the order of strings inside tuples and
  other composite types is OPEN until the owner rules. Not folded, because it is not a reading of a definition:
  the line that `PROCESS.md` needs for item 8 of Decides, and the note that his answer asks for "wherever the
  conventions count is stated". No definition counts this entry among its conventions, so both are for
  `PROCESS.md`, and they are the session's to add.
  One reading here is the fold's, and not the owner's words: that a commit "contains" `a9423fc` when `a9423fc`
  is that commit or one of its ancestors.
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-2054-string-order-ordinal.md]`. The session's survey:
  `[withheld: record/work/string-order-survey-20261203.REPORT.md]`. The quotations of the fold that wrote
  this entry: `[withheld: record/work/fold-rg36-20261203-check.py]`.
  For the naming of the commit (added 2026-12-04): the owner's record is
  `[withheld: record/RULING-20261204-1409-rg36-bound-source-same-f7-plan.md]` (item 1).
- **Status:** PENDING until the owner names the merge commit; until then it is not in force. Written 2026-12-03,
  after pin j (`AGREED-ingress-20261203j-2fam`, definitions as of commit `1cc249cc4`), and not part of that
  pin. Not read by a checker: the two reads that this register asks for, before anything rests on an entry,
  have not been made. Folded into no definition.
  The sentence above that the entry is not read by a checker is superseded. It was true when it was written,
  and the two reads have been made since, by the planted read for pin k (2026-12-03, both checkers, both
  controls caught; record `[withheld: record/work/defcheck-pink-20261203.RESULT.md]`). It read the entry
  as it stood at commit `96130c92b` and found no defect in it. Both checkers marked the entry supported: it is
  PENDING and labelled CONVENTION, and no definition is changed for it. Both found its account of the
  session's survey ("What it will touch") accurate, and found that the entry calls the survey unchecked; that
  confirms the account, and not the survey. The read was of the entry's text and brings nothing into force:
  the entry is PENDING as before.
  Changed 2026-12-04, after pin k (`AGREED-ingress-20261203k-2fam`, definitions as of commit `96130c92b`): this
  Status now gives the planted read for pin k, where it said only that the entry was not read. Nothing else of
  the entry is changed. This change has not been read by a checker.
  Changed 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`): the
  entry is IN FORCE at every fork commit that contains `a9423fc`, and it reached fork master with `54e5158` on
  2026-12-04, as the owner named it that day (~14:09 PST). It is not in force at `1eef503`. The heading's status
  is changed, and the field "In force" is added, with its record under Recorded. Nothing else of the entry is
  changed, and the earlier text stands as history. Folded into no definition. Not read by a checker: this change.
  It lands in the next pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the change written after pin m is not read by a checker is superseded; it was true when it
  was written. Both checkers read that change (the heading's status, the field "In force", its line under Recorded
  and this Status's paragraph on it) in the planted read for pin n, round 1 (2026-12-04, every plant caught; record
  `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`), whose one real finding was elsewhere
  (`Ingress.md` A14). Round 2 (`defcheck-pinn2-20261204`) was a delta read of `Ingress.md` A14, and not of this
  entry. What round 1 read here is pinned in pin n (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`,
  recorded at commit `85f9a72d4`). Not read by a checker: this paragraph. It lands in the next pin once read.

## RG37. Union passes every event of both inputs; where the same key and payload are alive at the same time in both inputs, or more than once in either, each occurrence is in the output and the counts add (Union A1): reading (a), a CONVENTION

- **Definitions:** `Union.md`. A1 is marked "Decided by RG37, reading (a)", and the text it had is kept there
  under "The question as it stood". The section "Conventions (decided by the owner)", which had no entry,
  gains the entry "Convention RG37". It is a pointer: it gives the convention's name, where its wording lives
  and the date the owner ruled it, and it restates no rule. The paragraph that opens Rules gains two
  sentences, which say that of A1 reading (a) now holds and that A5 is still open. The text of no rule is
  changed, and nothing else of the definition.
- **Decides:**
  1. `Union.md` A1 is decided, reading (a), as a CONVENTION. In his words: "Option 1: (a), as a CONVENTION
     ruled 2026-12-03." The convention, in his words: "Union passes every event of both inputs. When the same
     key and payload are alive at the same time in both inputs, or more than once in either, each occurrence
     appears in the output and the counts add."
  2. (His item 1.) What was considered and set aside, and why. In his words: "Record in the entry that CEDR07's
     set algebra and XML:IsDisjoint were considered and set aside, and why: neither states what Union outputs
     for such inputs, and (b) would need a second choice between "once" and "max count" that no source makes."
     In `Union.md` A1, CEDR07's algebra is what is given for reading (b), and `XML:IsDisjoint` is what is
     given for reading (c).
  3. (His item 2.) Where the convention is listed. In his words: "List the convention in Union's Conventions
     section, as a pointer to its entry, like the others."
  4. (His item 3.) The scenario that the question names changes status only on a run. In his words: "The
     scenario u3-c1-class-with-no-fields-union-where changes status only on a run: both models re-derive under
     (a) and agree, then the engines are compared. A probe result is not enough to move it."
  5. (His item 4.) How an engine result that differs is reported. In his words: "The standing rule applies: an
     engine result that differs comes to me as "against CONVENTION", with the pattern stated." The standing
     rule is that of `PROCESS.md` (RG34, Decides, item 7), and the patterns are those of RG35 (Decides, item
     4).
- **Does not decide:** `Union.md` A2 (the order among events with equal sync time), A3 (the control items that
  Union emits), A4 (what `IsDisjoint` means, who sets it, and whether it changes a result) and A5 (whether
  events pass one for one, or the output may be reshaped), each of which stays open as it is written; the
  status of the scenario, which is for the run of Decides, item 4; what either engine does.
  Not folded, because it is not a reading of a definition: Decides, item 4, which binds the re-run of unit 3
  and is the session's to carry; Decides, item 5, whose rule is `PROCESS.md`'s already; and the line for this
  convention in `PROCESS.md`'s inventory of the conventions in force, which is the session's to add.
  Four things in the folded text are the fold's, and not the owner's words. First, the number. The answer
  gives none; RG36 was the last entry, and the session's reading, in the owner's record, names this one RG37.
  Second, that A5 stays open. The question put was A1 alone, and the answer chooses its reading (a). The fold
  reads the convention's first sentence, "Union passes every event of both inputs", as reading (a) of A1,
  which `Union.md` gives as "every event passes and counts add": it is of how many times a payload is in the
  output while it is alive. The fold does not read it as choosing reading (a) of A5, that each input event
  leaves as one output event with its lifetime and its physical form. So R1, R2 and the last clause of R4,
  which name A5(a) as well as A1(a), still hold only under A5(a), and `Union.md` says so. Whether the owner
  means the convention to reach A5 is his to say. Third, that readings (b) and (c) of A1 are set aside. The
  answer says that "CEDR07's set algebra and XML:IsDisjoint" were set aside, and of the readings it names (b)
  only. The fold takes the two texts for the grounds that A1 gives for (b) and for (c), and `Union.md` A1 now
  says that both readings are set aside. Fourth, the two sentences added to the opening of Rules, which are
  drawn from Decides, item 1, and from the second of these four points.
- **Basis:** a CONVENTION, by the owner's own label, decided by him. It is no reading of a source: `Union.md`
  A1 finds that no source states any of the three readings of the public operator, and the question as put
  says the same. The ground that the answer gives is that of Decides, item 2. It cites no source for reading
  (a).
- **Ruling** (the owner, 2026-12-03, answer recorded ~21:34 PST; the first of two questions, put after pin j was
  recorded). The question, by the record: "Union.A1 (Union.md): when one key and payload are alive more than
  once at one time across Union's two inputs, what does Union output? It is the only thing keeping unit 3's
  scenario u3-c1-class-with-no-fields-union-where NOT FIXED: with A1 ruled at (a), both models' remaining
  reading dependence goes away (checked on the v6 fixer's rs5 probe). No source states any reading, so
  whichever you pick is a CONVENTION, and an engine result that differs comes to you as 'against
  CONVENTION'." The answer, as the record gives it: "(a) Bag: every event passes", and then "Every event
  passes and counts add (Union R1, R3, R4). Fits C2 and RG1 (a stream keeps duplicates as separate elements)
  and INT p.18's merger; needs no merge rule the sources don't give. The scenario expects two identical events
  [1,5) {Two: 2}." Then: "Option 1: (a), as a CONVENTION ruled 2026-12-03." Then: "Wording: Union passes every
  event of both inputs. When the same key and payload are alive at the same time in both inputs, or more than
  once in either, each occurrence appears in the output and the counts add." Then four numbered items. Item 1:
  "Record in the entry that CEDR07's set algebra and XML:IsDisjoint were considered and set aside, and why:
  neither states what Union outputs for such inputs, and (b) would need a second choice between "once" and
  "max count" that no source makes." Item 2: "List the convention in Union's Conventions section, as a pointer
  to its entry, like the others." Item 3: "The scenario u3-c1-class-with-no-fields-union-where changes status
  only on a run: both models re-derive under (a) and agree, then the engines are compared. A probe result is
  not enough to move it." Item 4: "The standing rule applies: an engine result that differs comes to me as
  "against CONVENTION", with the pattern stated." Then: "Findings only, as before: no engine changes, nothing
  pushed or filed."
  (The record gives the option that was chosen and not the others. Its opening line says that each answer was
  the option's label followed by the owner's note. Its correction, appended to it at ~21:46, marks where the
  one ends and the other begins: each answer is the option's label, then the option's description as the
  session wrote it in the question, then his note, which starts at "Option 1:". So the first line is the
  label, the paragraph after it is the session's question text and not his words, and the paragraphs from
  "Option 1:" on are his. The fold that wrote this entry read the answer in that way, as in the answers of
  RG34 and RG35. Nothing in Decides or in Basis rests on that paragraph. It is the session's question text
  that says that reading (a) "Fits C2 and RG1"; `Union.md` A1 says that C2 and RG1 do not choose (a), and so
  contradicts it. The record's correction calls it the session's misstatement in the question. This entry
  leaves that sentence of A1 as it is.)
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-2134-union-a1-flush-a1.md]` (Q1). The quotations of the fold
  that wrote this entry: `[withheld: record/work/fold-rg37-38-20261203-check.py]`.
- **Status:** written 2026-12-03, after pin j (`AGREED-ingress-20261203j-2fam`, definitions as of commit
  `1cc249cc4`), and not part of that pin. Not read by a checker: the two reads that this register asks for,
  before anything rests on an entry, have not been made. Folded into `Union.md` (Conventions, the opening of
  Rules, and A1) on 2026-12-03; that text has not been read by a checker either.
  The two statements above, that the entry and the text folded into `Union.md` are not read by a checker, are
  superseded. They were true when they were written, and the two reads have been made since, by the planted
  read for pin k (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pink-20261203.RESULT.md]`). It read the entry and that text as they
  stood at commit `96130c92b`, and found no real defect in either. Both checkers marked the entry supported:
  it matches the owner's note, neither Decides nor Basis rests on the option's description, and the
  quotations match the owner's words, allowing for reflow. Both found that `Union.md` A5 is rightly left open.
  The planted error in one checker's copy was in the opening of Rules of `Union.md`, which read there "reading
  (b) now holds" for "reading (a) now holds". That checker caught it, and its one count against this entry,
  that the entry's account of that opening differs from the copy, rests on the planted error alone. Both
  checkers noted that the question which the Ruling quotes could not be certified word for word against the
  file of the owner's words that they were given, which summarises it: a limit of the evidence given, not a
  defect. One checker noted a clause in the parenthesis that closes Ruling, that the record "does not mark
  where the one ends and the other begins". That was true of the record when the entry was written, and the
  correction appended to the record at ~21:46 marks it since: a stale clause, not a defect of the decision.
  The first change of 2026-12-04, given next, corrects the clause.
  Changed 2026-12-04, after pin k (`AGREED-ingress-20261203k-2fam`, definitions as of commit `96130c92b`): the
  parenthesis that closes Ruling now gives the record's correction, where it said that the record does not
  mark the parts of an answer. Changed again the same day, by a second fold: this Status now gives the planted
  read for pin k, where it said only that the entry and the text in `Union.md` were not read. Nothing else of
  the entry is changed. Not read by a checker: neither change.

## RG38. The ToStreamable array forms apply the same default flush policy as the other forms of the same kind of stream: FlushOnLowWatermark for F2 and F5, a part "ruled, not checked", and FlushOnPunctuation for F4 (FlushPolicy A1): reading (a), a CONVENTION; extended to F7, FlushOnPunctuation, a part "ruled, not checked" (added by ruling of 2026-12-04)

- **Definitions:** `FlushPolicy.md`. A1 is marked "Decided by RG38, reading (a)", with the label "ruled, not
  checked" on the part for F2 and F5, and the text it had is kept there under "The question as it stood". The
  section "Conventions (decided by the owner)" gains the entry "Convention RG38". It is a pointer: it gives
  the convention's name, where its wording lives and the date the owner ruled it, and it restates no rule.
  The sentence that opens that section now counts two conventions where it counted one. Three places left
  their point to A1, and each now says which reading holds: R5 ("Whether F2 and F5 apply it: A1."), R9 ("They
  leave open whether an array form flushes at all (A1)") and the edge case "An explicit low watermark at the
  first item" ("In F2, whether R5 applies is A1."). Nothing else of the definition is changed.
  Added by ruling of 2026-12-04, for the extension to F7: `FlushPolicy.md` and `Ingress.md`. In `FlushPolicy.md`,
  A1's passage "Decided by RG38" names F7 and says that the question as it stood did not; the entry "Convention
  RG38" gains a sentence for the extension; R9 says that F7 applies the policy of R3 as F4 does, and points to
  `Ingress.md` A14 for a punctuation supplied to F7; Parameters says that F7 declares no flush parameter; and the
  opening names the forms F1 to F7. In `Ingress.md`, the section "Conventions (decided by the owner)" gains the
  entry "Convention RG38, as extended to F7", a pointer like the entry in `FlushPolicy.md`, and its opening sentence
  counts that entry as an eighth; R21, which is new with F7, says which policy F7 applies; and A14, also new, uses
  the extension in a step that it does not make a rule. Nothing that those files said of F2, F4 or F5 is changed.
- **Decides:**
  1. `FlushPolicy.md` A1 is decided, reading (a), as a CONVENTION. In his words: "Option 1: (a), as a
     CONVENTION ruled 2026-12-03." The convention, in his words: "the ToStreamable array forms apply the same
     default flush policy as the other forms of the same kind of stream: FlushOnLowWatermark for F2 and F5,
     FlushOnPunctuation for F4."
  2. (His item 1.) The part for F2 and F5 is labelled "ruled, not checked". In his words: "This scenario
     checks F4 only. Label the F2 and F5 part "ruled, not checked" until a scenario exercises it." The
     scenario is u3-f4-wallclock-1s-flush, which the question names.
  3. (His item 2.) A check to be made before the fold. In his words: "Before folding, confirm that the F2 and
     F5 part does not contradict RG20 (no control items on F2 and F5 other than completion's and supplied
     ones). My understanding is that a flush policy decides when output is delivered and creates no control
     item. If the definition says otherwise, stop and bring it to me." The check was made and found no
     contradiction; it is given under "The check", below.
  4. (His item 3.) What is reported beside the scenario's verdict. In his words: "Because (a) allows a
     punctuation at any time in this scenario, report every punctuation each engine delivers, with its time,
     as an observation beside the verdict. It is not a DIFF. I want to see whether the engines in fact follow
     a narrower pattern, such as reading (c)."
  5. (His item 4.) What was considered and set aside, and why. In his words: "Record that (b) and (c) were
     considered and set aside, and why: no source states either, and (a) needs no rule the sources lack."
  6. (His item 5.) Where the convention is listed, and how an engine result that differs is reported. In his
     words: "List the convention in FlushPolicy's Conventions section as a pointer to its entry. The standing
     rule applies: a differing engine result comes to me as "against CONVENTION", with the pattern stated."
     The standing rule is that of `PROCESS.md` (RG34, Decides, item 7), and the patterns are those of RG35
     (Decides, item 4).
  7. (Added by ruling of 2026-12-04; his opening line and his item 1.) The convention is extended to F7, the form of
     `Ingress.md` that takes segments of `StreamEvent<TPayload>` values on a stream that is not partitioned, added
     to `Ingress.md` on 2026-12-04: F7 applies `FlushOnPunctuation`. In his words: "Option 1: FlushOnPunctuation for
     F7, as a CONVENTION." And: "Extend RG38 to F7 and mark the extension "added by ruling of 2026-12-04", so the
     entry shows what I ruled and when."
  8. (Added by ruling of 2026-12-04; the first sentence of his item 2.) The part for F7 is labelled "ruled, not
     checked". In his words: "Label the F7 part "ruled, not checked"."
  9. (Added by ruling of 2026-12-04; his item 3.) Where the extension is listed. In his words: "List it in F7's
     Conventions section as a pointer to RG38, like the others." F7 is defined in `Ingress.md`, and the pointer is
     in that file's Conventions section.
- **The check** (of Decides, item 3; the session's, made before the fold by reading `FlushPolicy.md`, and not
  by a run of an engine). Three places of `FlushPolicy.md` agree with the owner's understanding. R2: "A flush
  is not a stream event: it is neither a data event nor a control item, and it is never a delivered item."
  The section "Event form": "A flush creates no event and changes none (R2)." R5: it is the low watermark
  that causes the flush, "each low watermark that is ingressed or generated also sends a flush through the
  query", and with R7 no periodic policy generates one, "so a generated low watermark can arise only at
  completion". So a flush policy that F2 and F5 apply adds no control item to the supplied ones and
  completion's, and the part for F2 and F5 does not contradict RG20. The fold that wrote this entry read the
  three places and found them as the session gives them.
- **Does not decide:** `FlushPolicy.md` A2 (whether a punctuation of one partition causes a flush under
  `FlushOnLowWatermark`) and A3 (a control item that does not advance time), each of which stays open as it
  is written; which control items are delivered on an array form, which is for `Ingress.md` and
  `OnCompletedPolicy.md`, with conventions RG20 and RG12; the values that `FlushPolicy.md` leaves open; the
  verdict of the scenario; what either engine does.
  Not folded, because it is not a reading of a definition: Decides, item 4, which binds the re-run of unit 3
  and is the session's to carry; the second sentence of his item 5 (Decides, item 6), whose rule is
  `PROCESS.md`'s already; and the line for this convention in `PROCESS.md`'s inventory of the conventions in
  force, which is the session's to add.
  Five things in the folded text are the fold's, and not the owner's words. First, the number. The answer
  gives none; the session's reading, in the owner's record, names this entry RG38, after RG37. Second, which
  forms are "the other forms of the same kind of stream". The fold reads the kinds as partitioned and not
  partitioned: for F2 and F5 the other form is F6, which declares `FlushOnLowWatermark`, and for F4 the other
  forms are F1 and F3, which declare `FlushOnPunctuation` (`FlushPolicy.md`, Parameters). Third, that the
  rules of `FlushPolicy.md` for those two policies then govern the array forms: R3 and R4 for F4, and R5 for
  F2 and F5. The convention names the policies and no rule; the sentences now in R5, R9 and the edge case say
  which rule applies. Fourth, where the label "ruled, not checked" is written: in the heading of this entry,
  in A1, in the pointer entry, and in R5, R9 and the edge case where they speak of F2 or F5. The answer says
  to label "the F2 and F5 part" and names no place. Fifth, that readings (b) and (c) are set aside for F2 and
  F5 and for F4 alike. A1 gives a reading (b) and a reading (c) for each, and the answer does not tell them
  apart.
  Added by ruling of 2026-12-04, for the extension to F7. Not decided by it: which control items are delivered on
  F7, which is for `Ingress.md` (its A4, open for F7, and its A14) and for `OnCompletedPolicy.md`; anything else of
  `FlushPolicy.md`; what either engine does. Not folded, because it is not a reading of a definition: the rest of
  his item 2, which is about scenarios and is the session's to answer; and the line for the extension in
  `PROCESS.md`'s inventory of the conventions in force, which is the session's to add. Three things in the text
  folded for F7 are the fold's, and not the owner's words. First, which rules then govern F7: R3 and R4 of
  `FlushPolicy.md`, as for F4; the answer names the policy and no rule. Second, where the label "ruled, not checked"
  is written for F7: in the heading of this entry, in A1 and R9 of `FlushPolicy.md`, in the two pointer entries, and
  in R21 and A14 of `Ingress.md`. Third, that "F7's Conventions section" is the Conventions section of `Ingress.md`
  (Decides, item 9).
- **Basis:** a CONVENTION, by the owner's own label, decided by him. It is no reading of a source:
  `FlushPolicy.md` A1 finds that no source says which policy the array forms apply, and the question as put
  says the same. The ground that the answer gives is that of Decides, item 5: "no source states either, and
  (a) needs no rule the sources lack."
  Added by ruling of 2026-12-04: the extension to F7 is a CONVENTION too, by the owner's own label, decided by him.
  It is no reading of a source: F7 declares no `flushPolicy` [XML:ToStreamable; XML:RegisterInput], and the answer
  cites no source and gives no further ground.
- **Ruling** (the owner, 2026-12-03, answer recorded ~21:34 PST; the second of the two questions of RG37). The
  question, by the record: "FlushPolicy.A1 (FlushPolicy.md): which flush policy do the ToStreamable array
  forms (F2, F4, F5) apply, since they declare no flushPolicy? It is the only thing keeping unit 3's
  u3-f4-wallclock-1s-flush NOT FIXED (one model is reading-dependent on it; with A1 ruled at (a) nothing is
  left). In this scenario the readings differ only in which punctuations the expectation allows: (a) allows a
  punctuation at any time, (c) only at the last payload's time; both require that one. No source says, so
  this too is a CONVENTION." The answer, as the record gives it: "(a) Same defaults", and then "The array
  forms use the same defaults as the other forms: FlushOnLowWatermark ("the default policy for partitioned
  streams") for F2 and F5, FlushOnPunctuation for F4. Nothing in the sources suggests array forms differ."
  Then: "Option 1: (a), as a CONVENTION ruled 2026-12-03." Then: "Wording: the ToStreamable array forms apply
  the same default flush policy as the other forms of the same kind of stream: FlushOnLowWatermark for F2 and
  F5, FlushOnPunctuation for F4." Then five numbered items. Item 1: "This scenario checks F4 only. Label the
  F2 and F5 part "ruled, not checked" until a scenario exercises it." Item 2: "Before folding, confirm that
  the F2 and F5 part does not contradict RG20 (no control items on F2 and F5 other than completion's and
  supplied ones). My understanding is that a flush policy decides when output is delivered and creates no
  control item. If the definition says otherwise, stop and bring it to me." Item 3: "Because (a) allows a
  punctuation at any time in this scenario, report every punctuation each engine delivers, with its time, as
  an observation beside the verdict. It is not a DIFF. I want to see whether the engines in fact follow a
  narrower pattern, such as reading (c)." Item 4: "Record that (b) and (c) were considered and set aside, and
  why: no source states either, and (a) needs no rule the sources lack." Item 5: "List the convention in
  FlushPolicy's Conventions section as a pointer to its entry. The standing rule applies: a differing engine
  result comes to me as "against CONVENTION", with the pattern stated." Then: "Findings only, as before: no
  engine changes, nothing pushed or filed."
  (As at RG37: the record gives the option that was chosen and not the others, and its correction, appended to
  it at ~21:46, marks the parts of each answer. The first line is the option's label, the paragraph after it
  is the option's description as the session wrote it in the question and not his words, and the paragraphs
  from "Option 1:" on are his note. Nothing in Decides or in Basis rests on that paragraph.)
  Added by ruling of 2026-12-04, the extension to F7 (the owner, 2026-12-04, answer recorded ~10:32 PST; the first of
  three questions). The question, by the record: "FlushPolicy A1 for the new Ingress form F7 (ToStreamable /
  RegisterInput over an array of non-partitioned StreamEvents; it takes no flush parameter). Your 12-03 ruling
  (RG38) reads 'the ToStreamable array forms apply the same default flush policy as the other forms of the same kind
  of stream: FlushOnLowWatermark for F2 and F5, FlushOnPunctuation for F4'. Its list names F2, F5 and F4 only, and
  F7 was not defined then, so I read it as not covering F7. What holds for F7?" The answer, which by the record is
  his own text and not an option's label and description: "Option 1: FlushOnPunctuation for F7, as a CONVENTION."
  Then three numbered items. Item 1: "Extend RG38 to F7 and mark the extension "added by ruling of 2026-12-04", so
  the entry shows what I ruled and when." Item 2 opens: "Label the F7 part "ruled, not checked"." Its other
  sentences are about scenarios; they are in the record and are not quoted here. Item 3: "List it in F7's
  Conventions section as a pointer to RG38, like the others." Then: "Findings only, as before: no engine changes,
  nothing pushed or filed."
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261203-2134-union-a1-flush-a1.md]` (Q2). The session's check of his
  item 2 is recorded here, under "The check". The quotations of the fold that wrote this entry:
  `[withheld: record/work/fold-rg37-38-20261203-check.py]`.
  For the extension to F7 (added by ruling of 2026-12-04): the owner's record is
  `[withheld: record/RULING-20261204-1032-f7-flush-batch-egress-cache.md]` (Q1). The quotations of the
  fold that wrote the extension: `[withheld: record/work/fold-f7-20261204-check.py]`.
- **Status:** written 2026-12-03, after pin j (`AGREED-ingress-20261203j-2fam`, definitions as of commit
  `1cc249cc4`), and not part of that pin. Not read by a checker: the two reads that this register asks for,
  before anything rests on an entry, have not been made. The part for F2 and F5 is "ruled, not checked",
  until a scenario exercises it (Decides, item 2). Folded into `FlushPolicy.md` (Conventions, R5, R9, the
  edge case "An explicit low watermark at the first item", and A1) on 2026-12-03; that text has not been read
  by a checker either.
  The two statements above, that the entry and the text folded into `FlushPolicy.md` are not read by a
  checker, are superseded. They were true when they were written, and the two reads have been made since, by
  the planted read for pin k (2026-12-03, both checkers, both controls caught; record
  `[withheld: record/work/defcheck-pink-20261203.RESULT.md]`). It read the entry and that text as they
  stood at commit `96130c92b`, and found no real defect in either. The record gives the entry as supported by
  both checkers: it matches the owner's note, neither Decides nor Basis rests on the option's description,
  and the quotations match the owner's words, allowing for reflow. As the two reports were returned, one
  checker marked the entry supported. The other marked it not supported, on the planted error in its copy
  alone: R5 of `FlushPolicy.md` read there "F4 and F5 apply it" for "F2 and F5 apply it", against this
  entry's account of R5. That checker found the convention itself faithful. The check of Decides, item 3
  ("The check": R2, the section "Event form" and R5 of `FlushPolicy.md`, with RG20 left intact), was
  confirmed by both, with R7 excluding the periodic generation of a low watermark. Both checkers noted that
  the question which the Ruling quotes could not be certified word for word against the file of the owner's
  words that they were given, which summarises it: a limit of the evidence given, not a defect. The stale
  clause that one checker noted at RG37 (Status) reached this entry through the words "As at RG37" in the
  parenthesis that closes Ruling; the first change of 2026-12-04, given next, corrects it. The read was of
  the text and exercised no scenario: the part for F2 and F5 is "ruled, not checked" as before.
  Changed 2026-12-04, after pin k (`AGREED-ingress-20261203k-2fam`, definitions as of commit `96130c92b`): the
  parenthesis that closes Ruling now gives the record's correction, as at RG37. Changed again the same day, by
  a second fold: this Status now gives the planted read for pin k, where it said only that the entry and the
  text in `FlushPolicy.md` were not read. Nothing else of the entry is changed. Not read by a checker: neither
  change.
  Changed 2026-12-04, after pin l (`AGREED-ingress-20261204l-2fam`, definitions as of commit `93afadf1d`), by the
  fold that added F7 to `Ingress.md`: the extension to F7 is added, by ruling of 2026-12-04. The heading,
  Definitions, Decides (items 7 to 9), Does not decide, Basis, Ruling and Recorded each gain text marked as added by
  that ruling, and nothing that the entry said before is removed or reworded. The part for F7 is "ruled, not
  checked". Folded into `FlushPolicy.md` (the opening, Parameters, the entry "Convention RG38", R9 and A1) and
  `Ingress.md` (Conventions, R21 and A14) on 2026-12-04. Not read by a checker: neither the extension nor that text.
  They land in the next pin, pin m, once read.
  Added 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`). First,
  the statement above that the extension and that text are not read by a checker is superseded; it was true when
  it was written. Both checkers read them in the planted read for pin m, round 1 (2026-12-04, every plant caught;
  record `[withheld: record/work/defcheck-pinm-20261204.RESULT.md]`), whose one real finding was elsewhere
  (RG42 and `Cache.md` A2). They are pinned in pin m (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`,
  recorded at commit `eafd54a1c`). The read was of the text and exercised no scenario: the part for F7 is "ruled,
  not checked" as before, and so is the part for F2 and F5. Second, the words "its A4, open for F7", in the
  paragraph of Does not decide that the extension added, are superseded; they were true when they were written.
  `Ingress.md` A4 is decided for F7 since, by RG20 as extended to F7 (added by ruling of 2026-12-04, ~13:56). The
  extension of this entry still decides nothing about which control items are delivered on F7. Not read by a
  checker: this addition. It lands in the next pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the addition written after pin m is not read by a checker is superseded; it was true when it
  was written. Both checkers read that addition in the planted read for pin n, round 1 (2026-12-04, every plant
  caught; record `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`), whose one real finding was
  elsewhere (`Ingress.md` A14). Round 2 (`defcheck-pinn2-20261204`) was a delta read of `Ingress.md` A14, and not
  of this entry. What round 1 read here is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). The read was of the
  text and exercised no scenario: each label "ruled, not checked" in this entry stands as before. Not read by a
  checker: this paragraph. It lands in the next pin once read.

## RG39. A lambda does not change its argument; a query whose lambda changes its payload is outside the definitions, and its result is UNSPECIFIED in every mode (fork issue #112): a PRECONDITION, ruled by the owner on 2026-12-04

- **Definitions:** every definition whose operator takes a lambda: a predicate, a selector, a key selector, or any
  other function argument that a query passes. There are 21, found by reading the Signature and the Parameters of
  every definition file. With the function arguments that each declares, they are: `Aggregate.md` (`aggregate`,
  `aggregate1` to `aggregateN`, `merger`); `AlterEventDuration.md` (`durationSelector`, which is given times and no
  payload); `Average.md` (`selector`); `ClipEventDuration.md` (`leftKeySelector`, `rightKeySelector`); `Detect.md`
  (`pattern`; the expressions given to an automaton's arcs and to the fluent builder's elements, such as `fence`,
  `transfer`, `condition` and `aggregator`; and `firstMatch`, `secondMatch` and `resultSelector` of
  `FollowedByImmediate`); `GroupApply.md` (`keySelector`, `applyFunc`, `resultSelector`); `Ingress.md` (form F5
  only: `partitionExtractor`, `startEdgeExtractor`, `endEdgeExtractor`); `Join.md` (`leftKeySelector`,
  `rightKeySelector`, `resultSelector`); `Max.md` and `Min.md` (`selector`, `comparer`); `PercentileContinuous.md`
  and `PercentileDiscrete.md` (`selector`, `comparer`); `Pivot.md` (`initializer`, `keySelector`,
  `attributeSelector`, `valueSelector`, `aggregate`); `Reduce.md` (`mapper`, `keySelector`, `reducer`,
  `resultSelector`); `Select.md` (`selector`, `initializer`, `newColumnFormulas`, `fieldSelectorN`,
  `fieldInitializerN`); `SetProperty.md` (`equalsExpr`, `getHashCodeExpr`, `selectorExpr`, and in R13
  `sortFieldsSelector` and the `Expression<Comparison<TPayload>>` that `PayloadComparer` takes); `Sum.md`
  (`selector`); `TopK.md` (`selector`, `orderer`, `comparer`); `Unpivot.md` (`initializer`, `keySelector`,
  `attributeSelector`, `valueSelector`); `Where.md` (`predicate`); and `WhereNotExists.md` (`leftKeySelector`,
  `rightKeySelector`, `postPredicate`).
  The Parameters section of each of the 21 gains one paragraph, a pointer to this entry and to RG40: "Preconditions
  on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner, 2026-12-04). A pointer, not a
  restatement: the wording is there." In `Ingress.md` the paragraph says "to F5 (`partitionExtractor`,
  `startEdgeExtractor`, `endEdgeExtractor`)" where the others say "to it". It restates no rule. The text of no rule
  and of no ambiguity is changed, and nothing else of any definition.
  The other definition files declare no function argument and are not changed: `Chop.md`, `Count.md`,
  `ExtendLifetime.md`, `FlushPolicy.md`, `HoppingWindowLifetime.md`, `OnCompletedPolicy.md`, `PointAtEnd.md`,
  `RepetitiveHoppingWindowLifetime.md`, `SessionTimeoutWindow.md`, `TimelinePolicy.md`, `TumblingWindowLifetime.md`
  and `Union.md`. `_temporal-model.md` defines no operator, and is not changed.
- **Overrides:** no rule. Where the Parameters of a definition say that the sources state no restriction on a
  lambda, that is still true of the sources: the precondition is the owner's.
  What this entry governs is the open status, for the one case it names, of each ambiguity that leaves uncovered a
  lambda that is not a pure function or that has side effects: `Where.md` A2; `Select.md` A2; `Join.md` A7, and with
  it `ClipEventDuration.md` A6 and `WhereNotExists.md` A6; `Sum.md` A8, and with it `Average.md` A8, `Max.md` A4,
  `Min.md` A4, `TopK.md` A8, `PercentileContinuous.md` A8 and `PercentileDiscrete.md` A8; `GroupApply.md` A4;
  `Aggregate.md` A3 and A6; `Pivot.md` A8; `Reduce.md` A7; and `Unpivot.md` A6. A query whose lambda changes its
  payload is not a case that any of them leaves open, with readings to choose among: it is outside the definitions,
  and its result is UNSPECIFIED in every mode. (`AlterEventDuration.md` A6 is of a selector that is given times and
  no payload, so the case does not arise for it.)
  Not decided, and open as each is written: everything else in those ambiguities. That is how often a lambda is
  evaluated; a lambda that throws, of which RG40 reaches a part; a lambda that returns null; and a lambda that is
  not a function of the value it is given in some way other than by changing it, such as one that reads other state,
  or one that answers differently on a second evaluation. The ruling says that a predicate, selector or key selector
  "is a function of the value it is given". The consequence, outside the definitions and UNSPECIFIED, it states for
  "A query whose lambda changes its payload". Whether the consequence reaches those other ways is the owner's to
  say, and the fold does not extend it. The ruling's first sentence speaks of a lambda's argument and its third of
  the payload. The fold keeps each word where he put it, and does not say whether an argument that is not a payload
  (a key, a time, a register, an aggregate's result) is reached. Nor does this entry decide what either engine does.
  The sentence on UNSPECIFIED of RG11, RG17, RG19 and RG23 was ruled for the order of items with equal sync times,
  and it is not carried over to this entry. Here it is the query's result that is UNSPECIFIED, in his words.
  Not folded, because it is not a reading of a definition: his items d and e, on the scenarios of the corpus, which
  are the session's to carry; and the answer to "Tell me which pin they land in" (item b), which is the session's to
  give, from the Status below. (Added by ruling of 2026-12-06: the corpus work that items d and e ask for, listing
  scenarios and confirming expected results, stays unfolded. The scope of item e under the ruling of 2026-12-06 is
  noted at item e, in the note so marked in Ruling below.)
  Three things in this entry are the fold's, and not the owner's words. First, the number. His item a says "the next
  free numbers", and RG38 was the last entry; ruling 1 is RG39 and ruling 2 is RG40. Second, the list of the 21
  definitions and the list of the ambiguities, each made by reading the definition files. Third, the wording of the
  pointer.
- **Ruling** (the owner, 2026-12-04, received ~10:13 PST; the first of two rulings in one text). The text opens: "Two
  rulings from the fork's documentation session, both made 2026-12-04. They set preconditions on the lambdas a query
  passes to an operator. Nothing to act on in the engine." Ruling 1: "A lambda does not change its argument. A
  predicate, selector or key selector is a function of the value it is given. A query whose lambda changes its
  payload is outside the definitions: its result is UNSPECIFIED in every mode, and the modes are not required to
  agree on it. (Fork issue #112.)" Ruling 2 is quoted at RG40. Then: "What I want from you:", and five items. Item
  a: "Record both in RULINGS.md under the next free numbers, as preconditions ruled by me on 2026-12-04. They are
  not conventions about an output, so the "against CONVENTION" rule does not apply. An UNSPECIFIED result backs no
  DIFF and is not a finding." Item b: "In the next status fold, add a pointer to both in the definition of every
  operator that takes a lambda. Tell me which pin they land in." Item c: "Keep the engine's behaviour on such
  queries out of every text a blind author or checker reads. The rulings rest on what an operator is defined over,
  not on what either engine does." Item d: "List every scenario in the corpus whose lambda changes its payload, or
  reads a member of a payload that can be null without guarding it. Say whether any verdict recorded so far depends
  on one. Such scenarios are withdrawn as judged cases; keep them on record as observations." Item e: "For 2, list
  any scenario whose query asks for an exception, and confirm its expected result is the exception." (Added by
  ruling of 2026-12-06: under that ruling the exception is the expected result only where no null read is
  established for the query. Where a null read is established, the result is UNSPECIFIED: the exception is
  permitted, not required. See RG40, the paragraph "Added by ruling of 2026-12-06".) Then: "Findings
  only, as before: no engine changes, nothing pushed or filed."
  (By the record, the text arrived pasted into his message, the session asked whether to act on it, and his answer
  was an option's label: "Yes, do a to e (Recommended)". The label is his choice. The option's description is the
  session's text and not his words; it is not quoted here, and nothing in this entry rests on it. The quotations
  above are reflowed, and their words are the record's.)
- **Basis:** a PRECONDITION, by the owner's own label, decided by him: "preconditions ruled by me on 2026-12-04"
  (item a). It says what an operator is defined over, and by item c that is what it rests on: "The rulings rest on
  what an operator is defined over, not on what either engine does." It is no reading of a source, and the ruling
  cites none. It names fork issue #112 and says nothing more of it.
  It is not a CONVENTION, and it is entered in no definition's Conventions section. In his words (item a): "They are
  not conventions about an output, so the "against CONVENTION" rule does not apply. An UNSPECIFIED result backs no
  DIFF and is not a finding." The rule that does not apply is the standing rule of `PROCESS.md` (RG34, Decides, item
  7; RG35, Decides, item 4). So the result of a query whose lambda changes its payload backs no DIFF and is not a
  finding.
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261204-1013-lambda-preconditions.md]`. The quotations of the fold that wrote
  this entry: `[withheld: record/work/fold-lambda-20261204-check.py]`.
- **Status:** written 2026-12-04, after pin l (`AGREED-ingress-20261204l-2fam`, definitions as of commit
  `93afadf1d`), and not part of that pin. Not read by a checker: the two reads that this register asks for, before
  anything rests on an entry, have not been made. Folded as a pointer into the Parameters section of each of the 21
  definitions named above, on 2026-12-04; that text has not been read by a checker either. The entry and the
  pointers land in the next pin, pin m, once they are read.
  Added 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`): the two
  statements above, that the entry and the pointers are not read by a checker, are superseded; they were true when
  they were written. Both checkers read the entry and the pointers in the planted read for pin m, round 1
  (2026-12-04, every plant caught; record `[withheld: record/work/defcheck-pinm-20261204.RESULT.md]`), whose
  one real finding was elsewhere (RG42 and `Cache.md` A2). They are pinned in pin m
  (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`, recorded at commit `eafd54a1c`). Not read by a
  checker: this addition. It lands in the next pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the addition written after pin m is not read by a checker is superseded; it was true when it
  was written. Both checkers read that addition in the planted read for pin n, round 1 (2026-12-04, every plant
  caught; record `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`), whose one real finding was
  elsewhere (`Ingress.md` A14). Round 2 (`defcheck-pinn2-20261204`) was a delta read of `Ingress.md` A14, and not
  of this entry. What round 1 read here is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). Not read by a
  checker: this paragraph. It lands in the next pin once read.
  Added 2026-12-06: this entry gained a note at item e, in Ruling, marked "Added by ruling of 2026-12-06", by the
  owner's ruling of that date, which is recorded at RG40; and a qualification so marked in Overrides, at the
  sentence that says his items d and e are not folded. Nothing else of the entry is changed. Not read by a checker:
  that note, that qualification and this line.
  Corrected 2026-12-06, after pin s's read, round 3 (record `[withheld: record/work/defcheck-pins3-20261206.RESULT.md]`):
  the line above was wrong to call the note at item e unread. Both readers had read it in round 2 (record
  `[withheld: record/work/defcheck-pins2-20261206.RESULT.md]`), and found it right. The qualification and the line
  above were read in round 3, every plant caught, and found right but for that one point. Not read by a checker: this
  correction.

## RG40. Where evaluating a lambda fails because it reads through a null payload, the result is UNSPECIFIED; where the query's text asks for the failure, as with checked arithmetic or an explicit throw, the exception is the expected result (fork issue #179): a PRECONDITION, ruled by the owner on 2026-12-04

- **Definitions:** the 21 definitions of RG39, each of which takes a lambda; the list, with the function arguments
  of each, is there. The paragraph that each gained in its Parameters section points to this entry as to RG39, and
  its words are given there. The text of no rule and of no ambiguity is changed, and nothing else of any definition.
- **Overrides:** no rule. What this entry governs is the open status, for the two cases it names, of each ambiguity
  that leaves uncovered a lambda that throws, or a null payload that reaches a lambda: `Where.md` A3; `Select.md`
  A5; `Join.md` A7, and with it `ClipEventDuration.md` A6 and `WhereNotExists.md` A6; `Sum.md` A8, and with it
  `Average.md` A8, `Max.md` A4, `Min.md` A4, `TopK.md` A8, `PercentileContinuous.md` A8 and `PercentileDiscrete.md`
  A8; `GroupApply.md` A4; `Aggregate.md` A3; `AlterEventDuration.md` A6; `Pivot.md` A8; `Reduce.md` A7; and
  `Unpivot.md` A6. `_temporal-model.md` M31 points to `Where.md` A3 and `Join.md` A7 for a null payload that reaches
  `Where` or `Join` from inside a query.
  The first case: where evaluating a lambda fails because it reads through a null payload, the result is
  UNSPECIFIED, and none of those ambiguities leaves that case open, with readings to choose among. The second case:
  where the query's text asks for the failure, the exception is the expected result, and the ruling's words govern
  over any reading of those ambiguities that would give another. (Added by ruling of 2026-12-06: this sentence holds
  only for a query in which no null read is established; see the paragraph "Added by ruling of 2026-12-06", below.)
  His examples of such a text are "checked arithmetic or an explicit throw".
  Not decided, and open as each is written: everything else in those ambiguities, and the following. Whether a null
  payload that reaches an operator is given to its lambda at all (`Join.md` A7, its third question; `Max.md` and
  `Min.md`, R8 and A5): the ruling speaks of the case "Where evaluating a lambda fails", and does not say when a
  lambda is evaluated. A lambda that fails on an input for another reason, where the query's text does not ask for
  the failure: the ruling is headed "A lambda that fails on an input", and the consequence, UNSPECIFIED, it states
  for a failure "because it reads through a null payload". Whether the consequence reaches other failures is the
  owner's to say, and the fold does not extend it. Which texts ask for a failure, beyond his two examples, the
  ruling does not say. Which exception is the expected one: the ruling names no type, and this entry adds none. What
  "reads through a null payload" covers: his item d speaks of a lambda that "reads a member of a payload that can be
  null without guarding it", and this entry adds no gloss of its own. Model M31, on a null payload at ingress, and
  the aggregates' rules for null values, are as they were. Nor does this entry decide what either engine does.
  The sentence on UNSPECIFIED of RG11, RG17, RG19 and RG23 is not carried over to this entry, as at RG39. Not
  folded, because it is not a reading of a definition: his items d and e, as at RG39. (Added by ruling of
  2026-12-06: the corpus work that items d and e ask for, listing scenarios and confirming expected results, stays
  unfolded. The scope of item e under the ruling of 2026-12-06 is noted at item e, in the note so marked in Ruling
  below.) The number, the two lists and the wording of the pointer are the fold's, as at RG39.
- **Ruling** (the owner, 2026-12-04, received ~10:13 PST; the second of the two rulings of RG39's text). Ruling 2: "A
  lambda that fails on an input. Where evaluating a lambda fails because it reads through a null payload, the result
  is UNSPECIFIED. The exception is a query whose text asks for the failure, such as checked arithmetic or an
  explicit throw: there the exception is the expected result. (Fork issue #179.)" The opening of the text, its items
  a to e and its close are quoted at RG39. Item a governs this entry as it governs RG39: "Record both in RULINGS.md
  under the next free numbers, as preconditions ruled by me on 2026-12-04. They are not conventions about an output,
  so the "against CONVENTION" rule does not apply. An UNSPECIFIED result backs no DIFF and is not a finding." Item e
  is about this ruling: "For 2, list any scenario whose query asks for an exception, and confirm its expected result
  is the exception." (Added by ruling of 2026-12-06: under that ruling the exception is the expected result only
  where no null read is established for the query. Where a null read is established, the result is UNSPECIFIED: the
  exception is permitted, not required. See the paragraph "Added by ruling of 2026-12-06", below.)
  (As at RG39: his answer was the option's label, "Yes, do a to e (Recommended)", which is his choice; the option's
  description is the session's text, is not quoted, and nothing in this entry rests on it. The quotations are
  reflowed, and their words are the record's.)
- **Added by ruling of 2026-12-06** (the owner, 2026-12-06; one question, on a query for which both of this entry's
  cases hold; the time that the session's record gives, "~20:00 PST", is the session's estimate of when the answer
  came, and no record of the owner's gives a time). The question is given here as the session's record abridges it,
  and not as it was asked: "when BOTH are established for one query (a lambda reads through a null payload AND the
  requested failure is reached), which reading?" The record marks those words "Question, abridged", and names the
  file that holds the question in full. Three options were offered, by the record: "Request wins (Recommended)",
  "Leave it open" and "Null read wins". The answer, verbatim by the record, and in full: "Null read wins.
  Where a null read is established for a query, the result is UNSPECIFIED, even if the query's text also asks for a
  failure and that failure is reached. The exception sentence of RG40 governs a query in which no null read is
  established. My ground is item d of the same ruling of 2026-12-04: a scenario whose lambda "reads a member of a
  payload that can be null without guarding it" is withdrawn as a judged case. That holds whatever else the query
  asks for. An UNSPECIFIED result permits the exception, so nothing that round 15 does is forbidden. It is only no
  longer required. Record this under RG40 as "added by ruling of 2026-12-06", with the checker's read as usual. The
  change to Lambda.hs and its laws goes in round 16 and waits behind the core. Findings only, as before: no engine
  changes, nothing pushed or filed."
  (The quotations are reflowed, and their words are the record's; those of the question are the record's
  abridgment, and not the owner's or the question's own. The answer is in four paragraphs there: the first
  ends at "is established.", the second at "longer required.", the third at "behind the core.". The options are the
  session's text, and nothing in this paragraph rests on them: it rests on the sentences of the answer. By the
  record, round 15 and round 16 are rounds of formal batch 3, in which the question arose.)
  **Decides:** in his words, "Where a null read is established for a query, the result is UNSPECIFIED, even if the
  query's text also asks for a failure and that failure is reached. The exception sentence of RG40 governs a query
  in which no null read is established." So where a null read is established for a query, and the query's text also
  asks for a failure, and that failure is reached, the result is UNSPECIFIED. The exception sentence is that of
  ruling 2, quoted at Ruling above: "The exception is a query whose text asks for the failure, such as checked
  arithmetic or an explicit throw: there the exception is the expected result." It governs a query in which no null
  read is established, and so does each sentence that restates it or rests on it. In this entry those are the second
  case of Overrides and the last sentence of Basis. In the text of 2026-12-04 it is item e, "For 2, list any
  scenario whose query asks for an exception, and confirm its expected result is the exception", which is quoted at
  Ruling above and at RG39. Each of the four places carries a note so marked.
  **Ground,** in his words: "My ground is item d of the same ruling of 2026-12-04: a scenario whose lambda "reads a
  member of a payload that can be null without guarding it" is withdrawn as a judged case. That holds whatever else
  the query asks for." Item d, as RG39 gives it: "List every scenario in the corpus whose lambda changes its
  payload, or reads a member of a payload that can be null without guarding it. Say whether any verdict recorded so
  far depends on one. Such scenarios are withdrawn as judged cases; keep them on record as observations."
  **Consequence,** in his words: "An UNSPECIFIED result permits the exception, so nothing that round 15 does is
  forbidden. It is only no longer required." So where a null read is established for a query whose text also asks
  for a failure, the exception is permitted, and it is no longer required.
  **Does not decide:** anything else that this entry lists as not decided (Overrides, "Not decided"). Each stays
  open as it is written there: when a lambda is evaluated; whether a null payload that reaches an operator is given
  to its lambda at all; a lambda that fails on an input for another reason, where the query's text does not ask for
  the failure; which texts ask for a failure, beyond his two examples; which exception is the expected one; and what
  "reads through a null payload" covers. The answer speaks of a query for which "a null read is established", and
  does not say what establishes one; the words of the record's abridgment of the question are "a lambda reads
  through a null payload", and this paragraph adds no gloss of its own. Nor does it decide what either engine does.
  The label of this entry, a PRECONDITION ruled by the owner, and its title stand as they were; the second clause of
  the title is to be read with this paragraph.
  Not folded, because it is not a reading of a definition: his sentence on the change to `Lambda.hs` and its laws,
  which is the session's to carry. Item d is quoted here as his ground; it is not otherwise folded, as before
  (Overrides). Two things in this paragraph are the fold's, and not the owner's words: which sentence "The exception
  sentence of RG40" names, and which sentences restate it or rest on it. The owner's record is
  `[withheld: record/RULING-20261206-RG40-null-read-wins.md]`.
- **Basis:** a PRECONDITION, by the owner's own label, decided by him: "preconditions ruled by me on 2026-12-04"
  (item a). As at RG39, it says what an operator is defined over and rests on that (item c). It is no reading of a
  source, and the ruling cites none. It names fork issue #179 and says nothing more of it.
  It is not a CONVENTION, and it is entered in no definition's Conventions section. In his words (item a): "They are
  not conventions about an output, so the "against CONVENTION" rule does not apply. An UNSPECIFIED result backs no
  DIFF and is not a finding." The rule that does not apply is the standing rule of `PROCESS.md` (RG34, Decides, item
  7; RG35, Decides, item 4). So where evaluating a lambda fails because it reads through a null payload, the result
  backs no DIFF and is not a finding. Where the query's text asks for the failure, the result is not UNSPECIFIED:
  the exception is the expected result. (Added by ruling of 2026-12-06: this sentence holds only for a query in
  which no null read is established; see the paragraph "Added by ruling of 2026-12-06", above.)
- **Recorded:** here; the owner's record is
  `[withheld: record/RULING-20261204-1013-lambda-preconditions.md]`. The quotations of the fold that wrote
  this entry: `[withheld: record/work/fold-lambda-20261204-check.py]`.
- **Status:** written 2026-12-04, after pin l (`AGREED-ingress-20261204l-2fam`, definitions as of commit
  `93afadf1d`), and not part of that pin. Not read by a checker: the two reads that this register asks for, before
  anything rests on an entry, have not been made. Folded with RG39, as one pointer to both, into the Parameters
  section of each of the 21 definitions named at RG39, on 2026-12-04; that text has not been read by a checker
  either. The entry and the pointers land in the next pin, pin m, once they are read.
  Added 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`): the two
  statements above, that the entry and the pointers are not read by a checker, are superseded; they were true when
  they were written. Both checkers read the entry and the pointers in the planted read for pin m, round 1
  (2026-12-04, every plant caught; record `[withheld: record/work/defcheck-pinm-20261204.RESULT.md]`), whose
  one real finding was elsewhere (RG42 and `Cache.md` A2). They are pinned in pin m
  (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`, recorded at commit `eafd54a1c`). Not read by a
  checker: this addition. It lands in the next pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the addition written after pin m is not read by a checker is superseded; it was true when it
  was written. Both checkers read that addition in the planted read for pin n, round 1 (2026-12-04, every plant
  caught; record `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`), whose one real finding was
  elsewhere (`Ingress.md` A14). Round 2 (`defcheck-pinn2-20261204`) was a delta read of `Ingress.md` A14, and not
  of this entry. What round 1 read here is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). Not read by a
  checker: this paragraph. It lands in the next pin once read.
  Added 2026-12-06, by the owner's ruling of that date (record
  `[withheld: record/RULING-20261206-RG40-null-read-wins.md]`): the paragraph "Added by ruling of
  2026-12-06", and the two notes so marked, one in Overrides and one in Basis. Nothing else of the entry is changed.
  Not read by a checker: the addition of 2026-12-06, which is that paragraph, those two notes and this line.
  Changed 2026-12-06, after a read of that addition (committed at `d8e12afe1`) by two readers, who by the session's
  account agreed on three findings. First, item e of the text of 2026-12-04 gains a note so marked where it is
  quoted, at Ruling in this entry and at Ruling in RG39, and the sentence of the paragraph that names the sentences
  restating the exception sentence names item e too. Second, the paragraph gave the question as if verbatim; it now
  says that the words are the session's abridgment, as the record does. Third, the paragraph gave a time for the
  answer; it now says that the time is the session's estimate. His quoted words are as they were. Not read by a
  checker: the passages changed on 2026-12-06 after that read, the note in RG39 among them, and this paragraph.
  Changed again 2026-12-06, after a delta read of those passages (committed at `40172cdd9`) by two readers, who by
  the session's account agreed on two points. First, the sentence of Overrides that says his items d and e are not
  folded gains a qualification marked "Added by ruling of 2026-12-06", here and at RG39. Second, RG39's Status gains
  a line for its note at item e and its qualification. No existing sentence is rewritten. Not read by a checker:
  the two qualifications, that line of RG39's Status, and these sentences.

## RG41. RG5 applies to `Cache` as to every operator, a part "ruled, not checked" (Cache; RG5): DERIVED, by both checkers' confirmation from the sources, in pin m's read, round 1, that a cache is an operator in RG5's sense, which was the owner's condition for that label; with `coalesceEndEdges` at false `Cache` does not itself change the encoding of events, so the stream delivered with `Cache` against the one delivered without it is not an encoding comparison, and a difference between the two is a DIFF against `Cache` R2, not ENCODING-PARITY: a RULING

- **Definitions:** `Cache.md`, and RG5 of this register. `Cache.md` defines `Cache` at one use only (its Scope). Its
  section "RG5 at the use in scope" held the author's reading, marked there as not ruled; it now points to this
  entry and says in short what the entry rules. A section "Conventions (decided by the owner)" is added to it, with
  one entry: a pointer to item 1 of this entry, worded as conditional on that item's label. The opening of
  `Cache.md`, which said that the file had no convention of its own, now names that entry. No rule and no ambiguity
  of `Cache.md` is changed by this entry. (The changes made on the same day to its Scope, to the row for `stream`
  in its Parameters, to its Terms, to R1 and to A6 are of the second answer of the same text, which is not this
  entry's: Does not decide.) The text of RG5 is not changed.
- **Question** (the session's, by the record; given here in part). It opened: "RG5 and Cache (new definition
  Cache.md, commit a9b0329be). You asked whether RG5 applies. Of Cache's three parameters, only coalesceEndEdges can
  change how events are encoded (start and end edges into intervals)." It then gave the reading of the definition's
  author, as not ruled, in three points: "(1) RG5 covers Cache as it covers every operator, because the sources
  call a cache an operator; (2) at false, the parameter does not bring RG5 into play; (3) comparing the stream
  delivered with Cache against the one delivered without it is a check against Cache's rule R2 (the data events go
  through unchanged), not an encoding-parity check. How do you rule?" One sentence of the question, on the value
  that `coalesceEndEdges` has at the use in scope, is in the record and is not quoted here; that value is `false`
  (`Cache.md`, Scope).
- **Decides:**
  1. (His item 1.) RG5 applies to `Cache` as to every operator. In his words: "RG5 applies to Cache as to every
     operator: the same events supplied in interval form and in edge form give equivalent output." The label of
     this item was conditional (Basis, item 1). It is settled since: the item is DERIVED (Basis, item 1, its last
     paragraph; Status). The item is "ruled, not checked": no pair of encodings is checked at the use in scope.
  2. (His item 2, which is his own wording and not the second point of the reading put to him.) In his words:
     "With coalesceEndEdges at false, Cache does not itself change the encoding of events. So comparing the stream
     delivered with Cache against the one delivered without it is not an encoding comparison." A RULING.
     Added by his answer of 2026-12-04, recorded ~11:10 (Ruling, its last paragraph): the item was meant narrowly.
     In his words: "it concerns coalesceEndEdges only and repeats R5". R5 is `Cache.md` R5.
  3. (His item 3.) In his words: "A difference between those two streams is a DIFF against Cache R2, not
     ENCODING-PARITY." A RULING.
- **Does not decide:** `Cache.md` A2, which asks whether each physical event of the input stream is in the cached
  stream in the form in which it arrived, beyond the coalescing that `coalesceEndEdges` names. Item 2 says that with
  the parameter at false `Cache` "does not itself change the encoding of events", and that sentence could be read
  to reach A2. It does not. The question was put to the owner, and by his answer recorded ~11:10 the same day
  item 2 "was meant narrowly: it concerns coalesceEndEdges only and repeats R5", recorded "so RG41 does not read as
  having decided A2". So item 2 says what `Cache.md` R5 says, that nothing is coalesced on the parameter's account,
  and no more. A2 is decided by the same answer, as a convention of its own: RG42. Items 2 and 3 do not turn on
  A2: the two streams have the same snapshots whatever the form of their events (`Cache.md` R2, Event form), and
  the two come from the same supplied events. (As this entry was first written, on the answer of ~10:58 alone, this
  paragraph said that the ruling did not name A2, that which reading of item 2 was meant was the owner's to say,
  and that the fold did not mark A2 decided. It is reworded on his answer.)
  Nor does it decide what `Cache.md` R2 says of items other than data events. R2 is of data events: by its last
  sentence it "does not turn on R8 or A4", and `Cache.md` R8 and A4 are where control items stand. Item 3 names R2.
  A difference between the two streams that R2 does not speak of is not made a DIFF by this entry: a difference in
  control items (`Cache.md` R8, A4), in the form of events alone (A2), or in the order of items of equal sync time
  (A3). What the comparison reports for those is the session's to say, from the rules that back it. (Added on the
  answer of ~11:10: for the form of events the rule that backs it is now RG42, and how a difference in form is
  reported is RG42's to say, Decides, item 5.)
  Nor: whether `Cache` refuses any input. RG5 has a permitted refusal, and it applies with RG5; his item 1 does not
  restate it, and no source describes `Cache` refusing an input. Nor: `coalesceEndEdges` at `true`, or any other
  use outside the line (`Cache.md`, Scope). Nor: what either engine does.
  Not this entry's: the second answer of the same text, that `RegisterInput` followed by `Cache` is outside the
  line. It settles `Cache.md` A6 and narrows its Scope, and it is folded into `Cache.md` directly (Scope, R1, A6).
  Not folded, because it is not a reading of a definition: the two asks that follow the label in his answer ("Two
  things to tell me", a and b), which are the session's to answer in its register; and the entry for item 1 in
  `PROCESS.md`'s inventory of the conventions in force, which is the session's to add if the label ends a
  CONVENTION. (The label ended DERIVED: Status. What then becomes of that inventory is the session's.)
  Five things in this entry are the fold's, and not the owner's words. First, the number: the answer gives none,
  and RG40 was the last entry. Second, that "equivalent output" in his item 1 is RG5's "snapshot-equal output":
  the item says that RG5 applies, and those are RG5's words (RG5, Restates; RG6). Third, the label of items 2 and
  3. The answer opens "Ruled 2026-12-04." and gives a label of DERIVED or CONVENTION "for (1)" alone; items 2 and 3
  are entered as a RULING, on what the comparison is and on how a difference is classed, as RG24 and RG25 are
  rulings on a scope and on a reading. Fourth, where the label "ruled, not checked" is written: in the heading of
  this entry, in Decides, item 1, and in `Cache.md` (its Conventions entry and its section "RG5 at the use in
  scope"). Fifth, the words "at the use in scope" for where no pair is checked.
- **Ruling** (the owner, 2026-12-04, answer recorded ~10:58 PST; the first of two questions, asked after the commit of
  `Cache.md`). The answer, which by the record is his own text and not an option's label and description: "Option
  1: adopted, with (2) reworded. Ruled 2026-12-04." Then three numbered items. Item 1: "RG5 applies to Cache as to
  every operator: the same events supplied in interval form and in edge form give equivalent output." Item 2: "With
  coalesceEndEdges at false, Cache does not itself change the encoding of events. So comparing the stream delivered
  with Cache against the one delivered without it is not an encoding comparison." Item 3: "A difference between
  those two streams is a DIFF against Cache R2, not ENCODING-PARITY." Then: "Label: DERIVED for (1) only if both
  checkers confirm from the sources that a cache is an operator in RG5's sense. Otherwise it is a CONVENTION by this
  ruling." Then: "Two things to tell me:", and two asks, a and b. They are put to the session, a on the use in
  scope and b on `Cache.md` R2; they are in the record, they are answered in the session's register, and they are
  not quoted here, but for the words of a that give the label of item 1: "mark (1) "ruled, not checked" and add no
  scenario for it". In ask a those words stand under a condition, which is for the session to answer. By the
  session's answer, which is in its register and was not checked by this fold, the condition is met. Then:
  "Findings only, as before: no engine changes, nothing pushed or filed."
  (The quotations are reflowed, and their words are the record's. The options offered, and the description of the
  option he began from, are the session's text; nothing in Decides or in Basis rests on them.)
  Added by his answer of 2026-12-04, recorded ~11:10 PST, to one question asked after the commit of this entry: how
  far item 2 reaches. The question, by the record, closed: "Read broadly, your item 2 decides A2 as reading (a).
  Read narrowly, it only repeats R5 (no coalescing of end edges into intervals), and A2 stays open. Which did you
  mean?" The answer, which by the record is his own text and not an option's label and description, opens: "Option
  1 in effect, but record it as two things." Its point 1: "RG41 item 2 was meant narrowly: it concerns
  coalesceEndEdges only and repeats R5. Record that as my answer to your question, so RG41 does not read as having
  decided A2." Its points 2 to 6 are of A2 itself; they are RG42's, and are quoted there.
- **Basis:**
  1. Item 1: its label is conditional, in the owner's words: "DERIVED for (1) only if both checkers confirm from the
     sources that a cache is an operator in RG5's sense. Otherwise it is a CONVENTION by this ruling." When this
     entry was written the condition was not settled: it was for the two checkers of pin m's read, each from the
     sources. It is settled since, and the item is DERIVED (the last paragraph of this item).
     The step, if it is DERIVED: RG5 restates M27 "for every operator" (RG5, Restates; M27: "No operator's logical
     result depends on difference M24(a)"); a cache is an operator in that sense; so RG5 holds for `Cache`.
     What the sources say that bears on the second premise, for that read, with no conclusion drawn here. `Cache`
     returns a `StreamCache<TKey, TPayload>`, declared `public sealed class StreamCache<TKey, TPayload> :
     Streamable<TKey, TPayload>, IDisposable`. `Streamable<TKey, TPayload>` is declared `public abstract class
     Streamable<TKey, TPayload> : IStreamable<TKey, TPayload>`, and its summary is "An operator represents a stream
     query." The `Subscribe` of `StreamCache` has the summary "Callback method for downstream operators to register
     subscription to the output of the current operator". ING p.5: "There is a simple extension method Cache() on
     IStreamable which returns a stream which has been fully loaded into memory. A stream cache is still a value of
     type IStreamable and can be used in all contexts that expect a stream." Against these stand three things. No
     passage on `Cache` itself calls it an operator: the word is in the summary of the class it derives from and in
     the summary of its `Subscribe`. M27 rests on QWG p.26, which speaks of "specifying the input as edge events
     instead of interval events" and of "the query result", and names no operator. And the model's list of the
     operators that follow snapshot semantics (M10) does not name a cache.
     [XML:Cache; XML:StreamCache; XML:Streamable (the entry of `Streamable.cs`, line 11); XML:Subscribe (the entry
     of `StreamableIO.cs`, line 236); ING p.5; QWG p.26; model M10, M27]
     Had the condition failed, item 1 would have been a CONVENTION, by the owner's own label, decided by him by this
     ruling. It would then have been listed in `Cache.md`'s Conventions section (RG35), where a pointer stood, worded
     as conditional, until the label was settled; and an engine result that differs from it would have been
     reported as "against CONVENTION" (RG34, Decides, item 7; RG35, Decides, item 4). The condition did not fail.
     Whichever label holds, the item is "ruled, not checked": no pair of encodings is checked at the use in scope.
     Settled 2026-12-04, by pin m's read, round 1. Each of the two checkers, reading from the sources, answered
     that a cache is an operator in RG5's sense: CONFIRMED. Each rested on the passages given above: the
     declaration of `StreamCache` as a `Streamable`; the summary of `Streamable`, "An operator represents a stream
     query."; the summary of the `Subscribe` of `StreamCache`, with its words "the output of the current
     operator"; and QWG p.26, by which giving the input as edges instead of intervals "has no real impact on the
     query result". One of the two added that the list of M10 does not limit M27, which answers the third of the
     things set against, above. So, by the owner's condition, item 1 is DERIVED, by the step given above. It is
     not a CONVENTION, and it is entered in no definition's Conventions section.
  2. Items 2 and 3: a RULING, decided by the owner. What the definition gives for them. For item 2: with
     `coalesceEndEdges` omitted `Cache` coalesces no end edge with its start edge (`Cache.md` R5, inferred there
     from "Whether or not we coalesce end edges with their starts into interval events"); by the owner's answer of
     ~11:10 the first sentence of item 2 says that and no more (Does not decide). The stream delivered with `Cache` and the
     one delivered without it come from the same supplied events, and RG5's class is of a scenario "where the two
     encodings give different results" (RG5, addition 2). For item 3: `Cache.md` R2, by which the data events of
     the cached stream are the data events of the input stream; R2 is labelled inferred there.
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261204-1058-cache-rg5-a6.md]`
  (Q1). The quotations of the fold that wrote this entry:
  `[withheld: record/work/fold-cache-rg41-20261204-check.py]`.
  For the answer on how far item 2 reaches: the owner's record is
  `[withheld: record/RULING-20261204-1110-cache-a2.md]` (point 1). The quotations of the fold that
  recorded it: `[withheld: record/work/fold-cache-a2-20261204-check.py]`.
- **Status:** written 2026-12-04, after pin l (`AGREED-ingress-20261204l-2fam`, definitions as of commit
  `93afadf1d`), and not part of that pin. Not read by a checker: the two reads that this register asks for, before
  anything rests on an entry, have not been made. The label of item 1 is not settled: it is to be settled by pin
  m's read, DERIVED only if both checkers confirm from the sources that a cache is an operator in RG5's sense,
  and otherwise a CONVENTION by this ruling. Item 1 is "ruled, not checked". Folded into `Cache.md` (the opening,
  the new section "Conventions (decided by the owner)", and the section "RG5 at the use in scope") on 2026-12-04;
  that text has not been read by a checker either. The entry and that text land in the next pin, pin m, once they
  are read.
  Changed 2026-12-04, after its commit (`6c1a09fad`), by the fold of the owner's answer of ~11:10: Decides, item 2,
  gains a sentence; the first paragraph of Does not decide is reworded, and its second gains a sentence; Ruling
  gains a paragraph; Basis, item 2, has one clause reworded; Recorded gains the record. The entry now says that
  item 2 was meant narrowly and does not decide `Cache.md` A2. Nothing else of the entry is changed. `Cache.md` has
  since gained a second Conventions entry, for RG42, and its section "RG5 at the use in scope" says the same of
  item 2. Not read by a checker: the change. It lands in pin m with the entry, once read.
  Changed 2026-12-04, after pin m's read, round 1 (the planted read of both checkers, of one family, not the
  author's; record `[withheld: record/work/defcheck-pinm-20261204.RESULT.md]`), which read this entry as it
  stood at commit `66a1dc0f8`. The label of item 1 is settled: DERIVED. The owner's condition was that both
  checkers confirm from the sources that a cache is an operator in RG5's sense, and by the record both answered
  CONFIRMED (Basis, item 1, its last paragraph). So the statements above that the label is not settled, and that
  it is to be settled by pin m's read, are superseded; they were true when they were written. Items 2 and 3 are
  still a RULING. Item 1 is still "ruled, not checked", and that label now stands in the heading, in Decides,
  item 1, in Basis, item 1, and in `Cache.md`'s section "RG5 at the use in scope". Changed for it: the heading,
  which gave the label as conditional; one sentence of Decides, item 1; the parenthesis that closes the paragraph
  "Not folded" of Does not decide; and three places of Basis, item 1 (the sentence on the condition, the paragraph
  on a CONVENTION, now in the past, and a new last paragraph). In `Cache.md` the conditional pointer to this item
  has left the Conventions section, where a one-line note says that it stood there and why it left; the opening
  of that file and its section "RG5 at the use in scope" say that the label is DERIVED. So what Definitions,
  above, says of a pointer in that section is of the entry as first folded. Nothing else of the entry is changed:
  the words "no pair of encodings is checked at the use in scope" stand, since they say what is checked. Each
  changed passage: written 2026-12-04, after pin m's read round 1; to be read in round 2.
  Added 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`): the
  statements above that the entry, its change of ~11:10 and the text in `Cache.md` are not read by a checker, that
  they land in pin m once read, and that the passages changed after round 1 are to be read in round 2, are
  superseded; each was true when it was written. Both checkers read the entry in pin m's two planted rounds: round
  1, as given above, and round 2, the planted delta read of the passages changed after round 1 (2026-12-04, every
  plant caught, no real finding; record `[withheld: record/work/defcheck-pinm2-20261204.RESULT.md]`). The
  entry and that text are pinned in pin m (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`, recorded at
  commit `eafd54a1c`). The reads were of the text and exercised no scenario: item 1 is "ruled, not checked" as
  before. Not read by a checker: this addition. It lands in the next pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the addition written after pin m is not read by a checker is superseded; it was true when it
  was written. Both checkers read that addition in the planted read for pin n, round 1 (2026-12-04, every plant
  caught; record `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`), whose one real finding was
  elsewhere (`Ingress.md` A14). Round 2 (`defcheck-pinn2-20261204`) was a delta read of `Ingress.md` A14, and not
  of this entry. What round 1 read here is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). The read was of the
  text and exercised no scenario: each label "ruled, not checked" in this entry stands as before. Not read by a
  checker: this paragraph. It lands in the next pin once read.

## RG42. Each physical event passes through `Cache` in the form it arrived in: an interval stays an interval, a start edge a start edge, an end edge an end edge (Cache A2): reading (a), a CONVENTION ruled 2026-12-04; the interval part is the part that the with-and-without comparison checks, and the start-edge and end-edge parts are "ruled, not checked"

- **Definitions:** `Cache.md`. A2 is marked "Decided by RG42, reading (a)", with the label "ruled, not checked" on
  the start-edge and end-edge parts, and the text it had is kept there under "The question as it stood". The
  section "Conventions (decided by the owner)" gains the entry "Convention RG42", a pointer: it gives the
  convention's name, where its wording lives and the date the owner ruled it, and it restates no rule; the
  sentence that opens that section counts two entries where it counted one. Six places that left their point to A2
  now say which reading holds, and by what: R5 ("Whether each physical event is otherwise in the cached stream in
  the form in which it arrived: A2."), R6 ("Where `Cache` keeps the physical form of events (A2, reading (a))"),
  the first two entries of the section "Event form", the last paragraph of the section "RG5 at the use in scope",
  the edge case "Edge input" ("Physical form: A2.") and the opening of the file. Nothing else of the definition
  is changed.
- **Decides:**
  1. (His point 2.) `Cache.md` A2 is decided, reading (a), as a CONVENTION. In his words: "A2 is reading (a), as a
     separate CONVENTION ruled 2026-12-04: each physical event passes through Cache in the form it arrived in. An
     interval stays an interval, a start edge stays a start edge, an end edge stays an end edge."
  2. (His point 3.) The reason, recorded with it. In his words: "the line verifies some operators on interval
     input only, and that speaks for the oracle only if Cache delivers intervals as intervals."
  3. (His point 4.) The interval part is the part that is checked: in his words, "the interval part is checked by
     the with-and-without comparison". The start-edge and end-edge parts are labelled "ruled, not checked" (the
     owner's ruling of 2026-12-04, his point 4). In his words: "Label the start-edge and end-edge parts "ruled,
     not checked" and add no scenario for them." The reason for the label is recorded outside the definitions, by
     the session.
  4. (His point 5.) What was considered and set aside, and why. In his words: "Record that reading (b) was
     considered and set aside, and why: no source states either, snapshots are equal under both, and (a) is the
     one the line depends on."
  5. (His point 6.) How an engine result that differs is reported. In his words: "The standing rule applies: a
     difference in form comes to me as "against CONVENTION", with the pattern stated." The standing rule is that
     of `PROCESS.md` (RG34, Decides, item 7), and the patterns are those of RG35 (Decides, item 4).
  6. (The last sentence of his point 2.) Where it is entered. In his words: "Give it its own entry or a dated
     addition to RG41, marked "added by ruling of 2026-12-04"." It has its own entry, this one.
- **Does not decide:** whether F7 keeps a supplied data event in the physical form supplied. The convention is of
  the input stream of `Cache`, which is the stream that F7 delivers, against the cached stream. What form F7's
  delivered stream gives to a supplied event is `Ingress.md`'s (its section "Event form": not settled, and
  informational there), and this entry does not touch it.
  Nor: the order among items of equal sync time (`Cache.md` A3); the control items of the cached stream and its
  completion (A4); what `limit = 0` means (A1); more than one subscription (A5). Each stays open as it is written.
  Nor: `coalesceEndEdges` at `true`, where by its description `Cache` would not keep the form of an edge pair, or
  any other use outside the line (`Cache.md`, Scope). Nor: RG41, whose three items stand as they are; by point 1
  of the same answer its item 2 does not decide A2 (RG41, Does not decide). Nor: what either engine does.
  A difference in form alone changes no snapshot: under reading (a) and under reading (b) the two streams are
  snapshot-equal (`Cache.md` R2; Decides, item 4, "snapshots are equal under both"). So this convention is about
  the form of events, and `Cache.md` R2 does not rest on it.
  Not folded, because it is not a reading of a definition: the words "add no scenario for them" (Decides, item 3),
  which are the session's to carry; and the line for this convention in `PROCESS.md`'s inventory of the
  conventions in force, which is the session's to add.
  Five things in this entry are the fold's, and not the owner's words. First, the number: the answer gives none,
  and RG41 was the last entry. Second, the choice of an entry of its own over a dated addition to RG41: the
  answer allows either, and the label of RG41's item 1 was conditional, when this entry was written, where this
  one's is not. With an entry of
  its own, the date he asks to have marked stands in the heading, "ruled 2026-12-04". Third, that "the form"
  of an event is its physical form in the model's sense (M4): an interval event, a start edge or an end edge.
  Fourth, that this entry gives no reason for the label "ruled, not checked". The first clause of his point 4
  gives one; it is in the record, it is not quoted here, and the reason is recorded outside the definitions, by
  the session. The label sets no condition on `Cache.md`'s Scope, and the rules of `Cache.md` cover edge input.
  Fifth, where the label "ruled, not checked" is written: in the heading of this entry, in Decides, item 3, and
  in `Cache.md` wherever the convention is given for a start edge or an end edge (A2, the pointer entry, R5, the
  section "Event form" and the edge case "Edge input").
- **Basis:** a CONVENTION, by the owner's own label, decided by him: "a separate CONVENTION ruled 2026-12-04". It
  is no reading of a source: `Cache.md` A2 finds that no source settles it, and the question as put says the
  same. The grounds that the answer gives are those of Decides, items 2 and 4: the reason of his point 3, and "no
  source states either, snapshots are equal under both, and (a) is the one the line depends on." A comparison
  against this convention is a consistency check, not a check against a source.
- **Ruling** (the owner, 2026-12-04, answer recorded ~11:10 PST; one question, asked after the commit of RG41). The
  question, by the record, up to its close: "RG41 is committed (6c1a09fad). One point in it is yours. Your item 2
  says that with coalesceEndEdges at false, "Cache does not itself change the encoding of events". Cache.md A2
  asks whether each physical event passes through Cache in the form it arrived in. Reading (a): an interval stays
  an interval, a start edge stays a start edge, an end edge stays an end edge. Reading (b): only the logical
  events are kept, so the form may differ. No source settles it, and snapshots are equal either way. Read broadly,
  your item 2 decides A2 as reading (a). Read narrowly, it only repeats R5 (no coalescing of end edges into
  intervals), and A2 stays open. Which did you mean?" The answer, which by the record is his own text and not an
  option's label and description: "Option 1 in effect, but record it as two things." Then six numbered points.
  Point 1 is quoted at RG41. Point 2: "A2 is reading (a), as a separate CONVENTION ruled 2026-12-04: each physical
  event passes through Cache in the form it arrived in. An interval stays an interval, a start edge stays a start
  edge, an end edge stays an end edge. Give it its own entry or a dated addition to RG41, marked "added by ruling
  of 2026-12-04"." Point 3: "Record the reason with it: the line verifies some operators on interval input only,
  and that speaks for the oracle only if Cache delivers intervals as intervals." Point 4 opens with a clause that
  gives his reason for the label; the clause is in the record and is not quoted here. Point 4 goes on: "so the
  interval part is checked by the with-and-without comparison. Label the start-edge and end-edge parts "ruled,
  not checked" and add no scenario for them." Point 5: "Record that reading (b) was considered and set aside, and
  why: no source states either, snapshots are equal under both, and (a) is the one the line depends on." Point 6:
  "The standing rule applies: a difference in form comes to me as "against CONVENTION", with the pattern stated."
  Then: "Findings only, as before: no engine changes, nothing pushed or filed."
  (The quotations are reflowed, and their words are the record's. The options offered and their descriptions are
  the session's text, are not quoted, and nothing in Decides or in Basis rests on them.)
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261204-1110-cache-a2.md]`. The
  quotations of the fold that wrote this entry: `[withheld: record/work/fold-cache-a2-20261204-check.py]`.
- **Status:** written 2026-12-04, after pin l (`AGREED-ingress-20261204l-2fam`, definitions as of commit
  `93afadf1d`), and not part of that pin. Not read by a checker: the two reads that this register asks for, before
  anything rests on an entry, have not been made. The interval part is the part that the comparison of Decides,
  item 3, checks, and this entry records no run of that comparison; the start-edge and end-edge parts are "ruled,
  not checked". Folded into `Cache.md` (the opening,
  Conventions, R5, R6, the section "Event form", the section "RG5 at the use in scope", the edge case "Edge input"
  and A2) on 2026-12-04; that text has not been read by a checker either. The entry and that text land in the
  next pin, pin m, once they are read.
  Changed 2026-12-04, after pin m's read, round 1 (record
  `[withheld: record/work/defcheck-pinm-20261204.RESULT.md]`), which read this entry and `Cache.md` as they
  stood at commit `66a1dc0f8`. One checker reported one fault in the entry, and the session confirmed it: a
  sentence of Decides, item 3, and the fourth of the fold's five things, which spoke of that sentence, gave a
  reason for the label "ruled, not checked" in terms that the definitions are not to hold. The same sentence stood
  in `Cache.md` A2. The fault was the fold's and not the owner's: the sentence was not his. It is removed from all
  three places, and no reason takes its place. The label stands as before, on his point 4, and the reason is
  recorded outside the definitions, by the session. The clause of Ruling that said what the first clause of his
  point 4 is about is reworded to match, and one clause of the second of the fold's five things is put in the past,
  for RG41's label, settled since. His quoted words are as they were, his point 3 included. Nothing else of the
  entry is changed. Each changed passage: written 2026-12-04, after pin m's read round 1; to be read in round 2.
  Added 2026-12-04, after pin m (`AGREED-ingress-20261204m-2fam`, definitions as of commit `8bb8affdb`): the
  statements above that the entry and the text in `Cache.md` are not read by a checker, that they land in pin m
  once read, and that the passages changed after round 1 are to be read in round 2, are superseded; each was true
  when it was written. Both checkers read the entry in pin m's two planted rounds: round 1, as given above, and
  round 2, the planted delta read of the passages changed after round 1 (2026-12-04, every plant caught, no real
  finding; record `[withheld: record/work/defcheck-pinm2-20261204.RESULT.md]`). By that record both found the
  removed sentence and its sense gone from this entry and from `Cache.md` A2. The entry and that text are pinned
  in pin m (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`, recorded at commit `eafd54a1c`). The reads
  were of the text and exercised no scenario: the start-edge and end-edge parts are "ruled, not checked" as before,
  and this entry still records no run of the comparison of Decides, item 3. Not read by a checker: this addition.
  It lands in the next pin once read.
  Added 2026-12-04, after pin n (`AGREED-ingress-20261204n-2fam`, definitions as of commit `912572af2`): the
  statement above that the addition written after pin m is not read by a checker is superseded; it was true when it
  was written. Both checkers read that addition in the planted read for pin n, round 1 (2026-12-04, every plant
  caught; record `[withheld: record/work/defcheck-pinn-20261204.RESULT.md]`), whose one real finding was
  elsewhere (`Ingress.md` A14). Round 2 (`defcheck-pinn2-20261204`) was a delta read of `Ingress.md` A14, and not
  of this entry. What round 1 read here is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). The read was of the
  text and exercised no scenario: each label "ruled, not checked" in this entry stands as before. Not read by a
  checker: this paragraph. It lands in the next pin once read.

## RG43. The owner's rule for comparing inexact Sum and Average results under M9 is placed in the definitions as `_inexact-compare.md`, with his answers of 2026-12-05 folded in; convention RG33 gains a sentence, by which a departure in the division that the C# specification permits is not counted against it; a result is reported "against CONVENTION" for reading (c) only where no permitted reading gives its value; and `η_w ≤ η` rests on the existing containment assumption (Average A3, Conventions; Sum A4; RG33, RG34): a CONVENTION added to, with RULINGS on the comparison rule and on reporting; the step to `D ≤ (2+u)·η/2` DERIVED, on an existing ASSUMPTION

- **Definitions:** `_inexact-compare.md`, new. It is the comparison rule that `Sum.md` A4 and `Average.md` A3 and A5
  name and do not restate: the owner's rule of 2026-12-03 ~14:05, with his bound rulings of 2026-12-04 as the
  proposal's version 2 folded them (`[withheld: record/work/proposal-m9-inexact-compare-20261204-v2.md]`), and
  with the answers of this entry. Its sections from "Which aggregates" to "Controls for the new comparer version"
  are version 2's, word for word but for the passages that Decides, items 2 to 8 and 10, change; its opening and
  its sections "Status" and "Open" are new.
  `Average.md` A3, four places. In the paragraph "Reading (c), set aside for 45 overloads by CONVENTION": the
  sentence of Decides, item 8, after the convention's two sentences, marked "Added by ruling of 2026-12-05"; and
  the sentence "A result that matches reading (c) is reported as "against CONVENTION" and comes to the owner
  before it is counted as a defect.", which is replaced by the qualified rule of Decides, item 11, marked
  "Qualified by ruling of 2026-12-05". In the paragraph "What the setting aside does not reach": the clause of
  Decides, item 12, after the sentence "Where (a) or (b) gives a value other than the mean, the difference is made
  in the result type."; and a pointer to `_inexact-compare.md`, rule 4, after "its bound and its cases are not
  restated here."
  `Average.md`, the section "Conventions (decided by the owner)", entry "Convention RG33", two places: the same
  added sentence after the convention's two sentences, and the same replacement of the sentence on reading (c).
  `Sum.md` A4: a pointer to `_inexact-compare.md`, after "it adds no reading to this point."
  Nothing else of `Average.md` or of `Sum.md` is changed. Notes were added to RG33 and to RG34 (Status), and each
  names this entry; neither entry is rewritten.
- **Decides:**
  1. (13:49, its third paragraph.) The comparison rule goes to the definition check and the pin, with the answers
     that follow. In his words: "The bound proposal v2: go ahead to the definition check and the pin, with these
     answers." It is placed as `_inexact-compare.md`.
  2. (13:49, item 1; ~14:06, answer 1.) In the higher-precision figure for Average, `η_w ≤ η` is used, and so
     `D ≤ (2+u)·η/2`. In his words of 13:49: "η_w: use η_w ≤ η, so D ≤ (2+u)·η/2". The ground of `η_w ≤ η` is the
     existing assumption of a wider binary format that contains the type, and no new assumption: answer 1 of
     ~14:06, "Containment (Recommended)". The first branch of the assumption that W_BOTH rests on also gives it, and
     the second branch does not. The rule says so beside W_HP's Average figure, and in KNOWN-LIMITS beside W_BOTH.
     At 13:49 he had named the W_BOTH assumption as the ground: "It rests on the assumption I ruled for W_BOTH on
     12-04 at 15:34, not on a new one. So W_HP's Average figure carries that assumption too: say so in the rule and
     in KNOWN-LIMITS, beside W_BOTH." The check then showed that one branch of that assumption does not give the
     step (Basis), and his answer of ~14:06, the later, governs the ground.
  3. (13:49, item 2.) How the figures of W share the middle zone. In his words: "A residue beyond B is reported with
     every figure it fits within, not with the first in a fixed order. W_HP and W_FTZ are not ordered: which is
     smaller depends on A. A residue that fits only W_BOTH is reported as BOTH. Beyond W_BOTH is beyond W."
  4. (13:49, item 3.) The outer edge, and the order of the tests. In his words: "The outer edge: max(B, W_BOTH). A
     residue within B always passes, and that test comes first. A finding beyond W says that W_BOTH rests on the
     assumption."
  5. (13:49, item 4.) The controls for the comparer version that carries the rule. In his words: "The 12-03 control:
     changed by ruling of 2026-12-05. The plant just beyond B becomes must-be-informational. Add a must-fail plant
     just beyond W. Add two labelling plants: a residue that fits W_FTZ and not W_HP, and one that fits W_HP and not
     W_FTZ, each of which must carry the right figure. The must-pass control stays."
  6. (13:49, item 5.) The notation for the combined unit roundoff, and the bound used for the wider format's. In his
     words: "Notation: write t = (1+u)(1+w) - 1, and state w ≤ u/2 as the bound used. Say in the rule that this is
     confirmed only for a wider binary format of greater precision."
  7. (13:49, item 6a; the ruling of 2026-12-03 ~14:05, items 1 to 3.) Rules 1, 2 and 4 of the rule carry those three
     items, which version 2 did not carry. Item 1: "Rule 2, one infinity: "the result must be that infinity" holds
     only if the finite values cannot overflow in any order (rule 3's test, applied to the finite values alone).
     Otherwise the case is informational. Example to record: -1e308, -1e308, +infinity can give NaN." Item 2:
     "Rule 1: a result of negative zero passes as zero." Item 3: "Average: state the assumption that the value is
     the sum divided by the count, and cite where Average's definition says so. If the definition does not say so,
     tell me before building the rule." The definition says so in `Average.md` R1 (RG31), and rule 4 cites it.
     What rule 1 carries, since the owner's answer of 2026-12-05 ~14:33 (Status): rule 1 applies to Sum, and it
     carries item 2 for Sum. For an all-null Average, `Average.md` A6 stays open, and whatever comes out is reported
     as informational; there is no new convention.
  8. (~14:00, item 1.) Convention RG33 gains a sentence. Its two sentences, as RG34 reworded them, stay as they are.
     In his words: "The convention's two sentences, as reworded by RG34, stay as they are. Add after them, marked
     "added by ruling of 2026-12-05": "A departure in the division that the C# specification permits (Types, 8.3.7:
     an operation carried out at higher precision and then converted to the result type, or a result type without
     subnormals) is not counted against this convention. The comparer reports it in the middle zone with its
     permission.""
  9. (~14:00, item 2.) The scope of the convention is unchanged, and reading (c) stays set aside for the 45. In his
     words: "Scope is unchanged. The convention governs Average A3 only, how the quotient is formed. Reading (c)
     stays set aside for the 45: truncation before conversion is integer arithmetic, and it is neither of 8.3.7's
     permissions."
  10. (~14:00, item 5.) A flushed quotient is the second permission, and the `η/2` term of the rule's tolerance for
      Average is within the convention as it stood. In his words: "Your unclear case, a flushed quotient: it is the
      second permission, so the added sentence covers it. The η/2 term in B's zone is rounding in the result type
      and was always within the convention."
  11. (~14:06, answer 2.) The reporting rule of RG33, Decides, item 4, is qualified. He chose the option "Only (c)
      explains it (Recommended)", whose text is: "Qualify it: a result is reported 'against CONVENTION' when it
      matches reading (c) and neither (a), (b) nor the two CS 8.3.7 permissions gives that value. A value that a
      permitted reading also gives is judged by the comparison rule, like any other."
  12. (~14:06, answer 3.) `Average.md` A3 gains one clause, and its readings stay as they are. He chose the option
      "One pointer clause (Recommended)", whose text is: "After that sentence, add: a departure in the division that
      CS 8.3.7 permits is not a further reading; it is covered by the sentence added to RG33 on 2026-12-05. A3's
      readings stay as they are." "That sentence" is A3's "Where (a) or (b) gives a value other than the mean, the
      difference is made in the result type."
  13. (13:49, its paragraph after item 6.) Until the comparer's one planted review, a case that the rule would call
      a finding is reported as informational. In his words: "The comparer still reports every would-be finding as
      informational until its one planted review." That review is item 7 of his ruling of 2026-12-03 ~14:05.
- **Does not decide:** which of readings (a) and (b) of `Average.md` A3 holds; how a `decimal` division rounds; the
  wording of R1; anything of `Average.md` A4 or A5, or of `Sum.md` A3 or A4. RG33 and RG34 stand as they are
  written, with this entry's sentence added to the convention and its qualification of the reporting rule.
  Nor: whether the added sentence's "The comparer reports it in the middle zone with its permission" is reworded.
  Both checkers remarked that a departure which the permissions explain can also lie within B, where it passes
  (Status); his words are folded as he gave them, and the tests are in the order of Decides, item 4. Nor: how
  `decimal` is judged by the comparison rule. The rule carries its note of 2026-12-03 on `decimal` as it was
  written, and the ruling of 13:49 says: "The decimal-verdict question: my answer follows separately." Both points
  are in the section "Open" of `_inexact-compare.md`. Nor: what either engine does.
  Not folded, because it is not a reading of a definition: the first two paragraphs of the answer of 13:49, which
  are of a pin and of a checkout, and are the session's to carry; and the building of the comparer and of its
  controls (Decides, items 5 and 13), which is the session's.
  Eight things in the folded text are the fold's, and not the owner's words. First, the number: the answers give
  none, and RG42 was the last entry. Second, one entry for the three records of 2026-12-05: they answer one line of
  questions, on the rule and on the convention it meets. Third, that the rule is a file of its own in the
  definitions, with this name: his words are "go ahead to the definition check and the pin". Fourth, item 3 of the
  ~14:05 ruling is folded with items 1 and 2 (Decides, item 7), though item 6a of 13:49 names only those two: all
  three stand as ruled, and version 2 carried none of them. Fifth, the reading of item 4 of the ~14:00 answer, "The
  middle zone stays as v2 has it." It is later than items 2 and 3 of 13:49, which change how version 2 shared the
  middle zone. The fold reads it as of the question it answers, whether a wider-format division stays in the middle
  zone, and not as withdrawing those two items; it is listed in the rule's section "Open". (Closed by the owner's
  answer of 2026-12-05 ~14:33: items 2 and 3 of 13:49 govern how the middle zone is shared, and item 4 of ~14:00
  only kept the zone itself. So what was the fold's reading is now his ruling, and the point is taken out of the
  rule's section "Open".) Sixth, the rule's rule 4
  quotes item 5 of his answer of 2026-12-03 ~16:57, "The 14:05 comparison rule for Average cites 1 as the ground
  for its tolerance.", which RG33 left as "the comparison's to carry"; no answer of 2026-12-05 asks for it.
  Seventh, the short name `CS 8.3.7` in `Average.md`, for what his sentence calls "the C# specification" and
  "Types, 8.3.7". Eighth, "you" and "your" in the rule's carried text, which are the owner, version 2 having been
  written to him.
- **Basis:** items 8 to 10, a CONVENTION added to, by the owner who decided it. His ground, item 3 of the ~14:00
  answer: "The convention was made to separate rounding in the result type from truncation before conversion (12-03
  16:57, items 2 and 3). W already rests on 8.3.7. Reporting one permission as informational in the sum and as
  against CONVENTION in the quotient would treat one cause two ways." No source settles what the convention decides
  (RG33, Basis). The two permissions are the two sentences of the C# specification that the rule quotes as the
  ground of W.
  Items 3 to 6, 11 and 13, RULINGS, the owner's, on the comparison and on reporting. They are no reading of a
  source. Item 12 is a pointer and adds no reading.
  Item 2. The step from `η_w ≤ η` to `D ≤ (2+u)·η/2` is DERIVED: the check confirmed the arithmetic, for `float` and
  for `double` (`[withheld: record/work/bound-etaw-20261205.RESULT.md]`, `ARITHMETIC: CONFIRMED`). `η_w ≤ η`
  itself rests on an ASSUMPTION, which the rule already listed among those its figures rest on: a wider binary
  format that contains the type. `η` is a value of the type, so a format that contains the type holds it. By the
  same check the first branch of the assumption that W_BOTH rests on, `N_w ≤ N`, also gives `η_w ≤ η`, and the
  second branch, that every flush happens at the type's own `N`, does not: it "does not constrain the wider
  format's subnormals".
  Item 7 is the owner's ruling of 2026-12-03 ~14:05, which RG30 cites; this entry records that the rule's text now
  carries it.
- **Ruling** (the owner, 2026-12-05; three records).
  The answer of 13:49. It came as text pasted into his message of 13:49, and at 13:54 he said, by the record: "When
  I paste something you should consider them to be my own words." Its first two paragraphs are of a pin and of a
  checkout. Then: "The bound proposal v2: go ahead to the definition check and the pin, with these answers." Item 1
  opens "η_w: use η_w ≤ η, so D ≤ (2+u)·η/2", with a clause that makes it wait on one checker's check of the step;
  the clause is described and not quoted, for the reason given in RG24. Item 1 goes on: "It rests on the assumption
  I ruled for W_BOTH on 12-04 at 15:34, not on a new one. So W_HP's Average figure carries that assumption too: say
  so in the rule and in KNOWN-LIMITS, beside W_BOTH." Item 2: "Sharing the middle zone: one change to your reading.
  A residue beyond B is reported with every figure it fits within, not with the first in a fixed order. W_HP and
  W_FTZ are not ordered: which is smaller depends on A. A residue that fits only W_BOTH is reported as BOTH. Beyond
  W_BOTH is beyond W." Item 3: "The outer edge: max(B, W_BOTH). A residue within B always passes, and that test
  comes first. A finding beyond W says that W_BOTH rests on the assumption." Item 4: "The 12-03 control: changed by
  ruling of 2026-12-05. The plant just beyond B becomes must-be-informational. Add a must-fail plant just beyond W.
  Add two labelling plants: a residue that fits W_FTZ and not W_HP, and one that fits W_HP and not W_FTZ, each of
  which must carry the right figure. The must-pass control stays." Item 5: "Notation: write t = (1+u)(1+w) - 1, and
  state w ≤ u/2 as the bound used. Say in the rule that this is confirmed only for a wider binary format of greater
  precision." Item 6: "Two checks on v2's text, before the definition check." Its part a: "Rule 2 carries my 12-03
  14:05 item 1: with one infinity, the result must be that infinity only if the finite values cannot overflow in
  any order; otherwise the case is informational. Rule 1 carries item 2: negative zero passes as zero. Confirm both
  are in v2 as ruled." Its part b: "Average's definition says the only permitted departure from the exact quotient
  is rounding in the result type. The middle zone reports a higher-precision departure as informational. Say in v2
  how the two fit. If they conflict as worded, bring me the sentence and change neither." Then: "The comparer still
  reports every would-be finding as informational until its one planted review." Then: "The decimal-verdict
  question: my answer follows separately." Then: "Findings only, as before: no engine changes, nothing pushed or
  filed."
  The answer of ~14:00, to the question that part b of item 6 led to. By the record the question was of RG33, which
  permits only rounding in the result type in forming Average's quotient, against the rule's figures for Average
  under higher precision, which admit a division in a wider format and then a conversion. Three options were
  offered: "RG33 admits CS 8.3.7 (Recommended)", "Report against RG33" and "Drop wide division". The answer, his
  own text: "Option 1, with this wording." Then six numbered items. Item 1: "The convention's two sentences, as
  reworded by RG34, stay as they are. Add after them, marked "added by ruling of 2026-12-05": "A departure in the
  division that the C# specification permits (Types, 8.3.7: an operation carried out at higher precision and then
  converted to the result type, or a result type without subnormals) is not counted against this convention. The
  comparer reports it in the middle zone with its permission."" Item 2: "Scope is unchanged. The convention governs
  Average A3 only, how the quotient is formed. Reading (c) stays set aside for the 45: truncation before conversion
  is integer arithmetic, and it is neither of 8.3.7's permissions." Item 3: "Ground. The convention was made to
  separate rounding in the result type from truncation before conversion (12-03 16:57, items 2 and 3). W already
  rests on 8.3.7. Reporting one permission as informational in the sum and as against CONVENTION in the quotient
  would treat one cause two ways." Item 4: "The middle zone stays as v2 has it." Item 5: "Your unclear case, a
  flushed quotient: it is the second permission, so the added sentence covers it. The η/2 term in B's zone is
  rounding in the result type and was always within the convention." Item 6: "Both checkers confirm that the added
  sentence does not readmit reading (c) and admits nothing beyond the two permissions. If either refuses, bring it
  back before the fold." Then: "Findings only, as before: no engine changes, nothing pushed or filed."
  The answers of ~14:04 to ~14:08, three questions; each answer is the label of the option he chose, and the text
  given with it is that option's, as the record has it. On the ground of `η_w ≤ η`, three options: "Containment
  (Recommended)", "First branch of (C)" and "Both, stated together". The answer: "Containment (Recommended)", whose
  text is "Ground η_w ≤ η on the existing 'wider binary format that contains the type' assumption. Say so in the
  rule, beside W_HP's Average figure, and in KNOWN-LIMITS beside W_BOTH, noting that (C)'s first branch also gives
  it and its second branch does not. No new assumption." ((C) is the assumption that W_BOTH rests on.) On the
  sentence "A result that matches reading (c) is reported as 'against CONVENTION'", two options: "Only (c) explains
  it (Recommended)" and "Leave as worded". The answer: "Only (c) explains it (Recommended)", whose text is quoted
  under Decides, item 11. On A3's sentence "Where (a) or (b) gives a value other than the mean, the difference is
  made in the result type", two options: "One pointer clause (Recommended)" and "Leave A3 as is". The answer: "One
  pointer clause (Recommended)", whose text is quoted under Decides, item 12.
  (The quotations are reflowed, and their words are the record's. Unlike the options of RG42, the texts of the
  options chosen at ~14:04 to ~14:08 are quoted, and Decides, items 2, 11 and 12, rest on them: there the owner's
  answer is the option, and the record gives no other words of his.)
- **Recorded:** here; the owner's records are `[withheld: record/RULING-20261205-1349-bound-v2-answers.md]`
  (its words are in `[withheld: record/OWNER-PASTE-20261205-1349-bound-v2-answers.md]`, below the header),
  `[withheld: record/RULING-20261205-1400-rg33-cs837.md]` and
  `[withheld: record/RULING-20261205-1406-etaw-containment-matches-c.md]`. The ruling of 2026-12-03:
  `[withheld: record/RULING-20261203-1405-m9-inexact-compare.md]`. The checks, in
  `[withheld: record/work/]`: `bound-v2-checks-6a-6b-20261205.md`, `bound-etaw-20261205.RESULT.md` and
  `rg33-cs837-20261205.RESULT.md`.
- **Status:** written 2026-12-05, and not part of a pin. Not read by a checker: this entry, the rule as
  placed in `_inexact-compare.md`, the text folded into `Average.md` and `Sum.md`, and the notes at RG33 and RG34.
  The two reads that this register asks for, before anything rests on an entry, have not been made.
  What was checked before the fold, each by its record. The two checks of item 6 of 13:49 were made by the session
  and found that version 2 carried neither item 1 nor item 2 of the ~14:05 ruling, and that the convention and the
  rule conflicted as worded at Average's quotient step (`bound-v2-checks-6a-6b-20261205.md`); the ~14:00 answer
  followed. The step of Decides, item 2, was read by one checker, its plant caught: the arithmetic confirmed, and
  `η_w ≤ η` found to follow from the containment assumption or from the first branch of the W_BOTH assumption, and
  not from its second branch (`bound-etaw-20261205.RESULT.md`); the ~14:06 answer on the ground followed. The
  sentence of Decides, item 8, was read by both checkers before it was in `Average.md`, each plant caught: both
  confirmed that it does not readmit reading (c) and admits nothing beyond the two permissions, which was the
  condition of item 6 of the ~14:00 answer (`rg33-cs837-20261205.RESULT.md`). The same record has their remarks
  beyond that condition. Two of them led to Decides, items 11 and 12. The third, on the sentence's "in the middle
  zone", is under Does not decide.
  Changed 2026-12-05, after the planted read for pin q (record
  `[withheld: record/work/defcheck-pinq-20261205.RESULT.md]`), by the owner's answers of 2026-12-05 ~14:33. The
  statement above that this entry, the rule and the folded text are not read by a checker is superseded; it was
  true when it was written. Both checkers read them as committed at `c8f5be6ea`, each with a planted error, and each
  caught its plant. Their findings went to the owner, who gave three answers, each the label of an option he chose.
  Answer 1, "Sum only; Average open (Recommended)", whose text is "Rule 1 applies to Sum. For an all-null Average,
  A6 stays open and whatever comes out is reported as informational. No new convention.": rule 1 of
  `_inexact-compare.md` says so and cites `Average.md` A6, and Decides, item 7, gains its last two sentences.
  Answer 2, the option to fold one checker's five findings and an editorial item as that checker words them; its
  label names the checker and is described, not quoted (RG24). In `_inexact-compare.md`: a sentence before rule 1,
  that an output on an empty snapshot is judged by `Sum.md` R2 and `Average.md` R2, and not by rule 1 or rule 3; in
  rule 2, that an empty set of finite values cannot overflow, so that with only +∞ the result must be +∞; in "The
  step for one operation", that the relative error of at most `t` holds for an addition or where no underflow
  occurs, and that the division keeps its absolute terms; in "Which aggregates" and in "What the figures rest on",
  that for `Complex` the division by the count and the bounds apply part by part, labelled an ASSUMPTION; in "Why
  this bound", `n ≥ 2` in the example of a residue that hides inside B, and, in place of "Any ordering's result
  passes, so a correct engine is never flagged", the sentence "Every result that some order of addition can
  produce, under B's setting, lies within B and so passes"; in rule 4's example, the rounded sum is named `ŝ`, and
  no longer `v`. In `Average.md`: `CS 8.3.7` is added to "Sources consulted", which the bullet Definitions above
  does not list. Answer 3, "Yes, 13:49 stands (Recommended)", whose text is "Items 2 and 3 of 13:49 govern how the
  middle zone is shared; item 4 of 14:00 only kept the zone itself. Open 2 is closed.": the second point of the
  rule's section "Open" is removed, and the fifth of the fold's eight things above has a note. The rule's sections
  "The rulings cited" and "Status" each gain a line for ~14:33. Nothing else is changed. Not read by a checker:
  this paragraph, the sentences added to Decides, item 7, the note in the fifth of the fold's things, and the
  passages that this paragraph lists.

## RG44. Each subscriber to the cached stream sees time reach ∞ after the last data event, and the stream then completes (Cache A4, in part, and no more of it): a CONVENTION by ruling of 2026-12-05, both checkers having found it NOT DERIVED; which punctuations the cached stream holds, and where, stays OPEN; the core is compared on data events only, as snapshots, on the ground of `Cache` R2

- **Definitions:** `Cache.md`. Every passage named here is marked "added by ruling of 2026-12-05". A new rule, R9,
  after R8, states the decided part. R8's last sentence no longer leaves to A4 whether the cached stream shows time
  reaching ∞ and whether it completes; the sentence as it stood is kept there in a parenthesis. A4 gains a note at
  its head, which says what is decided and what stays open; its text and its readings (a) to (c) are not rewritten,
  and the readings stay as readings of which punctuations the cached stream holds, and where. The section
  "Conventions (decided by the owner)" gains the entry "Convention RG44", a pointer; the sentence that opens that
  section, and the opening of the file, count three entries where they counted one (RG45 is the third). The last
  line of "Sources consulted" names this entry. Nothing else of the definition is changed for this entry: R2 is as
  it was, but for the pointer that RG45 adds to it.
- **Decides:**
  1. (His point 3, second paragraph.) One part of `Cache.md` A4, and no more of it. In his words: "R2 does not give
     one thing the core needs, and A4 says what turns on it. I rule that part of A4 and no more of it: each
     subscriber to the cached stream sees time reach infinity after the last data event, and the stream then
     completes." What A4 says turns on it: "the complete logical output of an operator placed after `Cache` is its
     output once time has reached ∞ on its input (model M22), and whether the cached stream brings time to ∞ is
     this point."
  2. (The same paragraph.) The label. In his words: "Label: DERIVED if both checkers confirm it from the sources,
     CONVENTION by this ruling otherwise." Neither checker confirmed it (Basis). So it is a CONVENTION by the ruling
     of 2026-12-05.
  3. (His point 3, third paragraph.) What stays open. In his words: "Which punctuations the cached stream holds, and
     where, stays OPEN, and no core result rests on it."
  4. (The same paragraph.) How a result that falls short is reported. In his words: "A core result that falls short
     of the complete output for this reason is reported against this part and comes to me first."
  5. (His point 3, first paragraph.) The data-only route, recorded as he gave it. In his words: "Cache: the
     data-only route. The models run on the data supplied to F7, and only data events are compared, as snapshots.
     The ground is Cache R2."
  6. (The same paragraph.) The engine's records, recorded as he gave it. In his words: "The 42 -ts-cache records are
     engine results: they ground nothing and may be cited only as a consistency check."
- **Does not decide:** the rest of A4. Which punctuations the cached stream holds, and where, is open as it is
  written, and A4's readings (a) to (c) stay as readings of that. One checker's reading of the reach, recorded as the
  checkers' record gives it, and not a rule: that punctuations stay open "then means the remaining choices; the
  ruling itself excludes any behaviour that fails to show terminal progress".
  Nor: the order among items of equal sync time (`Cache.md` A3); more than one subscription (A5: RG45); what
  `limit = 0` means (A1); whether a punctuation supplied to F7 is delivered (`Ingress.md` A14); one punctuation at
  `InfinitySyncTime` against two where the input supplied one (`OnCompletedPolicy.md` A4). Each stays open as it is
  written. By point 7 of the same ruling: "The other open points your costing lists (Cache A1, equal sync times, the
  punctuation points, TumblingWindowLifetime C1/RG3, A2 of Count, Sum and Aggregate) get no ruling from me. No core
  expectation may rest on one." Nor: any use outside the line (`Cache.md`, Scope), a cache that has been disposed
  among them (RG45, Decides, item 2). Nor: what either engine does.
  Not folded, because it is not a reading of a definition: Decides, items 5 and 6, which are recorded here as he
  gave them, change no text of `Cache.md` and are the session's to carry; and the line for this convention in
  `PROCESS.md`'s inventory of the conventions in force, which is the session's to add.
  Six things in the folded text are the fold's, and not the owner's words. First, the number: the ruling gives
  none, and RG43 was the last entry. Second, an entry for each of points 3, 4 and 5, where the ruling is one text.
  Third, the sign "∞" for his "infinity", in the heading and in `Cache.md`, as the definitions write it. Fourth, the
  number R9 and its place after R8. Fifth, that no sentence is added for an input stream with no data event: his
  words are "after the last data event", the rule is stated in them, and the edge case "Empty input, and completion
  with no data" of `Cache.md` is left as written. Whether the convention reaches that case is his to say. Sixth,
  the last sentence of R9, that a cache that has been disposed is outside the line: it is from his point 4 ("a
  disposed cache stays outside the line"), and point 3 does not say it.
- **Basis:** a CONVENTION by the ruling of 2026-12-05, on the owner's own condition (Decides, item 2). Both
  checkers, reading separately, found the point NOT DERIVED from the sources he named, WITHIN its stated reach, and
  in conflict with no rule of the definitions. The step that both found missing, by their record: "that a
  subscription to the cache reproduces the input's terminal time advancement and completion. "Stores a complete
  stream" supports it but does not settle A4's other readings; "can be used in all contexts that expect a stream"
  gives no guarantee of terminal progress (streams can have different completion policies); `Cache` R1's blocking
  concerns filling the cache, not later subscribers." The sources he named: ING p.5, "A stream cache is still a
  value of type IStreamable and can be used in all contexts that expect a stream"; `XML:StreamCache`, "Stores a
  complete stream"; ING p.1, "each stream event is either a data value (tagged with timestamps) or else a
  punctuation"; `OnCompletedPolicy.md` R4 and R13, for the input stream.
  Both checkers remarked that R4 holds where the input has supplied no punctuation at `InfinitySyncTime`
  (`OnCompletedPolicy.md` A4 leaves one against two open where one was supplied; R13 carries it to F7, subject to
  `Ingress.md` A14), and, by their record, that the point's wording ("time reach infinity after the last data
  event") holds under either.
- **Ruling** (the owner, 2026-12-05 16:18; his scope ruling, point 3). "The core" is his term, and the definitions do
  not define it. Point 3, whole: "Cache: the data-only route. The models run on
  the data supplied to F7, and only data events are compared, as snapshots. The ground is Cache R2. The 42 -ts-cache
  records are engine results: they ground nothing and may be cited only as a consistency check. R2 does not give one
  thing the core needs, and A4 says what turns on it. I rule that part of A4 and no more of it: each subscriber to
  the cached stream sees time reach infinity after the last data event, and the stream then completes. Sources to
  test it against: ING p.5 "A stream cache is still a value of type IStreamable and can be used in all contexts that
  expect a stream"; XML:StreamCache "Stores a complete stream"; ING p.1 on what a stream event is; OnCompletedPolicy
  R4 and R13 for the input stream. Label: DERIVED if both checkers confirm it from the sources, CONVENTION by this
  ruling otherwise. Which punctuations the cached stream holds, and where, stays OPEN, and no core result rests on
  it. A core result that falls short of the complete output for this reason is reported against this part and comes
  to me first." Point 7, its first two sentences, is quoted under Does not decide. Point 8, its first sentence:
  "Points 3, 4 and 5 go into the definitions marked "added by ruling of 2026-12-05", are read by both checkers
  before the fold, and land in a new pin."
  (The quotations are reflowed, and their words are the record's. The owner's name does not occur in them.)
- **Recorded:** here; the owner's record is `[withheld: record/RULING-20261205-1618-oracle-core-scope.md]`,
  and its points 3 to 5, 7 and 8 as the fold had them are in
  `[withheld: record/work/owner-words-core-rulings-20261205.md]`. The checkers' record:
  `[withheld: record/work/core-rulings-3-4-5-20261205.RESULT.md]`.
- **Status:** written 2026-12-05, after pin q, and not part of a pin. The point itself, in the owner's words, was
  read by both checkers before the fold, as his point 8 asks: each read it against the definitions as they stood at
  `fd9a95849` and the sources he named, each with a planted error, and each caught its plant (the checkers' record
  above). Not read by a checker: this entry, and the text folded for it into `Cache.md` (the opening, Conventions,
  R8's last sentence, R9, the note at the head of A4, and the last line of "Sources consulted"). The two reads that
  this register asks for, before anything rests on an entry, have not been made. The entry and that text land in a
  new pin once they are read (his point 8).
  Changed 2026-12-05, after pin r's read, round 1 (record
  `[withheld: record/work/defcheck-pinr-20261205.RESULT.md]`), which read this entry and the text folded for it
  as they stood at commit `7b85a3d9f`, each checker with a planted error, and each caught its plant. So the
  statement above that the entry and that text are not read by a checker is superseded; it was true when it was
  written. Both checkers reported one fault in this entry: a sentence at the opening of Ruling described what "the
  core" is. The fault was the fold's and not
  the owner's: the sentence was not his, and came from the introduction that the session wrote to the record of his
  words. It is removed. In its place Ruling says that "the core" is his term and that the definitions do not define
  it. His quoted words are as they were, every sentence of point 3 included. Nothing else of the entry is changed.
  The sentence of Ruling on "the core", and this paragraph: written 2026-12-05, after pin r's read, round 1; to be
  read in round 2.

## RG45. `Cache` R2 holds for each subscription to a cache that has not been disposed: each receives the data events of the input stream (Cache A5, in part): a CONVENTION by ruling of 2026-12-05, both checkers having found it NOT DERIVED; the order of items of equal sync time stays A3, and a disposed cache stays outside the line

- **Definitions:** `Cache.md`. Every passage named here is marked "added by ruling of 2026-12-05". A new rule, R10,
  after R9, states the decided part, and R2 gains one sentence that points to it; R2's wording is otherwise as it
  was. A5 gains a note at its head, which says what is decided and what stays open; its text is not rewritten. The
  section "Conventions (decided by the owner)" gains the entry "Convention RG45", a pointer (the counts: RG44,
  Definitions). The last line of "Sources consulted" names this entry. Nothing else of the definition is changed
  for this entry.
- **Decides:**
  1. (His point 4.) `Cache.md` A5, for a cache that has not been disposed. In his words: "Cache A5. Cache R2 holds
     for each subscription to a cache that has not been disposed: each receives the data events of the input
     stream."
  2. (His point 4.) What it leaves where it was. In his words: "The order of items of equal sync time stays A3, and
     a disposed cache stays outside the line."
  3. (His point 4.) The label. In his words: "Same label condition as point 3." That condition is quoted at RG44
     (Decides, item 2). Neither checker confirmed the point (Basis). So it is a CONVENTION by the ruling of
     2026-12-05.
  4. (His point 4, last sentence.) How the core subscribes, recorded as he gave it. In his words: "The core's
     scenarios subscribe to a cache as the oracle does, and each result records which subscription to its cache it
     was." One checker remarked, by the checkers' record, that this record of which subscription a result came from
     "adds traceability, not evidence for replay".
- **Does not decide:** the order of items of equal sync time, which stays `Cache.md` A3 (Decides, item 2); what a
  subscription to a cache that has been disposed receives, which stays outside the line, and for which `Cache.md`
  gives no rule (A5); which punctuations a subscription receives, and where (A4, open; RG44, Decides, item 3). That
  each subscriber sees time reach ∞ after the last data event, and that the stream then completes, is RG44's, and
  not this entry's. Nor: any other open point (RG44, Does not decide, quotes his point 7). Nor: what either engine
  does.
  Not folded, because it is not a reading of a definition: Decides, item 4, which is of the core's scenarios and
  results and is the session's to carry; and the line for this convention in `PROCESS.md`'s inventory of the
  conventions in force, which is the session's to add.
  Four things in the folded text are the fold's, and not the owner's words. First, the number. Second, the number
  R10, and a rule of its own with a pointer in R2, where the decided part could have been written into R2. Third,
  that `Cache.md`'s Scope is not changed: his word is that a disposed cache "stays" outside the line, Scope's list
  of uses outside the line does not name it, and A5 and R10 say it. Fourth, that this entry adds no sentence on how
  an engine result that differs is reported: his point 4 gives none, and the standing rule for every rule labelled
  CONVENTION (RG34, Decides, item 7; RG35, Decides, item 4) is not restated here.
- **Basis:** a CONVENTION by the ruling of 2026-12-05, on the owner's own condition (Decides, item 3). Both
  checkers, reading separately, found the point NOT DERIVED from the sources he named, WITHIN its stated reach, and
  in conflict with no rule of the definitions. The step that both found missing, by their record: "that every
  subscription to an undisposed cache receives the whole data. "for subsequent iteration over the data" and the
  `Subscribe` summaries do not quantify repeated subscriptions or promise replay; A5 limits R2 to what one
  subscription receives." The sources he named: `XML:StreamCache`, "for subsequent iteration over the data"; ING
  p.5, as quoted at RG44; `XML:Subscribe`.
- **Ruling** (the owner, 2026-12-05 16:18; his scope ruling, point 4). Point 4, whole: "Cache A5. Cache R2 holds for
  each subscription to a cache that has not been disposed: each receives the data events of the input stream.
  Sources to test it against: XML:StreamCache "for subsequent iteration over the data"; ING p.5 as quoted above;
  XML:Subscribe. Same label condition as point 3. The order of items of equal sync time stays A3, and a disposed
  cache stays outside the line. The core's scenarios subscribe to a cache as the oracle does, and each result
  records which subscription to its cache it was." Points 7 and 8 of the same ruling are quoted at RG44.
  (The quotation is reflowed, and its words are the record's.)
- **Recorded:** here; the records are those of RG44 (Recorded).
- **Status:** written 2026-12-05, after pin q, and not part of a pin. The point itself, in the owner's words, was
  read by both checkers before the fold, in the read that RG44's Status describes, each plant caught. Not read by a
  checker: this entry, and the text folded for it into `Cache.md` (the opening, Conventions, the sentence added to
  R2, R10, the note at the head of A5, and the last line of "Sources consulted"). The two reads that this register
  asks for, before anything rests on an entry, have not been made. The entry and that text land in a new pin once
  they are read (his point 8).

## RG46. For a key of type `int`, with no comparer supplied by the caller, two keys are equal exactly when they are the same integer value (Join A8; GroupApply A1; for `int` only): a CONVENTION by ruling of 2026-12-05, both checkers having found it NOT DERIVED; A8 and A1 stay open for every other key type

- **Definitions:** `Join.md` and `GroupApply.md`. Every passage named here is marked "added by ruling of
  2026-12-05". In `Join.md`: A8 gains a note at its head, that this entry answers the point for `int` keys with no
  comparer supplied by the caller and that it stays open for every other key type; and R15 gains a pointer after
  the sentence that leaves to A8 which comparer applies where the caller has supplied none ("It is A8."). In
  `GroupApply.md`: A1 gains a note of the same kind at its head; and the sentence that opens the Rules, "When two
  key values are equal is A1.", gains a pointer. No rule's wording is otherwise changed, and no reading of A8 or of
  A1 is rewritten.
  Added 2026-12-05, after pin r's read, round 1: each of the two files gains a section "Conventions (decided by the
  owner)", placed before its Rules, with a one-line opener and the entry "Convention RG46". The entry is a pointer:
  it gives the convention's name, where its wording lives and the date the owner ruled it, and it restates no rule
  (RG35, Decides, items 1 and 2). It is marked "added by ruling of 2026-12-05".
- **Decides:**
  1. (His point 5.) The equality of `int` keys. In his words: "Int keys. For a key of type int, with no comparer
     supplied by the caller, two keys are equal exactly when they are the same integer value."
  2. (His point 5.) Its reach. In his words: "This answers Join A8 and GroupApply A1 for int only." And: "A8 and A1
     stay open for every other key type."
  3. (His point 5.) The label. In his words: "Same label condition as point 3." That condition is quoted at RG44
     (Decides, item 2). Neither checker confirmed the point (Basis). So it is a CONVENTION by the ruling of
     2026-12-05.
- **Does not decide:** any other key type; a key for which the caller has supplied a comparer. `Join.md` A8 and
  `GroupApply.md` A1 stay open for those as they are written.
  Nor: which reading of A8 or of A1 holds. The checkers' finding, by their record: readings A8 (a) and A1 (a), the
  type's default equality, give the equality of Decides, item 1; A8 (b), A1 (b) and A1 (c) do not establish it
  (under A8 (b) and A1 (c) "the comparer is the system's and its equality is unspecified", and A1 (b) "does not
  state its fallback"); and no reading gives a different equality for `int`.
  Nor: `Join.md` A1, or R15's statement on two null keys and the restriction it carries, which stand as written;
  the other things that `GroupApply.md` A1 lists as open. Nor: any other open point (RG44, Does not decide, quotes
  his point 7). Nor: what either engine does.
  Not folded, because it is not a reading of a definition: the line for this convention in `PROCESS.md`'s inventory
  of the conventions in force, which is the session's to add.
  Four things in the folded text are the fold's, and not the owner's words. First, the number. Second, that the
  notes say the point is answered for `int` keys and name no reading of A8 or of A1 as chosen: his words give the
  equality, and say that it "answers Join A8 and GroupApply A1 for int only". Third, the section "Conventions
  (decided by the owner)" of `Join.md` and of `GroupApply.md`, and its entry for this convention: his point 5 does
  not ask for them, and RG35 (Decides, item 1) does, for every convention in force. As first written on 2026-12-05,
  this entry said here that neither file had such a section, that no entry was made in one, and that the listing
  RG35 asks for was not made by the fold. Both checkers found that the lack of a section is no exception (Status),
  and the sections and entries were added the same day, in round 2. Each section holds this entry's pointer only;
  the fold lists there no other ruling that binds the file. Fourth, that this entry
  adds no sentence on how an engine result that differs is reported: his point 5 gives none, and the standing rule
  for every rule labelled CONVENTION (RG34, Decides, item 7; RG35, Decides, item 4) is not restated here.
- **Basis:** a CONVENTION by the ruling of 2026-12-05, on the owner's own condition (Decides, item 3). Both
  checkers, reading separately, found the point NOT DERIVED from the sources he named, WITHIN its stated reach, and
  in conflict with no rule of the definitions. The step that both found missing, by their record: "the bridge from
  `Int32.Equals` to the equality Trill actually uses when no comparer is supplied." And, of both: "no reading
  affirmatively gives a different equality for `int`; the gap is evidentiary." The sources he named: TRILL14 p.6,
  "each distinct key"; INT p.17, "the same distinct value of the key"; QWG p.11, "pairs where the ProcessIds from
  the two streams match"; and `DOTNET:Int32.Equals` (Microsoft Learn, "Int32.Equals Method", `Equals(Int32)`,
  Returns; fetched 2026-12-05, `[withheld: record/sources/dotnet/Int32.Equals-20261205.txt]`): "`true` if `obj` has the same value as
  this instance; otherwise, `false`."
- **Ruling** (the owner, 2026-12-05 16:18; his scope ruling, point 5). Point 5, whole: "Int keys. For a key of type int,
  with no comparer supplied by the caller, two keys are equal exactly when they are the same integer value. This
  answers Join A8 and GroupApply A1 for int only. Sources to test it against: TRILL14 p.6 "each distinct key"; INT
  p.17 "the same distinct value of the key"; QWG p.11 "pairs where the ProcessIds from the two streams match";
  Microsoft Learn, Int32.Equals(Int32): "true if obj has the same value as this instance; otherwise, false." Same
  label condition as point 3. A8 and A1 stay open for every other key type." Points 7 and 8 of the same ruling are
  quoted at RG44.
  (The quotation is reflowed, and its words are the record's.)
- **Recorded:** here; the records are those of RG44 (Recorded).
- **Status:** written 2026-12-05, after pin q, and not part of a pin. The point itself, in the owner's words, was
  read by both checkers before the fold, in the read that RG44's Status describes, each plant caught. Not read by a
  checker: this entry, and the text folded for it into `Join.md` (the note at the head of A8, and the pointer in
  R15) and into `GroupApply.md` (the note at the head of A1, and the pointer at the opening of the Rules). The two
  reads that this register asks for, before anything rests on an entry, have not been made. The entry and that text
  land in a new pin once they are read (his point 8).
  Changed 2026-12-05, after pin r's read, round 1 (record
  `[withheld: record/work/defcheck-pinr-20261205.RESULT.md]`), which read this entry and the text folded for it
  as they stood at commit `7b85a3d9f`, each checker with a planted error, and each caught its plant. So the
  statement above that the entry and that text are not read by a checker is superseded; it was true when it was
  written. Both checkers reported one fault here: RG35 (Decides, item 1) asks that every convention in force have
  an entry in the section "Conventions (decided by the owner)" of its definition, `Join.md` and `GroupApply.md` had
  no such section, and so this convention had no entry; the lack of a section is no exception. The fault was the
  fold's. Each file now has the section, before its Rules, with the entry "Convention RG46", a pointer. In this
  entry, Definitions gains its last paragraph, and the third of the fold's four things is rewritten to say that the
  entries exist and when they were added. No rule, label or reading is changed, in this entry or in either file.
  The two sections, the paragraph added to Definitions, the third of the fold's things as rewritten, and this
  paragraph: written 2026-12-05, after pin r's read, round 1; to be read in round 2.

## RG47. In `Aggregate`, R10's waiver and the Event form's coverage are per snapshot, and so is A3's waiver, for a pure merger: each DERIVED, by the confirmation of three checks from the quoted sentences; A3 is named as the exception in R10, in the Event form and in three Edge cases, a clarification that adds no reading; R7's start rule stays per key: a RULING; the rules that `Sum.md` lists for all four families are stated, for S3 and S4, for the one-aggregate call: a RULING, with the owner's reason; what the query delivers before or after an error is not decided (Aggregate R10, Event form, Edge cases, A3, R7; Sum, the record's "line 41"): by the owner's rulings of 2026-12-07 and 2026-12-08

- **Definitions:** `Aggregate.md` and `Sum.md`. Each passage named here carries a mark, "clarified by ruling of
  2026-12-08" or, for R7's sentence, "Added by ruling of 2026-12-08", and each mark points to this entry. In
  `Aggregate.md`: the last sentence of R2 and of R5; R10, from "Where an aggregate's own definition" to its mark;
  the sentence in parenthesis at the
  end of R7; the first bullet of the Event form, from "They cover a time" to its mark, and the words "and A3" in
  the parenthesis that closes it; in the Edge cases
  "Simultaneous timestamps", "A single event" and "One aggregate has nothing to report", the words that name A3;
  and A3, from "No source says how often" to its mark. In `Sum.md`: the paragraph that says which rules apply to
  which family (the record's "line 41"), from "For S3 and S4" to its mark.
  The text came in three folds, all of 2026-12-08. The first is in pin t (commit `bf8ccd5a3`): the four
  clarifications and R7's sentence, with the owner's changes of ~15:03 (Ruling). The second was written with this
  entry, and is in pin u (commit `7b16a71d7`): it names A3 in R10, in the Event form and in the three Edge cases
  (Decides, item 3), adds the words "For a
  merger that is pure" to one sentence of A3 (Decides, item 2), and adds the pointer to this entry to every mark.
  The third follows his ruling of ~17:32 on the read for pin u: it fits the words of passages that the first two
  wrote or left, and adds no reading (Decides, item 7).
  No other wording of either file is changed for this entry.
  Added 2026-12-09: a fourth fold, on the owner's ruling of 2026-12-09 ~10:05, adds three passages to `Aggregate.md`,
  each with the mark "clarified by ruling of 2026-12-09" and a pointer to this entry: in A3, after its first sentence,
  the passage that he gave for it; the last sentence of A4; and the last sentence of R1 (Decides, item 8).
- **Decides:**
  1. R10's waiver, and the Event form's coverage: per snapshot. In his words (2026-12-08 ~08:53, item 1): "R1, R2
     and R5 are checked at every snapshot of a key at which every aggregate in the call is defined, even when the
     same key has undefined snapshots elsewhere." And (the same ruling, item 5): "The clarification for the next
     pin then says "snapshot" in R10 and the Event form." So, as R10 now has it: where an aggregate's own
     definition leaves its output open at a snapshot `S_k(t)`, R1, R2 and R5 of `Aggregate.md` are not stated for
     key `k` at `t`; at every other snapshot, of that key or another, at which every aggregate in the call gives an
     output by its own definition, they are stated as before, under their own conditions. The Event form's first
     bullet says the same of the times that the output events cover. The sentences are those of the first fold,
     with his changes of ~15:03 (items A to D). DERIVED (Basis, item 1).
  2. A3's waiver: per snapshot, for a pure merger. In his words (2026-12-08 ~09:32, item 2), of A3's sentence: "the
     sentence leaves uncovered the evaluation that throws or returns null, and R2 still states the value at a
     snapshot where the merger returns an ordinary value." The sentence of A3 that states it is his (~15:03,
     item F), as he amended it (~15:26, item 2): "For a merger that is pure, at every other snapshot at which every
     aggregate gives an output and the merger returns an ordinary value, R2 states the value as before." And, in
     the same item: "A merger that is not pure stays uncovered as a whole, as A3's first sentence has it." DERIVED,
     for a pure merger (Basis, item 2).
  3. A3 is named as the exception. In his words (2026-12-08 ~15:26, item 1): "The open finding: write the exception
     in, with your three wordings. It adds no reading: A3 is already the exception in both checkers' reading, and
     the passages should not depend on the reader knowing that." The three wordings, as they were put to him. In
     R10, a sentence: "In a call with a merger, A3 also applies at each snapshot." In the Event form, the condition
     for coverage gains the words "and, in a call with a merger, the merger returns an ordinary value (A3)". In the
     three Edge cases, A3 is added to the conditions that each states for there to be an output. This item is a
     clarification that adds no reading, in his words. It has no label of its own: what it points to is A3, and
     A3's grain is item 2.
  4. R7's start rule stays per key. In his words (2026-12-08 ~08:53, item 1): "R7's start rule stays per key." And
     (~15:03, item H): "R7. The layer does not apply R7's start restriction to a key that has an open snapshot, by
     my 08:53 ruling, and the text does not say so. Add one sentence beside R7 or in the ambiguities, marked "added
     by ruling of 2026-12-08", that records it as it stands in ROUNDS.md. If you think R7's words already give it,
     quote them to me instead." The sentence added to R7: "the restriction on when the output value can change is
     applied for each key, and only to a key every non-empty snapshot of which has an output from every aggregate
     and an ordinary value from `merger`; a key that has an open snapshot (R10, A3) at any time is not held to it
     at any of its times." A RULING.
  5. `Sum.md`, the record's "line 41": "R1 to R7, R9 to R14 and R16 apply to all four families." For S3 and S4 the
     rules it lists are stated for the one-aggregate call `source.Aggregate(w => w.Sum(selector))`; where
     `w.Sum(selector)` is one of several aggregates in a call, the last sentence of `Sum.md` R10 governs it, and
     the call's output is that of `Aggregate.md`. A RULING, with his reason (2026-12-07 ~14:22, items 1 and 2).
     Item 1: "Line 41 is right as text and was missing from the form test, so cite it. It does not change the
     placements. Sum.md introduces S3 and S4 as "the same two as aggregates, with the same summaries, used as
     `source.Aggregate(w => w.Sum(selector))`". That is the one-aggregate form, which R10's first half equates with
     the operator and which the oracle never calls. For `w.Sum` as one of several aggregates, R10's second half is
     what the file states: it "contributes the value of R1 for each snapshot"." Item 2: "The test of that reading
     is R5. Line 41 lists R5 among the rules that apply to all four families. R5 says the output has "a payload of
     type T" and "The payload is the bare value". P1's output payload is the merger's result, not the bare sum. So
     line 41 cannot mean that R5 holds of every call containing `w.Sum`; it holds of the S3 call the signature
     section shows. The same goes for R2, R6, R11, R12 and R14. Line 41 lists each of them ("R9 to R14" includes
     R12 and R14), each is about the output stream, and in P1 that stream is Aggregate's (its R2, R4, R6, R7, R8,
     R9)." In these two items the rule numbers are those of `Sum.md`, but for the last parenthesis, which is of
     `Aggregate.md`. He asked for the clarification in item 4 of the same ruling: "For the next pin, with the
     per-key wording: propose a clarification of line 41 that says which use of S3 and S4 the listed rules are
     stated for, and that R10's second half governs a call with several aggregates." He approved its text with two
     changes (2026-12-08 ~15:03, item E): "3, Sum.md line 41: approved, with two small changes. Move "R8 and R15
     apply to S2 and S4." up to follow the first sentence, so that the scope sentence covers every rule listed. Say
     "R10's last sentence" in place of "second sentence", since a parenthesis sits between the two."
     ("The form test", "the placements", "the oracle" and "P1" are the record's terms, and the definitions do not
     define them. By his own sentence, P1 is a call whose output payload is the merger's result.)
  6. The per-key wording is overtaken. His ruling of 2026-12-07 ~14:15, item 4, asked for "per key" wording: "Item
     6, the per-key reading: both families agree from the text, so it folds. Two things remain. R10 still says "for
     a call that uses it" and the Event form "every non-empty snapshot of the input". Propose "per key" wording for
     both with batch 3's close, for the next pin, as a clarification. And check8's A3 branch goes to round 19 as
     you plan." His ruling of 2026-12-08 ~08:53 overtook it, on the question whether to keep that per-key reading:
     "Per snapshot, with two additions." The wording folded for R10's waiver and for the Event form's coverage is
     item 1's. What stays per key is R12, and R7's start rule (item 4).
  7. The words fitted after pin u, by the third fold. In his words (2026-12-08 ~17:32, item 1): "Fold points 1, 2,
     4, 5 and 6 as you recommend. None adds a reading or changes a label. The author fits the words; both readers
     confirm or refuse." And (item 2): "Fold a pointer in each to where it is not stated, in the fewest words." The
     points are those of the session's record of the read for pin u (Recorded); both items are quoted whole under
     Ruling. What the fold wrote, in `Aggregate.md` but for point 5.
     Point 1, the Event form's first bullet: its list of open questions gains "in a call with a merger, an
     evaluation of the merger at that snapshot that throws or returns null, A3"; after the list stands "A merger
     that is not pure is uncovered as a whole (A3), and the words "for that key at that snapshot" do not fit it.";
     and the parenthesis that closes the bullet reads "(inferred from R1, R2, R4, R5, R10 and A3.)".
     Point 2, "Simultaneous timestamps": "otherwise it is open with A4, with A3 or with the aggregate's own
     ambiguity (Event form)".
     Point 4, the Event form and "A single event": the condition on the merger reads, in his words, "the merger is
     pure and returns an ordinary value (A3)". Item 3 gives the Event form's words as they were put to him, before
     this change.
     Point 6, "A single event", of `TopK` with `k > 1`: "one output throughout `[Vs, Ve)` under its readings (a)
     and (b) when, in a call with a merger, the merger is pure and returns an ordinary value (A3); an error under
     (c); no output under (d)".
     His item 2: R2 gains the sentence "Where else R2 is not stated: R10; A3.", and R5 the same sentence of R5.
     Point 5, in `Sum.md`: the mark on the paragraph of item 5 reads "clarified by ruling of 2026-12-08,
     `RULINGS.md` RG47", and no longer says that this entry names round 22 and check12 for that paragraph, which
     is a RULING.
     None of this has a label: by his words none adds a reading or changes a label.
     His item 4 asked, in the same fold, for a list of "every sentence in Aggregate.md that says an output exists,
     or what its value is, for a call that can have a merger", each with one of three answers. In his words: "The
     list goes in the fold record." The list led to no change beyond those above.
  8. Added 2026-12-09, by a fourth fold, on the owner's ruling of 2026-12-09 ~10:05 (record
     `[withheld: record/RULING-20261209-1005-pinw-a3-sentence-sumnumeric-order.md]`). What the fold wrote,
     in `Aggregate.md`.
     In A3, after its first sentence, the passage that he gave, word for word (item 1c): "For a merger that is not
     pure: R2, R5 and R7 are not stated for the call at any snapshot, nor is the Event form's coverage of a non-empty
     snapshot, nor an Edge case's "one output". Still stated for it, as written: R4; R6; R8, which says when an output
     may appear and not that there is one; R12, for each key; the Event form's first sentence; and what each aggregate
     contributes under R10's conditions. R1 does not apply (G1 has no merger)." Its ground is the answer that both
     families gave, from the definitions as pinned at v, to the question what those definitions state for a call whose
     merger is not pure: that some rules are still stated for such a call and others are not, with the same table,
     rule by rule (record `[withheld: record/work/q-merger-not-pure-pinv-20261209.RESULT.md]`, which calls that
     answer (c)). In his words (item 1b): "The merger answer is accepted as DERIVED: answer (c), with the table as
     both gave it." And of the passage (item 1c): "It is recorded as a dated addition to RG47 (row 4 already brings
     RG47's Status up to date), not as a new entry." (Row 4 is the open-points register's row on this entry's Status.)
     The label DERIVED is of that answer. Whether the passage says what the table says, and no more, is put to both
     readers (Status). No other sentence of A3 is changed.
     At the end of A4: "Case (i), reading (b), and case (ii), reading (a), give their one output when, in a call with
     a merger, the merger is pure and returns an ordinary value (A3)." The condition on the merger is that of item 7,
     point 4. This is the point on A4's readings that the read for pin v raised and that went to the open-points
     register (Status).
     At the end of R1: "Where else R1 is not stated: R10.", in the words of the pointers that item 7 gave R2 and R5.
     It does not name A3: R1 is of the call with one aggregate, which has no merger.
     Of those two, in his words (item 1d): "All seven rows ride the pin as your table has them." (The rows are rows of
     the open-points register that waited for a pin, as the session listed them for him; these are two of them, and
     the row on this entry's Status is a third.) The wording of the two sentences is the fold's. Neither has a label
     of its own.
- **Does not decide:** what the query delivers before or after an error. In his words (2026-12-08 ~15:03, item A):
  "Common to 1, 2 and 4. Each speaks of output the query delivers. That is the scope both families said YES under
  (row B asked about "an Accepted output"). Say it in the text: where the open question admits an error (TopK.md A5
  reading (c); a merger evaluation that throws), no source says what the query delivers before or after the error,
  and the passage does not either. As drafted, "for that key at that snapshot only" and "R2 still states the value
  at every other snapshot" would state it." So R10, the Event form's first bullet and A3 each say that they speak
  of output the query delivers, and that they do not say what it delivers before or after an error. Items 1 and 2
  are of that output and of no other.
  His item 2 of ~08:53 is of what the checking layer charges an outcome with, and not of what the query delivers.
  It is recorded here as he gave it, and it changes no text of a definition: "Addition, errors. TopK.md A5 reading
  (c) is "an error" at a snapshot with too few candidates. An outcome that ends in an error which an open reading
  permits at an undefined snapshot is not charged with the snapshots after that error, for any key. Before round 22
  goes out, say whether the layer's interrupted outcomes already give this, and put it in the brief either way."
  Nor: what the output is at a snapshot where an aggregate's own definition leaves its output open (`TopK.md` A5,
  A6 and A9; the percentiles' A5 and A2), or where an evaluation of the merger throws or returns null
  (`Aggregate.md` A3); each stays open as it is written. Nor: a merger that is not pure, which stays uncovered as a
  whole (Decides, item 2); how often the merger is evaluated (A3); a call with a filtered position (A4). Nor: any
  rule of `Sum.md` but the scope of the paragraph named in Decides, item 5. Nor: what either engine does.
  Seven things in this entry and in the folded text are the fold's, and not the owner's words. First, the number:
  his words are "next free number", and RG46 was the last entry. Second, the word DERIVED in Decides, items 1 and
  2: he gives what those readings rest on and no label word (Basis, item 1). He has since accepted the word as his
  label (2026-12-08 ~17:32, item 6; quoted at Basis, item 1). Third, the wording of R7's sentence:
  he asked for one sentence that records the point, the fold wrote it, and he accepted pin t as reported, that
  sentence among the things he names (~15:26, item 4). Fourth, how A3 is named in the three Edge cases. The wording
  put to him was "and A3", added in the fewest words that read correctly in each, and for "A single event" a
  condition on the merger worded as the Event form's. The fold's words are "R1, R2, R10 and A3" in "Simultaneous
  timestamps"; "and, in a call with a merger, the merger returns an ordinary value (A3)," in "A single event"; and
  "and A3, in a call with a merger" in "One aggregate has nothing to report". (Those are the second fold's words;
  the third fold changed them in the first two of these Edge cases: Decides, item 7.) Fifth, the marks on those
  three Edge
  cases, which name the words added and this entry and do not name the two checks: the checks read the readings of
  items 1 and 2, and not these words. He has ruled on this choice (2026-12-08 ~17:32, item 3): "On 3: item G does
  not reach passages changed after pin t, and a mark that points to RG47 meets it." (His "3" is the third of the
  eight points of the read for pin u, that these marks do not name the two checks; item G is quoted under Ruling.)
  Sixth, that neither file gains an entry in a section "Conventions (decided by
  the owner)": no part of this entry is a CONVENTION. Seventh, the words in square brackets in the quotations
  (Ruling, its last paragraph).
  Of the third fold (Decides, item 7), four more things are the fold's, and not his words. First, the words of the
  list's new question and of the two pointers in R2 and R5; for the pointers his words are "in the fewest words".
  The condition on the merger is his word for word, and the sentence on a merger that is not pure is his but for
  its pointer to A3 and for "the words" where he has "the list's lead-in". Second, that the parenthesis which
  closes the Event form's first bullet names A3. In his words: "Whether the closing "(inferred from ...)" names A3
  is the author's to propose." The fold proposes that it does, because the bullet's condition on the merger has
  its words in A3 and in no rule that the parenthesis lists. Third, in the sentence of "A single event" on `TopK`
  with `k > 1`, the word "when" before the condition on the merger, and the two semicolons that now part the
  sentence's three cases. Fourth, the marks: the new sentences of R2 and R5 and the words "and A3" in that
  parenthesis each carry a mark of their own; the marks of "Simultaneous timestamps" and "A single event" name
  the words as they now stand; and the other words of the third fold stand inside the Event form's passage,
  under the mark it had.
- **Basis:**
  1. Decides, item 1: DERIVED, by the confirmation of three checks, each from the sentences that he gave as grounds
     (2026-12-08 ~08:53, item 1): "Aggregate.md: `r_i(t)` is "the result of the `i`-th aggregate over `S_k(t)`, as
     that aggregate's own definition gives it"; R2 holds "For every such `t`"." And: "TopK.md R1: "stated for `k >=
     1`, for a snapshot that holds at least `k` candidates", and "not stated for a snapshot with fewer than `k`
     candidates"." The confirmation is by three model families (the checks of round 22 and check12, and a third
     family's read). The words in that parenthesis are the session's, from the page of his words that was given
     to the checkers, and he accepted them (2026-12-08 ~15:34, item 1): "I accept that wording, and the RULINGS.md
     entry may use it." Round 22, row A: YES ("per snapshot, from the
     ruling's sentences", by the record). check12, row A: YES; it carried a planted error and caught it. A third
     read, of 2026-12-08: YES to this reading, "with R7's start rule per key", by its record; it carried a planted
     error and caught it. The third read noted that the reading is of output that is delivered, since `TopK.md` A5
     reading (c) admits an error, and of unfiltered positions; that is the scope of his item A (Does not decide).
     The words the label rests on are his: "the two per-snapshot readings were confirmed from the quoted sentences
     by [three model families (the checks of round 22 and check12, and a third family's read)]" (~15:26, item 3),
     and "Both families now confirm both readings from the quoted sentences." (~09:32, item 1). He names no label there. DERIVED is the fold's word, in the form of RG41,
     where a confirmation by the checkers gave that label; if the label is to be another, that is his to say. He
     has said (2026-12-08 ~17:32, item 6): "DERIVED on the two per-snapshot readings stays, as my label. RG47
     already gives its scope (Decides 1 and 2; Does not decide). Where it says the label is "his to say", record
     that I accepted it on 2026-12-08." So the word that the fold chose is his label, accepted on 2026-12-08, with
     the scope that Decides, items 1 and 2, and Does not decide give it. He
     had ruled the reading before the checks read it (~08:53: "Per snapshot, with two additions."), so it stands by
     his ruling as well.
     The grain, in his words (~15:03, item B): "Common to 1 and 4. The per-snapshot grain rests on R1 and R2 being
     stated for every `t`, and on each aggregate's own R1 being stated per snapshot. R12 gives the per-key grain
     only. Replace "by R12" and "(R12)" with words to that effect, for example: "R1 and R2 are stated for every
     `t`, and R12 for each key.""
  2. Decides, item 2: DERIVED, for a pure merger, by the confirmation of the same three checks. What the reading
     rests on is the sentences that he gave for it, and the question as he put it (2026-12-08 ~09:00, item 2).
     R2: "For every such `t` the output snapshot has exactly one element, with payload `merger(r_1(t), ...,
     r_N(t))`". A3, as it stood at pin s: "No source says how often it is evaluated, or covers one that throws, is
     not pure, or returns null. Its value is whatever the user's expression computes from the results". The
     question: "in an Accepted output, at a snapshot where every aggregate is defined and the merger returns an
     ordinary value, is the value fixed, even when the merger throws or returns null at another snapshot of the
     same key?" ("An Accepted output" is the record's term, and the definitions do not define it; his item A, under
     Does not decide, gives the scope in the definitions' words, "output the query delivers".) Of that item 2, in
     his words (2026-12-08 ~15:34, item 3): "It is the only place where the A3 question was put, with the sentences
     of R2 and A3 that the families answered from." All three checks were put those sentences and that question:
     round 22 and check12 by his item 2 of ~09:00, and the third read by its brief, as the session checked that
     brief; the brief's name is left out here, as its record's is (Recorded).
     Round 22, row B: YES ("the A3 waiver per snapshot too", by the record). check12, row B: YES, with a caveat on A3's wording,
     which in his words (~09:32, item 2) was "that "covers one that throws" could be read of the whole merger". The
     third read: "YES, for a pure merger", by its record, with the caveat that A3's wording as it stood in pin s
     attached to the merger as a whole, where "the reading separates impurity (whole function) from throwing or
     null (per snapshot)". The first caveat gave A3's clarification (~09:32, item 2; ~15:03, item F). The second
     gave the words "For a merger that is pure" (~15:26, item 2). The words the label rests on are those of item 1
     of this Basis; "for a pure merger" is the third read's, and his item 2 of ~15:26 takes it up.
  3. Decides, item 3: no label. By his words it adds no reading.
  4. Decides, items 4 and 5: each a RULING, by his words quoted there. The reason for item 5 is his, and is quoted
     there.
  5. Decides, item 7: no label. By his words, quoted there, none of it adds a reading or changes a label.
- **Ruling** (the owner; nine texts, of 2026-12-07 ~14:15 and ~14:22, and of 2026-12-08 ~08:53, ~09:00, ~09:32,
  ~15:03, ~15:26, ~15:34 and ~17:32). Of ~14:15, item 4: quoted whole at Decides, item 6. Of ~14:22, items 1, 2 and 4:
  quoted whole at Decides, item 5. Of ~08:53, item 2 is quoted whole under Does not decide, and item 5 at Decides, item 1; item 1, whole:
  "R1, R2 and R5 are checked at every snapshot of a key at which every aggregate in the call is defined, even when
  the same key has undefined snapshots elsewhere. R7's start rule stays per key. Grounds, from the definitions: -
  Aggregate.md: `r_i(t)` is "the result of the `i`-th aggregate over `S_k(t)`, as that aggregate's own definition
  gives it"; R2 holds "For every such `t`". - TopK.md R1: "stated for `k >= 1`, for a snapshot that holds at least
  `k` candidates", and "not stated for a snapshot with fewer than `k` candidates". Round 22 goes to [one checker],
  then check12. [The two checkers] each say yes or no to this reading from those sentences."
  Of ~09:00, item 2, whole: "The A3 waiver has the same grain. `exactKey` (lines 321-323, "One exceptional snapshot
  suffices") also waives exactness for a whole key when its merger throws or returns null at one snapshot. So after
  the R10 change, an Accepted output could still carry any value at an ordinary snapshot of such a key. Put this
  question to [one checker] in round 22 and to [the other] in check12, yes or no, from these sentences: R2, "For
  every such `t` the output snapshot has exactly one element, with payload `merger(r_1(t), ..., r_N(t))`"; A3, "No
  source says how often it is evaluated, or covers one that throws, is not pure, or returns null. Its value is
  whatever the user's expression computes from the results". The question: in an Accepted output, at a snapshot
  where every aggregate is defined and the merger returns an ordinary value, is the value fixed, even when the
  merger throws or returns null at another snapshot of the same key? If [the first] says yes, round 22 makes the A3
  waiver per snapshot too. If either says no, it stays per key, goes on record, and comes to me with batch 3's
  close. It opens no round 23." (`exactKey` and its lines are of the checking layer's code, and not of a
  definition.)
  Of ~09:32, item 1: "check12 accepted: plant caught, [the checker's] YES to both readings, no further gap. Both
  families now confirm both readings from the quoted sentences. The close goes ahead as you have staged it." Item
  2: "One addition to the clarifications draft. [The checker's] caveat on A3, that "covers one that throws" could
  be read of the whole merger, is a wording point of the same kind as R10's. Add a fourth clarification for A3 that
  says what both families read: the sentence leaves uncovered the evaluation that throws or returns null, and R2
  still states the value at a snapshot where the merger returns an ordinary value. If you think no clarification is
  needed, say why in the draft instead. It comes to me with the other three."
  Of ~15:03, its items A to H: A is quoted whole under Does not decide, B at Basis, item 1, E at Decides, item 5,
  and H at Decides, item 4. Item C: "1, Aggregate R10. Replace "They still hold, by R12, at every other snapshot
  ..." with: "At every other snapshot, of that key or another, at which every aggregate in the call gives an output
  by its own definition, they are stated as before, under their own conditions (unfiltered positions; A4)." Then
  B's sentence, then A's sentence. The rest as you have it." Item D: "2, the Event form. Keep pin s's parenthesis
  as it is, "(`Count`, `Sum`; `TopK` and the percentiles only under the conditions R10 names)", without the new
  word "always". Drop "only" from "for that key at that snapshot only", and point to R10's sentence on an error.
  Check that the first sentence still reads correctly now that coverage is per snapshot: "they cover every time ...
  holds wherever" mixes the two grains. A form such as "They cover a time `t` at which `S_k(t)` is not empty
  wherever R1, R2 and R5 are stated: ..." avoids it." Item F: "4, Aggregate A3. Keep your first sentence. Replace
  "the output for key `k` at `t` is open. R2 still states the value at every other snapshot ... (R12)" with: "the
  output for key `k` at `t` is open. At every other snapshot at which every aggregate gives an output and the
  merger returns an ordinary value, R2 states the value as before." Then B's sentence, then A's sentence. The words
  on a merger that is not pure stay as you have them." Item G: "Marks. Each changed passage carries "clarified by
  ruling of 2026-12-08", and names the two checks that confirmed the reading (round 22 and check12)."
  Of ~15:26, item 1: quoted whole at Decides, item 3. Item 2: "In the same fold, the purity half of [the third
  read's] caveat. Its YES to the merger reading is "for a pure merger". Clarification 4 fixed the wording about the
  merger as a whole, but A3's new sentence on the other snapshots, as I gave it in F, does not say "pure". Amend it
  to: "For a merger that is pure, at every other snapshot at which every aggregate gives an output and the merger
  returns an ordinary value, R2 states the value as before." A merger that is not pure stays uncovered as a whole,
  as A3's first sentence has it. Both checkers confirm or refuse the wording. If pin t's A3 already limits that
  sentence to a pure merger, quote it to me and leave it." Item 3: "In the same fold, the RULINGS.md entry: yes.
  One entry, next free number, for my rulings of 2026-12-07 and 2026-12-08 on Aggregate R10, the Event form, A3, R7
  and Sum.md line 41. For each, give the label and what it rests on: the two per-snapshot readings were confirmed
  from the quoted sentences by [three model families (the checks of round 22 and check12, and a third family's
  read)]; the R7 sentence is by ruling; line 41 is by ruling, with the reason I gave. The definitions' marks point to the entry."
  Of ~15:34: that ruling is of four changes to the page of his words that was given to the checkers. Two sentences
  of it are rested on here: one of its item 1, quoted at Basis, item 1, and one of its item 3, quoted at Basis,
  item 2.
  Of ~17:32, from its opening: "Pin u is accepted. One more fold, one planted check by both readers, pin v." Item
  1: "Fold points 1, 2, 4, 5 and 6 as you recommend. None adds a reading or changes a label. The author fits the
  words; both readers confirm or refuse. - 1: add A3 to the Event form's list of open questions. Keep A3's own
  distinction. An evaluation of the merger that throws or returns null leaves that key open at that snapshot. A
  merger that is not pure is uncovered as a whole, and the list's lead-in, "for that key at that snapshot", does
  not fit it. Whether the closing "(inferred from ...)" names A3 is the author's to propose. - 2: "Simultaneous
  timestamps" names A3 beside A4 and the aggregate's own ambiguity. - 4: in the Event form and "A single event",
  the merger condition reads "the merger is pure and returns an ordinary value (A3)". - 5: the Sum.md mark drops
  "which names round 22 and check12 ..." and points to RG47 alone. - 6: "A single event", TopK with k > 1 under A5
  readings (a) and (b), takes the same A3 qualifier. [One checker] alone raised it, so [the other] says yes or no
  to it." Item 2: "A ninth point, which your eight leave out. The fold record's fifth sentence: R2 and R5 name no
  exception for R10 or A3. Both readers answered it as a local clarity issue. Fold a pointer in each to where it
  is not stated, in the fewest words." Item 3: "Leave 3, 7 and 8 as they are. On 3: item G does not reach passages
  changed after pin t, and a mark that points to RG47 meets it. Say so in RG47 where it lists this as the fold's
  choice." Item 4: "A sweep, in the same fold. The author lists every sentence in Aggregate.md that says an output
  exists, or what its value is, for a call that can have a merger. Each gets one of: "names A3", "now qualified",
  or "needs no A3, because ...". The list goes in the fold record. Each reader answers: is any such sentence
  missing from the list, YES or NO. If another definition file has such a sentence, name it in the record and do
  not change it in this fold." Item 5: "A stop. After pin v, a further passage of this kind goes into the
  open-points register and is folded with the next pin that is made for another reason. No pin w for it without my
  word." Item 6: "RG47. - DERIVED on the two per-snapshot readings stays, as my label. RG47 already gives its scope
  (Decides 1 and 2; Does not decide). Where it says the label is "his to say", record that I accepted it on
  2026-12-08. - Bring its Status up to date, as earlier entries were: it is in pin u, and both readers read it in
  the pin u check with their plants caught. Say whether those are the two reads the register asks for." Its items
  7 and 8 are of the page of his words and of what is given to him with pin v, and nothing here rests on them.
  (The points that items 1 to 3 number are those of the session's record of the read for pin u. "The fold
  record" is the second fold's in item 2, and the third fold's in item 4: Recorded.)
  (The quotations are reflowed; in item 1 of ~08:53 the two grounds stand on lines of their own in the record, each
  after a dash, and so do the points of items 1 and 6 of ~17:32. Their words are the record's, but for the words in
  square brackets. Each of those stands for a name
  that the record gives, of a checker or of a read, and this register names none.)
- **Recorded:** here. The owner's records are nine files in `[withheld: record]`, each named `RULING-`,
  then its date and time, then a description: `20261207-1415`, `20261207-1422`, `20261208-0853`, `20261208-0900`,
  `20261208-0932`, `20261208-1503`, `20261208-1526`, `20261208-1534` and `20261208-1732`. The descriptions are left
  out here, since
  one of them names a checker. Round
  22 and check12 are recorded in `formal/ROUNDS.md` of this repository, under those names. The record of the third
  read is in `[withheld: record/work/]`, dated 2026-12-08; its name is left out for the same reason.
  The session's record of the read for pin u is `[withheld: record/work/defcheck-pinu-20261208.RESULT.md]`; its
  "Real findings", 1 to 8, are the eight points of the ~17:32 ruling. The record of the second fold is
  `[withheld: record/work/fold-pinu-20261208.FOLD-RECORD.md]`; the ninth point is its sentence on R2 and R5,
  among those it lists as reading against that fold. The record of the third fold, which holds the list of his
  item 4, is kept by the session in the same folder, dated 2026-12-08.
- **Status:** written 2026-12-08, after pin t (commit `bf8ccd5a3`), and not part of a pin. The readings of Decides,
  items 1 and 2, were read by the three checks (Basis). The text of the first fold is in pin t, which the owner
  accepted as reported (~15:26, item 4). Not read by a checker: this entry; and the text of the second fold, which
  is R10's sentence "In a call with a merger, A3 also applies at each snapshot.", the Event form's words on the
  merger, the words that name A3 in the three Edge cases and the marks on them, the words "For a merger that is
  pure" in A3, and the pointer to this entry in every mark. Of the amended sentence of A3, in his words: "Both
  checkers confirm or refuse the wording." Of the whole, in the opening of his ruling of ~15:26: "One fold,
  one check with plants, one new pin." The two reads that this register asks for, before anything rests on an
  entry, have not been made.
  Added 2026-12-08, after pin u (`AGREED-ingress-20261208u-2fam`, recorded at commit `7b16a71d7`; definitions as of
  commit `ad529b384`), with the fold of the owner's ruling of ~17:32: the statements above that this entry is not
  part of a pin, that it and the text of the second fold are not read by a checker, and that the two reads have not
  been made, are superseded; each was true when it was written. The entry and the text of both folds are in pin u.
  Both checkers read them in the planted read for pin u (2026-12-08; record
  `[withheld: record/work/defcheck-pinu-20261208.RESULT.md]`), each with one planted error, and each caught its
  plant. By that record, the plants set aside: both marked Decides, items 1 to 6, and Does not decide as supported;
  both accepted DERIVED as the label that the entry disclosed as the fold's; and of the amended sentence of A3, one
  confirmed the wording, and the other refused it as planted and said that without the planted words it is the
  owner's sentence exactly. Their findings on text that carried no plant are that record's eight points; with a
  ninth, the owner ruled on them at ~17:32 (Decides, item 7; Does not decide; Basis, item 1; Ruling). In the
  opening of that ruling: "Pin u is accepted."
  Whether those are the two reads that this register asks for: they are, with one limit. The register's words, in
  its opening: "Each new entry is confirmed by two reviewing models, each reading it independently, before anything
  rests on it; the two are of one family, which is not the author's." The two checkers of the read for pin u are
  two reviewing models of one family, which is not the author's, and each read this entry independently, as it
  stood at commit `ad529b384`. The limit: each reported that it could not check the entry's two quotations of the
  ~15:34 ruling, since the text of that ruling was not in what it was given. The session checked both against the
  owner's record and found them verbatim, reflowed; no checker has.
  Not read by a checker: what the third fold changes. In this entry: in Definitions, the list of passages and the
  sentences on the folds; Decides, item 7; under Does not decide, the sentences added to the second, fourth and
  fifth of the fold's seven things, and the paragraph on the third fold's four; in Basis, the sentences added to
  item 1 on the label, and item 5; in Ruling, the count of texts, the paragraph on ~17:32 and one clause of the
  closing note; in Recorded, the ninth file and the three records; and this addition. In `Aggregate.md`: the last
  sentence of R2 and of R5, each with its mark; in the Event form's first bullet, the words "is pure and", the
  list's question on the merger, the sentence on a merger that is not pure, and "and A3" in the closing parenthesis
  with its mark; in "Simultaneous timestamps", "with A3" and the mark's wording; in "A single event", "is pure
  and", the condition on the merger in the sentence on `TopK` with `k > 1`, that sentence's two semicolons, and the
  mark's wording. In `Sum.md`: the mark of point 5. By the opening of the ~17:32 ruling these go to "one planted
  check by both readers", and then into pin v. By its item 5, a passage of this kind that is found after pin v
  "goes into the open-points register and is folded with the next pin that is made for another reason."
  Added 2026-12-09, after pin v (`AGREED-ingress-20261208v-2fam`, recorded at commit `6ac1cdcd8`; definitions as of
  commit `29cccd8c9`), with the fold of the owner's ruling of 2026-12-09 ~10:05: the statements above that what the
  third fold changes is not read by a checker, and that no checker has checked the entry's two quotations of the
  ~15:34 ruling, are superseded; each was true when it was written. What the third fold changed is in pin v. Both
  checkers read it in the planted read for pin v (2026-12-08; record
  `[withheld: record/work/defcheck-pinv-20261208.RESULT.md]`), each with one planted error, and each caught its
  plant. By that record, the plants set aside: both found the points of Decides, item 7, folded faithfully, and the
  condition on the merger word for word; both confirmed that the parenthesis which closes the Event form's first
  bullet names A3; both answered that no sentence is missing from the list of his item 4; both found the labels right,
  and this entry's account of DERIVED, of item G's reach and of its Status; neither found a rule changed beyond the
  ruling; and both found the two quotations of the ~15:34 ruling accurate against the owner's words, which they were
  now given.
  Their points on text that carried no plant were three, and neither counted any as a defect. The first is of A4's
  readings, which give one output without naming A3: by item 5 of the ~17:32 ruling it went to the open-points
  register, and the fourth fold takes it up (Decides, item 8). The second is that this Status speaks of readers and
  plants. The third is that, of the sentences of other definition files that the third fold's record names, each could
  check only those of the files it was given.
  Not read by a checker: what the fourth fold adds. In this entry: the sentence added to Definitions; Decides, item 8;
  and this addition. In `Aggregate.md`: the passage added to A3 after its first sentence, the last sentence of A4 and
  the last sentence of R1, each with its mark. Of the passage added to A3, in his words (~10:05, item 1c): "both
  readers answer YES or NO: does it say what the result table says, and no more?"

## RG48. In `Join` and `GroupApply`, where a user function is left open (a selector, the sub-query, an aggregate, `GroupAggregate`'s merger, or a null payload or key reaching one), that place is waived at its own grain, the whole call, a key, an event or a pair, within its own bound, and the rest is stated as before: each grain DERIVED by both families from the quoted sentences, but `GroupAggregate`'s several-aggregate overloads, the whole call by term C's fallback, and the reach of G1 (item 17), put to both readers; what a waiver is: a RULING; what the query delivers before or after an error is not decided: by the owner's rulings of 2026-12-08 and 2026-12-09

- **Definitions:** `Join.md` and `GroupApply.md`, one pointer each, in the Parameters paragraph that points to RG39
  and RG40; no mark in any passage. Both files, 29cccd8c9, lines 51-52 (reflowed): "Preconditions on the lambdas a
  query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner, 2026-12-04). A pointer, not a restatement: the
  wording is there." Proposed, after it, in both files: "The grain at which each open user function is waived:
  `RULINGS.md` RG48 (ruled by the owner, 2026-12-08 and 2026-12-09)."
- **Decides:**

  *Common to both operators.*
  1. Order and scope. In his words (2026-12-08 ~18:24, term A): "RG39 and RG40 come first; the five rulings cover only
     what they leave undecided." Key equality (term D): RG46 settles `int` with no comparer supplied by the caller;
     elsewhere "the three rows are then stated for a given equality" (G5, G5b, J6). No label of its own.
  2. What a waiver is. In his words (~18:24, term B): "A waiver checks nothing at its place: the output there may be
     absent or have any value. Everything else is checked as before." And: "A Failed outcome is admitted with no
     snapshot checked, as for Aggregate, and what is delivered before or after an error stays on the open-points
     register. Because how often a selector runs is open (Join A7, first question; GroupApply A4), a Failed outcome is
     admitted wherever a selector throws on a payload it could be given." Each place keeps its bound (2026-12-09
     ~09:47, item 1a): "Each item keeps its own bound: G5b values only, row B "present once", the null group key the
     whole group." A RULING.
  3. Labels. In his words (~18:24, term C): "Each grain below is DERIVED if both checkers confirm it from the quoted
     sentences. Where either refuses, that waiver becomes the whole call". Of the grain list's settled rows and
     covered places (items 5, 6, 9, 10, 12, 13, 15): "The seven settled rows and the three covered places go to round
     1 as written."
  4. Which pairs a `resultSelector` can be handed, both operators (row E). In his words (2026-12-08 ~19:37, item 4):
     "In a group of item 1, a key's own group means every key the comparer equates with it." The author's answer by
     check2's record (the other family: "the same pairs in both modules"): "GroupApply, each sub-query output with its
     own group's keys (every equated key); Join, pairs with equal grouping keys, overlapping lifetimes and a holding
     join condition". These are the pairs of item 2's "a payload it could be given". DERIVED (~20:20: "rows B to E
     stand as DERIVED, row D for G1.").
  5. The covered places (how often a selector runs; the end edge; an impure `keySelector` and end edges) have no
     waiver of their own: "For a pure selector nothing changes. For one that is not pure, J3's whole-call waiver
     applies." (grain list.)

  *Join.*
  6. A selector that is not pure (J3): "**Whole call** for a selector that is not pure." (grain list, row J3).
     DERIVED.
  7. A selector that throws (J4). In his words (~18:24, J4): "A key selector that throws waives that event, which is
     all its pairs. A `resultSelector` that throws waives that pair. Grounds: R1, R3, R4 and R8 are stated for each
     pair, and A7's reading (d) is "The event or the pair is skipped."" A Failed outcome is admitted (item 2).
     DERIVED.
  8. A null payload reaching a selector (J5). In his words (~18:24, J5): "the event that carries the null payload is
     waived, a Failed outcome is admitted, and a selector that reads through the null is RG40." DERIVED.
  9. Two null join keys (J6): "So the waiver covers only the pairs whose two join keys are null. Every other pair is
     checked." (grain list, row J6). The grain is a key. DERIVED.
  10. A `resultSelector` that returns null (J7): "A `resultSelector` that returns null gives that value as the
      payload." (grain list, row J7). No waiver. DERIVED.
  11. The stored event of a pair, and the release of a start edge (rows F and J). In his words (2026-12-08 ~20:20,
      item 3): "Which event of a pair is the stored one follows from R14, "in sync-time order across its two inputs":
      the one with the earlier sync time. Its form is in the input. Then M32 decides: an event that joins a start edge
      cannot be output "until time progresses beyond the current timestamp", and there is "no such delay for an event
      joining an interval". Where the two events have the same sync time and differ in form, the inputs do not settle
      which is stored (Join A6: INT p.14 gives no order "between the two inputs at one sync time"), so both releases
      are admitted there." Where several pairs give equal items: "where that is not settled, the release is admitted."
      DERIVED (check3's result, row J: both families YES). Of row F (~19:37, item 5), in his words (~09:47, item 1e):
      "row F is M32's own sentence, not a RULING." R8's count by pair ("Outputs are counted by pair", `Join.md` R8) is
      not waived (~09:47, item 1e).

  *GroupApply.*
  12. A sub-query whose result is not computed from its parameter (G6): "**Whole call**, by its own words: the rules
      are stated only for such a sub-query." (grain list, row G6). DERIVED.
  13. An aggregate that breaks R16 (G7): "**Whole call**." (grain list, row G7). DERIVED.
  14. A selector that throws (G2b). In his words (~18:24, G2b): "Not as proposed. No readings are added to GroupApply.
      A `resultSelector` that throws waives that one output event: R6 is stated for "Each event that the sub-query
      outputs". A `keySelector` that throws waives the whole call: R1 says each event "belongs to exactly one group,
      that of `g(e)`", no group can be named for that event, and A4 lists no reading that bounds where it goes. A
      Failed outcome is admitted in both." DERIVED.
  15. A `resultSelector` that returns null (G10): "**No waiver**, as J7: a `resultSelector` that returns null gives
      that value as the payload." (grain list, row G10). DERIVED.
  16. A null payload, with no null read (rows D and H). In his words (~19:37, item 3): "With no null read established:
      a null payload on an input event waives the whole call (R1 names the group as "that of `g(e)`", and RG40 leaves
      undecided "Whether a null payload that reaches an operator is given to its lambda at all"); a null payload on an
      event the sub-query outputs waives that one output event (R6); a Failed outcome is admitted in both. A null read
      stays RG40." That sub-query grain is G1's; under G2 (~20:20, item 1): "Under G2 a null payload on an event the
      sub-query outputs is the output payload, required with its lifetime as R7 gives". And: "It admits no Failed
      outcome of its own. The input grain is unchanged under both forms." DERIVED, row D for G1 and row H.
  17. What reaches G2 (row I). Every grain of items 14 to 16 and 19 to 22 that reads a fact about `resultSelector`
      holds for G1 only. (`GroupApply.md`: "R6 applies to G1, R7 to G2.") No label yet: in his words (~09:47, item
      1c), "Item 17 carries no DERIVED on my word. Both readers answer its first sentence YES or NO from R7 and R6 in
      the pin's round."
  18. A null group key (G5, row C). In his words (~18:24, G5): "the null key is waived, at the grain of a key. A1's
      own alternatives bound it: "whether null is a key value, an error, or dropped; if it is a key value, whether all
      events with a null key form one group"." And (~19:37, item 2): "A Failed outcome where a group key is null is
      A1's "an error"." Its bound is "the null group key the whole group" (item 2); every other group is stated as
      before. DERIVED.
  19. Which key `x.Key` holds when a comparer equates keys that differ (G5b). In his words (~18:24, G5b): "As you
      propose, for payload values only: the lifetimes and the number of that group's output events are still checked.
      One correction: it can arise for `int` too, when the caller supplies a comparer, and whether GroupApply consults
      such a comparer is itself A1 (a) to (c)." DERIVED.
  20. A throw in such a group: the event waiver over G5b (row B). In his words (~19:37, item 1): "In a group whose
      keys a comparer equates, where `resultSelector` throws for any key of that group taken with that output event's
      payload, that output event is optional: absent, or present once with any value, at the times of its lifetime.
      Where it throws for none, G5b holds as now." DERIVED.
  21. `GroupAggregate`'s merger, one aggregate (G9, row A). In his words (2026-12-08 ~18:45, item 3): "the merger of
      `GroupAggregate` follows G2b and G10. A throw waives that one output event. A null result is the payload. A
      merger that is not pure waives the whole call. A Failed outcome is admitted as in B." DERIVED (~19:37: "the
      eleven rows and G9 as re-ruled stand as DERIVED."). One output event is, by the record (check1), "the times of
      that sub-query output's lifetime".
  22. `GroupAggregate`'s overloads with several aggregates: the whole call, scoped. In his words (~19:37, item 6):
      "the whole call stands, by rule C, with no further round." Scope: "a call of those overloads whose merger
      throws, returns null or is not pure, on a pair it can be handed under item 4. Every other call of them is
      checked as R17 gives." (His item 4 is item 4 here.) The whole-call fallback of term C: one family YES, the other
      NO.

- **Does not decide:** what the query delivers before or after an error (item 2); how often a selector runs; which
  reading of Join A7 or of GroupApply A1 holds; key equality outside RG46; a comparer that is not an equivalence
  (register, ~09:27 item 2); which merger the several-aggregate merger stands in for, and R17's unnamed exception,
  "GroupApply A4's, not Aggregate A3's" (~18:45, item 3; register); what either engine does.
  Left out as the formal layer's rules: the key-equality precondition (~09:27, item 2: "a precondition, by my ruling,
  for the formal layer only"); mutants judged "for each exported function" (~08:35, item 2); "the layer's limit 14 is
  the layer's" (~09:47, item 1e), and limit 17; and the sentence about `groupResultPure` (~20:20, item 2), moved from
  item 17 (~09:47, item 1c).
  The draft's, not his words: the number, title, grouping and order; the wording of the two pointers; item 4's link to
  item 2; item 17's first sentence.
- **Recorded:** here. The owner's records are nine files in `[withheld: record]`, each named `RULING-`,
  then its date and time, then a description: `20261208-1824`, `20261208-1845`, `20261208-1937`, `20261208-2020`,
  `20261209-0835`, `20261209-0927`, `20261209-0947`, `20261209-1005` and `20261209-1038`; `formal/ROUNDS.md`, batch 4.
- **Status:** written 2026-12-09, after pin v (`AGREED-ingress-20261208v-2fam`, recorded at commit `6ac1cdcd8`;
  definitions as of commit `29cccd8c9`), and not part of a pin. The labels of Decides rest on reads made before the
  fold, of the grains and not of this entry (Decides, item 3). Folded on 2026-12-09, on the owner's ruling
  of that day, ~10:05 (item 1a): the pointer of Definitions, in the Parameters section of `Join.md` and of
  `GroupApply.md`. Folded with it, each as a statement of an open point that this entry does not decide, with no
  answer: in `GroupApply.md` R17, which merger the merger of the overloads with several aggregates stands in for (his
  ~09:47, item 1d: "folded as a statement of the open point, with no answer"); and in `GroupApply.md` A1 and `Join.md`
  R15, a comparer that is not an equivalence (his ~10:05, item 1d, by which it is folded "only if both families say no
  source settles it"; that question is put in the read for the next pin). Each of those three statements carries a
  mark that points to this entry. The marks are of the statements: for the grains no passage carries a mark, as
  Definitions says. Not read by a checker: this entry, the two pointers and the three statements. The two reads that
  this register asks for, before anything rests on an entry, have not been made. The entry and that text land in the
  next pin once they are read.

## RG49. For a key of type `string` that is not null, with no comparer supplied by the caller, two keys are equal exactly when they are the same sequence of UTF-16 code units (Join A8; GroupApply A1; for a non-null `string` only): a CONVENTION by ruling of 2026-12-11; A8 and A1 stay open for a null `string` key and for every other key type

- **Definitions:** `Join.md` and `GroupApply.md`, as RG46 did. In `Join.md`, A8 gains a note at its head that this
  entry answers the point for a non-null `string` key with no comparer supplied by the caller, and R15's pointer to A8
  names it. In `GroupApply.md`, A1 gains a note of the same kind, and the sentence opening the Rules ("When two key
  values are equal is A1.") gains a pointer. Each file's section "Conventions (decided by the owner)" gains the entry
  "Convention RG49", a pointer. No rule's wording is otherwise changed, and no reading of A8 or of A1 is rewritten.
- **Decides:**
  1. The equality of non-null `string` keys. In the owner's words (option a): "a non-null string key: equal exactly
     when the two strings are the same sequence of UTF-16 code units".
  2. Its reach: Join A8 and GroupApply A1, for a non-null `string` key with no comparer supplied by the caller.
  3. The label: a CONVENTION, by the ruling of 2026-12-11.
- **Does not decide:** a null `string` key (`Join.md` R15's statement on two null keys stands as written, and
  GroupApply A1's null alternatives stay open); a key for which the caller has supplied a comparer, a culture or
  ignore-case comparer among them; a `string` inside a composite key (RG50); any other key type; the ordering of
  strings, which is RG36; hash values, which no rule of the definitions observes; which of several equal keys
  GroupApply passes to the result selector as the group's key; which reading of A8 or of A1 holds; what either engine
  does.
  The fold's, not the owner's words: "with no comparer supplied by the caller" in the heading and in Decides, item 2,
  taken from RG46's form. The owner accepted it (ruling of 2026-12-11 11:48, item 2, for the three additions).
- **Basis:** a CONVENTION by the owner's ruling of 2026-12-11, which is its ground. The strings ruling's O1 and the
  hashing ruling's K4 are where its wording came from, not a derivation.
- **Ruling** (the owner, 2026-12-11 11:48, item 1): "Option a: ruled, a CONVENTION, as your provisional RG49 words it.
  The ground is this ruling. O1 and K4 are where the wording came from, not a derivation." His options of 11:35, where
  option a is first worded, are in `[withheld: record/RULING-20261211-1136-key-equality-options-two-sizings.md]`.
- **Recorded:** here, and in the session's register of open points (row of 2026-12-11).
- **Status:** written 2026-12-11; not folded; not part of a pin. The fold and its read come with the pin of the first
  addition the owner starts.
  Folded 2026-12-11, on the owner's word of 17:43 that started the string pair move (his item 2: "Fold RG49
  and RG50 as ruled at 11:48, in the words of [withheld: record/work/key-equality-entries-ruled-20261211.md]. The numbers become
  final at this pin."). The number is final. Folded with it: in `Join.md`, the note at the head of A8, the
  pointer in R15, and the entry "Convention RG49" in the section "Conventions (decided by the owner)"; in
  `GroupApply.md`, the note at the head of A1, the pointer at the opening of the Rules, and the same entry. So the
  statement above that the entry is not folded and not part of a pin is superseded; it was true when it was
  written. Not read by a checker: this entry and that text. They land in the pin once its planted round has read
  them.
  Changed 2026-12-11, after pin x's planted round 1, which read this entry and the text folded for it at commit
  `e3cdc31dd`, each checker with a planted error; each caught its plant. One checker found against the last
  sentence of Basis. By the owner's ruling of 2026-12-11 17:57, item 1, that sentence is deleted, so Basis ends at
  "not a derivation"; his ruling of 11:48, item 1, governs. Nothing else in this entry is changed. The statement
  above that the entry is not read by a checker is superseded; it was true when it was written. This paragraph
  and the change: to be read in round 2.

## RG50. For a key whose type is a tuple, or a struct whose only state is public fields, each member (an item of the tuple, a public field of the struct) being of type `int` or `string`, with no comparer supplied by the caller and, for a struct, no equality defined by the struct itself, two keys are equal exactly when every member is equal, member by member: an `int` member as RG46 says, a `string` member as RG49 says (Join A8; GroupApply A1; for such keys only): a CONVENTION by ruling of 2026-12-11; A8 and A1 stay open for a struct with any other state, a property among them, and for every other key type

- **Definitions:** as RG49, with the pointer and the "Conventions (decided by the owner)" entry "Convention RG50".
- **Decides:**
  1. In the owner's words (option b): "a key that is a struct or tuple of int and string members: equal exactly when
     every member is equal, member by member".
  2. What a member is. In the owner's words: "'Member' means a public field of a struct, and an item of a tuple."
  3. Its reach: Join A8 and GroupApply A1, for such keys, with no comparer supplied by the caller and, for a struct,
     no equality defined by the struct itself.
  4. The label: a CONVENTION, by the ruling of 2026-12-11.
  5. (The owner, 2026-12-11 17:57, item 2a.) The clause on a type's own equality is about a struct. In his words:
     "That clause is about a struct. A tuple with int or string items is inside RG50, although .NET gives the tuple
     type its own Equals." The reason for the wording, not a derivation: Microsoft Learn gives
     `ValueTuple<T1,T2>.Equals(Object)` as "public override bool Equals(object? obj);" (page "ValueTuple<T1,T2>.Equals
     Method"), and, for `System.Tuple`, `Tuple<T1,T2>.Equals(Object)` as "public override bool Equals(object? obj);"
     (page "Tuple<T1,T2>.Equals(Object) Method").
- **Does not decide:** a struct with any other state, a property among them, which "is outside it and stays open"
  (the owner's words); a null `string` member; a null tuple (a `System.Tuple` is a reference); a key for which the
  caller has supplied a comparer; a struct that defines its own equality (its own `Equals`, its own comparer, or
  `IEqualityComparerExpression`); member types other than `int` and `string`; nesting, `Nullable<…>` wrappers, and
  the eighth item of a long tuple, which holds the rest; an anonymous type, which is a class; which of several equal
  keys GroupApply passes to the result selector; hash values; ordering; what either engine does.
  The fold's, not the owner's words, which he accepted (ruling of 2026-12-11 11:48, item 2): "with no comparer
  supplied by the caller"; that an `int` member is equal as RG46 says and a `string` member as RG49 says; and that a
  type that defines its own equality is outside the entry (narrowed to a struct by the owner's ruling of 2026-12-11
  17:57, item 2; Decides, item 5).
- **Basis:** as RG49. A CONVENTION by the owner's ruling of 2026-12-11, which is its ground; O1 and K4 are where its
  wording came from, not a derivation.
- **Ruling** (the owner, 2026-12-11 11:48, item 2): "Option b: ruled, a CONVENTION, as your provisional RG50 words it,
  with your three additions accepted and one narrowing. "Member" means a public field of a struct, and an item of a
  tuple. A struct with any other state, a property among them, is outside it and stays open. Say so in the heading and
  in "Does not decide"."
  Changed by the owner's ruling of 2026-12-11 17:57, item 2, "as part of the same CONVENTION" (2a and 2b, whole):
  "a. That clause is about a struct. A tuple with int or string items is inside RG50, although .NET gives the tuple
  type its own Equals. b. Heading: "with no comparer supplied by the caller and, for a struct, no equality defined by
  the struct itself". Decides item 3 likewise. "Does not decide": "a struct that defines its own equality (...)".
  Carry the same change into the RG50 passages of Join.md and GroupApply.md."
- **Recorded:** as RG49.
- **Status:** as RG49.
  Folded 2026-12-11, with RG49 and on the same word; the number is final. Folded with it: the notes and pointers
  named in RG49's Status, which name this entry too, and the entry "Convention RG50" in the section "Conventions
  (decided by the owner)" of `Join.md` and of `GroupApply.md`. The statement above is superseded as RG49's is.
  Not read by a checker: this entry and that text, as RG49.
  Changed 2026-12-11, after pin x's planted round 1, as RG49: the last sentence of Basis deleted on the same ruling.
  And, by the owner's ruling of 2026-12-11 17:57, item 2: in the heading and in Decides, item 3, "no equality
  defined by the type itself" became "for a struct, no equality defined by the struct itself"; in Does not decide,
  "a type that defines its own equality" became "a struct that defines its own equality"; Decides gains item 5;
  the Ruling gains his words; the fold's list of its own words gains a note. The same change is carried into the
  RG50 passages of `Join.md` and `GroupApply.md`. This paragraph and the change: to be read in round 2.
