# SetProperty

Builds on `_temporal-model.md` (`M7` and the like) and `Join.md`. `(inferred from ...)` marks a
rule that the cited text implies but does not state.

## Signature

From `XML:SetProperty`: "Enter into a mode where you can set a property for the stream."

```csharp
public static IPropertySetter<TKey, TPayload> SetProperty<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source)
```

`IPropertySetter` is an "Interface for an intermediate state when setting properties on a
stream." Its members are extension methods on it, each returning a stream:

```csharp
// P1  XML:IsConstantDuration
public static IStreamable<TKey, TPayload> IsConstantDuration<TKey, TPayload>(
    this IPropertySetter<TKey, TPayload> source,
    bool isConstantDuration, long? constantDuration = null)
// P2  XML:KeyEqualityComparer
public static IStreamable<TKey, TPayload> KeyEqualityComparer<TKey, TPayload>(
    this IPropertySetter<TKey, TPayload> source,
    IEqualityComparerExpression<TKey> keyEqualityComparer)
// P3, P4  XML:PayloadEqualityComparer
public static IStreamable<TKey, TPayload> PayloadEqualityComparer<TKey, TPayload>(
    this IPropertySetter<TKey, TPayload> source,
    IEqualityComparerExpression<TPayload> payloadEqualityComparer)
public static IStreamable<TKey, TPayload> PayloadEqualityComparer<TKey, TPayload>(
    this IPropertySetter<TKey, TPayload> source,
    Expression<Func<TPayload, TPayload, bool>> equalsExpr,
    Expression<Func<TPayload, int>> getHashCodeExpr)
// P5, P6  XML:EqualityComparer
public static IStreamable<TKey, TPayload> EqualityComparer<TKey, TPayload, T>(
    this IPropertySetter<TKey, TPayload> source,
    Expression<Func<TPayload, T>> selectorExpr,
    IEqualityComparerExpression<T> equalityComparerExpr)
public static IStreamable<TKey, TPayload> EqualityComparer<TKey, TPayload, T>(
    this IPropertySetter<TKey, TPayload> source,
    Expression<Func<TPayload, T>> selectorExpr,
    Expression<Func<T, T, bool>> equalsExpr,
    Expression<Func<T, int>> getHashCodeExpr)
```

The other members are in R13. R1 to R5 apply to every member.

## Parameters

- `isConstantDuration`, `constantDuration` (P1): whether the events "all have constant
  duration", and "the width of the constant duration (null if not known)". [XML:IsConstantDuration]
- A comparer (P2 to P6) is "a function for equality and a function for computing a hash", given
  as one object or as two expressions. [XML:IEqualityComparerExpression]
- `selectorExpr` (P5, P6): computes from a payload the value the comparer is for.

The sources state no restriction on any value.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

- **R1.** `SetProperty()` alone declares nothing and is not a stream; a query continues through
  one member, which returns a stream. (inferred from "intermediate state" and the return types.)
  [XML:SetProperty; XML:IPropertySetter]
- **R2.** The returned stream has the logical events of `source`: the same keys, payloads and
  lifetimes. Only the declared property differs. (inferred: the summaries speak only of setting
  a property: "Sets the KeyEqualityComparer property associated with the stream", "Set a
  property of whether events in the stream all have constant duration", "Enter into a mode
  where you can set a property for the stream".) Physical forms and the order among equal sync
  times: A7. [XML:KeyEqualityComparer; XML:IsConstantDuration; XML:SetProperty]
- **R3.** A property is a declaration about the stream: properties "define restrictions on the
  stream", "restrictions on the content we expect to see in a given stream". They "are specified
  at stream inputs, and are also inferred at compile-time"; a setter is a way to specify one.
  (the last clause is inferred.) [INT p.10; TRILL14 p.7]
- **R4.** Properties are used "to choose specific operator implementations that perform well for
  the given properties". So a content declaration (P1 and those of R13, which leaves out the
  comparer `PayloadComparer`) that is true of the
  stream does not change the logical output of any later operator. (inferred: the variants are
  described only as faster.) A false one: A1. [INT p.10; TRILL14 p.7]
- **R5.** "Each IStreamable carries with it a set of properties that propagate across operators
  in the logical plan." How far a declaration propagates: A6. [INT p.10]
- **R6.** (P1.) `IsConstantDuration(true, d)` declares that "all events in the stream have the
  same fixed" duration, `d` when given. [TRILL14 p.7; XML:IsConstantDuration;
  XML:ConstantDurationLength] (The property's own entry words it differently: C1.)
- **R7.** (P1.) A constant duration of ∞ "indicates a start-edge-only stream". [TRILL14 p.7]
- **R8.** (P1.) The operator said to use it is the snapshot (aggregate) operator: the property
  lets it keep future "endpoints as a FIFO queue" rather than a priority queue, since the end
  times are "presented in non-decreasing order". TRILL14 p.8 Table 2 gives a constant-duration
  variant only to the snapshot operator, and "No variants" to WhereNotExists and Clip.
  [TRILL14 p.7, p.8; INT p.13]
- **R9.** (P2.) Declares the "Comparer for current key", the stream's grouping key: `TKey` is the
  "Type of mapping key for the stream". [XML:KeyEqualityComparer; XML:StreamProperties]
- **R10.** (P3, P4.) Declares the "Comparer for current payload". P4 is P3 with the two
  expressions wrapped into a comparer. (the second sentence is inferred from the shared summary
  and from `XML:EqualityComparerExpression`, "Provides an implementation for wrapping two
  functions".) [XML:PayloadEqualityComparer]
- **R11.** (P5, P6.) "Sets a selected-substream equality comparer for the stream. Multiple of
  these can be set for various selectors." It declares a comparer for the values `selectorExpr`
  computes. [XML:EqualityComparer]
- **R12.** A comparer declared by P2 to P6 belongs to that stream only: it "does not apply to
  other streams with the same schema. For a schema-level equality comparer, implement the
  interface IEqualityComparerExpression." (P6's summary has the first sentence only.) So
  declaring one on one input of a two-input operator does not declare it on the other. (the
  last sentence is inferred.)
  [XML:KeyEqualityComparer; XML:PayloadEqualityComparer; XML:EqualityComparer]
- **R13.** The remaining members, with what the sources say of each.
  - `IsIntervalFree(bool)`: "whether or not the stream is devoid of intervals"; the stream
    "contains no intervals; only start- and end-edges". Such a stream "may use a version of
    Aggregate that does not need to remember information about future end-edges": the
    "property allows us elide the ECQ from our aggregate operator".
    [XML:IsIntervalFree; TRILL14 p.7; INT p.10]
  - `IsSyncTimeSimultaneityFree(bool)` and `IsEventOverlappingFree(bool)`: both "devoid of
    simultaneity w.r.t. sync-times" (C2). [XML entries of those names]
  - `IsConstantHop(bool isConstantHop, long? constantHopPeriod = null, long?
    constantHopOffset = null)`: whether the events "all have constant hop, and optionally, the
    period and offset of the constant hop (null if not known)". The property "Indicates that
    sync-times of events either stay the same or increment (hop) by a fixed amount." It
    "allows us to optimize for tumbling windows", and TRILL14 p.8 Table 2 gives the snapshot
    operator a "Constant-hop" variant. [XML:IsConstantHop; TRILL14 p.7, p.8]
  - `IsSnapshotSorted` (two overloads, each with an undescribed `Guid? packingScheme = null`):
    one declares the stream "sorted (by entire payload) per snapshot"; the other takes
    `sortFieldsSelector`: "If sorted, specifies the sort fields associated with the stream
    (entire payload by default)". The property says "whether each snapshot is sorted by some
    payload key", and "In case of progressive data, snapshot-sorted implies a global sort order
    for the data". Uses: sort order serves to replace a "symmetric hash join by a more efficient
    merge-join", which Trill chooses "based on compile-time stream properties"; and "if the
    GroupApply key happens to be equal to or a subset of the sorting key, we move the apply
    sub-query into the spray phase, thereby completely avoiding the shuffle".
    [XML:IsSnapshotSorted; INT p.19; TRILL14 p.8]
  - `PayloadComparer` (two overloads): "Sets the PayloadComparer property associated with the
    stream. This comparer is an efficient comparer optimized for this data instance, and does
    not apply to other streams with the same schema. For a schema-level comparer, implement the
    interface IComparerExpression." It is a comparer, not a content declaration: R4 does not
    cover it, and R14 applies to it as to P2 to P6. It sets a comparison, not an equality with
    a hash: it takes an `IComparerExpression<TPayload>`, "A wrapper interface for an expression
    to compare two values of the given type", or an `Expression<Comparison<TPayload>>`. So A5
    does not apply to it; what is open for it is A8.
    [XML:PayloadComparer; XML:IComparerExpression; XML:GetCompareExpr]
- **R14.** In the sources read for this file (listed under Sources consulted), no passage names
  an operator that consults a comparer set by P2 to P6 or by `PayloadComparer`, or says which
  comparer a two-input operator (`Join`, `WhereNotExists`, `ClipEventDuration`, `Reduce`) uses.
  The setters' entries say only what is set (R9 to R13); the operators' entries take no
  comparer; INT p.14-15 speak of payloads with "the same key" and of "a mapping key", and
  TRILL14 p.7 of a join "with stream grouping keys serving as the equi-join" attributes, and
  none names a comparer.
  `Join.md` R15 is an owner decision, not a source. See A2 and A3.
  [XML:KeyEqualityComparer; XML:PayloadEqualityComparer; XML:EqualityComparer;
  XML:PayloadComparer; XML:Join; XML:WhereNotExists; XML:ClipEventDuration; XML:Reduce;
  INT p.14-15; TRILL14 p.7]
- **R15.** (P1 with a duration of ∞.) A start-edge-only stream (R7) is also the case for which
  the temporal join has a variant: Table 2 lists "General, Start-edge, Start-edge" and
  order-aware variants for Temporal Join, and "If both input streams" of a join "are
  start-edge-only, we optimize by avoiding the ECQ altogether"; INT p.14 has the case "The
  input has only start edges". (That the declaration of R7 selects this variant is inferred
  from R7 and from "We use stream properties to select from a small set of physical"
  operators.) [TRILL14 p.7, p.8; INT p.14]

## Event form

A setter's output has the logical events of its input (R2). Whether each physical event is
passed as it arrived is A7.

## Edge cases

- **Empty input, punctuation only.** Any content declaration is true of it.
- **A single event.** `IsConstantDuration(true)` is true; with `d` it is true only if the event's
  length is `d`.
- **Simultaneous timestamps, touching intervals.** Unchanged (R2). They bear only on whether
  the simultaneity declarations of R13 are true.
- **Events that never end.** R7. A start edge that a later end edge ends: A4.
- **Extreme parameter values.** `constantDuration` zero or negative, or given with
  `isConstantDuration` false: not said.

## Ambiguities

- **A1. A false content declaration.** Reading (a): the engine detects it and fails. Reading (b):
  it is not checked, and the output of a later operator chosen for it is undefined. Reading (c):
  it is not checked and outputs stay right. Reading (d): the engine detects it and falls back to
  an implementation that does not rely on the property, so outputs stay right. The sources
  speak of content "we expect to see" and
  describe no check; `XML:Cache` can "infer the properties of no intervals and constant duration"
  from the events, which is not a check of a declaration. INT p.10 says properties serve "to
  choose specific operator implementations that perform well for the given properties", and
  states no response to a declaration that is false. None is settled. The readings are
  candidates, not a complete list: the sources exclude no other response, so a residual reading
  stands beside them, (e) some other response that no source describes.
- **A2. Which operators consult which comparer?** Candidates the sources allow, none stated: the
  key comparer for grouping and for Join (`Join.md` R15, A8; `GroupApply.md` A1); the payload
  comparer for matching an end edge to its start edge (model MA8) and for `Distinct` ("only
  distinct payloads"); a selector's comparer for an operator given the same selector. How two
  selectors are found to be the same is not said. The list is not complete: the sources exclude
  no other pairing of an operator with a comparer, and none at all (a comparer that no operator
  consults) is not excluded either.
- **A3. Two inputs.** Which key comparer applies when the inputs declare different ones, or only
  one does? Readings, in arbitrary order: (a) the left input's; (b) the right input's; (c) they
  must agree, else an error; (d) neither: one for the join key type (its default, its
  schema-level one, or one set by P5 for the selector); (e) each side's own for that side's
  events. These are candidates, not a complete list: the sources exclude no other policy, so a
  residual reading stands beside them, (f) some other choice that no source describes. The
  sources say only: R12; the operators "assume that the key of the stream is the
  equijoin attribute" (INT p.15); "A fast join key comparer is passed in for efficiency"
  (`XML:ClipEventDuration`, with no such parameter); and for `Reduce`, "the two mapped input
  stream must have the same mapping type", which is about the type.
- **A4. What P1 declares, exactly.** C1 gives three wordings. INT p.13 states the case its FIFO
  variant serves: "The stream has start edges, end edges, and/or intervals of constant
  duration", so edges may stand beside the constant-duration intervals there. Open: how that
  case corresponds to the setter's and the property's wordings, that is, whether P1 is true of
  a stream that also holds edges, and whether non-decreasing interval ends without equal
  durations make it true.
- **A5. Is a comparer a definition or a hint?** Reading (a): it defines equality for that stream,
  and a comparer unlike the type's own changes results by design. For (a): the interface words
  its equality member as a definition, returning "true iff the two values should be considered
  equal." (`XML:GetEqualsExpr`). Reading (b): it must agree
  with the type's equality on this stream's data ("an efficient comparer optimized for this data
  instance"), and one that does not is a false declaration (A1). Neither passage says which
  operators consult the comparer (A2), so neither settles its effect in any operator. Also not
  said: a comparer that is not an equivalence. On the hash the interface says only that it
  returns "Any integer, but it is much more useful if it returns the same number only for
  values of type" `T` "that are considered equal" (`XML:GetGetHashCodeExpr`); what follows when
  values the comparer calls equal get different hashes is not said.
- **A6. Propagation and overriding.** One case is stated: with sort-order-aware packing the
  spray of GroupApply keeps the order, "This choice allows the sort ordering and packing
  property to be retained within each downstream branch" (INT p.19; TRILL14 p.8: map-reduce
  can "retain the sort order during spray"). Beyond it, no source says which operators keep
  which property, or what a second declaration of the same property does.
- **A7. Physical events through a setter.** (opened from R2.)
  Reading (a): each physical event passes as it arrived, in the same form and order. Reading
  (b): only the logical events are kept (R2), and forms or the order among equal sync times may
  differ. The summaries say only that a property is set.
- **A8. Is the payload comparer a definition or a hint?** (opened from R13.)
  `PayloadComparer` declares a comparison of two payloads: the one member of its interface
  "Provides an expression to compare two values of the given type." Reading (a): the comparison
  defines the order of payloads for that stream, and one unlike the type's own order changes,
  by design, the result of an operator that orders payloads. Reading (b): it must agree with
  the type's own order on this stream's data ("an efficient comparer optimized for this data
  instance"), and one that does not is a false declaration (A1). No source says which. Also not
  said: which operator consults it (R14); whether it is the order that `IsSnapshotSorted`
  declares the stream sorted by; and what follows from a comparison that is not a consistent
  ordering, or that ranks as equal two payloads the stream's payload equality comparer (P3, P4)
  calls unequal. [XML:PayloadComparer; XML:IComparerExpression; XML:GetCompareExpr]

## Source differences

- **C1.** P1: "events in the stream all have constant duration" (setter; TRILL14 p.7). The
  property: "for all interval events in the stream, the end timestamps of the intervals are
  non-decreasing". INT p.13: "start edges, end edges, and/or intervals of constant duration".
- **C2.** `IsEventOverlappingFree` carries the summary of `IsSyncTimeSimultaneityFree`.
- **C3.** TRILL14 p.7 writes `IsConstantDuration(bool, long)`; the XML has `long?`.

## Sources consulted

- `XML:SetProperty`, `XML:IPropertySetter`, `XML:StreamProperties`, `XML:IsConstantDuration`,
  `XML:ConstantDurationLength`, `XML:KeyEqualityComparer`, `XML:PayloadEqualityComparer`,
  `XML:EqualityComparer`, `XML:PayloadComparer`, `XML:IsIntervalFree`, `XML:IsStartEdgeOnly`,
  `XML:IsSyncTimeSimultaneityFree`, `XML:IsEventOverlappingFree`, `XML:IsConstantHop`,
  `XML:IsTumbling`, `XML:IsSnapshotSorted`, `XML:IEqualityComparerExpression`,
  `XML:EqualityComparerExpression`, `XML:IComparerExpression`, `XML:Default`,
  `XML:DefaultEqualsFunction`, `XML:CanUsePayloadEquality`, `XML:SetProperties`,
  `XML:GetProperties`, `XML:Properties`, `XML:Cache`, `XML:Reduce`, `XML:Map`, `XML:Distinct`,
  `XML:Join`, `XML:WhereNotExists`, `XML:ClipEventDuration`, `XML:GetEqualsExpr`,
  `XML:GetGetHashCodeExpr`, `XML:GetCompareExpr` (the last three from the v3 extract).
- INT p.10, p.12-15, p.17-19. TRILL14 p.7-8. ING p.5. QWG (no mention of properties or
  comparers). BP, UDA, HA: searched; nothing found.
- `_temporal-model.md`, `Join.md`, `GroupApply.md`, `AlterEventDuration.md`, `RULINGS.md`.
  (`RULINGS.md` added by the advisor's adjudication of 2026-12-20 01:59 under the owner's word of
  2026-12-18 18:38: this file cites it. The opening's "Builds on" list is left as it is.)
