# Cache

Builds on `_temporal-model.md` (`M6` and the like are its statements), on `Ingress.md` (form F7) and on
`OnCompletedPolicy.md`. A rule with no mark is stated by the source it cites. `(inferred from ...)` marks
a rule that the cited text implies but does not state. A rule "by convention" names an owner's
convention entered in `RULINGS.md`; this file has three entries of that kind (Conventions): convention
RG42, which decides A2, and, added by ruling of 2026-12-05, conventions RG44, which decides one part of
A4, and RG45, which decides A5 for a cache that has not been disposed. A pointer to `RULINGS.md` RG41,
item 1, stood beside RG42's entry while that item's label
was conditional. The label has ended DERIVED, so the item is no convention, and the pointer is withdrawn.

**Status of this file, and of every entry and passage in it:** written 2026-12-04, after pin l; not read
by a checker; to land in pin m once read. Changed the same day, by the fold of the owner's rulings of
~10:58 (`RULINGS.md` RG41, and the settling of A6): this opening, Scope, the row for `stream` in
Parameters, the section "Conventions (decided by the owner)", which is new, the Terms, R1, the section
"RG5 at the use in scope", A6 and the last line of Sources consulted. Each of those passages: written
2026-12-04, after pin l; not read by a checker; to land in pin m once read. Changed again the same day,
by the fold of the owner's answer of ~11:10 (`RULINGS.md` RG42, which decides A2; and RG41's item 2,
meant narrowly): this opening, Conventions, R5, R6, the first two entries of "Event form", the section
"RG5 at the use in scope" (its item 2 and its last paragraph), the edge case "Edge input", A2 and the
last line of Sources consulted. Each of those passages: written 2026-12-04, after pin l; not read by a
checker; to land in pin m once read. Changed a third time the same day, after pin m's read, round 1
(the planted read of both checkers; `RULINGS.md` RG41 and RG42, Status): this opening and this
paragraph; Conventions, where the conditional pointer to RG41, item 1, gives way to a note, its label
having ended DERIVED; item 1 of the section "RG5 at the use in scope"; and A2, from which a sentence
that gave a reason for the label "ruled, not checked" is removed. Each of those passages: written
2026-12-04, after pin m's read round 1; to be read in round 2. Added 2026-12-04, after pin m: every
statement above that a passage is not read by a checker, is to land in pin m once read, or is to be read
in round 2 is superseded; each was true when it was written. Both checkers read this file in pin m's two
planted rounds, every plant caught: round 1 (`defcheck-pinm-20261204`) read it as it stood before the
third change, and round 2 (`defcheck-pinm2-20261204`), a delta read, read the passages of the third
change. The file is pinned in pin m (`[withheld: reviews/definitions/AGREED-ingress-20261204m-2fam.sha256]`, recorded
at commit `eafd54a1c`). The reads were of the text and exercised no scenario: each label "ruled, not
checked" stands as before. The four sentences from "Added 2026-12-04, after pin m" to here: written
2026-12-04, after pin m; not read by a checker; to land in the next pin once read.
Added 2026-12-04, after pin n: the sentence before this one, that those four sentences are not read by a
checker, is superseded; it was true when it was written. Both checkers read them, and the passage of A4
that was changed after pin m, in the planted read for pin n, round 1 (`defcheck-pinn-20261204`, every
plant caught; round 2, `defcheck-pinn2-20261204`, was a delta read of `Ingress.md` A14, and not of this
file). They are pinned in pin n (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`,
recorded at commit `85f9a72d4`). The read was of the text and exercised no scenario: each label "ruled,
not checked" stands as before. The four sentences from "Added 2026-12-04, after pin n" to here: written
2026-12-04, after pin n; not read by a checker; to land in the next pin once read.
Changed 2026-12-05, after pin q, by the fold of the owner's ruling of 2026-12-05 16:18, points 3 and 4
(`RULINGS.md` RG44 and RG45; each passage is marked "added by ruling of 2026-12-05"): the opening of this
file, which counted one entry of the kind "by convention" ("this file has one entry of that kind
(Conventions): convention RG42, which decides A2."), and this sentence; in Conventions, its opening
sentence and the entries "Convention RG44" and "Convention RG45", which are new; one sentence at the end
of R2; the last sentence of R8; R9 and R10, which are new; a note at the head of A4 and one at the head of
A5; and the last line of Sources consulted. Both checkers read the owner's two points before the fold
(RG44, Status). Each of the passages listed: written 2026-12-05, after pin q; not read by a checker; to
land in a new pin once read.

## Scope

This file defines `Cache` at one use only. The owner's ruling (the owner, 2026-12-04, answer recorded ~10:32,
the third of three questions, item 1): "Scope: Cache directly after F7 on an unpartitioned stream that
completes with EndOfStream. Other uses are outside the line." Narrowed by his ruling of the same day
(answer recorded ~10:58, the second of two questions; it settles A6): "Option 1: outside the line. Cache
is defined only after F7 by ToStreamable."

The use in scope is all of the following together.

- `Cache` is applied directly to the stream that F7 returns by `ToStreamable` (`Ingress.md` R21): no
  operator stands between. F7 has a second method, `RegisterInput`; `Cache` after it is outside the line.
- That stream is not partitioned: its key type is `Empty` (`Ingress.md` R18).
- F7's `onCompletedPolicy` is `OnCompletedPolicy.EndOfStream`, and the input observable completes.
- Every optional parameter of `Cache` is omitted, so each has its declared default: `limit` is `0`,
  `inferProperties` is `false` and `coalesceEndEdges` is `false`.

Every other use is outside the line, and this file states no rule for it: `Cache` after another ingress
form or after any operator; `Cache` after F7 given by `RegisterInput` (`RegisterInput` followed by
`Cache`: A6, settled); `Cache` on a partitioned stream; F7 completing by `Flush` or `None`, not
completing, or ending with an error; the `Cache` of a sharded streamable (a second entry of the same
name: Signature); and `Cache` with an optional argument given a value other than its declared default.
Where this file quotes what the sources say of a parameter's other value, it does so to answer item 2 of
the same ruling ("If any parameter can change the encoding of events, such as edges to intervals, or
limit how much of the stream is kept, the definition says so"), not to define that use.

## Signature

From `XML:Cache` (the entry of `StreamableIO.cs`, line 14):

```csharp
public static StreamCache<TKey, TPayload> Cache<TKey, TPayload>(
    this IStreamable<TKey, TPayload> stream,
    ulong limit = 0, bool inferProperties = false, bool coalesceEndEdges = false)
```

"Caches the complete results computed by the streamable upon an immediate call to subscribe. This call
will block until the underlying query has fully executed and the result cached." It returns "A streamable
cache instance".

From `XML:StreamCache` (`StreamableIO.cs`, line 189):

```csharp
public sealed class StreamCache<TKey, TPayload> : Streamable<TKey, TPayload>, IDisposable
```

"Stores a complete stream in a highly efficient, stream friendly manner for subsequent iteration over the
data."

ING p.5, under "Caches": "it is best to have all of your data loaded into memory. We call this caching.
There is a simple extension method Cache() on IStreamable which returns a stream which has been fully
loaded into memory. A stream cache is still a value of type IStreamable and can be used in all contexts
that expect a stream." Its example is the call with no argument: `var cache = stream.Cache();`.

A second entry is named `Cache` (`ShardedStreamCache.cs`, line 124): `Cache<TKey, TPayload>(this
IShardedStreamable<TKey, TPayload> source)`, "Create a cache from a sharded streamable". It is outside
the line (Scope). In this file `XML:Cache` means the entry of `StreamableIO.cs`.

## Parameters

The source signature declares four. The third column gives the value each has at the use in scope.

| parameter | declared default | at the use in scope | can change the encoding of events | can limit how much of the stream is kept |
|---|---|---|---|---|
| `stream` | none: it is required | the stream F7 returns by `ToStreamable` | the sources give it no such effect | the sources give it no such effect |
| `limit` (`ulong`) | `0` | `0`, omitted | the sources give it no such effect | **yes**: that is all the sources say it does. At `0`: R3, A1 |
| `inferProperties` (`bool`) | `false` | `false`, omitted | the sources give it no such effect (R4) | the sources give it no such effect (R4) |
| `coalesceEndEdges` (`bool`) | `false` | `false`, omitted | **yes**, when `true`: end edges into interval events. At `false`: R5 | the sources give it no such effect |

- `stream`: "Instance of the stream to be cached". [XML:Cache]
- `limit`: "Limit on number of events to store in the cached stream"; "Specifies a limit on the number
  events that can be stored in the cache." No source says what the value `0` means (A1), what is done
  when a stream holds more events than the limit, or what counts as an event for it (a data event only,
  or a punctuation too; a start edge and its end edge as one or as two). [XML:Cache; ING p.5]
- `inferProperties`: "Specifies whether each stream event in the incoming stream should be checked to
  infer the properties of no intervals and constant duration"; "to infer the properties of the stream,
  such as whether all stream events have constant duration, or does not contain any intervals" (the two
  wordings: C1). The properties are those of `SetProperty.md` R6 and R13 (`IsConstantDuration`,
  `IsIntervalFree`). [XML:Cache; ING p.5]
- `coalesceEndEdges`: "Whether or not we coalesce end edges with their starts into interval events";
  "Specifies whether end edges should be coalesced with their corresponding start edges to form interval
  events." A start edge and its end edge given as one interval event is difference M24(a) of the model.
  [XML:Cache; ING p.5]

The sources state no restriction on any value. `Cache` takes no lambda, so `RULINGS.md` RG39 and RG40 do
not arise for it.

## Conventions (decided by the owner)

Three, each entered in `RULINGS.md` and entered here as a pointer to where its wording lives: convention
RG42 and, added by ruling of 2026-12-05, conventions RG44 and RG45. (Until that ruling: "One, entered in
`RULINGS.md` and entered here as a pointer to where its wording lives: convention RG42.")
A note after RG42's entry records an entry that has left this section. Owner's rulings that bind from elsewhere: RG1 (model
C2: duplicates are kept), RG2 (model C3: an end edge ends exactly one event), RG5 (M27 restated, with a
permitted refusal and the ENCODING-PARITY class), RG6 (snapshot equality holds only between well-formed
streams) and RG23, which is DERIVED and is not a convention (the order of a stream's items: R6).

- **Convention RG42. Each physical event passes through `Cache` in the form it arrived in (A2): reading
  (a).** A pointer, not a restatement: the wording is in `RULINGS.md` RG42 (Decides, item 1), and it
  stays there; the readings are in A2. Ruled by the owner, 2026-12-04 (answer recorded ~11:10), as a
  CONVENTION. Its interval part is the part that is checked; its start-edge and end-edge parts are
  labelled "ruled, not checked" (RG42, Decides, item 3). An engine result that differs from it in the
  form of an event is reported as "against CONVENTION", with the pattern stated (RG42, Decides, item 5).
  [`RULINGS.md` RG42]
- **Note: RG41, item 1, is not a convention.** A conditional pointer to it stood here while its label was
  open; the label has ended DERIVED (pin m's read, round 1: `RULINGS.md` RG41, Status), so the pointer has
  left this section. What RG41 rules is in the section "RG5 at the use in scope". [`RULINGS.md` RG41]
- **Convention RG44. Each subscriber to the cached stream sees time reach ∞ after the last data event,
  and the stream then completes (A4, one part of it). Added by ruling of 2026-12-05.** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG44 (Decides, item 1), and it stays there; the rule is R9,
  and what stays open is in A4. Ruled by the owner, 2026-12-05 (his ruling of 16:18, point 3), and a
  CONVENTION by that ruling: both checkers found it not derived from the sources (RG44, Basis). Which
  punctuations the cached stream holds, and where, stays open, and no core result rests on it (RG44,
  Decides, item 3). A core result that falls short of the complete output for this reason is reported
  against this part and goes to the owner first (RG44, Decides, item 4). [`RULINGS.md` RG44]
- **Convention RG45. R2 holds for each subscription to a cache that has not been disposed (A5, for such
  a cache). Added by ruling of 2026-12-05.** A pointer, not a restatement: the wording is in
  `RULINGS.md` RG45 (Decides, item 1), and it stays there; the rule is R10, and what stays open is in A5.
  Ruled by the owner, 2026-12-05 (his ruling of 16:18, point 4), and a CONVENTION by that ruling: both
  checkers found it not derived from the sources (RG45, Basis). The order of items of equal sync time
  stays A3, and a cache that has been disposed stays outside the line (RG45, Decides, item 2).
  [`RULINGS.md` RG45]

## Rules

Terms used in this file (definitions, not sourced rules). The *input stream* is the stream that F7
returns by `ToStreamable`, as delivered (`Ingress.md`, opening). The *cached stream* is the stream that `Cache` returns:
its items are the items that a consumer subscribed to it receives.

- **R1.** (What `Cache` does, and a precondition.) `Cache` subscribes to the input stream when it is
  called, and returns when the input stream has run to its end and has been stored: it caches the
  results "upon an immediate call to subscribe", and "This call will block until the underlying query
  has fully executed and the result cached." What it returns is a stream: "A stream cache is still a
  value of type IStreamable and can be used in all contexts that expect a stream"; `StreamCache` is
  declared a `Streamable<TKey, TPayload>`, which implements `IStreamable<TKey, TPayload>` and whose
  summary is "An operator represents a stream query." The rules of this file describe a `Cache` whose
  call has returned. At the use in scope the input observable completes, so the call returns (inferred
  from "block until the underlying query has fully executed"). `Cache`'s own subscription is what runs
  the input (inferred from "upon an immediate call to subscribe"), which is the condition of
  `Ingress.md` R17. F7 given by `RegisterInput` is outside the line (Scope; A6, settled).
  [XML:Cache; XML:StreamCache; XML:Streamable (the entry of `Streamable.cs`, line 11); ING p.5]
- **R2.** (Data events.) The data events of the cached stream are the data events of the input stream.
  Each logical event of the input stream is in the cached stream once, with the same key, the same
  payload and the same lifetime `[Vs, Ve)`, and the cached stream holds no other data event. (inferred
  from "Caches the complete results computed by the streamable", "Stores a complete stream" and "a
  stream which has been fully loaded into memory": the sources speak of storing the stream whole, and
  name no change to an event except through `limit` and `coalesceEndEdges`, for which see R3 and R5.)
  So at every time `t` the snapshot of the cached stream is the snapshot of the input stream, as a
  multiset: events with equal key and payload stay separate elements (model M7, M11, C2). (inferred
  from the first sentence.) At the use in scope, for input in order, the data events of the input stream
  are the data events supplied to F7, each once (`Ingress.md` R2; `OnCompletedPolicy.md` R3, "Every data
  event of the stream is delivered, once"); input out of order makes F7 throw (`Ingress.md` R7), which
  is outside the line (Scope). A control item is not a data event and is in no snapshot (model M16;
  `Ingress.md` R9), so this rule does not turn on R8 or A4. (Added by ruling of 2026-12-05: this rule
  holds for each subscription to a cache that has not been disposed, by convention RG45: R10.)
  [XML:Cache; XML:StreamCache; ING p.5]
- **R3.** (`limit` omitted.) With `limit` omitted, `Cache` leaves no data event out. (inferred: ING p.5
  shows the call with no argument, `var cache = stream.Cache();`, and says of it that it "returns a
  stream which has been fully loaded into memory"; the summary says "the complete results", with no
  condition.) No source says in words what the value `0` means: A1. [ING p.5; XML:Cache]
- **R4.** (`inferProperties` omitted.) No stream event is checked, and no property is inferred from the
  events. (inferred from "Specifies whether each stream event in the incoming stream should be checked
  to infer the properties", at `false`.) At either value the sources have the parameter check events
  and infer properties; they do not have it change, add or drop an event. A property is a declaration
  about the stream (`SetProperty.md` R3). Which properties the cached stream carries, those of the
  input stream included, no source says (`SetProperty.md` A6). [XML:Cache; ING p.5]
- **R5.** (`coalesceEndEdges` omitted.) `Cache` coalesces no end edge with its start edge into an
  interval event. (inferred from "Whether or not we coalesce end edges with their starts into interval
  events", at `false`.) So an event that the input stream gives as a start edge and an end edge is not,
  on this parameter's account, given as an interval in the cached stream. Beyond that, each physical
  event is in the cached stream in the form in which it arrived, by convention RG42, which decides A2,
  reading (a); no source states it, and for a start edge and an end edge the convention is "ruled, not
  checked". [XML:Cache; ING p.5; `RULINGS.md` RG42]
- **R6.** (Order.) The cached stream presents its items in non-decreasing sync time: every stream does
  (model M6), and that holds for its punctuations too, each at its timestamp (`RULINGS.md` RG23,
  DERIVED, which is a condition on any stream, "whether delivered by ingress or produced by an
  operator"). `Cache` keeps the physical form of events (convention RG42, which decides A2, reading
  (a)), so each data event has in the cached stream the sync time it has in the input stream, and data
  events of different sync times stand in the cached stream in the order they have in the input
  stream. (inferred from the convention and R2: both streams are in sync time order and hold the same
  events in the same forms. For a start edge and an end edge it rests on the parts of the convention
  that are "ruled, not checked".) Items of equal sync time: A3.
  [model M6; `RULINGS.md` RG23, RG42]
- **R7.** (Key and payload types.) The cached stream has the key type and the payload type of the input
  stream: `Cache` takes an `IStreamable<TKey, TPayload>` and returns a `StreamCache<TKey, TPayload>`
  with the same two type parameters, "Type of key for stream" and "Type of payload for stream". At the
  use in scope the key type is `Empty` (`Ingress.md` R18), so the cached stream is not partitioned.
  [XML:Cache; XML:StreamCache]
- **R8.** (Control items.) The sources say nothing of control items in a cache: no passage on `Cache` or
  `StreamCache` names a punctuation, a low watermark or completion. Three things hold whatever A4's
  answer is. (i) The input stream holds no low watermark (`Ingress.md` R21), and the cached stream is
  not partitioned (R7); the sources give low watermarks to partitioned streams only (`Ingress.md` R1),
  and none has `Cache` add one, so the cached stream holds none. (inferred.) (ii) Any punctuation in the cached stream stands in
  non-decreasing sync time with its other items (R6), so one at `InfinitySyncTime` comes after every
  data event. (iii) A punctuation is never a data event and is in no snapshot (R2). Which punctuations
  the cached stream holds, and where: A4. That each subscriber sees time reach ∞ after the last data
  event, and that the stream then completes: R9, by convention RG44. (The two sentences before this
  parenthesis: added by ruling of 2026-12-05. Until then one sentence stood in their place: "Which
  punctuations the cached stream holds, whether it shows time reaching ∞, and whether it completes: A4.")
  [`Ingress.md` R1, R9, R21; `RULINGS.md` RG23]
- **R9.** (Time reaching ∞, and completion. Added by ruling of 2026-12-05.) Each subscriber to the cached
  stream sees time reach ∞ after the last data event, and the stream then completes. By convention RG44,
  which decides that part of A4 and no more of it. No source states it: both checkers found it not
  derived from the sources, and the step that both found missing is that a subscription to the cache
  reproduces the input stream's terminal advance of time and its completion (RG44, Basis). What turns on
  it is in A4: the complete logical output of an operator placed after `Cache` (model M22). Which
  punctuations the cached stream holds, and where, stays open (A4), and no core result rests on that
  (RG44, Decides, item 3). A cache that has been disposed is outside the line (R10).
  [`RULINGS.md` RG44; model M22]
- **R10.** (Each subscription. Added by ruling of 2026-12-05.) R2 holds for each subscription to a cache
  that has not been disposed: each receives the data events of the input stream. By convention RG45,
  which decides A5 for such a cache. No source states it: both checkers found it not derived from the
  sources, and the step that both found missing is that every subscription to a cache that has not been
  disposed receives the whole data (RG45, Basis). The order of items of equal sync time stays A3. A cache
  that has been disposed stays outside the line, and this file gives no rule for it (A5).
  [`RULINGS.md` RG45]

## Event form

- At the use in scope `Cache` turns no start edge and end edge into an interval event on account of
  `coalesceEndEdges` (R5). Each physical event is in the cached stream in the form in which it arrived:
  an interval event stays an interval event, a start edge a start edge and an end edge an end edge
  (convention RG42, which decides A2, reading (a)). No source states that: it is the owner's convention.
  Its interval part is the part that is checked; its start-edge and end-edge parts are "ruled, not
  checked".
- A start edge and its end edge are one logical event (model M5), and both encodings give
  snapshot-equal streams (model M27; `RULINGS.md` RG5). So R2 does not rest on convention RG42: it holds
  under either reading of A2.
- `coalesceEndEdges` set to `true` is outside the line. By its description it would change the form of
  events and not their snapshots: it gives a start edge and its end edge as one interval event,
  difference M24(a). QWG p.27 says of the egress reshaping policy `CoalesceEndEdges`, not of this
  parameter, that it serves "to coalesce matching start and end edges into the single events they truly
  describe".

## RG5 at the use in scope (`RULINGS.md` RG41)

Item 2 of the ruling of ~10:32 asks: "If any parameter can change the encoding of events, such as edges
to intervals, ... tell me whether RG5 applies." One parameter can: `coalesceEndEdges` (Parameters). The
owner has ruled on it (the owner, 2026-12-04, answer recorded ~10:58, the first of two questions). A pointer,
not a restatement: the wording is in `RULINGS.md` RG41 (Decides, items 1 to 3), and it stays there. This
section held the author's reading until that ruling. The reading is withdrawn, and RG41 governs.

What RG41 rules, in short.

1. RG5 applies to `Cache` as to every operator. The item is "ruled, not checked": no pair of encodings
   is checked at the use in scope. Its label is DERIVED. The owner made that label conditional on both
   checkers confirming from the sources that a cache is an operator in RG5's sense, with a CONVENTION by
   that ruling otherwise; both confirmed it, in pin m's read, round 1 (RG41, Basis, item 1, and Status).
   The sourced facts on which the confirmation rests are in R1 and, in full, in RG41's Basis:
   `StreamCache` is declared a `Streamable`, whose summary is "An operator represents a stream query.",
   and its `Subscribe` registers a subscription "to the output of the current operator".
2. With `coalesceEndEdges` at `false`, `Cache` does not itself change the encoding of events. So the
   stream delivered with `Cache` against the one delivered without it is not an encoding comparison. A
   RULING. By the owner's answer of ~11:10 the same day, the item was meant narrowly: it concerns
   `coalesceEndEdges` only and repeats R5.
3. A difference between those two streams is a DIFF against R2, not ENCODING-PARITY. A RULING.

What RG41 does not decide (RG41, Does not decide). It does not decide A2: item 2 was meant narrowly, and
A2 is decided separately, by convention RG42. R2 is of data events, so a difference in control items
(R8, A4) or in the order of items of equal sync time (A3) is not a difference against R2. Nor is a
difference in the form of events alone: that one is against convention RG42, and it is reported as
"against CONVENTION" (RG42, Decides, item 5). `coalesceEndEdges` at `true` is outside the line.

## Edge cases

- **Empty input, and completion with no data.** The cached stream has no data event (R2). Its control
  items: A4.
- **A single event.** One data event with the same key, payload and lifetime (R2).
- **Simultaneous sync times.** Every such event is in the cached stream (R2). Their order: A3.
- **Duplicates.** Events equal in key, payload and lifetime are each in the cached stream, once each
  (R2; model C2).
- **Intervals touching at a boundary.** Two events whose lifetimes meet stay two events with their own
  lifetimes; `Cache` is not said to coalesce events of that kind (difference M24(b)) at any value of
  its parameters.
- **Edge input.** A start edge and its later end edge are one logical event `[Vs, Ve)` in the input
  stream and in the cached stream (model M5; R2), and are not made an interval on account of
  `coalesceEndEdges` (R5). A start edge that is never ended is `[Vs, ∞)` in both. Physical form: each
  edge stays the edge it was, by convention RG42 (A2), in the parts of it that are "ruled, not checked".
- **An end edge that matches no start edge.** Such an input is not covered here (model MA7).
- **Supplied punctuations, and punctuation only.** Whether a punctuation supplied to F7 is in the input
  stream is `Ingress.md` A14; whether a punctuation of the input stream is in the cached stream is A4.
- **Extreme parameter values.** Outside the line (Scope).

## Ambiguities

- **A1. What `limit = 0` means.** The declared default is `0`, and the parameter is a "Limit on number
  of events to store in the cached stream". Reading (a): `0` means no limit, and the whole stream is
  stored. Reading (b): `0` is the limit, and no event is stored. No source states either in words. For
  (a): the summary says the call caches "the complete results" and states no condition, and ING p.5
  says of the call with no argument that it "returns a stream which has been fully loaded into memory";
  (b) would make both sentences false of the very call they describe. R3 rests on those two sentences
  and not on a stated meaning of `0`. The readings are candidates, not a complete list. Also not said,
  and outside the line: what a non-zero limit does when the stream holds more events than it allows
  (which events are kept, or whether the call fails), and what it counts as an event.
- **A2. Physical events through `Cache`. Decided by RG42, reading (a).** Convention RG42: each physical
  event of the input stream passes through `Cache` in the form in which it arrived; an interval stays an
  interval, a start edge a start edge and an end edge an end edge. Reading (b) is set aside. The
  interval part is the part that is checked. The start-edge and end-edge parts are labelled "ruled, not
  checked" (the owner's ruling of 2026-12-04, his point 4); the reason for the label is recorded outside
  the definitions, by the session. No source states the convention, and a comparison against it is a consistency
  check, not a check against a source. It is a convention of its own (the owner, 2026-12-04, answer
  recorded ~11:10) and not a consequence of `RULINGS.md` RG41, whose item 2 was meant narrowly (RG41,
  Does not decide). The question as it stood: (opened from R5.) Reading (a): each physical event of the
  input stream is in the cached stream in the form in which it arrived: an interval event stays an
  interval event, a start edge a start edge and an end edge an end edge. Reading (b): only the logical
  events are kept (R2), and the form of an event may differ in a way other than the one
  `coalesceEndEdges` names. For (a): "Stores a complete stream", and the one reshaping the sources name
  is a parameter that is off (R5). For (b): no sentence says that form is kept; "in a highly efficient,
  stream friendly manner" speaks of how the stream is stored. TRILL14 p.9 says of data "pre-loaded into
  memory in a columnar format" that "only pointers to data-batch messages flow through the query plan";
  it does not name `Cache`. No source settles it. Under either reading the two streams are
  snapshot-equal (Event form).
- **A3. Order among items of equal sync time.** (opened from R6.) Reading (a): the cached stream
  presents them in the order of the input stream. Reading (b): that order is not promised. For (a):
  "Stores a complete stream ... for subsequent iteration over the data". For (b): no source orders two
  events of equal sync time in any stream (model MA5), and RG23 leaves equal sync times UNSPECIFIED.
  This covers a punctuation at `T` against data events at `T`, where the cached stream holds one (A4).
- **A4. The control items of the cached stream, and its completion.** (Decided in one part by
  convention RG44; this parenthesis is added by ruling of 2026-12-05. Decided: each subscriber to the
  cached stream sees time reach ∞ after the last data event, and the stream then completes (R9). So two
  things that the text below leaves open are open no longer: "whether the cached stream completes", and
  "whether the cached stream brings time to ∞". No source says either, as before; the convention decides
  them, and it decides no more of this point. Still open: which punctuations the cached stream holds, and
  where. Readings (a) to (c) stay as they are written, as readings of that, and no core result rests on
  it (RG44, Decides, item 3). One checker's reading of the reach, recorded and not a rule: that
  punctuations stay open "then means the remaining choices; the ruling itself excludes any behaviour that
  fails to show terminal progress" (RG44, Does not decide). The text below is as it stood.)
  (opened from R8.) At the use in
  scope the input stream ends with a punctuation at `InfinitySyncTime`, delivered after every data
  event (`OnCompletedPolicy.md` R4, R13), and may hold punctuations before it. A punctuation supplied
  to F7 may be one, if it is delivered: that is `Ingress.md` A14, which is open, and is kept open by the
  owner's ruling of 2026-12-04. F7 adds none unasked: `Ingress.md` A4 is decided for F7 by convention
  RG20 as extended to it (added by ruling of 2026-12-04; that part is "ruled, not checked"), by which
  no control item is delivered on F7 other than completion's and those supplied. (Changed 2026-12-04,
  after pin m, for the owner's ruling of ~13:56 on `Ingress.md` A4. As pinned in pin m, the sentence
  ended: "and may hold punctuations before it (`Ingress.md` A14, A4)."; `Ingress.md` A4 was then open
  for F7. The two sentences before this parenthesis, and the parenthesis: written 2026-12-04, after
  pin m; not read by a checker; to land in the next pin once read.)
  (Added 2026-12-04, after pin n: what the parenthesis before this one says of a checker is superseded;
  it was true when it was written. Both checkers read those two sentences and that parenthesis in the
  planted read for pin n, round 1 (`defcheck-pinn-20261204`, every plant caught), and they are pinned in
  pin n (`[withheld: reviews/definitions/AGREED-ingress-20261204n-2fam.sha256]`, recorded at commit
  `85f9a72d4`). This parenthesis: written 2026-12-04, after pin n; not read by a checker; to land in the
  next pin once read.)
  Reading (a): the cached stream holds each control item of the input stream, once, as itself and in
  its place among the data events, the punctuation at `InfinitySyncTime` included, and then completes.
  Reading (b): the cache holds the data events only, and the punctuations its consumer receives are
  `Cache`'s own: one at `InfinitySyncTime` after the data, or others, or none. Reading (c): it holds
  some of the input stream's punctuations and not each one (merged, fewer, or at other timestamps).
  For (a): "Stores a complete stream" and "the complete results computed by the streamable", where a
  stream is a sequence in which "each stream event is either a data value (tagged with timestamps) or
  else a punctuation" (ING p.1). For (b) and (c): the passages on the store count and name data only:
  `limit` is a limit on "events to store", the store is "for subsequent iteration over the data", and
  `ComputeSize` returns "the number of elements of type T contained in this cache"; none names a
  punctuation, and none excludes one. The readings are candidates, not a complete list. Also not said:
  whether the cached stream completes, that is, whether its consumer is told that the stream has
  ended; `Cache` declares no completion policy and no flush policy, and those policies are chosen at
  ingress (model M21, M30). What turns on it: the complete logical output of an operator placed after
  `Cache` is its output once time has reached ∞ on its input (model M22), and whether the cached
  stream brings time to ∞ is this point. Which punctuations an operator emits is open in general
  (model MA4); R8 (ii) gives the order of any that the cached stream holds.
- **A5. More than one subscription, and a cache that has been disposed.** (Decided, for a cache that has
  not been disposed, by convention RG45; this parenthesis is added by ruling of 2026-12-05. Decided: R2
  holds for each subscription to a cache that has not been disposed, and each receives the data events of
  the input stream (R10). By convention RG44, of the same ruling, each subscriber sees time reach ∞ after
  the last data event, and the stream then completes (R9); so where the text below says that A4 is open
  for each subscription, what is open is the part of A4 that RG44 leaves open. Still open, for each
  subscription: the order of items of equal sync time, which stays A3; and which punctuations it
  receives, and where (A4). A cache that has been disposed stays outside the line, and this file gives no
  rule for it. The text below is as it stood.)
  The store is "for subsequent
  iteration over the data", and `StreamCache` has a `Subscribe`, the "Callback method for downstream
  operators to register subscription to the output of the current operator". No source says whether a
  cache may be subscribed to more than once, or whether two subscriptions receive the same items in
  the same order (R2 is of what one subscription receives; A3 and A4 are open for each). `Dispose`
  "Frees up all of the elements in the cache."; what a subscription made after it receives is not
  said, and this file gives no rule for it.
- **A6. F7 given by `RegisterInput`. SETTLED 2026-12-04: outside the line.** The owner's ruling (the owner,
  2026-12-04, answer recorded ~10:58, the second of two questions): "Option 1: outside the line. Cache
  is defined only after F7 by ToStreamable." So `RegisterInput` followed by `Cache` is a use outside the
  line, and this file states no rule for it (Scope). The ruling settles where the line is. It does not
  say how the two calls go together, which no source says, and which stays unanswered outside the line.
  The question as it stood: F7's two methods are one form (`Ingress.md` R21). Nothing flows
  from a registered input until its container is enabled (`Ingress.md` R15), while `Cache` subscribes
  at once and blocks "until the underlying query has fully executed" (R1). No source says how the two
  go together. The one example of `Cache` in the sources is `stream.Cache()`, on a stream not otherwise
  described (ING p.5). Whether `RegisterInput` followed by `Cache` is inside the line is the owner's
  to say; this file's rules are written for F7's `ToStreamable`.

## Source differences

- **C1. What `inferProperties` infers.** `XML:Cache`: "the properties of no intervals and constant
  duration", two properties. ING p.5: "the properties of the stream, such as whether all stream events
  have constant duration, or does not contain any intervals", an open list. No rule here depends on it.
- **C2.** ING p.5 announces "a couple of optional arguments" and lists three, the three that `XML:Cache`
  declares.
- **C3.** `XML:ComputeSize` (the entry of `StreamableIO.cs`, line 215) speaks of "elements of type T";
  `StreamCache<TKey, TPayload>` declares no type parameter `T`. No rule here depends on it.
- **C4.** The entry `XML:Cache` has two `<returns>` elements: "A streamable cache instance", and an
  empty one.

## Sources consulted

- `XML:Cache` (`StreamableIO.cs`, line 14), `XML:StreamCache` (line 189), and the other entries of that
  file: `XML:ComputeSize` (line 215), `XML:Subscribe` (line 236), `XML:Dispose` (line 264).
  `XML:Streamable` (`Streamable.cs`, line 11), `XML:IStreamable`. The sharded entries, read to set them
  outside the line: `XML:Cache` (`ShardedStreamCache.cs`, line 124), `XML:ShardedStreamCache`,
  `XML:caches`. `XML:ReshapingPolicy`, `XML:ToStreamEventObservable`, `XML:IsIntervalFree`,
  `XML:IsConstantDuration`, `XML:ConstantDurationLength`, `XML:IsStartEdgeOnly`. Every entry of the
  extract whose text holds "cach", "coalesc" or "StreamCache" was read; the others found (a
  dictionary's `CacheKey`, the serializer's `UseCache`, a plan node that "coalesces physical edges")
  do not bear on the cached stream.
- ING p.5 (the section "Caches", whole) and p.1. QWG p.26-27 (edge events; the egress reshaping
  policy); QWG has no mention of `Cache` or of caching. INT p.4 and p.9 (subscription); its three
  uses of "cache" are of aggregate state and of the CPU cache. TRILL14 p.3 ("datasets cached in main
  memory", as a kind of source) and p.9 (data pre-loaded into memory); neither names `Cache`; p.11
  Figure 6(d) has "(cache)" as an axis label of a serialization chart. BP, CEDR07, UDA, HA: searched
  for "cach"; nothing found.
- `_temporal-model.md`, `Ingress.md`, `OnCompletedPolicy.md`, `SetProperty.md`, `RULINGS.md` (RG5,
  RG6, RG23, RG35, RG41, RG42; and RG44 and RG45, added by ruling of 2026-12-05); `Where.md` and
  `SetProperty.md` for form.
