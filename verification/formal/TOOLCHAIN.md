# The formal layer: toolchain and build record

The Haskell modules in `src/` are the formal layer of the definitions (slice one: the model core and the eight starred
operators). Their author is blind: it sees only the definitions, RULINGS.md, the admitted sources and its brief, and
gets back only compiler output and failing properties with their counterexamples, verbatim. No one else edits a
module. Owner's terms: `[withheld: record/RULING-20261202-1347-a1-line-formal-pinf-2b.md]` item 3 and
`[withheld: record/RULING-20261202-1402-rg22-details-haskell-go.md]` Q4.

## Versions (exact)

- GHC **9.10.3** (ghcup tag `recommended`; base 4.20.2.0, as `cabal.project.freeze` pins it. Corrected 2026-12-08:
  this line said 4.20.1.0, which the freeze file never pinned; found by another session)
- cabal-install **3.16.1.0** (ghcup tag `recommended`; Cabal library 3.16.1.0)
- ghcup: installed by the bootstrap `get-ghcup.sh` from https://get-ghcup.haskell.org, sha256
  `c85add4cdca779ea34bcbeeb3a311bbfed23fc96583311df41fe4e73554eba6d`, fetched 2026-12-02 ~14:05 PST, run
  non-interactively (no stack, no HLS, no shell-profile change) with the ghcup prefix on the build machine.
- Package index: Hackage, `index-state` 2026-12-01T00:00:00Z (`cabal.project`); every dependency version pinned in
  `cabal.project.freeze`.

## Dependencies

Definition modules: `base` and `containers` only (both ship with GHC). Test component: also `QuickCheck` from Hackage,
pinned by the freeze file. Nothing else without the owner's word. No IO in any definition module; `-Wall -Werror`.

## Language (the owner's term of 2026-12-08 ~19:46, item 1)

`[withheld: record/RULING-20261208-1946-gadts-warnings-batch5-plan.md]`. The formal layer is Haskell2010
plus `GADTs` in `src/Trill/Formal/Aggregate.hs`, `src/Trill/Formal/GroupApply.hs` and
`test/Trill/Formal/AggregateProps.hs`, for the types that use it today: `Positions` and `AggregateCall`
(Aggregate.hs), `GroupProjection` (GroupApply.hs), `PackedPositions` (AggregateProps.hs). The session checked that
these four are the only types declared in GADT syntax in those modules (at 989669dbd). It is not taken out in the
realignment. No new use of it, and no other language extension, without the owner's word. `GADTs` also sets
`MonoLocalBinds` and `GADTSyntax` in those modules: the GHC 9.10.3 User's Guide, `exts/gadt.rst`, "Implies
:extension:`GADTSyntax` and :extension:`MonoLocalBinds`."

## Warnings from batch 5 (the same ruling, item 2)

Batch 4 finishes on `-Wall -Werror`. From batch 5 the term is `-Wall -Wmissing-export-lists -Wpartial-fields
-Wredundant-constraints -Wunused-packages -Werror`. Before the build file changes, a scratch build on a copy with the
four on, with the count of errors for each warning in each module, goes to the owner. Fixes: a redundant constraint is
removed from the signature (no dead binding, no `-Wno-` flag); a definition an export list leaves unused is reported to
the owner with the rule it cites, neither deleted nor exported only to silence the compiler; no suppression flag in
any module without his word.

**When the build file changes** (the owner's ruling of 2026-12-09 ~09:27 item 5,
`[withheld: record/RULING-20261209-0927-batch4-close-equivalence-build-realignment.md]`). The scratch build of 2026-12-09 at
312c458e3 (`[withheld: record/scripts/scratch_warnings_batch5_20261209.py]`; `[withheld: record/work/scratch-warnings-b5-312c458e3-20261209/COUNTS.md]`)
reported 36 missing export lists, 5 redundant constraints (Count 2, Join 1, Select 1, Sum 1), no partial field and no
unused package. The build file changes once, to the term above, when a scratch build with the four on reports nothing.
Until then, from batch 5, every round's build step also runs that scratch build on a copy, and a round is not
committed with a warning from the four in a file it wrote or realigned. The five redundant constraints are removed in
their modules' realignment rounds.

## Building on the build machine

No shell profile sets PATH; use `python3 -I [withheld: record/scripts/hs_20261202.py] <this folder> cabal ...`,
which sets PATH, `CABAL_DIR=<the ghcup prefix>/cabal` and `TMPDIR=<the ghcup prefix>/tmp`, inside a memory-capped
scope (8G for a build, 12G for a test run).

## CI

None yet: nothing is added to any pipeline until `verification/` is pushed. The planned route is a pinned Haskell
container image on the GitLab runners (owner, 2026-12-02 14:02, Q4 note 8).
