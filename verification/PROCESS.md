> **TL;DR:** Nothing is called a bug, and no fix is called correct, by assertion. For each
> scenario, the expected output is derived from a written definition of the operator in Trill's
> temporal model, and confirmed by three model families: family Y, family Z and family U. It is then
> compared, by script, with what Trill produces in row mode and in columnar mode. This file is
> the whole method; a session can follow it without any other brief.

# Model-based verification of Trill operators

Owner: the owner. Set up 2026-11-22 from his brief, with his cross-family update of the same day
(that update replaced the brief's first panel rule; this file states only the current rule).

## 1. The rule

1. **Derived, measured and inferred claims are kept apart** in every file and report. Anything
   estimated says so.
2. **An expectation is established only when three families agree** (section 5). Two models of
   one family count as one family. Until then it is *provisional* and nothing is built on it.
   *(Superseded in part, noted 2026-11-27 23:10: practice is TWO-FAMILY, families Y and Z, with U1 as a fourth
   panellist whose derivation Step 5 also needs (section 4's "Current practice"; owner's rulings 2026-11-26 13:00
   and 2026-11-27 10:30). "Three families" here is history.)*
3. **No voting, no majority.** A disagreement is settled from the definition by cross-examination
   (section 5, Step 6), or marked AMBIGUOUS and taken to the owner.
   **SPLIT-HELD** (approved by the owner, 2026-11-22 17:15 PST, on three terms). In a definition
   confirmation round, a checker that still holds its side of a split the fold has recorded may
   answer SPLIT-HELD instead of OPEN, and the split is recorded rather than folded again. The terms:
   (a) the held side quotes its passage, and the quote is checked with `[withheld: tools/check_quotes.py]` and
   must be VERIFIED; (b) the split goes to the owner; (c) no expectation that depends on the split is
   fixed until he rules.
4. **Mechanical work is done by scripts, not judgement.** Only the comparison script decides
   whether outputs match.
5. **If a step cannot be done as written, stop and say why.** Never approximate it.

## 2. Independence

**Withheld from every model that writes a definition, checks one, writes the reference model, or
derives an output** (in any family):

- fork PR and issue titles and bodies, and anything else on GitHub about the fork;
- the `output` field of `docs/site/src/marbles/catalog.json`;
- `docs/site/DiagramTests/PageClaimTests.cs`;
- the prose of `docs/site/src/**/*.md`, and `README.md`'s fix list;
- the `KnownDifferences` and `KnownRowModeFallbacks` tables in
  `docs/site/DiagramTests/BothModesTests.cs`;
- code comments and test names that cite an issue number;
- every item in the handoff's "Withheld" list
  (`[withheld: record/trill-research/fixes2/notes/verification-handoff.md]`), including the notes under
  `[withheld: record/trill-research/]` and the upstream ledger's fork rows;
- **the implementation of any operator** (anything under `Sources/` other than the extracted XML
  doc comments).
- **Doc comment text that exists only in the fork** (`only_here` in the fork extract). It was
  written by the sessions that made the fixes under audit, so it may carry their conclusions.
  It is withheld by default; the owner may rule otherwise. The fork-only APIs it documents are
  defined from the upstream documentation of the equivalent operation.

The orchestrator may use PR and issue titles for triage only, and may read KnownDifferences only
after its own verdicts exist (to report agreement and disagreement).

Agents that write the harness, extraction tools or comparison script may read Trill's implementation
and public API. This is an exception to the implementation restriction above; all other withheld
items remain forbidden to them. These agents never derive an expected output.

## 3. Allowed sources for definitions

Each is kept as text with one marker line per page (`=== <name> p.<n> ===`), so a citation names
a page. `SOURCES.md` lists every file with its sha256 and how it was made
(`[withheld: tools/pdf_to_pages.py]`, `[withheld: tools/extract_xmldoc.py]`).

| short name | what |
|---|---|
| `QWG` | Trill Query Writing Guide (`docs/microsoft-guides-2018/TrillQueryWritingGuide.pdf`) |
| `INT` | Trill Internals (`docs/microsoft-guides-2018/TrillInternals.pdf`) |
| `ING` | Ingress (`docs/microsoft-guides-2018/Ingress.pdf`) |
| `BP`, `UDA`, `HA` | Best Practices, User-Defined Aggregates, High Availability PDFs |
| `TRILL14` | Chandramouli et al., *Trill: A High-Performance Incremental Query Processor for Diverse Analytics*, PVLDB 8(4), 2014 |
| `CEDR07` | Barga et al., *Consistent Streaming Through Time: A Vision for Event Stream Processing*, CIDR 2007 |
| `XML:<Name>` | XML doc comments on the public API at **upstream head** `b3d6b9b` (microsoft/Trill), one file per member name |

**No analogies in definitions** (the owner, 2026-11-23 12:31, item 10: "Do not put analogies into definitions, where a
panellist could take one for a source. Add that rule to PROCESS.md."). Documentation of another product, such as
Azure Stream Analytics, is never a source. When the owner asks for an analogy, it is recorded, with its quotes
checked by `[withheld: tools/check_quotes.py]`, in `[withheld: AUDIT.md]` (section "Analogies from Azure Stream Analytics") and
`[withheld: reviews/conventions/]` only. A definition may name a reading the owner proposed from an analogy, and a convention may
adopt it, but the definition states the reading by its rules and gives no analogy quote; it may point to `[withheld: AUDIT.md]`
for where the idea came from. A convention's basis that rests on an analogy or on measurements of Trill is recorded
in `[withheld: AUDIT.md]` and the owner's rulings file, not in the definition.

## 4. Roles and models

Every dispatch names its model and records it beside the result (`model-record.md`).

| step | who | family |
|---|---|---|
| definition draft (with a citation for every rule) | Y1 | Family Y |
| definition check, independently, against the allowed sources only | Z1; U1 | Family Z; family U |
| reference model, two independent implementations | Y1; Z1 | Family Y; family Z |
| blind derivation panel | Y1; Z1; Z2; U1 | three families |
| cross-examination of a disagreement | per `cross-exam-loop` | all |
| re-derivation before a NOT A DEFECT or FIX WRONG verdict | a family that did not produce the deciding derivation | |
| extraction, harness, comparison and tools | Y3 | (mechanical) |

**Current practice, TWO-FAMILY, with U1 as an owner-run third family (the owner, 2026-11-25 15:46 and ~15:55;
verbatim in `[withheld: record/RULING-20261125-1546-u1-106-names.md]` and `-1555-3c-harness-r2.md`).**
No agent calls U1 (since 2026-11-22). The table's U1 cells are read as follows: the definition check is
Z1 and Z2, independently, each with a plant; the blind panel is Y1, Z1 and Z2; AGREED needs
these two families (`[withheld: AUDIT.md]`, "TWO-FAMILY agreements"). The owner's F4 answer: "U1 is kept as a third family I run
interactively." The verifier builds a folder for a U1 read ([withheld: record/BRIEF.md], the inputs, a manifest of hashes, and a
one-paragraph prompt beside it, with the planted-read disclosure line), and the owner runs it by hand; the report comes back
as `[withheld: record/REPORT.md]` in that folder and is hashed and screened before it is read. For the ingress harness work it is offered
for planted confirmation reads only, and it is advisory: nothing waits on it ("Planted confirmations only
(Recommended)"). A U1 finding is one more reviewer's finding, checked against the sources like any other.
*(Superseded for the ingress blind panel, noted 2026-11-27 23:10: since the owner's ruling of 2026-11-26 13:00
(`[withheld: record/RULING-20261126-1300-u1-panel.md]`) U1 is a fourth panellist on the blind panel, run by the owner, and
Step 5 waits for its derivation: all four panellists and both models must agree. U1 is still advisory for
confirmation reads of tools and text. Since the ruling of 2026-11-27 10:30
(`[withheld: record/RULING-20261127-1030-strict-two-family.md]`) the two families a fix needs are families Y and Z, each
with a derivation on the current pin; no ruling stands in for a family.)*

Y2 never sits on the panel. If a family a step needs is capped or unavailable, that step
**pauses** until it is back; it never moves to a family already represented in the step.

**How each model is reached.** Y1 and Y3: the Agent tool, with `model` named.
Z1, Z2 and U1: only
through the shared reader launcher (`[withheld: record/another-session/launcher-v4/family-z_reader_v13.py]
READ_DIR MODEL`), each run a placed unit with a line from another session. A family Z or U1
reader has no network and reads only its bundle, so the bundle holds exactly what it may read.
*(Superseded, noted 2026-11-27 23:10: no line from another session is asked for any more. Readers run through the shared
wrapper `build-machine_run_v3.py --class reader`, other runs through `build-machine_run_v9.py`, and this session launches unit runs
itself (owner's ruling 2026-11-26 21:42, `[withheld: record/RULING-20261126-2142-unit-launches.md]`; the standing rule "Runs on
the build machine" of 2026-11-25). U1 is never launched by an agent: the owner runs it.)*
No capacity reading decides whether or how to run (the owner, 2026-11-22 11:28): dispatch the model
the step calls for; if it is refused for capacity or credit, say so once, keep the brief and the
files, and resume the same work on the same model when it answers again. Carry on meanwhile with
work that does not need that model.

## 5. The steps for one operator

Directory layout under `verification/`: `definitions/`, `[withheld: model/]`, `[withheld: scenarios/]`, `[withheld: derivations/]`,
`[withheld: expected/]`, `[withheld: actual/]`, `[withheld: results/]`, `[withheld: reviews/]`, `[withheld: harness/]`, `[withheld: tools/]`, `[withheld: issues/]`. Formats:
`[withheld: SCHEMA.md]`.

**Step 1. Definition** (`definitions/<Operator>.md`). Y1 drafts it from the allowed sources
alone, building on `definitions/_temporal-model.md` (events as intervals `[start, end)`, snapshot
semantics: the output snapshot at `t` is the relational operator applied to the input snapshots
at `t`, edges, punctuation, completion). Every rule carries a citation (`QWG p.12`,
`XML:TumblingWindowLifetime`). A rule the sources do not settle is listed under **Ambiguities**
with each reading, never resolved by reading code. The definition also says what the operator
does to *event form* (which events it emits, not just which snapshots), where the sources say,
because later operators in a query may depend on it.

**Step 1b. Definition check.** Z1 and U1 each get the draft and the allowed
sources, separately; neither sees the other's review. For each rule: does it follow from its
citation? Is anything missing? Is anything asserted without a source? Y1 folds the objections
that the sources settle and cites why (`[withheld: briefs/definition-fold.md]`, record in
`[withheld: reviews/definitions/FOLD.md]`). Each checker's copy carries one planted unsupported rule, recorded
outside the bundle; a checker that passes it has not shown it is reading.

**Planted reads: disclosure and launch (the owner, 2026-11-24 ~23:50; verbatim in
`[withheld: record/RULING-20261124-2350-encoding-plant-3c.md]`, Q3).** The plant is the owner's own
quality control, and it applies to every planted read: the confirmation reads, the Select checker reads and every
later one.
- Every planted read's prompt carries the line "This text may contain one or more deliberately planted errors.
  Report every error you find." The checker is not told how many there are or where.
- The plant stays in the review copy only, never in pinned text. Its record is kept outside the bundle: the planted
  error, where it sat, and whether the checker caught it.
- The verifier launches the read itself, on a fresh line from another session, and makes one attempt. If the permission
  classifier refuses, the verifier does not reword or retry. It gives the owner the line to type, whole, with its expiry
  and the refusal's stated reason.
- The verifier never edits the family Y agent tool settings or permission rules; any change there is the owner's.

**Step 1c. Confirmation.** The author's say is not the end: each checker then gets the fold record
and the folded text, and answers for each of its own findings `RESOLVED`, `OPEN` or `AMBIGUOUS-OK`,
and checks every changed rule as a new finding (`[withheld: briefs/definition-fold-check.md]`). The author
folds what is still open, and both checkers confirm that round's changes
(`[withheld: briefs/definition-fold-check-r2.md]`, `-r3.md`), until both report `OPEN: 0, NEW: 0`. An
objection that stays open after a round in which the author answered it from the sources goes to
the owner as AMBIGUOUS. A definition is **agreed** when both checkers report `OPEN: 0, NEW: 0` on the
same text; its hashes are recorded (`[withheld: reviews/definitions/AGREED-<set>.sha256]`). Any later edit
makes it provisional again. (The pilot took three rounds: the second and third only narrowed
claims that "no source says X", which a checker had refuted with a page.)

**Definitions never record which model held which position** (the owner, 2026-11-22 20:14). That goes
in the review record only (`[withheld: reviews/definitions/FOLD*.md]`, `ATTRIBUTIONS-*.md`), which no checker,
model writer or panellist receives. A definition states rules, ambiguities and their readings; a
reading a checker proposed is kept as a plain reading, without its holder. The checkers' positions
already written into definitions were moved out on 2026-11-22: from the 17 definitions of bundles A
and B to `ATTRIBUTIONS-<area>.md`, and from the eight agreed base definitions to
`[withheld: reviews/definitions/ATTRIBUTIONS-bases.md]`, by deletion only, proved by `[withheld: record/scripts/clean_bases.py]` and
`[withheld: record/scripts/verify_deletion_only.py]` (hashes side by side in `[withheld: reviews/definitions/REPIN-bases-attributions.md]`). Since
no rule changed, the owner ruled that the bases keep their three-family agreed status; they are
re-pinned in `AGREED-bases-clean.sha256`. This is the one exception to "any later edit makes it
provisional again".

**Step 2. Reference model** (`[withheld: model/<impl>/]`). Two implementations of the agreed definition, by
Y1 and by Z1, each seeing only the definition, `[withheld: SCHEMA.md]` and the model interface
(`[withheld: model/INTERFACE.md]`); neither sees the other's code or Trill's. Each is naive and obviously
correct; slow is fine. `[withheld: tools/model_diff.py]` runs both on every scenario and on generated streams
(`[withheld: tools/gen_streams.py]`). **They must agree** (snapshot-equal and event-form-equal) before either
is an oracle. A disagreement is resolved from the definition: the definition is clarified or the
wrong implementation fixed, citing the rule. It is never resolved by picking one.

**Step 3. Scenarios** (`[withheld: scenarios/<Operator>/<id>.json]`): inputs only. Sources: the catalogue
(`[withheld: tools/extract_catalog.py]` over `Operators.All`), PR reproductions extracted with every
statement of behaviour stripped, and new cases. Every operator gets edge cases: simultaneous
timestamps, empty input, empty windows, intervals touching at a boundary, a single event, and
punctuation only. A keyed operator also gets a many-key scenario and the hash-invariance check.

**Step 4. Blind panel.** For each documented scenario, Y1, Z1, Z2 and
U1 each work alone. Each gets ONLY the definitions the query needs and the scenario JSON, and
returns the output events, the snapshot at each time where anything changes, and a step-by-step
derivation (`[withheld: derivations/<Operator>/<id>.<model>.json]`). A panellist may get several scenarios of
one operator in one read; it never sees another panellist's answer or a model output. The
hand-written edge cases of Step 3 go to the panel too, except those too large to derive by hand
(such as a many-key stream), which the model alone covers once it is the oracle. A model that
agrees with the panel on more than the documented scenarios is a stronger oracle.

**Step 5. Fixing the expectation.** `[withheld: tools/fix_expectation.py]` writes
`[withheld: expected/fixed/<Operator>/<id>.json]` only when the derivations of all four panellists (so all
three families) and both model implementations are snapshot-equal, and the scenario is settled
(Step 5b). Anything else is a disagreement. *(Noted 2026-11-27 23:10: "all four panellists" stands (ruling
2026-11-26 13:00); "so all three families" is history: the families a fix needs are families Y and Z (ruling
2026-11-27 10:30); the tool in use for ingress is `[withheld: tools/fix_expectation_ingress_v4.py]`.)*

**Step 5a. The models as oracle.** Once both models agree with the panel across an operator's
documented scenarios, they are that operator's oracle for scenarios the panel does not derive
(generated streams, and hand-written cases too large to derive by hand). For such a scenario the two
models' output, when they agree and the scenario is settled, is recorded as a **model expectation**
(`[withheld: expected/model/]`), and a comparison against it is reported as a model-oracle result. It is not a
fixed expectation: a mismatch against it becomes a candidate defect only after the scenario goes
to the panel and Step 5 fixes its expectation. A scenario too large for the panel stays a
model-oracle result; to take it further, write a scenario small enough for the panel that
reproduces the mismatch.

**Step 5b. Reading sensitivity.** Agreement is not evidence when it rests on a point the definition
leaves open: four panellists that happen to pick the same reading of an ambiguity agree by
coincidence. So `[withheld: tools/reading_sensitivity.py]` runs both models on each scenario under every
reading of every ambiguity switch they declare (`READINGS`, `[withheld: model/INTERFACE.md]`). A scenario is
**settled** only when the output is the same under every reading; only then may Step 5 fix it.
Otherwise it is **reading-dependent**: its expectation is recorded per reading
(`[withheld: record/expected/readings/<Operator>/<id>.<switch>=<reading>.json]`), never as one fixed expectation, and
Trill's output is reported as "matches reading X" or "matches no listed reading". The question of
which reading is right goes to the owner as a definition question, not as a bug. A panellist's
disagreement fully explained by its stated choice of a listed reading is recorded as such and
needs no cross-examination.

**Step 5c. Conventions.** Where no source settles a reading-dependent point, the owner may decide it. His
decision is recorded in the definition as a **convention** (`## Conventions (decided by the owner)`: the
rule, "Decided by the owner" with the date, why no source settles it, what supports it, and the readings set
aside, kept so a later source can reopen them), and goes through the checkers' confirmation round (Step
1c) like any other change. A scenario that becomes settled only because of a convention may then be fixed
under the convention's reading; its expectation is labelled `basis: convention <file> C<n>`, and a
comparison against it is a **consistency check**: it shows Trill agrees with the convention, not that
Trill is correct. **CONVENTION-MISMATCH** (the owner, 2026-11-23 10:12, for every convention, earlier ones
included): if upstream and fork master both differ from a convention, in every mode, consistently across
that operator's scenarios, it is reported as CONVENTION-MISMATCH and brought to the owner, and no DEFECT, FIX
WRONG or NOT A DEFECT verdict that rests on that convention is issued until he rules again. A convention
with an external anchor (such as SQL's `PERCENTILE_CONT` for `PercentileContinuous.md` C1) quotes it, and
each quote is checked by `[withheld: tools/check_quotes.py]` and marked VERIFIED.

**"against CONVENTION": the standing rule** (the owner, 2026-12-03 ~20:06 and ~20:25; his words in
`[withheld: record/RULING-20261203-2006-convention-scope-reporting.md]` and
`[withheld: record/RULING-20261203-2025-convention-rules-listing.md]`). An engine result that differs from any rule labelled
CONVENTION is reported "against CONVENTION" and comes to the owner before it is counted as a defect. No DEFECT, FIX WRONG
or NOT A DEFECT verdict rests on that rule until he rules. This is the general rule. CONVENTION-MISMATCH, above, is kept
as the name of its strongest case. Each report names the engines and modes that differ from the convention, and says
which of these patterns it shows, or that it shows neither:

- **one engine or one mode only.** This points at the engine.
- **upstream and fork master both, in every mode, consistently across the operator's scenarios.** This is
  CONVENTION-MISMATCH, and it points at the convention.

This does not relax the 11-23 rule: nothing it held back is released.

**The conventions this covers: 38** (pin k's definitions, 2026-12-03). Every one has an entry in its definition's
`## Conventions` section. Where its wording lives elsewhere, the entry points there and gives the date it was ruled.
Every convention belongs to a definition. C1 to C3 of the model belong to `_temporal-model.md`, which is not a single
operator's definition. In the table, A, MA and R labels are points of the named definition, F labels are its input
forms, and "reading (c)" and "reading K0eE" are listed readings of a point. Each definition gives the full wording.

| # | definition | Conventions-section entry | what it decides | `RULINGS.md` |
|---|---|---|---|---|
| 1 | `_temporal-model.md` | C1 | an end edge is matched by a value-equal payload | none |
| 2 | `_temporal-model.md` | C2 | duplicates are kept (MA1) | RG1 |
| 3 | `_temporal-model.md` | C3 | an end edge ends exactly one event (MA2) | RG2 |
| 4 | `Sum.md` | C3 | a non-empty all-null snapshot outputs zero, every type, any history (A5) | RG28 |
| 5 | `Sum.md` | Convention RG29, part 2 | integer types: the exact sum where it is representable (A3 part 2) | RG29, RG30, RG34, RG35 |
| 6 | `Average.md` | Convention RG33 | the quotient: only rounding in the result type; reading (c) set aside for 45 overloads (A3 only) | RG33, RG34 |
| 7 | `Average.md` | Convention RG29, part 2 | integer accumulators: the summed value is the exact sum where it is representable; the count likewise (A4 part 2) | RG29, RG30, RG34, RG35 |
| 8 | `Ingress.md` | Convention RG10 | a segment's elements in increasing index order (A8) | RG10 |
| 9 | `Ingress.md` | Convention RG11 | F2: supplied control items that advance time are delivered once, as themselves (A9, A10) | RG11 |
| 10 | `Ingress.md` | Convention RG14 | an atemporal payload becomes one start edge (A1) | RG14 |
| 11 | `Ingress.md` | Convention RG17 | RG11's rule holds for F6 too (A13) | RG17 |
| 12 | `Ingress.md` | Convention RG19 | a low watermark is delivered after every data event with an earlier sync time (R11) | RG19 |
| 13 | `Ingress.md` | Convention RG20 | F2, F5: no control item other than completion's and those supplied (A4) | RG20 |
| 14 | `Ingress.md` | Convention RG21 | delivered low watermarks do not decrease (R11) | RG21 |
| 15 | `TimelinePolicy.md` | Convention RG12 | F4 under `WallClock` emits only completion's punctuation (A7) | RG12 |
| 16 | `TimelinePolicy.md` | Convention RG15 | a `Sequence` counter starts at 0 and rises by 1 (A1) | RG15 |
| 17 | `FlushPolicy.md` | Convention RG13 | the control item that causes a flush is delivered by that flush (A4) | RG13 |
| 18 | `OnCompletedPolicy.md` | Convention RG18 | completion's control items on a partitioned stream are at `InfinitySyncTime` (A1, in part) | RG18 |
| 19 | `OnCompletedPolicy.md` | Convention RG22 | `EndOfStream`, partitioned: time at infinity for every partition that has appeared (A1) | RG22 |
| 20 | `TumblingWindowLifetime.md` | C1 | the output start is the least boundary `>= s` (A1) | none |
| 21 | `TumblingWindowLifetime.md` | Convention RG3 | where the tumbling windows lie (A3) | RG3 |
| 22 | `TumblingWindowLifetime.md` | Convention RG4 | an output's lifetime does not depend on the input's end (A2) | RG4 |
| 23 | `HoppingWindowLifetime.md` | C2 | the least reporting time `>= s` (A2) | none |
| 24 | `HoppingWindowLifetime.md` | C3 | Tumbling(size, offset) gives the output of Hopping(size, size, offset) | none |
| 25 | `Max.md` | C1 | ties: the expectation is the set of tied payloads | none |
| 26 | `Min.md` | C1 | ties: the expectation is the set of tied payloads | none |
| 27 | `PercentileContinuous.md` | C1 | the value: linear interpolation (A1) | none |
| 28 | `PercentileContinuous.md` | C2 | `percentile` is a fraction from 0 to 1 (A2) | none |
| 29 | `PercentileContinuous.md` | C3 | the arithmetic: the exact value within a stated tolerance (A6) | none |
| 30 | `PercentileDiscrete.md` | C1 | the value (A1) | none |
| 31 | `PercentileDiscrete.md` | C2 | `percentile` is a fraction from 0 to 1 (A2) | none |
| 32 | `PercentileDiscrete.md` | C3 | the arithmetic of C1's comparison | none |
| 33 | `Pivot.md` | C1 | the group key is copied into the output payload (A3) | none |
| 34 | `SessionTimeoutWindow.md` | C1 | the closing time and "within" (A2, A3) | none |
| 35 | `SessionTimeoutWindow.md` | C2 | a non-zero `maxDuration`: reading K0eE (A4) | none |
| 36 | `TopK.md` | C4 | the top, the ranks, equal values and too few candidates (A1, A3, A4) | none |
| 37 | `Union.md` | Convention RG37 | every event of both inputs passes, and counts add (A1) | RG37 |
| 38 | `FlushPolicy.md` | Convention RG38 | array forms use the default flush policy of their kind of stream; for F2 and F5 this is ruled but not yet checked (A1); extended to F7, FlushOnPunctuation, "added by ruling of 2026-12-04", ruled but not checked (pointer also in `Ingress.md` Conventions) | RG38 |
| 39 | `Cache.md` | Convention RG42 | each physical event passes through `Cache` in the form it arrived in; the start-edge and end-edge parts ruled but not checked (A2) | RG42 |
| 40 | `Cache.md` | RG41, item 1 (conditional) | NOT A CONVENTION (2026-12-04 ~11:24): both of pin m's checkers confirmed that a cache is an operator in RG5's sense, so item 1 is DERIVED and is not counted (was: RG5 applies to `Cache` as to every operator; a CONVENTION unless both confirmed) | RG41 |

How the count was made, and how to redo it:
- Two scripts were written separately and agree on these 38: `[withheld: record/scripts/inventory_conventions_20261203.py]` and `[withheld: record/work/conventions-pink-20261204.py]` (pin j's table plus rows 37 and 38).
- The Conventions sections hold 40 entries. RG14 has two entries in `Ingress.md` (a sentence and a bullet). RG16's entry records its withdrawal (2026-11-27).
- RG36 is labelled CONVENTION but is PENDING: it is in force only from the merge commit the owner names, so it is not counted yet.
- RG26, RG32 and RG33 are superseded in part. Each part still in force is counted under its own entry, and each
  superseded part only under the entry that replaced it.
- A new convention is added to this table in the same change that adds it to a definition.
- **Addendum, 2026-12-04 11:16 (after pin l; for pin m).** Rows 38 (widened to F7), 39 and 40 were added in a
  commit after the ones that added them to the definitions (ba73ea20c, 6c1a09fad, 66a1dc0f8), against the
  rule just above; the gap was one to three commits, and no run read the table between. The count of 38 above is pin
  k's and stands until pin m: at pin m it is 39 (row 40 is DERIVED and not counted: both checkers confirmed). The two scripts above have not
  been re-run on these rows; they are re-run when pin m is made, and the count above is restated then.
- **Addendum, 2026-12-04 ~14:12 (the owner ~14:09, item 1; RG36).** The line "RG36 ... in force only from the merge
  commit the owner names" is superseded: there is no merge commit. Fork PR #205 reached fork master by a fast-forward
  of two commits. RG36 is in force at every fork commit that contains a9423fc ("feat!: order strings ordinally by
  default", parent 2d897d5), and it reached master with 54e5158 (parent a9423fc) on 2026-12-04, as the owner named it
  at ~14:09 (parents confirmed on git by this session). **RG36 is not in force at 1eef503** (1eef503 does not contain
  a9423fc), so no finish-line result is checked against it, and it is not counted in the count of conventions in force
  at the finish-line commit. It enters the definitions' text with the fold of 2026-12-04 ~14:05 (pin n). The extension
  of RG20 to F7 (owner's ruling A, ~13:56) widens an existing row and adds none.

**Step 6. Disagreement.** No voting. Run `cross-exam-loop`, with the dissenting model defending
its derivation from the definition. If the definition settles it, the losing derivations are kept
with the ruling, and the definition gets a clarifying sentence and citation if one was missing
(which re-opens Step 1b for that sentence). If it does not settle, the scenario is **AMBIGUOUS**:
record which reading each answer takes, and take it to the owner as a definition question.

**Step 7. Harness** (`[withheld: harness/]`, run by `[withheld: tools/run_harness.py]`). Builds Trill at one commit with
the harness, and runs every scenario in row mode (`ForceRowBasedExecution = true`) and columnar mode
(`ForceRowBasedExecution = false`, `DontFallBackToRowBasedExecution = true`), each under a
`ConfigModifier`, with `Config.RowModeReporter` collecting every fallback report. Catalogue
scenarios also run through `Operators.Run(entry, inputs, rowMode)` and must give the same events
as the harness's own run of them (a self-check). Comparers and hash functions are injected only
through the public parameters (`KeyEqualityComparer`, `PayloadEqualityComparer`,
`EqualityComparerExpression`), and each hash variant runs in a fresh process, because comparers
and generated code are cached per type. A columnar run that falls back to row mode without a
report is a finding in itself. Results: `[withheld: actual/<commit7>/]...` ([withheld: SCHEMA.md]).

**Step 8. Comparison** (`[withheld: tools/compare.py]`, no judgement): the verdict is **snapshot
equivalence**, the same multiset of (key, payload) at every time `t`. Event form without
coalescing is informational when snapshots are equal. Punctuation and ordering differences are
reported separately. The first diverging time point is recorded for every DIFF.

`/verify-operator <Operator>` runs steps 1 to 8 for one operator, pausing where a step waits on a
model or a placed unit, and prints the verdict table (`[withheld: tools/verdict_table.py]`).

## 6. Verdict rules

- A verdict that says Trill is right or wrong rests only on a fixed expectation (Step 5).
- **Kinds of result.** A comparison against a convention-fixed expectation is a consistency check (Step
  5c). A mismatch against a fixed expectation, in any mode, is a **candidate defect** until a fresh
  re-derivation of the scenario, by a model from a family that did not produce the deciding
  derivation (as in the rule below for NOT A DEFECT and FIX WRONG verdicts), agrees with the
  expectation and the owner has seen the result. A behaviour the definition leaves open (an
  AMBIGUITY) is measured and reported, and no verdict rests on it.
- **Restrictions a definition carries bind verdicts.** For example, `Join.md` R15: no Part B verdict
  rests on a null-key expectation alone.
- **Before a NOT A DEFECT or FIX WRONG verdict goes into any report,** a model from a family that
  did not produce the deciding derivation re-derives that scenario from scratch. The scenario
  stays provisional until it agrees.
- Per-PR verdicts and their classes are defined in `[withheld: AUDIT.md]`.
- **Quoted sources are checked (the owner, 2026-11-22).** Every claim that a source settles a question carries the
  verbatim passage and its location (file and page, or `XML:<Name>`). `[withheld: tools/extract_quotes.py]` copies the quotes
  out of a report and `[withheld: tools/check_quotes.py]` checks each against the source file, marking it VERIFIED or NOT
  FOUND. An answer resting on a NOT FOUND quote counts as "sources silent". The pairing of quote and cite is a
  heuristic, so a NOT FOUND is read against the report before it is charged to the panellist.
- **Every checking-tool run has two controls (the owner, 2026-11-23 22:10, item 6).** Verbatim: "every run of a checking
  tool (mutation check, quote check, comparison, matcher) starts with a control that must pass and a control that
  must fail, and a run without both is void."
  - A **must-pass control** is a known-good input that the tool must accept, such as an equal pair or the unmutated
    copy.
  - A **must-fail control** is a planted bad input that the tool must reject or report, such as a planted
    difference, a planted deletion, a planted wrong quote, or, for the mutation check, a mutation of a guard that no
    test covers, which must read "survived".
  - Both controls run in the same run as the result, and the run's log or record shows both outcomes. A unit test
    of the tool run at another time does not count.
  - A result from a run without both is void: no verdict or claim rests on it until a run with both reproduces it.
  - The inventory of tools whose results since 22 Nov rest on runs without both controls is
    `[withheld: record/reviews/controls-inventory-2210.md]`, summarised in `[withheld: AUDIT.md]`.
- **No difference without a backing rule (the owner, 2026-12-02 ~10:59, item 1; confirmed ~12:29).** Verbatim: "a check
  may report DIFF only if a definition rule or an RG entry backs it. Every check in the comparator carries the id of
  the rule that backs it, and a review of the tool confirms each one." A check with no backing rule reports
  information only, never DIFF. The clock checks stay CLOCK-FINDING only, never DIFF; a `controlClockCount` finding
  from the one-per-interval cap is labelled as resting on `TimelinePolicy.md` A5 until A5 is ruled. Records:
  `[withheld: record/RULING-20261202-1059-comparator-a4-unit2b.md]`,
  `[withheld: record/RULING-20261202-1229-a1-a4-comparator.md]`.
- **The ingress verdict rule (the owner, 2026-11-25 ~15:55, harness design Q1).** Verbatim from its record: "Control yes,
  form no (Recommended)". "In ingress scenarios only, the control channel decides: a required item missing, or a
  forbidden item present, is a DIFF. Event form stays informational." The checks that apply it, `requiredControl` and
  `forbiddenControl`, are backed by `Ingress.md` R13 (owner, 2026-12-02 ~12:29: "cite Ingress R13 as the backing rule.
  Q1 stays in PROCESS.md as the verdict rule. No RG20.").
- **A difference against a convention** that no source states (for example `Ingress.md` A4 reading (a), once pinned)
  is reported as "against CONVENTION" and comes to the owner before it is counted as a defect (the owner, 2026-12-02 ~12:29).

## 7. Calibration log

`model-record.md`: for each model, the number of panel and check rounds it took part in, the
number of times it was the dissenter, and the number of times its dissent was upheld. Measured
counts only, updated by `[withheld: tools/model_record.py]` from the derivation and ruling files.

## 8. For an operator not yet documented (fixed order)

1. Draft, check and confirm the definition from allowed sources (Steps 1, 1b and 1c).
2. Reference model (Step 2).
3. Scenarios: the cases the page will illustrate, plus the edge cases of Step 3.
4. Run the blind panel, check reading sensitivity, resolve disagreements and fix eligible
   expectations (Steps 4 to 6, with 5b and 5c). Use the models as oracle on generated streams
   only once they qualify (Step 5a).
5. Harness in both modes at fork master and at upstream head; comparison.
6. Only then write the page and generate its diagrams. A diagram is published only for a scenario
   whose output matches its fixed expectation. The page states the definition used.
7. A mismatch becomes a draft issue (`[withheld: issues/]`) only when its expectation is fixed. The draft
   carries the definition, the derivation, both modes' outputs and the first diverging time
   point. An AMBIGUOUS mismatch goes to the owner as a definition question, not as a bug.
8. Any fix must pass that scenario and the whole corpus regression run before merge, and the
   scenario joins the corpus for good.

## 9. Machine and posting rules

- Every `dotnet` run, and every family Z or U1 read, is a placed unit with a line from another
  session (mail it with the `fleet-mail` skill). *(Superseded, noted 2026-11-27 23:10: see section 4's note;
  runs go through the shared wrapper, with no line from another session.)* One `dotnet` unit on the build machine at a time,
  fleet-wide. Build servers off (`-nodeReuse:false -p:UseSharedCompilation=false`,
  `MSBUILDDISABLENODEREUSE=1`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`); never `dotnet build-server
  shutdown`. A wall-clock limit on every run. Output and worktrees on `/data`, never `/tmp`.
- Nothing goes to microsoft/Trill. No push, PR, issue or comment without the owner's word; issues are
  drafted under `[withheld: issues/]`. `verification/` reaches the fork only after the final-state review, the
  secrets scan and the owner's approval.
- Trill's engine code is not changed by this work.

## Process record, 2026-12-04 ~15:38: a model runner used before its review (owner's ruling ~15:34, item 3)

The owner's words, verbatim: `[withheld: record/RULING-20261204-1534-wboth-same-runner-slip-model-checks.md]`
item 3.

**What happened.** `[withheld: model/common/run_model_v2.py]` refuses form F7 (`eventArray`), because its ingress check is
`[withheld: tools/validate_scenario_v2]`'s. The orchestrator wrote `[withheld: model/common/run_model_v3.py]` (made by
`[withheld: record/scripts/make_run_model_v3_20261204.py]`: v2 with the check taken from
`[withheld: tools/validate_scenario_v3]`) and used it twice before its planted review:

| run | when | runner | model | output |
|---|---|---|---|---|
| Z1's model over the 42 F7 scenarios | 15:32 (output folder 15:32:25) | run_model_v3 as first written | `[withheld: model/z1/ops.py]`, repair 7 (installed 15:19, uncommitted, its cross review pending) | `[withheld: record/work/f7-models-z1-r7-20261204]` |
| Y1's model over the 42 F7 scenarios | 15:34 (output folder 15:34:15) | the same | `[withheld: model/y1/ops.py]`, repair 7b (uncommitted, its delta read pending) | `[withheld: record/work/f7-models-y1-r7b-20261204]` |

**Rule broken:** one planted review per tool version, by another family, before its first use (the session's
standing review rule; global instructions "Runs on the build machine", item 6: "Any tool that gates a result ... gets one review
per version, by another model, before its first use"). The runner's review (`review-run-model-v3-20261204`) came
back after both runs; it caught its plant and found one real fault that is folded: a Cache placement check missing for
scenarios with no ingress input, which no F7 scenario is. Its fix has its own review.

**State of the inputs when each ran.**
- Pin o existed: `AGREED-ingress-20261204o-2fam.sha256`, committed 93c98c61c at 15:06:53.
- Both models were written from pin o's text: Z1's repair-7 read refused unless every bundled definition matched pin
  o (`[withheld: record/scripts/prep_model_ingress_z1_repair7_20261204.py]`); Y1's brief named pin o. Neither
  model had passed its cross review when it ran.
- The generator's review was back and clean for the generator's code before the first run: report 15:31:22, RESULT
  15:31:48 (`[withheld: record/work/review-gen-f7-20261204.RESULT.md]`; plant caught; no finding against the code;
  the table's findings were folded into the table, not the scenarios). So the 42 scenarios were reviewed inputs.

**Who has seen the outputs.** Only the orchestrator. They were compared in this session
(`[withheld: record/scripts/diff_control_items_20261204.py]`; `controlled_compare_v3` into
`[withheld: record/work/controlled-compare-repair7b-20261204/]`), and a one-line summary went to the owner
("the two models agree on events and required items; allowed items differ only in redundant timed entries"). No
author, reviewer or panel member has been given them, and none will be.

**What follows.** Both output sets are provisional and are not used. After the runner's review and its fix review are
clean, with the generator's review clean and pin o in force, the 42 are run again for each model with the reviewed
runner; the two sets are compared by hash and the result reported to the owner. Only the second run is used.

## Process record, 2026-12-05 (~05:20 PST): two small slips by agents, both read-only

- **Containment, model author.** The Y1 model's author (repair 8, Cache.A1; brief
  `[withheld: record/briefs/model-y1-ingress-20261205-repair8.md]`, whose read list excludes everything under
  `[withheld: record]` but its own files) ran a bare `ls` of `[withheld: record/work/]` to pick a free name
  for a probe script, and saw about 60 file names, no contents. It reported this itself. No file was opened; the
  repair rests on `Cache.md` R3 and A1 as quoted in its brief, and its planted review by Z1 caught the plant.
  Future model-author briefs name a free path for any helper script, so no listing is needed.
- **Shell rule, tool author.** The block runner's author (Y2) used one inline `python3 -I -c` to read the 78f9aca
  run's summary fields, against the brief's shell rule. It only read the file, reported it, and used none in v2 or v3.

*(Not reviewed for readability.)*
