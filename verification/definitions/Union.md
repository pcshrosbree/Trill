# Union

Builds on `_temporal-model.md` (`M5` and the like) and `RULINGS.md` (`RG5`). `(inferred from ...)`
marks a rule that the cited text implies but does not state.

**The sources are thin.** The public operator has one sentence, its XML summary. INT p.18 and
QWG p.18 describe a union carried out inside GroupApply, and TRILL14 p.8 the merge inside its
map-reduce; no source says that either is this operator.
CEDR07 p.10 names union and gives no definition of it.

## Signature

From `XML:Union`, one overload:

```csharp
public static IStreamable<TKey, TPayload> Union<TKey, TPayload>(
    this IStreamable<TKey, TPayload> left,
    IStreamable<TKey, TPayload> right)
```

"Union is a temporal union that combines two streams of like schema"

## Parameters

- `left`: "Left source streamable for the operation." `right`: "Right source streamable for the
  operation." Both have the key type and the payload type of the result ("of like schema"). The
  sources state no other restriction. [XML:Union]

## Conventions (decided by the owner)

One, entered in `RULINGS.md` and entered here as a pointer to where its wording lives. Owner's
rulings that bind from elsewhere: RG1 (model C2: duplicates are kept), RG2 (model C3: an end edge
ends exactly one event), RG5 (M27 restated, with a permitted refusal and the ENCODING-PARITY
class) and RG6 (snapshot equality holds only between well-formed streams).

- **Convention RG37. Every event passes and counts add (A1): reading (a).** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG37 (Decides, item 1), and it stays there; the
  readings are in A1. Ruled by the owner, 2026-12-03 (answer recorded ~21:34, the first of two
  questions), as a CONVENTION. Entered here by item 2 of that answer. [`RULINGS.md` RG37]

## Rules

R1 to R4 are conditional. The sources do not choose among the readings of A1 (how counts
combine) or of A5 (whether events pass one for one), and each of these rules holds only under the
reading it names. Of A1, reading (a) now holds, by convention RG37 (decided by the owner,
2026-12-03; A1). A5 is still open: a rule that names A5(a) holds only under it, as before.

- **R1.** (Under A1(a) and A5(a).) Each logical event of `left` and each logical event of `right`
  gives exactly one output event. None is dropped and none is added. (inferred from "combines two
  streams"; the union inside GroupApply is "a union of data from NumBranchesL1 upstream inputs",
  done by a merger that "merges multiple streams into one", and no source says that it is this
  operator. The other readings: A1, A5.) [XML:Union; INT p.18]
- **R2.** (Under A1(a) and A5(a).) The output event has the lifetime `[Vs, Ve)`, the payload and
  the grouping key of its input event, exactly. (inferred from the signature, where both inputs
  and the result share `TKey` and `TPayload`, and from the summary, which names nothing as
  changed. CEDR07 lists "union, difference, groupby, and aggregates" among operators that follow
  view update semantics like "their relational counterparts", and says of them "we do not give
  formal definitions here"; that gives snapshots, not the boundaries of single events.)
  [XML:Union; CEDR07 p.10]
- **R3.** For every key `k` and time `t`, a payload is in the output snapshot for `k` at `t`
  exactly when it is in the snapshot of `left` or of `right` for `k` at `t`. That much is common
  to A1(a) and A1(b), and to A1(c) wherever it gives an output. How many times the payload is
  there is A1. Under A1(a) the output snapshot is the multiset sum of the two: a payload that is
  `m` times in the one and `n` times in the other is `m + n` times in the output. (inferred from
  "temporal union" and the definition of a snapshot; union is among the operators that follow M9.
  The sources do not choose the sum over the other readings of A1.)
  [XML:Union; INT p.1; CEDR07 p.10; model M7, M9, M10, M14]
- **R4.** (Under A1(a).) Duplicates are kept. Two events with equal key and payload, both from
  one input or one from each, are two elements of the output snapshot while both are alive, and
  under A5(a) two output events. (inferred from R3 for the snapshot, and from R1 for the count of output events under
  A5(a). Convention C2 and RG1 settle that a stream
  keeps duplicate events as separate elements; they do not say how Union combines the counts of
  its two inputs, which is A1.) [model M11, C2; `RULINGS.md` RG1]
- **R5.** `left` and `right` are treated alike: exchanging them changes no output snapshot.
  (inferred: every reading of A1 treats the two inputs alike.) The order of output events with
  equal sync time: A2.
- **R6.** Snapshot-equivalent inputs give snapshot-equivalent outputs. (inferred from R3, under
  A1(a) or A1(b), each of which makes the output snapshot a function of the input snapshots; see
  model M25 for inputs with duplicates.) [CEDR07 p.10; model M25]
- **R7.** (Edge input; M27, RG5.) The same logical events, on either input, given as intervals
  and as start and end edges give snapshot-equal output: "specifying the input as edge events
  instead of interval events has no real impact on the query result". RG5 adds that Union may
  instead refuse edge input with an error that names the cause; any other difference between the
  two encodings is an ENCODING-PARITY candidate where at least one form delivers output, as RG5
  scopes that class (scope points 2 and 5); where both forms fail, the pair is outside it, and an
  error that does not name the cause is recorded as scope point 5 says. The outputs compared must be well formed (RG6).
  [QWG p.26; model M5, M27; `RULINGS.md` RG5, RG6]
- **R8.** The output is in non-decreasing sync time order, across both inputs: the union is "a
  temporal union (maintaining timestamp order)", and a union "ensures that time order is
  maintained in the final result". TRILL14 says the like of the merge inside its map-reduce: each
  binary merge "reads sync-time values from the left and right input batches, and merges the data
  in sync-time order into a destination batch"; like INT p.18, it does not say that this merge is
  the public operator. The order among events with equal sync time, within one input
  or between the two: A2. [INT p.18; QWG p.18; INT p.2; TRILL14 p.8; model M6]
- **R9.** (When output appears.) Union does not produce an output event with sync time `t` before
  time has reached `t` on both inputs: until then the other input could still give an event with
  an earlier sync time (M17). "Output will not be produced unless data is received on both
  inputs"; a punctuation on a sparse input lets output through when that input is "combined, in a
  query, with another very dense stream". This limits when an event appears, not which events
  appear. (inferred; QWG p.27 speaks of multi-input queries and does not name Union.)
  [QWG p.27; model M17, M20]
- **R10.** (Control items.) A punctuation or a low watermark on either input gives no output data
  event. A punctuation is "a new type of non-data event" and "changes no snapshot" (M19); an
  event is data when it is a "start edge, end edge, or interval". (inferred; for a low watermark
  from `XML:CreateLowWatermark`, which takes a timestamp and no payload.) Which control items
  Union emits: A3. [QWG p.27; XML:IsData; XML:CreateLowWatermark; model M16, M19]

## Event form

Informational, and under A1(a) and A5(a) throughout; snapshot semantics establish none of it (A5).

- Each physical event leaves in the form in which it arrived: an interval event stays an interval
  event with the same `Vs` and `Ve`, a start edge stays a start edge, and an end edge stays an end
  edge. (inferred from R1, R2 and "merges multiple streams into one", said of the merger inside
  GroupApply; no source describes what the public operator does with each form.) [INT p.18]
- An end edge from one input ends, in the output, an open start edge with its key, start time and
  payload (C1). Where the other input has put an identical start edge in the output, the end edge
  ends one of the two and it does not matter which (C3, RG2); the output is then well formed
  whenever both inputs are. (inferred.) [model C1, C3; `RULINGS.md` RG2]
- Union does not merge, split or coalesce events: events that meet, from one input or from both,
  stay separate (R1). Under A5(b) it may.

## Edge cases

- **Empty input on both sides.** No output data events (R1).
- **One input empty.** Under A1(a) and A5(a), the complete logical output is the other input's
  events, unchanged (R1 to R3); under A1(b), duplicates within that one input may count once (A1).
  Until time advances on the empty input, by a punctuation or by completion (M21), none of it can
  be produced (R9).
- **Simultaneous timestamps.** Under A1(a) and A5(a) every event passes (R1). Their order is A2.
- **The same event on both inputs.** Under A1(a), two elements of the snapshot (R4); otherwise A1.
- **A start edge with no end edge.** Under A1(a) and A5(a) it passes; the output holds the event
  `[Vs, ∞)` (R2; M5).
- **Punctuation only.** No output data events (R10). Control items emitted: A3.

## Ambiguities

- **A1. Does every event pass, or is this a union of sets? Decided by RG37, reading (a).**
  Convention RG37 (decided by the owner, 2026-12-03): reading (a) holds, and readings (b) and
  (c) are set aside. Its wording is in `RULINGS.md` RG37 and is not restated here. The question
  as it stood before that ruling, its last sentence included: It matters wherever one key and
  payload are alive more than once at one time in the two inputs taken together: once on each
  input, or twice on one of them while the other has none. Reading (a): every event passes and
  counts add (R1, R3, R4). For: "combines two streams"; the merger of INT p.18, if it is this
  operator. Reading (b): such a payload is in the output snapshot once, or as often as in the
  input that has it more often. For: CEDR07 p.10 leaves union to its "relational counterparts",
  in an algebra written with sets, whose streams "don't allow duplicate payloads with overlapping
  valid time intervals"; it does not say that duplicates are merged, only that "A more general
  definition could be crafted to handle bag semantics". Reading (c): such inputs are outside the
  operator. For: `XML:IsDisjoint`, "States whether the two inputs of the union operation are
  considered to be disjoint"; it does not say what follows when they are not. Convention C2 and
  RG1 say that a stream keeps duplicates as separate elements; they do not say how Union combines
  the counts of two inputs, so they do not choose (a). No source states any of the three of the
  public operator, and none is taken here: R1 to R4 hold only under the reading each names.
- **A2. Order among events with equal sync time.** Model MA5. `XML:DeterministicWithinTimestamp`,
  a `public static bool` setting: "Multi-input operators are made deterministic within the same
  timestamp. Currently only done for union." It gives neither the setting's default nor the order
  it produces, and no source puts `left` before `right`. Reading (a): the order is not fixed, and
  output events of one sync time are compared as an unordered collection. Reading (b): with the
  setting on, some fixed order that the sources do not name. Reading (c): each input's own
  arrival order is kept, and only the interleaving of the two is open. No source chooses.
- **A3. Punctuations and low watermarks emitted.** Model MA4. No source names Union's. Reading
  (a): a punctuation only for time that both inputs have reached, at the lesser of the two inputs'
  times when it rises. Reading (b): every input punctuation forwarded with its timestamp. If it is
  forwarded at once while the other input is behind, data with an earlier sync time could follow
  it (M17); if it is held until the other input has reached its timestamp and all earlier output has
  been delivered, the order is kept, so
  that objection is to forwarding while Union can still produce data with a sync time below the
  punctuation's timestamp (`RULINGS.md` RG23). Reading (c): none, or some other plan. For low
  watermarks the sources say only that one "informs downstream operators, and the query consumer,
  of a global minimum time" (INT p.16), not how those of two inputs combine.
- **A4. `IsDisjoint`.** A property of the plan node, not a parameter of the method. No source
  says what "disjoint" means, who sets it, or whether it changes any result. Reading (a): it
  describes the inputs and changes no logical output. Reading (b): the output differs when it is
  set.
- **A5. Do events pass one for one, or may the output be reshaped?** Reading (a): each input
  event is one output event with its lifetime and its physical form (R1, R2, Event form). Reading
  (b): the output is only snapshot-equivalent to that: events that meet may be coalesced, an event
  may be split, and edges may leave as intervals or intervals as edges. "temporal union" and view
  update semantics (CEDR07 p.10) fix snapshots, not the boundaries or the form of events; the
  merger that "merges multiple streams into one" is described inside GroupApply (INT p.18), and no
  source says that it is this operator. No source chooses. Under (b), R3 still gives every output
  snapshot, as far as A1 allows.

## Source differences

- **C1.** INT p.18 says "strict sync-time order"; INT p.2 says non-decreasing. R8 follows model
  M6 (MC2).

## Sources consulted

- `XML:Union`, `XML:UnionPlanNode`, `XML:Kind`, `XML:IsDisjoint`,
  `XML:DeterministicWithinTimestamp`, `XML:IsData`, `XML:IsPunctuation`, `XML:CreatePunctuation`,
  `XML:CreateLowWatermark`, `XML:IsLowWatermark`.
- QWG p.18, p.25-29. INT p.1-2, p.5, p.15-18. ING p.2-5. BP p.2. TRILL14 p.4, p.6-8.
  CEDR07 p.10-11. All eight text sources searched for "union": the passages above are the only
  ones on a union of streams. TRILL14 p.8 speaks of a merge, not of a union (R8).
- `_temporal-model.md`, `RULINGS.md`, `Where.md`, `Select.md`, `AlterEventDuration.md`, `Join.md`;
  `PROCESS.md` sections 1 to 6 and `[withheld: SCHEMA.md]` for context only.
