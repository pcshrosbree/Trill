# The temporal model shared by every operator definition

This file states the model that `Where.md`, `TumblingWindowLifetime.md`, `Count.md` and `Join.md`
build on. Every statement is numbered `M1`, `M2`, ... and ends with its sources. `(inferred from
...)` marks a statement that the cited text implies but does not state. Questions the sources leave
open are listed under **Ambiguities** as `MA1`, `MA2`, ...; no source resolves them, and those the owner has since
decided name the convention that decides them (**Conventions**: MA1 by C2, MA2 by C3). Places where
two sources differ are listed under **Source differences** as `MC1`, `MC2`, ...

Partitioned streams, low watermarks and disorder handling at ingress are outside this file. A
stream here is one that is already well formed.

`M28` to `M32` were added when the two independent checks were folded; each stands in the section
it belongs to, so the numbers are not in order there.

## 1. Time

- **M1.** Time is application time, an integer (`long`). One unit is called a chronon.
  `InfinitySyncTime` (written ∞ below) is "a value beyond all other possible concrete time values";
  `MinSyncTime` is the smallest time value. [INT p.1; QWG p.14, p.23; XML:InfinitySyncTime;
  XML:MinSyncTime]
- **M29.** `MaxSyncTime` is `InfinitySyncTime - 1`, "The maximum possible time value processed by
  the system". [XML:MaxSyncTime; XML:InfinitySyncTime] ("The" in place of "the", the quotation's
  first word as in its source and in `Chop.md`, `PointAtEnd.md` and `AlterEventDuration.md` A2, by
  the advisor's adjudication of 2026-12-20 02:20 under the owner's word of 2026-12-18 18:38.)
  (`InfinitySyncTime - 1` is the expression of a declaration of `MaxSyncTime` in the admitted XML
  extract, quoted as it is; it gives no figure. The owner's sentence of 2026-12-16 09:35 (point 2
  of `[withheld: record/RULING-20261216-0935-round5-fix-and-point6.md]`), "The XML-doc extract's expression and
  summary may be quoted as they are.", covers that declaration by his word of 2026-12-20 13:16,
  item 2: "An expression in the admitted XML extract may be quoted as it is where it gives no
  figure." This note added at the pin after pin as by that word
  (`[withheld: record/OWNER-WORDS-20261220-1316-six-items-seat-m29-rg59-empty-lifetime-k3-keys-c4.md]`).)

## 2. Events and their physical forms

- **M2.** A logical event has a grouping key, a payload and a lifetime `[Vs, Ve)`: the start time
  `Vs` is included and the end time `Ve` is not. The lifetime is "the period of time during which
  the associated data is used in calculations". [INT p.1-2; TRILL14 p.6; QWG p.10, p.14-15]
- **M3.** `Vs < Ve`, and `Ve` may be ∞. (inferred from QWG p.24, which calls a lifetime whose start
  has reached its end "invalid", and from TRILL14 p.6, which defines an interval by an other-time
  greater than its sync-time.) [QWG p.24; TRILL14 p.6]
- **M4.** A logical event appears in a stream in one of two physical forms. An *interval event*
  carries `Vs`, `Ve` and the payload. A *start edge* carries `Vs` and the payload with a
  provisional end of ∞; it may be followed by an *end edge* that carries the finite `Ve`, together
  with `Vs` and the payload, which identify the start edge it ends. How the two payloads are
  compared is convention C1 (decided by the owner), and with a user-supplied comparer it is MA8.
  [QWG p.25; INT p.1; TRILL14 p.6; XML:StreamEvent]
- **M5.** A start edge and its end edge denote the one event `[Vs, Ve)`. A start edge with no end
  edge denotes `[Vs, ∞)`. A stream may mix interval and edge events, and giving the input as edges
  rather than intervals "has no real impact on the query result". [QWG p.25-26]
- **M6.** The sync time of an interval event or a start edge is `Vs`; the sync time of an end edge
  is `Ve`. Every stream presents its events in non-decreasing sync time order, and every operator
  consumes and produces that order. [QWG p.23, p.27; INT p.1-2, p.10] (Two sources word the order
  differently: MC2.) (That this order holds for a stream's punctuations too, each at its timestamp:
  `RULINGS.md` RG23, DERIVED; ruling of 2026-12-02.)
- **M28.** A *point event* is an interval event of length one: its lifetime is `[t, t + 1)`.
  [XML:CreatePoint]

## 3. Snapshots and snapshot semantics

- **M7.** The snapshot of a stream at time `t` is the collection of (key, payload) pairs of the
  logical events alive at `t`, that is, with `Vs <= t < Ve`. The sources call it "the set of events
  active at an instance in time". That it is a multiset, in which equal pairs are separate
  elements, is not stated by them: it is inferred in M11, and MA1 is decided by convention C2. [INT p.1-2; CEDR07 p.2;
  UDA p.1; TRILL14 p.6]
- **M8.** A snapshot can change only at a time that is the start or the end of some event.
  [INT p.1]
- **M9.** Snapshot semantics: a query is "logically executed over every snapshot", and a result is
  in the output at `T` if it is the result of the query applied to the data alive at `T`. For a
  relational operator `O`, the output snapshot at `t` equals `O` applied to the input snapshots at
  `t`, for every `t`. [INT p.1; TRILL14 p.6]
- **M10.** The operators that follow M9 are selection, projection, join, union, difference,
  grouping and aggregates. Of the four pilot operators, `Where`, `Join` and `Count` follow M9.
  `TumblingWindowLifetime` does not: it rewrites lifetimes and is defined on events (M26; that it
  does is inferred from its summary, "Adjusts the lifetime of incoming events").
  [CEDR07 p.10-11; XML:Count; XML:TumblingWindowLifetime]

## 4. Multiset semantics

- **M11.** A snapshot is a multiset: two events with the same key and payload that are alive at
  the same time are two elements. (inferred from the per-event wording of every Trill rule: Where
  passes or drops each event, Join considers "each possible pair", and an aggregate accumulates
  once for each event entering its synopsis.) See MA1, decided by convention C2 (the owner,
  2026-11-23 12:31). [QWG p.8, p.10; UDA p.2]

## 5. Grouping keys and payloads

- **M12.** Every stream is grouped: every event has a key, and a stream grouped by key `K`
  "logically represents n distinct sub-streams, one for every distinct value" of `K`. An ungrouped
  stream is a stream grouped by the empty struct (`Empty`, also called Unit). There is one time
  domain across all groups: time passes for all keys together. [INT p.2; XML:Empty]
- **M13.** The key is carried beside the payload, not inside it. A user expression over the
  payload does not receive the key. [INT p.6; QWG p.8]
- **M14.** Operators act per key: an aggregate keeps state per group and outputs (group key,
  aggregate) pairs, and a join pairs events that have the same key. A snapshot operator is
  therefore applied to each key's part of the snapshot separately, and its output carries that
  key. (inferred from "n distinct sub-streams" and from the grouped operators described in the
  cited pages.) [INT p.2, p.14; TRILL14 p.6-7]
- **M15.** The key's hash value is stored with each event so that operators need not recompute
  it. The sources give it no role in any result. [INT p.2, p.6]

## 6. Punctuations and completion

- **M16.** A punctuation is a non-data event with a timestamp `T` and no payload. It is in no
  snapshot. (the last sentence is inferred from "non-data".) [QWG p.27; XML:IsData;
  XML:CreatePunctuation]
- **M17.** A punctuation at `T` promises that the time of the stream has advanced to `T`: any
  later data event with a sync time earlier than `T` is out of order. A data event with sync time
  equal to `T` may still follow it. Every data event makes the same promise for its own sync time.
  [QWG p.27-28; INT p.2, p.15] (M17 speaks of later data events. For a later punctuation, after a
  punctuation or after a data event: `RULINGS.md` RG23, by which a stream's punctuations stand in the
  same non-decreasing order as its data events.)
- **M18.** A punctuation unblocks operators that are waiting for time to advance. An operator
  treats a punctuation that moves the current sync time forward as it treats time moving forward
  for any other reason. Whether the output this makes available leaves the system at once depends
  on the flush policy (M30). With `FlushPolicy.FlushOnPunctuation` the two effects together
  "guarantee that the system will immediately produce all output associated with input whose sync
  time precedes the punctuation's timestamp". With `FlushPolicy.None` there is no such guarantee,
  and that output may stay batched. [QWG p.27; ING p.3; TRILL14 p.7] (TRILL14 p.4 states the
  forcing of output without this condition: MC1.)
- **M19.** A punctuation changes no snapshot. It changes only how much of the logical output has
  been produced so far. (inferred from M16 and M18.) Batching and flushing are likewise "purely
  physical" and do not affect logical results. [TRILL14 p.4; BP p.2; INT p.16]
- **M20.** An operator with two inputs takes its input events in sync time order across both
  inputs, so it does not produce an output event with sync time `t` before time has reached `t`
  on both. This limits when an output event is produced, not its lifetime: an output interval may
  end later than the time either input has reached. (inferred from QWG p.27, "Output will not be
  produced unless data is received on both inputs", given as a reason for punctuations, and from
  INT p.14, where Join works "in sync-time order across its two inputs" and outputs an interval
  when "the exact duration of the join is known beforehand".) [QWG p.27; INT p.14]
- **M21.** When the input observable completes, the `OnCompletedPolicy` chosen at ingress decides
  what happens. `EndOfStream`, the default on every ingress form but F4, whose methods declare
  `None` (`OnCompletedPolicy.md` R2 and D1), moves the current time to ∞ (a punctuation at
  `InfinitySyncTime`), so that all output across the entire time domain is produced. `Flush` pushes
  through "Any partial output that is being held within the system"; QWG p.29 describes it as
  injecting a punctuation at the latest sync time in the input, which flushes "all complete answers"
  (MC3). `None` stops at once and produces no more output. (The words "on every ingress form but F4,
  whose methods declare `None` (`OnCompletedPolicy.md` R2 and D1)", and "Any" in place of "any", the
  quotation's first word as in its source and in MC3, at pin ar by the advisor's adjudication of
  2026-12-20 07:01 under the owner's word of 2026-12-18 18:38, with "`OnCompletedPolicy.md` R2"
  added to the citation after it; the addition named here by the advisor's adjudication of
  2026-12-20 07:50 under the owner's word of 2026-12-18 18:38.) [ING p.5; QWG p.28-30;
  XML:ToStreamable; `OnCompletedPolicy.md` R2]
- **M22.** An operator definition states the complete logical output: the output produced once
  input time has reached ∞ on every input. When input time has reached only `T`, three things are
  kept apart. (a) Completeness: what is promised is the output "associated with input whose sync
  time precedes" `T`. For an operator that leaves lifetimes as they are, that is the output for
  times before `T` (for `T` itself see M32). For an operator that rewrites lifetimes the sources
  do not say how far the output is then complete. (b) Delivery: whether that output has left the
  system depends on the flush policy (M30). (c) Lifetimes: an event already produced may have a
  lifetime that reaches beyond `T` (M20). (inferred from M18, M20 and M21.)
  [QWG p.27-30; ING p.3; INT p.14]
- **M30.** The `FlushPolicy` chosen at ingress decides when batched output is pushed through the
  query. `None`: "Does not automatically flush. Output events will be batched and egressed
  normally." `FlushOnPunctuation`, the default for a stream that is not partitioned: when a
  punctuation is ingressed or generated, a flush is propagated through the query.
  `FlushOnBatchBoundary`: a flush is propagated when a batch fills at ingress. A flush changes
  when output is delivered, not the logical output (M19). [ING p.3; INT p.2, p.16; BP p.2;
  XML:ToStreamable]
- **M31.** The `ToStreamable` overloads that take a sequence of stream events throw an exception
  "if any payload is null". The same sentence stands on `ToTemporalStreamable`,
  `ToTemporalArrayStreamable`, `ToPartitionedStreamable`, `ToPartitionedArrayStreamable`, and on
  `RegisterInput`, `RegisterTemporalInput`, `RegisterTemporalArrayInput`,
  `RegisterPartitionedInput` and `RegisterPartitionedArrayInput`. It does not stand on the two
  `ToStreamable` overloads that read a binary stream. For a null value that reaches an aggregate
  from inside a query the sources do speak: "the semantics provided by the helper functions and
  used by Trill's built-in aggregates is to ignore null values", except that "the built-in Count
  aggregate ... does count null values"; `SkipNulls` and `MakeOutputNullableAndOutputNullWhenEmpty`
  are the helpers that give this (UDA p.6-7). For a null payload that reaches `Where` or `Join`
  from inside a query, see `Where.md` A3 and `Join.md` A7. [XML:ToStreamable;
  XML:ToTemporalStreamable; XML:ToTemporalArrayStreamable; XML:ToPartitionedStreamable;
  XML:ToPartitionedArrayStreamable; XML:RegisterInput; XML:RegisterTemporalInput;
  XML:RegisterTemporalArrayInput; XML:RegisterPartitionedInput;
  XML:RegisterPartitionedArrayInput; UDA p.6-7]
- **M32.** When input time has reached `T` and goes no further, an aggregate has not yet produced
  the value that begins at `T`. It issues the start edges for a sync time only once time has
  moved past it: "When sync-time moves forward, we ... output start-edges for the non-empty
  aggregates" (TRILL14 p.7); "When time moves forward, we issue start-edges for these partial
  aggregates" (INT p.13). A punctuation counts only when it "moves the current sync-time
  forward"; one at `T` does not, and data with sync time `T` may still follow it (M17). QWG says
  the same of the system as a whole: Trill "only produces output prior to the latest sync time",
  punctuations "produce output for times prior to their sync time", and a punctuation at the
  latest sync time flushes "all complete answers". The sentence on QWG p.29 that with a
  punctuation at time 1 "all output is produced up to time 1" is read to leave out time 1 itself
  (this reading of "up to" is inferred: the same page says that with a punctuation at ∞ "all
  output is produced, including the count of 2 between 1 and 10"). For operators that are not
  aggregates the sources speak case by case. Join, where its input has arbitrary events, cannot
  output for an event that joins a start edge "until time progresses beyond the current
  timestamp", and has no such delay for an event joining an interval (INT p.14; `Join.md` Event
  form). WhereNotExists outputs an initial start edge "Only when time progresses on the right
  input", while Clip outputs a start edge "As events are received on the left" (INT p.15). Where
  the sources describe no timing for an operator, only the promise of M22(a) applies. None of
  this arises when the input ends with `EndOfStream` (M21).
  [QWG p.27-29; TRILL14 p.7; INT p.13, p.14, p.15]

## 7. Event form versus snapshot content

- **M23.** (A definition of terms used in these files, not a sourced rule.) Two collections of
  events are *snapshot-equivalent* when they have the same snapshot (M7) at every time `t`. Their
  *event form* is the events themselves: how many there are, each one's lifetime, and its physical
  form (M4).
- **M24.** Two event sets are snapshot-equivalent but differ in event form in these cases. (a) One
  gives an event as an interval and the other as a start edge and an end edge. (b) One has a
  single event and the other has several events with the same key and payload whose lifetimes
  *meet* (`[T1, T2)` and `[T2, T3)`) and together cover the same span; replacing such events by
  one is called coalescing, and `Chop` produces the several-event form. [QWG p.20, p.26;
  CEDR07 p.10 Def. 10; XML:Stitch]
- **M25.** A view update compliant operator is "insensitive to the way that changes in state are
  packaged": it "must treat a payload whose lifetime is chopped into several insert events the
  same way as a payload whose lifetime is described in one event". Selection, projection, join,
  union, difference, grouping and aggregates are of this kind. CEDR07 states this only for streams
  that "don't allow duplicate payloads with overlapping valid time intervals", and adds that a
  "more general definition could be crafted to handle bag semantics". So for inputs without such
  duplicates, `Where`, `Join` and `Count` give snapshot-equivalent outputs for snapshot-equivalent
  inputs. For inputs with duplicates the same is inferred from M9, by which the output snapshot at
  `t` is a function of the input snapshots at `t`; this takes the multiset reading of MA1. Their
  output event form may still depend on the input event form. [CEDR07 p.10 Def. 11; INT p.1]
- **M26.** Operators that read or rewrite lifetimes can tell snapshot-equivalent inputs of kind
  M24(b) apart: `AlterLifetime`, the windows built from it, and the separation of inserts from
  deletes are not view update compliant. A selector that reads an event's start time is of this
  kind too. `TumblingWindowLifetime` belongs to this class (inferred from its summary, "Adjusts
  the lifetime of incoming events"). [CEDR07 p.10-11; QWG p.20; XML:TumblingWindowLifetime]
- **M27.** No operator's logical result depends on difference M24(a). [QWG p.26]

## Conventions (decided by the owner)

Each entry is a rule that no source settles. Decided by the owner; the readings it set aside are kept
in it, so that a later source can reopen them.

- **C1. Matching an end edge's payload.** For a payload type with no user-supplied comparer, an
  end edge ends the live start edge with the same key, the same start time and a value-equal
  payload (equal public fields and properties). Decided by the owner, 2026-11-22. No source settles
  it: QWG p.25 says only that start times and payloads "are used to identify which start edge".
  The owner's reason (an inference): payloads are decomposed into columns of
  field values and "re-created in row format", so object identity cannot be the logical rule.
  Set aside: the payload type's own equality; for a .NET reference type whose `Equals(Object)`
  is overridden neither by the type nor by a base type, reference identity. (That last clause
  is a fact about .NET, cited to say what the reading set aside amounts to, not as a ground for
  what Trill does. The admitted page `DOTNET:Object.Equals`,
  quotes VERIFIED: Remarks, "If the current instance is a reference type, the Equals(Object)
  method tests for reference equality, and a call to the Equals(Object) method is equivalent to
  a call to the ReferenceEquals method."; Notes for inheritors, "You can also override the
  default implementation of Equals for reference types to test for value equality instead of
  reference equality and to define the precise meaning of value equality." DERIVED in one step
  from the quotes and one premise. The quotes: `Equals(Object)` on a reference type tests for
  reference equality (Remarks), and the default implementation of `Equals` for reference types
  is what an override changes "to test for value equality instead of reference equality" (the
  note). Premise, not quoted: a reference type that overrides `Equals(Object)` neither itself
  nor in a base type has that default implementation as its `Equals(Object)`. So that type's
  `Equals(Object)` tests for reference equality, which this entry calls reference identity.)
  A user-supplied comparer: MA8.
  [QWG p.25; INT p.7, p.10; TRILL14 p.5; DOTNET:Object.Equals]
- **C2. Duplicates are kept (MA1).** Decided by the owner, 2026-11-23 12:31, item 6, in his words:
  "MA1: confirmed. Duplicate events are kept; two events with equal payloads are two elements of
  the snapshot." That is reading (a) of MA1, the multiset reading of M11. Set aside: MA1 (b),
  events equal in key, payload and lifetime are one; MA1 (c), such a stream is outside the model.
- **C3. An end edge ends exactly one event (MA2).** Decided by the owner, 2026-11-23 12:31, item 5,
  in his words: "MA2: an end edge ends exactly one event. A start edge and its end edge are one
  event (M5) and a snapshot is a multiset, so where several identical start edges are open, one
  end edge ends one of them and it does not matter which. Ending n identical events takes n end
  edges. Record it as derived from M5 and the multiset rule". Derived (an inference, as the owner
  gives it): by M5 a start edge and its end edge denote one event, so an end edge ends one event;
  by M11 and C2 the snapshot is a multiset, so the live start edges that the end edge could end
  (same key, start time and payload by C1) are equal elements, and which one ends changes no
  snapshot. Ending `n` such events takes `n` end edges; after `k < n` of them, `n - k` remain
  alive. Set aside: MA2's other reading, that one end edge ends all of them. Not decided by it:
  an end edge that matches none (MA7), and a user-supplied comparer (MA8).

## Ambiguities

- **MA1. Are duplicates kept?** Reading (a): streams are multisets (M11). Reading (b): streams are
  sets, and events equal in key, payload and lifetime are one event. Reading (c): a stream with
  duplicate payloads whose lifetimes overlap is outside the model, and nothing is defined for it.
  Trill's own documents word every rule per event, which gives (a), but none of them uses the word
  multiset or bag for a stream, and UDA p.1 calls the synopsis "the set of events active at an
  instance in time". CEDR07 p.10 writes its operator definitions as sets, and says that its
  definition of view update compliance assumes streams "don't allow duplicate payloads with
  overlapping valid time intervals" and that a "more general definition could be crafted to handle
  bag semantics". That is (c): it leaves such inputs out, and does not say they are merged. No
  source states (b). **Decided by convention C2 (the owner, 2026-11-23 12:31): reading (a).**
- **MA2. Which start edge does an end edge end, when several match?** QWG p.25 says only that the
  start time and payload of an end edge "are used to identify which start edge" it belongs to. If
  two live start edges have the same key, start time and payload, an end edge may end one of them
  (the multiset reading) or all of them. No source says. **Decided by convention C3 (the owner,
  2026-11-23 12:31): one of them; derived from M5 and the multiset rule.**
- **MA3.** (withdrawn in round 2 of the fold: settled as M32. It asked whether output for the
  current time `T` itself is produced when time goes no further. Five passages say it waits
  until time moves past `T`: QWG p.27, p.28, p.29; TRILL14 p.7; INT p.13. No source states the
  other reading; its one support was "all output is produced up to time 1" on QWG p.29, where
  "up to" does not say that time 1 is included.)
- **MA4. Which punctuations does an operator emit?** INT p.2 says punctuations "may be egressed
  where data events are filtered out by operators", and BP p.2 says time moving forward is
  "reported at the output as well". INT p.16 says that when an input has a punctuation every 1000
  events, "the result of a filter with selectivity 0.2 would have a punctuation every 200 events",
  and that the frequency can depend on "how many tuples join with a given input in Join". No
  source gives the timestamps of output punctuations for any operator, or says whether each input
  punctuation yields one output punctuation. Not part of this question: where the punctuations an
  operator does emit stand among the items of its output. `RULINGS.md` RG23 (DERIVED; ruling of
  2026-12-02) gives that: in any stream, one that an operator produces included, the sync times of
  its items (data events and punctuations) are non-decreasing in delivered order (on a partitioned
  stream, within each partition; equal sync times it leaves UNSPECIFIED). MA4 stands: RG23 constrains
  the order of output punctuations, hence their timestamps relative to one another, not which
  timestamps an operator emits. A bound on the timestamp of an output punctuation follows from RG23
  (a consequence of it: derived, not ruled; `RULINGS.md` RG23, Consequences, with its step): an
  operator may deliver an output punctuation at `T` only if no data event it can still produce,
  under any continuation of its inputs consistent with the progress they have delivered, has a sync
  time below `T`. Before any input item has been delivered, every continuation of the empty input is
  such a continuation (as `ShiftEventLifetime.md` R10 states for that operator). (The sentence
  before is the advisor's, not the owner's. It was added on the owner's word of 2026-12-20 00:15, on
  the answers of QD's three blind readers of two families. The owner's passage before it is not
  changed.) The bound is per partition: on a partitioned stream it speaks of a punctuation of a
  partition and of the data events of that partition. M20's gate is a sufficient condition for the
  bound, necessary only where a lagging input can still produce output below `T`; it is not the
  bound itself (RG23, Consequences, with the conditions under which it is sufficient). Below that
  bound MA4 is unchanged: which punctuations an operator emits, and their timestamps, stay open. M20
  is not reworded.
- **MA5. Order among events with equal sync time.** M6 fixes only non-decreasing sync time. No
  source orders two events that have the same sync time, in an input or in an output.
  `XML:DeterministicWithinTimestamp` says: "Multi-input operators are made deterministic within
  the same timestamp. Currently only done for union."
- **MA6. An interval whose end is before its start.** QWG p.28 Figure 64 creates intervals whose
  second argument is smaller than the first, without comment. M3 would make them invalid. Under
  the encoding in TRILL14 p.6 an other-time below the sync-time marks an end edge. No source says
  what ingress does with such an event.
- **MA7. An end edge with no matching start edge.** No source says what happens when an end edge
  arrives and no live start edge has its key, start time and payload. Reading (a): such a stream
  is not well formed and is outside this file. Reading (b): the end edge is ignored. Reading (c):
  it is an error. TRILL14 p.6 says only that an end edge "deletes an earlier start-edge".
- **MA8. Which payload equality identifies the start edge when the user has supplied a payload
  comparer?** Convention C1 covers only a payload type with no user-supplied comparer; this case
  is kept open (decided by the owner, 2026-11-22). Two ways to supply one are documented. A caller
  can set one on a stream: `XML:PayloadEqualityComparer` "Sets the PayloadEqualityComparer
  property associated with the stream", and that property is the "Comparer for current payload".
  A payload type can carry one: "For a schema-level equality comparer, implement the interface
  IEqualityComparerExpression" (the same entry). No source says that the matching of an end edge
  to its start edge consults either, or that it does not: QWG p.25 says only that start times and
  payloads "are used to identify which start edge". No source makes one of the readings below
  more direct than the other, so their order is arbitrary. They are candidates; the sources
  exclude no other.
  - (a) The supplied comparer decides: an end edge ends the live start edge whose payload that
    comparer calls equal to its own.
  - (b) Equality by value decides, as in convention C1, and the supplied comparer plays no part
    in matching edges.

## Source differences

- **MC1. Does a punctuation always force output?** TRILL14 p.4 says a punctuation "enforces a
  flushing of data-batch messages through Trill", and `XML:ToStreamable` that "punctuations force
  output". ING p.3 and QWG p.27 make the flush depend on the flush policy, and BP p.2 says flushes
  "by default will be initiated in response to Punctuations or Low Watermarks, but this is
  configurable via the FlushPolicy". M18 and M30 follow the three later documents.
- **MC2. How the order is worded.** INT p.2 and QWG p.23 require non-decreasing sync time (M6).
  ING p.2 says a well-formed sequence has "start times that are in non-descending order", which
  fits interval events and start edges but not end edges, whose sync time is their end time.
  INT p.18 says "strict sync-time order" and TRILL14 p.4 "strictly non-decreasing sync-time order";
  M6 reads both as non-decreasing.
- **MC3. `OnCompletedPolicy.Flush`.** ING p.5: "Any partial output that is being held within the
  system is pushed through the query plan before completing." QWG p.29: it "injects a punctuation
  with the latest sync time in the input data". M21 gives both.
- **MC4. Set or multiset.** UDA p.1 ("the set of events") and CEDR07 p.10 (sets, with no
  overlapping duplicates) stand against the per-event wording of Trill's rules. See M7, M11, MA1.

## Sources consulted

- QWG p.1-30 (whole guide). INT p.1-20 (whole paper). ING p.1-6 (whole note). UDA p.1-7 (whole
  note). BP p.1-2 (the batching and punctuation paragraphs). HA: searched for the terms used
  here; nothing relevant found.
- TRILL14 p.3-8 (sections 2 to 5.3). CEDR07 p.2 (stream model paragraph) and p.9-11 (section 6).
- XML: `InfinitySyncTime`, `MinSyncTime`, `MaxSyncTime`, `StreamEvent`, `CreateInterval`,
  `CreateStart`, `CreateEnd`, `CreatePoint`, `CreatePunctuation`, `IsData`, `IsPunctuation`,
  `IsStart`, `IsEnd`, `IsInterval`, `StartTime`, `EndTime`, `Empty`, `ToStreamable`,
  `OnCompletedPolicy`, `Stitch`, `Chop`, `Count`, `TumblingWindowLifetime`,
  `DeterministicWithinTimestamp`, `ToTemporalStreamable`, `ToTemporalArrayStreamable`,
  `ToPartitionedStreamable`, `ToPartitionedArrayStreamable`, `RegisterInput`,
  `RegisterTemporalInput`, `RegisterTemporalArrayInput`, `RegisterPartitionedInput`,
  `RegisterPartitionedArrayInput`, `PayloadEqualityComparer`, `IEqualityComparerExpression`.
- `verification/PROCESS.md` sections 1 to 5, for context only; nothing here is drawn from it.
- `DOTNET:Object.Equals` (the admitted page). Cited in C1. (Added at pin ar by the advisor's
  adjudication of 2026-12-20 07:01 under the owner's word of 2026-12-18 18:38.)
- `AlterEventDuration.md`, `Chop.md`, `Count.md`, `Join.md`, `OnCompletedPolicy.md`,
  `PointAtEnd.md`, `RULINGS.md`, `ShiftEventLifetime.md`, `TumblingWindowLifetime.md`, `Where.md`.
  (`AlterEventDuration.md`, `Chop.md`, `Count.md`, `Join.md`, `PointAtEnd.md`, `RULINGS.md`,
  `ShiftEventLifetime.md`, `TumblingWindowLifetime.md` and `Where.md` added by the advisor's
  adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites
  them.) (`OnCompletedPolicy.md` added at pin ar by the advisor's adjudication of 2026-12-20 07:01
  under the owner's word of 2026-12-18 18:38: M21 cites it.)
