# Average

Builds on `_temporal-model.md` (`M7` and the like) and follows the shape of `Sum.md` and
`Count.md`. `(inferred from ...)` marks a rule that the cited text implies but does not state.

## Signature

`XML:Average` lists 65 overloads, in five families of 13, one for each selector type `T` of:
`sbyte`, `short`, `int`, `long`, `byte`, `ushort`, `uint`, `ulong`, `float`, `double`, `decimal`,
`BigInteger`, `Complex`. The `int` member of each family is quoted; the others differ only in
the types, which the table gives.

**V1**, the stream operator: "Computes a time-sensitive average aggregate over ints using
snapshot semantics. Note that the accumulator internally is a long datatype."

```csharp
public static IStreamable<TKey, double> Average<TKey, TPayload>(this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, int>> selector)
```

**V2**, the stream operator with a nullable selector: "Computes a time-sensitive average
aggregate over nullable ints using snapshot semantics. Note that the accumulator internally is a
long datatype and that nulls have no affect on the average."

```csharp
public static IStreamable<TKey, double?> Average<TKey, TPayload>(this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, int?>> selector)
```

**V3** and **V4**, the same two as aggregates, with the same summaries, used as
`source.Aggregate(w => w.Average(selector))`:

```csharp
public IAggregate<TSource, AverageState<long>, double> Average(Expression<Func<TSource, int>> selector)
public IAggregate<TSource, AverageState<long>, double?> Average(Expression<Func<TSource, int?>> selector)
```

**V5**, the aggregate on a filtered window, `w.Where(p).Average(selector)`, with the summary of
V1 and a nullable result:

```csharp
public new IAggregate<TSource, AverageState<long>, double?> Average(Expression<Func<TSource, int>> selector)
```

(That V3 and V4 are methods of `Window<TKey, TSource>`, and V5 of `FilteredWindow<TKey, TSource>
: Window<TKey, TSource>`, is inferred from the file each entry names and from `new`. No `new`
overload takes a nullable selector, so on a filtered window a nullable selector gives V4.) (The
tag [XML:FilteredWindow] added by the advisor's adjudication of 2026-12-19 14:46 under the owner's
word of 2026-12-18 18:38: the declaration of V5's class named no source there.)
[XML:FilteredWindow]

| selector type `T` | accumulator | result: V1, V3 | result: V2, V4, V5 |
|---|---|---|---|
| `sbyte`, `short`, `int`, `long` | `long` | `double` | `double?` |
| `byte`, `ushort`, `uint`, `ulong` | `ulong` | `double` | `double?` |
| `float` | `float` | `float` | `float?` |
| `double` | `double` | `double` | `double?` |
| `decimal` | `decimal` | `decimal` | `decimal?` |
| `BigInteger` | `BigInteger` | `double` | `double?` |
| `Complex` | `Complex` | `Complex` | `Complex?` |

The accumulator is the type each summary names (for an `int` selector, "the accumulator
internally is a long datatype"; for a `byte` selector, "a ulong datatype"), and the type argument
of the state that the aggregate overloads declare: `AverageState<A>` for the accumulator `A` of
the table (for an `int` selector, `AverageState<long>`). (Corrected by the advisor's adjudication
of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
`[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 6; it read: "The accumulator is the
type each summary names ("the accumulator internally is a long datatype") and the type argument of
the state, `AverageState<long>`.")

R1 to R7, R9 to R11, R14 and R15 apply to all five families. R8 and R12 apply to V2 and V4, R13
to V5.

## Parameters

- `source`: "The stream over which to compute an average to snapshot semantics."
- `selector`: "A selector expression describing what part of the incoming data is to be
  aggregated." It maps a payload to a `T` (V1, V3, V5) or a `T?` (V2, V4). [XML:Average]
- There is no window parameter: the window is whatever lifetimes the input events have.
  [`Sum.md` Parameters]

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

`S_k(t)` is the input snapshot of key `k` at time `t` (model M7). `v(p)` is `selector(p)`.
`N_k(t)` is the multiset of values that count at `t`: `v(p)` for every `p` in `S_k(t)` (V1, V3);
the non-null ones (V2, V4); those of the rows that pass the filter (V5; for V4 on a filtered
window, the non-null ones of those rows).

- **R1.** For every key `k` and time `t` at which `N_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element, whose payload is the mean of `N_k(t)`: the sum of its
  values divided by their number. The result is "A stream of data whose payloads have been
  averaged acccording to snapshot semanics."
  The ground of that value (the owner's ruling of 2026-12-03, 15:54; `RULINGS.md` RG31). The
  value is the arithmetic mean of the values that count, their sum divided by their number,
  and the ground is the mathematical definition of a mean, with `XML:Average`. That is
  DERIVED, by the step that follows. Both checkers confirmed the step on 2026-12-03, one of
  them on a second, narrower reading, of the step alone (RG31, Status).
  The step. `XML:Average` says what the operator computes, "Computes a time-sensitive
  average aggregate over ints using snapshot semantics." (V1), and what it returns, "A
  stream of data whose payloads have been averaged acccording to snapshot semanics." So the
  value output for `k` at `t` is the average of the values of the snapshot at `t` that
  count, `N_k(t)`: with a nullable selector those are its non-null values, since "nulls
  have no affect on the average" (V2; R8), and on a filtered window they are those of the
  rows that pass (R13, which infers it). `XML:Average` does not say what an average is, and
  the step takes the word in its mathematical definition, the arithmetic mean: the mean of
  finitely many numbers, at least one of them, is their sum divided by their number. So the
  average that `XML:Average` names is the sum of the values of `N_k(t)`, as numbers, divided
  by their number. The step's one premise that no source states is that the word "average"
  in `XML:Average` has that definition. The step is of numbers. It does not say how the
  quotient is formed in the result type, which is A3, or what the sum is in the accumulator
  where an addition is not exact or leaves the range, which is A4 and A5.
  Support only, and not the ground (the same ruling, item 2): the inference from the
  accumulator, which this rule first gave for the value, and which is kept here as it was
  written.
  (That the average is the sum divided by the count
  is inferred: no source gives the arithmetic of the built-in. `XML:AverageState` is "The state
  object used in average aggregates", and two entries declared in the same file, taken to be its
  fields, are `public T Sum`, "The sum of all data seen so far.", and `public ulong Count`, "The
  count of all events so far."; the result of an aggregate is computed from that state, by "an
  expression that describes how to compute a final result from an aggregate state"; UDA p.3
  says of its example "Only when calculating an output value does the aggregate actually divide
  sum by count to calculate the average.") This is stated for inputs on which every addition
  and subtraction is exact in the accumulator type (A4, A5) and on which the three readings of
  A3 give the same value. With exact accumulation, a sufficient condition for the three readings
  to return the exact mean is that the sum, the count and the mean are exactly representable in
  the result type and, for an integer accumulator (`long`, `ulong`, `BigInteger`), that the count
  divides the sum. A3 governs agreement on a rounded value. (Corrected by the advisor's
  adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 3; it read: "That needs at least
  that the sum and the count are exactly representable in the result type, that the mean is, and,
  for an integer accumulator (`long`, `ulong`, `BigInteger`), that the count divides the sum.")
  For any other input, A3 to A5 govern. (Corrected by the advisor's adjudication of 2026-12-19
  08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 4; it read: "For any other input
  the value is A3.")
  (narrowed in the fold: the draft asked only that the mean be representable, which does not
  make the readings of A3 agree.) A mean of zero is output like any other value (as `Sum.md`
  R16).
  [XML:Average; XML:AverageState; XML:Sum; XML:Count; XML:ComputeResult; UDA p.3; model M9, M14]
- **R2.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty: no zero and no
  null is output. (inferred, as `Sum.md` R2: the aggregate operator outputs only "for the
  non-empty aggregates".) `S_k(t)` not empty but `N_k(t)` empty: R12 and A7.
  [TRILL14 p.7; INT p.13; `Sum.md` R2]
- **R3.** Each event whose value counts (`N_k(t)`; R8) contributes its value once to the sum and
  one to the count. Events with equal payloads contribute separately. (inferred, as `Sum.md` R3.)
  (Its first sentence corrected by the advisor's adjudication of 2026-12-18 under the owner's
  word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261218-2100-pinae-round3-corrections.md]`, item 1; it
  read "Each event contributes its value once to the sum and one to the count.") [UDA p.2; model M11]
- **R4.** An event `[Vs, Ve)` whose value counts contributes at `t` exactly when `Vs <= t < Ve`. (Corrected
  by the same adjudication, item 3; it read "An event `[Vs, Ve)` contributes at `t` exactly when
  `Vs <= t < Ve`.") [model M2, M7]
- **R5.** The output has the grouping key of the events it averages, and a payload of the result
  type in the table: the bare value, not a struct. The mean of integer values is a `double` in
  V1 and V3 and a `double?` in V2, V4 and V5, and so is the mean of `BigInteger` values; of
  `float` values a `float` in V1 and V3 and a `float?` in V2, V4 and V5. Keys are averaged
  separately.
  [XML:Average; model M12, M14]
- **R6.** For a key, the output value can change only at the start or the end of one of its
  input events: "an aggregate can only change its output value in response to a change in the
  input synopsis". (Over a filtered window: `RULINGS.md` RG74, a pointer added by the advisor's
  adjudication of 2026-12-18.) [UDA p.1; model M8]
- **R7.** Snapshot-equivalent inputs give snapshot-equivalent outputs, where R1 is exact.
  [XML:Average; model M9, M25]
- **R8.** (V2, V4.) An event whose `v(p)` is null adds nothing to the sum and nothing to the
  count: "nulls have no affect on the average"; the semantics of the built-in aggregates "is to
  ignore null values". [XML:Average; UDA p.6]
- **R9.** The selector receives the payload only. (inferred from its type.) [XML:Average;
  model M13]
- **R10.** `source.Average(selector)` and `source.Aggregate(w => w.Average(selector))` give the
  same output. (inferred from the identical summaries; `Aggregate` "Applies an aggregate to
  snapshot windows on the input stream".) As one of several aggregates in one `Aggregate(...)`
  call it contributes, for each snapshot, what this file gives that snapshot: the value of R1 on
  the inputs for which it is stated (elsewhere, A3 to A5), or R12 and A6, or A7; for a filtered
  position at a non-empty snapshot where no row passes its filter, what it contributes in such a
  call is not this file's to say: `Aggregate.md` R3 and A4. (The words "; for a filtered position
  at a non-empty snapshot where no row passes its filter, what it contributes in such a call is
  not this file's to say: `Aggregate.md` R3 and A4" added by the advisor's adjudication of
  2026-12-19 10:52 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1052-pinaj-r2-not-clean-round3-last.md]`, point (c).) (Corrected again
  by the advisor's adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 4; it read: "what this file gives
  that snapshot: the value of R1, or R12 and A6, or A7.") (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word
  of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read:
  "As one of several aggregates in one `Aggregate(...)` call it contributes the value of R1 for
  each snapshot.") [XML:Average; XML:Aggregate; UDA p.4]
- **R11.** Timing is that of `Count.md` R11 and R13: the value that begins at `T` is output once
  sync time has moved past `T`. [TRILL14 p.7; INT p.13; model M32]
- **R12.** (V2, V4.) A non-empty snapshot whose values are all null has one output element: "an
  aggregate must also be prepared to return a value for cases where a snapshot consists of only
  null values". (inferred, as `Sum.md` R15.) The same holds for V4 on a filtered window when at
  least one row passes the filter and the value of every passing row is null: the aggregate is
  computed over the passing rows, which are then a non-empty snapshot of null values under
  both readings of `Where.md` A4. (inferred from `Where.md` R9; added in the fold.) Its payload
  is A6. [UDA p.6; `Where.md` R9]
- **R13.** (V5.) For a snapshot in which at least one row passes the filter, the value is the
  mean over the passing rows, as a nullable, on the inputs for which R1 is stated (elsewhere, A3
  to A5). (inferred from R1 and `Where.md` R9.) (Corrected by the advisor's adjudication of
  2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 4; it read: "the value is the mean
  over the passing rows, as a nullable.") No row passes: A7. [XML:Average; `Where.md` R9]
- **R14.** (Inside `GroupApply`.) In `GroupApply(keySelector, s => s.Average(selector), ...)`
  each group has its own mean, over the snapshot of its own sub-stream, on the inputs for which
  R1 is stated (elsewhere, A3 to A5); a group with no live event has no output. (inferred from
  `GroupApply.md` R3 and R6 and from R1 and R2.) (Corrected by the advisor's adjudication of
  2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 4; it read: "each group has its own
  mean, over the snapshot of its own sub-stream; a group with no live event has no output.")
  [`GroupApply.md` R3, R6, R7]
- **R15.** (After a tumbling window.) Under the conditions of `Count.md` R8, for each key and
  window, the input snapshot is constant throughout the window and consists of the events
  assigned to it. If none is assigned, the output is empty throughout (R2). Where at least one
  value counts, the output throughout is the mean of the values that count, on the inputs for
  which R1 is stated (R1; elsewhere, A3 to A5). (That sentence corrected by the advisor's
  adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 4; it read: "Where at least one
  value counts, the output throughout is the mean of the values that count (R1; A3 to A5).") Where
  events are assigned and no value counts: for V2 or V4, where every value that could count is
  null, R12 and A6; for V5, or V4 on a filtered window, where no row passes, A7. For a single
  point event as the only input, the output, where there is one, has a lifetime of `d` ticks (as
  `Sum.md` R14). (inferred from R1, R2 and `TumblingWindowLifetime.md` R7, under the conditions
  of `Count.md` R8.) (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word
  of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 2; it read:
  "(After a tumbling window.) As `Sum.md` R12 and R14, with the mean in place of the sum.")
  [`Sum.md` R12, R14]

## Event form

- For each key, the output events have non-overlapping lifetimes and together cover the times
  at which `S_k(t)` is not empty (V5, or V4 on a filtered window, with no passing row: A7). For a
  time at which `N_k(t)` is not empty, this is stated on the inputs for which R1 is stated
  (elsewhere, A3 to A5).
  (inferred from R1, R2, R6, R12.) ("V5, or V4 on a filtered window, with no passing row": corrected by
  the advisor's adjudication of 2026-12-18 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261218-2042-pinae-r1-result.md]`, point 2; it read "V5 with no passing row".)
  ("on the inputs for which R1 is stated (elsewhere, A3 to A5)": added by the advisor's
  adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 11. Made its own sentence by the
  advisor's adjudication of 2026-12-19 08:46 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 10; it read: "(V5, or V4
  on a filtered window, with no passing row: A7), on the inputs for which R1 is stated (elsewhere,
  A3 to A5).")
- Start edge when time moves past a change, end edge at the key's next change, as `Count.md`.
  [TRILL14 p.7; INT p.13]
- A new event where the mean does not change: A1. Interval or edge pair: A2.

## Edge cases

- **Empty input; punctuation only.** No output data events (R2). Punctuations: model MA4.
- **Simultaneous timestamps.** One value for each key, the mean over `N_k(t)` where it is not
  empty, on the inputs for which R1 is stated (R1; elsewhere, A3 to A5); `S_k(t)` not empty but
  `N_k(t)` empty: R12 and A7. (Corrected again by the advisor's adjudication of 2026-12-19 08:20
  under the owner's word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`,
  point 4; it read: "One value for each key, the mean over `N_k(t)` where it is not empty (R1);
  `S_k(t)` not empty but `N_k(t)` empty: R12 and A7.") (Corrected by the advisor's
  adjudication of 2026-12-18 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261218-2100-pinae-round3-corrections.md]`, item 5; it read "One value for each
  key, over all its events alive (R1).")
- **Intervals touching at a boundary.** At the boundary the ending event no longer counts; the
  starting event counts if its value counts (R4). (Corrected by the advisor's adjudication of
  2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "At the boundary only
  the starting event counts (R4).")
- **A single event.** Throughout `[Vs, Ve)`: where `v(p)` is not null, the value `v(p)` in the
  result type, on the inputs for which R1 is stated (R1; elsewhere, A3 to A5); where it is null
  (V2, V4), one output element whose value is open (R8, R12, A6). Over a filtered window, a passing
  row with a null value is R12 and a rejected row is A7. (Corrected by the advisor's adjudication
  of 2026-12-18 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261218-2025-next-pin-texts.md]`, point 5; it read: "The value `v(p)`, in the
  result type, throughout `[Vs, Ve)` (R1; A3).") (", on the inputs for which R1 is stated (R1;
  elsewhere, A3 to A5)": corrected by the advisor's adjudication of 2026-12-19 09:03 under the
  owner's word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0903-pinai-r2-h1-h8-round3-last.md]`,
  point 8; it read: " (R1; A3)".)
- **A group whose events all end.** Any output of the key ends with its last event (R2); on a
  filtered window under reading (a) of A7, it ends when its last passing row ends. ("Any output of
  the key": corrected by the advisor's adjudication of 2026-12-19 08:46 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 2; it
  read: "Its output".) (The words after "(R2)": added
  by the advisor's adjudication of 2026-12-18 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261218-2100-pinae-round3-corrections.md]`, item 7.)
- **Events that never end.** Those whose value counts count at every `t` with `Vs <= t < ∞` (R4).
  (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "They count at
  every `t >= Vs` (R4).") (Corrected by the advisor's adjudication of 2026-12-19 12:20 under the
  owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, heading "every
  `t >= Vs`"; it read: "Those whose value counts count at every `t >= Vs` (R4).") (The pointer
  "part A, row 10" in the note before named by its heading by the advisor's adjudication of
  2026-12-19 12:49 under the owner's word of 2026-12-18 18:38, point 3.5.)
- **Extreme values.** A3, A4, A5.

## Ambiguities

- **A1. A new output event when the input changes but the mean does not?** As `Count.md` A1.
- **A2. Interval or edge pair?** As `Count.md` A2.
- **A3. How the quotient is formed.** Reading (a): the sum and the count are converted to the
  result type and divided there, as the example of UDA p.3 writes `(double)state.Sum /
  state.Count`. Reading (b): the exact mean, rounded once to the result type. That is: reading (b)
  forms the exact quotient of the sum supplied by A4 and A5 and the count supplied by A4, wherever
  those operands admit such a quotient, and rounds it once to the result type. Where that sum is
  the exact sum of the values and that count is their number, that quotient is their exact mean;
  elsewhere it need not be. Reading (b) sets aside no reading of A4 or A5. For a snapshot whose
  own count, or own exact sum, is out of its range, no reading of A3 gives a value by itself: the
  quotient is formed from the sum and the count that A4 gives, and A4 is open there. (Added by the
  advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0343-nextpin-texts.md]`, items 5 and 6; the first three sentences are a
  RULING, `RULINGS.md` RG78. Corrected by the advisor's adjudication of 2026-12-19 03:58 under the
  owner's word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0358-pin-ag-round1-fold.md]`, item 2;
  the second sentence read: "It is the exact mean of the values only where that sum is their exact
  sum, and it sets aside no reading of A4 or A5.") Reading (c): the division is done in the
  accumulator type and then converted, as TRILL14 p.7 writes `(s, c) => s / c`; for integers that
  drops the fraction. Both passages are examples, not the built-in, and no source gives the
  division for
  `BigInteger`, `decimal` or `Complex`. The readings can differ even where the mean is
  representable: under (a) when the sum is not exactly representable in the result type, under (c)
  whenever the count does not divide the sum. R1 is stated only where they agree.
  Two things are still open, and listed as such by the owner's ruling of 2026-12-03 (15:54,
  item 4; `RULINGS.md` RG31). First, what an Average over an integer type returns when the
  mean is not an integer. The definition gives the type of that result, `double` in V1 and
  V3 and `double?` in V2, V4 and V5 (the table of the Signature; R5), and it does not give
  the value: R1 is stated only where the readings of A3 agree; that the count divides the sum is
  part of R1's sufficient condition for that (corrected by the advisor's adjudication of
  2026-12-19 03:58 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0358-pin-ag-round1-fold.md]`, item 3; it read: "R1 is stated only where
  the count divides the sum"). For any other input
  readings (a) and (b) stand as they are written above; reading (c) stood with them when
  the list was made, and is since set aside for these overloads, as written next. Second,
  how a `decimal` division rounds: no source gives the division for `decimal`, as said
  above. The ground that R1 has for the mean (RG31) is of numbers, and by the owner's
  ruling of ~16:57 the same day it does not by itself set reading (c) aside. Reading (c) is
  set aside by a convention of his (`RULINGS.md` RG33, as reworded by RG34), which is
  written next.
  Reading (c), set aside for 45 overloads by CONVENTION (the owner's rulings of 2026-12-03,
  ~16:57 and ~20:06; `RULINGS.md` RG33, RG34; stated as a rule under Conventions, below).
  The convention, in his words of ~20:06: "In forming the quotient from the sum and the
  count, the only permitted departure from the exact quotient is rounding in the result
  type. A fraction that the result type can hold is not dropped before conversion." Added
  by ruling of 2026-12-05 (the owner's answer of ~14:00; `RULINGS.md` RG43), in his words:
  "A departure in the division that the C# specification permits (Types, 8.3.7: an
  operation carried out at higher precision and then converted to the result type, or a
  result type without subnormals) is not counted against this convention. The comparer
  reports it in the middle zone with its permission." It
  governs this point, A3, only. A4 (overflow) and A5 (inexact accumulators, NaN, infinity)
  are unchanged and keep their own readings and rulings (the same ruling; RG34). At ~16:57
  he had worded it of Average's output and the exact mean, with no limit. By his word of
  ~20:06 that wording was wider than its intent; it is kept in RG33, as the record. Under
  the convention reading (c) is set aside for the 45 overloads whose accumulator is an
  integer type, and for those only: in his words of ~16:57, "it truncates before
  conversion, which is not rounding in the result type". The setting aside is a CONVENTION
  and not DERIVED. Readings (a) and (b) stand. A result is reported as "against
  CONVENTION", and comes to the owner before it is counted as a defect, when it matches
  reading (c) and neither (a), (b) nor the two `CS 8.3.7` permissions gives that value. A
  value that a permitted reading also gives is judged by the comparison rule, like any
  other. (Qualified by ruling of 2026-12-05; `RULINGS.md` RG43. `CS 8.3.7` is the C#
  specification, Types, 8.3.7, and its two permissions are those of the sentence added
  above.) For the other 20 overloads, whose accumulator is `float`, `double`, `decimal` or
  `Complex`, (c) and (a) are the same reading, and nothing is set aside for them ("What
  the setting aside does not reach", below).
  How it came to be a convention. The owner's rulings of 16:14 and 16:26 the same day
  (`RULINGS.md` RG32) made the setting aside wait on two steps: the mean step, which is the
  step of R1, and a step from the mean step to (c). The ruling of 16:14 was worded for
  every overload, and its ground reaches the 45 (the ruling of 16:26; RG32). Both checkers
  read both steps on 2026-12-03. Both confirmed the mean step (R1). The step to (c) was
  confirmed by one checker, conditionally on its stated premises, and refused by the other.
  By the ruling of 16:26 (c) then went to the owner, and he upheld the refusal: "the mean
  step alone does not separate rounding in the result type from truncation earlier, and
  that is why 1 is a CONVENTION and not DERIVED" (his "1" is the convention, as he then
  worded it; RG33).
  The step that was refused is no longer written in this point. It is kept in RG32 (Basis,
  item 2), as the record.
  The result type of each overload. The setting aside turns on it, so it is given for all
  65, from `XML:Average`: by the line of each entry's heading in the extract (its file:
  RG32, Recorded), where the result type is the last type argument of the type returned, as
  `double` is in `IStreamable<TKey, double>` (V1, line 35) and in
  `IAggregate<TSource, AverageState<long>, double>` (V3, line 584). The selector types are in
  the order of the Signature, and the lines are in that order; "the first eight" are `sbyte`
  to `ulong`, each with a `?` in V2 and V4.
  V1: `double` for `sbyte`, `short`, `int`, `long`, `byte`, `ushort`, `uint` and `ulong`
  (lines 3, 19, 35, 51, 67, 83, 99 and 115); `float` for `float` (131); `double` for
  `double` (147); `decimal` for `decimal` (163); `double` for `BigInteger` (179); `Complex`
  for `Complex` (195).
  V2: `double?` for the first eight (211, 227, 243, 259, 275, 291, 307 and 323); `float?`
  for `float?` (339); `double?` for `double?` (355); `decimal?` for `decimal?` (371);
  `double?` for `BigInteger?` (387); `Complex?` for `Complex?` (403).
  V3: `double` for the first eight (562, 573, 584, 595, 606, 617, 628 and 639); `float` for
  `float` (650); `double` for `double` (661); `decimal` for `decimal` (672); `double` for
  `BigInteger` (683); `Complex` for `Complex` (694).
  V4: `double?` for the first eight (705, 716, 727, 738, 749, 760, 771 and 782); `float?`
  for `float?` (793); `double?` for `double?` (804); `decimal?` for `decimal?` (815);
  `double?` for `BigInteger?` (826); `Complex?` for `Complex?` (837).
  V5: `double?` for the first eight (419, 430, 441, 452, 463, 474, 485 and 496); `float?`
  for `float` (507); `double?` for `double` (518); `decimal?` for `decimal` (529); `double?`
  for `BigInteger` (540); `Complex?` for `Complex` (551).
  The table of the Signature gives the same types, in its columns "result: V1, V3" and
  "result: V2, V4, V5". So an Average over an integer type returns a `double`, or a
  `double?` in V2, V4 and V5. That holds for the eight selector types from `sbyte` to
  `ulong` and for `BigInteger`: 45 overloads. The result types of the 65 are `double`,
  `float`, `decimal` and `Complex`, and their nullable forms. These are the four types that
  part 2 of `Sum.md` A3 does not govern, part 2 governing the integer types only (the
  owner's ruling of ~15:05; RG30). So no overload returns an integer type, and there is none
  for which (c) is kept on that account.
  How reading (c) falls under the convention. This is of the 45 overloads whose accumulator is an
  integer type: `long`, `ulong` or `BigInteger` in the table, with a result of `double` (V1, V3)
  or `double?` (V2, V4, V5). Under (c) the division is done in the accumulator type, and "for
  integers that drops the fraction" (above). So where the count is not zero and does not divide
  the sum, (c) gives an integer, converted to the result type. Where a value counts, the count is
  zero only if it has left its range, and that is A4's open case. (Corrected by the advisor's
  adjudication of 2026-12-19 05:35 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0535-nextpin2-plan-and-merged-failure-withdrawn.md]`, item 6; it read:
  "So where the count does not divide the sum, (c) gives an integer, converted to the result
  type.") The fraction
  is dropped in the accumulator type, before the value reaches the result type: that is
  what the owner's words "truncates before conversion" name, and it is not rounding in the
  result type. An instance: for the values 1 and 2 the mean is 1.5, and (c) gives 1. Two
  things here are stated by no admitted source. The first is that the result types are not
  integer types, which is taken from the owner's ruling of ~15:05, as said above. The
  second is that a `double` holds values that are not integers, 1.5 among them. Neither is
  the premise of a step here: that (c) is set aside for the 45 is item 2 of the owner's
  ~16:57 answer, in his words above (RG33).
  What the setting aside does not reach. Readings (a) and (b) stand (item 2 of the ~16:57
  answer). They differ from each other only by rounding: (b) rounds the exact quotient of the sum
  and the count once, to the result type (`RULINGS.md` RG78; corrected by the advisor's
  adjudication of 2026-12-19 03:58 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0358-pin-ag-round1-fold.md]`, item 3; it read: "(b) rounds the exact
  mean once, to the result type"), and (a) rounds wherever the sum, the count or their quotient is
  not exactly representable in it. (That is said of a sum and a count that the result type
  holds to within rounding. What a conversion gives for a sum beyond that, which a
  `BigInteger` sum may be, no source says.) Where (a) or (b) gives a value other than the exact
  quotient of the sum and the count, the difference is made in the result type (corrected by the
  advisor's adjudication of 2026-12-19 04:08 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0408-pin-ag-round2-fold.md]`, item 2; it read: "Where (a) or (b) gives a
  value other than the mean, the difference is made in the result type."). A departure in the
  division that
  `CS 8.3.7` permits is not a further reading; it is covered by the sentence added to RG33
  on 2026-12-05. A3's readings stay as they are. (Added by ruling of 2026-12-05;
  `RULINGS.md` RG43.) Which of the two holds is not decided
  here. By the same item they are compared under the owner's comparison rule of ~14:05
  (RG30 cites it), and by item 5 of the answer that rule's tolerance for Average cites the
  convention as its ground. The rule belongs to the comparison and not to this definition:
  its bound and its cases are not restated here. (A pointer, added 2026-12-05: the rule is
  written in `_inexact-compare.md`, and its tolerance for Average is rule 4 there.) For the
  20 overloads whose accumulator is
  `float`, `double`, `decimal` or `Complex` the accumulator type is the result type, less
  its `?` (the table). The division of (c) is then done in the result type, as the division
  of (a) is, and no fraction is dropped for an integer type. So for these overloads (c) and
  (a) are the same reading (the owner's ruling of 16:26; RG32). Nothing is set aside for
  them: there (c) is (a), and it stands as (a) does. The setting aside, and its label
  CONVENTION, are of the 45 overloads only.
  What is still open after this. Of the two things listed above the first is narrower: for
  an Average over an integer type whose mean is not an integer, reading (c) is set aside,
  and what stays open is which of (a) and (b) holds, that is, how the mean is rounded to
  the result type where the two differ. The second, how a `decimal` division rounds, is as
  it was: the accumulator of that Average is its result type, (c) and (a) are the same
  reading for it, and none of the rulings of 16:14, 16:26 and ~16:57 says how that division
  rounds. R1's wording is not changed here.
- **A4. Overflow.** The sum is kept in the accumulator type and the count in a `ulong`. No
  source says what happens when either leaves its range: wrap, error or saturation, as
  `Sum.md` A3, including a running sum that leaves the range while the snapshot's sum is in it.
  Narrowed on 2026-12-03, as `Sum.md` A3 is, in the same two parts on the same two grounds
  (the owner's rulings; `RULINGS.md` RG29). A4 stays open only for a snapshot whose own
  exact sum, or whose own count, is out of its range: the exact sum of the values of
  `N_k(t)` against the range of the accumulator type, and their number against the range of
  the count. Since the owner's ruling of ~15:05 the same day (`RULINGS.md` RG30) that holds
  as it is written for the count, and for the sum where the accumulator is an integer type,
  which part 2 governs; for the sum in the other four accumulators see A5, and "What this
  leaves" in `Sum.md` A3.
  Part 1, history. Set aside, as conflicting with model M9: every reading under which a
  running sum, or a running count, that has left its range changes the output for the same
  snapshot. This part is DERIVED from M9 by the step of part 1 in `Sum.md` A3, with the
  summaries of `XML:Average`, which compute the average "using snapshot semantics" (V1, V2),
  in the place of `XML:Sum`'s (its confirmation: RG29, Status).
  Part 2, partial sums. For the sum, this part governs the integer accumulators only, as
  part 2 of `Sum.md` A3 governs the integer types only (the owner's ruling of 2026-12-03,
  ~15:05; `RULINGS.md` RG30). In the table of the Signature those are `long`, `ulong` and
  `BigInteger`: every accumulator but `float`, `double`, `decimal` and `Complex` (A5).
  (`BigInteger` is an integer type under part 2 by the owner's ruling of 15:54 the same day.
  What the admitted excerpt `DOTNET:BigInteger` gives of that type, and what follows for a sum of
  its values, are under "What this leaves" in `Sum.md` A3; `RULINGS.md` RG31.) (The tag
  "`DOTNET:BigInteger`" added after "the admitted excerpt" at the pin after pin as by the advisor's
  adjudication of 2026-12-20 12:42 under the owner's word of 2026-12-18 18:38.) Set
  aside, for the integer accumulators: every reading under which a partial sum of the values
  of `N_k(t)` itself stays at the limit or raises an error while their exact sum is within
  the range. Where, for an integer accumulator, the exact sum of the values of `N_k(t)` is
  representable in the accumulator type, the sum that the mean is formed from is that value;
  where their number is within the range of the count, the count is that number. A count of
  a snapshot's own values passes through no number greater than theirs, so for the count
  part 2 says only that. The ground of this part is not M9. This part is a CONVENTION
  decided by the owner, as part 2 of `Sum.md` A3 is, on which it rests (RG29). The step
  written for it takes the mathematical definition of a sum, with
  `XML:Average`, which names an average ("Computes a time-sensitive average aggregate over
  ints using snapshot semantics.", V1) and no sum; that the average is the sum divided by
  the count is R1's. Since the owner's ruling of 15:54 the same day (`RULINGS.md` RG31) R1
  gives that a ground of its own, the mathematical definition of a mean, with `XML:Average`,
  by a step that both checkers confirmed on 2026-12-03; R1's inference from the accumulator
  is support only. The step is that of part 2 in `Sum.md` A3, with that
  premise added. Of the step in `Sum.md`, one checker confirmed it on its stated premise
  and the other refused it (`Sum.md` A3, part 2; RG29, Status). So by the owner's ruling
  this part is his convention, and it is not labelled DERIVED. The rule itself is
  unchanged. An engine result that departs from this part, for example one formed from a
  partial sum that stays at the limit or raises an error where the exact sum is within the
  range, is reported as "against CONVENTION" and goes to the owner before it is counted as
  a defect (the owner's ruling of 2026-12-03, ~20:06; `RULINGS.md` RG34). That is his
  standing rule for every rule labelled CONVENTION, and it is kept in `PROCESS.md`. How the
  quotient
  is formed from that sum and that count is A3, and rounding in an inexact accumulator is
  A5; neither is decided here. For the accumulators `float`, `double`, `Complex` and
  `decimal` part 2 does not govern the sum, and what stands for it is in A5.
  A wrapping reading applied to the sum or the count is set aside by neither part: under
  wrap-around addition the running total is the wrapped sum of the current snapshot (the
  wrap-around step in `Sum.md` A3).
- **A5. Inexact accumulators** (`float`, `double`, `Complex`). As `Sum.md` A4: the sum may depend
  on the order of additions and subtractions, and on NaN or infinite values that entered and
  left. For `float` the summary says the accumulator is a `float`.
  Since 2026-12-03 this point stands as `Sum.md` A4 does (the owner's ruling; `RULINGS.md`
  RG27). The running-total reading, under which the sum is the total after every addition
  and subtraction so far, is set aside wherever it makes the output depend on values that
  have left. That covers rounding left behind by values that have left, and a NaN or an
  infinite value that entered and left. The reading is kept, marked as set aside, as in
  `Sum.md` A4. This is DERIVED from model M9 by the step written in `Sum.md` A4, with the
  summaries of `XML:Average`, which compute the average "using snapshot semantics" (V1, V2),
  in the place of `XML:Sum`'s. The reading that stands: the sum is that of the values of
  `N_k(t)`, added in some order, and no source gives the order.
  The reading that stands and the exact sum (the owner's rulings of 2026-12-03, ~15:05 and
  15:34; `RULINGS.md` RG30). What follows is of the sum that the mean is formed from, and it
  is as `Sum.md` A4 has it for a sum. Part 2 of A4 governs the integer accumulators only.
  For the accumulators `float`, `double` and `Complex` the reading that stands holds as it
  is written, also where a partial sum of the values of `N_k(t)` is rounded, or becomes
  infinite under reading (d) of `Sum.md` A3, while their exact sum is representable in the
  accumulator type, and also where `N_k(t)` holds a NaN or an infinite value. A result for
  one of these three accumulators is compared with this definition under the owner's
  comparison rule for inexact aggregates, of the same day (RG30 cites it); its bound and its
  cases are not restated here, and it adds no reading to this point.
  The `decimal` accumulator is not assumed exact, and part 2 of A4 does not govern it.
  Whether `decimal` addition rounds or raises when a result is in range but not
  representable is NOT ESTABLISHED from the admitted sources; the passages of
  `DOTNET:Decimal` and the step are written in `Sum.md` A4. The sum in a `decimal`
  accumulator follows the reading that stands, the values of `N_k(t)` added in some order,
  and it is judged by the owner's sufficient test, as `Sum.md` A4 quotes it, under the three
  conditions written there. As there, the test is one of representability, and a
  representable result is not by itself a statement of what the arithmetic does. Both
  checkers found, on 2026-12-03, that `DOTNET:Decimal` does not state that `Decimal.Add`
  returns the exact result when that result is representable (RG30, Status). A finding
  under the test rests on that unstated premise.
  All of this is of the sum. What it gives for the mean depends on how the mean is formed
  from the sum and the count. That the average is the sum divided by the count is R1's: its
  ground there is the mathematical definition of a mean, with `XML:Average`, and its step
  is confirmed by both checkers (the owner's ruling of 2026-12-03, 15:54; `RULINGS.md` RG31,
  Status). How the
  quotient is formed is A3, with the two things that A3 lists as still open, and it is not
  resolved here. How a difference in the result of an Average over `decimal` is judged is
  not decided by this definition (RG31).
- **A6. The value for a non-empty snapshot whose values are all null (V2, V4).** Reading (a):
  null. UDA p.6 says of its example "As there is no meaningful average in this case, the most
  appropriate choice is for the aggregate to output null, which also requires making the output
  type of the aggregate nullable", and `XML:Average` gives these overloads a nullable result
  ("exactly" before "these": deleted by the advisor's adjudication of 2026-12-18 under the owner's
  word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261218-2100-pinae-round3-corrections.md]`, item 8).
  Not said: that the built-in does so; where `XML:Average` declares a state (the aggregate
  overloads), it is an `AverageState<…>`, whose type argument varies with the selector type, and
  not `NullOutputWrapper<TState>`, the state type of the aggregate that
  `MakeOutputNullableAndOutputNullWhenEmpty` returns (`Sum.md` R15). (Corrected again by the
  advisor's adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 6; it read: "and not the
  `NullOutputWrapper<TState>` that `MakeOutputNullableAndOutputNullWhenEmpty` returns.")
  (Corrected by the advisor's adjudication of 2026-12-19 06:10 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0610-nextpin2-r1-not-clean-10b-nullpayload.md]`, point
  6; it read: "its declared state, `AverageState<long>`, is not the `NullOutputWrapper<TState>`
  that".)
  Reading (b): whatever dividing a sum over no values by a count of zero gives in the result
  type; no Trill source names it. Convention C3 of `Sum.md` was decided for Sum only.
- **A7. A filtered window in which no row passes (V5; V4 on a filtered window).** The readings
  of `Where.md` A4: (a) no output; (b) one output. Under (b) its value is the question of A6;
  the nullable result of V5, where V3 has the same type less its `?`, fits null. No source
  says. Rows that pass but whose values are all null (V4): R12. Under either reading of `Where.md`
  A4 and of this A7, the operands of A3 to A5 for one Average over a filtered window are the
  selected values of the passing rows in V5 and the non-null selected values of those rows in V4.
  A rejected row contributes neither a value to the sum nor one to the count. Whether that sum, a
  partial sum or a running value of those operands, or their number, can be held (A4, A5) is
  judged on those operands. (Added by the advisor's adjudication of 2026-12-19 under the owner's
  word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 6;
  DERIVED; see `RULINGS.md` RG76. Widened by the advisor's adjudication of 2026-12-19 05:47 under
  the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0547-nextpin2-blind-results-and-texts.md]`, point 10: it read "Under
  reading (a) of `Where.md` A4 and `Average.md` A7, the operands", and the sentence on whether
  that sum or their number can be held was added.) A filtered Average position in a call with a
  merger: `RULINGS.md` RG79, DERIVED. (A pointer added by the advisor's adjudication of
  2026-12-19 08:12 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0812-qa-rg79-qb-open.md]`, point 10; folded by
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 1.)
- **A8. The selector.** As `Sum.md` A8.

## Conventions (decided by the owner)

Two, entered in `RULINGS.md`. The first is stated here as a rule. The second is entered as a
pointer to where its wording lives:

- **Convention RG33. In forming the quotient from the sum and the count, the only permitted
  departure from the exact quotient is rounding in the result type (A3 only).** Decided by
  the owner, 2026-12-03 (answer recorded ~16:57), and reworded by him the same day so that its
  scope is in its words (answer recorded ~20:06; RG34): "In forming the quotient from the
  sum and the count, the only permitted departure from the exact quotient is rounding in
  the result type. A fraction that the result type can hold is not dropped before
  conversion." Added by ruling of 2026-12-05 (his answer of ~14:00; RG43), in his words: "A
  departure in the division that the C# specification permits (Types, 8.3.7: an operation
  carried out at higher precision and then converted to the result type, or a result type
  without subnormals) is not counted against this convention. The comparer reports it in
  the middle zone with its permission."
  His words of ~16:57 were: "CONVENTION, decided by me: the only permitted
  departure of Average's output from the exact mean is rounding in the result type. A
  fraction that the result type can hold is not dropped before conversion." By his word of
  ~20:06 that wording was wider than its intent, and the words of ~20:06 are the
  convention. Set aside under it (A3): reading (c), for the 45
  overloads whose accumulator is an integer type (`long`, `ulong` or `BigInteger`), and for
  those only. Readings (a) and (b) stand. For the other 20 overloads (c) and (a) are the
  same reading, and nothing is set aside. No source settles it, which is why it is a
  CONVENTION and not DERIVED: no source gives the division of the built-in (A3), and the
  mean step of R1 is of numbers. In the owner's words, "the mean step alone does not
  separate rounding in the result type from truncation earlier, and that is why 1 is a
  CONVENTION and not DERIVED". A result is reported as "against CONVENTION", and comes to
  the owner before it is counted as a defect, when it matches reading (c) and neither (a),
  (b) nor the two `CS 8.3.7` permissions gives that value. A value that a permitted reading
  also gives is judged by the comparison rule, like any other. (Qualified by ruling of
  2026-12-05; RG43. `CS 8.3.7` is the C# specification, Types, 8.3.7, and its two
  permissions are those of the sentence added above.) Not decided by RG33:
  which of (a) and (b) holds, and how a `decimal` division rounds (A3). The convention
  governs A3 only, how the quotient is formed from the sum and the count. That is the
  owner's ruling of ~20:06: "The convention reaches A3 only." A4 and A5 are of that sum and
  that count, and by the same ruling the convention does not reach them: "A4 (overflow) and
  A5 (inexact accumulators, NaN, infinity) are unchanged and keep their own readings and
  rulings." (RG34.) [`RULINGS.md` RG33, RG34]
- **Convention RG29, part 2. For the integer accumulators, the sum that the mean is formed
  from is the exact sum where it is representable (A4, part 2).** A pointer, not a
  restatement: the wording is in A4, under "Part 2, partial sums", with what that part says
  of the count, and in `RULINGS.md` RG29 (Decides; Basis, part 2), and it stays there. It is
  the rule of `Sum.md` A3, part 2, carried to the sum of an Average. It is not convention
  RG33, above, which governs A3 only (RG34). Ruled by the owner on 2026-12-03 (answer recorded
  ~14:30, item 5), and limited by him, for the sum, to the integer accumulators the same
  day (~15:05; RG30). A CONVENTION since 2026-12-03, as part 2 of `Sum.md` A3 is, on which
  it rests: by the condition of the ~14:30 ruling (RG29) and the check of folds 1 to 7, in
  which one checker confirmed the step of `Sum.md` A3, part 2, and the other refused it
  (RG29, Status). Entered here by his ruling of 2026-12-03, ~20:25 (RG35), so that this
  section lists every convention of this definition. The entry changes nothing of A4.
  [`RULINGS.md` RG29, RG30, RG34, RG35]

## Source differences

- **C1.** TRILL14 p.7 says "one could write Average as" `w.Sum()` and `w.Count()` merged by
  `s / c`, with no selector. `XML:Average` takes a selector and, for integer types, returns
  `double` in V1 and V3 and `double?` in V2, V4 and V5.

## Sources consulted

- `XML:Average`, `XML:AverageState`, `XML:Sum` and `XML:Count` (the field entries),
  `XML:Aggregate`, `XML:Window`, `XML:FilteredWindow`, `XML:SkipNulls`,
  `XML:MakeOutputNullableAndOutputNullWhenEmpty`, `XML:OutputDefaultWhenEmpty`,
  `XML:NullOutputWrapper`. In the fold, from the v3 extract: `XML:ComputeResult`,
  `XML:InitialState`, `XML:Accumulate`, `XML:Deaccumulate`, `XML:Difference`.
- UDA p.1-7. QWG p.16-18. TRILL14 p.6-7. INT p.12-13. BP, HA, ING and CEDR07: searched for the
  word `average`; nothing on the operator.
- `_temporal-model.md`, `Count.md`, `Sum.md`, `Where.md`, `GroupApply.md`,
  `TumblingWindowLifetime.md`.
- `CS 8.3.7`: the C# specification, Types, 8.3.7, as `SOURCES.md` admits it. Cited in A3 and in
  Conventions, for its two permissions. (Added 2026-12-05; `RULINGS.md` RG43.)
- `DOTNET:Decimal`, through `Sum.md` A4: the admitted excerpt only (`RULINGS.md` RG30, Basis). Cited
  in A5. (Added at pin ar by the advisor's adjudication of 2026-12-20 07:01 under the owner's word
  of 2026-12-18 18:38.)
- `DOTNET:BigInteger`, through `Sum.md` A3: the admitted excerpt only (`RULINGS.md` RG31,
  Recorded). Cited in A4. (Added at the pin after pin as by the advisor's adjudication of
  2026-12-20 12:42 under the owner's word of 2026-12-18 18:38.)
- `Aggregate.md`, `RULINGS.md`, `_inexact-compare.md`. (`Aggregate.md` and `_inexact-compare.md`
  added by the advisor's adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18
  18:38. `RULINGS.md` added by the advisor's adjudication of 2026-12-20 03:24 under the same word.
  This file cites all three. The opening's "Builds on" list is left as it is.)
