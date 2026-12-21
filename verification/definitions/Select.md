# Select

Builds on `_temporal-model.md` (`M5` and the like) and `RULINGS.md` (`RG5`). `(inferred from ...)`
marks a rule that the cited text implies but does not state.

## Signature

From `XML:Select`, **S1** and **S2**, each "Performs a project over a streamable."

```csharp
public static IStreamable<TKey, TResult> Select<TKey, TPayload, TResult>(
    this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, TResult>> selector)
public static IStreamable<TKey, TResult> Select<TKey, TPayload, TResult>(
    this IStreamable<TKey, TPayload> source, Expression<Func<long, TPayload, TResult>> selector)
```

From `XML:SelectByKey`, the keyed forms **K1** and **K2**, each "Performs a project over a
streamable, relative to the grouping key."

```csharp
public static IStreamable<TKey, TResult> SelectByKey<TKey, TPayload, TResult>(
    this IStreamable<TKey, TPayload> source, Expression<Func<TKey, TPayload, TResult>> selector)
public static IStreamable<TKey, TResult> SelectByKey<TKey, TPayload, TResult>(
    this IStreamable<TKey, TPayload> source, Expression<Func<long, TKey, TPayload, TResult>> selector)
```

From `XML:Select`, **S3**, **S4** and **S5**, whose summaries and parameter descriptions are empty:

```csharp
public static IStreamable<TKey, TNew> Select<TKey, TOld, TNew>(
    this IStreamable<TKey, TOld> source, Expression<Func<TNew>> initializer,
    IDictionary<string, Expression<Func<TOld, object>>> newColumnFormulas = null) where TNew : new()
public static IStreamable<TKey, TNew> Select<TKey, TOld, TNew, TField1>(
    this IStreamable<TKey, TOld> source, Expression<Func<TNew>> initializer,
    Expression<Func<TNew, TField1>> fieldSelector1,
    Expression<Func<TOld, TField1>> fieldInitializer1) where TNew : new()
public static IStreamable<TKey, TNew> Select<TKey, TOld, TNew, TField1, TField2>(
    this IStreamable<TKey, TOld> source, Expression<Func<TNew>> initializer,
    Expression<Func<TNew, TField1>> fieldSelector1,
    Expression<Func<TOld, TField1>> fieldInitializer1,
    Expression<Func<TNew, TField2>> fieldSelector2,
    Expression<Func<TOld, TField2>> fieldInitializer2) where TNew : new()
```

Related and not defined here: `XML:SelectKey`, a method of `IShardedStreamable<TKey, TPayload>`
(`IShardedStreamable<TKey, TNewPayload> SelectKey<TNewPayload>(Expression<Func<TKey, TPayload,
TNewPayload>> selector)`, "Calculate new payloads based on old payloads and sharding keys"); and
`SelectMany` and `SelectManyByKey`, separate operators.

R1 to R12 are for S1, S2, K1 and K2, and are stated for a selector that is a function of its
arguments (A2). R13 is for S1. S3 to S5: R14 and A1 only.

For an input event `e` with key `k`, payload `p` and lifetime `[Vs, Ve)`, `f(e)` is `selector(p)`
(S1), `selector(Vs, p)` (S2), `selector(k, p)` (K1) or `selector(Vs, k, p)` (K2).

## Parameters

- `source`: "Source streamable for the operation." Any well-formed stream.
- `selector`: S1, "Expression over Payload that returns the new Payload."; S2, "Expression over
  StartTime and Payload that returns the new Payload."; K1, "Expression over Key and Payload, that
  returns the new Payload."; K2, "Expression over StartTime, Key, and Payload, that returns the new
  Payload." It "should, like Where, be stateless". The sources state no other restriction.
  [XML:Select; XML:SelectByKey; QWG p.8]
- `initializer`, `newColumnFormulas`, `fieldSelectorN`, `fieldInitializerN`: no description (A1).

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Conventions (decided by the owner)

None yet for this operator. Binding from elsewhere: model C1, C2 and C3 (`RULINGS.md` RG1, RG2),
and the owner's ruling RG5, which restates M27 and adds a permitted refusal and the
ENCODING-PARITY class. RG5's status there is: confirmed by two reviewing models of one family, not the
author's (`[withheld: reviews/definitions/CONFIRM-rg56.md]`, 2026-11-25). So what R10 takes from RG5 alone is no
longer provisional.

## Rules

- **R1.** Each input logical event gives exactly one output event; none is dropped or added.
  Select is a "per-event transformation"; its result is "a new stream consisting of records
  (tuples) of a new type", each computed from "the corresponding record from the original stream";
  its plan node is "function application to all input rows". [QWG p.8; INT p.9; XML:SelectPlanNode]
- **R2.** The output event's payload is `f(e)`. [XML:Select; XML:SelectByKey; QWG p.8]
- **R3.** The output event keeps the lifetime `[Vs, Ve)` exactly. Projection gives
  "(e.Vs, e.Ve, f(e.Payload))"; "since Where and Select are not temporal", the timestamp columns
  are "simply pointer-swung to output batches in constant time". (For S2 and K2 inferred: those
  passages describe a selector over the payload alone; every selector here "returns the new
  Payload" and no time.) [CEDR07 p.10 Def. 7; TRILL14 p.5; XML:Select; XML:SelectByKey]
- **R4.** The output event keeps its grouping key. (inferred from the return type, whose `TKey` is
  the source's, and from the key being stored beside the payload.) [XML:Select; XML:SelectByKey;
  INT p.6; model M13]
- **R5.** What a selector may read. S1: the payload only. S2: the payload and the start time. K1:
  the payload and the key. K2: all three. No overload gives the selector the end time, the sync
  time, the physical form or any other event. (inferred from the selectors' types and the
  parameter descriptions.) [XML:Select; XML:SelectByKey]
- **R6.** The start time is `Vs`, the start of the lifetime the logical event has on entering
  Select, whatever its physical form. Interval event: `Vs`. Point event `[t, t + 1)`: `t`. Start
  edge: `Vs`. End edge: the `Vs` of the event it ends, which it carries; not its sync time `Ve`.
  After `Chop`, `Select((origStartTime, e) => ...)` gives each piece "the beginning of the new
  lifetime after chopping". An event's start time is "the start time of the logical event interval
  for this event"; end edges "have start times, end times, and payloads". (For the end edge
  inferred: no source describes S2 or K2 on one; see A3.)
  [QWG p.20, p.25; XML:StartTime; model M4, M5, M28]
- **R7.** The key (K1, K2) is the stream's grouping key: `Empty` on an ungrouped stream, and
  inside a `GroupApply` sub-query the compound key of `GroupApply.md` R4. (inferred from `TKey`
  and "relative to the grouping key".) [XML:SelectByKey; model M12]
- **R8.** (S1, K1.) For every key `k` and time `t`, the output snapshot is the multiset of
  `f` over the input snapshot, one element for each element; equal results stay separate
  elements. (inferred from R1 to R4.) [CEDR07 p.10 Def. 7; model M7, M9, M11, C2]
- **R9.** (S2, K2.) These are defined on events, not snapshots: they can tell inputs of kind M24(b)
  apart, since each chopped piece gets its own start time (R6). They do not tell kind M24(a)
  apart where both forms deliver well-formed output (R10; `RULINGS.md` RG6). [QWG p.20; model M26]
- **R10.** (Edge input; M27, RG5.) For S1, S2, K1 and K2 (S3 to S5: A1), an event given as a start
  edge and an end edge gives the same logical output as the same event given as the interval `[Vs, Ve)`: one event
  `[Vs, Ve)` with key `k` and payload `f(e)`, where S2 and K2 compute `f(e)` from `Vs` (R6). A
  start edge with no end edge gives `[Vs, ∞)` with payload `f(e)`. "specifying the input as edge
  events instead of interval events has no real impact on the query result". RG5 adds: Select may
  instead refuse edge input with an error that names the cause; different results for the two
  encodings, or an error that does not name the cause, is an ENCODING-PARITY candidate defect
  where at least one form delivers output, as RG5 scopes that class (scope points 2 and 5); where
  both forms fail, the pair is outside it, and an error that does not name the cause is recorded
  as scope point 5 says.
  [QWG p.26; model M5, M27; `RULINGS.md` RG5]
- **R11.** (The output end edge.) The output event of R10 is one event with one payload. When it
  leaves as a start edge and an end edge, the end edge carries `Vs` and a payload value-equal to
  the one its start edge was given, `f(e)`, so that it ends that start edge (C1) and only one
  (C3). An input end edge has its start edge's key and start time. With no payload comparer supplied,
  its payload is value-equal to its start edge's (M4; model C1), so a selector that gives value-equal
  results for value-equal payloads gives a payload value-equal to `f(e)`; with a supplied payload
  comparer, which payload equality matches the input end edge to its start edge is open (MA8). (These
  sentences are corrected by ruling of 2026-12-17: it read "An input end edge has its start edge's key, start time
  and payload (M4), so a selector applied to those gives that payload.") An output end edge with any other payload, such as one
  computed from `Ve`, does not end its own start edge, which then stays open unless another end edge
  matches it. If the end edge matches no start edge, the output is not well formed (`RULINGS.md`
  RG6); otherwise the logical output that results must satisfy R10. (inferred from M4, M5, C1 and C3; with a user-supplied comparer, MA8.)
  [QWG p.25; model M4, M5, C1, C3; `RULINGS.md` RG2]
- **R12.** Output events leave in the order in which their input events arrived, each at its
  input's sync time, so in non-decreasing sync time order. The sources describe no delay. (inferred
  from R3 and the operator described: one output row for each input row, control fields handed
  on.) [TRILL14 p.5; INT p.2, p.11; model M6]
- **R13.** A `select` clause in LINQ comprehension syntax is S1: the syntax "adds no expressiveness
  to the query language". [QWG p.9]
- **R14.** (S3 to S5.) Their expressions take the old payload (`Func<TOld, TField1>`, `Func<TOld, object>`), the
  new payload (the field selectors of S4 and S5: `Func<TNew, TField1>`, `Func<TNew, TField2>`) or
  nothing (`Func<TNew>`): no start time and no key. The key type is unchanged.
  (inferred from the declarations.) [XML:Select]

## Event form

- Each physical event leaves in the form in which it arrived: an interval event stays one with the
  same `Vs` and `Ve`, a start edge stays a start edge, an end edge stays an end edge at the same
  sync time. (inferred: "for each row it creates a new value by applying the user-supplied function
  to the payload", with the timestamp columns handed on. Both passages describe S1; none describes
  the operator for S2, K1 or K2.) [INT p.11; TRILL14 p.5]
- Select never merges, splits or coalesces events: events that meet and get equal payloads stay
  separate (R1).

## Edge cases

- **Empty input.** No output data events (R1).
- **Simultaneous timestamps.** Each event is transformed on its own; arrival order is kept (R12).
  The input's own order at equal sync time is MA5.
- **A start edge with no end edge.** One output event `[Vs, ∞)` with payload `f(e)` (R10).
- **Punctuation only.** No output data events (R1). Punctuations: A4.
- **A selector that throws.** A5.
- **A selector whose result depends on the start time (S2, K2).** Events with equal payloads and
  different starts can get different payloads, where the selector tells the starts apart (R9). An event given as edges has as its logical result
  the payload computed from `Vs` (A3; model M27); its end edge carries a payload value-equal to it
  (R11). (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "An
  event given as edges gets the payload computed from `Vs` on both edges, never from `Ve` (R6,
  R10, R11).")

## Ambiguities

- **A1. What S3, S4 and S5 compute.** `XML:Select` gives them no text, and no prose source mentions
  them. Reading (a): the output payload is the value of `initializer` with each field picked by a
  `fieldSelectorN`, or named by a key of `newColumnFormulas`, set to its formula applied to the old
  payload. Reading (b): as (a), and fields of `TNew` named like fields of `TOld` are also copied
  (the name `newColumnFormulas` suggests that columns which are not new carry over). Reading (c):
  not defined. No source says. If they are functions of the old payload, R1 to R4,
  R8 and R10 to R12 hold for them (inferred).
- **A2. A selector that is not a function of its arguments, and how often it runs.** QWG p.8 says
  only that it "should" be stateless. Reading (a): once for each physical row, so once each for a
  start edge and its end edge ("for each row", INT p.11). Reading (b): once for each logical
  event. Reading (c): any number of times. No source makes a count a promise. Under (a) such a
  selector could give an end edge a payload other than its start edge's (R11); no source covers
  this.
- **A3. What S2 and K2 hand the selector at an end edge.** Reading (a): `Vs` (R6). Reading (b):
  the end edge's sync time `Ve`. Reading (c): edge input is refused. For (a): the parameter is
  named "StartTime"; `XML:IncludesStartEdge` says the selector "has access to the start edge of
  events"; `XML:CreateEnd` calls an end edge's second time the "Original start timestamp of the
  event". For (b): no source; it arises only because an end edge "has SyncTime=Ve and
  OtherTime=Vs" (INT p.1). No source describes what S2 or K2 hands the selector at an end edge. The model fixes the result, not the
  mechanism: M27 excludes the output of (b) where using `Ve` changes the logical result from that for the
  interval (corrected by ruling of 2026-12-17: it read "M27 excludes the output of (b) for a selector whose
  value changes with the time")
  (R10, R11); RG5 permits (c) with an error that names the cause.
- **A4. Punctuations.** Model MA4. Select drops no data (R1), so the lulls of `Where.md` A1 do not
  arise from it. Reading (a): each input punctuation is forwarded unchanged and none is added.
  Reading (b): another frequency or other timestamps. No source names Select's punctuations.
- **A5. A selector that throws, and nulls.** No source says what follows when a selector throws,
  for any event form. A null payload cannot enter through the ingress of model M31; no source says
  what Select does with one that reaches it otherwise, or with a selector that returns null.

## Source differences

- **C1.** `XML:IncludesKey` has the summary of `XML:IncludesStartEdge` word for word. No rule
  depends on it.
- **C2.** QWG p.8 describes Select's expression as one that, "given a payload, returns another
  payload", and TRILL14 p.5 calls Select "not temporal"; S2 and K2 also read a time (QWG p.20).
  R3 and the Event form mark what rests on the payload-only description.

## Sources consulted

- `XML:Select`, `XML:SelectByKey`, `XML:SelectKey`, `XML:SelectMany`, `XML:SelectManyByKey`,
  `XML:SelectPlanNode`, `XML:Selector`, `XML:IncludesKey`, `XML:IncludesStartEdge`,
  `XML:StartTimeSelector`, `XML:StartTime`, `XML:CreateStart`, `XML:CreateEnd`, `XML:StreamEvent`,
  `XML:GroupSelectorInput`, `XML:AlterEventLifetime`.
- QWG p.4, p.8-9, p.20-22, p.25-27. INT p.1-2, p.6, p.9-12, p.15-16. TRILL14 p.3-5.
  CEDR07 p.10 (Definitions 7 and 11). BP, HA: searched; nothing on Select.
- `_temporal-model.md`, `RULINGS.md`, `Where.md`, `GroupApply.md`, `AlterEventDuration.md`;
  `Join.md` and `Count.md` (selector and edge passages); `PROCESS.md` sections 1 to 6 and
  `[withheld: SCHEMA.md]` for context only.
