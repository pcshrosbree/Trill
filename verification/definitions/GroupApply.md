# GroupApply

Builds on `_temporal-model.md` (`M7` and the like), `Count.md` and `Sum.md`. `(inferred from
...)` marks a rule that the cited text implies but does not state. Scope: `source` is an
ungrouped stream (`TOuterKey` is `Empty`). A grouped `source` and nested calls: R15 only.

## Signature

From `XML:GroupApply`, two overloads, each with the summary "Performs a group and apply
operation on the stream."

**G1**, with a result selector:

```csharp
public static IStreamable<TOuterKey, TResult> GroupApply<TOuterKey, TPayload, TInnerKey, TBind, TResult>(
    this IStreamable<TOuterKey, TPayload> source,
    Expression<Func<TPayload, TInnerKey>> keySelector,
    Func<IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TPayload>,
         IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TBind>> applyFunc,
    Expression<Func<GroupSelectorInput<TInnerKey>, TBind, TResult>> resultSelector)
```

**G2**, without one:

```csharp
public static IStreamable<TOuterKey, TResult> GroupApply<TOuterKey, TPayload, TInnerKey, TResult>(
    this IStreamable<TOuterKey, TPayload> source,
    Expression<Func<TPayload, TInnerKey>> keySelector,
    Func<IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TPayload>,
         IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TResult>> applyFunc)
```

R1 to R5 and R8 to R16 apply to both overloads. R6 applies to G1, R7 to G2. R17 is about
`GroupAggregate`.

## Parameters

- `source`: the input stream.
- `keySelector`: computes a group key from a payload. "The expression in the first parameter
  evaluates, for each event, which partition that event goes to." [QWG p.18; XML:GroupApply]
- `applyFunc`: the sub-query, a function from a stream to a stream, "the per-group operation".
  Its input and its result have the same grouping key type. [TRILL14 p.3; XML:GroupApply]
- `resultSelector` (G1): computes the output payload from the group key and a payload of the
  sub-query's result. The key comes in a `GroupSelectorInput<TInnerKey>`, "The type that is used
  to hold the key introduced by a grouping operator". Its `Key` is taken to be the `XML:Key`
  entry declared beside it, "The key value for the grouping" (the entry does not name its
  type). [XML:GroupSelectorInput; XML:Key; QWG p.18]

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there. The grain at which each open
user function is waived: `RULINGS.md` RG48 (ruled by the owner, 2026-12-08 and 2026-12-09).

## Conventions (decided by the owner)

One, entered in `RULINGS.md` and entered here as a pointer to where its wording lives: convention
RG46. (This section: added by ruling of 2026-12-05, for `RULINGS.md` RG35, Decides, item 1.)
(Added by ruling of 2026-12-11: two more conventions, RG49 and RG50, entered the same way, after RG46.)

- **Convention RG46. For a key of type `int`, with no comparer supplied by the caller, two keys
  are equal exactly when they are the same integer value (A1, for `int` keys only). Added by
  ruling of 2026-12-05.** A pointer, not a restatement: the wording is in `RULINGS.md` RG46
  (Decides, item 1), and it stays there; the point it answers is A1, and the opening of the
  Rules points to it. Ruled by the owner, 2026-12-05 (his ruling of 16:18, point 5), and a
  CONVENTION by that ruling: both checkers found it not derived from the sources (RG46, Basis).
  A1 stays open for every other key type (RG46, Decides, item 2). [`RULINGS.md` RG46]
- **Convention RG49. For a key of type `string` that is not null, with no comparer supplied by
  the caller, two keys are equal exactly when they are the same sequence of UTF-16 code units
  (A1, for a non-null `string` key only). Added by ruling of 2026-12-11.** A pointer, not a
  restatement: the wording is in `RULINGS.md` RG49 (heading, and Decides, items 1 and 2), and
  it stays there; the point it answers is A1, and the opening of the Rules points to it. Ruled by
  the owner, 2026-12-11 (his ruling of 11:48, item 1), and a CONVENTION by that ruling, which is its
  ground (RG49, Basis). A1 stays open for a null `string` key and for every other key type (RG49,
  heading). [`RULINGS.md` RG49]
- **Convention RG50. For a key whose type is a tuple, or a struct whose only state is public
  fields, each member (an item of the tuple, a public field of the struct) being of type `int`
  or `string`, with no comparer supplied by the caller and, for a struct, no equality defined by
  the struct itself, two keys are equal exactly when every member is equal, member by member: an `int`
  member as RG46 says, a `string` member as RG49 says (A1, for such keys only). Added by ruling
  of 2026-12-11.** A pointer, not a restatement: the wording is in `RULINGS.md` RG50 (heading,
  and Decides, items 1, 2, 3 and 5), and it stays there; the point it answers is A1, and the
  opening of the Rules points to it. Ruled by the owner, 2026-12-11 (his rulings of 11:48, item 2,
  and 17:57, item 2), and a CONVENTION by that ruling, which is its ground (RG50, Basis). A1
  stays open for a struct with any other state, a property among them, and for every other key
  type (RG50, heading). [`RULINGS.md` RG50]

## Rules

`g(e)` is `keySelector(e.payload)`. For a key value `k`, the sub-stream `source_k` is the events
of `source` with `g(e)` equal to `k`. When two key values are equal is A1. (Added by ruling of
2026-12-05: for a key of type `int`, with no comparer supplied by the caller, A1 is answered by
convention RG46: two keys are equal exactly when they are the same integer value. For every other
key type A1 stays open. A pointer, not a restatement: the wording is in `RULINGS.md` RG46.)
(Added by ruling of 2026-12-11: for a non-null `string` key, A1 is answered by convention RG49:
two keys are equal exactly when they are the same sequence of UTF-16 code units. For a key that is
a tuple, or a struct whose only state is public fields, with members of type `int` or `string`, it
is answered by convention RG50: member by member. Each holds with no comparer supplied by the
caller, and RG50, for a struct, also with no equality defined by the struct itself. Pointers, not
restatements: the wording is in `RULINGS.md` RG49 and RG50.)

- **R1.** Each input data event belongs to exactly one group, that of `g(e)`: GroupApply
  "partitions an input stream according to a partitioning expression". [QWG p.18; TRILL14 p.6]
- **R2.** In its group an event keeps its payload, its lifetime and its physical form. (inferred:
  grouping is done by "a stateless Group operator that computes and materializes a grouping key
  for each event in the data-batch"; "it adds two columns to each data-batch", the key and its
  hash.) [TRILL14 p.6]
- **R3.** The sub-query is logically run once for each distinct key value, on that key's
  sub-stream. "Logically, GroupApply executes the given sub-query on each sub-stream
  corresponding to each distinct key, as determined by the grouping key selector." "Logically,
  the sub-query is executed on every substream consisting of events with the same distinct value
  of the key." "For each partition, the streaming subquery described in the second parameter is
  run." [TRILL14 p.6; INT p.17; QWG p.18]
- **R4.** What `applyFunc` receives is one grouped stream that holds every input event, with the
  payload type unchanged and with grouping key `CompoundGroupKey<Empty, TInnerKey>`, made of the
  outer key and `g(e)`. That type "Represents key value for a nested group apply branch"; of its
  outer part, "Where there is no containing branch, this is Empty". Two entries declared beside
  it, taken to be its fields (they do not name their type), read "The value of the outer
  grouping key" and "The value of the inner grouping key". The operators
  of the sub-query act per key (model M14), which gives R3: the sub-query "is executed on the
  resulting" grouped stream, and "All our operators are designed to accept and produce such
  grouped streams." (That the two descriptions are the same thing is inferred.)
  [XML:GroupApply; XML:CompoundGroupKey; XML:outerGroup; XML:innerGroup; TRILL14 p.6; model M12]
- **R5.** Time is common to all groups: "There is a single timestamp domain across all groups.
  In other words, passage of time occurs across all groups and not on a per-group basis." So what
  an event or a punctuation of the source says about time (model M17, M32) holds for every
  group's sub-stream, and not only for the group the event belongs to. (the second sentence is
  inferred.) (Corrected by the advisor's adjudication of 2026-12-19 08:20 under the owner's word
  of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 12; it read:
  "So an event or a punctuation of the source moves time forward in every group's sub-stream.")
  [INT p.2; model M12]
- **R6.** (G1.) Each event that the sub-query outputs for group `k`, with payload `b`, gives one
  output event with payload `resultSelector(x, b)`, where `x.Key` is `k`, and with the same
  lifetime. "The third parameter is a selector that takes each output event from the streaming
  subquery and combines it with the return value of the partitioning function for that stream".
  "The result selector allows the reintroduction of the grouping key to the output in case it
  has been lost in the apply function." (That the lifetime is unchanged is inferred: the
  selector receives only the key and the payload.) [QWG p.18; XML:Reduce; XML:GroupApply]
- **R7.** (G2.) Each event that the sub-query outputs gives one output event with the same
  payload and lifetime. The group key is not in the output unless that payload carries it.
  (inferred from the signature, which has no selector.) [XML:GroupApply; TRILL14 p.3]
- **R8.** The output is the union of the groups' results, as one stream with the grouping key of
  `source`: "The results are then combined with a union operation"; "We finally add an Ungroup
  operator to remove the grouping key and exit the GroupApply context." So the output snapshot
  at `t` is the multiset union, over all `k`, of the snapshot at `t` of group `k`'s result after
  R6 or R7. Equal results of different groups stay separate elements. (the last two sentences
  are inferred.) [QWG p.18; TRILL14 p.6; INT p.18; model M11]
- **R9.** The output is in non-decreasing sync time order: the union "ensures that time order is
  maintained in the final result". [QWG p.18; INT p.18; model M6]
- **R10.** A key value that no input event has forms no group and gives no output. (inferred
  from R3 and "for every distinct value of the key". It holds for a sub-query that gives no
  output for an empty input, as every operator defined in these files does.) [INT p.17]
- **R11.** (Count.) In `GroupApply(keySelector, s => s.Count(), (x, c) => f(x, c))`: for every
  key value `k` and time `t` at which the snapshot of `source_k` is not empty, for a count within
  `Count.md` A5's range (beyond it, `Count.md` A5), the output snapshot at `t` holds exactly one
  element from group `k`, `f(x, n)` with `x.Key` = `k` and `n` the number of elements of that
  snapshot; where it is empty, none. Within that range `n` is never zero. ("`n` is never zero":
  corrected by the advisor's adjudication of 2026-12-19 08:46 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 4; it read: "no
  group outputs zero", which a `resultSelector` that returns zero contradicts.) (Corrected by the
  advisor's adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 5; it read: "for every key value
  `k` and time `t` at which the snapshot of `source_k` is not empty, the output snapshot at `t`
  holds exactly one element from group `k`, `f(x, n)` with `x.Key` = `k` and `n` the number of
  elements of that snapshot; where it is empty, none. No group outputs zero.")
  Under G2 the element is `n` itself (R7).
  `s.Aggregate(w => w.Count())` gives the same. (inferred from R3, R6 and `Count.md` R1, R2,
  R10.) [TRILL14 p.3, p.6-7; `Count.md`]
- **R12.** (Sum.) The same, without R11's count range and its sentence "Within that range `n` is
  never zero" (quoted by the advisor's adjudication of 2026-12-19 09:03 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0903-pinai-r2-h1-h8-round3-last.md]`, point 6; it
  read: "its sentence on `n`"), with
  `s.Sum(selector)` and the sum of `Sum.md` R1 over the snapshot of `source_k`, on the inputs for
  which that R1 is stated (elsewhere, `Sum.md` A3 and A4) (corrected by the advisor's adjudication
  of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 5; it read: "and the sum of `Sum.md`
  R1 over the snapshot of `source_k`:"; "without R11's count range and its sentence on `n`," added
  by the advisor's adjudication of 2026-12-19 08:46 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 11): "each group within a
  Group & Apply may have a different running sum". An operator
  that rewrites lifetimes may come first in the sub-query, as in
  `s.HoppingWindowLifetime(3600, 3600).Sum(e => e.Timeslice)`; the aggregate then sees each
  group's rewritten events. (inferred from R3, R6 and `Sum.md` R1, R2.)
  [UDA p.2; QWG p.18; HA p.1; `Sum.md`]
- **R13.** (Aggregates, timing.) By R5 and `Count.md` R13, a group's value that begins at `T` is
  output once time has moved past `T` through an event of any group or a punctuation. (inferred.)
  [INT p.2; TRILL14 p.7]
- **R14.** Batching does not change the logical output: "Note that batching in Trill is purely
  physical"; "GroupApply is no different." Execution on several cores is described as another
  way of carrying out the same logical operation: GroupApply "gets transparently rewritten by
  our compiler into Map and Reduce", where the reduce fragment "is logically executed for each
  distinct value of the specified grouping key". So the logical output (the snapshots of R8)
  does not depend on the number of cores. (the last sentence is inferred; no source states it.)
  This rule says nothing of when output is delivered (model M30), or of the order of output
  events with equal sync time (A2). [BP p.2; TRILL14 p.8; INT p.17; model M19]
- **R15.** (Outside the scope.) On a grouped `source`, or inside another sub-query, the groups
  are pairs of outer key and `g(e)`, and the output has the outer key: "Group creates a nested
  key, consisting of the original and the new grouping keys, which gets un-nested at the
  Ungroup." [TRILL14 p.6; XML:GroupApply]
- **R16.** (A user-defined aggregate in the sub-query.) The groups' aggregations are independent
  of one another, but one aggregate object may serve them all: "the framework may share the same
  instance across several independent aggregations in a Group & Apply". R3 therefore holds for
  an aggregate that keeps all its mutable state in its state object: "Class instance variables
  must not be used for mutable state", and "Only state that is constant throughout a Group &
  Apply may be stored as instance variables." An aggregate that breaks this is not covered.
  (the last sentence is inferred.) [UDA p.1]
- **R17.** (`GroupAggregate`.) `source.GroupAggregate(keySelector, aggregate, merger)` has the
  logical output of `source.GroupApply(keySelector, s => s.Aggregate(aggregate), merger)`. Its
  entry gives it the three steps of R1, R3 and R6: it "Groups input events by a key selector and
  applies an aggregate on each group", and `merger` is "An expression describing how to merge
  the grouping key and the result of the aggregation into a result payload". Its types are
  those of G1: the aggregate is built on a `Window<CompoundGroupKey<TOuterKey, TInnerKey>,
  TInput>`, and `merger` takes a `GroupSelectorInput<TInnerKey>`. The overloads with several
  aggregates apply "multiple aggregates on each group" in the same way. Which merger the `merger`
  of those overloads stands in for is open, with no answer here: "in the same way" fixes neither
  its parameters nor the equivalent GroupApply form, and each `Aggregate` overload with several
  aggregates has a `merger` of its own (`Aggregate.md`, G2 to G15). (The last sentence: clarified
  by ruling of 2026-12-09, `RULINGS.md` RG48.) (inferred: no source
  states the equivalence in one sentence; the rule sets what `XML:GroupAggregate` says of that
  operator beside R1, R3 and R6, and `Aggregate` "Applies an aggregate to snapshot windows on
  the input stream". It speaks of snapshots only; physical events are A6.)
  [XML:GroupAggregate; XML:Aggregate; XML:GroupApply]

## Event form

- GroupApply emits the events its sub-query emits, with the payload of R6 or R7 and the key of
  `source`. Lifetimes and physical forms are the sub-query's. (inferred: the last steps are
  described only as "an ungroup operation that unpeels the grouping key" and a merge "into a
  single output stream in temporal order".) [INT p.18; TRILL14 p.6]
- Under G1 an end edge gets `resultSelector(x, b)` too, with `x.Key` its group's key (R6). With a
  selector that gives the same answer for value-equal payloads and no user-supplied payload
  comparer it matches its start edge; with one: model MA8. Where a key comparer equates keys that
  differ, which of them `x.Key` holds is open (A1); there, under the conditions of the sentence
  before, the match is stated for a selector that gives the same answer whichever of them `x.Key`
  holds, and is otherwise open. (inferred from QWG p.25.) ("with `x.Key` its group's key (R6)" and
  a sentence on a key comparer: added by the advisor's adjudication of 2026-12-19 10:01 under the
  owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1001-c9a-groupapply-event-form-x-key.md]`. That sentence corrected by
  the advisor's adjudication of 2026-12-19 10:30 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1030-pinaj-r1-not-clean-texts.md]`, row 2; it read: "Where a key
  comparer equates keys that differ, which of them `x.Key` holds is open (A1), and the match is
  open with it." The words "under the conditions of the sentence before," added by the advisor's
  adjudication of 2026-12-19 10:52 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1052-pinaj-r2-not-clean-round3-last.md]`, point (a).)
  ("that gives the same answer for value-equal
  payloads": corrected by the advisor's adjudication of 2026-12-19 09:03 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0903-pinai-r2-h1-h8-round3-last.md]`, point 5; it
  read: "that is a pure function".) (Corrected by the advisor's adjudication of 2026-12-19 08:46 under the owner's
  word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`,
  point 5; it read: "With a selector that is a pure function it matches its start edge.")
- Results are not coalesced across groups or within one (R8).
- With a sub-query whose last operator is `Count` or `Sum`, the form within each group is that
  aggregate's own (`Count.md`, `Sum.md`); an operator after the aggregate gives its own form (the
  first bullet). (Corrected by the advisor's adjudication of 2026-12-19 09:57 under the owner's
  word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0957-plan-pin-after-ai-and-formal-next.md]`,
  point C5, and again by the advisor's adjudication of 2026-12-19 10:30 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-1030-pinaj-r1-not-clean-texts.md]`, row 4. It read at
  first: "With an aggregate sub-query, the form within each group is that of `Count.md` and
  `Sum.md`."; after 09:57: "With a sub-query whose last operator is the aggregate, the form within
  each group is that of `Count.md` and `Sum.md`; an operator after the aggregate gives its own
  form (the first bullet).")

## Edge cases

- **Empty input.** No groups, no output data events (R10).
- **Simultaneous timestamps.** Events with the same sync time go each to its own group (R1). The
  order of the groups' outputs at one sync time is A2.
- **Intervals touching at a boundary.** In one group, the sub-query's own rule applies. In
  different groups they do not interact (R3).
- **A single event.** One group; the sub-query runs on a stream of that one event.
- **Punctuation only.** No groups and no output data events. Punctuations emitted: A3.
- **A group whose events all end.** With a sub-query whose last operator is `Count` or `Sum`, any
  output of the group ends where the last event its aggregate sees ends, and no zero follows (R11,
  R12). ("With a sub-query whose last operator is `Count` or `Sum`," in place of "With `Count` or
  `Sum`": by the advisor's adjudication of 2026-12-19 10:52 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-1052-pinaj-r2-not-clean-round3-last.md]`, point (b).) A later
  event with an equal
  key value belongs to the same group (R1). Where the events the group's aggregate sees leave a
  gap, the group's output starts again where they resume, under the conditions of R11 and R12
  (all values null: `Sum.md` R15). (Corrected a third time by the advisor's adjudication of
  2026-12-19 09:57 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0957-plan-pin-after-ai-and-formal-next.md]`, point B; it
  read: "A later event with an equal key value belongs to the same group (R1) and its output
  starts again, under the conditions of R11 and R12 (all values null: `Sum.md` R15).")
  (Corrected again by the advisor's adjudication of
  2026-12-19 09:03 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0903-pinai-r2-h1-h8-round3-last.md]`, point 4; it read: "any output of
  the group ends where its last event ends", and "under the conditions of R11 and R12." ended the
  case.) (Corrected by the advisor's adjudication of 2026-12-19 08:46 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 2; it
  read: "With `Count` or `Sum` the group's output ends where its last event ends, and no zero
  follows (R11, R12). A later event with an equal key value belongs to the same group (R1) and its
  output starts again.")

## Ambiguities

- **A1. When are two group keys equal?** (Answered for `int` keys by convention RG46; this
  parenthesis is added by ruling of 2026-12-05. For a key of type `int`, with no comparer
  supplied by the caller, two keys are equal exactly when they are the same integer value: the
  wording is in `RULINGS.md` RG46 (Decides, item 1). It is a CONVENTION by that ruling: both
  checkers found it not derived from the sources. By their finding reading (a) gives that
  equality, readings (b) and (c) do not establish it, and no reading gives a different equality
  for `int` (RG46, Does not decide). The entry names no reading as chosen. This point stays open
  for every other key type. The text below is as it stood.)
  (Answered also for a non-null `string` key by convention RG49, and for a key that is a tuple,
  or a struct whose only state is public fields, with members of type `int` or `string`, by
  convention RG50; this parenthesis is added by ruling of 2026-12-11. Each holds with no comparer
  supplied by the caller, and RG50, for a struct, also with no equality defined by the struct
  itself. The wording is in `RULINGS.md` RG49 and RG50 (headings, Decides and Does not decide).
  Each is a CONVENTION by that ruling, which is its ground. The entries name no reading of A1 as
  chosen (RG49 and RG50, Does not decide). This point stays open for a null `string` key, for a
  struct with any other state, a property among them, and for every other key type.)
  The sources say "each distinct key" (TRILL14 p.6) and
  "the same distinct value of the key" (INT p.17); no overload takes a comparer. Reading (a):
  the default equality of `TInnerKey`. Reading (b): a comparer the caller attached to the stream
  or the type is used when there is one: `XML:EqualityComparer` "Sets a selected-substream
  equality comparer for the stream. Multiple of these can be set for various selectors". Reading
  (c): the key equality comparer of the grouped stream, as `Join.md` R15 takes for Join; that
  convention was decided for Join and is not extended here. Readings (b) and (c) overlap where
  the key type supplies its own comparer: both `XML:EqualityComparer` and
  `XML:KeyEqualityComparer` say "For a schema-level equality comparer, implement the interface
  IEqualityComparerExpression". Also open: whether null is a key value, an error, or dropped;
  if it is a key value, whether all events with a null key form one group; and, when a comparer
  equates keys that differ, which of them `x.Key` holds. Open as well, with no answer: what the
  groups are under a comparer that is not an equivalence (reflexive, symmetric and transitive);
  no source says. (The last sentence: clarified by ruling of 2026-12-09, `RULINGS.md` RG48.)
- **A2. Order of outputs with equal sync time.** Model MA5. Reading (a): not fixed. Reading (b):
  fixed by the union: `XML:DeterministicWithinTimestamp` says "Multi-input operators are made
  deterministic within the same timestamp. Currently only done for union." No source says in
  which order groups come.
- **A3. Punctuations.** Model MA4. No source says whether GroupApply forwards the punctuations
  of `source`, forwards those of the sub-query's result, emits punctuations of its own only
  when time advances, or emits them at another frequency (INT p.16: the frequency of
  punctuations can differ after an operator). The sources exclude none of these.
- **A4. Selectors.** No source says how often `keySelector` or `resultSelector` is evaluated, or
  covers one that throws or is not a pure function. An end edge is assigned by its own payload;
  with a `keySelector` that gives the same key for value-equal payloads and no user-supplied
  payload comparer it goes to its start edge's group (inferred). ("and no user-supplied payload
  comparer": added by the advisor's adjudication of 2026-12-19 08:46 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 5.
  "that gives the same key for value-equal payloads": corrected by the advisor's adjudication of
  2026-12-19 09:03 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0903-pinai-r2-h1-h8-round3-last.md]`, point 5; it read: "with a pure
  `keySelector`".) Which start edge is its
  own where the user has supplied a payload comparer: model MA8. (A pointer added by the advisor's
  adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 9.) A null payload: M31.
- **A5. A sub-query whose result does not come from its parameter** (it ignores it, or reads
  another stream). A limit of scope, not a choice between readings: `XML:GroupApply` types
  `applyFunc` as any function from a grouped stream to a grouped stream and says of the
  operator only "Performs a group and apply operation on the stream"; the prose sources
  describe only a sub-query run "on each sub-stream" (TRILL14 p.6). R3 to R13 are stated for a
  sub-query whose result is computed from its parameter.
- **A6. `GroupAggregate`: physical events.** (The logical question was withdrawn in round 2 of
  the fold: settled as R17 by `XML:GroupAggregate`, whose summary and `merger` entry give the
  operator the steps of R1, R3 and R6. The reading set aside, that the equivalence is not
  established, named no other logical output.) Still open: whether `GroupAggregate` and the
  GroupApply form of R17 give the same physical events, the same punctuations and the same
  order at equal sync time. No source says, and no prose source mentions `GroupAggregate`.

## Source differences

- **C1.** QWG p.18 calls the operation "GroupAndApply" in its text and `GroupApply` in its code.
- **C2.** INT p.15 says "The GroupApply operation sets the key of the stream to the join key";
  TRILL14 p.6 and `XML:CompoundGroupKey` describe a nested key that keeps the original one (R4).

## Sources consulted

- `XML:GroupApply`, `XML:CompoundGroupKey`, `XML:GroupSelectorInput`, `XML:Key`,
  `XML:outerGroup`, `XML:innerGroup`, `XML:OuterGroup`, `XML:InnerGroup`, `XML:Reduce`,
  `XML:Map`, `XML:GroupBy`, `XML:SelectMany`, `XML:GroupAggregate`, `XML:Union`, `XML:Empty`,
  `XML:EqualityComparer`, `XML:KeyEqualityComparer`, `XML:DeterministicWithinTimestamp`,
  `XML:UngroupPlanNode`.
- QWG p.18-19, p.22, p.25. TRILL14 p.3-4, p.6-8. INT p.2, p.15-19. UDA p.1-2. BP p.2.
  HA p.1.
- `_temporal-model.md`, `Count.md`, `Join.md`, `Sum.md`, `Aggregate.md`, `RULINGS.md`; `[withheld: SCHEMA.md]`
  for context only. (`Aggregate.md` and `RULINGS.md` added by the advisor's adjudication of
  2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites them. The opening's
  "Builds on" list is left as it is.)
