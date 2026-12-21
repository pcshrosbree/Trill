# Trill operator definitions and their formal layer (snapshot 3)

This folder publishes part of an independent verification of Trill's operators.

## 1. What this is

Written definitions of 37 Trill operators and policies in Trill's temporal model, with the rulings that bind them
(`definitions/`). Each definition was checked against the allowed sources by independent AI model families. A
Haskell formal layer (`formal/`) states part of the definitions as executable laws.

What a reader can verify here: the snapshot's hashes (`PROVENANCE.md`), the build, and the laws. What a reader cannot
verify: the checks by the model families, because their records are not published.

## 2. Status

Slice one. All 40 definition files are published, and all 40 are pinned by pin aw, which was the newest agreed pin
when this snapshot was built. The formal layer covers the model core and 8 operators: Aggregate, Count, GroupApply, Join, Select, Sum, TumblingWindowLifetime, Where. `PROVENANCE.md` has the
table, file by file.

Snapshot 3 updates the definitions only. The definitions are as of commit `17f9e4337eb2b00787fdb7baa37ee17bf1e312d6` (pin aw). The formal layer
(`formal/`), `PROCESS.md` and `SOURCES.md` are at snapshot 1's state, from source commit `94ba5aafabf9af118a4e9cc9c52c41e6a98823f0`; they do not follow
the definitions at pin aw, so a definition sentence that a law cites may no longer stand as cited. Three lines of `PROCESS.md` name the guides' new folder; `PROVENANCE.md` says why.

- Snapshot 1: fork commit `bb3aff25b8fb9b8e4d84831c755ac8ebd034c60b`, tag `verification-snapshot-1`.
- Snapshot 2: fork commit `3ce586f8c6d21640c0e5cfb45255dbdea751adbb`, tag `verification-snapshot-2`.
- Fork commit this snapshot sits on: `001d8b86d80ed4558b3d3ce9f618e71baffd2c5b`.
- Upstream Trill commit the sources were read at: `b3d6b9bb48fad935d3a862ef0a0b072b80a647fb`. `SOURCES.md` names it as upstream `b3d6b9b`, with fork
  master `78f9aca` for the documentation.
- Source commit (the formal layer, `PROCESS.md`, `SOURCES.md`): `94ba5aafabf9af118a4e9cc9c52c41e6a98823f0`. Definitions commit: `17f9e4337eb2b00787fdb7baa37ee17bf1e312d6`. Both are in a
  private repository.

## 3. What it does not claim

- It is not a proof of Trill.
- No result here says a Trill run is right or wrong; those records are held back.
- The definitions are rulings made for this work where the sources leave a point open. They are not Microsoft's
  specification.

## 4. Build and run

GHC 9.10.3 and cabal-install 3.16.1.0. The package index is pinned by date in `formal/cabal.project`, and every
dependency version in `formal/cabal.project.freeze`. The laws depend only on `base`, `containers` and QuickCheck.

    cd verification/formal
    cabal build
    cabal test

The clean-copy run of snapshot 1's formal layer, published here unchanged, ran 335 laws; all 335 passed.

## 5. Licence

This work's own licence is MIT: see `LICENSE` in this folder. The work is independent and is not affiliated with or
endorsed by Microsoft. Quoted documentation and papers remain their owners' and are named in `SOURCES.md`. The
repository's top-level LICENSE is untouched.

## Names and withheld files

Names of people, AI models, working sessions and machines are replaced; see `PROVENANCE.md`. Most citations of files
that are not published read `[withheld: ...]`, and `WITHHELD.md` lists every citation so marked. Some names of
unpublished files, such as review records and pin files, are left as written and are not listed.
