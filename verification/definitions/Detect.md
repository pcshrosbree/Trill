# Detect

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state.

R37 to R40, A16 and A17 were added after the first draft; each stands in the section it belongs
to, so the numbers are not in order there.

**What the sources hold.** Only the XML comments speak of this operator. The six Trill documents
have no passage on pattern detection; TRILL14 p.6, "Regular expression matching work as follows",
concerns strings; CEDR07 describes its own pattern language. The fluent builder's interface
members are declared without description. So the rules fix a pattern's structure and what each
member declares; most run-time behaviour is under **Ambiguities**.

## Signature

From `XML:Detect`. **DA** takes an automaton: "Takes augmented finite automaton (AFA) as input."

```csharp
public static IStreamable<TKey, TRegister> Detect<TKey, TPayload, TRegister, TAccumulator>(
    this IStreamable<TKey, TPayload> source, Afa<TPayload, TRegister, TAccumulator> afa,
    long maxDuration = 0, bool allowOverlappingInstances = true, bool isDeterministic = false)
```

**DP0**, **DP1**, **DP2** take a builder function: "Takes augmented regular expression as input."

```csharp
public static IStreamable<TKey, Empty> Detect<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    Func<IAbstractPatternRoot<TKey, TPayload, Empty, bool>, IPattern<TKey, TPayload, Empty, bool>> pattern,
    long maxDuration = 0, bool allowOverlappingInstances = true, bool isDeterministic = false)

public static IStreamable<TKey, TRegister> Detect<TKey, TPayload, TRegister>(
    this IStreamable<TKey, TPayload> source, TRegister defaultRegister,
    Func<IAbstractPatternRoot<TKey, TPayload, TRegister, bool>, IPattern<TKey, TPayload, TRegister, bool>> pattern,
    long maxDuration = 0, bool allowOverlappingInstances = true, bool isDeterministic = false)

public static IStreamable<TKey, TRegister> Detect<TKey, TPayload, TRegister, TAccumulator>(
    this IStreamable<TKey, TPayload> source, TRegister defaultRegister, TAccumulator defaultAccumulator,
    Func<IAbstractPatternRoot<TKey, TPayload, TRegister, TAccumulator>, IPattern<TKey, TPayload, TRegister, TAccumulator>> pattern,
    long maxDuration = 0, bool allowOverlappingInstances = true, bool isDeterministic = false)
```

**DF1** and **DF2** are methods of the fluent builder, quoted in its subsection (R33).

**Which rules apply where.** R1 to R16, R37 and R38: all six forms (R7 is split by form; DF1 and
DF2 by R33). R17 to R23 and R40 (`Afa` directly, `ARegex`): DA, the only form that takes an
`Afa`; whether `Edit` gives a builder access to R17 is A14. R24 to R33 (fluent builder): DP0 to
DP2, DF1 and DF2. R34 to R36 and R39 (`FollowedByImmediate`): a separate operator, which no
source says is built on `Detect`; R38 holds for it as for every operator.

## Parameters

- `afa` (DA): "AFA specification". `pattern` (DP0 to DP2): "Regular expression pattern
  specification". `defaultRegister` (DP1, DP2): "Default register value for the automata".
  `defaultAccumulator` (DP2): "Default accumulator value for the automata".
- `maxDuration` (default 0): R16. `allowOverlappingInstances` (default true): R15.
- `isDeterministic`: "States whether to consider the AFA as deterministic". Default false (A11).

The sources state no restriction on any value. [XML:Detect]

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

### What a pattern is

- **R1.** A pattern is an augmented finite automaton (AFA): states identified by integers, a
  start state, a set of final states, arcs each leading from one state to one state, a default
  register and a default accumulator. (inferred from the members of the class "that describes an
  AFA completely".) [XML:Afa; XML:StartState; XML:AddFinalState; XML:AddSingleElementArc]
- **R2.** There are four kinds of arc. A single-element arc is "triggered by a single element".
  A list arc is "triggered by a list of concurrent elements". A multi-element arc "handles
  multiple elements (events) at a given timestamp". An epsilon arc is an "epsilon (no action)
  arc". [XML:AddSingleElementArc; XML:AddListElementArc; XML:AddMultiElementArc;
  XML:AddEpsilonElementArc]
- **R3.** A single-element arc is taken for an element only if its
  `fence(long, TInput, TRegister)` returns true for that element and the current register: "An
  added condition that must be met for the transition to occur". [XML:AddSingleElementArc]
- **R4.** A list arc is taken only if its `fence(long, List<TInput>, TRegister)` returns true for
  the list and the current register. Which elements form the list: A5. [XML:AddListElementArc]
- **R5.** An epsilon arc consumes no element and leaves the register unchanged. (inferred from
  "(no action)" and its declaration, which has no fence and no transfer.)
  [XML:AddEpsilonElementArc]
- **R6.** Elements are data events; a punctuation is not one. (inferred from "elements (events)"
  and model M16.) Which physical events count: A4. [XML:AddMultiElementArc; model M16]

### The register

- **R7.** Each instance of the automaton has a register of type `TRegister`, which starts as "The
  default register for new instances of the AFA." In DA that is the `Afa`'s own: its constructor
  or `Afa.Create` argument, or the value given to `SetDefaultRegister` ("Set default value of
  register."); failing those, the C# default of `TRegister` (declared `TRegister defaultRegister
  = default`). In DP1 and DP2 it is the `defaultRegister` argument; in DP0 `TRegister` is `Empty`;
  in DF1 and DF2 it is the one given to `DefinePattern` or `SetRegister` (R24, R25).
  [XML:Afa; XML:Create; XML:SetDefaultRegister; XML:Detect]
- **R8.** When a single-element, list or multi-element arc is taken, the register becomes the
  value its `transfer` returns: "An expression to mutate the register value when the transition
  occurs". The arguments are a `long` (A3), the current register, and the element (single), the
  list (list) or the accumulator (multi). With no `transfer` (default `null`) the register is
  unchanged (inferred: nothing else is said to change it).
  [XML:AddSingleElementArc; XML:AddListElementArc; XML:AddMultiElementArc]

### The accumulator of a multi-element arc

- **R9.** `initialize(long, TRegister)` gives the accumulator's starting value: "An initializer
  statement for the accumulator". The AFA's default accumulator: A7. [XML:AddMultiElementArc]
- **R10.** For each element the arc handles, `accumulate(long, TInput, TRegister, TAccumulator)`
  returns the next accumulator value: "A description of how to update the accumulator on
  transition". The accumulator is thus a fold over the "multiple elements (events) at a given
  timestamp" (inferred from the declaration); its order is not stated (model MA5).
  [XML:AddMultiElementArc]
- **R11.** The arc's `fence(long, TAccumulator, TRegister)` and
  `transfer(long, TAccumulator, TRegister)` receive the accumulator and no element. The arc is
  taken only if the fence returns true; with no `fence` (default `null`) no added condition
  applies (inferred from "An added condition"). When the fence is tested: A8.
  [XML:AddMultiElementArc]

### Matches and output

- **R12.** A match is found when an instance is at a final state, and the output event's payload
  is that instance's register there: "output of matcher is the register at an accepting state of
  the AFA". With no final state there is no output (inferred). [XML:Detect; XML:AddFinalState]
- **R13.** The output is "A stream of the matched results" of type `IStreamable<TKey, TRegister>`
  (`IStreamable<TKey, Empty>` in DP0): the key type is the input's. [XML:Detect]
- **R14.** Matching is per key: each key's events are matched as a separate sub-stream, and an
  output event carries their key. (inferred from the unchanged `TKey` and model M12 and M14.)
  [XML:Detect; model M12, M14]
- **R15.** With `allowOverlappingInstances` true, more than one instance may be "in effect at a
  time"; with false, at most one is (the second half is inferred). What starts and ends an
  instance: A9. [XML:Detect]
- **R16.** Where `maxDuration` sets a limit, a match whose duration exceeds it is not reported.
  (inferred from "Maximum duration (window) for the pattern".) How duration is measured, whether
  the bound is strict, and whether 0 sets a limit: A10. [XML:Detect]
- **R37.** The matches found do not depend on whether an input event is given as an interval or
  as a start edge with its end edge. (not stated of `Detect` itself: it is the general statement
  that "specifying the input as edge events instead of interval events has no real impact on the
  query result", which the model applies to every operator as M27.) [QWG p.26; model M5, M27]
- **R38.** `Detect` takes its input and produces its output in non-decreasing sync time order:
  "All operators in Trill are SyncTime-ordered, and ingest/produce data in non-decreasing order of
  SyncTime." [INT p.10; model M6]

### Builder: `Afa` directly (DA)

`AddSingleElementArc(fromState, toState, fence, transfer = null)`, `AddListElementArc` (the same
over `List<TInput>`), `AddEpsilonElementArc(fromState, toState)`, `AddFinalState(state)`,
`RemoveFinalState(state)`, `SetDefaultRegister(register)`, `StartState`, and:

```csharp
public void AddMultiElementArc(int fromState, int toState,
    Expression<Func<long, TRegister, TAccumulator>> initialize,
    Expression<Func<long, TInput, TRegister, TAccumulator, TAccumulator>> accumulate,
    Expression<Func<long, TInput, TAccumulator, bool>> skipToEnd = null,
    Expression<Func<long, TAccumulator, TRegister, bool>> fence = null,
    Expression<Func<long, TAccumulator, TRegister, TRegister>> transfer = null,
    Expression<Action<TAccumulator>> dispose = null)
```

- **R17.** Each `Add...Arc` call adds one arc of its kind from `fromState` ("Starting state of the
  transition") to `toState` ("Ending state of the transition"). `AddFinalState` makes a state
  final; `RemoveFinalState` undoes that ("Remove a final state from the AFA."); `StartState` is
  the "Start state of the AFA." (its value when unset is not stated). No order among the calls
  is stated.
  [XML:AddSingleElementArc; XML:AddFinalState; XML:RemoveFinalState; XML:StartState]

- **R40.** `Clone()` "Takes the current AFA object and performs a deep copy", returning "A deep
  copy of the current AFA". [XML:Clone]

`skipToEnd` ("A description of when to skip to the end as a part of the transition") and
`dispose` ("Dispose action on the accumulator") have no rule: A8.

### Builder: `ARegex` (DA)

Every member is static and returns an `Afa`.

- **R18. `SingleElement`** (15 overloads) creates a new pattern and "adds a single-element
  transition". With no `condition` it "succeeds on every stream element seen"; with one, it
  "succeeds on stream elements that match a condition". `condition` is an
  `Expression<Func<TInput, bool>>`, `Expression<Func<TInput, TRegister, bool>>` or
  `Expression<Func<long, TInput, TRegister, bool>>`. The optional `aggregator` is an
  `Expression<Func<TInput, TRegister>>` ("sets the initial value of the register"), an
  `Expression<Func<TInput, TRegister, TRegister>>` ("updates the value of the register") or an
  `Expression<Func<long, TInput, TRegister, TRegister>>` ("time-sensitive"). The register type is `Empty` in
  the two overloads with one type parameter; the accumulator type is always `bool`. `condition`
  acts as the fence (R3) and `aggregator` as the transfer (R8) (inferred: it is "The condition
  that must be met to consider the transition satisfied"). [XML:SingleElement]
- **R19. `ListElement`** (15 overloads, the same grid over `List<TInput>`) creates a new pattern
  and adds a "time-synchronous list transition" (R4). [XML:ListElement]
- **R20.** (first sentence withdrawn: whether a pattern made by `SingleElement` or `ListElement`
  matches when its one transition is taken is A16.) `Epsilon` creates a new pattern and "adds an
  epsilon transition" (R5). [XML:Epsilon]
- **R21. `Concat(p1, p2, ...)`** is "the concatenation of other patterns", "in order".
  **`Or(p1, p2, ...)`** is "the disjunction of other patterns". **`OrConcat(p1, p2, ...)`** is
  the concatenation "but where each individual pattern may result in a final state": a match of
  `p1`, of `p1 p2`, and so on, is each a match (this reading is inferred).
  [XML:Concat; XML:Or; XML:OrConcat]
- **R22. `KleeneStar(p)`** is "zero to many iterations of the given pattern", **`KleenePlus(p)`**
  "one to many iterations of the given pattern", **`ZeroOrOne(p)`** "zero or one instances of the
  given pattern". A match of no element: A12. [XML:KleeneStar; XML:KleenePlus; XML:ZeroOrOne]
- **R23.** Combinators nest rather than chain: each takes whole patterns, which must share
  `TInput`, `TRegister` and `TAccumulator`. No `ARegex` member adds a multi-element arc; the
  fluent builder has one (R27). (from the declarations.) [XML:Concat; XML:SingleElement]

### Builder: fluent (DP0 to DP2, DF1, DF2)

Every interface member below carries only the summary "Interface is only public to serve CLR
strong typing - instances should only be created internally. Do not use directly." Which
interface holds a member is inferred from the source lines the extract records
(`IAbstractPatternRoot` at line 11, members at 20 to 226; `IAbstractPattern` at 236, members at
245 to 261; `IPattern` at 272, members at 281 and 286). `IP` stands for
`IPattern<TKey, TPayload, TRegister, TAccumulator>` and `PF` for
`Func<IAbstractPatternRoot<TKey, TPayload, TRegister, TAccumulator>, IP>`.

```csharp
// IAbstractPatternRoot, which IAbstractPattern and IPattern extend
IP SingleElement(Expression<Func<long, TPayload, TRegister, bool>> condition = null,
    Expression<Func<long, TPayload, TRegister, TRegister>> aggregator = null)   // and 8 more
IP ListElement(...)        // 9 overloads over List<TPayload>
IP MultiElement(initialize, accumulate, skipToEnd, fence, transfer, dispose)
                           // types as AddMultiElementArc over TPayload; no defaults
IP Epsilon()
IP Concat(PF pattern, params PF[] patterns)
IP Or(PF pattern1, PF pattern2, params PF[] patterns)
IP OrConcat(PF pattern1, PF pattern2, params PF[] patterns)
IP KleeneStar(PF pattern)
IP KleenePlus(PF pattern)
IP Edit(Action<Afa<TPayload, TRegister, TAccumulator>> edit)
// IAbstractPattern
IAbstractPattern<TKey, TPayload, TRegisterNew, TAccumulator> SetRegister<TRegisterNew>(TRegisterNew defaultRegister = default)
IAbstractPattern<TKey, TPayload, TRegister, TAccumulatorNew> SetAccumulator<TAccumulatorNew>(TAccumulatorNew defaultAccumulator = default)
IStreamable<TKey, TRegister> Detect(PF pattern, long maxDuration = 0, bool allowOverlappingInstances = true, bool isDeterministic = false)   // DF1
// IPattern
Afa<TPayload, TRegister, TAccumulator> AFA
IStreamable<TKey, TRegister> Detect(long maxDuration = 0, bool allowOverlappingInstances = true, bool isDeterministic = false)   // DF2
// extension methods on IAbstractPatternRoot; AllElement has the same two
IP AnyElement(Expression<Func<TAccumulator>> accumulatorInitialization,
    Expression<Func<TAccumulator, bool>> accumulatorBoolField,
    Expression<Func<long, TPayload, TRegister, bool>> fence)
IPattern<TKey, TPayload, TRegister, bool> AnyElement(Expression<Func<long, TPayload, TRegister, bool>> fence)
```

- **R24. `DefinePattern`** has three overloads, `source.DefinePattern()`,
  `DefinePattern(defaultRegister)` and `DefinePattern(defaultRegister, defaultAccumulator)`, with
  the type arguments of DP0, DP1 and DP2. Each returns an `IAbstractPattern`: "The beginning of a
  builder from which a pattern may be defined". [XML:DefinePattern]
- **R25. `SetRegister(defaultRegister)`** returns a builder whose register type is the
  argument's, and **`SetAccumulator(defaultAccumulator)`** one whose accumulator type is the
  argument's. The argument is the default register of R7, or the default accumulator (A7); when
  omitted, the C# default of the type. (inferred from the names, which match `DefinePattern`'s
  "Default register value for the automata".) [XML:SetRegister; XML:SetAccumulator;
  XML:DefinePattern]
- **R26. `SingleElement`** (9 overloads) and **`ListElement`** (9) add a single-element or a list
  arc. `condition` is one of the three `Expression<Func<...>>` types of R18 and `aggregator` one
  of its three, over `TPayload` or `List<TPayload>`, acting as in R18 and R19. With `condition` omitted (`null`,
  first overload) every element or list is accepted; with `aggregator` omitted the register is
  unchanged (R8). (inferred from the equal names and parameter types.)
  [XML:SingleElement; XML:ListElement]
- **R27. `MultiElement`** adds a multi-element arc from the six functions of
  `AddMultiElementArc`, with the same types and order; R9 to R11 govern it. It declares no
  default for any of them. (the first sentence is inferred from the equal names and types.)
  [XML:MultiElement; XML:AddMultiElementArc]
- **R28. `Epsilon`, `Concat`, `Or`, `OrConcat`, `KleeneStar`, `KleenePlus`** mean what R20 to R22
  (with A16) give for the like-named `ARegex` members, each argument pattern being a builder
  function `PF`.
  (inferred from the names and the DP summaries' "augmented regular expression".) The fluent
  `Concat` takes one or more patterns, and no fluent `ZeroOrOne` is declared.
  [XML:Epsilon; XML:Concat; XML:Or; XML:OrConcat; XML:KleeneStar; XML:KleenePlus; XML:Detect]
- **R29. `Edit(edit)`** takes an action over an `Afa<TPayload, TRegister, TAccumulator>` and
  returns an `IP`. (from the declaration.) Which automaton the action receives, at what stage,
  and whether its changes become part of the pattern: A14. (The earlier statement, that it
  receives the automaton built so far, is withdrawn into A14.) [XML:Edit]
- **R30. `AnyElement`** adds "to the current pattern a new pattern symbol that matches any
  element"; **`AllElement`** one "that matches all elements". `fence` is the "Condition that must
  be true for the transition to occur"; `accumulatorInitialization` is the "Initializer function
  for the accumulator"; `accumulatorBoolField` has no description. What any and all range over:
  A13. [XML:AnyElement; XML:AllElement]
- **R31. Adding a symbol.** `AnyElement` and `AllElement` each "Add to the current pattern a new
  pattern symbol". Where in the current pattern the symbol is placed is not stated, so the order
  in which chained symbols are matched depends on A14. For the members of R26 to R29, and for
  what a builder function's parameter holds, the sources say nothing: A14. (The earlier general
  statement, and the inference that the symbol comes after what the receiver holds, are
  withdrawn into A14.) [XML:AnyElement; XML:AllElement]
- **R32. Chaining order** (from the types). `SetRegister` and `SetAccumulator` exist only on
  `IAbstractPattern`, which `DefinePattern` gives, and return one: they come before the first
  member that returns an `IPattern`, in any order and number. The members of R26 to R30 exist on
  all three interfaces and return an `IPattern`, so any number may follow. A chain ends with DF1
  on an `IAbstractPattern` (the pattern comes from its `pattern` function) or DF2 on an
  `IPattern`. Any member of R26 to R30 gives an `IPattern`, `Epsilon()` and `Edit` among them,
  so an `IPattern` need not hold a symbol that consumes an element.
  A `pattern` function receives an `IAbstractPatternRoot`, so it cannot call `SetRegister`,
  `SetAccumulator` or `Detect`, and must end on a member returning `IPattern`. `IPattern.AFA`
  has the type DA takes. [XML:DefinePattern; XML:SetRegister; XML:SetAccumulator; XML:Detect;
  XML:AFA; XML:IAbstractPattern; XML:IPattern]
- **R33. DF1 and DF2** declare `maxDuration`, `allowOverlappingInstances` and `isDeterministic`
  with the defaults of the four overloads, and return `IStreamable<TKey, TRegister>`. They run
  the pattern the chain or the `pattern` function built, under R1 to R16. (the second sentence is
  inferred from the shared name and parameters.) [XML:Detect; XML:DefinePattern]

### `FollowedByImmediate`

```csharp
public static IStreamable<TKey, TResult> FollowedByImmediate<TKey, TPayload, TResult>(
    this IStreamable<TKey, TPayload> stream, Expression<Func<TPayload, bool>> firstMatch,
    Expression<Func<TPayload, bool>> secondMatch,
    Expression<Func<TPayload, TPayload, TResult>> resultSelector, long withinDuration)
```

The second overload adds `IStreamable<TKey, TPayload2> stream2` after `stream`, and types
`secondMatch` and the second argument of `resultSelector` over `TPayload2`.

- **R34.** A result is produced for an event A that satisfies `firstMatch` "followed immediately
  by B (with no other intermediate events)", where B satisfies `secondMatch` and the two occur
  "within (strictly less than) a given time duration", `withinDuration`. In the second overload
  A is "on the left" and B "on the right" (`stream2`). [XML:FollowedByImmediate]
- **R35.** The result's payload is `resultSelector(A's payload, B's payload)`: "Compose result
  tuple using matching input events". [XML:FollowedByImmediate]
- **R36.** A and B have the same key, which the result carries. (inferred from the shared `TKey`
  and model M14.) [XML:FollowedByImmediate; model M14]
- **R39.** An event between A and B prevents the result whether or not it satisfies `firstMatch`
  or `secondMatch`: the summary's "(with no other intermediate events)" carries no such
  restriction. Which events count as lying between them: A15. [XML:FollowedByImmediate]

## Event form

The sources say only that the output is "A stream of the matched results": no lifetime (A1), no
time of emission and no physical form (A2). `Detect` is not among the snapshot operators of model
M10. Inputs that differ only as an interval against its edge pair give the same matches (R37);
whether inputs that differ by chopping (model M24(b)) do is open (A4). Output is in sync time
order (R38). [XML:Detect; model M10]

## Edge cases

- **Empty input; punctuation only.** No element (R6), so no arc that consumes one is taken: no
  output, unless a match of no element is reported (A12). Output punctuations: model MA4.
- **Simultaneous timestamps.** A multi-element arc handles the elements "at a given timestamp"
  together, and a list arc takes "a list of concurrent elements" together (R2); which elements
  those are, for either arc, is A5. Single-element arcs: A6 and model MA5.
- **Intervals touching at a boundary; events that never end.** A4.
- **A single event.** With a pattern of one `SingleElement` whose condition it meets, and only
  if such a pattern accepts once its transition is taken (A16): a match, with payload by R7 and
  R8 and lifetime by A1.
- **Several matches at once; overlapping matches.** R15 and A9.
- **Extreme values.** `maxDuration`: A10. For `FollowedByImmediate` with `withinDuration <= 0`,
  no pair qualifies if the duration is measured between sync times (A15): B does not precede A
  (model M6), so the distance is at least 0 (inferred from R34).

## Ambiguities

No allowed source was found that settles any of these.

Every list of readings below is a list of candidates, not a complete list, except where the
ambiguity says its list is complete (A3; the start rule in A9; A12). Each other list has one
further reading, the residual, whether or not the ambiguity writes it out (the placement item of
A14 writes it out as its last reading): some other behaviour that the sources do not exclude.

- **A1. The lifetime of an output event.** The readings are candidates, not a complete list: the
  sources constrain the endpoints only through the temporal model. (a) A point event at the time
  of the element that completed the match. (b) From that time to the first element's time plus `maxDuration`.
  (c) From the first element's time to the last's. (d) The completing element's own lifetime.
  CEDR07 p.4 says of its own `SEQUENCE(E1, E2, w)` that it "outputs a sequence event at the"
  occurrence of an E2 event; no Trill source says `Detect` follows it. The same is open for
  `FollowedByImmediate`.
- **A2. When and in what form an output is emitted.** (a) When the completing element is
  processed. (b) Once time has moved past it (as aggregates do, model M32). (c) At some other
  time not before R38 allows: the two timings above are candidates, and no source gives a
  schedule. As an interval, or as a start edge and an end edge.
- **A3. The `long` argument**, which `ARegex` calls "time-sensitive" and no entry describes
  further. The readings are examples: (a) the element's sync time; (b) its start time; (c) for a
  list or multi-element arc, the shared timestamp; (d) some other time, such as the element's
  end time or the time the instance started. Only (d) closes the list: no source names the
  argument.
- **A4. Which events are elements.** By R37 the answer cannot differ between an interval and the
  same event given as a start edge and an end edge. So the earlier reading (b), that an end edge
  is a further matchable element, is withdrawn (model M27). Open: (a) each logical event is one
  element, at its start; (d) each logical event is one element, at its end rather than its start
  (the arc entries say "triggered by a single element" without giving the element a time, and
  R37 does not choose between start and end, since an interval and its edge pair have the same
  end); (e) some other rule that R37 allows; (c) only some logical
  events are elements or are supported, for instance only point events, the same whether such an
  event is given as an interval or as edges; and whether an element's end time has any effect.
  Reading (c) as first written, that only some event forms are supported, is withdrawn so far as
  it would accept an interval and refuse the same event given as a start edge and an end edge:
  R37 excludes that as well (model M27).
- **A5. Which elements a list or multi-element arc takes together.** (a) Those of one key with
  equal sync time ("at a given timestamp", "time-synchronous"). (b) Those alive at the same time
  ("concurrent").
- **A6. Single-element arcs and equal timestamps.** (a) The events are taken one at a time in
  arrival order. (b) Such input is unsupported. (c) They are taken one at a time in an order no
  source fixes: model M6 requires only non-decreasing sync time, and MA5 leaves ties unordered.
  How single-element and list or multi-element arcs leaving one state share a timestamp is
  unstated.
- **A7. `initialize` and the default accumulator** ("The default accumulator for new instances of
  the AFA.", set by the `Afa` constructor, DP2, `DefinePattern` or `SetAccumulator`). (a)
  `initialize` gives the value each time the arc begins a timestamp, and the default is unused by
  such an arc. (b) The default is the value where no `initialize` applies; but `MultiElement` and
  `AddMultiElementArc` both declare `initialize` without a default. Whether the accumulator is
  carried from one timestamp to the next is unstated.
- **A8. When the multi-element fence is tested; `skipToEnd`; `dispose`.** The fence: (a) once,
  after every element of the timestamp is accumulated; (b) after each element. `skipToEnd`
  returning true: (a) ends accumulation for that timestamp, and the fence is then tested;
  (b) takes the transition at once. When `dispose` runs is unstated.
- **A9. Instances.** A new instance starts (a) at every element or timestamp, (b) only at the
  first, (c) only when no instance is in effect, that is at the first and again once the earlier
  instance has completed or failed, or (d) by some other rule: the sources name none, and
  `XML:Detect` says only whether more than one instance may be "in effect at a time". With
  `allowOverlappingInstances` false, (a) no new instance starts while one is in effect, or (b) a
  new one replaces it. Also unstated: whether an instance continues after a
  final state that has outgoing arcs; whether each of several enabled arcs is followed; whether
  equal outputs at one time are separate events (model M11).
- **A10. `maxDuration`.** Measured (a) from the first to the last element's time, (b) from the
  first element's time to the current time, or (c) between other endpoints: "Maximum duration
  (window) for the pattern" names none, so (a) and (b) are candidates. The bound is (a) inclusive or (b) strict; `FollowedByImmediate` says "strictly
  less than" of its own `withinDuration` only. The default 0 means (a) no limit or (b) a limit of
  zero. Negative values are unstated.
- **A11. `isDeterministic`.** (a) A promise by the caller, changing no result when true of the
  AFA. (b) An instruction: only one enabled arc is followed. Which arc, and what happens if the
  promise is false, are unstated.
- **A12. A match of no element** (a final start state, `KleeneStar`, `ZeroOrOne`, `Epsilon`
  alone). (a) Never reported. (b) Reported whenever an instance starts. (c) Reported selectively:
  at some instance starts and not at others, or at some other moment. (a), (b) and (c) are
  complete: (c) is every policy that is neither never nor always.
- **A13. `AnyElement` and `AllElement`.** (a) Quantifiers over the elements of one timestamp: the
  transition occurs if `fence` holds for at least one, or for every one, the accumulator (`bool`
  in the short overloads) holding the result. (b) `AnyElement` matches a single element that
  meets `fence`. The role of `accumulatorBoolField` is undescribed.
- **A14. What the fluent members mean.** They are declared but not described, so R25 to R28, R32
  and R33 are inferences from names and types. Open in particular:
  - What `Edit`'s action receives (formerly R29). (a) The automaton the chain has built so far,
    so that its changes, made with the `Afa` members of R17, become part of the pattern (an
    inference from the parameter's type). (b) The type does not fix it: a copy, or the automaton
    at another stage of construction. Which state numbers it sees is unstated either way.
  - Where a chained member places its symbol (formerly R31). `AnyElement` and `AllElement` "Add
    to the current pattern a new pattern symbol", which does not say where; for the members of
    R26 to R29 no text says even that. (a) After what the receiver holds, so that symbols are
    matched in the order of the calls. (b) Before what the receiver holds. (c) Not in sequence
    with the receiver's symbols at all, for instance as an alternative to them. (d) In sequence
    with the receiver's symbols but between two of them, so neither before nor after the whole
    pattern (this arises only when the receiver holds two or more symbols in sequence). (e)
    Inside one branch of the receiver's pattern only: where the receiver holds a disjunction
    ("the disjunction of other patterns", `XML:Or`), in sequence with the symbols of one
    alternative and not of the others, so that `Or(A, B)` followed by a symbol `X` becomes
    `Or(Concat(A, X), B)`. (f) Any other placement the sources do not exclude. Readings (a) to
    (e) are candidates; no claim is made that they are every placement.
  - Whether a builder function's parameter holds an empty pattern (formerly R31). (a) Yes. (b) It
    does not follow from any text.
  - Whether a combinator called on a builder that already holds symbols (a) appends its argument
    patterns after them, so that `KleeneStar(f)` iterates `f` alone, or (b) also takes the
    receiver's pattern as an operand.
  - Whether DF2 and passing `IPattern.AFA` to DA agree; whether `null` may be passed for
    `MultiElement`'s functions.
- **A15. `FollowedByImmediate`.** Which events count as lying between A and B (R39): in the
  two-stream overload, those of either stream or of one. Whether A and B may have equal times;
  whether one event may be B of one pair and A of the next; which times measure the duration.
  (The earlier reading, that only an event meeting a predicate counts, is withdrawn: R39.)
- **A16. Does a pattern made by `SingleElement` or `ListElement` accept once its transition is
  taken?** (formerly R20.) Each returns "A pattern whose first transition is the one just
  created" (the overloads with a register: "A pattern with an updatable register whose first
  transition is the one just created"); no entry says which state that transition ends in or
  whether it is final. (a) Yes: it ends in a final state, so the pattern alone matches one
  element or list. (b) Not established: the pattern may have no final state until one is added
  (the word first does not make the destination final). The fluent members of R26 inherit the
  question.
- **A17. An element that no arc leaving the instance's state accepts.** (a) The instance ends
  without a match. (b) The instance stays in its state and the element is passed over. (c) The
  instance starts again from the start state. The sources say only that a fence "must be met for
  the transition to occur".

## Source differences

- **C1.** In `XML:SingleElement`, the `ARegex` overload taking
  `Expression<Func<TInput, bool>> condition` and an `Expression<Func<TInput, TRegister>>`
  aggregator has the summary "succeeds on every stream element seen", though its parameter text
  says the condition "must be met"; R18 follows the parameter.
- **C2.** The DP overloads' summary says "Create AFA using the Regex.* API or direct AFA
  specification". They take a builder function, not an AFA, and the declared class is `ARegex`.
- **C3.** `XML:RemoveFinalState` has the summary "Remove a final state from the AFA." and
  describes its parameter as "The state being added as a final state." R17 follows the summary.

## Sources consulted

- XML (extract `upstream-b3d6b9b-v3`): every member cited above, and `ConsecutivePairs` (a
  separate operator, not defined here), `ARegex`, `Clone`, `ArcType`, `IAbstractPatternRoot`,
  `IsSyncTimeSimultaneityFree`, and the members of `AfaTypes.cs` and `CompiledAfaPipeBase.cs`
  marked for internal use, which add no rule.
- All eight text sources, searched for: pattern, detect, automaton, AFA, regex, regular
  expression, Kleene, FollowedBy, state machine, matcher, sequence. Read: TRILL14 p.6; CEDR07
  p.3, p.4 and p.6 (its `SEQUENCE` operator); INT p.10 and QWG p.26 (for R37 and R38).
- `_temporal-model.md`, `Count.md`, `AlterEventDuration.md`, `RULINGS.md`; `PROCESS.md` sections 1
  to 6 and `[withheld: SCHEMA.md]`, for context only. (`RULINGS.md` added by the advisor's adjudication of
  2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file cites it. The opening's
  "Builds on" list is left as it is.)
