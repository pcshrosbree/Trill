# Reduce

Builds on `_temporal-model.md` (`M7` and the like) and on `GroupApply.md`. `(inferred from ...)`
marks a rule that the cited text implies but does not state. Scope: the sources of the maps are
ungrouped streams (`TOuterKey` is `Empty`); a grouped source is R13 only.

## Signature

From `XML:Reduce`, three overloads. Each is called on a *map definition*, the value that `Map`
or `GroupBy` returns; `IMapDefinition` is a "Placeholder interface for an operation that
represents a map-reduce function".

**RD0**: "Empty reducer. Follows a map operator in situations where the mapper is being used to
parallelize a stateless query. It simply unmaps the input"

```csharp
public static IStreamable<TOuterKey, TReduceInput> Reduce<TOuterKey, TMapInputLeft, TMapInputRight, TInnerKey, TReduceInput>(
    this IMapDefinition<TOuterKey, TMapInputLeft, TMapInputRight, TInnerKey, TReduceInput> mapDefinition)
```

**RD1**: "Single-input reducer. Takes a mapped stream and applies a stream valued function
(reducer) to each of the partitions. The result selector allows the reintroduction of the
grouping key to the output in case it has been lost in the apply function."

```csharp
public static IStreamable<TOuterKey, TOutput> Reduce<TOuterKey, TMapInputLeft, TMapInputRight, TInnerKey, TReduceInput, TSelectorInput, TOutput>(
    this IMapDefinition<TOuterKey, TMapInputLeft, TMapInputRight, TInnerKey, TReduceInput> mapDefinition,
    Func<IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TReduceInput>,
         IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TSelectorInput>> reducer,
    Expression<Func<GroupSelectorInput<TInnerKey>, TSelectorInput, TOutput>> resultSelector)
```

**RD2**: "Two-input reducer. This reducer takes the result of 2 map operators (one can be
implicit by using . ) and applies a 2 input stream valued function (reducer) to each partitioned
stream pair. Note that the two mapped input stream must have the same mapping type. The result
selector allows the reintroduction of the grouping key to the output in case it has been lost in
the apply function. Additional parameter allows specifying whether reduce is asymmetric
(multicast left side, spray right side)"

```csharp
public static IStreamable<TOuterKey, TOutput> Reduce<TOuterKey, TMapInputLeft1, TMapInputRight1, TMapInputLeft2, TMapInputRight2, TInnerKey, TReduceInput1, TReduceInput2, TSelectorInput, TOutput>(
    this IMapDefinition<TOuterKey, TMapInputLeft1, TMapInputRight1, TInnerKey, TReduceInput1> mapDefinitionLeft,
    IMapDefinition<TOuterKey, TMapInputLeft2, TMapInputRight2, TInnerKey, TReduceInput2> mapDefinitionRight,
    Func<IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TReduceInput1>,
         IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TReduceInput2>,
         IStreamable<CompoundGroupKey<TOuterKey, TInnerKey>, TSelectorInput>> reducer,
    Expression<Func<GroupSelectorInput<TInnerKey>, TSelectorInput, TOutput>> resultSelector,
    OperationalHint reduceOptions = OperationalHint.None)
```

The map definitions, from `XML:Map` and `XML:GroupBy`. **MP1**: "The Map phase of a single
input map-only operation. Allows the specification of streaming logic on the mapper." **MP2**:
"The Map phase of a single input map/reduce operation. Allows the specification of streaming
logic on the mapper, and a key selector for the next (reduce) stage." **GB**: "Needed to make
the comprehension syntax happy. Consider using GroupApply instead."

```csharp
public static IMapDefinition<TOuterKey, TMapInput, TMapInput, TOuterKey, TReduceInput> Map<TOuterKey, TMapInput, TReduceInput>(
    this IStreamable<TOuterKey, TMapInput> source,
    Func<IStreamable<TOuterKey, TMapInput>, IStreamable<TOuterKey, TReduceInput>> mapper)
public static IMapDefinition<TOuterKey, TMapInput, TMapInput, TInnerKey, TReduceInput> Map<TOuterKey, TMapInput, TInnerKey, TReduceInput>(
    this IStreamable<TOuterKey, TMapInput> source,
    Func<IStreamable<TOuterKey, TMapInput>, IStreamable<TOuterKey, TReduceInput>> mapper,
    Expression<Func<TReduceInput, TInnerKey>> keySelector)
public static IMapDefinition<TOuterKey, TPayload, TPayload, TInnerKey, TPayload> GroupBy<TOuterKey, TPayload, TInnerKey>(
    this IStreamable<TOuterKey, TPayload> source,
    Expression<Func<TPayload, TInnerKey>> keySelector)
```

R1, R8, R11 and R12 apply to all three overloads of `Reduce`. R3, R6, R7 and R13 apply to RD1
and RD2; R4 and R10 to RD1; R5 to RD2; R9 to RD0. R2 is about GB.

## Parameters

- `mapper` (MP1, MP2): a function from a stream to a stream with the same grouping key type,
  the "streaming logic on the mapper". Each map definition has one `source`. [XML:Map]
- `keySelector` (MP2, GB): from a payload of the mapped stream to a key, "a key selector for
  the next (reduce) stage". [XML:Map]
- `reducer`: "a stream valued function" of one stream (RD1) or of two (RD2). `resultSelector`:
  from the key, held in a `GroupSelectorInput<TInnerKey>`, and a payload of the reducer's
  result to the output payload. [XML:Reduce]
- `reduceOptions` (RD2): an `OperationalHint`, which "Gives a hint as to what methods should be
  used for an operator"; default `OperationalHint.None`. [XML:Reduce; XML:OperationalHint]

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

For a map definition `D`, `m(D)` is its *mapped stream*, and `g(e)` is `keySelector(e.payload)`
for an event `e` of `m(D)`. The *partition* of `D` for a key value `k` is the events of `m(D)`
with `g(e)` equal to `k`.

- **R1.** (What a mapper sees.) The mapper is applied to `source`, and `m(D)` is
  `mapper(source)`. This is stated for a mapper made of stateless operators: "Map takes a query
  fragment as input, for the purpose of scaling out in a stateless manner by spraying input
  batches to each instance of the query fragment". (inferred: each instance receives only the
  batches sprayed to it, and for a stateless mapper the instances' results together are its
  result on the whole stream.) Other mappers: A2. [TRILL14 p.8; XML:Map]
- **R2.** (GB; conditional on A9.) GB takes no mapper. Under reading (a) of A9, `m(D)` is
  `source`. (inferred from the declaration: GB has no mapper parameter, and in the returned type
  the map input and the reduce input are both `TPayload`; and from "Consider using GroupApply
  instead", which offers GroupApply for the same job. No source states it, so it is not
  established behaviour: every result for a definition from GB, in R3 to R7 and in R10, depends
  on A9.) [XML:GroupBy]
- **R3.** (Keys; definitions from MP2 or GB.) The key selector is applied to each event of the
  mapped stream, after the mapper, and each such event belongs to exactly one partition, that
  of `g(e)`. Map "takes a grouping key argument that identifies the key for the subsequent
  Reduce operation"; the shuffle "applies the map subquery and then generates the grouping key
  and its associated hash function on the resulting stream". In its partition an event keeps
  its payload and lifetime. (the last sentence is inferred, as `GroupApply.md` R2.) Equality
  of keys: A1. A definition from MP1: A3. [TRILL14 p.8; INT p.17; XML:Map]
- **R4.** (RD1.) The reducer is logically run once for each distinct key value, on that key's
  partition: it is applied "to each of the partitions", and "Reduce takes as parameter a query
  fragment that is logically executed for each distinct value of the specified grouping key".
  What it receives is one grouped stream of all mapped events, with grouping key
  `CompoundGroupKey<Empty, TInnerKey>`; its operators act per key. (the last sentence is
  inferred, as `GroupApply.md` R4.) [XML:Reduce; TRILL14 p.8; model M14]
- **R5.** (RD2, with `OperationalHint.None`; other hints: A4.) For each key value `k` the
  reducer is logically run on a pair of streams: the left definition's partition for `k` and
  the right definition's partition for `k`. It "applies
  a 2 input stream valued function (reducer) to each partitioned stream pair", and "the two
  mapped input stream must have the same mapping type". Each side has its own source, mapper
  and key selector: "there are two separate map phases for each of the inputs, and these map
  outputs are shuffled and brought together to a single set of two-input reducers". Events of
  the two sides meet only within one key value; for a key present on one side only, each
  operator of the reducer does what its own definition says for an empty other input. (the
  last sentence is inferred from the signature and model M14: the reducer receives two grouped
  streams, as in R4.) [XML:Reduce; INT p.18]
- **R6.** (Result selector.) Each event the reducer outputs for key `k`, with payload `b`, gives
  one output event with payload `resultSelector(x, b)`, where `x.Key` is `k`, and with the same
  lifetime. "The result selector allows the reintroduction of the grouping key to the output in
  case it has been lost in the apply function". (That the lifetime is unchanged is inferred, as
  `GroupApply.md` R6.) [XML:Reduce; TRILL14 p.8]
- **R7.** (Combination.) The results for all keys are combined into one stream with the
  grouping key of the sources: after the reduce comes "an ungroup operation that unpeels the
  grouping key", and "A final merge operator temporally merges the results from each reduce
  bucket into a single output stream." The output snapshot at `t` is the multiset union, over
  all `k`, of the snapshot at `t` of the result for `k` after R6. (the last sentence is
  inferred, as `GroupApply.md` R8.) [INT p.18; TRILL14 p.8; model M11]
- **R8.** The output is in non-decreasing sync time order: results are merged "into a single
  output stream in temporal order". [INT p.18; model M6]
- **R9.** (RD0, on a definition from MP1.) The output is the mapped stream: the events of
  `m(D)`, with their payloads and lifetimes and the grouping key of `source`. "It simply unmaps
  the input". There is no partition by key. (inferred from the return type,
  `IStreamable<TOuterKey, TReduceInput>`, and from "unmaps".) RD0 on a definition that has a
  key selector (MP2, GB) is A10. (narrowed in the fold: the draft said that such a key selector
  has no effect on the logical output.) [XML:Reduce]
- **R10.** (RD1.) `source.Map(s => s, k).Reduce(f, r)` has the logical output of
  `source.GroupApply(k, f, r)`; so does `source.GroupBy(k).Reduce(f, r)`, under R2 (A9).
  (inferred: GroupApply "gets transparently rewritten by our compiler into Map and Reduce".
  TRILL14 p.8 shows one query rewritten, `inp0.Map(str => str.Where(...).Select(...), e =>
  e.UserId).Reduce(str => str.Window(...).Aggregate(...), (g, c) => new { g, c })`; no source
  gives the general form of the rewriting. R3, R4, R6 and R7 say of RD1 what `GroupApply.md` R1
  to R8 say of G1.) [TRILL14 p.8]
- **R11.** With `OperationalHint.None`, the logical output does not depend on the number of
  mapper or reducer instances or of cores. (inferred, as `GroupApply.md` R14; no source states
  it.) Other hints: A4. [TRILL14 p.8]
- **R12.** Time is common to all partitions (as `GroupApply.md` R5). In RD2 a two-input operator
  of the reducer does not produce an output event with sync time `t` before time has reached
  `t` on both of its inputs. (inferred from model M20.) Those inputs come from the mapped
  streams, not from the sources: a mapper may move event times, as `ShiftEventLifetime` does
  ("Shifts the lifetime by the specified amount of time"), so time on a mapped stream need not
  be time on its source. (corrected in the fold: the draft named the two sources.)
  [INT p.2; XML:ShiftEventLifetime; model M12, M20]
- **R13.** (Outside the scope.) On a grouped source the partitions are pairs of outer key and
  `g(e)`, and the output has the outer key: "Group creates a nested key, consisting of the
  original and the new grouping keys, which gets un-nested at the Ungroup." [TRILL14 p.6]

## Event form

RD1 and RD2 emit the events their reducer emits, with the payload of R6 and the key of the
sources; lifetimes and physical forms are the reducer's. RD0 emits the mapper's events.
(inferred, as `GroupApply.md` Event form.) Results are not coalesced across keys or within one
(R7). [INT p.18]

## Edge cases

- **Empty input.** No partitions, and no output data events for a reducer that gives none for
  an empty input. RD2 with one side empty: each key's pair has one empty stream (R5).
- **Simultaneous timestamps.** Each event goes to its own key's partition (R3). The order of
  outputs at one sync time is A5.
- **Intervals touching at a boundary; a single event; events that never end.** The mapper's
  and the reducer's own rules apply, within one key (R4, R5).
- **Punctuation only.** No output data events. Punctuations emitted: A6.
- **Extreme parameter values.** There is no numeric parameter. Hints: A4.

## Ambiguities

- **A1. When are two keys equal?** As `GroupApply.md` A1. In RD2 also: whether the keys of the
  two sides are compared with one comparer. No source says.
- **A2. A mapper that is not stateless** (an aggregate, a join). Reading (a): outside the
  operator's contract, since what each instance sees depends on how batches are sprayed.
  Reading (b): `m(D)` is still `mapper(source)`. `XML:Map` states no restriction; TRILL14 p.8
  speaks only of scaling out "in a stateless manner".
- **A3. RD1 or RD2 on a definition from MP1.** MP1 has no key selector, and its returned type
  puts `TOuterKey` in the place of `TInnerKey`. Reading (a): the partitions are those of the
  source's own grouping key, so an ungrouped source is one partition. Reading (b): the
  combination is not meant; MP1 is for "a single input map-only operation". No source says.
- **A4. `reduceOptions`.** The extract shows only `OperationalHint.None`; the summary speaks of
  a reduce that is "asymmetric (multicast left side, spray right side)". Reading (a): a hint
  changes no logical output (as `Join.md` R12). Reading (b): under the asymmetric hint the
  output of R5 to R7 is given only by a reducer whose result does not change when one side's
  partition is split, such as a join. What the sources describe is a change of physical
  routing: every reducer instance gets all left events and a part of the right ones, with no
  shuffle ("This allows us to completely avoid the shuffle phase of the map-reduce, at the
  expense of having a duplicate copy of the (smaller) left side at all cores", INT p.19). No
  source says that the reducer's operators stop acting per key, so within one instance they
  still do (model M14); but the right events of one key may be spread over several instances.
  No source says for which reducers the hint is allowed. (reworded in the fold: the draft said
  that under the hint there is no partition by key.)
- **A5. Order of outputs with equal sync time.** Model MA5; `GroupApply.md` A2.
- **A6. Punctuations.** Model MA4; `GroupApply.md` A3.
- **A7. Selectors and functions.** No source says how often `keySelector` or `resultSelector`
  is evaluated, or covers one that throws or is not pure, a null key, or a mapper or reducer
  whose result does not come from its parameter (`GroupApply.md` A4, A5).
- **A8. "one can be implicit by using . "** The summary of RD2 does not explain the phrase.
  Reading (a): the left definition is the one the method is called on. Reading (b): one input
  needs no explicit `Map`; but both parameters of RD2 are map definitions, and the extract
  shows only `Map` and `GroupBy` returning one.
- **A9. The mapped stream of a `GroupBy` definition.** (R2.) Reading (a): it is `source`
  unchanged. Reading (b): it is some other stream of `TPayload` made from `source`; the
  declaration allows that. `XML:GroupBy` says only "Needed to make the comprehension syntax
  happy. Consider using GroupApply instead." That sentence names no mapped stream, so it does
  not settle the question. R2 is stated under (a), and every result for a definition from GB
  (R3 to R7, and the GroupBy half of R10) depends on this ambiguity.
- **A10. RD0 on a definition from MP2 or GB.** (was part of R9.) `XML:Reduce` says that RD0
  "Follows a map operator in situations where the mapper is being used to parallelize a
  stateless query"; it does not say what RD0 does with a key selector. Reading (a): the key
  selector has no effect on the logical output, which is the mapped stream as in R9. Reading
  (b): the combination is not meant, as reading (b) of A3, and its result is not defined.
  Reading (c): the key selector is evaluated and affects the result in a way no source
  describes.

## Source differences

- **C1. Which side is the small one.** `XML:Reduce`: "multicast left side, spray right side".
  INT p.19: "if the left side of the join is such smaller than the right side, we multicast the
  left side to all the cores and simply spray the right side". TRILL14 p.9 has the sides the
  other way: "the right side is much smaller than the left. We simply broadcast the smaller
  side to all map endpoints, and spray the larger side round-robin." INT p.19 and TRILL14 p.9
  agree that the smaller side goes to every instance and the larger one is sprayed; they
  differ on which side that is.

## Sources consulted

- `XML:Reduce`, `XML:Map`, `XML:GroupBy`, `XML:IMapDefinition`, `XML:OperationalHint`,
  `XML:SelectMany`, `XML:CompoundGroupKey`, `XML:GroupSelectorInput`, `XML:GroupApply`. In the
  fold: `XML:ShiftEventLifetime`.
- TRILL14 p.6-9. INT p.2, p.15, p.17-19. QWG p.18. BP and HA: searched; no mention of Map or
  Reduce.
- `_temporal-model.md`, `GroupApply.md`, `Join.md`, `RULINGS.md`. (`RULINGS.md` added by the
  advisor's adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file
  cites it. The opening's "Builds on" list is left as it is.)
