# Rounds of the formal layer

Each module is the blind author's text, extracted verbatim from its report by
`[withheld: record/scripts/extract_haskell_blocks_20261202.py]` (manifest of sha256 beside each extraction). No
one else edits a module. At most five compile rounds per module; then the owner.

## Slice one, batch 1 (the model core), round 1, 2026-12-02

- Author: Z1, blind; read `[withheld: record/reads/formal-s1b1-r1-20261202-z1]`; brief
  `[withheld: briefs/formal-slice1-b1-core-20261202-z1.md]`; input: `_temporal-model.md` and `RULINGS.md` at 7494ea650
  (pin f's text) and the admitted sources only.
- REPORT sha256 `116cfb5a3ebfc5444f0da7bc8356cfcbb9dd1a5af7063cef2042e44e0ca61465`; extraction
  `[withheld: record/work/formal-s1b1-r1-extract/MANIFEST.sha256]` (6 files).
- Compile (`cabal build all`, GHC 9.10.3, `-Wall -Werror`): **passed in round 1**, library and test suite
  (scope tv-hs-build-s1b1-r1, 26.6 s).
- Properties (`cabal test all`): **41 of 41 passed** (QuickCheck, 100 cases each; scope tv-hs-test-s1b1-r1). The
  author wrote both the modules and the laws, so this shows self-consistency only; the planted checks (Y1, Z2)
  and a mutation pass in a scratch copy come next.
- Left out by the author (internal state no output distinguishes): M15, RG8, RG9, M19 and M30's internal layout.
  Open points carried as parameters: MA4-MA8, M22(a), M21/MC3 empty input, RG5's two permitted outcomes.

## Slice one, batch 1, checks and round 2, 2026-12-02

- Checks: Y1 and Z2, planted (both plants caught); record `[withheld: record/work/formal-s1b1-check-20261202.RESULT.md]`.
  Findings to the author verbatim, plants, checker names and one held reading removed
  (`[withheld: record/work/formal-s1b1-feedback-r2b-20261202.md]`; owner 16:24).
- Author round 2: Z1, blind; read `[withheld: record/reads/formal-s1b1-r2-20261202-z1]`; brief
  `[withheld: briefs/formal-slice1-b1-core-r2-20261202-z1.md]`. REPORT sha256
  `ec562b6f5ca037f3ae160607d2bc18d2225e446f5831bf0c49904a5f0516584d`; extraction
  `[withheld: record/work/formal-s1b1-r2-extract/MANIFEST.sha256]` (7 files; new module
  `test/Trill/Formal/BoundaryProps.hs`). Answers: 20 ACCEPT; 4 DISAGREE (16, 22, 23, 24, all on nits), to the owner.
- Not the author's: `trill-formal.cabal` gained `Trill.Formal.BoundaryProps` in the test suite's other-modules (the
  coordinator; the cabal file is not a module).
- Compile (scope tv-formal-r2-build, 8G): library passed; **test suite failed**, compile round 1 of 5 for
  `test/Trill/Formal/CoreProps.hs` (two `-Wtype-defaults` errors at line 347). Log
  `[withheld: record/work/formal-s1b1-r2-build-20261202.log]`; verbatim to the author in round 3. No property run.

## Slice one, batch 1, round 3, 2026-12-02

- Author: Z1, blind; read `[withheld: record/reads/formal-s1b1-r3-20261202-z1]`; brief
  `[withheld: briefs/formal-slice1-b1-core-r3-20261202-z1.md]`: the compiler output, and the owner's punctuation-order ruling
  (16:32, reading (a); excerpt `[withheld: record/work/owner-ruling-punct-order-excerpt-20261202.md]`), lifting round 2's item 2.
- REPORT sha256 `68c72f8e3a226d517345fd53952f82078943283091f6e5193af737df9ab8fc22`; extraction
  `[withheld: record/work/formal-s1b1-r3-extract/MANIFEST.sha256]` (7 files). The punctuation rule is cited as "owner's ruling 2026-12-02
  16:32, reading (a)" in all three library modules and in new laws.
- The owner, 17:42 (`[withheld: record/RULING-20261202-1742-punct-order-answers.md]`, Q4): the four DISAGREEs (16, 22, 23, 24) are
  closed as the author answered. From the next check round, the checkers receive the author's report with the
  modules, including its lists of what it left out and why.
- Compile (scope tv-formal-r3-build, 8G): library and CoreProps passed (CoreProps' round 1 errors fixed); **test
  suite failed**: compile round 1 of 5 for `ContractsProps.hs` (name shadowing, line 32) and `BoundaryProps.hs` (type
  defaults 275, 282; name shadowing 311). Log `[withheld: record/work/formal-s1b1-r3-build-20261202.log]`. No property run.

## Slice one, batch 1, round 4, 2026-12-02

- Author: Z1, blind; read `[withheld: record/reads/formal-s1b1-r4-20261202-z1]`; brief
  `[withheld: briefs/formal-slice1-b1-core-r4-20261202-z1.md]`: the compiler output, verbatim, and the owner's closing of the
  four DISAGREEs.
- REPORT sha256 `1771ac4aab38aaf6a53377926638f6dba25c5214b6d23b9daa3b5a4df3ab2e74`; extraction
  `[withheld: record/work/formal-s1b1-r4-extract/MANIFEST.sha256]` (7 files; only ContractsProps and BoundaryProps changed).
- Compile (scope tv-formal-r4-build, 8G): **passed**, library and test suite (compile round 2 for ContractsProps and
  BoundaryProps).
- Properties (scope tv-formal-r4-test, 12G): **56 of 56 passed**, none failed or gave up (QuickCheck, 100 cases each;
  log `[withheld: record/work/formal-s1b1-r4-test-20261202.log]`). Self-consistency only: the author wrote modules and laws. Next: a
  planted delta check of rounds 2-4 by two checkers, given the author's report with the modules (owner 17:42), and a
  mutation pass in a scratch copy.

## Slice one, batch 1, check 2 and round 5, 2026-12-02

- Check 2 (planted, Y1 and Z2, given the author's round 4 report): both plants caught, no real RED; record
  `[withheld: record/work/formal-s1b1-check2-20261202.RESULT.md]`. Findings to the author verbatim
  (`[withheld: record/work/formal-s1b1-feedback-r5b-20261202.md]`, 7 rows); one reading (M20's gate on output punctuations) to the owner:
  ruled ~18:15, a bound derived from RG23 (`[withheld: record/RULING-20261202-1815-pinh-rg21-consequences-m20.md]` Q3), to reach the
  author once both checkers confirm the step.
- Author round 5: Z1, blind; brief `[withheld: briefs/formal-slice1-b1-core-r5-20261202-z1.md]`; REPORT sha256
  `eb6851c634e4bb43d00bf6e44c21880c85ee1bf7e17321dfa275aac915d6dc92`; extraction `[withheld: record/work/formal-s1b1-r5-extract]` (10 files;
  new `src/Trill/Formal/Progress.hs`, `test/Trill/Formal/GuardProps.hs`, `test/Trill/Formal/ProgressProps.hs`). 7 of 7
  ACCEPT.
- Not the author's: `trill-formal.cabal` lists the three new modules.
- Compile (tv-formal-r5-build, 8G): passed first time. Properties (tv-formal-r5-test, 12G): **68 of 68 passed**, none
  failed or gave up (log `[withheld: record/work/formal-s1b1-r5-test-20261202.log]`). Self-consistency only.

## Slice one, batch 1, mutation run and round 6 (pin h), 2026-12-02

- Mutation run at round 5 (driver `[withheld: record/scripts/formal_mutate_v2_20261202.py]`, reviewed): 118/128 KILLED, 10 SURVIVED twice;
  record `[withheld: record/work/formal-mutate-s1b1-r5-20261202.RESULT.md]`. Survivors to the author as findings.
- Pin h recorded (aeb9e8a09): RG23 records the punctuation-order ruling and the bound on output punctuations per
  partition (owner 18:59 Q1: M20's gate is a sufficient condition only).
- Author round 6: Z1, blind, definitions at pin h; brief `[withheld: briefs/formal-slice1-b1-core-r6-20261202-z1.md]`; REPORT
  sha256 `92f73c4278d4ca08e859b84a93842f697925da57dcbe9c60555935b10323023a`; extraction `[withheld: record/work/formal-s1b1-r6-extract]`
  (12 files; new `src/Trill/Formal/Punctuation.hs`, `test/Trill/Formal/PunctuationProps.hs`). Mutation findings: 7
  ACCEPT, 3 DISAGREE (2, 3, 10: the mutated branches unreachable for WellFormed witnesses), to the owner.
- Not the author's: `trill-formal.cabal` lists the two new modules.
- Compile (tv-formal-r6-build): passed first time. Properties (tv-formal-r6-test): **84 of 84 passed**, none failed or
  gave up (log `[withheld: record/work/formal-s1b1-r6-test-20261202.log]`). Self-consistency only.

## Slice one, batch 1, rounds 7 and 8 (the three equivalent mutants), 2026-12-02

- Mutation run at round 6: 134/137 killed; the 3 survivors are the author's 3 DISAGREEs
  (`[withheld: record/work/formal-mutate-s1b1-r6-20261202.RESULT.md]`). The owner, ~19:45
  (`[withheld: record/RULING-20261202-1945-formal-equivalent-mutants.md]`): equivalent mutants, subject to both checkers confirming
  the unreachability argument in batch 1's closing check; the invariant as a property; a comment on each branch; the
  property shown to have teeth; no type restructuring.
- Round 7 (REPORT `9aca76ad26e0e285c313b8c3be4e31907e462807e40340942402a4625dbe5c4e`): `prop_wellFormedLookupsTotal`
  (registered "M1/M8/M9/M21/RG6 WellFormed lookup totality") and the three comments. Test suite did not compile
  (CoreProps.hs:59 unused-matches; compile round 1). Log `[withheld: record/work/formal-s1b1-r7-build-20261202.log]`.
- Round 8 (REPORT `e6fc1ab84cb534988065c5a570608b15cc8cf01545769541d8d7906d0c54ed92`): CoreProps fixed (compile round
  2), nothing else changed. Compile passed; **85 of 85 properties passed** (log `[withheld: record/work/formal-s1b1-r8-test-20261202.log]`).
- Mutation at round 8: 134/137; the owner's item 2 shown (mutant 8ba6ca5624 killed by the totality property first):
  `[withheld: record/work/formal-mutate-s1b1-r8-20261202.RESULT.md]`.

## Slice one, batch 1, closing check and round 9, 2026-12-02

- Closing planted check (Y1, Z2): both plants caught; **both confirm the three branches unreachable**: recorded as
  equivalent mutants (owner ~19:45). One checker's 7 real findings to the author (`[withheld: record/work/formal-s1b1-feedback-r9-20261202.md]`);
  record `[withheld: record/work/formal-s1b1-check3-20261202.RESULT.md]`.
- Round 9 (REPORT `3540651161aa9ea4afba9e9562ffab9be17b6e0ec45f1743841423100c6dba32`): 7 of 7 ACCEPT (encoding verdict
  for interval failures; A6's open case a parameter; totality probes widened; M20 citation; numeric ceiling removed;
  zero multiplicities normalised; WholeStream removed). New `test/Trill/Formal/RevisionProps.hs` (cabal lists it: not
  the author's edit). Compile passed first time; **90 of 90 properties passed** (log
  `[withheld: record/work/formal-s1b1-r9-test-20261202.log]`). Next: mutation run, then one planted delta check of round 9's change.
- Mutation at round 9: 137/142; the 3 equivalent mutants plus 2 new survivors at Progress.hs:58, both surviving a
  rerun (`[withheld: record/work/formal-mutate-s1b1-r9-20261202.RESULT.md]`).

## Slice one, batch 1, delta check of round 9 and round 10, 2026-12-02

- Planted delta check of round 9 (Y1, Z2): both plants caught; both call the 2 survivors missing laws, not
  equivalent. 5 real findings to the author (`[withheld: record/work/formal-s1b1-feedback-r10-20261202.md]`); record
  `[withheld: record/work/formal-s1b1-check4-20261202.RESULT.md]`. Round 10's bundle adds
  `definitions/OnCompletedPolicy.md` at aeb9e8a09 (A6's readings as worded).
- Round 10 (REPORT `bf9e5fe0b86dd01c91af6f1e730d815639d0e25e04c54ab25c055cb69041e1f2`): 5 of 5 ACCEPT (named failures
  carry a `FailureIdentity`, equal identities satisfy encoding parity; A6 comments cite OnCompletedPolicy.md R7, R8,
  A6; `MalformedOutput` hidden behind `observeOutput`; two laws for the survivors). Compile passed first time; **93 of
  93 properties passed** (log `[withheld: record/work/formal-s1b1-r10-test-20261202.log]`, run in a 12G scope).
- Mutation at round 10: **141/144**; the 3 survivors are the recorded equivalent mutants; round 9's two survivors are
  killed by their new laws (`[withheld: record/work/formal-mutate-s1b1-r10b-20261202.RESULT.md]`). Next: one
  planted delta check of round 10's change; by the stopping rule, only blocking findings continue.

## Slice one, batch 1, delta check of round 10 and round 11, 2026-12-03

- Planted delta check of round 10 (Y1, Z2): both plants caught; Z2 no real finding. Sorted by the stopping rule:
  3 findings to the author (`[withheld: record/work/formal-s1b1-feedback-r11-20261203.md]`: A3 bypassed for a punctuation-only input;
  the no-data law and A3; A4, A8(b) and R2's F4 default decided by the code); 2 OPEN readings to the owner; 3 known
  limits. Record `[withheld: record/work/formal-s1b1-check5-20261202.RESULT.md]`.
- Owner, by 03:42 (`[withheld: record/RULING-20261203-0342-rg5-refusal-a6-compound.md]`): RG5's edge refusal permitted, with its
  scope; A6 compound case 4 or 5. Folded into the definitions before pin i; the author gets them in round 12.
- Round 11 (REPORT `0343995df65dcd6167aa9f68f89692443bcc0c18ae1c9f74e65fbc07acc66ef6`): 3 of 3 ACCEPT (A3 selected
  whenever no data; A4 and A8 carried as parameters; F4 default `NoneOnCompletion`). Compile passed first time (8G
  scope); **97 of 97 properties passed** (12G scope; log `[withheld: record/work/formal-s1b1-r11-test-20261203.log]`).
- Mutation at round 11: **148/151**; the 3 survivors are the recorded equivalent mutants
  (`[withheld: record/work/formal-mutate-s1b1-r11-20261203.RESULT.md]`).

## Slice one, batch 1, pin i and rounds 12-13, 2026-12-03

- Pin i (commit 8fda78a25): the owner's 03:42 and 04:06 rulings folded (RG5's scope; A6's compound case; A9), two
  planted definition checks, every plant caught.
- Round 12 (REPORT `f5d0933e1a0f423ef556738becc28600e84e86202f39eb4ed49a268107b9991c`), on pin i: 2 of 2 ACCEPT (new
  `src/Trill/Formal/Encoding.hs` for RG5's scope; reading (a) the latest delivered sync time; A9 a permitted-set
  relation admitting both orders at `p`). New `test/Trill/Formal/PinIProps.hs`. Both new modules added to the cabal
  file's lists (not the author's edit). Library compiled; test suite did not (PinIProps.hs:135, precedence; compile
  round 1). Log `[withheld: record/work/formal-s1b1-r12-build-20261203.log]`.
- Round 13 (REPORT `aed7a80b11396fa02baa6afad50d3765bc8889585eeaeb28eff408319b45bc60`): the one-line precedence fix
  in PinIProps.hs, nothing else. Compile passed (8G scope; log `[withheld: record/work/formal-s1b1-r13-build-20261203.log]`); **102 of
  102 properties passed** (12G scope; log `[withheld: record/work/formal-s1b1-r13-test-20261203.log]`).
- Mutation at round 13: **157/160**; the 3 survivors are the recorded equivalent mutants; all 9 in Encoding.hs killed
  (`[withheld: record/work/formal-mutate-s1b1-r13-20261203.RESULT.md]`). Next: one planted delta check of rounds
  11-13 together.

## Slice one, batch 1, delta check of rounds 11-13 and round 14, 2026-12-03

- Planted delta check of rounds 11-13 (Y1, Z2): both plants caught; Z2 no real finding; both find round 11's
  fixes, the encoding verdict (RG5 scope 1-5, RG6), A6 and A9 faithful. Of Y1's 3 nits, 1 blocks (R4: two
  generated punctuations at infinity admitted where R4 says one) and 2 are known limits, now in `KNOWN-LIMITS.md`
  with check5's 3. Record `[withheld: record/work/formal-s1b1-check6-20261203.RESULT.md]`.
- Round 14 (REPORT `e56f69b6f549bf98e2282ee0796d7cd607f1f2798677102bceeec7a78e85aa01`): 1 of 1 ACCEPT
  (`length controls <= 1` with the existing presence check: exactly one; the law now rejects `[32,32]`). Compile
  passed (8G scope); **102 of 102 properties passed** (12G scope; log `[withheld: record/work/formal-s1b1-r14-test-20261203.log]`).
- Mutation at round 14: **159/162**; the 3 survivors are the recorded equivalent mutants; the new guard's 2 mutants
  killed by the changed law (`[withheld: record/work/formal-mutate-s1b1-r14-20261203.RESULT.md]`). Next: one
  planted review of the fix (the stopping rule's review of the fix).
- Review of the fix (Z2, planted): plant caught; no real finding
  (`[withheld: record/work/formal-s1b1-check7-20261203.RESULT.md]`).

## Batch 1 SETTLED, 2026-12-03 05:52 PST

Formal slice one, batch 1 (the model core: Types, Model, Contracts, Encoding, Progress, Punctuation; 102 laws) is
settled at the commit that records this, on definitions pin i (8fda78a25). Basis: rounds 1-14 by one blind author
(Z1); planted checks after rounds 5, 8, 9, 10, 11-13 and a review of round 14's fix, every plant caught;
mutation at round 14 159/162, the 3 survivors confirmed equivalent by both checkers (owner ~19:45); disagreements and
readings went to the owner (rulings of 2026-12-02 19:45 and 2026-12-03 03:42, 04:06). Known limits:
`KNOWN-LIMITS.md` (five). What would reopen it: a change to the definitions it cites, a scenario reaching a known
limit, or a later batch finding a fault in the core.

## Slice one, batch 2 (Where; Select, plain form on interval input; TumblingWindowLifetime), 2026-12-03

- Batch plan (the session's, from the owner's 13:47 terms): batch 2 Where, Select (S1 on interval input only, the
  owner's 13:47 item 2), TumblingWindowLifetime; batch 3 Count, Sum, Aggregate; batch 4 Join, GroupApply. The author
  imports the settled core and may not change it ("Core findings" instead).
- Round 1 (REPORT `1fa581c8b953ba665eb9ada01cf19d37288ac30695ca9e0a3629293f457f9e8d`): three operator modules and
  their laws; core findings: none. The report also carried a `trill-formal.cabal` block, dropped before extraction
  (`[withheld: record/scripts/drop_cabal_block_20261203.py]`); the six module names added to the cabal file by the session. Library
  compiled; test suite did not (SelectProps, WhereProps: GHC-39999; TumblingWindowLifetimeProps: name shadowing and
  type defaults; compile round 1 for each). Log `[withheld: record/work/formal-s1b2-r1-build-20261203.log]`.
- Round 2 (REPORT `3de8465d6df26fcd90bb8ca5f65af404e0acc3001df57e276f4cf5e93d946553`): the three test modules fixed
  (11 lines). Compile passed (8G scope); **130 of 130 properties passed** (102 core + 28; 12G scope; log
  `[withheld: record/work/formal-s1b2-r2-test-20261203.log]`). The mutation driver refused `Where.hs` (a Bool literal in a pattern, which
  it cannot mutate safely); `[withheld: record/scripts/scan_bool_positions_20261203.py]` (the driver's own functions) finds two such
  positions, Where.hs:69 and :119, none in the core. Round 3 asks for those two lines only.
- Round 3 (REPORT `3c77b1df22bc333180603a053bacbe15af523876571ac27079b125700754abc6`): the two lines rewritten as
  guards, nothing else; scan 0. Compile passed (8G); **130 of 130** (12G; log `[withheld: record/work/formal-s1b2-r3-test-20261203.log]`).
- Mutation at round 3: **231/246**; 3 core equivalents and **12 new survivors** (11 in TumblingWindowLifetime.hs, 1 in
  Where.hs), all surviving a rerun (`[withheld: record/work/formal-mutate-s1b2-r3-20261203.RESULT.md]`). Next:
  the batch's planted check (Y1, Z2), which also judges the survivors.
- First planted check (Y1, Z2): both plants caught; Select within the owner's limit and C1 exact by both; 8
  survivors missing laws; b4ecf7610d (TWL.hs:165) equivalent by both, recorded; 17 findings to the author
  (`[withheld: record/work/formal-s1b2-check1-20261203.RESULT.md]`).
- Round 4 (REPORT `3720e69b87244b661f2865f76817b02a7392a0b33e6e3454ab7dc39bd7165313`): 17 of 17 ACCEPT (Where A2 a
  parameter in both directions; laws for every missing-law survivor; Select's edge input `Nothing`, not a verdict;
  restrictive impure relations). Compile passed (8G); **134 of 134** (12G; log `[withheld: record/work/formal-s1b2-r4-test-20261203.log]`).
- Mutation at round 4: **248/252**; the 4 survivors are recorded equivalents (the core's 3 and TWL.hs:158)
  (`[withheld: record/work/formal-mutate-s1b2-r4-20261203.RESULT.md]`). Next: one planted review of the fix.
- Review of round 4's fix (Y1, Z2, planted): both plants caught; Z2 no real finding; Y1's RED (coherent
  impure edge decisions lost R1-R7) blocks; its 3 nits are known limits 6-8
  (`[withheld: record/work/formal-s1b2-check2-20261203.RESULT.md]`).
- Round 5 (REPORT `41b7f9ec534f373b2921e7dafb8400f509c8761825db0fe8ba61647fa040bca0`): ACCEPT (A2 only where a paired
  decision disagrees; coherent cases use `whereNormal`). Library compiled; test suite did not (WhereProps.hs:254, 258,
  261 type defaults; compile round 1). One new Bool literal the mutation driver cannot place (Where.hs:132). Log
  `[withheld: record/work/formal-s1b2-r5-build-20261203.log]`.
- Round 6 (REPORT `f2e12b71e5cadde10c9fc3c14f164a412a389d4a03d9b1a1391e13806bdc98d4`): three type annotations and the
  Bool bound locally, nothing else; scan 0. Compile passed (8G); **136 of 136** (12G; log
  `[withheld: record/work/formal-s1b2-r6-test-20261203.log]`).
- Mutation at round 6: **254/258**; the 4 survivors are recorded equivalents; the new guard's mutants killed
  (`[withheld: record/work/formal-mutate-s1b2-r6-20261203.RESULT.md]`). Next: one planted review of rounds 5-6.
- Review of rounds 5-6 (Z2, planted): plant caught; no real finding
  (`[withheld: record/work/formal-s1b2-check3-20261203.RESULT.md]`).

## Batch 2 SETTLED, 2026-12-03 08:50 PST

Formal slice one, batch 2 (Where; Select, plain form on interval input only; TumblingWindowLifetime; 34 laws over the
core's 102, 136 in all) is settled at the commit that records this, on definitions pin i, over the settled core
(b1fd752ac, unchanged). Basis: rounds 1-6 by the blind author (Z1); a planted check after round 3 (Y1,
Z2), a planted review of round 4's fix (Y1, Z2) and of rounds 5-6's (Z2), every plant caught; mutation at round
6 254/258, the 4 survivors confirmed equivalent by both checkers (the core's 3, and TumblingWindowLifetime.hs:158).
Core findings: none. Known limits: `KNOWN-LIMITS.md` 6-8. What would reopen it: a change to the definitions it cites,
a scenario reaching a known limit, or a later batch finding a fault in these operators.

## Slice one, batch 3 (Count, Sum, Aggregate), 2026-12-03

- Whole definitions (the owner's 13:47 terms narrowed only Select). The bundle carries the settled layers at
  fc057586d. TopK.md, cited by these definitions as context, was kept out: its C4 note records an engine measurement
  (the author is blind to the engine); the first prepared read was never launched. The prep now refuses any blind-scan
  hit outside RULINGS.md.
- Round 1 (REPORT `2b4cc1b2fbeb20ed5cb29debf0702484e64730b7518d44a3d2ce264b7d8390f5`): three modules and their laws;
  core findings: none; Bool scan 0. Six module names added to the cabal file by the session. Library compiled; test
  suite did not (AggregateProps.hs:109-110; CountProps.hs:142 partial function; compile round 1 for each). Log
  `[withheld: record/work/formal-s1b3-r1-build-20261203.log]`.
- Round 2 (REPORT `1a0d23564c25308d3092445aac31e9c479fc05218eb982bbc9998b0146dfc55a`): the two test modules changed
  (24 lines). CountProps compiles; AggregateProps fails on name shadowing at :57 and :104 (compile round 2). Log
  `[withheld: record/work/formal-s1b3-r2-build-20261203.log]`.
- Round 3 (REPORT `900a536f8545729837fca76ffd0fd884e07cb2e53217e78890b5ae5058f97861`): one line of AggregateProps.hs.
  Builds; **163/163 laws** pass (logs `[withheld: record/work/formal-s1b3-r3-build-20261203.log]`, `...-r3-test-20261203.log`).
- Mutation at round 3 (driver v2, 12G scope; `[withheld: record/work/formal-mutate-s1b3-r3-20261203.RESULT.md]`): controls held;
  **404/466**; 62 survivors: the 4 recorded equivalents and 58 new (Aggregate.hs 23, Count.hs 10, Sum.hs 25), all
  SURVIVED again on rerun (`formal-mutate-s1b3-r3-rerun-20261203`, controls held). Next: the planted check (Y1 and
  Z2) given the author's report and the RESULT; real findings to the author as round 4.
- Rounds 4 to 12 are recorded in their commit messages and in `[withheld: record/work/formal-*-s1b3-*]` RESULT
  files, not here (this file was not kept up for them). Round 12: 0d62307bc (202/202 laws).
- **Rounds 13 and 14** (a550fd4a0; f9fbd776f, 207/207 laws): **mutation check incomplete, 14 of 70** (the owner,
  2026-12-07 08:32). The run (70 mutants in the declarations rounds 13-14 changed, plus the survivors) was stopped by
  the owner's word with 14 checked, all KILLED; the other 56 run after round 16
  (`[withheld: record/work/formal-mutate-s1b3-r14-20261206.RESULT.md]`). Why each mutant took ~49 min: `test/Main.hs` under `-O` was 99.6%
  of each clean build; with Main at `-O0` the same tree builds in 10 s and all laws pass
  (`[withheld: record/work/r14-slow-20261207.md]`).
- **Round 15** (REPORT `3b784c1ef41a9276f1a0d7aa7df04f74db8cabf84977fbb8c4e13a23ce0697c9`): check5b's rows 2-5;
  ACCEPT A2, A4, A5; DISAGREE A3 (requested-failure precedence over a null read). The owner ruled A3 on 2026-12-06:
  a null read wins (RG40 addition, pin s); the change goes in round 16. Round15Props added to the cabal file by the
  session. Builds; **208/208 laws** (log `[withheld: record/work/formal-s1b3-r15-test-20261207.log]`). Mutation: with round 16's.
- **Round 16** (REPORT `23e3ef11b71babe2efb27c725f8dffe7d45266f41196bc7a9badfea6df0dbe69`): the owner's RG40 ruling
  (precedence: payload mutation, then an established null read, then a reached requested failure; with a null read
  and a requested failure both established the result is UNSPECIFIED) and `{-# OPTIONS_GHC -O0 #-}` on
  `test/Main.hs`. ACCEPT all; `Lambda.hs`, `Round13Props.hs`, new `Round16Props.hs`, `Main.hs`; Sum and Aggregate
  unchanged (they return the shared `lambdaDecision`). Round16Props added to the cabal file by the session. Builds;
  **210/210 laws**, 5 s wall from an incremental build (log `[withheld: record/work/formal-s1b3-r16-test-20261207.log]`). Next: the 56
  untested mutants of rounds 13-14 and the mutants in the declarations rounds 15-16 changed; then check6.
- **Mutation after round 16, every mutant of the code** (`[withheld: record/work/formal-mutate-s1b3-r16-full-20261207.RESULT.md]`; 86
  min, ~10 s per mutant): controls held; **538/553 KILLED**, 15 SURVIVED: 13 with reasons on record (7 total lookups,
  2 end edges, confirmed by check4b; 4 settled equivalents), and 2 new, Count.hs:104 and Aggregate.hs:327. This
  closes rounds 13 and 14's "mutation check incomplete".
- **check6** (Y1, Z2; planted; `[withheld: record/work/formal-s1b3-check6-20261207.RESULT.md]`): both plants caught. Both: rows 2,
  4, 5 resolved; RG40 as ruled; Count.hs:104 equivalent; Aggregate.hs:327 a real gap (groups partly inside the
  selected aggregate's domain; R12 per key). Y1: two nits (naming in Lambda.hs; RG5's refusal as an empty
  interrupted list).
- **Round 17** (REPORT `461274a51559063190703ffd46a25a591daf193681aa48f89a1602c7417471ed`): ACCEPT A, B, C. R7's
  event form applies per key whose snapshots establish its premise (`knownKey`; R12); RG5's named refusal recognised
  as `Interrupted []` too in Count, Sum and Aggregate; naming per RG40's addition. New `Round17Props.hs`, added to the
  cabal file by the session. Builds; **216/216 laws** (log `[withheld: record/work/formal-s1b3-r17-test-20261207.log]`).
- **Mutation after round 17, every mutant of the code** (`[withheld: record/work/formal-mutate-s1b3-r17-full-20261207.RESULT.md]`; 87
  min): controls held; **545/562 KILLED**; the round 16 gap (now Aggregate.hs:328) killed by
  `Round17.mixedHistoryDomain`; 17 SURVIVED: the 14 on record (Count.hs:104 now confirmed equivalent by check6) and 3
  in `aggregateEventForm`, dead since round 17.
- **check7** (Y1; planted; `[withheld: record/work/formal-s1b3-check7-20261207.RESULT.md]`): plant caught; rows A, B, C resolved.
  Four rows for round 18: per-key R7 bound starts only, and a wholly known key in a mixed call could end early (an
  incompleteness under R12's per-key reading, which also makes R10's waiver per key); the dead `aggregateEventForm`;
  a citation that dropped R10; an alias no row asked for.
- **Round 18** (REPORT `4318c8e16b678dd308551a5301517a51c7a24f6c603dc90bcdad258480efe565`): ACCEPT A-D. A key whose
  relevant snapshots are all inside the domain keeps R1, R2 and R5 in a mixed call: its complete snapshots are checked
  at the union of input and output change times (values, coverage, ends); the other key keeps its open reading.
  `aggregateEventForm` removed; R10 restored to `AggregateIssue`'s citation (A4 dropped: no A4 case); the alias
  reverted. `Aggregate.hs`, two comments in `Round17Props.hs`, new `Round18Props.hs` (5 laws), `Main.hs`;
  Round18Props added to the cabal file by the session. Builds; **221/221 laws** (log
  `[withheld: record/work/formal-s1b3-r18-test-20261207.log]`).
- **check8** (Y1; planted; `[withheld: record/work/formal-s1b3-check8-20261207.RESULT.md]`): plant (`any` -> `all` in `exactKey`)
  caught. Rows A-D of round 18 resolved. Four rows for round 19: no law told `any` from `all` in `exactKey` (RED); the
  call-wide A3 branch let one exceptional key waive every other key's exact check (RED); in a mixed call the A3
  reading was never asked; an exceptional known key was still bound by R7's start rule (a question).
- **Mutation after round 18, every mutant of the code** (`[withheld: record/work/formal-mutate-s1b3-r18-full-20261207.RESULT.md]`; 94
  min): controls held; **553/567 KILLED**; 14 SURVIVED, all on record; the 3 in `aggregateEventForm` went with it.
  **Driver blind spot** (recorded on the owner's ruling of 2026-12-07 ~14:22): driver v2 turns `and` into `or` and
  `all` into `any`, never the reverse, so it made no mutant at `exactKey`'s `any`; that site is covered by hand plants
  from round 19 on.
- **Round 19** (REPORT `85c087c70d6c7ffd6b24bc388797e0e85bdeb6d177ba172a1cd2e49d2e1a46d0`): ACCEPT A-D. A: a law with
  a key exceptional at one snapshot of two. B: the exact check now runs for every wholly known, nonexceptional key
  under both snapshot open branches (outside-domain and A3), with or without an outside-domain key. C: a mixed call
  with an exceptional key needs both the R10 and the A3 permission; `prop_mergerExceptionScope` refuses its candidates
  when A3 is refused. D: R7's start rule binds only exact keys (`startsWhenExact`); an exceptional key's A3 output has
  no established R7 guarantee (R7 is conditional, A3 leaves such mergers uncovered). `Aggregate.hs`,
  `Round18Props.hs`, new `Round19Props.hs` (4 laws), `Main.hs`; Round19Props added to the cabal file by the session.
  Builds; **225/225 laws** (log `[withheld: record/work/formal-s1b3-r19-test-20261207.log]`).
- **Hand plants after round 19** (`[withheld: record/scripts/hand_plants_formal_r19_20261207.py]`, `[withheld: record/work/hand-plants-r19-20261207/]`;
  one fresh copy each, 12G): all four CAUGHT, each by its row's law and nothing unrelated. A `any` -> `all` at
  `exactKey`: `Round19.exceptionalHistory`. B the call-wide check trigger restored: `Round19.exceptionalKnownKeyScope`.
  C the A3 permission dropped from mixed calls: `Round18.mergerExceptionScope`, `Round19.independentOpenReadings`.
  D `knownKey` restored in the start rule: `Round19.exceptionalStarts`.
- **check9** (Y1; planted; `[withheld: record/work/formal-s1b3-check9-20261207.RESULT.md]`): plant (`any` -> `all` in the mixed-call
  A3 conjunct) caught. Rows A-D of round 19 resolved; row D read as the author does. One real RED, confirmed by
  execution (`[withheld: record/scripts/probe_check9_red2_20261207.py]`): `exceptional` also ran the merger on outside-domain groups, so
  round 19's conjunct asked for A3 in a call whose only key is outside the domain (new in round 19). Two nits: the
  conjunct also binds `Failed` and `Interrupted`, unargued; a wrong kill-mechanism comment.
- **Mutation after round 19, every mutant of the code** (`[withheld: record/work/formal-mutate-s1b3-r19-full-20261207.RESULT.md]`; 113
  min): controls held; **558/572 KILLED**; 14 SURVIVED, all on record; every mutant of round 19's new code killed.
- **Round 20** (REPORT `63d7b8c77a9ecf88858eb3844789ff592a47f2da25edc5470c28e0a4231da774`): ACCEPT A-C. A: the
  mixed-call conjunct counts only known groups (`filter known groups`): R10 leaves results open outside the domain, so
  a merger run there establishes no A3 obligation. B: both readings constrain the whole observation, `Failed` and
  `Interrupted` included (the intersection of two open parameters, not a ruling); RG5's named refusal and RG40 take
  precedence above the branch. C: the comment corrected. `Aggregate.hs` (one filter, comments), `Round19Props.hs`
  (comment), new `Round20Props.hs` (3 laws), `Main.hs`; Round20Props added to the cabal file by the session. Builds;
  **228/228 laws** (log `[withheld: record/work/formal-s1b3-r20-test-20261207.log]`).
- **Hand plants after round 20** (`[withheld: record/scripts/hand_plants_formal_r20_20261207.py]`, `[withheld: record/work/hand-plants-r20-20261207/]`):
  all three CAUGHT. A every group counted again: `Round20.outsideDomainMerger` alone. B the conjunct on `Accepted`
  only: `Round20.mixedFailureReadings` alone. C `any` -> `all` at the conjunct: `Round13.outsideDomainEventForm`,
  `Round18.mergerExceptionScope`, `Round19.independentOpenReadings`, `Round20.outsideDomainMerger`.
- **check10** (Y1; planted; `[withheld: record/work/formal-s1b3-check10-20261207.RESULT.md]`): plant (`filter known` ->
  `filter (not . known)`) caught. Rows A-C of round 20 resolved. One untested guard, confirmed by execution
  (`[withheld: record/scripts/probe_check10_partly_20261207.py]`): filtering the A3 conjunct per wholly known key instead of per known
  snapshot passed all 228 laws. A nit: a citation lost `RULINGS.md`. Noted for the owner, information only: row B's
  "both readings" for `Failed` and `Interrupted` is a choice between two free parameters (checker and author agree;
  nothing is closed).
- **Mutation after round 20, every mutant of the code** (`[withheld: record/work/formal-mutate-s1b3-r20-full-20261207.RESULT.md]`; 106
  min): controls held; **558/572 KILLED**; 14 SURVIVED, all on record.
- **Round 21** (REPORT `dd0a2ba84c94a30033cf7af99e8b5049816c422ac6ceab87f7f0dcf856de7a77`): ACCEPT A, B. A: per
  snapshot kept (R10 gives values within each snapshot's domain; R12 per key's snapshot; an outside snapshot of a key
  does not erase A3 at its known snapshot), now said in a comment and pinned by `Round21Props.prop_partlyKnownKey`.
  B: `RULINGS.md` restored. `Aggregate.hs` comments only, new `Round21Props.hs` (1 law), `Main.hs`; Round21Props added
  to the cabal file by the session. Builds; **229/229 laws** (log `[withheld: record/work/formal-s1b3-r21-test-20261207.log]`).
- **Hand plant after round 21** (`[withheld: record/scripts/hand_plants_formal_r21_20261207.py]`, `[withheld: record/work/hand-plants-r21-20261207/]`): the
  per-key filter, which survived all 228 laws at round 20, is CAUGHT by `Round21.partlyKnownKey` alone.
- **check11** (Y1; planted; `[withheld: record/work/formal-s1b3-check11-20261207.RESULT.md]`): plant (the law's fixture key moved)
  caught. Rows A, B of round 21 resolved; no author rows. One point for the owner, confirmed by execution
  (`[withheld: record/scripts/probe_check11_exactness_20261207.py]`): exactness was waived per key, so a key with one snapshot inside the
  domain and one outside admitted a wrong value and an early end at the inside snapshot.
- **Mutation after round 21, every mutant of the code** (`[withheld: record/work/formal-mutate-s1b3-r21-full-20261207.RESULT.md]`):
  controls held; **558/572 KILLED**; 14 SURVIVED, all on record (round 21 changed comments only).
- **The owner's rulings of 2026-12-08** (`[withheld: record/RULING-20261208-0853-r10-waiver-per-snapshot.md]`,
  `[withheld: record/RULING-20261208-0900-reviewer-feedback-round22-go.md]`): R10's waiver per snapshot, R7's start rule per key;
  the A3 waiver's grain asked of both families (yes: per snapshot too); `Failed`/`Interrupted` unchanged, their three
  open points on the register outside the line; a further gap in these waivers found by check12 goes to the owner, no
  round 23 without his word.
- **Round 22** (REPORT `835e19a7e707417812d5fc4c1a23ee9062f284fe3114ba4c6de880cda9b758da`): A **YES** (per snapshot,
  from the ruling's sentences); B **YES** (the A3 waiver per snapshot too); C, D ACCEPT. `check` selects keys from the
  current input snapshot; new `exactSnapshot` (known and not exceptional at that snapshot) decides values and coverage
  in Accepted SnapshotAggregate output; `exactKey` stays for R7's start rule only. `Round17.mixedHistoryDomain` and
  `Round19.exceptionalHistory` re-fixtured, as the rulings require (their old outputs carried wrong or missing values
  at a now-exact snapshot; both still kill their quantifier mutants through R7's start rule). **Unrequested:**
  `Round17.nonemptyRefusalNeedsOwnReading`'s interrupted lists `[Punctuation 2]` -> `[Punctuation 0]`; measured
  harmless (`[withheld: record/scripts/probe_r22_punctuation_edit_20261208.py]`, `_v2_`): the law passes with the old value restored
  (235/235), and with either value it alone catches the mutant `null items` -> `const True items` in Count, Sum and
  Aggregate; kept, recorded, put to check12. New `Round22Props.hs` (6 laws); `Main.hs`; Round22Props added to the
  cabal file by the session. Builds; **235/235 laws** (log `[withheld: record/work/formal-s1b3-r22-test-20261208.log]`).
- **Hand plants after round 22** (`[withheld: record/scripts/hand_plants_formal_r22_20261208.py]`, `_v2_`; the mutation tool never turns
  `any` into `all`): A the whole predicate per key again (`exactKey`) CAUGHT by all six Round22 laws and nothing else;
  B the A3 part per key CAUGHT by `Round22.mergerValues`, `Round22.mergerEarlyEnd`; C the R10 part per key CAUGHT by
  `Round22.domainValues`, `domainEarlyEnd`, `domainOutsideFirst`, `domainLateStart`.
- **check12** (Y1; planted; `[withheld: record/work/formal-s1b3-check12-20261208.RESULT.md]`): plant (`exactSnapshot` `&&` -> `||`)
  caught. **Y1's own answers: row A reading YES, row B reading YES** (with a caveat on A3's wording, taken up as
  clarification 4 below). The predicate's grain is that key's snapshot at that time; R7's start rule stays per key;
  the `Failed`/`Interrupted` arms unchanged; the re-fixtured laws were required and still isolate their mutants. **No
  further gap in the two waivers.** Nits for the owner: the R7 residual (item 5 below) and the per-call wording of
  R10 and the Event form (the clarifications). Accepted by the owner, 2026-12-08 ~09:32.
- **Mutation after round 22, every mutant of the code** (`[withheld: record/work/formal-mutate-s1b3-r22-full-20261208.RESULT.md]`; 147
  min): controls held; **560/574 KILLED**; 14 SURVIVED, the 14 on record (Aggregate 313 -> 314 and 395 -> 402 moved by
  round 22's lines; checked).
- **The owner's notes of 2026-12-08 ~09:16** (`[withheld: record/RULING-20261208-0916-round22-accepted-close-items.md]`):
  - Round 22 accepted as reported. **Row D of the round 22 brief** said each new law must fail when the per-key test
    is put back; that cannot hold for a case that admits the right value. The admitted cases are controls inside
    those laws; the hand plants show the laws catch the per-key predicate (whole: all six; A3 part: the two merger
    laws; R10 part: the four domain laws). Row D's wording was the brief's slip, not a finding against the author.
  - **The unrequested edit** (`Round17.nonemptyRefusalNeedsOwnReading`, `Punctuation 2` -> `Punctuation 0`): no reason
    in the author's report, none found by check12, harmless and not needed by measurement. **Restored to
    `Punctuation 2` in this commit.** From here on an author's change to an existing law that no row asked for is a
    row, reverted unless the author's report gives a reason from the definitions or the rulings.
  - **A consequence of R7's start rule staying per key** (recorded, not a row): for a key only partly inside the
    domain, an extra cut inside its known snapshot (the same value on both sides) is admitted under the input-change
    cut reading, where a wholly known key would have it refused by `startsWhenExact`. check12 raised it as a nit; this
    is that entry.
- **For the next pin** (the owner's approval pending): four wording clarifications, drafted in
  `[withheld: record/work/batch3-close-clarifications-20261208.DRAFT.md]`: Aggregate R10 and the Event form per snapshot; Sum.md line
  41's scope; Aggregate A3, a throwing or null evaluation at a snapshot, not the merger as a whole.
- **Batch 3 SETTLED** (2026-12-08). Count, Sum, SumNumeric and Aggregate, rounds 1-22, checks 1-12; 235 laws. Open,
  outside the line: what a `Failed` or `Interrupted` outcome must deliver before its error (the owner's register,
  2026-12-08 ~09:00 item 3, with egress in slice two). Information for the owner: row B of round 20, "both readings"
  for `Failed`/`Interrupted` in a mixed call, is a choice between two free parameters; nothing is closed by it.
- **After the close: a third family** (U1, run by the owner; read of 542ffa250's Aggregate path with one plant,
  R7's start rule inverted in `startsWhenExact`, in its copy only; REPORT sha256 `1b2568f7…`, suspect 0;
  `[withheld: record/work/u1-batch3-close-20261208.RESULT.md]`): plant CAUGHT (its predicted failing law, `Aggregate.mergedEventForm`,
  is among the seven that fail on the planted copy by execution). **YES to both readings**: R10's waiver per snapshot
  (R7's start rule per key), and A3's waiver per snapshot "for a pure merger". Its nit (no Round22 law fails on the
  planted copy; two Round22 comments read false there) is a consequence of the plant: other laws catch it, and the
  comments hold on the committed code. So family Z (round 22), Y1 (check12) and U1 (this read) each said YES to both
  readings. Accepted by the owner, 2026-12-08 ~15:26 item 5.
- **Two design notes from that read, for whoever writes a TopK adapter; not to act on now** (the owner, 2026-12-08
  ~15:26 item 5):
  - a position has one `defined` test, so it cannot say "an output is present but its value is open" (`TopK.md` R14);
  - `known` is true for a non-empty snapshot that an A4 reading suppresses, whatever `callDefined` says.
- **Pins after the close:** pin t (bf8ccd5a3; fold 5400b5a11, the owner's ruling of 2026-12-08 ~15:03, A-H) carries
  the four clarifications and R7's per-key sentence into the definitions; the next pin adds A3 named in R10, the Event
  form and three Edge cases, A3's "for a merger that is pure", and `RULINGS.md` RG47 (the owner, ~15:26 items 1-3).

## Slice one, batch 4 (Join, GroupApply), 2026-12-08

- **Terms.** Definitions at pin v (6ac1cdcd8, accepted 2026-12-08 ~18:05). The user-function grains of the owner's
  ruling of ~18:24 (`[withheld: record/RULING-20261208-1824-batch4-grain-rulings.md]`; grain list
  `[withheld: record/work/batch4-user-function-grain-list-20261208.md]`): twelve rows put to the author as YES or NO from quoted
  sentences, with term C's whole-call fallback for a NO. Brief `[withheld: briefs/formal-slice1-b4-join-groupapply-20261208-z1.md]`.
- **Round 1** (REPORT `3c1908736ca8348e8db763e7785184c45de914e91ca78ac6f8c26a584f5af9a1`, suspect 0; commit
  f6bda22a8, as returned): new `Join.hs`, `GroupApply.hs`, `JoinProps.hs`, `GroupApplyProps.hs`; `Main.hs` adds the two
  property lists only; no existing law changed. Key equality is an explicit parameter (`JoinEqui`, `groupEquality`).
  The twelve answers: eleven YES; **G9 NO** (R17 makes `GroupAggregate`'s merger GroupApply's `resultSelector`, not
  Aggregate's merger), implemented as term C's whole call. The library builds; the test suite fails under `-Werror`
  (five errors: name shadowing x4, type defaults x1; `[withheld: record/work/formal-s1b4-r1-build-20261208.log]`), so compile round 1 of 5
  follows (brief `[withheld: briefs/formal-slice1-b4-join-groupapply-r2-20261208-z1.md]`).
- **Round 2, compile round 1 of 5** (REPORT `4f979655128e33edae1105e7e03a5a4b1581bdf266d9ff2a79eb472b315b13fe`,
  suspect 0): `Join.hs`, `GroupApply.hs` and `Main.hs` byte-identical to round 1; `JoinProps.hs` and
  `GroupApplyProps.hs` change only as the five errors required (`output` -> `actualOutput` twice, selector arguments
  `leftValue`/`rightValue`, one `(0 :: Int)`). Builds with no warning. Laws: **257 pass, 3 fail** on their first case
  with `error "Batch3Props: invalid fixture"` (the fixture is not a well-formed stream): `Join.pairWaiver`,
  `GroupApply.outputEventWaiver`, `GroupApply.comparerCollision` (log `[withheld: record/work/formal-s1b4-r2-test-20261208.log]`). The
  failing output goes back verbatim in round 3.
- **Round 3** (REPORT `1711b4a263f2582b7eeaad49ac112162570695cc2d28d3ec04b631412a41f374`, suspect 0; brief
  `[withheld: briefs/formal-slice1-b4-join-groupapply-r3-20261208-z1.md]`): the three fixtures had items out of sync-time order
  (`_temporal-model.md` M6; `Model.interpretations`' ordering guard); each is reordered, with the same multiset of
  intervals and every assertion unchanged. `Join.hs`, `GroupApply.hs`, `Main.hs` byte-identical. Builds with no warning;
  **260/260 laws** (235 settled + 25 of batch 4; log `[withheld: record/work/formal-s1b4-r3-test-20261208.log]`). No existing law changed
  (diff against 6ac1cdcd8: two new modules, two new test modules, `Main.hs` adds the two lists, the cabal lists). The
  author's answers to the owner's ~18:45 question: **G9 as now ruled: YES**; **the overloads with several aggregates:
  YES**. The code keeps round 1's whole call for G9 until the round after check1.
- **Package 2 read by the owner's reviewer** (the owner's ruling of 2026-12-08 ~19:14,
  `[withheld: record/RULING-20261208-1914-package2-read-check1-goes-g5-entry.md]`): `Join.hs` and `GroupApply.hs` read in full
  against the rulings, each grain realised as ruled; nothing built or run on that side. Not read closely there:
  `joinRelease`, `joinProduction`, `joinRemaining`, `groupAggregateRelease`, `groupAggregateProduction`, and the
  GroupApply laws (check1 reads them as usual). check1 goes out.
- **A consequence of the owner's G5 ruling, recorded here and not as a row** (the same ruling, item 2): where any
  group key in the input is null, `groupSnapshotPermitted` drops the upper bound on the output at every time, because
  output events carry no group key (`GroupApply.hs` line 209, `nullGroup || ...`, with `nullGroup` set at line 337
  when any input key is null). Every other group's exact elements are still required (the residual must stay
  non-negative, line 207). If check1 raises it, it is this entry.
- **check1** (Y1; planted; `[withheld: record/work/formal-s1b4-check1-20261208.RESULT.md]`; report sha256 `60a30d3a…3476`, suspect
  0): plant (`joinTest` null/null `&&` -> `||`) CAUGHT, as RED 1; on a planted copy exactly one law fails,
  `Join.nullKeyWaiver`. The fourteen answers: both families agree on all twelve rows (eleven YES, the round 1 G9 row
  NO) and on G9 as re-ruled (YES); the overloads with several aggregates split (author YES, check1 NO), so by the
  owner's rule they are the whole call. RED 2, confirmed by a probe (`[withheld: record/scripts/probe_check1_b4_g2b_g5b_20261208.py]`):
  where a comparer equates a group's keys (G5b), a throwing `resultSelector` still has that group's output event
  required (G2b waives it); the rows do not order the two; to the owner. Eight nits, to the owner with
  recommendations. The G5 entry above was not raised.
- **The owner's rulings on check1** (2026-12-08 ~19:37, `[withheld: record/RULING-20261208-1937-check1-rulings-round4.md]`): RED 2,
  the event waiver wins over G5b; G5 gains "an outcome that fails is admitted"; a null-payload row with G2b's grains;
  which pairs a `resultSelector` can be handed, in both modules; `joinRelease` and M32, with a law; citations by rule
  and dated ruling; the several-aggregate overloads the whole call, scoped (register entry). Fixed scenarios with
  either null shape: GroupApply 0 of 3; core pipelines 0 of 1 (P2).
- **The owner's term of ~19:46** (`[withheld: record/RULING-20261208-1946-gadts-warnings-batch5-plan.md]`): Haskell2010 plus `GADTs`
  for `Positions`, `AggregateCall`, `GroupProjection`, `PackedPositions`; the four extra warnings from batch 5. In
  `TOOLCHAIN.md`.
- **Round 4** (REPORT `66b170bafbce30b0d6a5e905edd3c5036a9b370a4a9737222214b28208270b01`, suspect 0; brief
  `[withheld: briefs/formal-slice1-b4-join-groupapply-r4-20261208-z1.md]`, rows A-G): Step 1, **B YES, C YES, D YES, E YES**.
  `AggregateManyForm` keeps the several-aggregate whole call in its scope; the one-aggregate merger follows G2b and
  G10; event waiver before G5b's slot; `groupNullInput`, `groupNullSub` (`GroupReadings` gains `bind`); selector
  failure only on pairs the operator forms (both modules); `joinRelease`/`joinProduction` take stored-partner
  provenance; citations by rule and dated ruling. Existing laws changed, each with its row: `groupAggregateFallback`
  (A), `failureReach` (E), `progress` (F), `settings` (D). New `GroupApplyRound4Props` (9 laws; cabal list by the
  session) and `Join.storedIntervalRelease`. No new GADT or extension. Commit 80a636580; test suite failed on two
  `-Werror` errors.
- **Round 5, compile round 1 of 5 for round 4** (REPORT `e3389afe94ce73a954b8a28569109a0a9f231a415505de987e1e8c9a506cc61b`,
  suspect 0): one unused import removed, one `output` renamed `actualOutput`; nothing else. Builds with no warning;
  **270/270 laws** (log `[withheld: record/work/formal-s1b4-r5-test-20261208.log]`).
- **Core finding of the batch 4 author** (round 1, "Core findings"; recorded here by the owner's ruling of 2026-12-08
  ~18:45 item 4, `[withheld: record/RULING-20261208-1845-batch4-g9-two-findings-settled-code.md]`): "Aggregate A3 says an impure
  merger is uncovered as a whole. In `Aggregate.hs`, `aggregatePermitted` routes `OpenMergerBehavior` through `open`,
  which still imposes `formAndControls`, `aggregateOpenShape`, and rejection of malformed outcomes." Confirmed by the
  session at `Aggregate.hs` lines 374-378. The settled module is unchanged. No round on batch 3 now: the finding is one
  row of the open-points register (`[withheld: record/work/finish-line-open-points-20261204.md]`, "two findings against settled code"),
  with Where and Select not consulting RG39 and RG40, taken up after batch 4 is settled and before slice one's run over
  the fixed scenarios. First both families answer, from pin v's sentences, what is stated for a merger that is not
  pure; the code follows that answer. Until the row closes, a refusal by the layer in either case backs no DIFF.
- **G9, the owner's ruling of ~18:45 item 3:** the author's NO is right and the row was wrong; the whole-call fallback
  does not stand either, since R17 gives the two calls the same logical output. G9 as ruled: `GroupAggregate`'s merger
  follows G2b and G10 (a throw waives that one output event; a null result is the payload; a merger that is not pure
  waives the whole call; a Failed outcome admitted as in B). Y1 answers it in check1 and the author in its next
  report; both families answer the same grain for the overloads with several aggregates (a NO from either: those
  overloads are the whole call). The code change is a row in the round after check1; until then G9 stays as round 1
  has it.
- **check2** (Y1; planted; `[withheld: record/work/formal-s1b4-check2-20261208.RESULT.md]`; report sha256 `4c6aa579…c028`): plant
  (row B's guard `any (isLeft ...) keys` -> `all`) CAUGHT, as RED 1; on a planted copy two laws fail,
  `GroupApply.collisionThrow` and `GroupApply.eligiblePairs`. Rows B to E: both families YES, so DERIVED (row D for G1).
  RED 2: row D's null sub-query waiver also applied under G2 (`GroupKeep`), pinned by `GroupApplyRound4Props.hs`
  106-107; to the owner. Four nits (3 to 6). The report came back inline, so it was read before it was hashed.
- **The owner's rulings on check2** (2026-12-08 ~20:20, `[withheld: record/RULING-20261208-2020-check2-rulings-round6.md]`): row D's
  sub-query grain is G1 only; under G2 a null payload on a sub-query output is the output payload (R7), required, with
  no Failed of its own (row H). Every guard in `GroupApply.hs` that reads a fact about `resultSelector` is shown
  unreached under `GroupKeep`, with a law each; nit 3 there (row I). `JoinPartner` computed from the inputs: R14 (the
  earlier sync time is stored), M32, and A6 (equal sync time, forms differ: both releases admitted) (row J). Nits 4
  and 6 as rows K and L. Round 6 carries laws for the mutation survivors (row M). From check3 on, the reviewer writes
  its report to a file and returns the path.
- **Mutation run of round 5, every mutant** (`[withheld: record/work/formal-mutate-s1b4-r5-full-20261208.RESULT.md]`; 166 min): controls
  held; **680/737 KILLED**; outside Join and GroupApply, 14 SURVIVED, batch 3's 14 on record, same ids; in Join and
  GroupApply 43 of 163 SURVIVED (Join 29, GroupApply 14), listed by guard. **Incident (the session's error):** at
  22:07:26 the session applied round 6 to the worktree while the run (which copies the live `formal/` per mutant) was
  going, and restored it at 22:07:37; the run's hashes cannot see it. By the owner's rule (~22:30 item 1,
  `[withheld: record/RULING-20261208-2230-incident-reruns-survivors-check3.md]`) the reruns are every mutant whose copy began or was
  in progress in that window, by the copied files' ctimes (`[withheld: record/work/incident-copy-windows-b4r5-20261208.md]`): only 511
  `6831f56634` (55 files: it took round 6's tree); 510 `63b0684642` rerun too. Rerun on 01cd2794a, controls held: both
  KILLED by the same law as first recorded. Round 6 was then built in a copy until the run ended.
- **Round 6** (REPORT `f4776a891053ecf9f1a6379cba7187148fa9eb0d79fe1d2d2c23e3ef5d70d6fe`, suspect 0; brief
  `[withheld: briefs/formal-slice1-b4-join-groupapply-r6-20261208-z1.md]`, rows H-M): **H YES, J YES.** H: the null sub-query
  waiver and its Failed permission are behind `groupUsesKey` (G1 only); the input grain unchanged. I: the
  result-selector guards (purity, the several-aggregate merger's checks, failure from a throwing selector or a null
  handed to it) are behind `groupUsesKey`; `groupResultPure = False` waives the whole call only with `GroupProject`.
  J: `joinPartners` computes the stored partner from the eligible input pairs and their forms (earlier sync time;
  both at an equal sync time where the forms differ; where several pairs give equal items, every matching pair's form
  stays possible); `joinRelease` and `joinProduction` use it, and the free fact is gone. K: the unreachable `Left`
  branch of `groupPieces` removed. L: citations named "term" or "row", with round numbers where a letter repeats.
  M: of the 43 survivors, 34 get a law (new `Round6Props`, ten properties; cabal list by the session) and 9 are
  claimed equivalent (`8542f3fbda`, `53dfafda15`, `c44091d3c5`, `7466eaa0af`, `8ce99143a1`, `efca12dd1e`,
  `1d29917bd3`, `044d2b9500`; `12da969ff8`'s line is rewritten by row J, with a law). Existing laws changed, each with
  its row: `nullSubEvent` (H: the G2 omission now refused), `progress` and `storedIntervalRelease` (J: each release
  assertion tied to its fixture's inputs); checked with `[withheld: record/scripts/noncomment_changes_20261208.py]`. No new GADT or
  extension. Built in a copy first (`[withheld: record/work/formal-s1b4-r6-copybuild-20261208/SUMMARY.txt]`), then in the worktree:
  builds with no warning; **280/280 laws** (log `[withheld: record/work/formal-s1b4-r6-test-20261208.log]`). Next, by the owner's ruling
  of ~22:30: the 43 survivors rerun on round 6's tree, the mutants of round 6's changed lines, and check3 (YES or NO on
  each claim of equivalence; for each branch no input reaches, the rule or term that keeps it, or none).
- **Mutation of round 6** (014b947a0; both runs, controls held; `[withheld: record/work/formal-mutate-s1b4-r5-full-20261208.RESULT.md]`):
  the 43 survivors of round 5, matched to round 6's ids by line text (`[withheld: record/work/map-survivors-r5-onto-r6-014b947a0-20261208.md]`):
  all 34 given a law KILLED; the 8 claims of equivalence still SURVIVE; `12da969ff8`'s rewritten line (`65cf4ea1a7`)
  KILLED. Round 6's changed lines: 29 run, 22 KILLED, 7 SURVIVED, all in `joinPartners` (lines 370, 383, 384, 386,
  391 x3); every GroupApply mutant KILLED.
- **check3** (Y1; planted; `[withheld: record/work/formal-s1b4-check3-20261208.RESULT.md]`; report written to a file by the reviewer,
  sha256 `3e80bd68…20f8`, hashed before reading, suspect 0): plant (`joinPartners` `[stored leftForm]` -> `rightForm`)
  CAUGHT, as RED 1; on a planted copy two laws fail, `Join.progress` and `Join.storedIntervalRelease`. **H, I complete,
  J: YES from both families, DERIVED.** RED 2: row J's new guards have no isolating laws (term 7), matching the 7
  survivors above. RED 3: `c44091d3c5` and `8ce99143a1` are equivalent only through `groupPermitted` and
  `joinMayFail`, not for the exported helper called directly; the other six claims YES from both. Seven branches no
  input reaches, with check3's rule or term for each (RG5 for the two `End` edges; none for most). Seven nits. A first
  dispatch whose prompt named the author's model family was stopped before it wrote anything (the session's slip). To
  the owner.
- **The owner's rulings on check3** (2026-12-09 ~08:35, `[withheld: record/RULING-20261209-0835-check3-rulings-round7.md]`): H, I, J
  stand DERIVED. RED 2: a law per guard of `joinPartners` and the release path, `null partners` and `stored leftForm`
  included, equal time both ways (row N). RED 3: "equivalent" is judged for each exported function (every top-level
  function until export lists exist); `c44091d3c5` and `8ce99143a1` get direct-call laws, no code moves (row O). The
  branches no input reaches: a branch the compiler's exhaustiveness check requires stays, with a comment naming the
  guard; removed only where the code says the same without it (row P). Nit 2: no fixed scenario (0 of 12) or core
  pipeline reaches it: `KNOWN-LIMITS.md` 14. The other nits as recommended (row Q). The mutation launcher takes its
  tree from the commit from the next full run (`KNOWN-LIMITS.md` 15).
- **Round 7** (REPORT `7e9a3148bbddc016df5b91876cfd233613a9fe24105f7076949d0b8b7819b043`, suspect 0; brief
  `[withheld: briefs/formal-slice1-b4-join-groupapply-r7-20261209-z1.md]`, rows N-Q): new `Round7Props`, 31 laws (cabal list by
  the session). N: a law named for each guard of `joinPartners` and each disjunct of `joinRelease`'s `Start` case, both
  equal-time orientations. O: `Round7.groupOutputOutsideDomain` and `Round7.conditionThrow` by direct call, the
  `GroupApply.hs` comment corrected, no code moved. P: all four constructs kept, each with its compiler-totality
  reason and the guard; the report notes that an empty key class (`groupPieces`) and a non-`Start` item
  (`joinPartners`) are reachable by a direct call of the helper. Q1: `joinRelease` requires the domains of `left` and
  `right` equal, `joinProduction` of `left`, `right` and `reference`, with laws (the only code change of the round:
  `[withheld: record/scripts/src_code_changes_20261209.py]`). Q2-Q4 as recommended. **Unasked change withdrawn:** the returned
  `GroupApplyProps.hs` changed two existing laws (`outputEventWaiver`, `settledSubqueries`); the report itself calls
  both "transcription errors" and says no existing law is to change, so the file was not applied and stays as
  committed. `JoinProps.hs` and `Round6Props.hs` returned identical. Builds with no warning; **311/311 laws** (log
  `[withheld: record/work/formal-s1b4-r7-test-20261209.log]`).
- **Mutation after round 7** (`[withheld: record/work/formal-mutate-s1b4-r7-20261209.RESULT.md]`; the tree exported from aaff756a9 by
  the commit-tree launcher, its first use): controls held; **16/16 KILLED** (rows N's seven, O's two, and the seven on
  Q1's changed lines).
- **check4** (Y1; planted; `[withheld: record/work/formal-s1b4-check4-20261209.RESULT.md]`; report written to a file, sha256
  `228ae23c…808a`, hashed before reading, suspect 0): plant (`joinProduction` Q1 `&&` -> `||`) CAUGHT, as RED 1; on a
  planted copy five laws fail. Row N: no law disputed; the hand traces: `null partners` deleted fails
  `Round7.releaseNoPartners`, `stored leftForm` deleted fails `Round7.equalTimeRightEdge`. O, P, Q hold. **RED 2:** three
  citation comments of existing laws in `GroupApplyRound4Props.hs` changed unasked, with no reason in the report;
  reverted by the owner's rule of 2026-12-08 09:16 (the file restored from 014b947a0, its only change in round 7);
  311/311 after (`[withheld: record/work/formal-s1b4-r7b-test-20261209.log]`). Five nits; two gaps for the owner (`groupEquality` that is
  not an equivalence reaches the empty key class; `groupOutputPermitted` called directly does not tie the sub-query's
  domain). To the owner.

## Batch 4 SETTLED, 2026-12-09 ~09:30 PST

Formal slice one, batch 4 (Join, GroupApply; 76 laws over batches 1 to 3's 235, 311 in all) is settled at 3f463648f,
on definitions pin v (6ac1cdcd8; definitions 29cccd8c9), by the owner's ruling of 2026-12-09 ~09:27 item 1
(`[withheld: record/RULING-20261209-0927-batch4-close-equivalence-build-realignment.md]`). Basis: rounds 1-7 by the blind author
(compile rounds 2 and 5); the twelve grain rows and rows A-Q answered or carried, each YES/NO from quoted sentences
with rule C; package 2 read by the owner's reviewer; planted checks 1-4 by the other family (Y1), every plant caught
and shown to fail named laws on a planted copy; mutation: the full run of round 5 (680/737, the settled modules' 14 on
record), the 43 Join/GroupApply survivors rerun on round 6 (34 killed by their laws, 8 claims of equivalence, of which
the owner refused 2 by his rule on exported functions), round 6's changed lines (7 survivors, all in `joinPartners`),
and after round 7 16/16 killed, its tree taken from the commit. Settled modules unchanged by the batch. RED 2 of check4
(three unasked citation changes) reverted under the owner's 09:16 rule, and the revert stands.

Known limits: `KNOWN-LIMITS.md` 14 (Join equal items, more early starts than R8 with M32), 16 (the key equality of
GroupApply and Join is an equivalence: a precondition for the layer only, with the never-true case), 17
(`groupOutputPermitted` relies on `groupKnown` for the sub-query's domain); 15 is the mutation launcher's.

**Comment corrections owed, made in each module's realignment round** (the owner's ruling, item 3; no code row):
- `GroupApply.hs` 189-197 (the comprehension in `groupPieces`): the empty key class is kept out by the precondition of
  `KNOWN-LIMITS.md` 16, and the comment says so;
- `Join.hs` 242-245 (`joinOutputPermitted`'s `Nothing` branch): the comment names both reasons, `changeTimes`' filter
  and `minSyncTime` concrete because every `WellFormed` has a valid domain (as `Contracts.hs` 72-75 does);
- `GroupApply.hs` `groupOutputPermitted`: the comment states that it relies on `groupKnown` for the sub-query's domain.

Open, outside the batch: the register's rows on Count.md and the other files outside pin v, on a comparer that is not
an equivalence (2026-12-09 ~09:27 item 2), on the several-aggregate overloads, and on Where, Select and `Aggregate.hs`
374-378 (taken up next, in its own rounds, before any realignment). What would reopen it: a change to the definitions
it cites, a scenario reaching a known limit, or a later batch finding a fault in these operators.

## The register row on Where, Select and `Aggregate.hs` 374-378, step 1: Where and Select to RG39, RG40, 2026-12-09

The owner's rulings of 2026-12-08 ~18:45 item 4 and 2026-12-09 ~10:05 item 2 ("The Where and Select rounds do not wait
for the pin"). Run under batch 4's terms. Result: `[withheld: record/work/formal-wsa-ws-check1-20261209.RESULT.md]`.

- **Round 1** (brief `[withheld: record/briefs/formal-wsa-ws-r1-20261209-z1.md]`; REPORT `8024aa94…3712`, suspect 0): rows W1, S1
  (`wherePermitted` and `selectPermitted` consult `lambdaDecision` after the RG5 refusal and the edge-input scope, as
  `joinPermitted` does; `whereException`, `selectException`; partial-output relations `wherePartial`,
  `selectPartial`); L (new `WhereSelectLambdaProps`, ten laws; two fixtures gain the new fields). **Withheld** (rows):
  the export lists added to both modules (not asked; each module's realignment), and an extra parenthesis on one
  existing law line of `SelectProps.hs` (no reason; round 2: unintended). Commit `ee6f02333` as applied (tests failed
  `x-partial` x4).
- **Round 2** (compile round; REPORT `e817f22c…87aa`): `tail` -> `drop 1` x4 only. Commit `e33e84a34`; **321/321**.
  Four-warning scratch build: totals unchanged; the new module none.
- **Mutation**: 6/6 changed-line mutants KILLED; the two `lambdaDecision` guards by hand: each disabled, three named
  laws fail.
- **Check 1** (Y1, planted; REPORT `2d4ecd9b…bafa`, suspect 0): plant (Where's `lambdaDecision` above the RG5
  refusal) CAUGHT; no real RED. Nits: RG47 cited by analogy for the partial relation (as Join); `whereRefusal` does not
  admit an empty interruption as Join's refusal does (settled code, for the owner); two laws' samples narrower than
  their comments; the legacy baseline calls live helpers; `filteredWindow`, `whereRemaining`, `wherePunctuationAt`,
  `selectRemaining`, `selectPunctuationAt` take no `LambdaStatus` (scope of W1/S1, for the owner).

## The register row, step 2: `Aggregate.hs` 374-378, an Accepted output of a merger that is not pure, 2026-12-09

The owner's rulings of 2026-12-09 ~10:05 item 2 and 13:25 item 2
(`[withheld: record/RULING-20261209-1325-pinw-accepted-agg-r1-checks-two-cases.md]`). Blind author, Z1.

- **Round 1** (brief `[withheld: record/briefs/formal-agg-impure-r1-20261209-z1.md]`; REPORT `4d27707d…67fb`, suspect 0). The author's
  verdict line, in its words: "VERDICT: NOT READY TO ACCEPT. The proposed change removes A1/A2 restrictions only for
  Accepted impure-merger output, but conflicts with an existing law that this brief prohibits changing. Strictly
  independent laws for three redundant punctuation checks are also impossible with `WellFormed` outputs." Change: for
  `OpenMergerBehavior`, an Accepted output goes to a new `impureAccepted`, which keeps the domain, punctuation (M1, M6,
  M16, MA4), multiplicity (the Event form's first sentence) and live-key (R4, R12) checks and drops A1's cut form and
  A2's physical form. In the author's words: "The punctuation predicate is expanded into equivalent local predicates so
  its individual components can be removed independently for K." (four bindings, `impureInputControls`,
  `impureOutputControls`, `impureControlOrder`, `impureControlPolicy`), and the branch "retains the domain, multiplicity
  and support checks" in its own `impureDomain` and `impureCheck`, a copy of `aggregateOpenShape`'s check, while
  "`aggregateOpenShape` itself remains unchanged". On term 7, in its words: "The three redundant punctuation checks and
  unreachable lookup fallback have no independent mutation-killing law. This is an unmet requirement, not a claim of
  coverage." Its A1 and A2 answers: "A1: NO. A2: NO.", on the ground "A3's retained list does not include A1" (and "A3
  does not retain A2"). New module `AggregateImpureMergerProps` (14 laws). **Withheld** (a row): a `-- helper` comment
  above the second `matchClosed` equation in `aggregateCompatible` (not asked; no reason). Commit `7d851f913` as applied;
  the test suite did not compile (three `-Wname-shadowing` errors on `output`).
- **The bundle** (the owner's 13:25 item 2b). The brief told the author to read `result-table/merger-not-pure-RESULT.md`.
  Lines 55 to 67 of that copy were the session's own reading, not the readers' table: they include "and nothing else of
  this file is", which the owner's ~10:05 item 1c refused, and a paragraph on what the code round removes. From
  2026-12-09 13:25 a bundle carries a result's table and the readers' words, and not the session's reading.
- **The two NOs** (13:25 item 2c). The pinned passage does not say its list is complete, and the owner's ~10:05 says A1's
  cut form and A2's physical form "were not in the readers' table". The author's two NOs are recorded and are not counted
  as a family's answer. Y1 and Z2 answer YES or NO on each (the check below); a form both answer YES goes back as the
  settled code had it, for `OpenMergerBehavior` as for the other cases; if either answers NO, its removal stands (term
  C).
- **Round 2** (compile round, and one existing law; brief `[withheld: record/briefs/formal-agg-impure-r2-20261209-z1.md]`; REPORT
  `04ba4d3d…271f`, suspect 0). `import Test.QuickCheck hiding (output)`; nothing renamed. `Round8Props.
  prop_aggregateOpenPolicies`: for `OpenMergerBehavior` only, its three assertions on A1's cut form and A2's physical form
  now expect admitted (`=== (selected == A.OpenMergerBehavior)`); all nine assertions stay for `OpenEvaluationOrder`;
  its second comment line now reads "R7's endpoint premise is absent; only A6 retains A1/A2; controls remain." (the
  author: "to describe that scope accurately"). Accepted as a row by the owner (13:25 item 2d), on the ground of his
  ~10:05 item 2; it follows the conjunct: where the check restores a form, that assertion goes back to refused.
  **Withheld** (rows, unasked changes to existing laws with no reason given; the report says "No other line is
  intended to change"): in `prop_allNullConstructors`, `S.SumBigInteger id id` changed to `NP.bounded S.SumSaturate`;
  in `prop_decimalVerdict`, `S.decimalComparison` renamed to `S.sumDecimalComparison` (a name not in `formal/src`)
  seven times, and one input changed from `[(limit, 0), (-limit, 0)] (1, 0)` to `[(limit, 0), (limit, 0)] (1, 0)`.
  Build 8G, clean; tests 12G **335/335** (logs `[withheld: record/work/formal-agg-impure-r2-{build,test}-20261209.log]`). The removals are
  not settled until the check answers.
- **Next** (13:25 items 2e-2g). A check by Y1 and Z2, each with its own plant: YES or NO on every placement, kept and
  removed, each from a quoted sentence; on A1's cut form and A2's physical form; which sentence makes MA4's selected
  policy an open reading kept while A1's and A2's selected readings are dropped; and, for a call whose merger is not
  pure and that also falls under A5 or A6, which case a caller selects and where the layer says so (expected: a
  precondition of the layer in KNOWN-LIMITS, with a "Domain:" line at Aggregate's realignment, and no code row). Then one
  compile round: the impure Accepted branch calls `punctuationsPermitted` and `aggregateOpenShape` as the settled code
  does and differs from it only in what is removed; the four local punctuation bindings and the copied check go; the
  four guard laws stay and must still fail when the call they guard is deleted; `eventForm`'s comment "A1's cut reading
  remains in every case except A5" is brought up to date. Row K is withdrawn: a reader's refusal of a kept conjunct goes
  to the owner. The withheld comment in `aggregateCompatible` stays withheld.
- **The check** (Y1, REPORT `f12e7682…c029`; Z2, REPORT `ecb663f6…8ba4`; both
  suspect 0; result `[withheld: record/work/formal-agg-impure-check1-20261209.RESULT.md]`). Both plants caught
  (Y1: `impureCheck` `&&` -> `||`; Z2: `impureCount` `n == 1` -> `n >= 1`). Placements 1-11: YES from both. **A1's
  cut form: YES from both; A2's physical form: YES from both** (`Aggregate.md` A1 "As `Count.md` A1. Here it also arises
  when some `r_i` changes and `merger`'s result does not."; A2 "As `Count.md` A2."; no condition on the merger). Under
  term C both go back as the settled code had them. MA4 against A1 and A2: no sentence (both). Two cases in one call:
  open, said nowhere (both): for the owner. The law change: as stated (both). Y1's caveat on A1 reading (b), and
  its minor findings (the dead `eventForm` arm and stale comment after round 1, both right again after round 3), are in
  the result.
- **Round 3** (the compile round that applies the check; brief `[withheld: record/briefs/formal-agg-impure-r3-20261209-z1.md]`; REPORT
  `2136273d…5d26`, suspect 0). `Aggregate.hs` back to `e33e84a34`'s text exactly (`impureAccepted` and its bindings
  gone); `prop_aggregateOpenPolicies` back to its settled text; in `AggregateImpureMergerProps` the three `*Removed`
  laws become `*Refused` (refusal for `OpenMergerBehavior`, citing `Aggregate.md` A1/A2 and `Count.md` A1/A2), the
  other eleven kept. The author names each guard law's call: `prop_domainGuard` `domainOf input == domainOf output`
  and `prop_countGuard` `n == 1` and `prop_liveGuard` `Set.member key live` in `aggregateOpenShape`;
  `prop_controlPolicyGuard` `policy inputs output` in `punctuationsPermitted`. On `eventForm`'s comment: "accurate for
  the restored relation's form checks". **Withheld** (a row, unasked, no reason; the report says "No other line
  changes"): `prop_decimalVerdict`'s `assess [Just (1, 0), Nothing, Just (1, 0)]` lost its `Nothing` (the third
  unasked edit of that law in two rounds). Build 8G clean; tests 12G **335/335** (logs
  `[withheld: record/work/formal-agg-impure-r3-{build,test}-20261209.log]`). Net change to `formal/src` from before round 1: none.
  Four-warning scratch build at `aeecc249e`: 37/0/5/0, unchanged; the module none.
- **Guard mutants** (13:25 item 2e: each guard law must fail when the call it guards is deleted). The reviewed driver
  (`launch_formal_mutate_from_commit_v2`), run `formal-mutate-agg-impure-r3-20261209` at `aeecc249e`, six mutants of the
  dry run `[withheld: record/work/mutate-dryrun-aeecc249e-20261209.txt]`; both controls held; **6/6 KILLED**, each by its guard law (from
  `mutants.jsonl`'s failing laws): `prop_domainGuard` by `a88dfe6a87` (`Aggregate.hs:221` `&&`->`||`) and `c0bd52f40d`
  (`==`->`/=`); `prop_countGuard` by `006ada60a9` (`:232` `&&`->`||`) and `9c0078cf3d` (`==`->`/=`); `prop_liveGuard`
  by `006ada60a9`; `prop_controlPolicyGuard` by `a55a00b028` (`:354`, the `punctuationsPermitted` call in
  `formAndControls`, `&&`->`||`) and `3043d8c578` (`Contracts.hs:181` `policy`, `&&`->`||`).

## The register row, step 1 continued: Where and Select, check 1b and round 3 (laws and comments), 2026-12-09

The owner's rulings of 2026-12-09 ~12:51 item 1, 13:59 item 5 and ~14:55 item 1
(`[withheld: record/RULING-20261209-1359-agg-accepted-limit19-file-form-wsa-round.md]`,
`[withheld: record/RULING-20261209-1455-where-select-plain-copy-dry-run-coverage.md]`). Blind author, Z1.

- **Check 1b** (Y1, planted; REPORT `06f34962…14ef`, suspect 0; result
  `[withheld: record/work/formal-wsa-ws-check1b-20261209.RESULT.md]`): plant (Select's edge-input scope moved below
  `lambdaDecision`) CAUGHT; no real RED. The order YES throughout; S1 and the LINQ `select` clause only; the partial
  relation cannot break RG39 or RG40. The change stands (13:59 item 5).
- **Round 3** (brief `[withheld: record/briefs/formal-wsa-ws-r3-20261209-z1.md]`; REPORT `bd8dc9ba…76e5`, cut off inside `Select.hs`)
  and **round 3b** (brief `[withheld: record/briefs/formal-wsa-ws-r3b-20261209-z1.md]`, `Select.hs` only; REPORT `174ed5ce…4e2b`):
  check 1's nits 3 and 4 and check 1b's nit 3 as a comment (13:59 item 5a), and the partial relation's citation
  changed from RG47 to the file's own A3/A5 and "RULINGS.md RG40, Not decided" (item 5b). `prop_whereUnspecified` also
  samples an `ImpurePredicate`; `prop_whereOrdinary` samples the impure-answer, A2 and A3 relations independently (its
  `exceptional` argument becomes a sampled variable) and, with `prop_selectOrdinary`, puts `LambdaFacts False False
  False` through beside `OrdinaryLambdas`; the comments of `legacyWhere` and `legacySelect` say they are copies of the
  settled top level over live helpers; the `wherePartial`/`selectPartial` field comments say the relation is read only
  under a reached requested failure. No line of code changed.
- **Applied as returned** (the owner's ~14:55 item 1b): his reviewer measured the three files with a plain diff against
  the bundle's copies (`4b8b40e3c`'s blobs): changes only inside the three named laws, the comment line above
  `legacyWhere` and `legacySelect`, and the comment lines named for `Where.hs` and `Select.hs`. Plain copy, no apply
  script. Commit `dad96f308`. Build 8G clean (`Select`, `Where` and the law module recompiled); tests 12G **335/335**
  (logs `[withheld: record/work/formal-wsa-ws-r3-{build,test}-20261209.log]`). Four-warning scratch build at `dad96f308`: 37/0/5/0,
  unchanged. The two `lambdaDecision` guards by hand at `dad96f308`: each disabled, three named laws fail, as before
  (`[withheld: record/work/hand-mutants-wsa-guards-dad96f308-20261209]`).
- **The apply script, versions 1 to 3: never used.** Each was reviewed by Z2 before first use and found
  NOT USABLE, the plant caught each time: v1 `[withheld: record/scripts/apply_formal_wsa_ws_r3_20261209.py]`, REPORT
  `cbfbf6cd077078df5e678ed21eca7dcb8311efe3d7283e05421dc3ac8868167b`; v2 `..._v2_20261209.py`, REPORT
  `2d24bd864e7796ea36a544deaaa6f8de145e37a953fd690b4332ef65579bbb3d`; v3 `..._v3_20261209.py`, REPORT
  `d3ee6a84ea0d659771eea22a67c44a5ddd21c80b3cf5ff73a67f8afcf1db5bf5`. None wrote a file. Version 4 is for use from the
  next round, after its controls are fixed and one review (~14:55 item 1d).
- **Check 2** (Y1, planted; brief `[withheld: record/briefs/formal-wsa-ws-check2-20261209.md]`; REPORT
  `f3f92efe…cccdd`; result `[withheld: record/work/formal-wsa-ws-check2-20261209.RESULT.md]`): plant
  (`prop_whereOrdinary`'s impure predicate answering with the A2 variable) CAUGHT, both REDs; no real RED. The owner's
  question (~14:55 item 1c), a new name in a named law: YES, local names only, "no changed line defines or changes a
  top-level name". The RG5 table (13:59 5c): complete and right, YES. The lambda list (5d): complete, NO: "the 17 rows
  are rightly listed", but `GroupApply.hs` `groupAggregateFlavor` is unaccounted for under the list's own rule (to the
  register, 5d's "one found later"), the reason given for three GroupApply wrappers and for Sum's `sumIssues` and
  `sumRemaining` is not the right one, and `joinRelease`'s caller was stated backwards. The 17 go into KNOWN-LIMITS
  20-25 as stated domains. Nits for the owner (none from this round's code): `prop_selectOrdinary` still ties the impure
  answers to A5; RG47 cited at the law comments of lines 172 and 191 and in `GroupApply.hs` and `Join.hs` (RG48's
  Definitions are Join and GroupApply).
- **Accepted** (the owner's ~15:22 item 2, `[withheld: record/RULING-20261209-1522-d1-residue-wsa-accepted-rg47-empty-interruption.md]`):
  round 3 (`dad96f308`) and check 2. The row of 2026-12-08 18:45 item 4 is closed: Where and Select here, and
  `Aggregate.hs` 374-378 at `285f6a3e4`. The reader's answer on his 1c question closes it for this round. The RG47
  citations change at each module's realignment round (item 3); `prop_selectOrdinary` waits for the baseline mutation
  run on `Select.hs` (item 4); the empty interruption stays a register row (item 5).

## Slice one over the fixed scenarios: run r1 and the repeat, 2026-12-09

The owner's rulings of 2026-12-09 ~10:05 item 4 (the run first, then repeated after the code rounds and compared
scenario by scenario), ~10:38 items 1 to 3 (the runner's terms), ~12:51 items 3 and 4 and ~16:16 item 1 (version 2).
The run reads the layer at a commit; it changes nothing in `formal/`.

- **Run r1** (runner version 1, at `3f463648f`; result `[withheld: record/work/slice1-run-3f463648f-r1.RESULT.md]`):
  24 of 31 scenarios, 4 of the 8 operators (Where 7, TumblingWindowLifetime 2, Count 3, Join 12); every reached
  scenario PERMITTED under every checked combination, every altered copy NOT PERMITTED, except `Count/new-raw-touching`
  NOT PERMITTED under Count A1 (b). The owner's 12:51 item 3: not a disagreement; an expectation states its snapshots,
  and its event form is informational under an open point.
- **Runner version 2** (Y2 author; one planted review by Z1, plant caught, no real RED; result
  `[withheld: record/work/review-slice1-runner-v2-20261209.RESULT.md]`): SNAPSHOT, the run's verdict, beside FORM
  (version 1's verdict, unchanged), with the grid's completeness argument and three new controls.
- **The repeat** (runner version 2 at `3f463648f` and at `c9795ae4b`, the head when it was made; result
  `[withheld: record/work/slice1-run-v2-repeat-20261209.RESULT.md]`): at both commits SNAPSHOT is PERMITTED for all
  172 checked combinations, 0 NOT PERMITTED, 0 REFUSED, 12 NOT CHECKED under Join A8 (b); `Count/new-raw-touching`
  under A1 (b) is SNAPSHOT PERMITTED (one event over `[1,5)`), its FORM NOT PERMITTED informational. Compared line by
  line, the two commits give the same verdict on all 5,614 lines; version 2's FORM equals run r1 on all 1,678 lines.
  The code rounds between the commits change no verdict of a reached scenario. The tool's residue is KNOWN-LIMITS 32
  and 33. Next: the baseline mutation run, then the realignment (the owner's queue of ~15:55).
