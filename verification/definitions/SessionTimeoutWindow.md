# SessionTimeoutWindow

**PROVISIONAL mark lifted, 2026-11-23 13:25** (the owner, 12:31, item 12: "Mark the definition PROVISIONAL until
then"). The sentence corrected after the last confirmation round, the separation claim after the Examples of "A4 in
full", was re-checked by two families, each of which recomputed Examples 6 and 7 under all twelve readings, found
the claim true, and caught a planted wrong output (`[withheld: reviews/conventions/RECHECK-1302.md]`). The changes made for
convention C2 are confirmed separately.

Builds on `_temporal-model.md` (`M7` and the like). `(inferred from ...)` marks a rule that the
cited text implies but does not state. The sources say little about this operator: a summary of
three sentences and three parameter lines in `XML:SessionTimeoutWindow`, one line in
`XML:SessionWindowPlanNode`, and one line for each of three members of that plan node, in
`XML:SessionTimeout`, `XML:MaximumDuration` and `XML:Kind`. No prose source (QWG, INT, ING, BP,
UDA, HA, TRILL14, CEDR07) mentions it. They say when a window is extended and when it is closed.
They do not say what lifetime an output event gets (A1), so no rule here fixes an output event.
(The word "three" in place of "two" before "parameter lines", at the pin after pin at by the
advisor's adjudication of 2026-12-20 21:12 under the owner's word of 2026-12-18 18:38: the entry
has three parameter lines, for `source`, `timeout` and `maxDuration`.) (The words from ", one
line in `XML:SessionWindowPlanNode`" to "and `XML:Kind`." in place of ", and one line in
`XML:SessionWindowPlanNode`.", at the pin after pin au by the advisor's adjudication of
2026-12-21 00:31 under the owner's word of 2026-12-18 18:38: of the entries under "Sources
consulted", these three also speak of this operator, each holding a member of the plan node, and
the opening named none of them; the file cites `XML:MaximumDuration` at R7 and in "A4 in full".)

## Signature

From `XML:SessionTimeoutWindow`, one overload:

```csharp
public static IStreamable<TKey, TPayload> SessionTimeoutWindow<TKey, TPayload>(
    this IStreamable<TKey, TPayload> source,
    long timeout,
    long maxDuration = 0L)
```

"The window type implements sessions with timeout in Trill. The current window is extended as
long as new events arrive within a specified timeout period. Once a timeout period elapses with
no data (for a given grouping key), the window is closed."

## Parameters

- `source`: "Input stream". `TKey` is the "Type of (mapping) key in the stream".
- `timeout`: "Timeout for closing the current session"; `T` below, in ticks of application time
  (inferred from model M1). No restriction is stated (A6).
- `maxDuration`: "The max duration of a session timeout window"; default `0L`; `D` below. No
  restriction is stated, and what the default 0 means is A4.
- It returns the "Result (output) stream".

Terms used below (definitions, not sourced). An event of key `k` *arrives* at its start `Vs`,
the sync time of an interval event or of a start edge (model M6); whether its end counts too is
A5. A *window*, or session, of `k` has an opening time `W`, the arrival of its first event, and
a latest arrival `L`. Under convention C2 a window can also open with no event, at a checking
point `c` where a check fires: then `W = c`, while `L` stays the latest arrival's start, since
a cut does not reset the timeout (C2; "A4 in full", option `E`).

## Rules

- **R1.** Windows are kept for each grouping key by itself: the timeout runs "for a given
  grouping key". An event of one key does not extend another key's window. (the second sentence
  is inferred.) [XML:SessionTimeoutWindow; model M12, M14]
- **R2.** A key has at most one current window at a time, and each data event of the key
  belongs to one window of that key: the one that is current when it arrives, or a new one that
  it opens. (inferred from "The current window" and from "sessions": the summary knows no event
  outside a session.) An event that arrives beyond `maxDuration`: A4.
  [XML:SessionTimeoutWindow]
- **R3.** A key's first event opens a window, and so does the first event of the key that
  arrives after its window was closed. (inferred from R2 and "the window is closed".)
  [XML:SessionTimeoutWindow] Under convention C2 a window closed by a check at `c` is followed at
  once by a window that opens at `c` with no event; the key's next event joins that window if it
  arrives before it closes, and opens a window as R3 says otherwise (C2, the owner's choice, not
  a reading of the source).
- **R4.** While a key has a current window, a new event of that key that arrives within the
  timeout period joins that window, and the window stays open: "The current window is extended
  as long as new events arrive within a specified timeout period." The period is counted from
  the window's latest arrival `L`. (the last sentence is inferred: each new event extends the
  window, so the period that must stay free of data begins again with it.) Whether an arrival
  exactly `T` ticks after `L` is within the period is A3. A non-zero `maxDuration` can
  close a window that events still extend: A4, convention C2. [XML:SessionTimeoutWindow]
- **R5.** "Once a timeout period elapses with no data (for a given grouping key), the window is
  closed." So a key's window is closed once `T` ticks have passed since `L` with no event of
  that key, and no later event of the key belongs to it. (the last clause is inferred.) The
  exact closing time is A2. Whether a key with an event still alive has data, so that this is
  stated in full only for point events, is A5. [XML:SessionTimeoutWindow]
- **R6.** The timeout is counted in application time, which is common to all keys. It elapses
  for a key as time moves forward through events of any key or through punctuations; it needs
  no further event of that key. (inferred from model M1, M12 and M17: the sources know no other
  clock, and a period that "elapses with no data" cannot wait for data.)
  [XML:SessionTimeoutWindow; model M1, M12, M17]
- **R7. Withdrawn** (the owner, 2026-11-23 12:31, item 2: "R7 ("a window spans no more than D
  ticks") is withdrawn. State the actual bound under K0eE."). The sources give `maxDuration` only
  as "The max duration of a session timeout window" [XML:SessionTimeoutWindow;
  XML:MaximumDuration]; how it limits a window is A4, decided by convention C2. **The bound under
  C2**, for `D >= T`: a window that an arrival opens at `W` closes at `C = min(L + T, X(W))`,
  where `X(W)` is the least multiple of `D` at or after `W + D`, so
  `C - W <= X(W) - W <= 2D - 1`. The span reaches `2D - 1` only when `W` is one more than a
  multiple of `D` (and the timeout does not close the window first); a window that opens at a
  multiple of `D`, the eager windows of C2 included, spans at most `D`. Under A1 (a) and (c)
  no output lifetime is longer than `C - W`, so none is longer than `2D - 1` ticks; under A1 (b)
  an eager window's lifetimes start at its opening `c`, so the same bound holds. (derived from
  C2; inferred.) Before this ruling R7 read the phrase as "a window spans no more than `D`
  ticks"; that reading is set aside with the readings of A4 that C2 sets aside. (The words "for
  `D >= T`" in place of "for `D > 0`", at the pin after pin au by the advisor's adjudication of
  2026-12-21 00:31 under the owner's word of 2026-12-18 18:38, as a sibling not named by the
  owner: C2 does not reach a `maxDuration` with `0 < D < T` (the owner's words of 2026-12-21
  00:05 PST, item 1), so the bound under C2 is stated where C2 reaches. Recorded: `RULINGS.md`
  RG87.)
- **R8.** Every output data event has the payload and the grouping key of an input event. An
  input with no data events gives no output data events. (inferred from the declaration: the
  result has the input's key and payload types, and no parameter could make a payload or a
  key.) [XML:SessionTimeoutWindow]
- **R9.** The operator is defined on events and their arrival times, not on snapshots:
  snapshot-equivalent inputs need not give snapshot-equivalent outputs. What it changes is
  lifetimes. (inferred from "new events arrive", since one event and the same lifetime chopped
  into several arrive at different times; and from "window type" and the plan node's
  description, "A node in the query plan representing a session window truncation". How
  lifetimes change is A1.) [XML:SessionTimeoutWindow; XML:SessionWindowPlanNode; model M26]
- **R10.** For `T > 0`, events of one key with the same sync time are in the same window.
  (inferred from R4: a gap of zero ticks is within any positive timeout period. With
  `maxDuration`: A4.) [XML:SessionTimeoutWindow]
- **R11.** The output is in non-decreasing sync time order. [INT p.2; model M6]

## Event form

No source says which events are emitted. One consequence of the rules: when an event arrives,
the time at which its window will close is in general not yet known (R4; under C2 it is known
once `L + T` is at or after `X(W)`, and is then `X(W)`), so an output event whose end depends on
that close cannot in general be given as an interval at once. It would come as a start edge with
a later end edge, or be held back; no source says which (A1, A8). (The words "in general",
twice, and "; under C2 a checking point at or before `L + T` fixes it" added at the pin after
pin at by the advisor's adjudication of 2026-12-20 21:12 under the owner's word of 2026-12-18
18:38: by C2's formula `C = min(L + T, X(W))`, an arrival whose `L + T` is at or after `X(W)`
has its close fixed at `X(W)`, since a later arrival only raises `L + T`.) (The words "it is
known once `L + T` is at or after `X(W)`, and is then `X(W)`" in place of "a checking point at
or before `L + T` fixes it", at the pin after pin at by the advisor's adjudication of 2026-12-20
22:20 under the owner's word of 2026-12-18 18:38: only `X(W)`, the first checking point at which
the check fires, closes a window; an earlier checking point does not.) (At the pin after pin au,
by the advisor's adjudication of 2026-12-21 00:31 under the owner's word of 2026-12-18 18:38,
the note above is not edited, and its words "the first checking point at which the check fires"
are inexact: `X(W)` is "the first checking point at which the check would fire" ("A4 in full":
"Let `X(W)` be the first checking point at which the check would fire."), and where
`X(W) = L + T` no check is made and the timeout closes the window at that time (K2: "At
`c = L + T` the timeout has closed the window and there is no check; this tie is the authors'
choice, and no source settles it."). This was pin au's stated limit; no word in force changes.)

## Edge cases

- **Empty input.** No output data events (R8).
- **Simultaneous timestamps.** One key: the same window (R10). Different keys: separate windows
  (R1).
- **Intervals touching at a boundary.** The second event arrives at the first one's end. Which
  window it is in depends on the gap between the two arrivals (R4, A3) and on whether an
  event's end counts (A5).
- **A single event.** It opens a window (R3), which is closed when `T` ticks have passed (R5).
  Its output lifetime: A1.
- **Punctuation only.** No output data events (R8). A punctuation moves time forward and so can
  let a timeout elapse (R6). Punctuations emitted: model MA4.
- **Events that never end.** A5.
- **Extreme parameter values.** A4, A6.
- **Input that ends.** With `EndOfStream` time moves to ∞ (model M21), so every timeout elapses
  and every window is closed (R5, R6; inferred). This holds for a `timeout` that is valid and
  whose sum with `L` does not pass the largest time value; other values are A6. Otherwise
  windows may still be open: A8.

## Ambiguities

- **A1. What lifetime does an output event get?** The sources give only "The current window is
  extended", "the window is closed", and the word "truncation". With `C` the closing time of
  the event's window (A2), candidates are: (a) `[Vs, C)`, each event alive from its own start
  until its session closes; (b) `[W, C)`, every event of a session alive for the whole session;
  (c) `[Vs, min(Ve, C))`, the event's own lifetime cut off at the close. The sources state no
  formula and exclude no other reading.
- **A2. The closing time.** This is the logical time `C` at which the window is closed. It is
  not the time at which the operator finds that the timeout has passed, or emits output; that
  is A8. (separated in the fold: a closing time that depended on which later event or
  punctuation showed the timeout would make the logical output depend on punctuations, against
  model M19.) Reading (a): `L + T`, the first time at which a full period has passed. Reading
  (b): `L + T + 1`. This question and A3 are not fully independent. Of the four pairings of a
  reading here with a reading of A3, the rules exclude one: reading (b) here with reading (b)
  of A3. Under reading (b) here the window is still current at `L + T`, so an event that
  opened a new window at that time would give the key two current windows. That is against
  R2, by which a key has at most one current window at a time (inferred there from "The
  current window"), and against R3, by which an event opens a window only as the key's first
  event or after its window was closed. The exclusion rests on R2 and R3, which are
  inferences, and holds only as far as they do. The other three pairings stand, and the source
  selects none of them. In particular, that an arrival exactly `T` ticks after `L` joins the
  window (reading (a) of A3) does not by itself require reading (b) here: arrivals at a time
  could be taken before a close at that same time, and the period then begins again from the
  new latest arrival (R4). The source selects neither mechanism. With `maxDuration`, a further
  bound (A4). The summary says only "Once a timeout period elapses".
  **Decided by convention C1 (the owner, 2026-11-23): reading (a), `L + T`.**
- **A3. "within".** An event that arrives exactly `T` ticks after `L`: reading (a) joins the
  window; reading (b) opens a new one. Reading (b) cannot be paired with reading (b) of A2
  (see A2, by R2 and R3). The summary says only "within a specified timeout period".
  **Decided by convention C1 (the owner, 2026-11-23): reading (b), a new window.**
- **A4. `maxDuration`.** Not stated: whether the default 0 means no limit or a limit of zero;
  whether the duration is counted from `W`; whether a window that reaches the limit closes at
  `W + D` while events still arrive within the timeout; whether an event that arrives then
  opens a new window, is cut short or is dropped; and what holds exactly at the limit. The
  readings are written out in the section "A4 in full" below, as questions Q1 to Q5.
  **Q1 is decided** (the owner, 2026-11-23 11:31): reading (a), a `maxDuration` of 0 means no
  limit, and only the timeout closes a window. **A non-zero `maxDuration` is decided by
  convention C2** (the owner, 2026-11-23 12:31): reading K0eE; C2 does not reach a `maxDuration`
  with `0 < D < T`, which stays with A6, open. The readings it sets aside are the pairings H, S
  and P, and the other eight named K variants (K0g, K0gE, K0e, KFg, KWg, K0gA, K0gX, KWgE). No
  Trill source states K0eE or any other reading; C2 is the owner's choice. R7 is withdrawn (see
  R7 for the bound under C2). A negative `maxDuration` is A6, as the Terms of "A4 in full" say
  ("a `D` that is negative, or non-zero and smaller than `T`, is A6"). (The clause "C2 does not
  reach a `maxDuration` with `0 < D < T`,
  which stays with A6, open" added at the pin after pin au on the owner's words of 2026-12-21
  00:05 PST, item 1, which read: "SessionTimeoutWindow, convention C2: Y. C2 does not reach a
  maxDuration with 0 < D < T. That case stays with A6, open. Add one clause to C2's heading and
  to A4's status saying so." His words adopt no new behaviour; they say how far C2 reaches. The
  clause's wording is not his; the advisor's adjudication of 2026-12-21 00:31 under the owner's
  word of 2026-12-18 18:38 accepted it. Recorded: `RULINGS.md` RG87, and the owner's words file
  of 2026-12-21 00:05.) (The sentence from "A negative `maxDuration` is A6" to "is A6")." added
  at the pin after pin av by the advisor's adjudication of 2026-12-21 03:51 under the owner's
  word of 2026-12-18 18:38: it rests on the Terms of "A4 in full", "a `D` that is negative, or
  non-zero and smaller than `T`, is A6", and on A6, which names "a negative `maxDuration`", and
  not on the owner's words. A negative `maxDuration` is non-zero; the clause added on the
  owner's words of 2026-12-21 00:05, item 1, which is not edited, speaks only of `0 < D < T`.)
- **A5. Events that are not point events.** Not stated: whether only the start of an event is
  data, or its end is too; whether a key with an event still alive counts as having "no data";
  and whether an input event's own end affects its output. Whatever the answer, it is the same
  for the logical event `[Vs, Ve)` however it is given, as an interval event or as a start
  edge and an end edge: "specifying the input as edge events instead of interval events has no
  real impact on the query result" (QWG p.26; model M27). This holds subject to RG5's permitted
  refusal: the operator may instead refuse edge input with an error that names the cause
  (`RULINGS.md` RG5, Qualifies). So no reading may count an end edge
  as data where the end of the same event given as an interval would not count. (constrained
  in the fold.) (The sentence from "This holds subject to RG5's permitted refusal" to "RG5,
  Qualifies)." added after "(QWG p.26; model M27).", at the pin after pin av by the advisor's
  adjudication of 2026-12-21 03:51 under the owner's word of 2026-12-18 18:38: `RULINGS.md` RG5,
  Qualifies, names this passage and says that "each now holds subject to the permitted refusal"
  and that "each passage is reworded when its definition is next reopened"; the sentence "So no
  reading may count an end edge as data where the end of the same event given as an interval
  would not count." stays, since RG5 says "so does the last sentence of
  `SessionTimeoutWindow.md` A5".)
- **A6. Parameter values.** No source restricts `timeout` or `maxDuration`, or says what
  happens for a zero or negative `timeout`, a negative `maxDuration`, a `maxDuration` smaller
  than `timeout`, or a sum that passes the largest time value (model M29). No exception is
  documented. [P10, a passage about the engine, moved out on 2026-12-15 by the owner's ruling of 2026-12-14 19:41, point 3d: see `verification/audit/engine-passages-moved-20261215.md`]
- **A7. Number of output events.** `XML:TumblingWindowLifetime` says "each incoming event
  results in a single outgoing event". This entry does not say it. Reading (a): one output
  event for each input event. Reading (b): another number, such as none for an event dropped
  under A4. No source says.
- **A8. Timing, form and punctuations.** When the operator finds that a timeout has passed (at
  the next event or punctuation that moves time beyond it, or otherwise), when output for an
  event is produced, whether it is an interval or edges, what is produced for a window still
  open when the input ends without reaching ∞, and which punctuations are emitted (model MA4)
  are not stated.

## A4 in full: the readings of `maxDuration`

Terms: `W`, a window's first arrival (for an eager window of option `E`, which C2 adopts, its
opening at the checking point `c`); `L`, the latest arrival of the session, which a cut does
not change (ruled for K0eE; given to every option `E` by the authors' choice, point 5); `T`,
the timeout;
`D`, `maxDuration`; `C`, the window's closing time. By convention C1 a window closes at
`C = L + T`: an arrival `a` joins if `a < L + T`, and an arrival `a >= L + T` opens a new
window. Everything in this section is stated for point events of one key (R1). Other events
are A5; a `D` that is negative, or non-zero and smaller than `T`, is A6. (The words "a `D` that
is negative, or non-zero and smaller than `T`, is A6" in place of "a `D` that is negative or
smaller than `T` is A6", at the pin after pin au by the advisor's adjudication of 2026-12-21
00:31 under the owner's word of 2026-12-18 18:38: 0 is smaller than any valid `T`, and this
section decides a `D` of 0 itself (Q1).)

All that the sources say of the parameter is "The max duration of a session timeout window"
(`XML:SessionTimeoutWindow`; `XML:MaximumDuration`), and the default `maxDuration = 0L`.
"Searched, no passage" refers to the search listed at the end of this section. Any other
reading of `maxDuration` is a candidate too, where the sources do not exclude it.

### Status

- **Q1 is decided.** The owner, 2026-11-23 11:31: "Yes, reading (a): maxDuration 0 means no limit,
  and only the timeout closes a window. Scenarios with the default 0 may be fixed under C1."
- **A non-zero `maxDuration` is decided: reading K0eE, convention C2** (the owner, 2026-11-23
  12:31; see "Conventions"); C2 does not reach a `maxDuration` with `0 < D < T`, which stays
  with A6, open. It answers Q2 with (a) and replaces Q3 to Q5 by the checking-point rules K1 to
  K4 below, with the options of K0eE. Every other reading below is set aside, K0gE included
  (the owner: "Keep K0gE and the other readings as set aside"); they are kept so that a later source
  can reopen them. (Before 12:31: "Not ruled yet. Do not adopt H, and fix nothing that depends
  on a non-zero maxDuration.") A negative `maxDuration` is A6, as the Terms above say ("a `D`
  that is negative, or non-zero and smaller than `T`, is A6"). (The words "C2 does not reach a
  `maxDuration` with `0 < D < T`,
  which stays with A6, open" added at the pin after pin au by the advisor's adjudication of
  2026-12-21 00:31 under the owner's word of 2026-12-18 18:38, as a sibling of the clause that
  the owner's words of 2026-12-21 00:05 PST, item 1, add to C2's heading and to A4's status;
  this place was not named by the owner: this bullet states what A4's status sentence states,
  and the section's heading is "Status". Recorded: `RULINGS.md` RG87.) (The sentence from "A
  negative `maxDuration` is A6" to "is A6")." added at the pin after pin av by the advisor's
  adjudication of 2026-12-21 03:51 under the owner's word of 2026-12-18 18:38, as a sibling of
  the sentence added to A4's status at the pin after pin av: it rests on the Terms above, "a `D`
  that is negative, or non-zero and smaller than `T`, is A6", and on A6, which names "a negative
  `maxDuration`", and not on the owner's words. A negative `maxDuration` is non-zero; the clause
  added at the pin after pin au, which is not edited, speaks only of `0 < D < T`.)
- Reading K was added on the owner's word of 11:31. Where its idea came from is recorded in
  `[withheld: AUDIT.md]` ("Analogies from Azure Stream Analytics"), not here: by the owner's rule of 12:31
  (item 10) a definition holds no analogy, and none is a source for Trill.
- The short names H, S, P, K0g, K0gE, K0e, KFg, KWg, K0gA, K0gX, K0eE and KWgE are fixed: the
  reference models take them as switch values.

### Q1. Does 0 mean no limit? (decided: reading (a))

- (a) **Decided.** Yes: with `D = 0` only the timeout closes a window, and the windows are
  those of C1. Support (inferred): the summary describes the default call, "The current window
  is extended as long as new events arrive within a specified timeout period"
  (`XML:SessionTimeoutWindow`); a limit of zero would allow no extension.
- (b) Set aside: a limit of zero. Under Q4 (a), with Q3 (a) taken to zero (`X = W`), every
  `C = W`, so every lifetime is `[W, W)`, which model M3 makes invalid; with Q3 (b) taken to zero
  instead, `X = W + 1`. Searched, no passage.
- (c) Set aside: any other, such as an error. Searched, no passage.

Q2 to Q5 concern `D != 0`.

### Q2. Where is the duration counted from? (decided by C2: reading (a))

- (a) From `W`: the limit is on the window, which the phrase names ("of a session timeout
  window").
- (b) From each event's own start: the output lifetime is `[Vs, min(C, Vs + D))`, and the
  windows are as without a limit. The phrase names the window, not the event. Elsewhere a
  per-event limit is worded "truncated by a maximum event length" (`XML:ClipEventDuration`).
- (c) Any other origin. Searched, no passage.

Q3 to Q5, the pairings H, S and P, and reading K all assume Q2 (a).

### Q3. What holds exactly at the limit? (set aside by C2, which tests only at checking points)

`X` is the first timestamp outside the allowed duration.

- (a) `X = W + D`, half-open, as lifetimes are: "A logical event with (logical) lifetime
  [Vs, Ve)" (INT p.1; likewise TRILL14 p.6; model M2). This is the basis the owner gave for C1. No
  passage says it of this parameter.
- (b) `X = W + D + 1`: an arrival at `W + D` is still inside. Under Q4 (a) the window then
  lasts `D + 1` ticks. Searched, no passage.

### Q4. When does a window that reaches the limit close? (set aside by C2: under C2, at the earlier of `L + T` and the first check that fires)

- (a) Hard: `C = min(L + T, X)`, the earlier of the two closing rules.
- (b) At the next arrival: if the key has an arrival `a` with `X <= a < L + T`, `C` is the
  first such `a`; otherwise `C = L + T`, which may be later than `X`.
- (c) Never by the limit: `C = L + T`; the limit only refuses events (Q5).
- (d) Any other, such as `C = X` whenever `D != 0`.

Searched, no passage for any. The summary states one closing rule, the timeout
(`XML:SessionTimeoutWindow`); "a session window truncation" (`XML:SessionWindowPlanNode`) does
not say what is cut or where.

(The words "under C2, at the earlier of `L + T` and the first check that fires" in place of "at
the first check that fires", in the heading, at the pin after pin au by the advisor's
adjudication of 2026-12-21 02:12 under the owner's word of 2026-12-18 18:38: K3 says "So `C` is
the earlier of `L + T` and the first check that fires."; in Example 4 the window reaches
`W + D = 13` and the timeout closes it at 19 with no check that fires.)

### Q5. What becomes of an event that arrives at `a`, with `X <= a < L + T`? (set aside by C2: under C2 it joins the window open at `a`, an eager window only where a check has fired)

- (a) It opens a new window: `W' = a`, with its limit counted from `a`. Searched, no passage.
- (b) It is dropped: no output event, and `L` is unchanged. A7 then takes its reading (b).
  Searched, no passage.
- (c) It joins and is cut short at the limit. Under A1 (a) and (c) its lifetime would end at
  `X <= a`, so it is empty (invalid by model M3), and (c) gives the same output as (b); compare
  QWG p.24 on ingress: "where the resulting lifetime would be invalid, the event is dropped".
  Under A1 (b) its lifetime would be `[W, X)`, which is not empty, so (c) differs from (b) there
  (Example 1's arrival at 12 would get `[0, 10)`).
- (d) Any other, such as dropped but renewing `L`. Searched, no passage.

(The words "under C2 it joins the window open at `a`, an eager window only where a check has
fired" in place of "it joins the eager window", in the heading, at the pin after pin au by the
advisor's adjudication of 2026-12-21 00:31 under the owner's word of 2026-12-18 18:38: an eager
window opens only where a check fires. In Example 4 (arrivals 3, 7, 11, 14; `T = 5`; `D = 10`)
`X = W + D = 13`, and 14 arrives when `L = 11`, so `X <= a < L + T = 16`; under K0eE `X(W)` is
20, the check at 10 does not fire (`c - W = 7`), and at 20 there is no check, since after 14
joins, `L + T = 19`; so 14 joins the window opened at 3 ("All K:
`[3,19) [7,19) [11,19) [14,19)`"), and no eager window exists.)

### The pairings H, S and P (set aside by C2)

Each takes `X` from Q3, so each has a Q3 (a) form and a Q3 (b) form. In all three, a key's
first arrival opens a window, and so does any arrival `a >= L + T`, with `W' = a` (C1).

- **H** = Q4 (a) + Q5 (a). `C = min(L + T, X)`. An arrival `a < C` joins, and `L` becomes `a`.
  An arrival `a >= C` opens a new window with `W' = a`.
- **S** = Q4 (b) + Q5 (a). An arrival `a` joins if `a < L + T` and `a < X`. An arrival with
  `X <= a < L + T` closes the window at `C = a` and opens a new window with `W' = a`. If no
  such arrival comes, `C = L + T`.
- **P** = Q4 (c) + Q5 (b). An arrival `a` joins if `a < L + T` and `a < X`. An arrival with
  `X <= a < L + T` is dropped: it has no output event, and `L` is unchanged. `C = L + T`. P
  sets aside R2's "each data event of the key belongs to one window", which R2 itself leaves
  to A4.
- Excluded by R3: Q4 (a) + Q5 (b), and Q4 (b) + Q5 (b). The window is closed at or before `a`
  (an arrival at the closing time counts as after it, by C1), so the event opens a window.
- Excluded by R2: Q4 (c) + Q5 (a). The old window is current until `L + T > a`, so the key
  would have two current windows.

The exclusions rest on R2 and R3, which are inferences.

### Reading K: checking points (K0eE adopted as convention C2; the other variants set aside)

The limit is tested only at *checking points* `D` apart, and a window found too large at a
checking point is closed there. Between checking points a window may outlast `D`. No Trill
source states this (see "Trill sources on K" below); K was added on the owner's word of 11:31, and
its variant K0eE is his convention C2.

**Rules of every K variant** (`D > 0`):

- **K1.** The *checking points* are the times `o + nD`, `n` an integer. The variant sets the
  origin `o`.
- **K2.** A window is *checked* at a checking point `c` when `W < c < L + T`, where `L` is the
  latest arrival before `c` that joined. The check at `c` comes before an arrival at `c` is
  placed. At `c = L + T` the timeout has closed the window and there is no check; this tie is
  the authors' choice, and no source settles it.
- **K3.** If the variant's test holds at a check, the check *fires* and the window closes
  there: `C = c`. So `C` is the earlier of `L + T` and the first check that fires.
- **K4.** An arrival `a < C` joins, and `L` becomes `a`. An arrival `a >= C` opens a new window
  with `W' = a`, unless the variant says otherwise. That includes an arrival at `a = c`, as C1
  has it for an arrival at `L + T`.

When the test is on `c - W`, whether a check fires does not depend on `L`. Let `X(W)` be the
first checking point at which the check would fire. A variant with no option letter is then H
with `X(W)` in place of `X`: `C = min(L + T, X(W))`.

**The five open points.** A variant's name is `K`, the origin, the comparison, then any option
letters.

1. **Origin.** `0`: `o = 0`, so the checking points are the multiples of `D` in application
   time. `W`: `o` is the current window's `W`, so its checking points are `W + D`, `W + 2D`
   and so on. `F`: `o` is the key's first arrival in the input; `F` stands for any other fixed
   origin.
2. **Size.** Default: `c - W`. `A`: `L - W`, the span between arrivals, with `L` as in K2.
3. **Comparison.** `g`: a check fires when the size is `> D` ("exceeds", read as strictly
   greater). `e`: when it is `>= D`. `e` also matches Q3 (a): a window `[W, c)` of `D` ticks is
   full.
4. **An arrival at a check that fires.** Default: it opens the new window (K4). `X`: it is
   refused; it has no output event and opens no window, and the next arrival opens one. A
   third reading, not named, puts it in the closing window: its lifetime `[c, c)` is empty
   (model M3), so the output is that of `X` under A1 (a) and (c), and `[W, c)` under A1 (b).
5. **Where the new window starts.** Default, lazy: at the next arrival (K4). `E`, eager: when
   a check fires at `c`, a new window opens at once with no event, `W' = c`. The cut does not
   reset the timeout: `L` stays the latest arrival's start, so the session lasts until `L + T`
   (C1). An arrival `a < L + T` joins the window opened at `c`; an arrival `a >= L + T` opens
   a fresh window at `a`, as C1 says for any arrival at or after `L + T`, with its size counted
   from `a`. The window opened at `c` has its size counted from `c`, and under origin `W` so
   are its checking points. If no arrival joins it, it closes at `L + T` and gives no output.
   (the owner, 2026-11-23 16:42, clarifying C2, that is, for K0eE. Giving the set-aside readings
   with option `E`, K0gE and KWgE, the same clock is the authors' choice, so that `E` means one
   thing throughout.) Set aside: `Ec`, the timeout counted from the
   cut, where the window opened at `c` closes at `c + T` unless an arrival `a < c + T` joins
   it. This was this point's wording until 16:42; the owner withdrew it.

**The named variants.** `X(W)` is given where the test is on `c - W`.

- **K0g**: origin `0`, size `c - W`, comparison `g`, no option. `X(W)` is the least multiple
  of `D` greater than `W + D`. It takes "exceeds", as the owner's wording of 11:31 does; but it
  opens the new window lazily, at the next arrival. Set aside by C2.
- **K0gE**: K0g with option `E`. **This is the owner's reading as he worded it at 11:31**: "at a
  checking point a window whose size exceeds the limit is closed and a new window opens at that
  point". Set aside by C2 (the owner, 12:31: "K0gE: noted and accepted"; "Keep K0gE and the other
  readings as set aside").
  `X(W)` as K0g; for an eager window, `W' = c` gives `c + 2D`. Under A1 (a) and (c), and with
  `D >= T`, it gives K0g's output (an eager window either takes the next arrival, which under K0g
  would open a window with the same `X`, or closes empty at `L + T < c + T <= c + D`); under A1 (b) the
  eager window's start `c` makes it differ.
- **K0e**: K0g with comparison `e`. `X(W)` is the least multiple of `D` at or after `W + D`.
  Set aside by C2.
- **KFg**: K0g with origin `F`. `X(W)` is the least `F + nD` greater than `W + D`.
- **KWg**: K0g with origin `W`. `X(W) = W + 2D`.
- **K0gA**: K0g with size `A`. A check at a multiple `c` of `D` fires when `L - W > D`; there
  is no `X(W)`.
- **K0gX**: K0g with option `X`. `X(W)` as K0g. An arrival at `a = X(W)` is refused when the
  check there fires.
- **K0eE**: K0e with option `E`. `X(W)` as K0e, also for an eager window, where `W' = c` gives
  `c + D`. **Adopted: convention C2.**
- **KWgE**: KWg with option `E`. `X(W) = W + 2D`, also for an eager window, where `W' = c`
  gives `c + 2D`.

Not named. `KWe` has `X(W) = W + D`: with lazy opening it is H under Q3 (a), and no window
outlasts `D`. `KFgE` gives the output of KFg under
A1 (a) and (c) whenever `D >= T`, as K0gE (named above, for the owner's wording) does of K0g; they
differ only under A1 (b). The other
combinations follow from the rules above, except option `X` with option `E`, to which points 4
and 5 give the next arrival two answers (where `X` refuses an arrival at a check that fires at
`c`, by point 4 the next arrival opens a window, and by point 5 it joins the window opened at
`c` if it comes before `L + T`), and the examples below do not separate them. Each
reading with option `E` also has an `Ec` form (point 5), named by adding `c`: `K0gEc`,
`K0eEc`, `KWgEc`. (The words from ", except option `X` with option `E`" to "before `L + T`)"
added after "follow from the rules above", at the pin after pin av by the advisor's adjudication
of 2026-12-21 03:51 under the owner's word of 2026-12-18 18:38: point 4 says that under `X` the
arrival at a check that fires "is refused; it has no output event and opens no window, and the
next arrival opens one", and point 5 says that under `E` "a new window opens at once with no
event, `W' = c`" and "An arrival `a < L + T` joins the window opened at `c`", so with both
options the rules give that next arrival two answers, and the combination does not follow from
them.)

Trill sources on K. No source for K or for any of the five points: the search listed at the
end of this section found, on this parameter, only the phrase quoted at the top. It read
every passage on this operator, and none mentions a checking point; the authors did not
search for that term separately. Lazy opening is R3's inference from the source; `E` goes
against that inference, since no event opens the eager window, and R3 records C2's eager window
as the owner's choice. R3 excludes `X` and the unnamed reading of point 4, in the way
it excludes Q4 (a) + Q5 (b); `X` is also against R2, as P is. Both rules are inferences. The
phrase "The max duration" alone does not say whether a window may pass the limit between
checks; R7, which read it as a bound of `D`, is withdrawn (the owner, 12:31).

### Output lifetimes (A1) under each reading

Between the pairings H, S and P and the variants of reading K, what can differ is the window an
event is in, and with it that window's `C`
and, under A1 (b), its `W`, which under option `E` can be a checking point `c` (the first bullet
below); an event that is dropped (P) or refused (K0gX) has no output event. (The
words from "except under option `E` with A1 (b)" to "(the first bullet below);" in place of
"and" after "Only `C` changes,", at the pin after pin au by the advisor's adjudication of
2026-12-21 00:31 under the owner's word of 2026-12-18 18:38: under option `E` with A1 (b) the
lifetimes of an eager window start at its opening `c`, so the start changes too, as the first
bullet below says.) (The words from "Between the readings, what differs" to "(the first bullet
below);" in place of "Only `C` changes, except under option `E` with A1 (b), where an eager
window's start is `c` (the first bullet below);", at the pin after pin au by the advisor's
adjudication of 2026-12-21 02:12 under the owner's word of 2026-12-18 18:38: under A1 (b) the
start is the `W` of the event's window, and the readings put an event in different windows
without option `E`; in Example 1 the arrival at 12 opens a window under H ("- H, K0e, K0eE:
`[0,10) [4,10) [8,10) [12,17)`") and joins the window opened at 0 under "Other K" ("- Other K:
`[0,17) [4,17) [8,17) [12,17)`"), so by "For A1 (b), replace each start by its window's `W`" it
starts at 12 under H and at 0 under K0g, with the same `C`.) (The words "the pairings H, S and P
and the variants of reading K" in place of "the readings", and "what can differ" in place of
"what differs", at the pin after pin av by the advisor's adjudication of 2026-12-21 03:51 under
the owner's word of 2026-12-18 18:38, and, for the words "the pairings H, S and P and the
variants of reading K", by the advisor's adjudication of 2026-12-21 04:31 under the owner's word
of 2026-12-18 18:38: the two bullets below speak of these. "Q3 to Q5, the pairings H, S and P,
and reading K all assume Q2 (a)", and the sentence leaves outside every reading that is not one
of the pairings or a variant of reading K; two of those are readings under which an event's
lifetime can end at a time other than its window's `C`: Q2 (b), under which "the output lifetime
is `[Vs, min(C, Vs + D))`, and the windows are as without a limit", and Q5 (c), under which an
event "joins and is cut short at the limit" and, under A1 (b), "its lifetime would be `[W, X)`".
Two readings need not differ: in Example 2, H, K0e and K0eE share one line, and S, P and the
other K another.)

- A1 (a) `[Vs, C)` and A1 (b) `[W, C)`. Under H no lifetime is longer than `X - W`. Under S
  and P one can be, up to `X - W + T - 1`. Under K the longest is `2D` for K0g, K0gE, KFg, KWg, K0gX
  and KWgE, `2D - 1` for K0e and K0eE, and `2D + T - 1` for K0gA. Under `E` with A1 (b) the
  start `W' = c` may be earlier than every event of the window.
- A1 (c) `[Vs, min(Ve, C))`. For point events, under H, S, P and the named K variants, `C > Vs`
  for every event placed in a window, so each of them gives the same output as no limit at all,
  except that P and K0gX leave out the dropped or refused events. The unnamed reading of point 4
  of Reading K puts an arrival at a check that fires at `c` in the closing window, where
  `C = c = Vs`: its lifetime `[c, c)` is empty (model M3), so, as under `X`, it has no output
  event. (The words from "For point events, under H, S, P" to "it has no output event." in place
  of "For point events `C > Vs` always, so every reading gives the same output as no limit at
  all, except that P and K0gX leave out the dropped or refused events.", at the pin after pin av
  by the advisor's adjudication of 2026-12-21 03:51 under the owner's word of 2026-12-18 18:38:
  point 4 of Reading K says that its unnamed reading puts an arrival at a check that fires "in
  the closing window: its lifetime `[c, c)` is empty (model M3), so the output is that of `X`
  under A1 (a) and (c)", so `C > Vs` does not hold for that arrival. Q5 (c), under which the
  lifetime "would end at `X <= a`" under A1 (a) and (c), is not named: no pairing of "The
  pairings H, S and P" takes it, and this section speaks of the pairings H, S and P and the
  variants of reading K.)

### Examples

Point events, one key, `D >= T > 0`; outputs under A1 (a). For A1 (b), replace each start by
its window's `W`. H, S and P are under Q3 (a) unless a line says otherwise. "All K" means the
nine named variants, and "other K" the named variants not on an earlier line of the same
example. K0gE is not listed separately: in every example below (A1 (a), `D >= T`) it has K0g's
output. The outputs were worked by hand from the rules above. They illustrate the readings;
none is an expectation. The K0eE lines are the outputs of convention C2.

The owner asked for examples "where a window is longer than D but no checking point has passed".
Any span longer than `D` contains a checking point, so this is read as: no checking point
falls between the time the window passes `D` and its close. Examples 4 and 5 are of that kind
for all K: K keeps the window, H and S do not, and P keeps it and drops the arrival at 14 in
Example 4 and at 7 in Example 5. (The words "H and S do not, and P keeps it and drops the
arrival at 14 in Example 4 and at 7 in Example 5" in place of "and H, S and P do not", at the
pin after pin av by the advisor's adjudication of 2026-12-21 03:51 under the owner's word of
2026-12-18 18:38: Example 4 gives "P: `[3,16) [7,16) [11,16)`; 14 dropped." and Example 5 "P:
`[1,10) [4,10) [6,10)`; 7 dropped."; under P the limit never closes the window (Q4 (c),
`C = L + T`), which lasts past `W + D`, 13 and 7, while the arrival is dropped.)

1. Arrivals 0, 4, 8, 12; `T = 5`; `D = 10`. At the check at 10 the size `c - W` is exactly `D`.
   (The words "the size `c - W`" in place of "the size", at the pin after pin au by the
   advisor's adjudication of 2026-12-21 00:31 under the owner's word of 2026-12-18 18:38: K0gA,
   one of "Other K" below, takes the size `L - W` (point 2), which at the check at 10 is 8.)
   - H, K0e, K0eE: `[0,10) [4,10) [8,10) [12,17)`
   - S: `[0,12) [4,12) [8,12) [12,17)`
   - P: `[0,13) [4,13) [8,13)`; 12 dropped.
   - Other K: `[0,17) [4,17) [8,17) [12,17)`
2. Arrivals 0, 4, 8, 20; `T = 5`; `D = 10`. No arrival falls in `[10, 13)`.
   - H, K0e, K0eE: `[0,10) [4,10) [8,10) [20,25)`
   - S, P, other K: `[0,13) [4,13) [8,13) [20,25)`
3. Arrivals 0, 5, 10; `T = 6`; `D = 10`: an arrival exactly at `W + D`. Under `g` the check at
   10 does not fire, and the arrival joins.
   - H, S, K0e, K0eE: `[0,10) [5,10) [10,16)`
   - P: `[0,11) [5,11)`; 10 dropped.
   - Other K: `[0,16) [5,16) [10,16)`
   - Under Q3 (b), `X = 11` and the event at 10 joins. H: `[0,11) [5,11) [10,11)`. S and P:
     `[0,16) [5,16) [10,16)`.
4. Arrivals 3, 7, 11, 14; `T = 5`; `D = 10`. The window passes `D` at 13 and times out at 19;
   the next checking point is 20 (origin `0`) or 23 (origins `F` and `W`).
   - H: `[3,13) [7,13) [11,13) [14,19)`
   - S: `[3,14) [7,14) [11,14) [14,19)`
   - P: `[3,16) [7,16) [11,16)`; 14 dropped.
   - All K: `[3,19) [7,19) [11,19) [14,19)`
5. Arrivals 1, 4, 6, 7; `T = 4`; `D = 6`. One arrival is at a multiple of `D` and one at
   `W + D`; the next checking point is 12 (origin `0`) or 13 (origins `F` and `W`).
   - H, S: `[1,7) [4,7) [6,7) [7,11)`
   - P: `[1,10) [4,10) [6,10)`; 7 dropped.
   - All K: `[1,11) [4,11) [6,11) [7,11)`
6. Arrivals 1, 4, 7, 10, 13, 16, 19; `T = 4`; `D = 5`. A long run. Under origin `0` the
   arrival at 10 meets a check that fires.
   - H: `[1,6) [4,6) [7,12) [10,12) [13,18) [16,18) [19,23)`
   - S: `[1,7) [4,7) [7,13) [10,13) [13,19) [16,19) [19,23)`
   - P: `[1,8) [4,8) [10,17) [13,17) [19,23)`; 7 and 16 dropped.
   - K0g, K0gA: `[1,10) [4,10) [7,10) [10,20) [13,20) [16,20) [19,20)`
   - K0e: `[1,10) [4,10) [7,10) [10,15) [13,15) [16,23) [19,23)`
   - KFg, KWgE: `[1,11) [4,11) [7,11) [10,11) [13,21) [16,21) [19,21)`
   - KWg: `[1,11) [4,11) [7,11) [10,11) [13,23) [16,23) [19,23)`
   - K0gX: `[1,10) [4,10) [7,10) [13,20) [16,20) [19,20)`; 10 refused.
   - K0eE: `[1,10) [4,10) [7,10) [10,15) [13,15) [16,20) [19,20)`
7. Arrivals 1, 8, 11, 13, 16; `T = 4`; `D = 5`. The first window times out, so the second
   starts off `F`'s grid. At the check at 15, `c - W = 7` and `L - W = 5`.
   - H: `[1,5) [8,13) [11,13) [13,18) [16,18)`
   - S: `[1,5) [8,13) [11,13) [13,20) [16,20)`
   - P: `[1,5) [8,15) [11,15) [16,20)`; 13 dropped.
   - K0g, K0e, K0gX, K0eE: `[1,5) [8,15) [11,15) [13,15) [16,20)`
   - KFg: `[1,5) [8,16) [11,16) [13,16) [16,20)`
   - KWg, KWgE: `[1,5) [8,18) [11,18) [13,18) [16,18)`
   - K0gA: `[1,5) [8,20) [11,20) [13,20) [16,20)`

Example 6 separates every pair of the eleven readings other than K0gE, except K0g from K0gA and
KFg from KWgE; Example 7 separates those. So each of those eleven differs from each other in at
least one example under A1 (a). K0gE, the twelfth, has K0g's output in all seven under A1 (a);
only A1 (b) separates them: in Example 7 the last event gets `[16,20)` under K0g and `[15,20)`
under K0gE, whose eager window opens at the checking point 15.

### Sources searched for A4

- XML: every page was searched for "session", "maxDuration" and "maximum duration", and the
  matching pages were read. Re-run, case-insensitive, on version v5 of the admitted XML extract
  (819 pages), the search matches 11 pages: the five entries the opening names; three Afa pages,
  `XML:Detect`, `XML:CompiledAfaPipeBase` and `XML:MaxDuration`; `XML:SessionWindow`, the member
  `SessionWindow,` of the source file `PlanNode.cs`; another operator, `XML:Sessionize`; and
  `XML:TransformText`, which matches only by a file path. The summary of `XML:SessionWindow`
  reads "Alter the lifetime of events so that they conform to sessions relative to a given
  timeout"; this file does not cite it elsewhere and has not yet considered it. None of the six
  outside the opening is about this operator's `maxDuration`. (The words from "Re-run,
  case-insensitive," to "this operator's `maxDuration`." in place of "Besides those quoted, the
  matches are Afa pages and a plan-node line, none about this limit.", at the pin after pin av
  by the advisor's adjudication of 2026-12-21 03:51 under the owner's word of 2026-12-18 18:38,
  and, for the words from "`XML:SessionWindow`, the member" to "has not yet considered it.", by
  the advisor's adjudication of 2026-12-21 04:31 under the owner's word of 2026-12-18 18:38: the
  search this bullet states was re-run by the session's search script of 2026-12-21 on every
  page of the admitted XML extract, version v5; the words replaced named only Afa pages and a
  plan-node line, and the search also matches `XML:Sessionize`, which "Sources consulted" lists,
  and `XML:TransformText`; `XML:SessionWindow` is named neither in the opening nor under
  "Sources consulted". Which version of the extract the first search used is not recorded in
  this file.)
- Prose: all eight sources were read in full. None contains "maxDuration" or "maximum
  duration"; the one "session" is unrelated (CEDR07).
- No other product's documentation is cited here (the owner, 2026-11-23 12:31, item 10: no
  analogy in a definition). The analogy that suggested reading K is recorded in `[withheld: AUDIT.md]`.

## Conventions (decided by the owner)

Each entry is a rule that no allowed source settles. Decided by the owner; the readings it set aside
are kept in the ambiguity it resolves, so that a later source can reopen them. C1 and C2 are
**TWO-FAMILY**: the panels that raised them had two model families. An expectation fixed under a
convention is a consistency check (PROCESS.md Step 5c). If upstream and fork master both differ
from a convention, in every mode and consistently across this operator's scenarios, that is a
CONVENTION-MISMATCH for the owner, and no verdict rests on the convention until he rules again.
(The words "C1 and C2 are **TWO-FAMILY**: the panels that raised them" in place of "It is
**TWO-FAMILY**: the panel that raised it", at the pin after pin at by the advisor's adjudication of
2026-12-20 13:26 under the owner's word of 2026-12-18 18:38: the sentence was written at `a15841356`
when C1 was the only entry; C2 says "TWO-FAMILY" itself.)

- **C1. The closing time and "within" (A2, A3): A2 (a) with A3 (b).** Decided by the owner,
  2026-11-23 10:12 PST. The window closes at `L + T`, where `L` is the start of the latest
  arrival and `T` the timeout; an arrival exactly `T` after the latest one opens a new window.
  Basis, as the owner gave it: lifetimes are half-open in the temporal model (model M2), so the last
  event holds the session open over `[L, L + T)`. The pairing is one of the three that A2 leaves
  standing. No source decides it. Not decided: A4, a non-zero `maxDuration`. Its candidate
  readings go to the owner first, and no expectation that depends on A4 is fixed until he rules.
  The owner ruled on 2026-11-23 at 11:31 (A4 Q1, reading (a)): "maxDuration 0 means no limit, and
  only the timeout closes a window. Scenarios with the default 0 may be fixed under C1." A
  non-zero `maxDuration` was decided at 12:31: C2. Set aside: A2 (b); A3 (a).
- **C2. A non-zero `maxDuration` (A4): reading K0eE; it does not reach a `maxDuration` with
  `0 < D < T`, which stays with A6, open.** Decided by the owner, 2026-11-23 12:31 PST, TWO-FAMILY.
  His words: "Adopt K0eE as the CONVENTION for a non-zero maxDuration: checking points at
  multiples of D; at a checking point the window closes if it is at least D long; a new window
  opens at that point and the next arrival joins it." In the terms of "A4 in full" (rules K1 to
  K4; origin `0`, size `c - W`, comparison `e`, option `E`): a window that an arrival opens at
  `W` closes at `C = min(L + T, X(W))`, where `X(W)` is the least multiple of `D` at or after
  `W + D`. When the check at a multiple `c` of `D` fires, a new window opens at `c` at once
  (`W' = c`). The cut does not reset the timeout, which runs from the session's latest arrival
  `L`. An arrival `a < L + T` joins the window opened at `c`, which closes at
  `C' = min(L' + T, c + D)`, with `L'` the latest arrival (`L` until one joins). An arrival
  `a >= L + T` opens a fresh window at `a`, as above. If none joins, the window opened at `c`
  closes at `L + T` with no output. **Clarified by the owner, 2026-11-23 16:42 PST**: "The
  timeout is always measured from the last arrival: a session lasts until L + T, where L is
  the latest arrival's start. A cut at a checking point never resets that clock." His basis
  is recorded in `[withheld: AUDIT.md]`, not here. The bound this gives is stated in R7. No source decides it: C2 is the
  owner's choice. His stated basis is recorded verbatim in
  `[withheld: record/OWNER-RULINGS-20261123-1231.md]` and in `[withheld: AUDIT.md]`, not here. Set aside: the
  pairings H, S and P (both forms of Q3), Q2 (b) and (c), and the other eight named K variants,
  K0gE among them, with the unnamed ones; and `Ec`, the timeout counted from the cut ("A4 in
  full", K, point 5). The owner, 16:42, verbatim: Keep "timeout counted from the cut" as a
  set-aside reading. (The clause "it does not reach a `maxDuration` with `0 < D < T`, which
  stays with A6, open" added at the pin after pin au on the owner's words of 2026-12-21 00:05
  PST, item 1, which read: "SessionTimeoutWindow, convention C2: Y. C2 does not reach a
  maxDuration with 0 < D < T. That case stays with A6, open. Add one clause to C2's heading and
  to A4's status saying so." His words adopt no new behaviour; they say how far C2 reaches. The
  clause's wording is not his; the advisor's adjudication of 2026-12-21 00:31 under the owner's
  word of 2026-12-18 18:38 accepted it. Recorded: `RULINGS.md` RG87, and the owner's words file
  of 2026-12-21 00:05.)

## Sources consulted

- `XML:SessionTimeoutWindow`, `XML:SessionWindowPlanNode`, `XML:SessionTimeout`,
  `XML:MaximumDuration`, `XML:Kind`, `XML:Sessionize`, `XML:TumblingWindowLifetime`. The
  `by-name` folder was searched for `session` and `timeout`.
- QWG, INT, ING, BP, UDA, HA, TRILL14 and CEDR07 were searched for `session` and `timeout`: one
  match, unrelated, in CEDR07 ("trading session"). INT p.2 for the order of streams. In the
  fold: QWG p.26.
- `_temporal-model.md`, `TumblingWindowLifetime.md`.
