# OnCompletedPolicy

Builds on `_temporal-model.md` (M21 and M22 above all) and on `Ingress.md`, whose forms F1 to F7 and whose
terms (*supplied*, *delivered*, *control item*) are used here. `(inferred from ...)` marks a rule that the
cited text implies but does not state.

## Members

From `XML:OnCompletedPolicy`, `XML:None`, `XML:Flush` and `XML:EndOfStream`:

```csharp
public enum OnCompletedPolicy { None, Flush, EndOfStream }
```

- The enum: "Specifies how to handle query completion (on receiving an OnCompleted call)."
- `None`: "Halt the query immediately - do not flush partial output or move time forward."
- `Flush`: "Flush partial output (in batches within the system) before completion. Do not move time
  forward."
- `EndOfStream`: "This is the end of stream. Move time to infinity and flush all output before completion."

## Parameters

- `onCompletedPolicy`, on every ingress form: "How to handle the completion of a stream." Declared default
  `OnCompletedPolicy.EndOfStream` on F1, F2, F3, F5, F6 and F7, and `OnCompletedPolicy.None` on F4
  (`ToAtemporalArrayStreamable` and `RegisterAtemporalArrayInput`). [XML:ToStreamable; XML:RegisterInput;
  XML:ToAtemporalStreamable; XML:ToPartitionedArrayStreamable; XML:ToAtemporalArrayStreamable;
  XML:RegisterAtemporalArrayInput]

## Conventions (decided by the owner)

Two, entered in `RULINGS.md` and stated here as rules:

- **Convention RG18. Completion's control items on a partitioned stream are at `InfinitySyncTime` (A1, in
  part).** Under `EndOfStream` on a partitioned stream (F2, F5, F6), every control item that completion adds is
  at `InfinitySyncTime`: it "carries the move to ∞" (R5). Decided by the owner, 2026-11-26 (answer recorded 16:38),
  by his label: "Only at ∞ (Recommended)"; the option read "R5 governs the time and A1 only the form". No source
  settles it: A1 says "the readings are not exhaustive" and no source lists the forms such an item can take.
  What supports it (a ground for the choice, not a source for the rule): R5's own words, "the move to ∞". Set
  aside: any reading that puts such an item at another time. Not decided by RG18: which form holds, or none (A1
  (a) to (d); convention RG22, below, decides that in part), and control items other than completion's
  (`Ingress.md` A4, for F2 and F5). A comparison against this
  convention is a consistency check, not a check against a source. [`RULINGS.md` RG18]
- **Convention RG22. Under `EndOfStream` on a partitioned stream, the delivered output shows time at infinity
  for every partition that has appeared (A1).** Under `EndOfStream` on a partitioned stream (F2, F5, F6), the
  delivered output shows time at infinity for every partition that has appeared: by at least one low watermark,
  or by a punctuation for each such partition, or by both (A1 (a), (b), (c)). Which of the three is UNSPECIFIED.
  Once at least one partition has appeared, no item at all (A1 (d)) does not satisfy it, and that reading is set
  aside. Where no partition has appeared, nothing is required; a completion item may still be delivered, and is
  then at `InfinitySyncTime` (convention RG18). A delivered item at `InfinitySyncTime` counts whoever supplied
  it: a supplied low watermark there satisfies the convention, a supplied punctuation there does so for the
  partition it names, and completion need add nothing further; each is still delivered once, as itself, as far
  as conventions RG11 and RG17 reach: they bind a supplied item that advances time (`Ingress.md` R10, R11), and
  one at `InfinitySyncTime` that does not, such as a second low watermark there, stays `Ingress.md` A5. Extra
  completion items at `InfinitySyncTime` are allowed and are not a difference. A partition has appeared when the
  delivered output contains a data event with its key; a key seen only in a punctuation, or only in data events
  that ingress did not deliver, has not appeared. Completion items at `InfinitySyncTime` for other partitions
  are allowed and not required (convention RG18 gives their time). The owner's ground for this: "RG22 concerns
  the delivered output, and only a partition with delivered data has output to flush." Decided by the owner,
  2026-12-02 (answers recorded 13:47, 14:02 and 16:10): "a CONVENTION decided by me, by analogy with the unpartitioned case (QWG p.29)". No source
  requires it, which is why it is a CONVENTION and not DERIVED: `XML:EndOfStream` names no delivered item, and
  A1 says "No source says which is generated at completion, or that one of these must be". The analogy (not a
  source for the partitioned case): for a stream that is not partitioned, QWG p.29 has "the generation of an
  infinite final punctuation upon query completion" (R4). Not decided by RG22: completion under `Flush` (A2) or
  `None` (R9), and a stream that is not partitioned (R4, A4).
  A comparison against this convention is a consistency check, not a check against a source: a difference
  against it is reported as "against CONVENTION" and comes to the owner before it is counted as a defect.
  [`RULINGS.md` RG22]

Binding from elsewhere: `RULINGS.md` RG1, RG2, RG5 and RG6, conventions RG11
(`Ingress.md` A9, A10), RG12 (`TimelinePolicy.md` A7) and RG13 (`FlushPolicy.md` A4), and the owner's
decisions of 2026-11-25 listed in `Ingress.md`. Decision 1 ("Declared default, None (Recommended)") gives
R2; decision 5 ("Control yes, form no (Recommended)": in ingress scenarios the delivered punctuations and
low watermarks are checked) is why each rule below names the control items.

## Rules

- **R1.** The policy acts when the input observable completes: it says "what to do when an OnCompleted call
  is made on a subscriber to a stream". It does not change which stream events the supplied items become
  (`Ingress.md`). [ING p.5; XML:OnCompletedPolicy]
- **R2.** An omitted `onCompletedPolicy` is the default its method declares: `None` for F4, `EndOfStream`
  for F1, F2, F3, F5, F6 and F7. (Decision 1. The sentences that call `EndOfStream` the default are D1.)
  [XML:ToAtemporalArrayStreamable; XML:RegisterAtemporalArrayInput; XML:ToStreamable]
- **R3.** `EndOfStream` moves time to ∞ and flushes all output: "Move time to infinity and flush all output
  before completion." Every data event of the stream is delivered, once. The output of the query is its
  complete logical output once time has reached ∞ on every input of the query: the complete output is "the
  output produced once input time has reached ∞ on every input" (model M22; M21), and with two inputs
  "Output will not be produced unless data is received on both inputs". For a query whose only input is this
  ingress, that is at this completion. ING says of the stream: moving the current time "to infinity before
  completing. This has the effect of causing all of the tuples that may be within the system to be pushed
  through the query plan." [XML:EndOfStream; ING p.5; QWG p.27, p.29]
- **R4.** `EndOfStream` on a stream that is not partitioned (F1, F3, F4, F7), whose input has supplied no
  punctuation at `InfinitySyncTime` (where it has: A4): ingress generates one punctuation
  at `InfinitySyncTime`, and it must be delivered, after every data event. QWG calls it "the generation of
  an infinite final punctuation upon query completion", and shows it as the alternative to supplying "a
  punctuation at InfinitySyncTime" by hand. (That it applies to F3, F4 and F7 is inferred from the member's
  wording, which names no form; QWG shows it for F1. That it holds for an input with no data is inferred from
  the same wording, which states no condition.) [QWG p.29-30; XML:EndOfStream]
- **R5.** `EndOfStream` on a partitioned stream (F2, F5, F6): R3 holds. Which control item carries the move to ∞
  is A1. Whatever item it adds is at `InfinitySyncTime` (convention RG18, which decides A1 in part). The
  delivered output shows time at infinity for every partition that has appeared: by at least one low watermark
  at `InfinitySyncTime`, or by a punctuation at `InfinitySyncTime` for each such partition, or by both; which of
  the three is UNSPECIFIED, and once at least one partition has appeared no item at all does not satisfy it. A
  partition has appeared when the delivered output contains a data event with its key; a key seen only in a
  punctuation, or only in data events that ingress did not deliver, has not appeared. A
  supplied item at `InfinitySyncTime` counts (a low watermark; a punctuation, for the partition it names), and
  completion need then add nothing further. Whether such a supplied item is itself delivered is `Ingress.md` R10
  and R11 where it advances time (conventions RG11, RG17), and `Ingress.md` A5 where it does not. Extra
  completion items at `InfinitySyncTime` are allowed, also for a partition that has not appeared; none is
  required for it. Where no
  partition has appeared nothing is required, and a completion item may still be delivered (convention RG22,
  which decides A1 this far; no source requires it). [`RULINGS.md` RG18, RG22]
- **R6.** `Flush` pushes through the output held in batches: "Any partial output that is being held within
  the system is pushed through the query plan before completing." Every data event of the stream that ingress
  builds is delivered, once. (inferred: a batch that ingress has not yet handed on is output held "in batches
  within the system".) What operators after ingress then emit is what M22 and M32 allow at the latest sync
  time, not the complete logical output. [ING p.5; XML:Flush]
- **R7.** `Flush` does not move time forward: "Do not move time forward." It generates no control item with a
  time later than the latest sync time in the input. (inferred.) [XML:Flush]
- **R8.** `Flush` on a stream that is not partitioned (F1, F3, F4, F7), whose input holds at least one data
  event: ingress injects one punctuation at the latest sync time in the input data, and it must be delivered,
  after the data events. QWG describes the policy as one "which injects a punctuation with the latest sync
  time in the input data, which has the effect of flushing all complete answers", and shows it for F1
  (Figure 67). `XML:Flush` and ING p.5 name no punctuation and do not say that there is none; a punctuation
  at the latest sync time moves time no further, so it agrees with "Do not move time forward" (D2). (That it
  applies to F3, F4 and F7 is inferred, as in R4, from wording that names no form.) An input with no data: A3.
  Which time is "latest" where a punctuation, supplied (F1) or generated by `WallClock` (F3), is later than
  every data event: A6. This rule does not settle that case, neither for F1 nor through its extension to F3.
  A partitioned stream: A2. Whether completion may deliver another control item
  at or before that time: A8; R7 excludes only a later one. [QWG p.29; XML:Flush; ING p.5; model M21, MC3]
- **R9.** `None` does nothing at completion: "Halt the query immediately - do not flush partial output or
  move time forward."; "Immediately stop and produce no more tuples."; "no additional action is taken when
  the query completes". No control item is generated at completion, and none may be delivered on account of
  it. A supplied item still held in a batch when the input completes is not delivered. (the last sentence is
  inferred from "do not flush partial output".) [XML:None; ING p.5; QWG p.28]
- **R10.** Under `None`, what is delivered is an initial part of what R3 would deliver. Its length depends on
  batch size and on the flushes that happened before completion (`FlushPolicy.md` R3 to R5, R8), and no
  source fixes it otherwise: "due to both batching and the fact that Trill only produces output prior to the
  latest sync time, not all output for the given input will be generated when the input IObservable
  terminates". (That it is an initial part is inferred from batches being handed on in order: INT p.16,
  model M6.) A scenario that completes under `None` has a determined delivery only up to its last documented
  flush, with one exception. With `Config.DataBatchSize` set to 1 batching is off ("the extreme value of 1
  disabling batching entirely"), and each item is handed on without waiting for a flush (`FlushPolicy.md`
  R10, where that is inferred); the delivery is then determined for every item ingress put into the stream
  before completion. For any other size the point at which a batch fills is not fixed (`FlushPolicy.md`
  R8). [QWG p.28; INT p.16; BP p.1]
- **R11.** Under `Flush` and `EndOfStream` the stream completes after the policy has acted ("before
  completion", "before completing"). Whether a consumer sees completion under `None` is A5.
  [XML:Flush; XML:EndOfStream; ING p.5]
- **R12.** The punctuation of R4 or R8 is a control item: it is never delivered as a data event and is in no
  snapshot (`Ingress.md` R9; model M16).
- **R13.** (F7.) F7's stream is not partitioned (`Ingress.md` R18, R21), and its omitted `onCompletedPolicy` is
  `EndOfStream` (R2). R4 and R8 hold for F7 as they hold for F3 and F4: inferred, from wording that names no
  form. The open points that are not of a partitioned stream (A3 to A9) are of F7 too. Where a rule or a point
  here speaks of a punctuation supplied in F1 (R4 with A4; R8 with A6 and A9), the case can arise in F7 as well,
  whose input can hold a punctuation; whether such a punctuation is in F7's delivered stream is `Ingress.md`
  A14, and for F7 those passages are read subject to it. (F7 was added on 2026-12-04, after pin l: this rule,
  and F7's lines in the opening, Parameters, R2, R4, R8 and the edge case "Empty input". None of it is read by a
  checker; it is for pin m.) (Added 2026-12-04, after pin m: the last sentence of the parenthesis before this
  one is superseded; it was true when it was written. Both checkers read that text in the planted read for pin
  m, round 1 (`defcheck-pinm-20261204`, every plant caught; round 2, `defcheck-pinm2-20261204`, was a delta
  read of `Cache.md` and `RULINGS.md`, and not of this file), and it is pinned in pin m
  (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`, recorded at commit `eafd54a1c`). This
  parenthesis: written 2026-12-04, after pin m; not read by a checker; to land in the next pin once read.)
  (Added 2026-12-04, after pin n: what the parenthesis before this one says of a checker is superseded; it
  was true when it was written. Both checkers read that parenthesis in the planted read for pin n, round 1
  (`defcheck-pinn-20261204`, every plant caught; round 2, `defcheck-pinn2-20261204`, was a delta read of
  `Ingress.md` A14, and not of this file), and it is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). This
  parenthesis: written 2026-12-04, after pin n; not read by a checker; to land in the next pin once read.)
  [XML:ToStreamable; XML:RegisterInput; XML:EndOfStream; XML:Flush]

## Event form

- The punctuation of R4 has the timestamp `InfinitySyncTime` and no payload; that of R8 has the latest sync
  time in the input data (A6) and no payload. [QWG p.29-30; XML:CreatePunctuation]
- The policy creates, changes and removes no data event (R1). Under `None` it only leaves some undelivered
  (R9).
- For a partitioned stream under `EndOfStream`, time at infinity is shown in one of the three forms of
  convention RG22 (R5); which of them is UNSPECIFIED (A1).

## Edge cases

- **Empty input, and completion with no data.** `EndOfStream` on F1, F3, F4 or F7: no data event, and the
  punctuation of R4 (inferred, as R4 says; after a supplied punctuation at `InfinitySyncTime`, A4).
  `EndOfStream` on F2, F5 or F6: no data event is delivered, so no partition has appeared
  (a key seen only in a supplied punctuation has not), and nothing is required; a
  completion item may still be delivered, and is then at `InfinitySyncTime` (R5; conventions RG22, RG18).
  `Flush`: A3. `None`: no data event. Under every form and every policy, a control item that the input supplied is
  delivered as the rules for it say: a punctuation that advances time, `Ingress.md` R10; a low watermark,
  `Ingress.md` R11 (conventions RG11, RG17); one that does not advance time, `Ingress.md` A5; in F7, `Ingress.md`
  A14; under `None`, only if delivered before the halt (R9, R10; `Ingress.md` R12). (The words from "no data event,
  and the" to "A4)" in place of "the punctuation of R4 alone (inferred, as R4 says)", "no data event" in place of
  "nothing" after "`None`:", and the last sentence before this note added, at the pin after pin as by the advisor's
  adjudication of 2026-12-20 12:42 under the owner's word of 2026-12-18 18:38: a supplied punctuation that advances
  time is delivered too (`Ingress.md` R10).)
- **One item.** A data event, on a stream that is not partitioned (F1, F3, F4, F7): `EndOfStream`: the data
  event, then R4's punctuation. `Flush`: the data event (R6), then a punctuation at its sync time (R8); where a
  punctuation generated by `WallClock` (F3) is later than the data event, the time of R8's punctuation is A6. On a
  partitioned stream (F2, F5, F6): `EndOfStream`: the data event (R3), and time at infinity shown for its
  partition as R5 requires; `Flush`: the data event (R6), and the control item, if any, is A2. `None`: the data
  event only if a flush or a full batch delivered it before completion (R10). A sole control item: "Empty
  input, and completion with no data" (a low watermark: "An explicit low watermark at the first item"). (The
  words "A data event, on a stream that is not partitioned (F1, F3, F4, F7):", the sentence "On a partitioned
  stream (F2, F5, F6): …" and the last sentence added at the pin after pin as by the advisor's adjudication of
  2026-12-20 12:42 under the owner's word of 2026-12-18 18:38: R4 and R8 are of a stream that is not
  partitioned, and a sole item may be a control item.)
  (The words from "; where a punctuation generated by" to "is A6" added at the pin after pin at by the advisor's
  adjudication of 2026-12-20 19:44 under the owner's word of 2026-12-18 18:38: R8 does not settle that case.)
- **An empty segment.** It supplies nothing and is not a completion; the policy does not act on it.
- **A segment with offset and count.** No bearing on completion.
- **An explicit low watermark at the first item** (F2). It is a supplied item like any other. It is
  delivered as a low watermark (`Ingress.md` R11; convention RG11, which decides its A9): under
  `EndOfStream` and `Flush`, and under `None` only if delivered before the halt (R10). The item completion adds is A1, under `EndOfStream` as convention RG22 decides it (R5); under `Flush`, A2.
  In F6 the same holds by convention RG17 (`Ingress.md` R11, A13), and the low watermark is delivered by the
  flush it causes; the item completion adds is A1 (with convention RG22) and A2 there too.
- **F4 with the policy omitted.** `None` (R2): no punctuation at ∞, and R10 applies.

## Ambiguities

- **A1. The control item of `EndOfStream` on a partitioned stream (F2, F5, F6). Decided in part by RG18: its
  time. Decided by RG22: time at infinity is shown, by reading (a), (b) or (c); which of them, UNSPECIFIED.**
  Convention RG18: every control item that completion adds here is at `InfinitySyncTime` (R5); a reading
  that puts one at another time is set aside. Not decided by it: which form holds, or none. Convention RG22
  decides that this far: the delivered output shows time at infinity for every partition that has appeared, by
  reading (a), (b) or (c). Which of the three is UNSPECIFIED: each satisfies the convention. A partition has
  appeared when the delivered output contains a data event with its key; a key seen only in a punctuation, or
  only in data events that ingress did not deliver, has not appeared, and completion items at `InfinitySyncTime`
  for such a partition are allowed and not required. Once at least one
  partition has appeared, reading (d), no item at all, does not satisfy it; it is set aside (R5). Where no
  partition has appeared, nothing is required, and a completion item may still be delivered (at
  `InfinitySyncTime`, RG18). A supplied low watermark at `InfinitySyncTime`, or a supplied punctuation there for
  the partition it names, satisfies it, and completion need add nothing further. "One" low watermark means at
  least one; extra completion items at `InfinitySyncTime` are allowed and are not a difference. No source
  requires this, and a comparison against it is a consistency check, not a check against a source: a difference
  is reported as "against CONVENTION". Completion under another policy (`Flush`: A2;
  `None`: R9) and on a stream that is not partitioned (R4, A4) is unchanged. The question as it
  stood: Readings: (a) one low watermark
  at `InfinitySyncTime`; (b) one punctuation at `InfinitySyncTime` for each partition that has appeared; (c)
  both; (d) no control item of its own: the move to ∞ shows only in the output that is flushed and in
  completion. QWG p.29 describes "an infinite final punctuation" for a stream that is not partitioned. INT
  p.16 says that in a partitioned stream "punctuations apply to a specific partition" and that low watermarks
  "set a lower bound on all partitions in the stream". No source says which is generated at completion, or
  that one of these must be, and no source lists the forms such an item can take: the readings are not
  exhaustive.
- **A2. `Flush` on a partitioned stream (F2, F5, F6): which control item, if any?** For a stream that is not
  partitioned QWG p.29 settles the question, and it is R8. For a partitioned stream, readings: (a) for each
  partition, a punctuation at that partition's latest sync time; (b) one control item at the latest sync
  time of the whole input, its kind and partition not said; (c) no control item, only the flush. QWG p.29
  shows a stream that is not partitioned; `XML:Flush` and ING p.5 name no control item. No source says whether
  "latest" is taken for each partition. (Model MC3.)
  Reading (b), kind and partition not said (the owner's ruling of 2026-12-03; `RULINGS.md` RG25): the item at
  the latest sync time of the whole input may be a low watermark, or a punctuation for any partition that has
  appeared. "Appeared" is taken in convention RG22's sense: the delivered output contains a data event with the
  partition's key. Only that sense is borrowed: RG22 itself does not reach `Flush`. As it stood, reading (b)
  said "one control item" and nothing of its kind or its partition. That was an ambiguity in the reading, which
  a blind derivation exposed: one derivation read the item more narrowly. The words added here resolve it. A2
  itself is not decided by them: it stays open among (a), (b) and (c).
  Reading (b), which time (the owner's ruling of 2026-12-04; `RULINGS.md` RG25): OPEN, like A6. Which time is
  "the latest sync time of the whole input" when the input supplies control items later than its last data
  event? Example: data events up to 4, a supplied punctuation at 6, a supplied low watermark at 7. Readings:
  (i) data only: the latest sync time of a data event, here 4. QWG p.29 says "the latest sync time in the
  input data", and the paragraph before it "the last sync time with data"; QWG shows this for a stream that is
  not partitioned, and under `Flush` that stream supplies no control item (Figure 67). (ii) The latest
  delivered data event or punctuation: here 6 if the punctuation at 6 is delivered before completion's item,
  and otherwise 4. (iii) Every supplied item, low watermarks included: here 7. Readings (i) and (iii) are the
  two that the owner's question named, and his answer folds the point "with both readings". Reading (ii) is
  his restatement of A6's reading (a), "the latest delivered sync time", as A6 folds it (its gloss counts data
  events and punctuations), carried over to A2(b). Carrying it over is a step of the session's, and not his
  ruling. The session's note on item 1 of his answer added the reading, because the restatement differs from
  "data only" where such a punctuation has been delivered (the session's reading, not checked by a second
  model). The readings are not exhaustive.
  Consequences of `RULINGS.md` RG21 and RG23 (DERIVED, not ruled; both checkers, 2026-12-04, answering items 2
  and 3 of his answer for the example and for each of its two control items alone: `RULINGS.md` RG25, Status).
  RG21 excludes a low watermark from completion below a low watermark already delivered. RG23 excludes a
  punctuation for a partition below an item of that partition already delivered. Neither rule makes a
  delivered low watermark bound a later punctuation, and neither makes a punctuation of one partition bound a
  punctuation of another. No reading of (i) to (iii) is excluded by them.
  A step of the session's, and not the checkers' words: the order across partitions is `Ingress.md` A3, which
  is open. Its reading (a) would also bound a later punctuation by the latest low watermark, and its reading
  (b) would bound it by the items of every partition. An open point backs no difference.
- **A3. `Flush` with no data.** There is no "latest sync time in the input data". Readings: no punctuation;
  a punctuation at some least time. No source.
- **A4. `EndOfStream` after a supplied punctuation at `InfinitySyncTime`.** Readings: two punctuations at ∞
  are delivered; one is. QWG p.29-30 shows the supplied punctuation only with `OnCompletedPolicy.None`. No
  source covers both together.
- **A5. `None`: is completion itself passed to the consumer?** "Halt the query immediately" and "Immediately
  stop" do not say. No source.
- **A6. "the latest sync time in the input data". One case closed as reading (b), a consequence of RG23
  (confirmed); reading (a) read as the latest delivered sync time, the owner's reading of 2026-12-03 (its
  wording confirmed); otherwise open, between (a) and (b).** Whether a punctuation later than every data event counts
  toward "latest": a supplied one (F1), or one that `WallClock` has generated (F3; `TimelinePolicy.md` R6,
  whose A5 allows a timestamp later than the last payload's). For data whose latest sync time is `d`,
  followed by such a punctuation at `p > d`, readings: (a) the punctuation of R8 is at `d`; (b) it is at
  `p`. QWG p.29 says only "the latest sync time in the input data", and `XML:WallClock` only "creating a
  punctuation event and flushing contents"; neither says whether a punctuation counts. In F4 the generated
  case does not arise under `WallClock` (convention RG12). No source.
  A consequence of `RULINGS.md` RG23 (derived, not ruled) closes one case of this, as reading (b). The case:
  the punctuation at `p` has been delivered before completion's punctuation is delivered. The step is in two
  parts. First, RG23 excludes any time below `p` for completion's punctuation: delivered after a punctuation at
  `p`, a punctuation at a time below `p` would make the sync times of the delivered stream decrease, and RG23
  says they do not. A time equal to `p` is not excluded, since RG23 allows equal sync times. Second, of A6's
  readings, only (b) then remains: reading (a) puts the punctuation of R8 at `d`, which is below `p`, and
  reading (b) puts it at `p`. So in this case the punctuation of R8 is at `p`. The closure is recorded as a
  consequence of RG23 and not as a ruling, by the owner's answer of 2026-12-02 (recorded 18:59; `RULINGS.md`
  RG23, Ruling). CONFIRMED: the closure stood only if both checkers confirmed that A6's two readings are
  exhaustive for this case (the owner's condition, in that answer). Both confirmed it, so the condition is met
  and the closure stands (2026-12-02; `RULINGS.md` RG23, Status). Had either found a third reading that the text
  admits, the case would have stayed open, with the bound "not below `p`" recorded; neither found one. Where
  the punctuation at `p` has not been delivered when completion acts, A6
  stays open with both readings. If no punctuation later than every data event has been delivered, RG23 excludes
  neither reading, and requires only that, if both punctuations are
  delivered, the one at `d` is not delivered after the one at `p`. If one has been delivered, the case is the
  compound case, which follows.
  The compound case (worded on 2026-12-03; confirmed by two reviewing models of one family, not the author's,
  2026-12-03: `RULINGS.md` RG23, Status). The data's latest sync time is `d`. A punctuation
  later than every data event, supplied (F1) or generated by `WallClock` (F3), has been delivered, at `q > d`. A
  later such punctuation, at `p > q`, has not been delivered when completion acts. (For example `d` = 2, `q` = 4
  and `p` = 5.) Three things are said of this case, and the first two carry different labels.
  First, DERIVED: a consequence of `RULINGS.md` RG23 (derived, not ruled). Completion's punctuation is not below
  the latest delivered sync time, here `q`. "The latest delivered sync time" is taken as the latest sync time
  among the items, data events and punctuations, delivered before completion's punctuation (that gloss is a
  step, not the owner's words). The step: completion's punctuation is an item of the delivered stream, so by
  RG23 its timestamp is not below the sync time of any item delivered before it, and the punctuation at `q` is
  such an item. A time equal to `q` is not excluded, since RG23 allows equal sync times. So in this case the
  punctuation of R8 is not at `d`.
  Second, the owner's reading, a RULING of 2026-12-03 (`RULINGS.md` RG23, Ruling), recorded as his reading and
  not as derived: reading (a) means the latest delivered sync time. Where no punctuation past the data has been
  delivered, that is the data's latest sync time `d`, as reading (a) is worded above. In the compound case it is
  `q`. Reading (b) is unchanged: the time of the later punctuation, `p`.
  Third, A6 stays open between (a) and (b). In the compound case the punctuation of R8 is at `q` by reading (a)
  and at `p` by reading (b), and neither the consequence nor the owner's reading chooses between them.
  Two notes on this, both steps and not the owner's words. In the closed case above, the latest delivered sync
  time is `p`, so reading (a) as the owner reads it gives `p` there, as reading (b) does; the closure is
  unchanged, and its step stands as recorded, for reading (a) as it was then worded (at `d`). And if the
  punctuation at `p`, not delivered when completion acts, is then delivered before completion's punctuation, the
  case is that closed case. Where the punctuation at `p` stands against completion's punctuation: A9.
- **A7. An input that ends with an error instead of completing.** No source.
- **A8. Under `Flush` on a stream that is not partitioned (F1, F3, F4), may completion deliver a control item
  besides R8's punctuation?** This point concerns R8's punctuation, and R8 is of a stream that is not
  partitioned. It does not reach a partitioned stream (F2, F5, F6): there, under `Flush`, the control items
  that completion may deliver are governed by `Ingress.md` R13 and convention RG20 (which names F2 and F5), and
  R13's table names A2 as what is open at completion under `Flush`. (The owner's ruling of 2026-12-03;
  `RULINGS.md` RG24.) R7 excludes one
  with a time later than the latest sync time; it does not exclude one at or before that time. Readings:
  (a) none other: QWG p.29 names one punctuation, and no source names another; (b) another, at or before the
  latest sync time. No source says.
  A consequence of `RULINGS.md` RG23 (derived, not ruled) bounds reading (b) and does not exclude it. The step:
  a punctuation that completion delivers is an item of the delivered stream, so by RG23 its timestamp is not
  below the sync time of any item delivered before it (any item of the stream: this point is of a stream that
  is not partitioned, so RG23's clause for the partitions of a partitioned stream does not arise here). So
  "at or before" gives no leave for a decrease: a punctuation below an item already delivered is excluded. One
  at a sync time equal to that of an item already delivered stays possible, since RG23 allows equal sync times.
  Readings (a) and (b) both stay open, and the consequence does not choose between them. RG23 does not cover
  low watermarks.
- **A9. Under `Flush`, where a punctuation not yet delivered when completion acts stands against completion's
  punctuation. Fixed where completion's punctuation is at an earlier time; open where the two are at the same
  time (listed 2026-12-03; confirmed 2026-12-03: `RULINGS.md` RG23, Status).** The case is A6's, compound or not: a punctuation later than
  every data event, supplied (F1) or generated by `WallClock` (F3), at `p`, has not been delivered when
  completion acts. It is still to be delivered, as itself: a supplied punctuation that advances time by
  `Ingress.md` R10, which its R12 limits only under `None`; a generated one by `TimelinePolicy.md` R6 (inferred
  there). (Conventions RG11 and RG17 require the same of a supplied punctuation of a partition, in F2 and F6. R8
  and A6 are of a stream that is not partitioned; what completion adds on a partitioned stream under `Flush` is
  A2.)
  When the case arises is `FlushPolicy.md`'s to say. Under `FlushOnPunctuation`, the declared default on F1 and
  F3, a punctuation that has been ingressed or generated has been delivered by the flush it causes
  (`FlushPolicy.md` R4, inferred there; convention RG13; for a `WallClock` punctuation, `TimelinePolicy.md` R6).
  By those rules it has then been delivered when completion acts, and that is A6's closed case, not this one
  (a step from those rules; none of them states it). The other values of `flushPolicy` are not defined
  (`FlushPolicy.md`, Values left open).
  What is fixed: where completion's punctuation is at a time below `p` (A6's reading (a): `d`, or in the
  compound case `q`), the punctuation at `p`, where it is delivered, is delivered after completion's
  punctuation. This is a consequence of `RULINGS.md` RG23 (derived, not ruled). The step: delivered before
  completion's punctuation, the punctuation at `p` would be followed by a punctuation at an earlier time, and
  the sync times of the delivered stream would decrease; RG23 says they do not. A6 says the same where
  completion's punctuation is at `d`: "if both punctuations are delivered, the one at `d` is not delivered after
  the one at `p`".
  What is open: where completion's punctuation is at `p` (A6's reading (b)), the two punctuations have equal
  sync times, and no rule orders them. RG23 leaves the order of equal sync times UNSPECIFIED, and lets any other
  rule that orders them stand; convention RG10 orders the elements of one segment, and `Ingress.md` A2 (the
  order among items of equal sync time) is open. R8 places completion's punctuation only "after the data
  events". Readings: (a) the punctuation at `p` is delivered before completion's punctuation (the case is then
  A6's closed case, which also puts completion's punctuation at `p`); (b) it is delivered after it; (c) the
  order is not promised. QWG p.29 shows `Flush` for an input that holds no punctuation (Figure 67). No source.
  This point decides nothing of A6: which of A6's readings holds stays A6's question.

## Source differences

- **D1. The default.** ING p.5 says of `EndOfStream` "This is the default policy.", and QWG p.29 that
  "OnCompletedPolicy.EndOfStream, and thus this behavior, is the default if no policy is specified." The
  declarations of `ToAtemporalArrayStreamable` and `RegisterAtemporalArrayInput` give
  `OnCompletedPolicy.None`. By decision 1 the declaration is the rule (R2); for those two methods the two
  sentences are a documentation mismatch.
- **D2. `Flush`.** A difference in what is said, not a disagreement. ING p.5 and `XML:Flush` describe the
  flush and name no punctuation; QWG p.29 says the policy "injects a punctuation with the latest sync time in
  the input data". Neither of the first two says that no punctuation is generated, and such a punctuation
  moves time no further, so the three hold together (R8). Model MC3 records the two wordings.
- **D3.** HA p.4 writes `OnCompletedPolicy.EndOfStream()` as a call, and as the second argument of
  `RegisterInput`, where the declaration has `disorderPolicy`. Nothing here rests on it.

## Sources consulted

- ING p.5. QWG p.27-30. INT p.2, p.5, p.15-16. BP p.1-2. HA p.4-5.
- XML: `OnCompletedPolicy`, `None`, `Flush`, `EndOfStream`, `OnCompleted` (every entry says only "Currently
  for internal use only - do not use directly."), `ToStreamable`, `RegisterInput`, `ToAtemporalStreamable`,
  `ToAtemporalArrayStreamable`, `RegisterAtemporalArrayInput`, `ToPartitionedArrayStreamable`,
  `CreatePunctuation`, `CreateLowWatermark`, `WallClock` (for A6).
- `_temporal-model.md`, `RULINGS.md`, `Ingress.md`, `Cache.md`, `FlushPolicy.md`,
  `TimelinePolicy.md`. (`Cache.md`, `FlushPolicy.md` and `TimelinePolicy.md` added by the advisor's
  adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites them.
  The opening's "Builds on" list is left as it is.)
