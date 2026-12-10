# Known limits of the formal layer (slice one)

Findings that the owner's stopping rule set aside: each was judged unable to change, hide or misattribute a result
for a valid scenario. Each line gives the batch, the check that found it, the place, the limit, and why it does not
block. A limit reopens if a scenario reaches it.

## Batch 1 (the model core)

From the planted delta check of round 10 (`[withheld: record/work/formal-s1b1-check5-20261202.RESULT.md]`):

1. `Contracts.hs` (now `Encoding.hs`), two failures with equal identities but different explanation kinds: the
   verdict treated them as equal. Since pin i (RG5 scope point 3) both-fail pairs raise no parity question, so the
   pair no longer reaches a parity verdict; kept for the record.
2. `MalformedOutput []` is reachable through `observeOutput` with an invalid time domain (`TimeDomain 0`). An invalid
   domain is refused before any scenario is evaluated.
3. A6's constructor and comment once said "supplied" although A6 also covers a `WallClock`-generated punctuation; the
   model carries only the punctuation's time, so the output is the same. (Since round 12 the comment names both.)

From the planted delta check of rounds 11-13 (`[withheld: record/work/formal-s1b1-check6-20261203.RESULT.md]`):

4. `Progress.hs` `flushPunctuationOrderPermitted` (A9) accepts pending-first when the completion time is above `p`,
   and no law covers it. No A6 reading supplies a completion time above `p`, and RG23 would force that order anyway.
5. `Progress.hs` compound-case context checks `d < p` but not `p > q`; for `q >= p` both readings give `q`, which is
   what RG23's derived bound requires. Only the comment (line 97 at round 13) is untrue.

## Batch 2 (Where; Select, plain form on interval input; TumblingWindowLifetime)

From the planted review of round 4's fix (`[withheld: record/work/formal-s1b2-check2-20261203.RESULT.md]`):

6. `Where.hs` rejects a returned output holding a lone end edge under every A2 reading. That is RG6's rule (an output
   whose end edge ends no event is not well formed, and fails), not a choice among A2's readings.
7. `WhereProps.hs` fixtures of `whereImpureEdges` are constant, so no law binds the arguments passed to it. Every
   mutant of the code they guard was killed at round 4.
8. `Select.hs` `selectRemaining` and `selectPunctuationAt` still return a verdict for prefixes holding edges; only a
   comment narrows them to interval input. Edge input is outside the line, so no scenario reaches them.

## Definition pin j (the tool that recorded it)

`AGREED-ingress-20261203j-2fam.sha256` was written by `[withheld: record/scripts/make_pin_pinj_v4_20261203.py]` (under
`[withheld: record]`). Its reviews: v1 planted (REPORT 0735725c), the review of the v2 fix (e81c07bd), and v4
planted (c8591bcf); every plant caught.

9. v3's folds of the v2 review's rows 4 and 5 (files compared by path; an undecodable file refused) and its round 3
   row are covered by controls only, not by a review of their own. v4 adds one row (round 4), reviewed.
10. Check (5) is mechanical: it cannot show that a change after the last read round is status-only in meaning. Pin j
    does not lean on it: nothing in `definitions/` changed after round 4's commit (1cc249cc4), and each fold of pin j
    was read in a planted round of two checkers.
11. v4's and its controls' usage lines still name the v3 files (nit, v4 review). Folding it would make an unreviewed
    v5; a usage line cannot change, hide or misattribute a result.

## Definition pin k (the tool that recorded it)

`AGREED-ingress-20261203k-2fam.sha256` was written by `[withheld: record/scripts/make_pin_pink_20261203.py]`, which is v4 with new data
(derived by `[withheld: record/scripts/derive_make_pin_pink_20261203.py]`), and its controls were rebuilt for one round (19 held). Its
planted review (REPORT de64611c) caught the plant.

12. `marker_lines()`, inherited from v3, takes a line as a former marker line if the marker is found anywhere in a
    window of up to three lines that starts there. So for `["ordinary rule", "NOT YET CONFIRMED"]` it returns
    `{0, 1}`, and check (5) would let the unrelated line 0 be reworded (RED, pin k review). The fault is dormant for
    pin j and for pin k. Check (5) consults `marker_lines()` only for files that changed after the last read round,
    and both make scripts' runs printed "changed: nothing" there. The three-line control does not detect it. Fold it
    before any pin that changes text after its last read round.
13. Refusal paths with no control: `changed()`'s unexpected path; REASK's mismatch (REASK is empty for pin k). The
    added-file case accepts the combined "does not exist or did not change" message. The docstring's check (2) still
    says pin i, and it says two messages changed where three did. All nits from the pin k review.

## Batch 4 (Join, GroupApply)

From check3, the planted review of round 6 (`[withheld: record/work/formal-s1b4-check3-20261208.RESULT.md]`, nit
2), recorded here by the owner's ruling of 2026-12-09 ~08:35 item 4
(`[withheld: record/RULING-20261209-0835-check3-rulings-round7.md]`):

14. `Join.hs` `joinPartners` with `joinRelease` and `joinProduction` (round 6): where several pairs give equal output
    items (same key, payload and start), every such start edge is released without M32's delay as soon as any one of
    those pairs has a stored interval, because whether `StoredInterval` is among the partners is judged for each item
    alone. R8 ("Outputs are counted by pair") with M32 allows only as many of those starts to go early as there are
    pairs whose stored event is an interval. So the layer admits more early starts than R8 with M32 give. No fixed
    scenario or core pipeline reaches it: of Join's 12 fixed scenarios, 2 have start-edge input and neither has two
    pairs giving an equal item (`[withheld: record/scripts/join_equal_items_count_20261209.py]`); the core pipelines with a Join (P3 and
    P3m, over the 7 core data sets) have interval input only. It reopens if a scenario reaches it.

## The mutation launcher that takes the tree from a commit (the tool)

`[withheld: record/scripts/launch_formal_mutate_from_commit_v2_20261209.py]` (the owner's ruling of 2026-12-09 ~08:35 item 7) exports
`formal/` at a commit into a new folder, checks its path-to-blob map against the commit, and runs a hashed copy of the
reviewed driver on it. v1's review (REPORT `e70500f8`) and v2's (REPORT `f9d3d8e6`) each caught their plant; v2 folds
v1's rows 2, 4 and 5.

15. Isolation is by a new folder that no tool or person is given, not by enforcement: any process of the same user
    could write the export between the launcher's check and the driver's start hash, or change and restore it
    between the driver's start and end hashes (v1 row 3, v2 row 2). Making a user's own files immutable needs root.
    The incident the launcher answers (2026-12-08 22:07) was a change to the worktree, which can no longer reach a
    run.

## Batch 4 (Join, GroupApply), at the close

From check4, the planted review of round 7 (`[withheld: record/work/formal-s1b4-check4-20261209.RESULT.md]`, nits
1 and 4), recorded by the owner's ruling of 2026-12-09 ~09:27 items 2 and 3
(`[withheld: record/RULING-20261209-0927-batch4-close-equivalence-build-realignment.md]`):

16. **Precondition, for the formal layer only:** the key equality handed to GroupApply (`groupEquality`) and to Join
    (the equality of `JoinEqui`) is an equivalence: reflexive, symmetric and transitive. A call that breaks it is
    outside the layer. The .NET contract for `IEqualityComparer<T>.Equals` (Microsoft Learn, Notes to Implementers):
    "The Equals(T, T) method is reflexive, symmetric, and transitive." Nothing in the code tests it. The case it
    keeps out: an equality that is never true (not reflexive) makes `groupInputs` give an empty key class, which
    `groupPermitted` reaches; the event the sub-query outputs for it then gets no piece, so an output without it is
    admitted, against R7 ("Each event that the sub-query outputs gives one output event"). Whether the sources say
    anything of a Trill comparer that is not an equivalence is an open point (the register, 2026-12-09 ~09:27 item 2).
17. `GroupApply.hs` `groupOutputPermitted`, called on its own, does not tie the sub-query's time domain to the source's
    and the output's: it relies on `groupKnown` for that, and through `groupPermitted` the two are always tied (Q1 of
    round 7 closed the like gap in Join). Its comment is corrected in the module's realignment round to say what it
    relies on.

## Batch 3 (Sum), found after the close of batch 4

From the session's read of the conditional partial uses (`[withheld: record/work/conditional-partials-read-20261209.md]`),
recorded by the owner's ruling of 2026-12-09 ~10:05 item 3
(`[withheld: record/RULING-20261209-1005-pinw-a3-sentence-sumnumeric-order.md]`): a stated precondition, for the formal layer only,
and no guard.

18. **Precondition, for the formal layer only:** the bounds handed to `SumBoundedInteger` (`lower`, `upper`) satisfy
    `lower <= upper`. They are a .NET integral type's `MinValue` and `MaxValue`, so the lower is at most the upper; the
    ground is the excerpt `Sum.md` A3 already quotes: the other integral types "have a range indicated by their
    `MinValue` and `MaxValue` properties". A guard would have to return something for an empty range, and no source
    gives a sum over one. What `SumNumeric.hs` `sumNumbers` does outside it, as the session reads the code at
    `497260b08` (no value of `exact` lies in an empty range, so every call takes the out-of-range branch):
    under `SumWrap`, with `upper = lower - 1` the modulus `upper - lower + 1` is 0 and line 112's `mod` stops the
    evaluation with a division by zero; with `upper < lower - 1` the modulus is negative, Haskell's `mod` takes the
    divisor's sign, and a value at or below `lower` is returned, which no type's range holds; under `SumRaise` it
    returns `[SumArithmeticFailure]` for every input, the empty one included; under `SumSaturate`, with at least one
    value every saturating step gives `lower` (`min upper` is below `lower`, then `max lower`), so it returns
    `[SumValue (encode lower)]` when the supplied chooser picks `lower`, and `[]` otherwise; with no value the only
    candidate is the initial 0, so it returns `[SumValue (encode 0)]` when the chooser picks 0, and `[]` otherwise. No fixed scenario reaches it: the three with a bounded
    integer Sum sum an `int` and are outside the run of slice one (behind `AlterEventDuration`). The "Domain:" line
    of `sumNumbers` gains it at `SumNumeric.hs`'s realignment round.

## Batch 3 (Aggregate), from the register row on `Aggregate.hs` 374-378

From check 1 of that row (`[withheld: record/work/formal-agg-impure-check1-20261209.RESULT.md]`, question 4),
recorded by the owner's ruling of 2026-12-09 13:59 item 3
(`[withheld: record/RULING-20261209-1359-agg-accepted-limit19-file-form-wsa-round.md]`): a precondition, and no convention.

19. **Precondition, for the formal layer only:** a call handed to `aggregatePermitted` falls under at most one of A3's
    merger that is not pure, A5 and A6, and the caller selects that case. A call that falls under two is outside the
    layer, and a verdict there backs no DIFF.
    The ground: both readers of check 1 answered that the layer states the selection nowhere ("TWO CASES: OPEN AT
    NOWHERE"), and Z2 found that neither A5's sentence nor A6's "makes these cases exclusive of an impure merger or
    establishes precedence". Y1 remarked that A5's "No rule of this file is stated for such an aggregate" would
    point to the A5 case; that is one family's remark, recorded here, and not a label.
    What each of the three open cases checks for an Accepted output, as the session reads the code at `aeecc249e`
    (after `validAggregateCall`, the RG5 refusal and `lambdaDecision`, which come first in every case;
    `aggregateCaseFor` maps `OpenMergerBehavior` on a `One` call, which has no merger, to `SnapshotAggregate`): the
    branch `open (SelectedOpenCase c)` asks the caller's `aggregateOpen` reading with `SelectedOpenCase c`, then
    `formAndControls` and a shape check. For `OpenMergerBehavior` (A3) and `OpenEvaluationOrder` (A6) these are the
    same conjuncts: A1's selected cut form (`aggregateCutForm`), A2's selected physical form (`aggregatePhysical` on
    the data items), `punctuationsPermitted` (input and output punctuation times in the domain, output punctuations
    non-decreasing, the selected MA4 policy), and `aggregateOpenShape` (equal domains; at every change time of input or
    output, each output key has multiplicity one and is live in the input snapshot). For `OutsideAggregateRules` (A5):
    no cut form (`eventForm` gives `True`), A2's selected physical form, `punctuationsPermitted`, and equal domains
    only, with no shape check. So A3 with A5 differ in their conjuncts; A3 with A6 have the same conjuncts on an
    Accepted output, but `aggregateOpen` is asked with `SelectedOpenCase` of the selected case, so a caller's readings
    can answer differently for the two, and the verdict then turns on the selection. A Failed or Interrupted
    observation in an open case is decided by `aggregateOpen` alone, so it too turns on the selection.
    Fixed scenarios that reach it: none, counted at `285f6a3e4` by `[withheld: record/scripts/slice1_run_condition_20261209.py]` over the
    31 fixed scenarios of the eight operators (each scenario's query tree and every lambda in it): no scenario has
    `Aggregate` in its tree (0 Aggregate scenarios), so none has a merger that is not pure and none has a user-defined
    aggregate; the one other caller, `GroupApply.hs` `aggregateApply` (a `GroupApply` whose sub-query is an
    `Aggregate`), is reached by none: the three `GroupApply` scenarios' sub-queries are `Count` and `Sum`. No scenario
    falls under two cases. The "Domain:" line goes on `aggregatePermitted` at `Aggregate.hs`'s realignment round; no
    code row and no law. The definitions' side is a register row (the owner's 13:59 item 3f).

## Slice one: functions that take a user lambda outside `lambdaDecision`, from the Where/Select row

From the list made from the code at `4b8b40e3c` (`[withheld: record/work/wsa-r3-table-and-list-20261209.md]`, 5d)
and check 2 of the row (`[withheld: record/work/formal-wsa-ws-check2-20261209.RESULT.md]`; the reader: "the 17 rows
are rightly listed", with one caller corrected below), recorded by the owner's ruling of 2026-12-09 13:59 item 5d
(`[withheld: record/RULING-20261209-1359-agg-accepted-limit19-file-form-wsa-round.md]`): each a stated domain, no code row.

Each function below takes a user lambda (or a value that carries one) and has a caller chain in `formal/src` that does
not start at a relation that consults `lambdaDecision` (or has no caller). Called that way it does not apply RG39 or
RG40: it is the formal definition only for a query and input whose lambdas RG39 and RG40 leave undecided
(`lambdaDecision` defers). Elsewhere the owner's 2026-12-08 18:45 sentence holds: "a refusal by the layer ... backs no
DIFF". The "Domain:" line goes on each at its module's realignment round. One found later waits in the register (13:59
item 5d), as `GroupApply.hs` `groupAggregateFlavor` does.

20. `Where.hs`: `whereSnapshot` (the predicate; no caller); `filteredWindow` (the filter predicate and the aggregate;
    called by `Count.countFiltered` and `Sum.sumFiltered`, neither of which consults `lambdaDecision`);
    `whereRemaining` (the predicate; called by `wherePunctuationAt` only; its comment already limits it to the
    "Normal, total, non-null predicate branch"); `wherePunctuationAt` (the predicate; no caller).
21. `Select.hs`: `selectSnapshot` (the selector; no caller). `Select.hs` covers S1 only (ROUNDS.md, batch 2's plan).
22. `Count.hs`: `countFiltered` (the filter predicate; no caller).
23. `Sum.hs`: `sumSelected` (the selector; called by `sumValues`, `sumResultOptions`, `sumDecimalAssessment`);
    `sumValues` (called by `sumSnapshot` only); `sumSnapshot` (no caller); `sumFiltered` (the filter predicate and the
    selector; no caller); `sumResultOptions` (called by `sumFiltered`, which does not consult `lambdaDecision`, as well
    as by `sumSnapshotPermitted` and `sumMayFail` under `sumPermitted`); `sumDecimalAssessment` (no caller).
24. `Join.hs`: `joinProduction` (the key selectors and the result selector; no caller); `joinRelease` (the same;
    called by `joinProduction` only; it calls `joinPartners`); `joinPartners` (the same; called by `joinRelease`);
    `joinTest` (the key selectors; called by `joinPieces`, under `joinPermitted`, and by `joinPartners`, not).
25. `TumblingWindowLifetime.hs`: `tumblingAggregateAt` (an aggregate function handed to it, a downstream aggregate and
    not a lambda of TumblingWindowLifetime's own; no caller).

## The apply script for author rounds (the tool), version 4

`[withheld: record/scripts/apply_formal_round_v4_20261209.py]`: measures that a returned file differs from the
bundle's copy only inside the spans a round's data names (the owner's 2026-12-09 13:59 item 4b). Its one review (Z2,
planted; `[withheld: record/work/review-apply-round-v4-20261209.RESULT.md]`) found no escape outside the spans. By
the owner's ruling of 2026-12-09 ~14:55 item 1d, a finding that is a construction inside a named span, or one the
returned files of the round in hand do not contain, is recorded here and gets no further version. D1 is recorded as
limit 30 by the owner's ruling of 2026-12-09 ~15:22 item 1 ("D1: residue. No version 5. Version 4 is the tool."). A
round whose brief allows a new declaration does not use the script; it is measured with a plain diff (item 1e).

26. Inside a law's span the script checks only where lines changed and the form of a top-level line (the law's own
    signature or equation with plain variables, no `;`). A changed law can bind local names (`let`, `where`, generator
    variables): what a changed line inside a named law does is read by the round's check and tested by the build (the
    owner's ~14:55 item 1c).
27. A round's data is checked by the script against BASE (each name and prefix found once, spans not overlapping, a
    self-check that a change just outside each span's edges is refused), but the self-check probes the edges the
    resolver gives; it does not show that a span equals its declaration. Not in round 3's files: a declaration with a
    column-0 comment inside its body ends the span early, so later edits to it are refused; a name whose only
    signature lies inside a block comment resolves to that comment text (no code: the `{-` and `-}` counts are held).
    The resolved spans are printed for the round's result and its planted check.
28. False refusals (each costs a withheld row, none admits a change): a new helper or registration (round briefs that
    use the script name no new declaration); an equation head with constructor, tuple or as-pattern arguments, or
    guards on the head line; a comment with no space after `--`; a `;` in a string or a trailing comment of a code
    line; `{-` or `-}` in a string or a line comment; one edit opcode across two adjacent spans; a law named
    `edgeControl` (the self-check's inserted line).
29. Two guards cannot be isolated by a control, because another guard always refuses the same case first: an empty
    `extracts` (every file then fails membership) and the ASCII decoding of a returned file (`measure`'s character
    check); the selected-path check is likewise redundant with the extract-path check and membership. Malformed data of
    the wrong JSON type can raise an ordinary exception before `REFUSED`; the script stops either way and writes nothing.
30. D1: a span is found in the base file, the settled layer, by its name, and a law's span continues over every
    column-0 line that begins with the law's name and a space. A line there that is another declaration (an operator
    with the law as its left operand, such as `named +++ other = ...`) is taken into the law's span, so a change to it
    or its deletion is measured as inside. It is a fault in how a span is found in the base file, not something a
    returned file can bring in (the owner's ~15:22 item 1a). What covers it (item 1b): for every round that uses the
    script, the round's result prints each resolved span with its first and last line, and the session states that
    each is exactly the declaration it names; the round's planted check answers YES or NO, "is each printed span
    exactly its declaration, no more and no less?", and a NO goes to the owner. The same covers limit 27's first
    sentence (item 1c). Limit 27's block-comment case (D3) stays as recorded there.

## Slice one: the empty interruption, from the Where/Select row

From the table of the eight modules' refusals (`[withheld: record/work/wsa-r3-table-and-list-20261209.md]`, 5c),
which the reader of check 2 found complete and right, and its nit 3
(`[withheld: record/work/formal-wsa-ws-check2-20261209.RESULT.md]`), recorded by the owner's ruling of 2026-12-09
~15:26 (`[withheld: record/RULING-20261209-1526-empty-interruption-known-limit.md]`): a known limit; no code row, no law and no
convention now.

31. The form of a named edge refusal. `Where.hs` `whereRefusal` and `TumblingWindowLifetime.hs` `tumblingRefusal`
    admit a named edge refusal as a `Failed` outcome only. `Count`, `Sum`, `Aggregate`, `GroupApply` and `Join` admit
    it also as an interruption with no items. `Select` has no refusal (edge input is outside its slice: `Nothing`).
    RG5's addition 1 says "An operator may instead refuse edge input with an error that names the cause." No sentence
    of RG5 says whether the refusal is a `Failed` outcome only or also an interruption with no items.
    The laws that pin each module's present answer (at `bae0dfe1c`): Where, `prop_whereRefusalFirst`
    (`WhereSelectLambdaProps.hs`; `(edgeInput, W.WhereReturned (Failed refusal), yes)` and
    `(edgeInput, W.WhereInterrupted [] refusal, no)`, the reader's nit 3); TumblingWindowLifetime,
    `prop_edgeRefusalGuards` (`TumblingWindowLifetimeProps.hs`; the `Failed` form only: no law puts an interruption
    with no items to `tumblingRefusal`); Count, Sum and Aggregate, `prop_emptyRefusalRepresentations`
    (`Round17Props.hs`; both forms `yes` on edge input, "Both no-output representations carry the same independent
    refusal"), and for Sum and Aggregate the `Failed` form also `prop_independentRefusal` (`Round13Props.hs`);
    GroupApply and Join, `prop_refusals` (`Round6Props.hs`; `GroupInterrupted [] refusal` and
    `JoinInterrupted [] refusal` `yes`, and the `Failed` forms `yes`); Select, `prop_intervalScopeGuard`
    (`SelectProps.hs`; edge input gives `Nothing`).
    Why it does not block: no run reaches it. The slice-one runner builds only a `…Returned (Accepted witness)`
    observation (`slice1-run-20261209/runner/src/Run/Operators.hs` 331, 399, 474, 587; `[withheld: record/RUN-DESIGN.md]` line 43: "the
    run never builds `Failed` or `Interrupted`"), and a fixed expectation has no error form (`gen_scenarios.py` 36-37).
    Until it is ruled, a verdict of the layer on an interruption with no items backs no DIFF, in any of the eight
    modules.
    What reopens it: before any runner version builds a `Failed` or an `Interrupted` observation, the mapping from the
    harness's recorded error (`[withheld: SCHEMA.md]`: status `exception`, with the events delivered before it) to an observation
    goes to the owner, with this entry, and he rules on the two forms then. Runner version 2 as planned (the owner's
    2026-12-09 ~12:51 item 4: a SNAPSHOT verdict beside FORM, over the same candidates) builds neither.

## The slice-one runner, version 2 (the tool)

`[withheld: record/slice1-run-v2-20261209/]`: SNAPSHOT (the run's verdict) beside FORM, its grid, and three new
controls (the owner's 2026-12-09 ~16:16 item 1). Its one planted review (Z1; plant caught; no real RED; the
completeness argument YES for each of the four reached operators) left no finding under the stop rule of item 1f
(`[withheld: record/work/review-slice1-runner-v2-20261209.RESULT.md]`). What its first runs showed of its reach
(`[withheld: record/work/slice1-run-v2-repeat-20261209.RESULT.md]`), recorded here as the tool's residue:

32. The grid's completeness rests on the argument in `[withheld: record/RUN-DESIGN.md]` (one rule sentence per operator, each answered
    YES by the review); the refinement control backs it by a run only in part. It adds one time inside each grid
    interval longer than one tick, so it cannot refine an interval of one tick; and it was REFUSED over the cap for 6 of
    the 24 reached scenarios (`Where/catalog-where`, `Where/new-edges`, `Join/new-edges`, `Join/new-edges-closed`,
    `Join/new-simultaneous`, `Join/new-simultaneous-closed`; 330 refined decisions), covering 18. TumblingWindowLifetime's
    paragraph and window boundaries are exercised by no verdict: both reached scenarios expect no output.
33. For `Join/new-simultaneous` and its `-closed` twin, four altered snapshots per combination (`snap-added-2`,
    `snap-added-4`, `snap-moved-4`, `snap-moved-5`; 96 lines) are REFUSED over the cap, so those two scenarios' SNAPSHOT
    PERMITTED is backed by their other altered snapshots, all NOT PERMITTED, and not by these. The re-cut control
    tests the runner (SNAPSHOT reads only snapshots by construction), not the layer; it applied to 9 scenarios by a split
    and 2 by a merge.
