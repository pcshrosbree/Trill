# ShiftEventLifetime

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state.

## Signature

From `XML:ShiftEventLifetime`, two overloads.

**S1**, a constant: "Shifts the lifetime by the specified amount of time".

```csharp
public static IStreamable<TKey, TPayload> ShiftEventLifetime<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long shiftAmount)
```

**S2**, a function of the start time: "Shifts the lifetime by the shiftSelector, which is a
function of the event start time".

```csharp
public static IStreamable<TKey, TPayload> ShiftEventLifetime<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    Expression<Func<long, long>> shiftSelector)
```

## Parameters

- `source`: "Source stream".
- `shiftAmount` (S1): "The amount to shift the Vs by", in application-time units (chronons:
  "one time unit (called a chronon)", QWG p.14; model M1).
- `shiftSelector` (S2): "Function which computes the amount to shift the Vs by", from the
  event's start time.

The sources state no restriction on any value, and no error for this operator, when the query
is built or when it runs. The only amount they show is 1 (QWG p.14). A negative amount: A1. A
time moved out of the time domain: A2.

Preconditions on the lambdas a query passes to it: `RULINGS.md` RG39, RG40 (ruled by the owner,
2026-12-04). A pointer, not a restatement: the wording is there. This definition fixes only what
`shiftSelector` is given and how its result is used (R2, R6); the rest is A5.

## Conventions (decided by the owner)

One for this operator, below (added by ruling of 2026-12-15). In force from elsewhere: model C1, C2 and C3 (`RULINGS.md` RG1, RG2).

- **Convention RG56. A shifted start or a shifted finite end with a value from 0 to 2^41 is within the time
  domain, at most `MaxSyncTime`, under S1 and S2 (A2, in part). Added by ruling of 2026-12-15.** A pointer, not
  a restatement: the wording is in `RULINGS.md` RG56 (heading, and Decides, items 1 to 3), and it stays there;
  the point it answers in part is A2. Ruled by the owner, 2026-12-15 (his ruling received at 11:28, point 1), and a
  CONVENTION by that ruling, which is its ground (RG56, Basis). A2 stays open for a time above 2^41 or below 0,
  for what the operator does with a time moved out of the domain, for `InfinitySyncTime` as the amount, and in
  every other part (RG56, Does not decide).
  [`RULINGS.md` RG56]

## Rules

For an input logical event `e` with lifetime `[Vs, Ve)`, the shift `k` is `shiftAmount` (S1) or
`shiftSelector(Vs)` (S2).

Scope of the rules, Event form and Edge cases: the operator accepts the amount and the input
(A1, A3, R7), and every shifted time is inside the time domain (A2; in part convention RG56, a pointer added by
ruling of 2026-12-15; model M1, M3, M29).
Elsewhere the ambiguity named governs. The stream is not partitioned: the model puts
partitioned streams "outside this file", and RG23 holds of them "within each partition".

- **R1.** Each input logical event gives exactly one output event; none is dropped or added.
  (inferred from "modifies the time interval associated with each event"; CEDR07 Def. 12
  likewise maps each event to one.) Stated for shifted times inside the time domain (A2; in part
  convention RG56, a pointer added by ruling of 2026-12-15).
  [QWG p.14; CEDR07 p.10 Def. 12]
- **R2.** For `k >= 0` and a finite `Ve`, the output lifetime is `[Vs + k, Ve + k)`: start and
  end move by the same amount, and the duration is kept. "Since both the start and end times
  would be pushed forward one chronon". (For amounts other than one chronon, zero among them,
  inferred from "by the specified amount of time". The parameter text names only "the Vs"; it
  does not say that the end stays.) For `k < 0`: A1. [QWG p.14; XML:ShiftEventLifetime]
- **R3.** `[Vs, ∞)` gives `[Vs + k, ∞)`: the end stays ∞. (inferred from QWG p.15 Figure 34,
  whose EndTime column reads `InfinitySyncTime` for the two events that have that end in the
  operator's input, p.13 Figure 30.) [QWG p.13, p.15; model M1]
- **R4.** The output event has the payload and the grouping key of its input event. (inferred
  from the return type and the summaries, which name only the lifetime.)
  [XML:ShiftEventLifetime]
- **R5.** (S1, `shiftAmount >= 0`.) For finite `t`, the output snapshot at `t` is the input
  snapshot at `t - shiftAmount`, and is empty where that time is below `MinSyncTime`. At ∞ the
  output snapshot is empty (model M7). So
  snapshot-equivalent inputs give snapshot-equivalent outputs. (inferred from R1 to R4.)
  [model M1, M7, M23]
- **R6.** (S2.) The selector is given the event's own `Vs` and nothing else: "a function of the
  event start time". If it is a pure function, events with equal starts get equal shifts, and
  one that returns a constant `c >= 0` gives the logical output of S1 with `c` (inferred from
  R2 and R3). S2 is defined on events, not snapshots: "A selector that reads an event's start time is
  of this kind too", so the pieces of a chopped lifetime may get different shifts.
  [XML:ShiftEventLifetime; model M26]
- **R7.** (Edge input.) An event given as a start edge and an end edge gives output
  snapshot-equal to that of the same event given as the interval `[Vs, Ve)`: "specifying the
  input as edge events instead of interval events has no real impact on the query result".
  (That the output is the one event `[Vs + k, Ve + k)` is inferred from R1, R2 and model M5:
  the two edges denote "the one event".) The shift needs only `Vs`, which an end edge carries
  ("Original start timestamp of the event"). A start edge with no end edge: R3. RG5 adds that
  the operator may instead refuse edge input with an error that names the cause.
  [QWG p.26; XML:CreateEnd; model M5, M27; `RULINGS.md` RG5]
- **R8.** The output is in non-decreasing sync time order; the order among equal sync times is
  not fixed (model MA5). Under S1 the input's order already gives it among data items that
  keep their form (inferred from R2 and R3: every data item's sync time moves by the same amount), not where a form
  changes (Event form) or for punctuations (A4). Under S2: A3.
  [INT p.2; model M6; `RULINGS.md` RG23]
- **R9.** (Relation to `AlterEventDuration.md`.) This operator, "like AlterEventDuration,
  modifies the time interval associated with each event". It moves the start and keeps the
  duration; that one keeps the start and replaces the duration (its R2, R4). So this operator,
  then `AlterEventDuration(d)` with `d` finite and valid, gives `[Vs + k, Vs + k + d)`.
  (inferred from R2, R3 and those rules; QWG says only that with the two "one can perform the
  lifetime transformation depicted in Figure 40".) [QWG p.14, p.17]
- **R10.** (Progress of time.) No source describes this operator's timing, so "only the promise of
  M22(a) applies" (model M32), which leaves open how far the output is then complete. Delivery
  follows the flush policy (M22(b), M30); `EndOfStream` takes input time to ∞ and so gives the
  complete logical output (M21); whether a punctuation at ∞ is then emitted is A4. RG23 bounds its
  punctuations: "For an operator that moves sync times the bound moves with them, and it is
  derived from that operator's definition". When input time has reached a finite `T`, an event may
  still start at any `s` with `T <= s <= MaxSyncTime` (M17; a start is below ∞: M1, M3, M29), and
  its output starts at `s + k` (R2, R3). The bound is over data the operator "can still produce",
  so it counts each such `s` whose shifted start `s + k` is inside the time domain (an event
  `[s, ∞)` then has a valid output, R3); whether a start shifted out of it gives any data event,
  and so adds to the bound, is A2. So an output punctuation at `P` requires `P <= s + k` for every
  `s`, `T <= s <= MaxSyncTime`, with `s + k` inside the time domain. Under S1 that is
  `P <= T + shiftAmount` where `T + shiftAmount` is inside the time domain; where it is not, it is
  `P <=` the least `s + shiftAmount` that is, over those `s`, if there is one. Under S2 it is
  `P <= s + shiftSelector(s)` for each such `s` with `s + shiftSelector(s)` inside the time
  domain. At `T = ∞` no event can start (M3). (inferred from RG23's bound and R2, R3; necessary
  only: the bound also counts data caused but not yet delivered, and what the end of an event open
  since `v < T` may still give, with `k` that event's shift (`shiftSelector(v)` under S2): for an
  end `u >= T`, an end edge at sync time `u + k`, or, where the output is given as an interval, an
  interval at sync time `v + k`, each only where the output lifetime `[v + k, u + k)` is inside
  the time domain; a shifted end outside it: A2 (M6; Event form).) Under S2, whether this bound
  counts an `s` whose output would fall out of order against an item already delivered is not
  decided (A3). Before any input item has been delivered there is no such `T`, and RG23's bound
  applies to every continuation of the empty
  input: an event may start at any `s` with `MinSyncTime <= s <= MaxSyncTime` (M1, M3, M29), so an
  output punctuation at `P` requires `P <= s + k`, with `k` the shift of the event starting at
  `s`, for every such `s` with `s + k` inside the time domain. Under S1 that is
  `P <= MinSyncTime + shiftAmount` where that is inside the time domain; where it is not, it is
  `P <=` the least `s + shiftAmount` that is, over those `s`, if there is one; under S2 it is
  `P <= s + shiftSelector(s)` for each such `s` with `s + shiftSelector(s)` inside the time
  domain. (inferred from RG23's bound, "under any continuation of its inputs consistent with the
  progress they have delivered", with M1, M3, M29, R2 and R3; no file says where input time
  starts.) (The two sentences before, with their parenthesis "(inferred from RG23's bound, …)",
  added by the advisor's adjudication of 2026-12-19 11:54 under
  the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1154-qd-bound-before-any-item.md]`, point 3, on the answers of three
  blind readers of two families, each alone and each with its plant caught.) (The words "with
  `s + shiftSelector(s)` inside the time domain" added to both S2 clauses; the two sentences on
  the empty input, with their parenthesis and note, moved here from after "At `T = ∞` no event can
  start (M3).", so that the parenthesis before them again follows the sentences it qualifies; and
  M3 added to their two citations of M1 and M29: by the advisor's adjudication of 2026-12-19 12:20
  under the owner's word of 2026-12-18 18:38,
  `[withheld: record/ADVISOR-RULING-20261219-1220-pinak-r1-not-clean-texts-b11-x20.md]`, part A,
  `ShiftEventLifetime.md` R10.) (The words ", with `k` the shift of the event starting at `s`,"
  added to the first of the two moved sentences, the one that opens "Before any input item has
  been delivered", by the advisor's adjudication of 2026-12-19 12:49 under the owner's
  word of 2026-12-18 18:38, point 3.4.) (The pointer "part A, rows 3, 6 and 12" in the 12:20 note
  above named by its heading by the advisor's adjudication of 2026-12-19 12:49 under the owner's
  word of 2026-12-18 18:38, point 3.5.) ("in the 12:20 note above" in place of
  "in the note before": the advisor's adjudication of 2026-12-19 13:40 under the owner's word of
  2026-12-18 18:38.) (", with their parenthesis "(inferred from RG23's bound, …)"," added to the
  11:54 note above by the advisor's adjudication of 2026-12-19 14:46 under the owner's word of
  2026-12-18 18:38.) ("the first of the two moved sentences, … delivered"" in place of "the moved
  sentence" in the 12:49 point 3.4 note above, by the advisor's adjudication of 2026-12-19 14:46
  under the owner's word of 2026-12-18 18:38.) ("; where it is not, it is `P <=` the least
  `s + shiftAmount` that is, over those `s`, if there is one" added to the S1 clause for the empty
  input by the advisor's adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18
  18:38.) (The sentence after the parenthesis that ends "(M6; Event form).)" added by the
  advisor's adjudication of 2026-12-19 14:46 under the owner's word of 2026-12-18 18:38.) [model
  M1, M3, M6, M17, M21, M22, M29, M30, M32; `RULINGS.md` RG23]

## Event form

- One output event for each input logical event (R1); none is merged, split or coalesced.
- An unbounded output event (R3) is a start edge with no end edge. (inferred from the encoding:
  "When other-time is ∞, it is a start-edge".) [TRILL14 p.6; model M4, M5]
- For a finite lifetime, no source says in which physical form an output event leaves, or when.
  Candidates: each item keeps its form (an end edge leaving at `Ve + k` with the start
  `Vs + k`); an interval is given as edges; an edge pair is given as an interval, which waits
  for the end (of intervals at ingress: "we must wait until" the end is known); or a mix, "a
  combination of interval and edge events". They are snapshot-equivalent (model M24(a)).
  [QWG p.25, p.26]
- No source says which stream properties the output carries.

## Edge cases

- **Empty input.** No output data events (R1).
- **Simultaneous timestamps.** Events with equal starts keep equal starts (S1; S2 with a pure
  selector). Their order is not fixed (R8).
- **Intervals touching at a boundary.** Under S1, `[a, b)` and `[b, c)` still meet (R2). Under
  S2 their shifts may differ, and a gap or an overlap can open (R6).
- **A single event.** One output event (R1).
- **Punctuation only.** No output data events (R1). Punctuations: A4, within R10.
- **Events that never end.** R3.
- **A zero amount.** Each event keeps its lifetime (R2, R3). No source mentions zero.
- **Extreme values.** A1, A2.

## Ambiguities

- **A1. A negative amount.** (Not decided: no convention, by ruling of 2026-12-16; `RULINGS.md`
  RG62, a pointer added by ruling of 2026-12-16.) The guide shows only a forward shift: the operator "shifts event
  lifetimes forward by one chronon" (QWG p.14). The type is a signed `long`, and no source says
  that a negative amount is accepted or refused. Readings: (a) the rules, R5 as qualified
  below, extend to `k < 0`, subject to A2: each lifetime moves earlier and keeps its duration,
  so it stays valid while its times stay inside the time domain (model M3); (b) it is refused,
  when the query is built or when it runs. These are candidates; the sources exclude no other.
  Under (a), for `shiftAmount < 0`, R5's equation is assured at every
  `t <= MaxSyncTime + shiftAmount`, and at `t = ∞`, where no event is alive on either side
  (M7: `t < Ve`; M1, M3, M29). For `MaxSyncTime + shiftAmount < t < ∞`, `t - shiftAmount` is ∞
  or beyond it, where no event is alive (M7; M1, M3, M29), while each input event `[Vs, ∞)`
  whose shifted start `Vs + shiftAmount` is inside the time domain (A2) is alive in the output
  at `t` (R3; M7: `Vs + shiftAmount <= t < ∞`, since `Vs <= MaxSyncTime` by M1, M3 and M29).
  There the equation still holds for an input with no such event, since an event with a finite
  end is alive on neither side (R2; M7, M29), and fails for an input that has one. (This
  sentence is reworded by the owner's rulings of 2026-12-15, 09:24 point 2 and 11:00 point 7
  (`[withheld: record/RULING-20261215-0924-four-points-pin-aa-accepted-loj-question.md]`,
  `[withheld: record/RULING-20261215-1100-seven-points-b4-not-derived-loj-conventions-pin-ab.md]`), for pin ab:
  the bound below ∞, the shifted start, A2's limit and M3.) Under (a) with S1, an input punctuation at `T` cannot be forwarded at `T` while some
  continuation of the input can still give a valid output data item with a sync time below
  `T`, or one with a sync time below `T` is already caused and not yet delivered (RG23, R10;
  an item at `T` "may still follow it", M17): for one, an event that starts at a valid `s`
  (R10), `T <= s < T - shiftAmount`, with `s + shiftAmount` inside the time domain. Once no
  continuation can give one below `T` and none below `T` is undelivered, that bound no longer
  excludes it (a delayed forwarding: A4). An input item whose shifted time is outside the
  time domain: A2. Under S2 one negative result does not show this for every `T`.
- **A2. A time moved out of the time domain.** (Answered in part by convention RG56; this parenthesis is
  added by ruling of 2026-12-15. A shifted start or a shifted finite end with a value from 0 to 2^41 is within
  the time domain, at most `MaxSyncTime`, under S1 and S2: the wording is in `RULINGS.md` RG56 (Decides, items
  1 to 3), a CONVENTION by that ruling, which is its ground. It gives `MaxSyncTime` and `InfinitySyncTime` no
  value. This point stays open for a time above 2^41 or below 0, for what the operator does with a time moved
  out of the domain, for `InfinitySyncTime` as the amount, and in every other part. The text below is as it
  stood.) `Vs + k` or a finite `Ve + k` below `MinSyncTime`
  ("The minimum possible time value processed by the system"), above `MaxSyncTime` ("The maximum
  possible time value processed by the system"; `InfinitySyncTime - 1`), or outside the range of
  `long`; and `InfinitySyncTime` as the amount, given as `shiftAmount` (S1) or returned by the
  selector (S2). A shifted start that reaches ∞ gives no valid lifetime (model M3); a shifted
  finite end that reaches it can give one. Readings: an error, at build or at run; the event
  is dropped; a finite end is capped at `MaxSyncTime` and stays finite, or becomes ∞ and the
  lifetime unbounded; a start is capped, which can make the lifetime invalid (M3); the value
  wraps. No source chooses, and the list may not be complete.
  [XML:MinSyncTime; XML:MaxSyncTime; XML:InfinitySyncTime; model M1, M3, M29]
- **A3. (S2.) Shifted times that fall out of order.** The selector may give output starts, or
  the ends of events given as edges, an order other than their input items' order. Readings:
  (a) the operator holds items back and emits them in sync time order; (b) an error at run
  (`XML:StreamProcessingOutOfOrderException`: "Exception when Trill detects an out of order
  event outside of ingress"; no source ties it to this operator); (c) the operator is not
  defined for such a selector. Emitting out of order is not a reading: RG23 holds of any stream
  an operator produces. No source says; other readings are not excluded. Whether `EndOfStream`
  then gives the complete logical output (R10, M21) is not decided. Whether R10's S2 bound counts
  a start whose shifted time would fall out of order against an item already delivered is not
  decided either. (The two sentences before added by the advisor's adjudication of 2026-12-19
  14:46 under the owner's word of 2026-12-18 18:38, on QF: three blind readers of two families,
  each alone and each with its plant caught, found both not decided (the advisor's adjudication of
  2026-12-19 13:20).)
- **A4. Punctuations.** Model MA4. An input punctuation at `T` may be forwarded at `T`, at once
  or later, forwarded at another time such as `T + shiftAmount`, or not forwarded; and a
  punctuation may be emitted that answers no single input punctuation. Each timestamp must be
  at or above the sync time of every output item already delivered (RG23) and within R10's
  bound. No source says which of these happens; other readings are not excluded.
- **A5. The selector.** `XML:ShiftEventLifetime` says only that it is "a function of the event
  start time" and "computes the amount to shift the Vs by". Neither the list of 21 definitions
  in `RULINGS.md` RG39 nor RG40's list of ambiguities names this definition. The two entries
  are applied to this selector nonetheless (inferred from the ruling's opening, "They set
  preconditions on the lambdas a query passes to an operator"; from RG39's scope, "every
  definition whose operator takes a lambda: a predicate, a selector, a key selector, or any
  other function argument that a query passes"; and from its entry for
  `AlterEventDuration.md`, whose selector too "is given times and no payload"). RG40 settles one
  case, for a query in which no null read is established: where the query's text asks for the
  failure, "such as checked arithmetic or an explicit throw", "the exception is the expected
  result". Where a null read is established the result is UNSPECIFIED (RG40, added by ruling
  of 2026-12-06). Open under RG39 and RG40: how often the selector is evaluated (for an edge
  pair: once, or at each edge); a failure that the query's text does not ask for; a selector
  that is not a pure function of its argument, such as one that reads other state. No payload is
  given to this selector (R6), so RG39's case, a lambda that changes its payload, does not arise
  for it, as RG39 says of `AlterEventDuration.md` A6's selector: it "is given times and no
  payload, so the case does not arise for it". (inferred from R6 and that sentence.) Whether
  RG40's first case, a failure that reads through a null payload, can arise for it through other
  state that the selector reads is not decided. (The two sentences before added by the advisor's
  adjudication of 2026-12-19 14:55 under the owner's word of 2026-12-18 18:38, on QI: three blind
  readers of two families, each alone and each with its plant caught, found that RG39's case does
  not arise for this selector; on RG40's first case two found it not decided and one found it
  excluded for the argument the selector is given and not decided for other state.)

## Sources consulted

- `XML:ShiftEventLifetime`, `XML:AlterEventLifetime`, `XML:AlterEventDuration`,
  `XML:ExtendLifetime`, `XML:InfinitySyncTime`, `XML:MinSyncTime`, `XML:MaxSyncTime`,
  `XML:CreateInterval`, `XML:CreateStart`, `XML:CreateEnd`, `XML:StartTime`,
  `XML:AlterLifetimePlanNode`, `XML:StartTimeSelector`, `XML:DurationFunction`,
  `XML:IsConstantDuration`, `XML:StreamProcessingException`,
  `XML:StreamProcessingOutOfOrderException`.
- QWG p.10-18, p.22-29. INT p.1-2. TRILL14 p.6-8. CEDR07 p.9-11. BP, ING, HA, UDA: searched for
  "shift" and "lifetime"; nothing on this operator.
- `_temporal-model.md`, `AlterEventDuration.md`, `TumblingWindowLifetime.md`, `Select.md`
  (Parameters to Ambiguities), `Where.md` (headings only), `[withheld: record/RULINGS-extract.md]`.
- A sentence of this file that says no source states something rests on the searches recorded
  here, and no page is quoted for it.
- `RULINGS.md`. (`RULINGS.md` added by the advisor's adjudication of 2026-12-20 01:59 under the
  owner's word of 2026-12-18 18:38: this file cites it. The opening's "Builds on" list is left as it
  is.)
