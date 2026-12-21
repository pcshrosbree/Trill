# Sum

Builds on `_temporal-model.md` (`M7` and the like) and follows the shape of `Count.md`.
`(inferred from ...)` marks a rule that the cited text implies but does not state.

## Signature

`XML:Sum` lists 52 overloads of the operator, in four families of 13, one for each numeric type
`T` of: `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`,
`decimal`, `BigInteger`, `Complex`. The `int` member of each family is quoted; the others differ
only in the type. (The file also lists an unrelated field, `public T Sum`, "The sum of all data
seen so far.")

**S1**, the stream operator: "Computes a time-sensitive sum aggregate over ints using snapshot
semantics."

```csharp
public static IStreamable<TKey, int> Sum<TKey, TPayload>(this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, int>> selector)
```

**S2**, the stream operator with a nullable selector: "Computes a time-sensitive sum aggregate
over nullable ints using snapshot semantics. Note that nulls have no affect on the sum." The
result type is not nullable.

```csharp
public static IStreamable<TKey, int> Sum<TKey, TPayload>(this IStreamable<TKey, TPayload> source, Expression<Func<TPayload, int?>> selector)
```

**S3** and **S4**, the same two as aggregates, with the same summaries, used as
`source.Aggregate(w => w.Sum(selector))`:

```csharp
public IAggregate<TSource, int, int> Sum(Expression<Func<TSource, int>> selector)
public IAggregate<TSource, int, int> Sum(Expression<Func<TSource, int?>> selector)
```

(That S3 and S4 are methods of `Window<TKey, TSource>` is inferred from UDA p.4, where the
argument of `Aggregate` has that type: "The type of both a and b above are
Research.Trill.Window<TKey, TSource>".)

R1 to R7, R9 to R14 and R16 apply to all four families. R8 and R15 apply to S2 and S4. For S3 and S4
these rules are stated for the one-aggregate call `source.Aggregate(w => w.Sum(selector))`, which
R10's first sentence equates with the operator. When `w.Sum(selector)` is one of several aggregates
in an `Aggregate(...)` call, R10's last sentence governs it: it contributes, for each snapshot, what
R10 gives that snapshot, and the call's output is that of `Aggregate.md`. (From "For S3 and S4" to
here: clarified by ruling of 2026-12-08, `RULINGS.md` RG47.) (The words "for each snapshot, what R10
gives that snapshot" in place of "the value of R1 for each snapshot", at pin as by the owner's words
of 2026-12-20 00:15, which approved the sentence, and 08:40, which dropped its parenthesis;
`RULINGS.md` RG47, Note.)

## Parameters

- `source`: "The stream over which to compute a sum according to snapshot semantics."
- `selector`: "A selector expression describing what part of the incoming data is to be
  aggregated." It maps a payload to a value of type `T` (S1, S3) or `T?` (S2, S4). [XML:Sum]
- There is no window parameter: the window is whatever lifetimes the input events have.
  [QWG p.17; UDA p.1]

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there.

## Rules

`S_k(t)` is the input snapshot of key `k` at time `t` (model M7). `v(p)` is `selector(p)`.

- **R1.** For every key `k` and time `t` at which `S_k(t)` is not empty, the output snapshot for
  `k` at `t` has exactly one element, whose payload is the sum of `v(p)` over the elements `p` of
  `S_k(t)`. The result is "A stream of data whose payloads have been summed acccording to
  snapshot semanics." This is stated for inputs on which every addition and subtraction of the
  values is exact in `T`, in whatever order and over whatever running totals the key's history
  gives (A3, A4); a final sum that `T` can hold is not enough. A snapshot whose values are all
  null is R15 (its value: A5), and a sum of zero is output like any other value (R16).
  [XML:Sum; UDA p.1; TRILL14 p.6-7; model M9, M14]
- **R2.** Where `S_k(t)` is empty, the output snapshot for `k` at `t` is empty: Sum never outputs
  zero for an empty snapshot. (inferred, as `Count.md` R2: the aggregate operator outputs only
  "for the non-empty aggregates"; and QWG p.18 says of a windowed Sum "there is only one output
  row, since there was only one reporting period that contained data".)
  [TRILL14 p.7; INT p.13; QWG p.18]
- **R3.** Each event contributes `v(p)` once, where `v(p)` is not null (R8). Events with equal
  payloads contribute separately. (inferred: the aggregate is updated "in response to an event
  entering or leaving the synopsis".) (Its first sentence corrected by the advisor's adjudication
  of 2026-12-18 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261218-2100-pinae-round3-corrections.md]`, item 2; it read "Each event
  contributes `v(p)` once.") [UDA p.2; model M11]
- **R4.** An event `[Vs, Ve)` whose `v(p)` is not null (R8) contributes at `t` exactly when
  `Vs <= t < Ve`. (Its first sentence corrected by the same adjudication, item 4; it read "An event
  `[Vs, Ve)` contributes at `t` exactly when `Vs <= t < Ve`.") Where one event
  ends and another starts at the same time, the one ending no longer contributes at that time,
  and the one starting contributes where its `v(p)` is not null. (as `Count.md` R4.) (Corrected
  by the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "Where one event ends
  and another starts at the same time, only the one starting contributes at that time.")
  [model M2, M7]
- **R5.** The output has the grouping key of the events it sums, and a payload of type `T`: the
  selector's type, without its nullability. The payload is the bare value: "Note that the output
  payload is a long, not a struct or class". Keys are summed separately; an ungrouped stream is
  one group. [XML:Sum; QWG p.17; TRILL14 p.6; model M12, M14]
- **R6.** For a key `k`, the output value can change only at a time that is the start or the end
  of one of `k`'s input events: "an aggregate can only change its output value in response to a
  change in the input synopsis". [UDA p.1; model M8]
- **R7.** The output snapshots depend only on the input snapshots: snapshot-equivalent inputs
  give snapshot-equivalent outputs, where R1 is exact. [XML:Sum; CEDR07 p.10 Def. 11; model M25]
- **R8.** (S2, S4.) An event whose `v(p)` is null contributes nothing; the sum is over the
  non-null values. "Note that nulls have no affect on the sum"; the semantics of the built-in
  aggregates "is to ignore null values". A snapshot whose values are all null: R15.
  [XML:Sum; UDA p.6]
- **R9.** The selector receives the payload only: not the key and not the event's times.
  (inferred from its type.) [XML:Sum; model M13]
- **R10.** `source.Sum(selector)` and `source.Aggregate(w => w.Sum(selector))` give the same
  output. (inferred from the identical summaries; `Aggregate` "Applies an aggregate to snapshot
  windows on the input stream".) As one of several aggregates in an `Aggregate(...)` call it
  contributes, for each snapshot, what this file gives that snapshot (R1 on the inputs for which
  it is stated, elsewhere A3 and A4; or R15 with its value A5; on a filtered window, A7; for a
  filtered position at a non-empty snapshot where no row passes its filter, what it contributes in
  such a call is not this file's to say: `Aggregate.md` R3 and A4), the results being combined "on
  a per-snapshot basis". (The words "; for a filtered position at a non-empty snapshot where no
  row passes its filter, what it contributes in such a call is not this file's to say:
  `Aggregate.md` R3 and A4" added by the advisor's adjudication of 2026-12-19 10:52 under the
  owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1052-pinaj-r2-not-clean-round3-last.md]`, point (c).) (Corrected again
  by the advisor's
  adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 3; the brackets read: "(R1, or R15
  with its value A5; on a filtered window, A7)".) (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "As one of
  several aggregates in an `Aggregate(...)` call it contributes the value of R1 for each snapshot,
  the results being combined "on a per-snapshot basis".") [XML:Sum; XML:Aggregate; TRILL14 p.7;
  UDA p.4]
- **R11.** Timing is that of `Count.md` R11 and R13: output for a time `t` is not produced before
  input time has reached `t`, and the value that begins at `T` is output once sync time has
  moved past `T`: the operator outputs start edges "When sync-time moves forward".
  [TRILL14 p.7; INT p.13; model M22, M32]
- **R12.** (After a tumbling window.) In `source.TumblingWindowLifetime(d, o).Sum(selector)`, for
  each key `k` and window: if at least one of `k`'s events is assigned to the window, the output
  for `k` is the sum of their values throughout the window, on the inputs for which R1 is stated
  (elsewhere, A3 and A4); if none is, it is empty throughout. (inferred from R1, R2 and
  `TumblingWindowLifetime.md` R7, under the conditions of `Count.md` R8.) (Corrected by the
  advisor's adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 3; it read: "the output for `k` is
  the sum of their values throughout the window; if none is, it is empty throughout.") QWG describes the same composition with `HoppingWindowLifetime`, which had no definition
  here when this was written (since pin y it has one, `HoppingWindowLifetime.md`): "The result
  is a stream of events, each of which covers a 3600 tick reporting period which reports the
  aggregate timeslice information for the prior 3600 period."
  [QWG p.17; `TumblingWindowLifetime.md` R7; `Count.md` R8]
- **R13.** (Inside `GroupApply`.) Each group has its own sum: "each group within a Group & Apply
  may have a different running sum". The rule is `GroupApply.md` R12.
  [UDA p.2; HA p.1; QWG p.18]
- **R14.** (After a tumbling window.) When a single point event is the only input, one aggregate
  output is produced, with a lifetime of `d` ticks; its value is that of R1 (a null value: R15,
  A5).
  "if a single point event is received and the tumbleDuration and offset are 100 and 0
  respectively, a single aggregate output is produced with a lifetime of 100 ticks". (inferred,
  as `Count.md` R9: the source says this of aggregates in general and for `d = 100`, `o = 0`.
  `XML:HoppingWindowLifetime` says the same of a hopping window with `windowSize` 100, `period`
  2 and `offset` 0; that operator had no definition here when this was written (since pin y it
  has one, `HoppingWindowLifetime.md`).)
  [XML:TumblingWindowLifetime; XML:HoppingWindowLifetime; `Count.md` R9]
- **R15.** (S2, S4.) A non-empty snapshot whose values are all null has one output element. "A
  side effect of ignoring null inputs is that an aggregate must also be prepared to return a
  value for cases where a snapshot consists of only null values"; the guide's example aggregate
  then "would have no choice but to calculate an average performed over a snapshot with no
  integer values". A helper can put null in the place of that value, "in lieu of invoking the
  ComputeResult expression on an empty snapshot"; that is a value too, not a missing event, and
  the built-in Sum is not wrapped by that helper or by `OutputDefaultWhenEmpty` (each returns
  an aggregate whose state type is `NullOutputWrapper<TState>`; `XML:Sum` declares
  `IAggregate<TSource, int, int>`, whose state type is `int`). The payload of that element is
  not stated by any source: A5. [UDA p.6, p.7; XML:Sum;
  XML:MakeOutputNullableAndOutputNullWhenEmpty; XML:OutputDefaultWhenEmpty]
- **R16.** On the inputs for which R1 is stated (elsewhere, A3 and A4), whether a key has an
  output at `t` is decided by its events, not by the value of its sum: a non-empty snapshot whose
  values sum to zero has one output element, zero, as R1 says. (Corrected again by the advisor's
  adjudication of 2026-12-19 08:46 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 3: the condition moved to
  the front; it read: "Whether a key has an output at `t` is decided by its events, not by the
  value of its sum: on the inputs for which R1 is stated (elsewhere, A3 and A4), a non-empty
  snapshot whose values sum to zero has one output element, zero, as R1 says.") (Corrected by the advisor's
  adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 3; it read: "a non-empty snapshot
  whose values sum to zero has one output element, zero, as R1 says.")
  `XML:Sum` computes the sum "using snapshot semantics", and "A result is present in the output
  at timestamp T if it is the result of Q applied to data that is" alive at T. A test on the
  aggregate's state is excluded by UDA p.6: for a snapshot of only null values, where a null
  value is never accumulated and the state is still the initial one, the aggregate must still
  "return a value" (R15). (inferred from these passages. The wording "for every distinct key
  associated with non-empty aggregate state" and "Entries in the AggregateByKey that are now
  empty are removed" does not say how empty is tested; INT p.13 gives its purpose as
  "empty-preserving semantics", which is R2.)
  [XML:Sum; INT p.1, p.13; UDA p.6; TRILL14 p.7; model M9]

## Event form

- For each key, the output events have non-overlapping lifetimes and together cover exactly the
  times at which `S_k(t)` is not empty (R15, R16). For a time at which a value of `S_k(t)` is not
  null, this is stated on the inputs for which R1 is stated (elsewhere, A3 and A4). (inferred from
  R1, R2 and R6.) (Corrected again by the advisor's adjudication of 2026-12-19 08:46 under the
  owner's word of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`,
  point 10; it read: "(R15, R16), on the inputs for which R1 is stated (elsewhere, A3 and A4).")
  (Corrected by the advisor's adjudication
  of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 3; it read: "together cover exactly
  the times at which `S_k(t)` is not empty (R15, R16).")
  [UDA p.1; INT p.13]
- The operator is described as issuing a start edge for a key's new value when time moves past
  the time of the change, and an end edge for the key's previous value when its state next
  changes. [TRILL14 p.7; INT p.13]
- Whether a new output event begins at a change that leaves the sum the same is A1; interval or
  edge pair is A2.

## Edge cases

- **Empty input.** No output data events (R2).
- **Simultaneous timestamps.** Events starting at `t` are summed at `t` together, an event whose
  `v(p)` is null adding nothing (R8): one value for each key, not one for each event, on the
  inputs for which R1 is stated (R1; elsewhere, A3 and A4; all values null: R15). (Corrected
  again by the advisor's adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 3; it read: "one value for
  each key, not one for each event (R1; all values null: R15).") (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word
  of 2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read:
  "Events starting at `t` are summed at `t` together: one value for each key, not one for each
  event (R1).")
- **Intervals touching at a boundary.** For `[a, b)` and `[b, c)` of one key, the sum at `b`
  does not include the first, and includes the second where its `v(p)` is not null (R4, R8).
  (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18
  18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "For `[a, b)`
  and `[b, c)` of one key, the sum at `b` includes only the second (R4).") If both have the same
  value and the sum does not change at `b`, one output event or two is A1.
  (The words "and the sum does not change at `b`" added at the pin after pin at by the advisor's
  adjudication of 2026-12-20 19:44 under the owner's word of 2026-12-18 18:38: where another event
  of the key starts or ends at `b`, the sum may change there.)
- **A single event** `[Vs, Ve)`. Throughout `[Vs, Ve)` its key's output snapshot is the value
  `v(p)` where `v(p)` is not null (R1) and, where it is null (S2, S4), one element whose value is
  zero (R15, A5, C3). It is empty elsewhere (R2). (Corrected by the advisor's adjudication of
  2026-12-18 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261218-2025-next-pin-texts.md]`, point 5; it read: "Its key's output snapshot is
  the value `v(p)` throughout `[Vs, Ve)` and empty elsewhere (R1, R2).")
- **Punctuation only.** No output data events (R2). Punctuations emitted: model MA4.
- **A group whose events all end.** Any output of the key ends where its last event ends; no zero
  follows (R2). A later event of the key starts a new output (R1 on the inputs for which it is
  stated, elsewhere A3 and A4; all values null: R15). ("all values null": corrected by the
  advisor's adjudication of 2026-12-19 09:03 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0903-pinai-r2-h1-h8-round3-last.md]`, point 3; it read: "a null value".)
  (Corrected by the advisor's adjudication of
  2026-12-19 08:46 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0846-pinai-r1-f1-f17-cleanup-closed.md]`, point 9; it read: "The key's
  output ends where its last event ends; no zero follows (R2). A later event of the key starts a
  new output.")
- **Values that cancel.** On the inputs for which R1 is stated (elsewhere, A3 and A4), a
  non-empty snapshot whose values sum to zero has one output element, zero (R1, R16). (Corrected
  by the advisor's adjudication of 2026-12-19 08:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0820-second-page-p1-p38.md]`, point 3; it read: "A non-empty snapshot
  whose values sum to zero has one output element, zero (R1, R16).")
- **Empty windows.** No output for the window (R2, R12).
- **Unbounded events.** Those whose `v(p)` is not null contribute at every `t` with `Vs <= t < ∞`
  (R4, R8). (Corrected by the advisor's adjudication of 2026-12-19 under the owner's word of
  2026-12-18 18:38, `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "They
  contribute at every `t >= Vs` (R4).") (Corrected by the advisor's adjudication of 2026-12-19
  12:20 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A, heading "every
  `t >= Vs`"; it read: "Those whose `v(p)` is not null contribute at every `t >= Vs` (R4, R8).")
  (The pointer "part A, row 10" in the note before named by its heading by the advisor's
  adjudication of 2026-12-19 12:49 under the owner's word of 2026-12-18 18:38, point 3.5.)

## Ambiguities

- **A1. Does a new output event begin when the input changes but the sum does not?** As
  `Count.md` A1, on the same sources. For Sum it also arises when an event of value zero starts
  or ends, when an event whose value is null starts or ends (S2, S4), and when the values
  starting and ending at one time are equal.
- **A2. Interval or edge pair?** As `Count.md` A2.
- **A3. Overflow.** The result type is the selector's type without its nullability (R5), so a sum
  of `sbyte` values is an `sbyte`. ("without its nullability (R5)": added by the advisor's
  adjudication of 2026-12-18 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261218-2100-pinae-round3-corrections.md]`, item 10.) No source says what
  happens when a sum leaves the range of `T`. Reading (a): it wraps
  round. Reading (b): an error is raised. Reading (c): it stays at the limit. Reading (d), for
  `float`, `double` and `Complex`: it becomes an infinite value. UDA p.3 only suggests wider
  types for a user-written Sum "to lessen the risk of overflow"; Figure 2 on UDA p.2 writes
  `(int)(oldSum + input)`, in an example, not the built-in. Under (b), (c) and (d) there is a
  second question: the operator is described as keeping a running sum to which values are added
  and from which they are subtracted (A4), so a running value may leave the range while the
  snapshot's own sum is within it. No source gives the range behaviour of any of the 13 types,
  or says whether `BigInteger` has a range at all; if it has none, A3 does not arise for it.
  (Since 2026-12-03 an admitted excerpt speaks of the range of `BigInteger`. It is quoted
  under "What this leaves", below, with what follows from it: `RULINGS.md` RG31.)
  The second question is answered by the owner's rulings of 2026-12-03 (`RULINGS.md` RG29),
  in two parts that stand on separate grounds. A running value is a value of the running sum
  just described, to which a value is added when its event enters and from which it is
  subtracted when its event leaves. A partial sum is a value reached on the way while the
  values of `S_k(t)` itself are added to one another. The exact sum of a snapshot is the sum
  of its values as numbers (for S2 and S4, of its non-null values: R8); it is one number,
  whatever the order of adding. A3 stays open only for a snapshot whose exact sum is out of
  the range; for such a snapshot readings (a) to (d) stand as they were. Since the owner's
  ruling of ~15:05 the same day (`RULINGS.md` RG30) that holds as it is written for the
  integer types, which part 2 governs; for the other four types see "What this leaves",
  below.
  Part 1, history. Set aside, as conflicting with model M9: every reading under which a
  running value that has left the range changes the output for the same snapshot. Such a
  reading gives two inputs that have the same `S_k(t)` different outputs for `k` at `t`,
  because a running value left the range in the history of one of them. This part is DERIVED
  from M9 by the step that follows (its confirmation: RG29, Status).
  The step of part 1. M9: "For a relational operator `O`, the output snapshot at `t` equals
  `O` applied to the input snapshots at `t`, for every `t`." M10: "The operators that follow
  M9 are selection, projection, join, union, difference, grouping and aggregates." `XML:Sum`
  computes each sum "using snapshot semantics". So the output for `k` at `t` is Sum applied
  to `S_k(t)`, and two inputs that have the same `S_k(t)` have the same output for `k` at
  `t`. Which values the running sum has taken before `t` is fixed by the key's history: by
  the events that have left, and by the order in which events entered and left. `S_k(t)`, a
  multiset (M7, M11), holds none of that. A reading of the kind set aside makes the output at
  `t` depend on it: for one `S_k(t)` it gives one output after one history and a different
  output after another. M9 gives one output. So such a reading cannot hold. The step is of a
  reading that does give two outputs for one `S_k(t)`; the two instances that follow show
  readings that do.
  An instance, for `sbyte`, one key. The range of `sbyte` is taken to be `-128` to 127. That
  is an assumption of the instances of this point, not a fact from an admitted source: none
  gives it. Input 1: 100 on `[0, 1)`, 100 on `[0, 1)` and 1 on `[0, 2)`. Input 2: 1 on
  `[0, 2)` only. On `[1, 2)` both have the same snapshot, the one value 1, whose own sum is
  1. In input 1 the three values come to 201, so a running value leaves the range in
  whatever order they are added. Under reading (c) applied to the running value, from a
  total of zero, adding 100, 100 and 1 gives 100, 127 and 127, and subtracting 100 and 100
  one at a time gives 27 and then `-73` on `[1, 2)`. Under reading (b) applied to it an
  error is raised. Input 2 gives 1 under every reading. M9 gives the two inputs the same
  output on `[1, 2)`.
  The step also covers a range that is left only through the order in which a snapshot's own
  values entered. For `sbyte`, let 100, 100 and `-100` enter one at a time and all be alive
  at `t`: their sum is 100. Under (c) applied to the running value, entering in that order
  they give 100, 127 and 27; entering as 100, `-100`, 100 they give 100, 0 and 100. The two
  inputs have the same `S_k(t)`.
  Part 2, partial sums. This part governs the integer types only (the owner's ruling of
  2026-12-03, ~15:05; `RULINGS.md` RG30). Of the 13 types of the Signature those are
  `sbyte`, `byte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong` and `BigInteger`: every
  type of that list but `float`, `double`, `decimal` and `Complex`, which the ruling takes
  out by name (A4). (`BigInteger` is an integer type under this part by the owner's ruling
  of 15:54 the same day, which names it (RG31); the ~15:05 ruling does not. What follows for
  it is under "What this leaves", below.) The reason of the ~15:05 ruling, in its words:
  "Their additions are exact unless they overflow." That sentence is the owner's; no
  admitted source gives the arithmetic of these types, and the step of part 2 does not use
  it. Set aside, for the
  integer types: every reading under which a partial sum of the values of `S_k(t)` itself
  stays at the limit or raises an error while the exact sum of `S_k(t)` is within the range.
  Where, for an integer type, the exact sum of the values of `S_k(t)` is representable in
  `T`, the output is that value. The ground of this part is not M9. This part is a
  CONVENTION decided by the owner (RG29). Its step, written below, takes the mathematical
  definition of a sum, with `XML:Sum`, and by the owner's ruling the part is his convention
  unless both checkers confirm that step. Both read it on 2026-12-03. One checker confirmed
  it on its stated premise. The other refused it: that the word "sum" fixes the output
  where a partial sum leaves the range is a premise added to the sources, and none of them
  states it. So this part is not labelled DERIVED. The rule itself is unchanged. The step
  stays below as it was written: it sets out the ground that the owner named for the rule,
  and it does not make the rule DERIVED. An engine result that departs from this part, for
  example a partial sum that stays at the limit or raises an error where the exact sum is
  within the range, is reported as "against CONVENTION" and goes to the owner before it is
  counted as a defect (the owner's ruling of 2026-12-03, ~20:06; `RULINGS.md` RG34). That
  is his standing rule for every rule labelled CONVENTION, and it is kept in `PROCESS.md`.
  Why part 2 needs a ground of its own. A reading can compute its value from the snapshot
  alone and still not give the snapshot's exact sum. For `sbyte`, under the assumption
  above, take the snapshot 100, 100 and `-100` and add its values in a fixed order, the
  largest first, with partial sums that stay at the limit: 100, 127 and then 27. The order
  is fixed by the values, so the result, 27, is a function of `S_k(t)` alone: every input
  that has this snapshot at `t` gets 27, whatever its history. M9 asks no more than that, so
  M9 does not exclude this reading, and part 1 does not reach it. The exact sum is 100. With
  partial sums that raise an error, the same order raises one at the second addition, 200
  being out of the range.
  The step of part 2. `XML:Sum` says what the operator computes, "Computes a time-sensitive
  sum aggregate over ints using snapshot semantics.", and what it returns, "A stream of data
  whose payloads have been summed acccording to snapshot semanics." So the value output for
  `k` at `t` is the sum of the values of `S_k(t)` (R1). `XML:Sum` does not say what a sum
  is, and the step takes the word in its mathematical definition: the sum of finitely many
  numbers is the one number that adding them gives. The addition of numbers is associative
  and commutative, so that number is the same in whatever order and grouping they are added:
  it belongs to the multiset of the values, and to no order of adding them. The definition
  has no partial sum in it, and no limit on one. So where that number is a value of `T`, the
  sum that `XML:Sum` names is that value, and the output is that value. A reading that gives
  such a snapshot another value, as the 27 above, or an error and no value, does not give
  its sum, and cannot hold. That the sum is taken over the values of `S_k(t)` is R1's, from
  "using snapshot semantics". What this step adds, that the sum is the exact one, does not
  come from M9. Its one premise that no source states is that the word "sum" in `XML:Sum`
  has its mathematical definition.
  Not in part 2: a non-empty snapshot whose values are all null. Its value is convention C3
  (A5).
  Reading (a), wrapping, is set aside by neither part. A step (its status: RG29, Status):
  under wrap-around addition the running total equals the wrapped sum of the current
  snapshot. For an integer type of `n` bits, wrap-around addition and subtraction are
  addition and subtraction modulo `2^n`. Addition modulo `2^n` is a group operation: it is
  associative and commutative, and every value has an inverse. So subtracting a value that
  was added restores the total, whatever was added or subtracted in between, and in whatever
  order. Every value subtracted from the running total was added to it earlier, since an
  event that leaves is one that entered (a selector that answers differently when its event
  leaves is A8). So at `t` the running total is the
  initial total plus the sum, modulo `2^n`, of the values of the events alive at `t`. The
  initial total is the same in every history; from a total of zero the running total is the
  wrapped sum of `S_k(t)`. That is a function of `S_k(t)` alone, so a wrapping reading does
  not conflict with M9. Where the snapshot's own sum is within the range, the wrapped sum is
  that sum. The same holds where values that leave together are first added into a temporary
  total, which wraps too, and that total is subtracted once (A4). It holds also of the
  partial sums of a snapshot's own values, a history in which nothing leaves: added with
  wrap-around in any order they end at the wrapped sum of `S_k(t)`, which is its exact sum
  where that is within the range. So part 2 does not set a wrapping reading aside. In the
  first instance of part 1, wrapping gives 100, `-56`, `-55`, 101 and then 1 on `[1, 2)`; in
  part 2's instance, the largest first, it gives 100, `-56` and then 100. (The figures of
  this point were checked by calculation on 2026-12-03, under the assumption stated for
  `sbyte`; they are steps, not a source's statement.)
  What this leaves. For the integer types, which part 2 governs, A3 is open only for a
  snapshot whose exact sum is out of the range. For a snapshot of one of those types whose
  exact sum is representable in `T` the output is that sum, by part 2, which is the owner's
  convention (RG29). For an integer type every sum
  within the range is representable. R1 states that value for fewer inputs, and R1's wording
  is not changed here.
  `BigInteger` (the owner's ruling of 2026-12-03, 15:54; `RULINGS.md` RG31). It is an
  integer type, under part 2. What the admitted excerpt `DOTNET:BigInteger` gives of the
  type follows, each passage a fact about the .NET type and no ground for what Trill does.
  The type "Represents an arbitrarily large signed integer." (line 12). It "is an immutable
  type that represents an arbitrarily large integer whose value in theory has no upper or
  lower bounds" (line 16). It "differs from the other integral types in .NET, which have a
  range indicated by their `MinValue` and `MaxValue` properties" (line 16). And: "Because
  the BigInteger type is immutable (see Mutability) and because it has no upper or lower
  bounds, an OutOfMemoryException can be thrown for any operation that causes a BigInteger
  value to grow too large." (line 18).
  The consequence for `BigInteger` is derived and not ruled: DERIVED from those passages,
  by a step that both checkers confirmed on 2026-12-03 (RG31, Status). The step. The values
  of a
  `BigInteger` snapshot are integers (line 12), and the exact sum of finitely many integers
  is an integer. By lines 12 and 16 the type sets, in theory, no upper and no lower bound on
  the integer that a value represents, and it has no range of the kind that the other
  integral types have. So the exact sum of such a snapshot is never out of a range of `T`,
  the type having none; in that sense it is representable in `T`, for every snapshot. So the
  case for which A3 is open for the integer types, a snapshot whose exact sum is out of the
  range, does not arise for `BigInteger`.
  What that consequence does not claim. The excerpt says that the bounds are absent "in
  theory" (line 16), and that an exception can be thrown for an operation that causes a
  value "to grow too large" (line 18); it does not say how large that is. So the consequence
  is of the type's range, which is absent. It is not a statement that an addition of
  `BigInteger` values always returns a value, and the excerpt gives none. What Sum outputs
  where a sum, a partial sum or a running value of `BigInteger` values is too large to be
  held is said by no source. Such a sum does not leave a range, so readings (a) to (d) are
  not readings of it; it is not decided here, and the sentence of part 2 is not read as
  giving an output for it.
  For `float`, `double`, `Complex` and `decimal` the case that this point first left to the
  owner is answered (his rulings of 2026-12-03; RG30), and A4 carries the answer. Part 1
  stands for these four types as for every type. Part 2 does not govern them: its step is
  written of any `T`, and by the ruling its conclusion is applied to the integer types only.
  For `float`, `double` and `Complex` A4's reading (a) stands, also where a partial sum of a
  snapshot's own values is rounded, or becomes infinite under reading (d), while the exact
  sum is representable in `T`; the value is then the snapshot's values added in some order,
  which can be another value than the exact sum. `decimal` follows that reading too, with
  what A4 says of it.
  One thing follows for this point. It is a consequence of the ruling that part 2 governs
  the integer types only (item 1 of the ~15:05 answer; RG30), and it is not itself ruled:
  DERIVED from that item, by a step that both checkers confirmed on 2026-12-03 (RG31,
  Status). The step. Part 1 sets aside readings of a running value only: a reading that computes its
  value from the snapshot alone is not reached by it ("Why part 2 needs a ground of its
  own", above). Part 2 is the part that sets aside readings of a partial sum of a snapshot's
  own values, and by that item it does not govern these four types. So for them no reading
  of such a partial sum is set aside, and what a partial sum of a snapshot's own values does
  when it leaves the range is A3's first question for them, as it is for a snapshot whose
  exact sum is out of the range. The owner has confirmed this as such a consequence
  (2026-12-03, 15:54; RG31), so it is no longer his to confirm. By the same answer, item 4
  of his ~14:30 answer (RG29), "A3 stays open only for a snapshot whose exact sum is out of
  range.", was worded for every type and holds for the integer types only.
  At a key and a time before the key's first row: `RULINGS.md` RG80, DERIVED, for the cases it
  states (a pointer added by the advisor's adjudication of 2026-12-19 17:39 under the owner's word
  of 2026-12-18 18:38; "for the cases it states" added by the adjudication of 19:03).
- **A4. Inexact types.** For `float`, `double` and `Complex` the result of adding depends on the
  order. Reading (a): the value is the snapshot's values added in some order. Reading (b): it is
  the running total after every addition and subtraction so far: "The Accumulate and
  Deaccumulate expressions add or subtract the payload of the corresponding event from the
  running sum" (UDA p.3, of its example). The described framework has a further path under
  (b): for events that leave together it builds "a temporary state (not exposed as an output)",
  accumulates those events into it, and subtracts that subtotal with `Difference` "to batch
  deaccumulate all of the events leaving the synopsis" (UDA p.2); the value can then depend on
  which events left together. (a) and (b) can differ after ordinary rounding, and not only in the
  last digits: where values have entered and left, the whole value can differ, as in the example
  that follows. They can also differ after a NaN or an infinite value has entered and left. (This
  sentence was corrected on 2026-12-03, by the owner's ruling: `RULINGS.md` RG26. It had named
  only the last digits and the NaN or infinite case.) No source defines the value for these
  types.
  Reading (b) is set aside wherever it makes the value depend on values that have left (the
  owner's ruling of 2026-12-03; `RULINGS.md` RG27). It is kept in this point, marked as set
  aside, so that a later source can reopen it. This is DERIVED from model M9, and the step
  is this. M9: "For a relational operator `O`, the output snapshot at `t` equals `O` applied
  to the input snapshots at `t`, for every `t`." M10: "The operators that follow M9 are
  selection, projection, join, union, difference, grouping and aggregates." `XML:Sum`
  computes each sum "using snapshot semantics". So the output for `k` at `t` is Sum applied
  to `S_k(t)`, and two inputs that have the same `S_k(t)` have the same output for `k` at
  `t`. A value that has left is not in `S_k(t)`. Where (b) makes the value at `t` depend on
  one, there are two inputs that have the same `S_k(t)` and different values at `t` under
  (b): one in which that value entered and left, and one in which it never entered. M9 gives
  them the same output, so (b) cannot hold there. What the step sets aside is that
  dependence, not the keeping of a running total: a running total whose value at every `t`
  is a function of `S_k(t)` alone is not touched by it. Where nothing has left, (b)'s total
  is the snapshot's values added in the order in which they entered, which is one of (a)'s
  orders. The step covers (b)'s further path in the same way, wherever that path makes the
  value depend on values that have left. It also covers the total after a NaN or an infinite
  value has entered and left, which depends on that value. Reading (a) stands, and the order
  in which it adds a snapshot's values is still given by no source.
  The owner's example, for `double` (S2 or S4, one key): 0.1 on `[0, 1)`, 0.2 on `[0, 1)` and
  null on `[0, 2)`. On `[1, 2)` the snapshot is not empty and its values are all null. Under
  (b), with the two values subtracted one at a time, the running total on `[1, 2)` is
  2.7755575615628914e-17, not zero. The order, from a total of zero: add 0.1, add 0.2, subtract
  0.1, subtract 0.2. The figures of this example, here and in the next paragraph, assume
  that `double` arithmetic is IEEE 754 binary64, rounding to the nearest value, with 0.1,
  0.2 and 0.3 the `double` values nearest to those decimals. That is an assumption of the
  example, not a fact from an admitted source: none gives the arithmetic of `double`. Under
  it the first sum is 0.1, the second is rounded to 0.30000000000000004, less 0.1 that is
  0.20000000000000004, and less 0.2 it is 2.7755575615628914e-17. Either order of the two
  additions, with either order of the two subtractions, gives the same total. On (b)'s
  further path the two events, which leave together, are first added into a temporary total,
  0.30000000000000004, and that is subtracted
  once: the total is then 0. Under (a) there is no value to add, and the value is zero, as in
  A5's reading (a). (The arithmetic was checked by calculation on 2026-12-03; it is a step, not
  a source's statement.)
  What the example shows, now that M9 governs (RG27): the residue, 2.7755575615628914e-17, is
  what (b) would give on `[1, 2)` by subtracting one value at a time, and M9 sets it aside.
  An input that holds only the null event on `[0, 2)` has the same snapshot on `[1, 2)`, and
  under (b) its total there is the zero it started from, nothing having been added or
  subtracted. The residue differs from that zero only through the 0.1 and the 0.2, which
  have left. The further path gives 0 in this example, and so depends on nothing that has
  left here; elsewhere it can. With 0.3 in place of the null, the snapshot on `[1, 2)` is the
  one value 0.3, and the further path gives 0.30000000000000004 or 0.29999999999999993, by
  the order of the three additions, and not 0.3. (Checked by calculation on 2026-12-03.)
  The all-null snapshot (S2, S4). For a non-empty snapshot whose values are all null the
  value is zero, for every type and after any history: convention C3 (A5). In the example
  that is the value on `[1, 2)`. (A condition written here earlier on 2026-12-03, that the
  history be exact, was withdrawn by the owner the same day: `RULINGS.md` RG28.)
  Reading (a) and the exact sum (the owner's ruling of 2026-12-03, ~15:05; `RULINGS.md`
  RG30). A3's part 2 governs the integer types only. For `float`, `double` and `Complex`
  reading (a) stands as it is written: the value is the snapshot's values added in some
  order. That is so also where a partial sum of the snapshot's own values is rounded, or
  becomes infinite under A3's reading (d), while the exact sum of the snapshot is
  representable in `T`; the value can then be another value than the exact sum. It is so
  also for a snapshot that holds a NaN or an infinite value. A3 defines the exact sum of
  values as numbers, and gives none for such a snapshot; its value is its values added in
  some order, as for any other snapshot of these types. A result for one of these three
  types is compared with this definition under the owner's comparison rule for inexact
  aggregates, of the same day (RG30 cites it), also for a snapshot that holds a NaN or an
  infinite value. That rule belongs to the comparison and not to this definition: its bound
  and its cases are not restated here, and it adds no reading to this point. (A pointer,
  added 2026-12-05: the rule is written in `_inexact-compare.md`; `RULINGS.md` RG43.)
  `decimal` (the owner's rulings of 2026-12-03, ~15:05 and 15:34; RG30). `decimal` is not
  assumed exact, and it is not one of the integer types that A3's part 2 governs. What the
  admitted excerpt `DOTNET:Decimal` gives of the type follows, each passage a fact about the
  .NET type and no ground for what Trill does. Its values range "from positive
  79,228,162,514,264,337,593,543,950,335 to negative
  79,228,162,514,264,337,593,543,950,335" (line 12). "The binary representation of a
  `Decimal` value is 128-bits consisting of a 96-bit integer number, and a 32-bit set of
  flags representing things such as the sign and scaling factor used to specify what portion
  of it is a decimal fraction." (line 16). "-(2^96^-1) is equal to MinValue, and 2^96^-1 is
  equal to MaxValue" (line 16; the same sentence writes the form of a value with the end
  points "-2^96^ to 2^96^", which does not agree with these extrema, and the step below uses
  the extrema). The scaling factor "is a number from 0 to 28 that represents the number of
  decimal digits" (line 20). Of `Decimal.Add(Decimal, Decimal)` the excerpt has three
  paragraphs, and gives them no headings: "Adds two specified Decimal values." (line 24),
  "The sum of `d1` and `d2`." (line 26) and "The sum of `d1` and `d2` is less than
  Decimal.MinValue or greater than Decimal.MaxValue." (line 28). The second is read here as
  what the method returns, and the third as the condition under which it raises an
  exception; no word of the excerpt says which each is, and the excerpt does not say that
  this is the only such condition. Its general remarks, that the type suits calculations
  that require "no round-off errors" and that it "does not eliminate the need for rounding"
  (both line 12), are of the type and name no operation.
  The step, from those passages. A `decimal` value is taken to be a whole number of at most
  `2^96 - 1` in size, with a sign, divided by `10^s` for a scale `s` from 0 to 28 (inferred
  from the passages; the excerpt does not write the form so). A value that is not a whole
  number then has a scale of 1 or more, and so is at most `(2^96 - 1)/10` in size. So a
  number that is not whole and is greater in size than that is not a `decimal` value, even
  where it lies between MinValue and MaxValue. The exact sum of two `decimal` values can be
  such a number: a whole number above `(2^96 - 1)/10` and at most `2^96 - 2`, added to a
  value greater than 0 and less than 1. For such a sum the excerpt does not say whether
  `Decimal.Add` returns a value or raises an exception; if it returns one, that value is not
  the exact sum, which is not a value of the type, and the excerpt does not say which value
  it is. So whether `decimal` addition rounds or raises when a result is in range but not
  representable is NOT ESTABLISHED from the admitted sources.
  What stands for `decimal`, by the owner's ruling. It follows reading (a), the snapshot's
  values added in some order (for S2 and S4, its non-null values: R8), and a result is
  judged by his sufficient test, in his words: "A result equal to the exact sum passes. A
  result that differs is a finding only where no order of addition can round, for which this
  is a sufficient test: scale every value to the largest scale present; if the sum of the
  absolute values then fits the type's 96-bit integer, every partial sum is exact. Otherwise
  the difference is informational." The test is sound as a test of representability, under
  three conditions: the values are valid `decimal` values, the largest scale present is at
  most 28, and the bound is computed in exact integers. The step: at the largest scale `s`
  present every value is a whole number `c_i` divided by `10^s`; if the sum of the absolute
  values of the `c_i` is at most `2^96 - 1`, then every partial sum, in every order, is a
  whole number of at most that size divided by `10^s`, and so is a value of the type. A
  representable result is not by itself a statement of what the arithmetic does. The test
  shows that every partial sum can be held exactly; that the type's addition then gives
  exactly that value is a further premise, which the test does not show. Both checkers
  found, on 2026-12-03, that the excerpt does not state it: `DOTNET:Decimal` does not say
  that `Decimal.Add` returns the exact result when that result is representable (RG30,
  Status). A finding under the test rests on that unstated premise. (The figures of
  this paragraph and of the step before it were checked by calculation on 2026-12-03; they
  are steps, not a source's statement.)
- **A5. The value output for a non-empty snapshot whose values are all null (S2, S4).**
  **Decided by convention C3 (the owner, 2026-11-22): reading (a), zero, for every type and after
  any history (his ruling of 2026-12-03; `RULINGS.md` RG28).** (Whether
  there is an output was settled in round 2 of the fold as R15, by UDA p.6: an aggregate that
  ignores nulls "must also be prepared to return a value" for such a snapshot. The reading set
  aside, no output, had no passage of its own: the one cited for it, UDA p.7, describes a
  helper that outputs null, which is a value.) No allowed source states the value for the
  built-in Sum; C3 decides it. The reading listed first is the one the sources make most direct.
  - (a) Zero. It is first for three reasons, none of which states the value the built-in Sum
    outputs for such a snapshot: it is the sum over no values, nulls having "no affect on the
    sum" (`XML:Sum`); the result type `T` cannot hold null, and the built-in Sum carries neither
    null-output helper (R15); and the guide's own example of a Sum starts from zero, "the
    expression for InitialState initializes it to zero" (UDA p.3, of `MySumAggregate` in Figure
    2). ("none of which states the value the built-in Sum outputs for such a snapshot": corrected
    by the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
    `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 1; it read: "none of which is a
    statement about the built-in Sum".)
  - (b) Another value of `T`: whatever the built-in aggregate computes from a state into which
    nothing was accumulated. No source gives the built-in Sum's initial state or its
    `ComputeResult`, and no source names any such value.
- **A6.** (withdrawn in round 2 of the fold: settled as R16. It asked whether a key's aggregate
  is empty when it holds no events or when its state equals the initial state, so that a
  non-empty snapshot summing to zero would give no output. `XML:Sum` "using snapshot semantics"
  and INT p.1 give the output from the data alive at the time, and UDA p.6 requires a value
  from an aggregate whose state is still the initial one, which excludes the test by state.
  The reading set aside rested only on the words "non-empty aggregate state" (TRILL14 p.7) and
  "now empty" (INT p.13), which do not say how empty is tested.)
- **A7. A filtered window.** `w.Where(p).Sum(selector)`: `XML:Sum` lists no overload for
  `FilteredWindow`, where `XML:Average` does. But the class is declared
  `FilteredWindow<TKey, TSource> : Window<TKey, TSource>`, so the S3 and S4 methods are
  available on it. (inferred from the declaration.) Open is a snapshot that holds rows of which
  none passes `p`. Reading (a): no output, as for `source.Where(p).Sum(selector)`. Reading (b):
  one output, zero, the snapshot counting as non-empty. These are the readings of `Where.md`
  A4. For one Sum, RG67 applies reading (a)'s equivalence to data events at every snapshot, under
  the same readings of this file (a pointer added by ruling of 2026-12-17). Under either reading,
  the values that A3's sums are over for one Sum: `RULINGS.md` RG75, DERIVED (a pointer added by
  the advisor's adjudication of 2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0040-correction-pin-texts.md]`, item 5). (Corrected by the advisor's
  adjudication of 2026-12-19 05:35 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0535-nextpin2-plan-and-merged-failure-withdrawn.md]`, item 8; it read:
  "Under reading (a), the values that A3's sums are over".) A filtered Sum position in a call
  with a merger: `RULINGS.md` RG77, DERIVED (a pointer added by the advisor's adjudication of
  2026-12-19 under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-0101-e3-rg77-and-rounda-nits.md]`, item 2). `XML:FilteredWindow` says only
  "additional semantics are applied when a filter is present". (The tag [XML:FilteredWindow] added
  by the advisor's adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18 18:38:
  the sentence "(inferred from the declaration.)" named no source.) [XML:FilteredWindow]
- **A8. The selector.** No source says how often it is evaluated, or covers one that throws or
  is not a pure function. "all input values will go through the transform function before
  calling the underlying aggregate" (UDA p.6), so a selector that answers differently when an
  event leaves than when it entered is not covered. A null payload: model M31.

## Conventions (decided by the owner)

Each entry is a rule that no source settles (C3, for A5), or a pointer to one (RG29, part 2, and
RG67). Decided by the owner; the readings it set aside are kept in the ambiguity it resolves, so that a
later source can reopen them.
(The words "(C3, for A5), or a pointer to one (RG29, part 2, and RG67)" added at the pin after pin
at by the advisor's adjudication of 2026-12-20 19:44 under the owner's word of 2026-12-18 18:38: two
of the section's three entries say "A pointer, not a restatement".)

- **C3. The value for a non-empty snapshot whose values are all null (A5): reading (a), zero.**
  Decided by the owner, 2026-11-22 17:15 PST. A non-empty snapshot whose values are all null
  outputs zero, for every type and after any history (his ruling of 2026-12-03; `RULINGS.md`
  RG28). A condition written into this entry earlier on 2026-12-03, that the history be exact
  (RG26), was withdrawn by him the same day and is not in force. No allowed source gives the
  value: R15 says only that
  there is one output element. An ANALOGY: LINQ's nullable `Sum`, as Microsoft documents it for
  `Sum(IEnumerable<Nullable<Int32>>)` and `Sum<TSource>(IEnumerable<TSource>, Func<TSource,
  Nullable<Int32>>)`: "Items in `source` that are `null` are excluded from the computation of the
  sum. This method returns zero if `source` contains no elements or all elements are `null`."
  (the admitted page `DOTNET:Enumerable.Sum`, Remarks of both overloads, quote VERIFIED). LINQ is
  not a source for Trill's `Sum`: this is an analogy, not support, and it is no ground for what
  Trill does. The page is cited for the quote only, so that the quote can be checked, not as a
  source for Trill's `Sum`. Set aside (A5): (b), another value of `T`. **No verdict
  rests on an expectation fixed under C3 alone** (the owner): a scenario C3 settles is a consistency
  check (PROCESS.md Step 5c), and any verdict needs independent support.
- **Convention RG29, part 2. For the integer types, the exact sum where it is representable
  (A3, part 2).** A pointer, not a restatement: the wording is in A3, under "Part 2, partial
  sums", and in `RULINGS.md` RG29 (Decides; Basis, part 2), and it stays there. Ruled by
  the owner on 2026-12-03 (answer recorded ~14:30, item 2), and limited by him to the integer
  types the same day (~15:05; RG30). A CONVENTION since 2026-12-03, by the condition of the
  ~14:30 ruling (RG29) and the check of folds 1 to 7, in which one checker confirmed the
  step of part 2 and the other refused it (RG29, Status). Entered here by his ruling of
  2026-12-03, ~20:25 (RG35), so that this section lists every convention of this
  definition. The entry changes nothing of A3. [`RULINGS.md` RG29, RG30, RG34, RG35]
- **Convention RG67. Under reading (a) of A7 (and of `Where.md` A4), one Count or one Sum over a
  filtered window admits, for data events, exactly the outputs that the same aggregate admits when
  applied after `Where(p)`, under the same readings of its own file. Added by ruling of 2026-12-17.**
  A pointer, not a restatement: the wording is in `RULINGS.md` RG67 (heading, and Decides, item 1),
  and it stays there; A7 points to it. A CONVENTION by the owner's ruling of 2026-12-16 16:42, not
  DERIVED. [`RULINGS.md` RG67]

## Source differences

- **C1.** TRILL14 p.7 writes `w.Sum()` with no selector. `XML:Sum` has no such overload.
- **C2.** `OutputDefaultWhenEmpty`: UDA p.6 says it will "output default(output data type)
  instead of invoking ComputeResult on an empty snapshot"; its XML summary says it returns
  "null". This bears only on R15 and A5.

## Sources consulted

- `XML:Sum`, `XML:Average` (declarations), `XML:Aggregate`, `XML:Window`, `XML:FilteredWindow`,
  `XML:ISummableAggregate`, `XML:SkipNulls`, `XML:MakeOutputNullableAndOutputNullWhenEmpty`,
  `XML:OutputDefaultWhenEmpty`, `XML:NullOutputWrapper`, `XML:TumblingWindowLifetime`,
  `XML:HoppingWindowLifetime`.
- UDA p.1-7. QWG p.16-18. TRILL14 p.6-7. INT p.1-2, p.12-13. HA p.1. CEDR07 p.10.
- `DOTNET:BigInteger` and `DOTNET:Decimal` (the admitted excerpts only; `RULINGS.md` RG30, Basis,
  for `DOTNET:Decimal`), cited in A3 and A4; `DOTNET:Enumerable.Sum` (the admitted page), cited in
  C3. (Added at pin ar by the advisor's adjudication of 2026-12-20 07:01 under the owner's word of
  2026-12-18 18:38.)
- `_temporal-model.md`, `Count.md`, `Where.md`, `TumblingWindowLifetime.md`, `Aggregate.md`,
  `GroupApply.md`, `HoppingWindowLifetime.md`, `RULINGS.md`, `_inexact-compare.md`. (`Aggregate.md`,
  `GroupApply.md`, `HoppingWindowLifetime.md`, `RULINGS.md` and `_inexact-compare.md` added by the
  advisor's adjudication of 2026-12-20 01:59 under the owner's word of 2026-12-18 18:38: this file
  cites them. The opening's "Builds on" list is left as it is.)
