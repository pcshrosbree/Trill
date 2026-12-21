# Ingress

Builds on `_temporal-model.md` (`M6` and the like are its statements) and on `TimelinePolicy.md`,
`OnCompletedPolicy.md` and `FlushPolicy.md`. `(inferred from ...)` marks a rule that the cited text implies
but does not state. The model leaves partitioned streams and low watermarks out; this file says what the
sources give for them.

Terms used in these four files (definitions, not sourced rules). A *supplied item* is one value the input
observable hands over or, for a segment, one element the segment delimits. A *control item* is a punctuation
or a low watermark. An item is *delivered* when it is an element of the stream that the query after ingress
receives. An egress placed directly on that stream shows those elements: by default it "passes events
through unmodified" [XML:ToStreamEventObservable].

## Signature

From `XML:ToStreamable`, `XML:RegisterInput`, `XML:ToAtemporalStreamable`, `XML:ToAtemporalArrayStreamable`,
`XML:RegisterAtemporalArrayInput` and `XML:ToPartitionedArrayStreamable`:

```csharp
// F1
IObservableIngressStreamable<TPayload> ToStreamable<TPayload>(
    this IObservable<StreamEvent<TPayload>> streamEvents, DisorderPolicy disorderPolicy = null,
    FlushPolicy flushPolicy = FlushPolicy.FlushOnPunctuation,
    PeriodicPunctuationPolicy periodicPunctuationPolicy = null,
    OnCompletedPolicy onCompletedPolicy = OnCompletedPolicy.EndOfStream)
// F2
IPartitionedIngressStreamable<TPartitionKey, TPayload> ToStreamable<TPartitionKey, TPayload>(
    this IObservable<ArraySegment<PartitionedStreamEvent<TPartitionKey, TPayload>>> streamEvents,
    OnCompletedPolicy onCompletedPolicy = OnCompletedPolicy.EndOfStream)
// F2 again: RegisterInput(this QueryContainer container, <the same>, string identifier = null)
// F3
IIngressStreamable<Empty, TPayload> ToAtemporalStreamable<TPayload>(
    this IObservable<TPayload> data, TimelinePolicy timelinePolicy = null,
    FlushPolicy flushPolicy = FlushPolicy.FlushOnPunctuation,
    PeriodicPunctuationPolicy periodicPunctuationPolicy = null,
    OnCompletedPolicy onCompletedPolicy = OnCompletedPolicy.EndOfStream)
// F4
IIngressStreamable<Empty, TPayload> ToAtemporalArrayStreamable<TPayload>(
    this IObservable<ArraySegment<TPayload>> data, TimelinePolicy timelinePolicy = null,
    OnCompletedPolicy onCompletedPolicy = OnCompletedPolicy.None)
// F4 again: RegisterAtemporalArrayInput(this QueryContainer container, <the same>, string identifier = null)
// F5, with and without endEdgeExtractor
IPartitionedIngressStreamable<TPartitionKey, TPayload> ToPartitionedArrayStreamable<TPartitionKey, TPayload>(
    this IObservable<ArraySegment<TPayload>> streamEvents,
    Expression<Func<TPayload, TPartitionKey>> partitionExtractor,
    Expression<Func<TPayload, long>> startEdgeExtractor,
    [Expression<Func<TPayload, long>> endEdgeExtractor,]
    OnCompletedPolicy onCompletedPolicy = OnCompletedPolicy.EndOfStream)
// F6
IPartitionedIngressStreamable<TPartitionKey, TPayload> ToStreamable<TPartitionKey, TPayload>(
    this IObservable<PartitionedStreamEvent<TPartitionKey, TPayload>> streamEvents,
    DisorderPolicy disorderPolicy = null,
    PartitionedFlushPolicy flushPolicy = PartitionedFlushPolicy.FlushOnLowWatermark,
    PeriodicPunctuationPolicy periodicPunctuationPolicy = null,
    PeriodicLowWatermarkPolicy periodicLowWatermarkPolicy = null,
    OnCompletedPolicy onCompletedPolicy = OnCompletedPolicy.EndOfStream)
// F6 again: RegisterInput(this QueryContainer container, <the same>, string identifier = null)
// F7
IObservableIngressStreamable<TPayload> ToStreamable<TPayload>(
    this IObservable<ArraySegment<StreamEvent<TPayload>>> streamEvents,
    OnCompletedPolicy onCompletedPolicy = OnCompletedPolicy.EndOfStream)
// F7 again: RegisterInput(this QueryContainer container, <the same>, string identifier = null)
```

F1 is defined here with every optional argument omitted. So is F6 (R20). F7 declares one optional argument
besides `identifier`, `onCompletedPolicy`, and no disorder, flush or punctuation policy; its two methods are
one form (R21).

## Parameters

- `streamEvents` (F1, F2, F6, F7): "A sequence of stream events created by the client." F5's parameter carries the
  same sentence, though its elements are data values. `data` (F3, F4): "A sequence of data elements created
  by the client."
- `partitionExtractor`: "An expresion that describes how to interpret the partition identifier for each data
  value." `startEdgeExtractor`: the same sentence with "the start time". `endEdgeExtractor`: with "the end
  time", and "Return StreamEvent.InfinitySyncTime to indicate an event with no end time."
  [XML:ToPartitionedArrayStreamable]
- `timelinePolicy`: `TimelinePolicy.md`. `onCompletedPolicy`: `OnCompletedPolicy.md`. `flushPolicy`,
  `periodicPunctuationPolicy`: `FlushPolicy.md`. `disorderPolicy`: "How to handle events that are not in time
  order."; omitted here (R7).
- `periodicLowWatermarkPolicy` (F6 only): "Whether to add periodic low watermarks to the resulting stream."
  `FlushPolicy.md` R7. In F6 `flushPolicy` is a `PartitionedFlushPolicy`, declared
  `= PartitionedFlushPolicy.FlushOnLowWatermark` (`FlushPolicy.md` R5). [XML:ToStreamable; XML:RegisterInput]
- `identifier`: "If provided, a unique name to identify to point of ingress in the query." The sources give
  it no effect on events. [XML:RegisterInput]

Preconditions on the lambdas a query passes to F5 (`partitionExtractor`, `startEdgeExtractor`,
`endEdgeExtractor`): `RULINGS.md` RG39, RG40 (ruled by the owner, 2026-12-04). A pointer, not a restatement: the
wording is there.

## Conventions (decided by the owner)

Seven, entered in `RULINGS.md` and stated here as rules; an eighth, RG38 as extended to F7, is entered below as a
pointer to where its wording lives. RG20's extension to F7 (added by ruling of 2026-12-04) is entered below as a
pointer too; it is a part of RG20, which is one of the seven, and adds none to the count. Convention RG10: the
elements of a segment are taken
from `Offset` up to `Offset + Count - 1`, in increasing index order (R3; A8). Convention RG11: in F2, each
supplied low watermark, and each supplied punctuation of a partition, that advances time is delivered once,
as itself, at the timestamp supplied (R10, R11, R13; A9, A10). Convention RG17: RG11's rule holds for F6 as
for F2 (R10, R11, R13; A13). Convention RG14: in F3 and F4, each supplied payload becomes exactly one data
event, a start edge `[t, ∞)` whose start time `t` is the time the timeline policy gives the payload (R5; A1).
Convention RG19: in F2 and F6, a low watermark is delivered after every data event, of any partition, with an
earlier sync time (R11). Convention RG20: on F2 and F5, no control item is delivered other than completion's and
those supplied (R13; A4); by its extension (added by ruling of 2026-12-04) the same holds on F7, a part labelled
"ruled, not checked" (R13, R21; A4). Convention RG21: in F2 and F6, delivered low watermarks do not decrease (R11).
All seven are the owner's conventions; no source
states them. Binding from elsewhere: `RULINGS.md` RG1, RG2, RG5 and RG6 (model C1 to C3), convention RG12
(`TimelinePolicy.md` A7), convention RG13 (`FlushPolicy.md` A4), convention RG15 (`TimelinePolicy.md`
A1; RG16, on A6, was withdrawn on 2026-11-27), convention RG22 (`OnCompletedPolicy.md` A1: what the delivered
output shows at completion under `EndOfStream` on F2, F5 and F6; R13), `RULINGS.md` RG23, which is DERIVED and
is not a convention (in the delivered stream the sync times of its items, data events and punctuations, are
non-decreasing in delivered order, on F2, F5 and F6 within each partition; low watermarks are not covered; R6,
R10, A3), and
the owner's five decisions of 2026-11-25, by his labels, word for word: (1) "Declared default, None
(Recommended)"; (2) "Accept the narrowing (Recommended)"; (3) "Yes, cite .NET's docs (Recommended)"; (4)
"Yes, a Step 5c convention (Recommended)"; (5) "Control yes, form no (Recommended)". Decision 5 means that in
ingress scenarios the delivered punctuations and low watermarks are checked (required, allowed, forbidden),
and that event form stays informational. It says what the verdict checks. It is not a source for which
control items are delivered, with which timestamps, or how many: the rules below take that from the sources,
from conventions RG11, RG17, RG19, RG20 and RG21 where they decide what the sources leave open (A9, A10, A13;
for RG19, where a delivered low watermark stands against data events with earlier sync times, R11; for RG20,
A4 for F2 and F5 and, by its extension, for F7; for RG21, how delivered low watermarks stand among themselves,
R11), or leave it open (A5).

- **Convention RG14. An atemporal payload becomes one start edge (A1).** In F3 and F4 each supplied payload
  becomes exactly one data event: a start edge whose start time is the time `t` that the timeline policy
  gives the payload, so its lifetime is `[t, ∞)`. Decided by the owner, 2026-11-26 (answer recorded 15:00), by
  his label: "Start edge [t, ∞) (Recommended)"; the option read "One event per payload, alive from its time
  on." No source settles it: `XML:TimelinePolicy` gives a payload a time and nothing else ("a monotonically
  increasing temporal component"), and no entry of F3 or F4 says how many events a payload gives or when
  they end. What supports it (a ground for the choice, not a source for the rule): TRILL14 p.7 says that a
  constant duration of ∞ "indicates a start-edge-only stream". Set aside: A1's reading (ii), another number
  of events; reading (b), a point event `[t, t + 1)`; reading (c), an interval of another length. A
  comparison against this convention is a consistency check, not a check against a source.
  [`RULINGS.md` RG14]
- **Convention RG38, as extended to F7. Which flush policy F7 applies (`FlushPolicy.md` A1): reading (a).** A
  pointer, not a restatement: the wording is in `RULINGS.md` RG38 (Decides, item 7), and it stays there; the
  readings are in `FlushPolicy.md` A1. Ruled by the owner, 2026-12-04 (answer recorded ~10:32, the first of three
  questions), as a CONVENTION, and as an extension of RG38 "added by ruling of 2026-12-04". Its part for F7 is
  labelled "ruled, not checked" (RG38, Decides, item 8). Entered here by item 3 of that answer. [`RULINGS.md`
  RG38]
- **Convention RG20, as extended to F7. Control items that F7 adds unasked (A4): reading (a).** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG20 (Overrides, the passage added by ruling of 2026-12-04), and it
  stays there; the readings are in A4. Ruled by the owner, 2026-12-04 (~13:56, ruling A), as a CONVENTION, and as an
  extension of RG20 "added by ruling of 2026-12-04". Its part for F7 is labelled "ruled, not checked" until an F7
  scenario checks it. A difference against it is reported "against CONVENTION", with its pattern, and comes to
  the owner before it counts. Entered here by that ruling, which asks for the pointer in this section. (This
  entry: written 2026-12-04, after pin m; not read by a checker; to land in the next pin once read.)
  (Added 2026-12-04, after pin n: what the parenthesis before this one says of a checker is superseded; it was
  true when it was written. Both checkers read this entry, as it then stood, in the planted read for pin n, round
  1 (`defcheck-pinn-20261204`, every plant caught), and it is pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). The read was of
  the text and exercised no scenario: the label "ruled, not checked" stands as before. This parenthesis: written
  2026-12-04, after pin n; not read by a checker; to land in the next pin once read.)
  What "those supplied" means on F7 is in `RULINGS.md` RG20 as well (the passages added by ruling of 2026-12-04
  ~14:48, item 3), and in A14. (This sentence: written 2026-12-04, after pin n; not read by a checker; to land in
  the next pin once read.)
  [`RULINGS.md` RG20]

## Rules

- **R1.** Each form yields a stream: a sequence of stream events in which "each stream event is either a data
  value (tagged with timestamps) or else a punctuation". A partitioned stream (F2, F5, F6) may also hold low
  watermarks: "Punctuations and LowWatermarks are inlined into the databatch using sentinel OtherTime
  values." [ING p.1; INT p.5; XML:CreateLowWatermark]
- **R2.** (F1, F2, F6, F7.) Each supplied data event (interval, start edge or end edge) is one data event of the
  stream, with the same payload, the same lifetime and, in F2 and F6, its partition key. Ingress adds no data event
  and, for input in order, drops none. (inferred from "Converts a sequence of StreamEvents to an IStreamable"
  and from QWG p.5: "Streamables contain only StreamEvents", and, of input in order, "nothing is dropped".
  For F6 the inference is the same one: its summary, like F2's, is "Converts a sequence of
  PartitionedStreamEvents to an IStreamable", and the key of a `PartitionedStreamEvent` is "The partition
  key value to which this event belongs." QWG p.5 speaks of a stream that is not partitioned. What "in
  order" means for F6: A3. For F7 the inference is the same one: its summary opens with F1's sentence, word
  for word, and its stream is not partitioned; its supplied data events are the elements that its segments
  delimit (R3).)
  An item that a registered input hands over during a checkpoint is outside this rule: such data "may be
  lost" (R15). [XML:ToStreamable; XML:PartitionedStreamEvent; QWG p.5; HA p.3]
- **R3.** (F2, F4, F5, F7.) A segment supplies the elements of its array that it delimits: `Count` elements
  starting at index `Offset`. An array element outside that range is not supplied. `Count` is "the number of
  elements in the range delimited by the array segment" and `Offset` "the position of the first element in
  the range". Supply order among segments is the order in which the observable hands them over. The elements
  of one segment are taken from `Offset` up to `Offset + Count - 1`, in increasing index order (convention
  RG10, which decides A8). That order is the convention's: this source delimits a range and does not say how
  the range is read, and no Trill source says it either. For F7 the range is this source's, as for the other
  three forms. Its order is convention RG10's too: the ruling names no form, and the list of forms in RG10's
  entry is derived from which forms take segments, a step that now gives F7 as well (derived, not ruled:
  `RULINGS.md` RG10, Status). [DOTNET:ArraySegment; `RULINGS.md` RG10]
- **R4.** (F5.) Each supplied value `v` becomes one data event with partition key `partitionExtractor(v)`,
  start time `startEdgeExtractor(v)` and payload `v`. Without `endEdgeExtractor` it is a start edge
  ("start-edge only"). With it, the end time is `endEdgeExtractor(v)`: an interval when that is finite, a
  start edge when it is `InfinitySyncTime` ("intervals and start-edges only"). (That one value gives one
  event is inferred from "for each data value"; that the payload is `v`, from the result's payload type.)
  [XML:ToPartitionedArrayStreamable]
- **R5.** (F3, F4.) The timeline policy gives each supplied payload a time (`TimelinePolicy.md`). The stream
  is ungrouped (key `Empty`). Each supplied payload becomes exactly one data event: a start edge with that
  payload, whose start time is the time `t` the policy gives it and whose lifetime is `[t, ∞)` (convention
  RG14, which decides A1, readings (i) and (a)). The number and the lifetime are the convention's: no source
  states that a payload becomes exactly one event, or what its lifetime is.
  [XML:ToAtemporalStreamable; XML:ToAtemporalArrayStreamable; XML:TimelinePolicy; `RULINGS.md` RG14]
- **R6.** The stream presents its events in non-decreasing sync time: "Trill constrains data to be ingested
  and processed in non-decreasing SyncTime order." So, for input in order, data events of different sync times
  keep their supply order (inferred from that sentence and R2). Items of equal sync time: A2. A partitioned stream: A3.
  Delivered punctuations stand in the same order, each at its timestamp, and on a partitioned stream that order
  holds within each partition (`RULINGS.md` RG23, DERIVED; ruling of 2026-12-02). RG23 does not cover low
  watermarks (R11), and it is a condition on the delivered stream, not on the supplied sequence.
  [INT p.2; QWG p.23; model M6; `RULINGS.md` RG23]
- **R7.** F2 and F5 throw on disorder: "Throws an exception if an out-of-order stream event is encountered."
  So does F1 with `disorderPolicy` omitted (inferred: the declared default is `null`, and ING p.2 says of
  Throw "This is the default."). With the policy omitted F1 does not reorder either: every disorder policy
  takes an optional `reorderLatency`, and "The default value is 0, which produces the exact behavior
  described above" (inferred for an omitted policy, as for Throw). After a punctuation at `T`, "any data
  which follows the punctuation but has a sync time earlier than the punctuation" is out of order; a data
  event at `T` itself is not ("a punctuation is received, followed by an interval event with the same sync
  time").
  F6 with `disorderPolicy` omitted throws on disorder, and does not reorder, as F1 does. (inferred as for
  F1: F6's entry has F1's sentence, "Throws an exception if the `<paramref name="disorderPolicy"/>` is to
  throw and an out-of-order stream event is encountered.", and declares the same default, `null`. ING p.2
  says "This is the default." of `Throw`, as an option "on the ToStreamable method"; it names no overload,
  and its example is of F1.) What is out of order in F6: A3, and after a low watermark R11.
  F7 throws on disorder, as F2 and F5 do: its two entries carry their sentence, word for word. It declares no
  disorder policy, so none can be given, and it cannot be given a reorder latency (R21). Its stream is not
  partitioned, so A3 does not arise for it.
  [XML:ToStreamable; XML:RegisterInput; XML:ToPartitionedArrayStreamable; ING p.2; QWG p.24, p.27, p.28]
- **R8.** F1, F2, F5, F6 and F7 throw on a null payload: "Also, an exception is thrown if any payload is null."
  The entries for F3 and F4 do not carry that sentence (A6). [XML:ToStreamable; XML:RegisterInput;
  XML:ToPartitionedArrayStreamable; model M31]
- **R9.** A control item is never delivered as a data event, and a data event never as a control item. A
  punctuation is "a new type of non-data event"; data is "start edge, end edge, or interval"; a low watermark
  is a separate "Low watermark event kind". A control item is in no snapshot. (For low watermarks, inferred
  from the list in `XML:IsData`.) [QWG p.27; XML:IsData; XML:LowWatermark; model M16]
- **R10.** (F1, F2, F6.) In F1, a supplied punctuation at `T` that advances time (one that does not: A5) must be
  delivered as a punctuation at `T`, after every data event of earlier sync time. (inferred from the general
  wording and one worked example, which is of F1; no source states it as a rule: punctuations "simply show
  up in the sequence of input"; R1; in QWG's reordering example the released events are "followed by the
  punctuation at 100", and the last ones "followed by the punctuation at infinity"; HA p.4 filters an output
  with `output1.Where(e => e.IsData)`.) Its place among items of sync time `T`: A2. In F2 the sources say
  what a punctuation applies to, and no more: "punctuations apply to a specific partition in the stream,
  indicated by the key in the punctuation event", and a punctuation moves time forward "for a partitioned
  stream, a specific stream partition". None shows a partition's punctuation delivered, and the worked
  example is of a stream that is not partitioned. So for F2 the sources require no delivery. Convention RG11
  does (it decides A10, reading (a)): in F2 each supplied punctuation of a partition that advances time must
  be delivered once, as itself, at the timestamp supplied, after every data event of that partition with an
  earlier sync time (RG11/RG17, added by ruling of 2026-12-02; this ordering clause follows from RG23, and the
  item-for-item delivery stays the convention: `RULINGS.md` RG11, Basis of the added clause). One that does not
  advance time: A5. Its order
  against the data of other partitions: A3.
  In F6 a supplied punctuation is a punctuation of a partition as in F2 (it is a `PartitionedStreamEvent`,
  created with a key: "The partition to which the event belongs"), and the sources say of it what they say
  for F2 and no more. So for F6 too the sources require no delivery. Convention RG17 extends RG11 to F6 (it
  decides A13, reading (a)): in F6, as in F2, each supplied punctuation of a partition that advances time must
  be delivered once, as itself, at the timestamp supplied, after every data event of that partition with an
  earlier sync time (RG11/RG17, added by ruling of 2026-12-02; the ordering clause as for F2: `RULINGS.md` RG17,
  Basis of the added clause). One that does not advance time: A5. Its order
  against the data of other partitions: A3.
  Where delivered punctuations stand among themselves and among the data events is also given by `RULINGS.md`
  RG23 (DERIVED; ruling of 2026-12-02), for every delivered punctuation, supplied or generated: in the delivered
  stream the sync times of its items (data events and punctuations) are non-decreasing in delivered order, in F2
  and F6 within each partition. Equal sync times it leaves UNSPECIFIED (A2), and the order across partitions it
  does not decide (A3). It is a condition on the delivered stream and not on the supplied sequence: a supplied
  punctuation that does not advance time stays A5.
  [QWG p.27, p.24-25; ING p.1, p.4; HA p.4; INT p.16; XML:CreatePunctuation; `RULINGS.md` RG11, RG17, RG23]
- **R11.** (F2, F6.) After a supplied low watermark at `T`, a data event of any partition with sync time earlier
  than `T` is out of order (R7). "Low Watermarks set a lower bound on all partitions in the stream, and any
  event ingressed before that lower bound will be considered out of order. This informs downstream
  operators, and the query consumer, of a global minimum time". The sources say that the consumer is
  informed of the bound. They do not say that each supplied low watermark is delivered as its own low
  watermark at `T`. For F2, convention RG11 does (it decides A9, reading (a)): each supplied low watermark that
  advances time must be delivered once, as itself, at the timestamp supplied. One that does not advance
  time: A5.
  The bound holds for F6 as for F2: INT's sentence begins "For partitioned streams" and names no form.
  (That F6 throws on such an event when `disorderPolicy` is omitted is inferred: R7.) For F6, convention
  RG17 extends RG11 (it decides A13, reading (a)): each supplied low watermark that advances time must be
  delivered once, as itself, at the timestamp supplied. One that does not advance time: A5. The flush agrees
  with it: F6 declares `PartitionedFlushPolicy.FlushOnLowWatermark`, so with `flushPolicy` omitted a low
  watermark that is ingressed sends a flush through the query (`FlushPolicy.md` R5), and by convention RG13
  the control item that causes a flush is in the batch that the flush forces out. (That this flush is what
  delivers it is inferred from `FlushPolicy.md` R5 and convention RG13, taking a supplied low watermark that
  advances time to be one that is ingressed; RG17 does not rest on it.)
  By convention RG19, in F2 and F6 a low watermark is delivered after every data event, of any partition, with
  an earlier sync time; its order against a data event with the same sync time is UNSPECIFIED (no source states
  it; ruling of 2026-12-02). UNSPECIFIED means that RG19 does not decide that order, and any other rule that
  does still stands: where another rule orders items of equal sync time (RG10, A2), that rule stands (ruling of
  2026-12-02, answers recorded 17:42).
  By convention RG21, in F2 and F6 delivered low watermarks do not decrease: none is at a timestamp earlier than
  that of a low watermark delivered before it; an equal timestamp is allowed (no source states it for low
  watermarks; ruling of 2026-12-02).
  [INT p.16; ING p.4; XML:CreateLowWatermark; XML:ToStreamable; `RULINGS.md` RG11, RG13, RG17, RG19, RG21]
- **R12.** When the input completes, `OnCompletedPolicy.md` says which control items are generated. Under
  `EndOfStream` and `Flush` every data event of the stream is delivered, once. Under `None`, R2, R4, R10 and
  R11 bind only items delivered before the halt (`OnCompletedPolicy.md` R9, R10), with one exception: the
  check for disorder. R7 and the bound of R11 act when an item is ingressed, not when it is delivered: "any
  event ingressed before that lower bound will be considered out of order" (R19). So after a supplied low
  watermark at `T`, a supplied data event with an earlier sync time is out of order even if neither item has
  been delivered when the input completes. Of R11, only the delivery of the low watermark itself (convention
  RG11; A9; for F6, convention RG17; A13) waits on delivery before the halt. (the exception is inferred from "ingressed" and from the passages of
  R19.) [INT p.16; QWG p.23]
- **R13.** No control item other than those of the table below may be delivered. The table's last column
  names what the sources leave open: this rule neither requires nor forbids a control item whose delivery
  turns on a question named there. For F1 and F3 the prohibition rests on
  the omitted `periodicPunctuationPolicy` being `None`: "Don't inject any punctuations." (`FlushPolicy.md`
  R6). For F6 it rests on both of its omitted periodic policies being `None`: that sentence, and "Don't
  inject any low watermarks." (`FlushPolicy.md` R6, R7; that an omitted policy is `None` is inferred
  there.) F2, F4 and F5 declare no punctuation or low watermark policy. For F2 and F5, convention RG20 decides
  A4, reading (a): no control item is delivered other than completion's and those supplied. For F4, A4 stays
  open, except under `WallClock` (convention RG12). F7 declares no punctuation policy either. For F7, convention
  RG20 as extended to it (added by ruling of 2026-12-04) decides A4, reading (a): no control item is delivered
  other than completion's and those supplied; that part of the convention is labelled "ruled, not checked".
  Whether a punctuation supplied to F7 is delivered is A14, which the owner's ruling of 2026-12-04 keeps open.
  What "those supplied" means on F7, where a punctuation is delivered at another timestamp or more than once, is
  ruled (added by ruling of 2026-12-04, ~14:48, item 3): A14, its last paragraph; `RULINGS.md` RG20.
  For F2, F5 and F6, at completion under `EndOfStream`,
  convention RG22 decides `OnCompletedPolicy.md` A1 this far: the delivered output shows time at infinity for
  every partition that has appeared, by at least one low watermark, or by a punctuation for each such partition,
  or by both; once at least one partition has appeared, no item at all does not satisfy it. Which of the three
  is UNSPECIFIED: the table requires that one of them be delivered, and neither requires nor forbids the items of
  any one of them. A partition has appeared when the delivered output contains a data event with its key; a key
  seen only in a punctuation, or only in data events that ingress did not deliver, has not appeared. A supplied
  low watermark at `InfinitySyncTime`, or a supplied punctuation there for the
  partition it names, counts, and completion need then add nothing further; where it advances time it is still
  delivered once, as itself (R10, R11; conventions RG11, RG17), and where it does not, as a second low watermark
  at `InfinitySyncTime` does not, it stays A5. Extra completion items at `InfinitySyncTime` are allowed, also
  for a partition that has not appeared, for which none is required. Where no partition has appeared,
  nothing is required, and a completion item may still be delivered (`OnCompletedPolicy.md` R5).
  An entry of the table holds as far
  as the rule it names holds; where that rule is inferred or conditional, so is the entry. Under
  `OnCompletedPolicy.None` a "must" binds only an item delivered before the halt (R12;
  `OnCompletedPolicy.md` R9, R10).
  [XML:None; ING p.4; `RULINGS.md` RG20, RG22]

  | form | must be delivered | may be delivered | open |
  |---|---|---|---|
  | F1 | each supplied punctuation that advances time (R10); at completion, under `EndOfStream` as `OnCompletedPolicy.md` R4, under `Flush` as its R8 | none | A5; at completion, `OnCompletedPolicy.md` A3, A4, A6, A8 |
  | F2 | none that the sources settle; by convention RG11, each supplied punctuation of a partition that advances time (R10) and each supplied low watermark that advances time (R11); by convention RG22, at completion under `EndOfStream`, once at least one partition has appeared (the delivered output contains a data event with its key), time at infinity shown for every partition that has appeared, in at least one of its three forms (`OnCompletedPolicy.md` R5) | none; no item besides completion's and those supplied (convention RG20, which decides A4 for F2 and F5); at completion under `EndOfStream`, completion items at `InfinitySyncTime` beyond those RG22 requires, also for a partition that has not appeared and where none has (convention RG22) | A5; at completion, under `EndOfStream` which of convention RG22's three forms is delivered (UNSPECIFIED; `OnCompletedPolicy.md` A1), under `Flush` `OnCompletedPolicy.md` A2 |
  | F3 | at completion, as F1; each `WallClock` punctuation that `TimelinePolicy.md` R6 requires to be created, delivered as that rule says: under completion by `Flush` or `EndOfStream`, and under `None` only if delivered before the halt | none; a scenario that cannot tell from its input whether R6's condition was met requires no such punctuation and forbids none: one or several may be delivered (its R6; how many when several intervals have passed, its A5) | `TimelinePolicy.md` A5, A6, A8, A9, A10; at completion, `OnCompletedPolicy.md` A3, A6 (a generated punctuation later than every data event), A8 |
  | F4 | at completion, as F1; none on account of completion when the policy is omitted (`None`) | none; under `WallClock` no timed punctuation, only completion's (convention RG12, which decides `TimelinePolicy.md` A7) | `TimelinePolicy.md` A8, A9; A4; at completion, `OnCompletedPolicy.md` A3, A8 |
  | F5 | none can be supplied; at completion under `EndOfStream`, as F2 (convention RG22) | none; no item besides completion's (convention RG20, which decides A4 for F2 and F5); at completion under `EndOfStream`, as F2 (convention RG22) | at completion, as F2 |
  | F6 | none that the sources settle; by convention RG17 (RG11 extended to F6), each supplied punctuation of a partition that advances time (R10) and each supplied low watermark that advances time (R11); by convention RG22, at completion under `EndOfStream`, once at least one partition has appeared (the delivered output contains a data event with its key), time at infinity shown for every partition that has appeared, in at least one of its three forms (`OnCompletedPolicy.md` R5) | none, except at completion under `EndOfStream`: completion items at `InfinitySyncTime` beyond those RG22 requires, also for a partition that has not appeared and where none has (convention RG22) | A5; at completion, under `EndOfStream` which of convention RG22's three forms is delivered (UNSPECIFIED; `OnCompletedPolicy.md` A1), under `Flush` `OnCompletedPolicy.md` A2 |
  | F7 | none that the sources settle for a supplied punctuation (A14); at completion, as F1 (`OnCompletedPolicy.md` R4 and R8 reach F7 as they reach F3 and F4: inferred there) | none; no item besides completion's and those supplied (convention RG20 as extended to F7, added by ruling of 2026-12-04, which decides A4 for F7; that part is "ruled, not checked"; what "those supplied" means on F7: A14, its last paragraph, added by ruling of 2026-12-04 ~14:48) | A14 (kept open by the owner's ruling of 2026-12-04); A5; at completion, `OnCompletedPolicy.md` A3, A4, A6, A8 |

- **R14.** Batch size and flushes change when items are delivered, not which: "batching in Trill is purely
  physical"; it "is purely physical: it affects only the physical observed latency and" not the logical
  results. The exception is `OnCompletedPolicy.None` (R12). [BP p.2; TRILL14 p.4; model M19]
- **R15.** `RegisterInput` and `RegisterAtemporalArrayInput` build the stream that the `To...` method with the
  same arguments builds. (inferred from HA p.2: the container's API is "a drop-in replacement for the calls
  to ToStreamable on data ingress", and "For every overload of the ToStreamable method, there is an identical
  overload of the RegisterInput method". HA does not name `RegisterAtemporalArrayInput`; its entry and
  `ToAtemporalArrayStreamable`'s have the same words.) Three conditions bound this. Nothing flows from a
  registered input until the container is enabled: "the query container must be explicitly enabled before
  the query begins to execute", by `container.Restore()`. That call is the same as `container.Restore(null)`:
  "Calling the method with no parameters is functionally identical to passing in null as the argument"
  (declared `Process Restore(Stream inputStream = null)`: "Start a query, with or without a previously
  checkpointed state."). This file's rules are for a container started so, with no state restored. And the
  query registers all its points of ingress
  and egress: "one should either use the Register methods on the points of data ingress and egress or on
  none of them. Mixing the two modes of operation may lead to an unknown state and operation will be
  unpredictable." And no checkpoint is being taken. The `Process` that `container.Restore()` returns "is
  the object that can be checkpointed", by `process.Checkpoint(stateStream)`, and of that call HA says:
  "The call to Checkpoint is expected to be synchronous. Any data received at the data ingress sites during
  a checkpoint may be lost." So the rules of this file that have a supplied item become an event or be
  delivered (R2, R4, R5, R10, R11, R12, and each "must" of R13) hold for an item handed over while no call
  to `Checkpoint` is in progress. Of an item handed over during one the sources say only that it "may be
  lost": these rules do not require it to be delivered, and no source says that it is dropped. The sentence
  says "data"; whether it covers a supplied control item is not said, and during a checkpoint these rules
  require neither kind. [HA p.2, p.3; XML:RegisterInput; XML:RegisterAtemporalArrayInput; XML:Restore]
- **R16.** (Precondition.) The items of one input are handed over by one thread at a time: "For a given
  input stream, you need to ingress events into Trill on a single thread. To be more precise, two threads
  should not be calling OnNext to Trill at the same instant on the same input." The rules of this file hold
  for an input supplied so; the sources give no behaviour for one that is not. "Different inputs can however
  be ingressing data in parallel without any restriction." [ING p.6]
- **R17.** (Precondition.) The rules of this file describe a query that is running, with its output
  subscribed to. Building the stream and the query does not run it: once the passthrough query is written,
  "we haven't run our query yet. In order to do this, we need to initiate the process by creating a
  subscribe call on the output Observable." A registered input needs its container enabled as well, and
  the rules do not cover an item that it hands over during a checkpoint (R15).
  HA p.3 puts the moment at which a query with no container becomes live differently (D3); which moment
  it is, and what becomes of an item handed over between the two, is A11, and this rule does not settle it.
  [QWG p.5; HA p.3]
- **R18.** (F1, F2, F5, F6, F7; the key type.) F1's stream has the key type `Empty`, as those of F3 and F4 have
  (R5): its result type is declared `IObservableIngressStreamable<TPayload> : IIngressStreamable<Empty, TPayload>`.
  F7's result type is declared the same, so its stream has the key type `Empty` too.
  The stream of F2, F5 and F6 has the key type `PartitionKey<TPartitionKey>`: their result type is declared
  `IPartitionedIngressStreamable<TPartitionKey, TPayload> : IIngressStreamable<PartitionKey<TPartitionKey>,
  TPayload>`, where `PartitionKey<T>` is "The type that is used to hold the key introduced by a partitioned
  input." and the `TKey` of `IIngressStreamable<TKey, TPayload>` is "The type of the key in the stream."
  (That the partition key of an event (R2, R4) is the value this key holds is inferred from the first of
  those sentences.) [XML:IObservableIngressStreamable; XML:IPartitionedIngressStreamable; XML:PartitionKey;
  XML:IIngressStreamable]
- **R19.** (F1, F2, F5, F6, F7; where disorder is judged.) Disorder is judged when an item is ingressed, and the
  throw of R7 is raised on the thread that tries to ingress it: "In Trill, all data disorder is removed when
  data is ingressed into Trill", and with the policy set to throw "the query will throw on the thread which
  tries to ingress the data". (QWG says this of F1 with `DisorderPolicy.Throw()` given. For F1 with the
  policy omitted, and for F2, F5, F6 and F7, it is inferred, as R7 is.) Which exception is thrown: D1. [QWG p.23]
- **R20.** (F6; what its omitted arguments are, and which rules reach it.) F6 is the partitioned
  `ToStreamable` over single events: its input hands over one `PartitionedStreamEvent<TPartitionKey,
  TPayload>` at a time, where F2's hands over segments of them. Its declaration gives four policies that
  F2 does not declare, and this file defines F6 with each omitted. An omitted `disorderPolicy` throws
  (R7, inferred). An omitted `flushPolicy` is `PartitionedFlushPolicy.FlushOnLowWatermark`, the declared
  default (`FlushPolicy.md` R5); F6 is thus the one partitioned form of this file that declares its flush
  policy (`FlushPolicy.md` A1 is about the array forms). An omitted `periodicPunctuationPolicy` and an omitted
  `periodicLowWatermarkPolicy` are `None` (`FlushPolicy.md` R6, R7, inferred there). An omitted
  `onCompletedPolicy` is `EndOfStream`, the declared default (`OnCompletedPolicy.md` R2). Of the rules
  above: R1, R2, R6 to R19 hold for F6 as they say, R10 and R11 with the delivery of its supplied control
  items by convention RG17 (A13); R3 does not apply (F6 takes no segment), nor R4
  (it takes stream events, not data values with extractors), nor R5 (it is not atemporal). ING p.4 has one
  example with F6's policy types: it builds an observable with
  `PartitionedStreamEvent.CreateStart<T>(key, StreamEvent.MinSyncTime, t)` and calls `ToStreamable` with
  `DisorderPolicy.Adjust()`, `PartitionedFlushPolicy.FlushOnLowWatermark`, `PeriodicPunctuationPolicy.None()`
  and `PeriodicLowWatermarkPolicy.Time(100, 10)`. It gives two values that this file leaves out, and it
  says nothing of what is delivered. (The call in the example is written on `observableOfStreamEvent`, not
  on the partitioned observable built just before it.)
  [XML:ToStreamable; XML:RegisterInput; XML:PartitionedStreamEvent; ING p.4]
- **R21.** (F7; what it declares, whether its two methods are one form, and which rules reach it.) F7 is
  `ToStreamable` over segments of stream events on a stream that is not partitioned: its input hands over one
  `ArraySegment<StreamEvent<TPayload>>` at a time, where F1's hands over one `StreamEvent<TPayload>` at a time.
  `ToStreamable` and `RegisterInput` are one form here, as they are in F2 and F6, and as the two methods of F4
  are: R15 holds for them, within its three conditions (HA's sentence is of "every overload of the ToStreamable
  method"), and the two entries have the same summary, the same exception text and the same descriptions of the
  parameters they share; `RegisterInput` adds `container` and `identifier`, as it does in F2 and F6. No source
  gives a reason to make them two forms.
  What it declares: `onCompletedPolicy`, with the default `OnCompletedPolicy.EndOfStream`, and no other policy.
  An omitted `onCompletedPolicy` is `EndOfStream` (`OnCompletedPolicy.md` R2). F7 declares no `disorderPolicy`,
  no `flushPolicy` and no `periodicPunctuationPolicy`: none can be given, so none is omitted (its summary speaks
  of two of them all the same: D2). On disorder it throws: "Throws an exception if an out-of-order stream event
  is encountered." (R7; sourced, the exception text of both entries.) It cannot be told to drop, to adjust or to
  reorder. Which flush policy it applies no source says; by convention RG38 as extended to F7 (added by ruling
  of 2026-12-04) it applies `FlushPolicy.FlushOnPunctuation`, and that part of the convention is labelled
  "ruled, not checked" (`FlushPolicy.md` R3, R4, R9, A1). Whether it adds a punctuation unasked is A4, which is
  decided for F7 by convention RG20 as extended to it (added by ruling of 2026-12-04), reading (a): on F7 no
  control item is delivered other than completion's and those supplied. That part of the convention too is
  labelled "ruled, not checked".
  Its control items. A segment's elements are `StreamEvent<TPayload>` values, and such a value can be a
  punctuation: `CreatePunctuation<TPayload>(long punctuationTime)` returns a `StreamEvent<TPayload>`. It cannot
  be a low watermark: both declarations of `CreateLowWatermark` return a `PartitionedStreamEvent<TKey,
  TPayload>`. (inferred from those declarations.) So F7 can be supplied punctuations, and no low watermark.
  Whether a supplied punctuation is delivered item for item is A14: R10 is not carried over to F7. A14 stays
  open by the owner's ruling of 2026-12-04, which is written there. What "those supplied" means on F7, in RG20's
  part for it, is ruled too (added by ruling of 2026-12-04, ~14:48, item 3), and is written in A14's last
  paragraph and in `RULINGS.md` RG20.
  Of the rules above: R1, R2, R3, R6 to R9 and R12 to R19 hold for F7 as they say, R13 with its row for F7; R4
  does not apply (F7 takes stream events, not data values with extractors), nor R5 (it is not atemporal), nor
  R11 (it takes no low watermark, and its stream is not partitioned); R10 does not name it (A14). No prose
  source names F7 or `ArraySegment`. Each rule that reaches F7 does so as that rule says: by a sentence that
  F7's entries share with the form the rule was written for (R2, R7, R8), by `DOTNET:ArraySegment` and
  convention RG10 (R3), by a declaration (R18), or by wording that names no form.
  (F7 was added on 2026-12-04, after pin l: this rule, A14, the entry "Convention RG38, as extended to F7", and
  F7's lines in the Signature, Parameters, R2, R3, R7, R8, R13 and its table, R18, R19, the Event form, the edge
  case "Punctuation only", A4, A6, A8 and D2. None of it is read by a checker; it is for pin m.)
  (Added 2026-12-04, after pin m. The last sentence of the parenthesis above is superseded; it was true when it
  was written. Both checkers read that text in the planted read for pin m, round 1 (`defcheck-pinm-20261204`,
  every plant caught; round 2, `defcheck-pinm2-20261204`, was a delta read of `Cache.md` and `RULINGS.md`, and
  not of this file), and it is pinned in pin m (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`,
  recorded at commit `eafd54a1c`). Changed since, by the fold of the owner's two rulings of 2026-12-04 ~13:56,
  on A4 for F7 and on A14: in Conventions, the opening paragraph's three passages on RG20's extension and the
  entry "Convention RG20, as extended to F7"; R13's sentences on F7 and the row F7 of its table; this rule's
  sentences on A4 and on A14, and RG20 in its list of sources; A4, its heading and its passage on F7; and A14,
  its heading and its last paragraph. Each of those passages, and this parenthesis: written 2026-12-04, after
  pin m; not read by a checker; to land in the next pin once read.)
  (Added 2026-12-04, after pin n. What the parenthesis above says of a checker is superseded; it was true when
  it was written. Both checkers read those passages in the planted read for pin n, round 1
  (`defcheck-pinn-20261204`, every plant caught). Its one real finding was in A14's paragraph on ruling B: the
  sentence on when the owner rules on A14 paraphrased him. Round 2 (`defcheck-pinn2-20261204`, every plant
  caught, no real finding) was a planted delta read of that sentence as refolded, in his words. The passages are
  pinned in pin n (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit
  `85f9a72d4`). The reads were of the text and exercised no scenario: each label "ruled, not checked" stands as
  before. Changed since, by the fold of item 3 of the owner's ruling of 2026-12-04 ~14:48, on what "those
  supplied" means in RG20's part for F7: in Conventions, the last sentence of the entry "Convention RG20, as
  extended to F7"; R13's sentence on it, and the words on it in the row F7 of its table; this rule's sentence on
  it; and A14, the paragraph added at its end. Added since as well: the parentheses on pin n's read in that
  Conventions entry, in A4 and in A14. Each of those passages, and this parenthesis: written 2026-12-04, after
  pin n; not read by a checker; to land in the next pin once read.)
  [XML:ToStreamable; XML:RegisterInput; XML:CreatePunctuation; XML:CreateLowWatermark; HA p.2;
  `OnCompletedPolicy.md`; `FlushPolicy.md`; `RULINGS.md` RG10, RG20, RG38]

## Event form

- F1, F2, F6, F7: informational (decision 5), and not settled. No source says that ingress keeps a supplied data
  event in the physical form supplied, and none says that it reshapes it. QWG p.26 says only that "interval
  events and edge events can be mixed together in Trill streams", and that consumers "must, therefore, be
  prepared to handle a combination of interval and edge events". A start edge and its end edge are one
  logical event (M5); both encodings give snapshot-equal streams (M27, RG5). [QWG p.26]
- F5: start edges only, or intervals and start edges (R4). F3, F4: start edges only, each `[t, ∞)`, by
  convention RG14 (R5; A1); no source states it.
- A punctuation carries a timestamp and, in F2 and F6, a partition key; a low watermark carries a timestamp only.
  [XML:CreatePunctuation; XML:CreateLowWatermark]

## Edge cases

- **Empty input, and completion with no data.** No data event. Control items: `OnCompletedPolicy.md`.
- **One item.** A supplied data item gives one data event (R2, R4; in F3 and F4, R5 by convention RG14; a null
  payload: R8, and in F3 and F4 A6), then completion. A supplied control item gives no data event (R9), then
  completion; whether and how it is delivered: R10, R11 and R13 (in F7, A14). (The words "A supplied data item
  gives one data event" in place of "One data event", the words "; a null payload: R8, and in F3 and F4 A6" and
  the sentence from "A supplied control item" added, at the pin after pin as by the advisor's adjudication of
  2026-12-20 12:42 under the owner's word of 2026-12-18 18:38: a sole supplied punctuation is one item, and a
  null payload is R8's, and in F3 and F4 A6's.) (The words "is R8's, and in F3 and F4 A6's" in place of
  "throws" in round 1 of the pin after pin as by the advisor's adjudication of 2026-12-20 14:51 under the
  owner's word of 2026-12-18 18:38: F3 and F4 document no exception (A6).)
- **An empty segment** (`Count` 0). It supplies nothing (R3). No source says that a segment boundary causes a
  flush or a control item (A4; `FlushPolicy.md` A1).
- **A segment with offset and count.** Only the delimited elements are supplied, in increasing index order
  (R3; convention RG10).
- **An explicit low watermark as the first item** (F2, F6). It is delivered once, as a low watermark at its
  timestamp `T` (R11; convention RG11 for F2, convention RG17 for F6). In F6 it also causes a flush, and that
  flush delivers it (R11, inferred; `FlushPolicy.md` R5; convention RG13). In both, a
  later data event with an earlier sync time is out of order, and the form throws (R7); one at exactly
  `T` is not "before that lower bound".
- **Punctuation only** (F1). The punctuations that advance time are delivered (R10; the others, A5); there
  is no data event. In F7: A14.
- **Simultaneous sync times.** A2.

## Ambiguities

- **A1. What does an atemporal payload become (F3, F4)? Decided by RG14, readings (i) and (a).** Convention
  RG14: each supplied payload becomes exactly one data event, a start edge `[t, ∞)` with the time the
  timeline policy gives it; readings (ii), (b) and (c) are set aside (R5). No source states it, and a
  comparison against it is a consistency check, not a check against a source. The question as it stood:
  Two things are open. The number of events: no
  source states that each payload gives exactly one, and the readings are (i) exactly one event; (ii) another
  number, none or several. The lifetime of each event it gives: (a) a start edge `[t, ∞)`; (b) a point
  event `[t, t + 1)`; (c) an interval of another length. `XML:TimelinePolicy` gives only a time: it
  assigns "a monotonically increasing temporal component to intrinsically atemporal data". TRILL14 p.7 says
  that a constant duration of ∞ "indicates a start-edge-only stream", common for progressive queries; it does
  not speak of these methods. Every snapshot of F3 and F4 depends on both answers; until RG14 no rule in
  these files could assume either.
- **A2. Order among items of equal sync time.** Readings: (a) supply order is kept; (b) it is not promised.
  The sources promise only that events are "sync time ordered" [XML:ToStreamEventObservable; model MA5]. This
  covers a punctuation at `T` against data events at `T`. Convention RG10 decides A8 "and through it the
  order of a segment's elements of equal sync time": increasing index. It does not decide "the order among
  items of equal sync time that come from different segments or inputs", which stays open here.
- **A3. What "in order" means for partitioned input (F2, F5, F6), and the order of the delivered stream.**
  Readings: (a) non-decreasing within each partition, with partitions interleaved freely above the latest low
  watermark; (b) non-decreasing across the whole input. For (a): a punctuation moves time forward "for a
  partitioned stream, a specific stream partition" (ING p.4), and R10, R11. For (b): INT p.2, written without
  mention of partitions. For the delivered stream, `RULINGS.md` RG23 (DERIVED; ruling of 2026-12-02) gives the
  order within each partition: the sync times of a partition's items (data events and punctuations) are
  non-decreasing in delivered order. It does not decide the order across partitions, which stays open here. It
  is not a condition on the supplied input, so what "in order" means for that input stays open here as well.
- **A4. Control items a form adds unasked (F2, F4, F5, F7). For F2 and F5: decided by RG20, reading (a). For
  F7: decided by RG20 as extended to it, reading (a) (added by ruling of 2026-12-04; "ruled, not checked").**
  Convention RG20: on F2 and F5 no control item is delivered other than completion's and those supplied;
  reading (b) is set aside (R13). No source states it, and a comparison against it is a consistency check, not
  a check against a source. By the extension of RG20 to F7 (added by ruling of 2026-12-04; decided by the owner,
  as a CONVENTION), the same holds on F7: no control item is delivered other than completion's and those
  supplied, and reading (b) is set aside for F7 too (R13, R21). The wording of the extension is in `RULINGS.md`
  RG20. Its part for F7 is labelled "ruled, not checked" until an F7 scenario checks it. No source states it, and
  a difference against it is reported "against CONVENTION", with its pattern, and comes to the owner before it
  counts. Not decided by the extension: F4, which stays as it is (under `WallClock` convention RG12 decides it,
  and otherwise the question stays open for F4); and whether a punctuation supplied to F7 is delivered, which
  is A14. (The heading's words on F7 and the sentences from "By the extension" to here: written 2026-12-04,
  after pin m; not read by a checker; to land in the next pin once read.)
  (Added 2026-12-04, after pin n: what the parenthesis before this one says of a checker is superseded; it was
  true when it was written. Both checkers read the heading's words on F7 and those sentences in the planted read
  for pin n, round 1 (`defcheck-pinn-20261204`, every plant caught), and they are pinned in pin n
  (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit `85f9a72d4`). The read was of
  the text and exercised no scenario: the label "ruled, not checked" stands as before. This parenthesis: written
  2026-12-04, after pin n; not read by a checker; to land in the next pin once read.)
  The question as it stood, with its
  sentences on F7 as they were written on 2026-12-04, before that ruling: Readings: (a) none besides
  completion's; (b) some
  (UNSOURCED: no source gives any such item). The summaries of
  F2 and F5 speak of "The punctuation policy", but these forms declare none. No source says. For F4 under
  `WallClock` convention RG12 decides it: no punctuation but completion's (`TimelinePolicy.md` A7); for F4
  otherwise the question stays open, RG20 naming F2 and F5 only. F6 is
  not part of this question: it declares both periodic policies, and R13 rests on their being `None` when
  omitted. F7 is part of it (added 2026-12-04): it declares no punctuation policy, and its summary speaks of
  "The punctuation policy" as those of F2 and F5 do. RG20 names F2 and F5 and does not reach F7, so for F7 the
  question is open, between readings (a) and (b) as they stood; whether RG20 is to cover F7 is the owner's to
  say.
- **A5. A supplied control item that does not advance time**: a punctuation at or before an earlier
  punctuation or sync time, or a low watermark not above an earlier one. Readings: delivered as supplied;
  dropped; out of order (R7). For a supplied low watermark below one already delivered, "delivered as
  supplied" is excluded as a consequence of convention RG21 (derived, not ruled: `RULINGS.md` RG21). For a
  supplied punctuation whose timestamp is below the sync time of an item (a data event or a punctuation) already
  delivered, in F2 and F6 an item of its partition, "delivered as supplied" is excluded as a consequence of
  `RULINGS.md` RG23 (derived, not ruled). The step: delivered at its timestamp after that item, it would make the
  sync times of the delivered stream decrease (in F2 and F6, those of its partition), and RG23 says they do not.
  A supplied punctuation that is below no such item, one at an equal sync time included, is not excluded by
  this: RG23 allows equal sync times, and all three readings stay open for it. For the excluded case the
  readings "dropped" and "out of order" both stay open, and the consequence does not choose between them. QWG
  p.27 speaks only of "data which follows the punctuation".
- **A6. A null payload in F3 and F4, and a segment with no array in F2, F4, F5 and F7.** The entries for F3
  and F4 document no exception. Those for F2, F5 and F7 document one for disorder and one for a null payload
  (R7, R8), and none for a segment with no array; `DOTNET:ArraySegment` (the admitted excerpt) does not speak of
  such a segment. No source says what any of these forms does with one.
- **A7. An end time at or before the start time from `endEdgeExtractor`.** Model MA6.
- **A8. The order in which the elements of one segment are taken (F2, F4, F5, F7): decided by RG10, reading
  (a).** Convention RG10: a segment's elements are taken from `Offset` up to `Offset + Count - 1`, in
  increasing index order; reading (b) is set aside (R3). The question as it stood: Readings: (a) by increasing
  index, from `Offset`; (b) another order, or none promised. `DOTNET:ArraySegment` delimits the range
  ("the position of the first element in the range") and does not say how Trill reads it; the entries of
  these forms say only "A sequence of data elements created by the client." or "A sequence of stream events
  created by the client." The reading decides the order of a segment's elements of equal sync time (A2) and,
  in F4, which payloads a timeline policy counts first (`TimelinePolicy.md` R3). No source says. F7 (added
  2026-12-04) takes segments too; RG10 reaches it by the step that its entry gives for the list of forms
  (derived, not ruled: R3; `RULINGS.md` RG10, Status).
- **A9. Is each supplied low watermark delivered as its own low watermark, at its timestamp (F2)? Decided
  by RG11, reading (a).** Convention RG11: each supplied low watermark that advances time is delivered once,
  as itself, at the timestamp supplied; reading (b) is set aside (R11). Not decided by it: one that does not
  advance time (A5). The question as it stood: Reading
  (a): yes, each one that advances time, once, at the `T` supplied. Reading (b): the bound reaches the
  consumer, but not item for item: low watermarks may be merged, fewer may be delivered, or one may carry
  another timestamp. INT p.16 says only that a low watermark "informs downstream operators, and the query
  consumer, of a global minimum time"; no source shows one delivered. Owner decision 5 has delivered control
  items checked; it does not say which reading holds. For a punctuation of F1 the worked example of QWG
  p.24-25 supports the like of (a), and R10 takes it as inferred; for a punctuation of F2, A10.
- **A10. Is each supplied punctuation of a partitioned stream delivered as its own punctuation (F2)?
  Decided by RG11, reading (a).** Convention RG11: each supplied punctuation of a partition that advances
  time is delivered once, as itself, at the timestamp supplied, after every data event of that partition
  with an earlier sync time (RG11/RG17, added by ruling of 2026-12-02; this ordering clause follows from RG23,
  and the item-for-item delivery stays the convention: `RULINGS.md` RG11, Basis of the added clause); reading
  (b) is set aside (R10). Not
  decided by it: one that does not advance time (A5), and the order against other partitions' data (A3).
  The question as it stood:
  Reading (a): yes, each one that advances its partition's time, once, as a punctuation of that partition
  at the `T` supplied, after every data event of that partition with an earlier sync time (its order
  against the data events of other partitions: A3). Reading (b): the partition's time advances, but not
  item for item: punctuations may be merged, fewer may be delivered, one may carry another timestamp, or
  none may be delivered as a punctuation. INT p.16 says that "punctuations apply to a specific partition in
  the stream, indicated by the key in the punctuation event", and ING p.4 that a punctuation moves time
  forward "for a partitioned stream, a specific stream partition". Both say what such a punctuation does;
  neither says that it is delivered. For (a): the general wording that punctuations "simply show up in the
  sequence of input" (QWG p.27), and the worked example of QWG p.24-25, which is of a stream that is not
  partitioned. No source shows a partition's punctuation delivered. One that does not advance time: A5.
- **A11. When does a query with no container begin to take its input?** Reading (a): when its output
  observable is subscribed to; QWG p.5 says the query has not run until "a subscribe call on the output
  Observable". INT says the like twice: "When you subscribe to an output, the Subscribe() calls propage
  through the query plan, resulting in the construction of the physical DAG of operators" (p.4), and "The
  data sources, on being subscribed to, start pushing events through the physical operators" (p.9), before
  which "no operators are generated and no query is executing" (p.8). Reading (b): when the call to
  `ToStreamEventObservable` evaluates, before any subscription; HA p.3 says that then "the query becomes
  live and data begins to flow through the stream". No source reconciles HA's sentence with the others
  (D3), and none says what becomes of an item that an input hands over after that call has evaluated and
  before the subscription.
- **A12. A null partition key, and a null extractor (F2, F5, F6).** In F2 and F6, a supplied event whose partition key
  is `null`, where `TPartitionKey` allows it. In F5, a `partitionExtractor` that returns `null`, and a
  `partitionExtractor`, `startEdgeExtractor` or `endEdgeExtractor` that is itself `null`. Readings: an
  error, at the call or when an item arrives; for a null key, a partition like any other. The entries of F2,
  F5 and F6 document an exception for disorder and for a null payload only (R7, R8). No source says.
- **A13. Are the supplied control items of F6 delivered item for item? Decided by RG17, reading (a), for
  both kinds.** Convention RG17: RG11's rule holds for F6 as for F2. Each supplied low watermark, and each
  supplied punctuation of a partition, that advances time is delivered once, as itself, at the timestamp
  supplied (a punctuation of a partition after every data event of that partition with an earlier sync
  time; RG11/RG17, added by ruling of 2026-12-02; this ordering clause follows from RG23, and the item-for-item
  delivery stays the convention: `RULINGS.md` RG17, Basis of the added clause); readings (b) are set aside (R10,
  R11, R13). Not decided
  by it: a control item that does not advance time (A5), and the order against other partitions' data (A3).
  No source states the item-for-item delivery (each such item delivered once, as itself, at the timestamp
  supplied), which is the CONVENTION, and a comparison against it is a consistency check, not a check against a
  source. That sentence does not speak of the ordering clause: the clause follows from RG23, and a comparison
  against it is a comparison against RG23.
  The question as it stood: F6 takes the
  control items that F2 takes: a punctuation of a partition and a low watermark are both `PartitionedStreamEvent` values
  [XML:CreatePunctuation; XML:CreateLowWatermark]. The sources say of them what they say for F2 (A9, A10):
  what each does, not that it is delivered. Convention RG11 decides A9 and A10, and it names F2: its title
  is "Controls on the partitioned stream-event array form", and its Definition line reads "(form F2)". Its
  ruling sentence names no form. This file reads the entry by its title and does not carry it over to F6;
  whether it is to cover F6 is the owner's to say. Readings, for a supplied punctuation of a partition
  that advances time: (a) item for item, as RG11 gives F2: delivered once, as itself, at the timestamp
  supplied, after every data event of its partition with an earlier sync time; (b) not item for item:
  punctuations may be merged, fewer may be delivered, one may carry another timestamp, or none may be
  delivered as a punctuation. For a supplied low watermark that advances time, one part is not open: with
  `flushPolicy` omitted it is delivered, by the flush it causes (R11; `FlushPolicy.md` R5; convention
  RG13). RG13 was entered for the order of a control item against its flush, and says no more than that
  the item "is in the batch that the flush forces out". So the readings that remain for a low watermark
  are: (a) it is delivered once, as a low watermark at the timestamp supplied; (b) it is delivered, but
  not so: more than once, or with another timestamp. A supplied punctuation of a partition causes no
  flush that a rule settles (`FlushPolicy.md` A2), so RG13 gives nothing for it. A control item that does
  not advance time: A5. No source says.
- **A14. Is each supplied punctuation of F7 delivered as its own punctuation, at its timestamp? Open; kept OPEN
  by the owner's ruling of 2026-12-04.** F7's
  input can hold punctuations (R21). R10 has the rule for F1: a supplied punctuation at `T` that advances time
  must be delivered as a punctuation at `T`, after every data event of earlier sync time. It is inferred there
  from wording that names no form (punctuations "simply show up in the sequence of input", QWG p.27; R1) and
  from one worked example, which is of F1's method: an observable of single stream events, given a reorder
  latency, which F7 cannot be given (QWG p.24-25). No source shows a punctuation supplied to F7, and none names
  F7. This file does not carry R10 over to F7; whether it is to hold for F7 is the owner's to say. Readings, for
  a supplied punctuation that advances time: (a) item for item, as R10 has it for F1; (b) not item for item:
  punctuations may be merged, fewer may be delivered, one may carry another timestamp, or none may be delivered
  as a punctuation.
  What the flush rules give, as a step and not as a rule of this file. By convention RG38 as extended to F7, F7
  applies `FlushOnPunctuation` (that part is "ruled, not checked"), so a punctuation that is ingressed sends a
  flush through the query (`FlushPolicy.md` R3), and by convention RG13 the control item that causes a flush is
  in the batch that the flush forces out (`FlushPolicy.md` R4). Taking a supplied punctuation that advances time
  to be one that is ingressed, it is then delivered, and of reading (b) what remains is that it is delivered but
  not as itself: more than once, or with another timestamp. This is the step that A13 makes for a low watermark
  of F6. It is inferred, it rests on a part of RG38 that is "ruled, not checked", and it closes nothing here:
  A14 stays open as it is worded above. Where a delivered punctuation stands among the delivered items is
  `RULINGS.md` RG23's to say, for any stream. A supplied punctuation that does not advance time: A5. No source
  says.
  The owner's ruling of 2026-12-04 (~13:56, ruling B; his record is the one that `RULINGS.md` RG20 names under
  Recorded for its extension to F7): A14 stays OPEN, with the readings above, and none is chosen. In his words:
  "R10 is not carried over to F7. A14 backs no DIFF." And: "An F7 scenario that supplies a punctuation reports
  what is delivered as informational, and "informational" excuses it only from A14: any other rule that decides
  something about the item still stands." And, in his words of ruling B (2026-12-04 ~13:56): "I rule on it when
  a scenario inside the line exercises it." The step from the flush rules, above, closes nothing, as before.
  Two rules that still stand for a punctuation delivered on F7 (the
  fold's examples, not his words, and not a full list): `RULINGS.md` RG23, for where it stands among the
  delivered items; and convention RG20 as extended to F7 (A4), by which no control item is delivered other than
  completion's and those supplied. Neither ruling says whether a delivered punctuation of the kind that reading
  (b) names, such as one at a timestamp that no supplied punctuation has, is among "those supplied" in RG20's
  sense, and this file does not decide it. (This paragraph and the heading's words on the ruling: written
  2026-12-04, after pin m; not read by a checker; to land in the next pin once read.)
  (Added 2026-12-04, after pin n: what the parenthesis before this one says of a checker is superseded; it was
  true when it was written. Both checkers read that paragraph and the heading's words on the ruling in pin n's
  two planted rounds, every plant caught. Round 1 (`defcheck-pinn-20261204`) read them as they then stood and
  found one real defect: the sentence on when the owner rules on A14 paraphrased him. Round 2
  (`defcheck-pinn2-20261204`), a delta read, read that sentence as it stands, in his words, and found no defect.
  They are pinned in pin n (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit
  `85f9a72d4`). The reads were of the text and exercised no scenario. This parenthesis: written 2026-12-04, after
  pin n; not read by a checker; to land in the next pin once read.)
  Added by ruling of 2026-12-04 (~14:48, item 3; his record is the one that `RULINGS.md` RG20 names under
  Recorded for this point): what "those supplied" means in RG20's part for F7. The sentence above from "Neither
  ruling says" to "this file does not decide it" is superseded; it was true when it was written, and the owner
  has since ruled on the point. In his words: ""Those supplied" means the supplied items as delivered, whatever
  their timestamp. A moved or repeated punctuation is an A14 matter only: informational, no DIFF." His ground, in
  his words: "no output can tell a supplied punctuation delivered at another timestamp from one added unasked,
  and a rule that no output can distinguish is not a rule." So a punctuation that is delivered on F7 at a
  timestamp that no supplied punctuation has, or more than once, is a matter for this question and not for RG20's
  part for F7: it is reported as informational, and it backs no DIFF. ("Moved" and "repeated" are his words;
  reading them as reading (b) and the step above have them, "with another timestamp" and "more than once", is the
  fold's.) RG20's part for F7 "still binds in two cases", which he gives so: "In a scenario that supplies no
  punctuation, every delivered control item other than completion's is against it"; and "a low watermark
  delivered on F7 is against it in any scenario, because F7 cannot be supplied one (R21)." The fold reads "in two
  cases" as naming every case in which that part binds: so, in a scenario that supplies at least one punctuation,
  no delivered punctuation is against it, whatever its timestamp and however often it is delivered. (That
  consequence is the fold's, not his words.) Of the two rules that the paragraph on ruling B names as still
  standing for a punctuation delivered on F7, RG23 stands as before, and RG20's part for F7 stands in the first of the two
  cases only. Not changed by this: A14 stays OPEN, with the readings above, and none is chosen; and any other
  rule that decides something about a delivered punctuation still stands, as ruling B has it. In his words: "It
  is revisited when A14 is ruled." The wording is in `RULINGS.md` RG20 (the passages added by ruling of
  2026-12-04 ~14:48). (This paragraph: written 2026-12-04, after pin n; not read by a checker; to land in the
  next pin once read.)

## Source differences

- **D1.** ING p.2 names the exception "InvalidOperationException"; the XML entries name `IngressException`,
  declared `public sealed class IngressException : Exception` [XML:IngressException], which is not an
  `InvalidOperationException`. R7 and R8 say only that the form throws.
- **D2.** The summaries of F2 and F5 mention a disorder policy and a punctuation policy; neither is a
  parameter. F7's summary mentions both too, and F7 declares neither (R21). `XML:ToAtemporalStreamable` and
  `XML:ToAtemporalArrayStreamable` each say "Registers a data
  source to be used as input with the query container", and neither takes a container.
- **D3.** When a query with no container starts. QWG p.5, after the call to `ToStreamEventObservable`:
  "Note that we haven't run our query yet. In order to do this, we need to initiate the process by creating
  a subscribe call on the output Observable." HA p.3: "Without the QueryContainer object, as soon as the
  calls to ToStreamEventObservable evaluate, the query becomes live and data begins to flow through the
  stream." The two name different moments. INT p.4 and p.9 name the same moment as QWG (quoted in A11);
  they do not reconcile HA's sentence. R17 states the scope of this file's rules and takes neither; the
  open point is A11.
- **D4.** Kinds of message. TRILL14 p.4: "We support two kinds of messages: data-batch and punctuation", the
  punctuation being "a control message that forces Trill to produce output, terminating batches if
  necessary". INT p.5 lists three kinds (DataBatch, Flush, Completed) and puts the punctuation inside the
  batch: "Punctuations and LowWatermarks are inlined into the databatch using sentinel OtherTime values."
  R1 follows INT p.5. In both, a punctuation is something other than a data event, so R9 does not turn on
  the difference; what it means for flushes is `FlushPolicy.md` D4.
- **D5.** `XML:IsLowWatermark` has the summary "Check if the event is a punctuation", the sentence that
  `XML:IsPunctuation` carries. `XML:LowWatermark` names a separate "Low watermark event kind", and INT p.5
  and p.16 treat punctuations and low watermarks apart. R1, R9 and R11 follow those; no rule here rests on
  the summary of `IsLowWatermark`.

## Sources consulted

- ING p.1-6 (whole note). INT p.1-5, p.8-9, p.15-16 (section 7). QWG p.3-5, p.23-30. BP p.1-3. HA p.2-5.
  UDA: searched; nothing on ingress. TRILL14 p.3-4, p.7, p.9. CEDR07: searched; nothing on ingress.
- No prose source mentions atemporal ingress, `TimelinePolicy` or `ArraySegment`.
- XML: `ToStreamable`, `RegisterInput`, `ToAtemporalStreamable`, `RegisterAtemporalInput`,
  `ToAtemporalArrayStreamable`, `RegisterAtemporalArrayInput`, `ToPartitionedArrayStreamable`,
  `RegisterPartitionedArrayInput`, `ToTemporalArrayStreamable`, `ToPartitionedStreamable`, `TimelinePolicy`,
  `CreatePunctuation`, `CreateLowWatermark`, `AddLowWatermark`, `IsData`, `IsPunctuation`, `IsLowWatermark`,
  `LowWatermark`, `Punctuation`, `PartitionedStreamEvent`, `PartitionKey`, `IPartitionedIngressStreamable`,
  `IIngressStreamable`, `IObservableIngressStreamable`, `ToStreamEventObservable`,
  `ToStreamEventArrayObservable`, `Add`, `None`, `Empty`, `IngressException`, `DisorderPolicy`, `Throw`,
  `Restore`.
- `DOTNET:ArraySegment` (the admitted excerpt only).
- `_temporal-model.md`, `RULINGS.md`, `Cache.md`, `FlushPolicy.md`, `OnCompletedPolicy.md`,
  `TimelinePolicy.md`; `Where.md` and `Select.md` for form. (`Cache.md`, `FlushPolicy.md`,
  `OnCompletedPolicy.md` and `TimelinePolicy.md` added by the advisor's adjudication of 2026-12-20
  01:59 under the owner's word of 2026-12-18 18:38: this file cites them. The opening's "Builds on"
  list is left as it is.)
