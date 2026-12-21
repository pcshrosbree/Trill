# Provenance

- **Source commit:** `94ba5aafabf9af118a4e9cc9c52c41e6a98823f0` (snapshot 1's source), in a private repository. The file list outside `definitions/`, and the content of `formal/`, `PROCESS.md` and `SOURCES.md`, come from it. **Definitions commit:** `17f9e4337eb2b00787fdb7baa37ee17bf1e312d6` (pin aw), in the same repository: the file list and the content of `definitions/` are read at it. A reader can check this snapshot's own hashes, but not the source's.
- **Snapshot 3: the definitions only.** Snapshot 1 is fork commit `bb3aff25b8fb9b8e4d84831c755ac8ebd034c60b`, tag `verification-snapshot-1`; snapshot 2 is fork commit `3ce586f8c6d21640c0e5cfb45255dbdea751adbb`, tag `verification-snapshot-2`. The formal layer, `PROCESS.md` and `SOURCES.md` are at snapshot 1's state and do not follow the definitions at pin aw, so a definition sentence that a law cites may no longer stand as cited.
- **Changes from snapshot 2 outside `definitions/`:** `PROCESS.md` (lines 70 to 72, the guides' folder). Of the other files outside `definitions/`, those copied from the source are byte for byte as snapshot 2 published them; `README.md`, `LICENSE`, `PROVENANCE.md` and `WITHHELD.md` are generated for this snapshot.
- **The guides' folder:** the three Trill guides that `PROCESS.md` cites moved on the fork from `Documentation/` to `docs/microsoft-guides-2018/` with their bytes unchanged (each has the same git blob at fork master `78f9aca` and at the fork commit this snapshot sits on), so `PROCESS.md`'s three lines that cite them (lines 70 to 72) name the new folder, while `SOURCES.md` names the old folder at commit `78f9aca`, where the extracts were made.
- **Withholding pass:** before the other passes, every included text went through a pass that withholds passages reporting what the engine did: cuts of known passages, and a line check whose 34 flagged lines outside `definitions/` were reviewed and are allowed as they stand. It cut nothing. Commit ids are not cut: they are left as snapshots 1 and 2 published them.
- **Contents:** the files selected from `verification/` (`definitions/` at the definitions commit; `formal/`, `PROCESS.md` and `SOURCES.md` at the source commit), scrubbed for export, plus four generated files (`README.md`, `LICENSE`, `PROVENANCE.md`, `WITHHELD.md`).
- **Fork commit it sits on:** `001d8b86d80ed4558b3d3ce9f618e71baffd2c5b`. **Upstream commit the sources were read at:** `b3d6b9bb48fad935d3a862ef0a0b072b80a647fb`.
- **Names replaced:** the person who directs the work is "the owner". The AI models are named by family and member: family Y (Y1, Y2, Y3), family Z (Z1, Z2), family U (U1). Working sessions are "the verification session" or "another session"; machines are "the build machine" or "another machine". Most citations of unpublished files read `[withheld: <path>]` (in the branch) or `[withheld: record/<path>]` (in no repository), and `WITHHELD.md` lists every citation so marked; some names of unpublished files, such as review records and pin files, are left as written and are not listed. The toolchain's install folder is "the ghcup prefix".

## Pin aw

Pin aw was the newest agreed pin of the definitions when this snapshot was built (`reviews/definitions/AGREED-ingress-20261221aw-2fam.sha256`, withheld). It hashes 40 definition files, as at commit `17f9e4337eb2b00787fdb7baa37ee17bf1e312d6`; every one of the 40 hashes equals the file's sha256 at the definitions commit (column "Source sha256" below).

## Status of the 40 definitions

A definition counts as formalised when `formal/src/Trill/Formal/` has a module of the same name (Sum also by SumNumeric); `_temporal-model.md` is the model core (Types, Model, Contracts, Encoding, Progress, Punctuation, as `formal/ROUNDS.md` names batch 1). This is slice one as `formal/TOOLCHAIN.md` states it: the model core and the eight starred operators.

| Definition | In pin aw | Formalised in `formal/` |
|---|---|---|
| `definitions/Aggregate.md` | yes | Aggregate |
| `definitions/AlterEventDuration.md` | yes | no |
| `definitions/Average.md` | yes | no |
| `definitions/Cache.md` | yes | no |
| `definitions/Chop.md` | yes | no |
| `definitions/ClipEventDuration.md` | yes | no |
| `definitions/Count.md` | yes | Count |
| `definitions/Detect.md` | yes | no |
| `definitions/ExtendLifetime.md` | yes | no |
| `definitions/FlushPolicy.md` | yes | no |
| `definitions/GroupApply.md` | yes | GroupApply |
| `definitions/HoppingWindowLifetime.md` | yes | no |
| `definitions/Ingress.md` | yes | no |
| `definitions/Join.md` | yes | Join |
| `definitions/LeftOuterJoin.md` | yes | no |
| `definitions/Max.md` | yes | no |
| `definitions/Min.md` | yes | no |
| `definitions/OnCompletedPolicy.md` | yes | no |
| `definitions/PercentileContinuous.md` | yes | no |
| `definitions/PercentileDiscrete.md` | yes | no |
| `definitions/Pivot.md` | yes | no |
| `definitions/PointAtEnd.md` | yes | no |
| `definitions/RULINGS.md` | yes | no |
| `definitions/Reduce.md` | yes | no |
| `definitions/RepetitiveHoppingWindowLifetime.md` | yes | no |
| `definitions/Select.md` | yes | Select |
| `definitions/SelectMany.md` | yes | no |
| `definitions/SessionTimeoutWindow.md` | yes | no |
| `definitions/SetProperty.md` | yes | no |
| `definitions/ShiftEventLifetime.md` | yes | no |
| `definitions/Sum.md` | yes | Sum, SumNumeric |
| `definitions/TimelinePolicy.md` | yes | no |
| `definitions/TopK.md` | yes | no |
| `definitions/TumblingWindowLifetime.md` | yes | TumblingWindowLifetime |
| `definitions/Union.md` | yes | no |
| `definitions/Unpivot.md` | yes | no |
| `definitions/Where.md` | yes | Where |
| `definitions/WhereNotExists.md` | yes | no |
| `definitions/_inexact-compare.md` | yes | no |
| `definitions/_temporal-model.md` | yes | model core: Types, Model, Contracts, Encoding, Progress, Punctuation |

All 40 are published.

## Files

Source sha256 is the file as read: at the definitions commit for `definitions/`, at the source commit for the rest; snapshot sha256 is the file here. The generated files have no source; this file cannot list its own hash.

| Path | Source sha256 | Snapshot sha256 |
|---|---|---|
| `PROCESS.md` | `f3934f5d7b7b191cea93fd2a4132ebc78d4f59779f12602be8e3ddbdedcc98ea` | `d7811c4b84544bc7aed66b2d412e6a267feb161762414f5718f61d7067ed3941` |
| `SOURCES.md` | `91ed94008664121dbea3cbb83ead9aec876ff569bb70b62201c15490dbf7c741` | `98c2de34a928b64b2ab7046cdb81b03329e547f868223c49bf5cd1c649caf59f` |
| `definitions/Aggregate.md` | `619ae4fed27b46de402c5436a49e3f33f9c668548c06d76b0e27f3d7ba7bd789` | `96ffe28e986c2cd87c005dd99f6ae84c506907f16df9939249c637d339780baf` |
| `definitions/AlterEventDuration.md` | `4fc9e1c27049a02febba6bd6dc8cbf1faff4fc788c5d6b39d903bd19bb631126` | `bf4587511089acd7bb574e6abb902ac0ec4cec546b9b03709e9dcfe85f0b0e45` |
| `definitions/Average.md` | `fc393312819a2e59ac50c0e0067227547f4f3cf9bae671999679475b179bcd71` | `e55ad331f35dc1bbe4e94a8d33ff1cee3a1ea383b9aa309f8b5848368015cbea` |
| `definitions/Cache.md` | `17aa1f6bdcee63f57c3ea7aa662cd9efed4e8f6ab521bad6c500fbe039630062` | `71fac683610d9cd33effebe4f1975d7af34452c74789bf181c54ee82dda8dc44` |
| `definitions/Chop.md` | `7bdbc6453ed26ecdbfa7a0a8e61dac0d76f8468659836d9f2c0f8a487f7cfce1` | `7bdbc6453ed26ecdbfa7a0a8e61dac0d76f8468659836d9f2c0f8a487f7cfce1` |
| `definitions/ClipEventDuration.md` | `fb99676814fbf2142bbf49bb6a8987a1e567c0bf7f36f08606c299de45b54e1e` | `77249e092c1034a15c1d4b84f88b437457fa928ca9912ac86164767dfa577ed1` |
| `definitions/Count.md` | `1d5640eb1e4819599561b4a8555e38e3140e316c46f64c545723528c17804ee7` | `bc7f6d437e38e46d79ced21ff13341747ba56657d947d9abfd34b3433960003e` |
| `definitions/Detect.md` | `d1919c1f2e0b36ef94d648273db5f63dbd2cbe179f50388bbd6ee2742ecce3ae` | `ca0c99a738178242010c9d8006604287c4b40e28ed63a0a312da86a7a53bf140` |
| `definitions/ExtendLifetime.md` | `0b7642ca4d6325f1a13d274eb5be07f5dd7a9df77098fb5d6b7644cee03d08f4` | `0b7642ca4d6325f1a13d274eb5be07f5dd7a9df77098fb5d6b7644cee03d08f4` |
| `definitions/FlushPolicy.md` | `c6208c50ed860a35876f803790e433b82826b6e184243a695a32aaa5cb031fb6` | `5599a5c1c2d3864d963b66d7c232489924a0001cb2498e605cd211255e27f34f` |
| `definitions/GroupApply.md` | `e31498c47b21fb5e28284f168f8b654a73ecea47552ebfdc3442a665821da8f6` | `9dfe2b513b5335c306bf3fc53d5f03c7ecfb2a88949ff509e2d5733de3481b70` |
| `definitions/HoppingWindowLifetime.md` | `5e5081764b668aa243cb7d652f31900238b2c43b447c7c72aa7a035890c42812` | `c82d4e5ea92643f446599c17286ee64169babeef99a4165e932d2343b23e15ff` |
| `definitions/Ingress.md` | `ae0380d355daf853ed4ee5e79dc52c97b8015764a6c678b10cb888f77dbf513a` | `89474e81108c4b708f9704a1b4e61546c80321ee0ad377f6bd57d1be40e90df7` |
| `definitions/Join.md` | `d923209bd6a7f0790df8cdd1d9f88d15dcf3e939e9a20679461c9b0907240242` | `deb79314eff4719429ae733bae4eca604e1e2cb52f2c8c0914fd69694a01d87a` |
| `definitions/LeftOuterJoin.md` | `6f6ae44c6afeecc315fb955b4bab12b24f0a9fd39da392a2b39ff82be411b101` | `6f6ae44c6afeecc315fb955b4bab12b24f0a9fd39da392a2b39ff82be411b101` |
| `definitions/Max.md` | `caa4890a4dc6824103ea00cbd5c91dd06dc77ff5b7fc77c83cd85d2e8cb3c848` | `db6deb62d107b5663d37a6884d7cc73b4704ca60892e2cdacf626e2f25893497` |
| `definitions/Min.md` | `2f8fd7896220909e0b7515b82c9c65d5b5e97dab472cf218760fae7d7a969c00` | `c09a4fcc96cf7dda7ee78e35d2e26c1ff444c4a2d3ed891ba9485fe825939e08` |
| `definitions/OnCompletedPolicy.md` | `18bd6fe16fd441bc50ba8ef4ccdff61b521883e30b56a48e16158f7a783babad` | `313655f9abe0e9e3f639352419cd4884d2bff345de947308d2a1cd9179d8ab0c` |
| `definitions/PercentileContinuous.md` | `0773ba0e90b9f8849b8826e957fca89fe8d648248243a606b56facd67518a4a0` | `044d184d43eee33b7f4487b3a807dda2f2c798f80b7e335324279b8d4071e8aa` |
| `definitions/PercentileDiscrete.md` | `3f1524ce075183a19d31e1fa7eb202b73e7a55accc5db9f822bebe370faaafb7` | `55ff7ad6fe4e528187e4b49521f4fbd3909689053d49ecec19904cebd500dc98` |
| `definitions/Pivot.md` | `7ef5147e1edae1d7aef1bc8a12a81d997cb3b2fb63e0765194a9c0e3f65190bc` | `5c1efbe359faf63ac07dfb34fb5eec8a169eb070c45e1867454104d465f54499` |
| `definitions/PointAtEnd.md` | `a4fa8983b97983d6e6a91bff0c6e0e17e51505ba276a63923b4bf0a4398d0327` | `544fd54d6f37af1a90e14eeff0a010a6f31ba82fa7d8d474558c1009375cbf60` |
| `definitions/RULINGS.md` | `328bccf5ac7c3223e5711b738d4d5d3f62ca9e0ef2e7e14b84614e86a69fffd5` | `93eabd98e67a2c2c55abba056e29b69b0fd79534eb64402ad71376aef405d0fc` |
| `definitions/Reduce.md` | `28755dc47e5620564996220d023e8061321536383e6bb07f51f898f4c16198df` | `28755dc47e5620564996220d023e8061321536383e6bb07f51f898f4c16198df` |
| `definitions/RepetitiveHoppingWindowLifetime.md` | `df23d8cd49cd3cfe15da421bd33d2cbf70ad0d95bc808a91890fd8fa79b22b18` | `df23d8cd49cd3cfe15da421bd33d2cbf70ad0d95bc808a91890fd8fa79b22b18` |
| `definitions/Select.md` | `0d82badb32e0dd3bf62654a02a53e60c8b12519221deba03429190efbc78ec24` | `2b6e914f704e38fc3d282fa876ecb79628526d0f6a6f24389831a7bfe447960c` |
| `definitions/SelectMany.md` | `df8423d8dd358703aea5cd32c347edfdabb87785187285fc1abb94f6988c490f` | `f8461af5e663667908992fa7019b0014eb328f64cda29e4f0e91c76f0f3a3e8c` |
| `definitions/SessionTimeoutWindow.md` | `6aeff506642570d0d3ee5d0f893d877f6016619a0f37079ca1c396cf416fa7e9` | `b5709c69def81dd5e89c46c5131842763814bd62039288bbd23e240534558f6c` |
| `definitions/SetProperty.md` | `b7d4be6ed0bd6ca1a14d81fa7f34014cc5a97e6de89a59286c29c2c30e47887c` | `b7d4be6ed0bd6ca1a14d81fa7f34014cc5a97e6de89a59286c29c2c30e47887c` |
| `definitions/ShiftEventLifetime.md` | `d0bc4271d31cf12372c8facaf1b3d476f676ab8e7e20d3ea688211e600d50c08` | `dc890953d303dfe53ef519064626ed7f64f4a8a466894982c8af7686d23589ef` |
| `definitions/Sum.md` | `780eb4af06747fceb9182cf5419536ae50a2f9cbefc1cdff3810f27ce5a4ae1b` | `0ff49e99bee369baee4890a0300737929176f1bf3e4d560277265772cb9eddd0` |
| `definitions/TimelinePolicy.md` | `20ecbf79f9c663f3a7bb519ad5142e94ff84f6ea7dc8df516208919e8e6f0475` | `55c36b03b9450d116876ea1b69ba4d1ba62cd1f7a93204ef917dd170cf6dc758` |
| `definitions/TopK.md` | `a90c7228ca7df92c805bbb1d34aafc901ae6363725f3dfc5b9afa8ac7a64459e` | `b21cc6be892d13ab1267de0c6e5492d0bf7f45d96760674043639746571e7884` |
| `definitions/TumblingWindowLifetime.md` | `b273be33f8618cb3a5e0b9178eaf9e5728c945ec49926d09ef393a277915717b` | `8a54c848ddcdb1c432951b3c1c9b1d687eabbde39f4cad6a2640362ac0301a3d` |
| `definitions/Union.md` | `385559ac8a161996440ee9f178f019cfcd0630446a9be6a751af51332b5f0378` | `fc6ef9cad14c846a4d8ad3ca9f51f3cb9982be40795c99620ab70709fa1ed75e` |
| `definitions/Unpivot.md` | `82587930a186d746d9cc0044984be49d881145eabaf709f0a41d7d01ce0bb630` | `82587930a186d746d9cc0044984be49d881145eabaf709f0a41d7d01ce0bb630` |
| `definitions/Where.md` | `d16a27d9979093db9f289817d18f1791ec816b8e549cac91f59370591ca3b2e5` | `affa6bf256396fc381d9264e2669cdbd6ee7bb1ceaee032e051410d7dc9dd44b` |
| `definitions/WhereNotExists.md` | `0ab60c362f6bcca02ee082f049afc2216cfc69403f089555fecad416d1b4233d` | `76fbbbd6e035afdeb9b59159bd9b45c6bd8cc4dafca4d1eaaae98fa4abed7b08` |
| `definitions/_inexact-compare.md` | `487cc8a5b51324255be336e535b3a198cec8c4ed0acf4d82eb5468fe04777c03` | `000ccf6575675d93c5e98d343410e80dd5fa3ce31be96a8a3913128a1b7d8880` |
| `definitions/_temporal-model.md` | `e18fb83bbe3e5c2ef65a617d7167af071684401e9527723caec69cf17c437542` | `ca4553990515bea6b231f630e99eb3c421073cf798cecd7688c46ba06cc43f60` |
| `formal/.gitignore` | `a1f334590a084c57239655f5ff6d8e011d6e73dfc873aaf7cd081953c426d927` | `a1f334590a084c57239655f5ff6d8e011d6e73dfc873aaf7cd081953c426d927` |
| `formal/KNOWN-LIMITS.md` | `943552c4b817707fdbb75ac16b48c34eb3ed89150cfc5f10a6a62c5d6a944840` | `1d13890bb69f8330c0a1c3772143e3a08548ebba6f8aa783e73b8512a2c16ee5` |
| `formal/LEFT-OUT.md` | `ae8de52e66a94133eaf80b9f6cb56dd301826abfe28e3bdc6db4b1ec596e0dd3` | `a445cf3a3e4413a5a481d1c442b50080958b7183789f43015aa199b14d2d187f` |
| `formal/ROUNDS.md` | `e72188e0cda3a75196775429c10384985e1c2522e36acbcb72c9152d6856abae` | `ee001deade407d5a72c58b0117e5a0eaeb7236f538f9c21506ffb9b0c8f5fced` |
| `formal/TOOLCHAIN.md` | `011db36cd318fbdbdef3b9d3a17354c7311850b2d136e7bca93ed0745ba3dbc3` | `bd2ac76f5cf27c1fba157941823bdecd22cebd1a7c12abca05754a72eeb37108` |
| `formal/cabal.project` | `d6dfce8a902c31d05282b9094d33391a3f4a2221bdd949b98e86be20272d61d5` | `629b48bd0f88be38cabbd7e2c66e29c7c5e08324f79ed02ff33ba46f8be2c760` |
| `formal/cabal.project.freeze` | `c2328f32e9ce68f117ba533e85610e2464d8a8d75967158f91d47c9a1cbc2525` | `c2328f32e9ce68f117ba533e85610e2464d8a8d75967158f91d47c9a1cbc2525` |
| `formal/src/Trill/Formal/Aggregate.hs` | `a815da6223969a968bc96fb4b57bb672948cc604d01b4a0903f453d3e953063f` | `a815da6223969a968bc96fb4b57bb672948cc604d01b4a0903f453d3e953063f` |
| `formal/src/Trill/Formal/Contracts.hs` | `b827664929a78ccb600a1334c2466d3429790199ec297866a6136658d632d665` | `b827664929a78ccb600a1334c2466d3429790199ec297866a6136658d632d665` |
| `formal/src/Trill/Formal/Count.hs` | `0b37ac69a7d1b5611a4fae765e809672ba9275722979ba5ad6a130ec60d6b075` | `0b37ac69a7d1b5611a4fae765e809672ba9275722979ba5ad6a130ec60d6b075` |
| `formal/src/Trill/Formal/Encoding.hs` | `6701267c0d31e363b36c16aadeff82910387ba7157e39a384d6403054f9ce003` | `6701267c0d31e363b36c16aadeff82910387ba7157e39a384d6403054f9ce003` |
| `formal/src/Trill/Formal/GroupApply.hs` | `f913e4396ebb76a8b4239d55daf7351fca1194234b9746c18f23f0786868b54d` | `f913e4396ebb76a8b4239d55daf7351fca1194234b9746c18f23f0786868b54d` |
| `formal/src/Trill/Formal/Join.hs` | `32898b66f9e27de136e0a6f69811811aeec42ce93dd2434389fb9e5b8e3d5bbd` | `32898b66f9e27de136e0a6f69811811aeec42ce93dd2434389fb9e5b8e3d5bbd` |
| `formal/src/Trill/Formal/Lambda.hs` | `b8199c59e1d4f33418bc963b377341c49a35dcb6960aa4dbf346812058b34376` | `b8199c59e1d4f33418bc963b377341c49a35dcb6960aa4dbf346812058b34376` |
| `formal/src/Trill/Formal/Model.hs` | `0bfae3448841283e83249c9281cedaf9e3aeb305498b10d655e5eb1347d51fbd` | `0bfae3448841283e83249c9281cedaf9e3aeb305498b10d655e5eb1347d51fbd` |
| `formal/src/Trill/Formal/Progress.hs` | `57585390412cbf48fdd5428d511091d4bc7ee7426e391d05c7cc19f6c5684070` | `57585390412cbf48fdd5428d511091d4bc7ee7426e391d05c7cc19f6c5684070` |
| `formal/src/Trill/Formal/Punctuation.hs` | `4e468c4686e2575d767b991b7c2042a71833d74e22043aa81419b5978fa7316e` | `4e468c4686e2575d767b991b7c2042a71833d74e22043aa81419b5978fa7316e` |
| `formal/src/Trill/Formal/Select.hs` | `a727721ce82ba3aec494cf9f5daa77a784acd39fd78c0ac91f91c30a246cff5f` | `a727721ce82ba3aec494cf9f5daa77a784acd39fd78c0ac91f91c30a246cff5f` |
| `formal/src/Trill/Formal/Sum.hs` | `6af86b4a7b531e48c34b6da28f2104d071f8b4bd147d578386af20af2ff490f9` | `6af86b4a7b531e48c34b6da28f2104d071f8b4bd147d578386af20af2ff490f9` |
| `formal/src/Trill/Formal/SumNumeric.hs` | `4c1a321471550e152c84fc42d35ad51109bef4d1ddf5dbe9743840f7b54d2167` | `4c1a321471550e152c84fc42d35ad51109bef4d1ddf5dbe9743840f7b54d2167` |
| `formal/src/Trill/Formal/TumblingWindowLifetime.hs` | `e34ad1dd92950789ef25e1d202d23f957c351bd04f6a635bb94319e910b4b90d` | `e34ad1dd92950789ef25e1d202d23f957c351bd04f6a635bb94319e910b4b90d` |
| `formal/src/Trill/Formal/Types.hs` | `cc6b0ef7ff00f9b2b04bdd7b0ad05539a12cd747503557a02d5065092f86c7fc` | `9268763a4490564f7af6436adaf29881fa28d820760f698c61f8da90ab823e0d` |
| `formal/src/Trill/Formal/Where.hs` | `0c8883ae04beac65dde658b267df44ba7b37b3ba9157f0e9cac96362a3935a43` | `0c8883ae04beac65dde658b267df44ba7b37b3ba9157f0e9cac96362a3935a43` |
| `formal/test/Main.hs` | `420fbc1561764722e3fbd073be52035d36150d4eed9c22148844c0d0a13b5a29` | `420fbc1561764722e3fbd073be52035d36150d4eed9c22148844c0d0a13b5a29` |
| `formal/test/Trill/Formal/AggregateImpureMergerProps.hs` | `66c14a983aa435548b657c2f904ed663ce4d99ffb86923c4ecb28b76dfdc3e80` | `66c14a983aa435548b657c2f904ed663ce4d99ffb86923c4ecb28b76dfdc3e80` |
| `formal/test/Trill/Formal/AggregateProps.hs` | `9424a7d3657f35faae7dcc801e7a67918c2ecca6d627ba7612e9d9c036ac37c1` | `9424a7d3657f35faae7dcc801e7a67918c2ecca6d627ba7612e9d9c036ac37c1` |
| `formal/test/Trill/Formal/Batch3Props.hs` | `1b81d8dbec4390cdb944d955e4b81f75818e28dd2bca3d42d28c8f2c797d09c4` | `1b81d8dbec4390cdb944d955e4b81f75818e28dd2bca3d42d28c8f2c797d09c4` |
| `formal/test/Trill/Formal/BoundaryProps.hs` | `68fa59f9060732524b11e302b8563fb4eb4813b564f0437e20419e9803eaea0f` | `68fa59f9060732524b11e302b8563fb4eb4813b564f0437e20419e9803eaea0f` |
| `formal/test/Trill/Formal/ContractsProps.hs` | `7a0dfac5c608932a1d317e19551ab32b830d09300ce07e0a9d717c6490be8da8` | `7a0dfac5c608932a1d317e19551ab32b830d09300ce07e0a9d717c6490be8da8` |
| `formal/test/Trill/Formal/CoreProps.hs` | `57f901d4d94e84c474f0096bedd5523a3ee8b11c1707442a629262d58188a351` | `57f901d4d94e84c474f0096bedd5523a3ee8b11c1707442a629262d58188a351` |
| `formal/test/Trill/Formal/CountProps.hs` | `399f534c72253a6332542049a84a282ab768449466db21033223072da773f19c` | `399f534c72253a6332542049a84a282ab768449466db21033223072da773f19c` |
| `formal/test/Trill/Formal/GroupApplyProps.hs` | `5412a2e1d3ecc6483b087e49d3f920fae5fc889443b930eea26a6c82d31cdb25` | `5412a2e1d3ecc6483b087e49d3f920fae5fc889443b930eea26a6c82d31cdb25` |
| `formal/test/Trill/Formal/GroupApplyRound4Props.hs` | `53638ca07fa415eb190578beecad4c1201cf117ebe23b7a381d5716f497046c8` | `53638ca07fa415eb190578beecad4c1201cf117ebe23b7a381d5716f497046c8` |
| `formal/test/Trill/Formal/GuardProps.hs` | `d3672792984ee523cfdb0d16b4f3b4685a30198a605d3c1c23bcbf3fb261a9f3` | `d3672792984ee523cfdb0d16b4f3b4685a30198a605d3c1c23bcbf3fb261a9f3` |
| `formal/test/Trill/Formal/JoinProps.hs` | `f50c3400584b90c417d9a87e0c1de17f384d5b2f73d597ce2a58e7a12e041927` | `f50c3400584b90c417d9a87e0c1de17f384d5b2f73d597ce2a58e7a12e041927` |
| `formal/test/Trill/Formal/PinIProps.hs` | `445a1597fc0405e34efd54218248f796322f4c03092f8c581c016808b168b4fa` | `445a1597fc0405e34efd54218248f796322f4c03092f8c581c016808b168b4fa` |
| `formal/test/Trill/Formal/ProgressProps.hs` | `fd210c5b34deb0be3d913c3d7c1abe957a7b42b20c2008241647b8d923b77139` | `fd210c5b34deb0be3d913c3d7c1abe957a7b42b20c2008241647b8d923b77139` |
| `formal/test/Trill/Formal/PunctuationProps.hs` | `be78d7713bca38eda6071c0b8492e388327422d11a51c4412832455bb9a3b553` | `be78d7713bca38eda6071c0b8492e388327422d11a51c4412832455bb9a3b553` |
| `formal/test/Trill/Formal/RevisionProps.hs` | `ff7012c9b71e56c9ba0c9f5b73df0fb59ac7da840affc4ad847991e1d8237aad` | `ff7012c9b71e56c9ba0c9f5b73df0fb59ac7da840affc4ad847991e1d8237aad` |
| `formal/test/Trill/Formal/Round10Props.hs` | `7a377c1cc97c71647e42aee0bb6fd4a0d26a5be30680ae0f8a03d76c2a7f61f8` | `7a377c1cc97c71647e42aee0bb6fd4a0d26a5be30680ae0f8a03d76c2a7f61f8` |
| `formal/test/Trill/Formal/Round12Props.hs` | `6654b27d0210ef939c2c53d4dc9dca6595f593e89c54b901ee1a7555e553555c` | `6654b27d0210ef939c2c53d4dc9dca6595f593e89c54b901ee1a7555e553555c` |
| `formal/test/Trill/Formal/Round13Props.hs` | `460c5ff247d9cb9a4fafe982a19e0dc133033514425baa62343a91f122e141d6` | `460c5ff247d9cb9a4fafe982a19e0dc133033514425baa62343a91f122e141d6` |
| `formal/test/Trill/Formal/Round15Props.hs` | `dd711355915f2fa4e41e21ed809d107a88e28040817fa12e9784b95c788fb07d` | `dd711355915f2fa4e41e21ed809d107a88e28040817fa12e9784b95c788fb07d` |
| `formal/test/Trill/Formal/Round16Props.hs` | `9d9f68c991fe2e29e76d02dbfc9e33e3b9643cdf03072256781fc3f8cfd75a5e` | `9d9f68c991fe2e29e76d02dbfc9e33e3b9643cdf03072256781fc3f8cfd75a5e` |
| `formal/test/Trill/Formal/Round17Props.hs` | `e2255d3495a2499f391c505aa94dea7b8556be376ea118ce257aa1b51c72f841` | `e2255d3495a2499f391c505aa94dea7b8556be376ea118ce257aa1b51c72f841` |
| `formal/test/Trill/Formal/Round18Props.hs` | `0fce033e9b7c2d5a34762ddca6a4408e5f6f3ebe79bd851d638183f61eae8980` | `0fce033e9b7c2d5a34762ddca6a4408e5f6f3ebe79bd851d638183f61eae8980` |
| `formal/test/Trill/Formal/Round19Props.hs` | `ab6e0b51d6dc10ced7fb55a47bac6473355c0e4e0f9444fb3d13952f13bb97f0` | `ab6e0b51d6dc10ced7fb55a47bac6473355c0e4e0f9444fb3d13952f13bb97f0` |
| `formal/test/Trill/Formal/Round20Props.hs` | `652476d6c2bd85f0aec7146488b6daa25f10f96f49a22b29642148acc01237a0` | `652476d6c2bd85f0aec7146488b6daa25f10f96f49a22b29642148acc01237a0` |
| `formal/test/Trill/Formal/Round21Props.hs` | `18f502f6c49b518206d95dde3a8b8a10be80878a911c32188cbf8eae195bfb4d` | `18f502f6c49b518206d95dde3a8b8a10be80878a911c32188cbf8eae195bfb4d` |
| `formal/test/Trill/Formal/Round22Props.hs` | `6f8b1e1e4d8fc85d46348f902e40cb3a4664cf490e0b2477db5bb08ab4ee5eb7` | `6f8b1e1e4d8fc85d46348f902e40cb3a4664cf490e0b2477db5bb08ab4ee5eb7` |
| `formal/test/Trill/Formal/Round6Props.hs` | `8a190a2223f15619d6279956a2760cc80606c1e800067d3dff2aa5e2071e748d` | `8a190a2223f15619d6279956a2760cc80606c1e800067d3dff2aa5e2071e748d` |
| `formal/test/Trill/Formal/Round7Props.hs` | `097d446b50ce252c151929285a652c5fee12da8aa77df3f6b13a4ededbf5ff8e` | `097d446b50ce252c151929285a652c5fee12da8aa77df3f6b13a4ededbf5ff8e` |
| `formal/test/Trill/Formal/Round8Props.hs` | `3bee8ef1f99995317c59eb70faac53afad2a62b63fd3ad9570991b34c0a32be3` | `3bee8ef1f99995317c59eb70faac53afad2a62b63fd3ad9570991b34c0a32be3` |
| `formal/test/Trill/Formal/SelectProps.hs` | `9194f323cc940d26e6311bdfa877fb7d32987f52f066d71e42f2dd89160cc245` | `9194f323cc940d26e6311bdfa877fb7d32987f52f066d71e42f2dd89160cc245` |
| `formal/test/Trill/Formal/SumNumericProps.hs` | `d6ca96cea7909d92b3f45c0a585892793a1034d366b00c1778aa293c71b3a568` | `d6ca96cea7909d92b3f45c0a585892793a1034d366b00c1778aa293c71b3a568` |
| `formal/test/Trill/Formal/SumProps.hs` | `682090266a42dc9024a562947dabafb594265057a1a9f534eb62210193cae4db` | `682090266a42dc9024a562947dabafb594265057a1a9f534eb62210193cae4db` |
| `formal/test/Trill/Formal/TumblingWindowLifetimeProps.hs` | `6d88de9d7b55c68a2d7f87dc5fedda99c028fc2f9eb6ce30ca864e7fbb4657c4` | `6d88de9d7b55c68a2d7f87dc5fedda99c028fc2f9eb6ce30ca864e7fbb4657c4` |
| `formal/test/Trill/Formal/WhereProps.hs` | `95a4a4e93b814030d845c8ae930ab376cbab068d98c16bdb2cc5c400f6cbd9d0` | `95a4a4e93b814030d845c8ae930ab376cbab068d98c16bdb2cc5c400f6cbd9d0` |
| `formal/test/Trill/Formal/WhereSelectLambdaProps.hs` | `7460949fb2d052417e81e8561470bc8799930e376f56e5ebbefee6bade978cfd` | `7460949fb2d052417e81e8561470bc8799930e376f56e5ebbefee6bade978cfd` |
| `formal/trill-formal.cabal` | `149a07cfcec730a458fc989189558c932e7c76fd7e9d9937591e7f0560a87d74` | `149a07cfcec730a458fc989189558c932e7c76fd7e9d9937591e7f0560a87d74` |
| `README.md` | (generated) | `9221ebb371057d6182c84147d1a8844c2d1d45505a3da80d01085eb3ba2e31e8` |
| `LICENSE` | (generated) | `eaccad14c12e153570f0f93d2017b25c61d1f85e22981e0b8412fe6994c7f107` |
| `WITHHELD.md` | (generated) | `bc98aec0a3bc720417540ce71c02e21830be1abba88a7aa993fdc8db32e5660a` |
| `PROVENANCE.md` | (generated) | (this file) |
