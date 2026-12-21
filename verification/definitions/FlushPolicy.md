# FlushPolicy

Builds on `_temporal-model.md` (M18, M19 and M30 above all) and on `Ingress.md`, whose forms F1 to F7 and
whose terms (*supplied*, *delivered*, *control item*) are used here. `(inferred from ...)` marks a rule that
the cited text implies but does not state.

By the owner's decision 2 ("Accept the narrowing (Recommended)") this file defines the defaults only:
`FlushPolicy.FlushOnPunctuation`, `PartitionedFlushPolicy.FlushOnLowWatermark`, and the `None` defaults of
`PeriodicPunctuationPolicy` and `PeriodicLowWatermarkPolicy`. Every other value is listed under **Values left
open** and is not defined.

## Members

From `XML:FlushPolicy`, `XML:PartitionedFlushPolicy`, `XML:None`, `XML:FlushOnPunctuation`,
`XML:FlushOnLowWatermark`, `XML:FlushOnBatchBoundary`, `XML:PeriodicPunctuationPolicy`,
`XML:PeriodicLowWatermarkPolicy` and `XML:Time`:

```csharp
public enum FlushPolicy            { None, FlushOnPunctuation, FlushOnBatchBoundary }
public enum PartitionedFlushPolicy { None, FlushOnLowWatermark, FlushOnBatchBoundary }
public sealed class PeriodicPunctuationPolicy  // None(); Time(ulong generationPeriod)
public sealed class PeriodicLowWatermarkPolicy // None(); Time(ulong generationPeriod, ulong lowWatermarkTimestampLag)
```

- Both enums: "Specifies when to flush batched output events." Which member belongs to which enum is read
  from the positions the extract gives in `FlushPolicy.cs` (lines 15, 21, 27 after `enum FlushPolicy` at
  line 9; lines 39, 45, 51 after `enum PartitionedFlushPolicy` at line 33), and agrees with the list on ING
  p.3.
- `FlushPolicy.FlushOnPunctuation`: "When a punctuation is ingressed or generated, a flush will also be
  propagated through the query. This is the default policy."
- `PartitionedFlushPolicy.FlushOnLowWatermark`: "When a low watermark is ingressed, a flush will also be
  propagated through the query. This is the default policy."
- `PeriodicPunctuationPolicy.None()`: "Don't inject any punctuations. This is the default policy."
- `PeriodicLowWatermarkPolicy.None()`: "Don't inject any low watermarks. This is the default policy."

## Parameters

- `flushPolicy`: "When to flush batched output events." Declared default `FlushPolicy.FlushOnPunctuation` on
  F1 and F3, and `PartitionedFlushPolicy.FlushOnLowWatermark` on the partitioned `ToStreamable` and
  `RegisterInput` that take single events (F6). [XML:ToStreamable; XML:RegisterInput; XML:ToAtemporalStreamable]
- `periodicPunctuationPolicy`: "Whether to add periodic punctuations to the resulting stream." Declared
  default `null` (R6). `periodicLowWatermarkPolicy`: "Whether to add periodic low watermarks to the resulting
  stream." Declared default `null` (R7). [XML:ToStreamable]
- The array forms F2, F4 and F5 declare none of these parameters (A1). Nor does the array form F7 (A1, with
  convention RG38 as extended to F7).

## Conventions (decided by the owner)

Two, entered in `RULINGS.md`. The first is stated here as a rule; the second is entered below as a pointer
to where its wording lives. Convention RG13: the control item that causes a
flush is in the batch that the flush forces out, so it is delivered by that flush (R4, R5, R9; A4). No
source states it. Binding from elsewhere: `RULINGS.md` RG1, RG2, RG5 and RG6, convention RG11 (`Ingress.md`
A9, A10), and the owner's decisions of 2026-11-25 listed in `Ingress.md`; decision 2 sets this file's scope.

- **Convention RG38. Which flush policy the array forms apply (A1): reading (a).** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG38 (Decides, item 1), and it stays there; the readings are
  in A1. Ruled by the owner, 2026-12-03 (answer recorded ~21:34, the second of two questions), as a CONVENTION.
  Its part for F2 and F5 is labelled "ruled, not checked" until a scenario exercises it (RG38, Decides,
  item 2). Entered here by item 5 of that answer. Extended to F7 by ruling of 2026-12-04 (answer recorded
  ~10:32): the wording of the extension is in `RULINGS.md` RG38 too (Decides, item 7), and its part for F7 is
  labelled "ruled, not checked" (RG38, Decides, item 8). [`RULINGS.md` RG38]

## Rules

- **R1.** Ingress and every operator hold events in a batch and hand the batch on when "The batch is full"
  or "You get a flush control message at the input". A flush is a "control message that forces all operators
  in a query to output their batched events". [INT p.16, p.5; BP p.2]
- **R2.** A flush changes when items are delivered, never which items the stream holds: "batching in Trill
  is purely physical", and a flush only "may involve closing out and pushing partially filled data batches".
  A flush is not a stream event: it is neither a data event nor a control item, and it is never a delivered
  item. (the last sentence is inferred from INT p.5, which lists Flush as a kind of message apart from the
  DataBatch that holds events, punctuations and low watermarks.) [BP p.2; INT p.2, p.5; model M19, M30]
- **R3.** `FlushPolicy.FlushOnPunctuation`: each punctuation that is ingressed (supplied in the input) or
  generated (by completion, by a timeline policy or by a periodic policy) also sends a flush through the
  query. (The gloss of "ingressed" and "generated" is inferred.) It is the default of a stream that is not
  partitioned. [XML:FlushOnPunctuation; ING p.3; INT p.16]
- **R4.** So under R3, once a punctuation has been ingressed or generated, every item that the stream held
  before it has been delivered: every data event that ingress built from the items supplied before it, and
  each earlier control item that is in the stream. (inferred from R1 and R3: the flush forces out the batch
  that holds them.) A flush forces
  out "batched events"; it delivers no item that ingress did not put into the stream. Which supplied
  control items are in the stream is not this rule's to say: `Ingress.md` R10, R11 and A5. The
  punctuation itself has then been delivered too, by convention RG13 (which decides A4, reading (a)): the
  control item that causes a flush is in the batch that the flush forces out. That is the convention's:
  punctuations are "inlined into the databatch", but no
  source says that the punctuation is put into the batch before the flush it causes. For the query as a
  whole QWG states a narrower promise, for input before the punctuation's timestamp: the system will
  "immediately produce all output associated with input whose sync time precedes the punctuation".
  [INT p.5; QWG p.27; model M18; `RULINGS.md` RG13]
- **R5.** `PartitionedFlushPolicy.FlushOnLowWatermark`: each low watermark that is ingressed or generated
  also sends a flush through the query: "When a low watermark is ingressed or generated, a flush will also be
  propagated through the query." (ING p.3. The XML member has "ingressed" only: D1.) With R7 no periodic
  policy generates one, so a generated low watermark can arise only at completion (`OnCompletedPolicy.md`
  A1; under `EndOfStream`, convention RG22 leaves UNSPECIFIED whether a low watermark is among what is
  delivered). Once a low watermark has been ingressed or generated, every item that the stream held before it has
  been delivered, in the sense and within the limits of R4 (inferred as in R4); the low watermark
  itself has too (convention RG13, as in R4). It is the default of a partitioned stream: "This is the
  default policy for partitioned streams." F2 and F5 apply it, by convention RG38, which decides A1,
  reading (a); that part of the convention is labelled "ruled, not checked" (A1). F6 applies it when its
  `flushPolicy` is omitted: its declaration gives `PartitionedFlushPolicy flushPolicy =
  PartitionedFlushPolicy.FlushOnLowWatermark`.
  [XML:FlushOnLowWatermark; XML:ToStreamable; ING p.3; INT p.5; `RULINGS.md` RG13, RG38]
- **R6.** `PeriodicPunctuationPolicy` `None`: ingress adds no periodic punctuation. An omitted (`null`)
  `periodicPunctuationPolicy` is `None`. (inferred: the declared default is `null`, `XML:None` says "This is
  the default policy.", and ING p.4 "None: Don't add any punctuations. This is the default.") The
  punctuations of the stream are then the supplied ones, completion's (`OnCompletedPolicy.md`) and a timeline
  policy's (`TimelinePolicy.md`). [XML:None; ING p.4]
- **R7.** `PeriodicLowWatermarkPolicy` `None`: ingress adds no periodic low watermark. An omitted (`null`)
  `periodicLowWatermarkPolicy` is `None` (inferred as in R6). The low watermarks of the stream are then the
  supplied ones, and whatever completion generates (`OnCompletedPolicy.md` A1; convention RG22, as in R5).
  [XML:None; ING p.4]
- **R8.** A batch that fills is handed on whatever the flush policy is (R1). The batch size is
  `Config.DataBatchSize` (when it may be set: R10), "Maximum number of tuples in each DataBatch message.";
  "The default value of batch size in Trill is 80,000". INT also proposes a batch size that adapts as the query runs ("we propose a
  dynamically adaptive batch-size setting"); it is a proposal, and no source says that a given execution
  uses it. So the point at which a batch fills is physical, and no rule here fixes it.
  [INT p.16; XML:DataBatchSize; BP p.1]
- **R9.** Completion flushes under `OnCompletedPolicy.Flush` and `EndOfStream`, and does not under `None`
  (`OnCompletedPolicy.md` R3, R6, R9). With `None`, what was delivered is decided by R4, R5, R8 and R10 as
  far as they go (`OnCompletedPolicy.md` R10). The control item that caused the last flush was itself
  delivered (convention RG13, which decides A4). Whether an array form flushes at all was A1, and
  convention RG38 decides it, reading (a): F4 applies the policy of R3, and F2 and F5 that of R5 (the part
  for F2 and F5 is labelled "ruled, not checked"). By the extension of RG38 added by ruling of 2026-12-04, F7
  applies the policy of R3 as F4 does (that part too is labelled "ruled, not checked"). Those rules leave open
  whether a supplied control item that does not advance time is in the stream (`Ingress.md` A5); one
  that advances time is (`Ingress.md` R10, R11; for F2 by convention RG11, for F6 by convention RG17, which
  decides `Ingress.md` A13). For a punctuation supplied to F7: `Ingress.md` A14.
- **R10.** The batch size is one setting for every query, and a size of 1 turns batching off: "Batching is
  controlled by the Config.DataBatchSize variable (with the extreme value of 1 disabling batching entirely".
  "This setting is global for all queries". With a size of 1 each item fills its batch (R1), so it is handed
  on without waiting for a flush. (the last sentence is inferred from "disabling batching entirely".)
  (Precondition.) BP says of this variable with the others: "All configuration variables in Trill are
  static global – they must be set immediately at program entry point, and should not be modified in the
  rest of the application." The rules of this file hold for a batch size set so and left unchanged; the
  sources give no behaviour for one set or changed later.
  [BP p.1]

## Values left open (decision 2)

Not defined here, and no expectation may rest on them: `FlushPolicy.None`,
`FlushPolicy.FlushOnBatchBoundary`, `PartitionedFlushPolicy.None`,
`PartitionedFlushPolicy.FlushOnBatchBoundary`, `PeriodicPunctuationPolicy.Time(generationPeriod)`,
`PeriodicLowWatermarkPolicy.Time(generationPeriod, lowWatermarkTimestampLag)`, and a flush requested by hand
through `QueryContainer.Flush()`. What the sources say of them is in `XML:None`, `XML:FlushOnBatchBoundary`,
`XML:Time`, `XML:Flush`, ING p.3-4 and QWG p.28; model M30 quotes part of it.

## Event form

A flush creates no event and changes none (R2). The policies of R6 and R7 add no event.

## Edge cases

- **Empty input.** Nothing is batched; completion acts as `OnCompletedPolicy.md` says.
- **One item.** It stays in its batch until a flush (R3 to R5), a full batch (R8, R10) or completion (R9).
- **An empty segment.** No source says that a segment boundary flushes (A1).
- **A segment with offset and count.** No bearing on flushing.
- **Completion with no data.** As empty input.
- **An explicit low watermark at the first item.** Under R5 it causes a flush at once; nothing was supplied
  before it. The low watermark itself is delivered by that flush (convention RG13), as a low watermark at
  its timestamp (`Ingress.md` R11; convention RG11). In F2, R5 applies, by convention RG38 (which decides
  A1, reading (a); for F2 and F5 it is labelled "ruled, not checked"). In F6, R5 applies
  when `flushPolicy` is omitted, and the flush delivers the low watermark (convention RG13), once, as a low
  watermark at its timestamp (`Ingress.md` R11; convention RG17).

## Ambiguities

- **A1. Which flush policy do the array forms apply? Decided by RG38, reading (a).** Convention RG38
  (decided by the owner, 2026-12-03): reading (a) holds, for F2 and F5 and for F4, and readings (b) and (c)
  are set aside. Its wording is in `RULINGS.md` RG38 and is not restated here. Its part for F2 and F5 is
  labelled "ruled, not checked" until a scenario exercises it. Extended to F7 (added by ruling of 2026-12-04;
  decided by the owner): F7, the array form of `Ingress.md` that takes stream events on a stream that is not
  partitioned, declares no `flushPolicy` either, and for it F4's reading (a) holds; the wording of the
  extension is in `RULINGS.md` RG38 too, and its part for F7 is labelled "ruled, not checked". (The extension
  and F7's lines in this file were written on 2026-12-04, after pin l, and are not read by a checker; they
  are for pin m.) (Added 2026-12-04, after pin m: what the parenthesis before this one says of a checker
  and of pin m is superseded; it was true when it was written. Both checkers read the extension and F7's
  lines in this file in the planted read for pin m, round 1 (`defcheck-pinm-20261204`, every plant caught;
  round 2, `defcheck-pinm2-20261204`, was a delta read of `Cache.md` and `RULINGS.md`, and not of this
  file), and they are pinned in pin m (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`,
  recorded at commit `eafd54a1c`). The read was of the text and exercised no scenario: each label "ruled,
  not checked" stands as before. This parenthesis: written 2026-12-04, after pin m; not read by a checker;
  to land in the next pin once read.)
  (Added 2026-12-04, after pin n: what the parenthesis before this one says of a checker is superseded; it
  was true when it was written. Both checkers read that parenthesis in the planted read for pin n, round 1
  (`defcheck-pinn-20261204`, every plant caught; round 2, `defcheck-pinn2-20261204`, was a delta read of
  `Ingress.md` A14, and not of this file), and it is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). This
  parenthesis: written 2026-12-04, after pin n; not read by a checker; to land in the next pin once read.)
  The question as it stood before the ruling of 2026-12-03, when F7
  was not yet a form of
  `Ingress.md`:
  F2, F4 and F5 declare no `flushPolicy`. Readings for
  F2 and F5: (a) `FlushOnLowWatermark`, "the default policy for partitioned streams"; (b) no automatic
  flush; (c) a flush after each segment. For F4: (a) `FlushOnPunctuation`; (b) none; (c) after each segment.
  No source says. The answer changes what is delivered only under `OnCompletedPolicy.None` (R9), which is
  F4's declared default.
- **A2. Under `FlushOnLowWatermark`, does a punctuation of one partition cause a flush?** The member names
  low watermarks only, and ING p.3 marks `FlushOnPunctuation` "(non-partitioned streams only)". BP p.2 says
  "Flushes by default will be initiated in response to Punctuations or Low Watermarks", and the summary in
  `XML:ToStreamable` that "punctuations force output" (model MC1). No source settles it for a partitioned
  stream.
- **A3. A punctuation or low watermark that does not advance time.** Whether it flushes follows
  `Ingress.md` A5: R3 and R5 apply to it if it is ingressed at all.
- **A4. Is the control item that causes a flush delivered by that flush? Decided by RG13, reading (a).**
  Convention RG13: the control item that causes a flush is in the batch that the flush forces out; reading
  (b) is set aside (R4, R5, R9). The question as it stood: Readings: (a) yes: the item is
  put into the batch, and the flush then forces that batch out; (b) no: the flush goes first, and the item
  waits in the next batch for a later flush, a full batch or completion. INT p.5 says that punctuations and
  low watermarks are "inlined into the databatch", and INT p.4 that a batch is handed on when it "is full,
  or a control event (punctuation) is received"; neither orders the item against the flush. The answer
  changes what is delivered only under `OnCompletedPolicy.None` (R9). No source says.

## Source differences

- **D1.** `XML:FlushOnLowWatermark` says "ingressed"; ING p.3 says "ingressed or generated". The entry does
  not deny the generated case, so ING says more and the two do not disagree; R5 follows ING. With R7 nothing
  periodic generates a low watermark, so the generated case shows only at completion
  (`OnCompletedPolicy.md` A1; convention RG22, as in R5).
- **D2.** `XML:FlushOnPunctuation` says "This is the default policy." without limit; ING p.3 limits it to
  streams that are not partitioned. R3 follows ING and the declared defaults.
- **D3.** Model MC1: whether a punctuation always forces output. Under R3 the two sides agree.
- **D4.** Kinds of message. TRILL14 p.4: "We support two kinds of messages: data-batch and punctuation. A
  data-batch is simply a variable-sized batch of events, whereas a punctuation is a control message that
  forces Trill to produce output, terminating batches if necessary." INT p.5 lists three kinds, DataBatch,
  Flush and Completed, with punctuations and low watermarks "inlined into the databatch". So TRILL14 gives
  one message the work that INT divides between a punctuation inside the batch and a Flush message. R1 and
  R2 follow INT p.5, and with it ING p.3, where the flush depends on the policy (model MC1).
- **D5.** A punctuation in a partitioned stream. BP p.2: "Flushes by default will be initiated in response
  to Punctuations or Low Watermarks"; and the summaries of the partitioned `ToStreamable` overloads, F2's
  among them, say "Since punctuations force output, this exposes a throughput/latency tradeoff." ING p.3
  marks `FlushOnPunctuation` "(non-partitioned streams only)" and gives partitioned streams the default
  `FlushOnLowWatermark`, whose wording names low watermarks only. No source reconciles them, and no rule
  here takes a side: R3 is for a stream that is not partitioned, R5 speaks of low watermarks, and the open
  point is A2.

## Sources consulted

- ING p.3-4. INT p.2, p.4, p.5, p.16. QWG p.27-29. BP p.1-2. TRILL14 p.4.
- XML: `FlushPolicy`, `PartitionedFlushPolicy`, `None`, `FlushOnPunctuation`, `FlushOnLowWatermark`,
  `FlushOnBatchBoundary`, `PeriodicPunctuationPolicy`, `PeriodicLowWatermarkPolicy`, `Time`, `Flush`,
  `DataBatchSize`, `ToStreamable`, `RegisterInput`, `ToAtemporalStreamable`, `ToAtemporalArrayStreamable`,
  `ToPartitionedArrayStreamable`.
- `_temporal-model.md`, `RULINGS.md`, `Ingress.md`, `Cache.md`, `OnCompletedPolicy.md`,
  `TimelinePolicy.md`. (`Cache.md`, `OnCompletedPolicy.md` and `TimelinePolicy.md` added by the
  advisor's adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file
  cites them. The opening's "Builds on" list is left as it is.)
