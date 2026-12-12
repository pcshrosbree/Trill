# Provenance

- **Source commit:** `94ba5aafabf9af118a4e9cc9c52c41e6a98823f0` (snapshot 1's source), in a private repository. The file list, and the content of `formal/`, `PROCESS.md` and `SOURCES.md`, come from it. **Definitions commit:** `42bdd37c756b030b321fe2002b363f9d918c1273` (pin x), in the same repository: the content of every file in `definitions/` is read at it. A reader can check this snapshot's own hashes, but not the source's.
- **Snapshot 2: the definitions only.** Snapshot 1 is fork commit `bb3aff25b8fb9b8e4d84831c755ac8ebd034c60b`, tag `verification-snapshot-1`. The formal layer, `PROCESS.md` and `SOURCES.md` are snapshot 1's and predate the changes to three definition files (`definitions/RULINGS.md`, `definitions/Join.md`, `definitions/GroupApply.md`).
- **Contents:** the files selected from `verification/` (`definitions/` at the definitions commit; `formal/`, `PROCESS.md` and `SOURCES.md` at the source commit), scrubbed for export, plus four generated files (`README.md`, `LICENSE`, `PROVENANCE.md`, `WITHHELD.md`).
- **Fork commit it sits on:** `bb3aff25b8fb9b8e4d84831c755ac8ebd034c60b`. **Upstream commit the sources were read at:** `b3d6b9bb48fad935d3a862ef0a0b072b80a647fb`.
- **Names replaced:** the person who directs the work is "the owner". The AI models are named by family and member: family Y (Y1, Y2, Y3), family Z (Z1, Z2), family U (U1). Working sessions are "the verification session" or "another session"; machines are "the build machine" or "another machine". Most citations of unpublished files read `[withheld: <path>]` (in the branch) or `[withheld: record/<path>]` (in no repository), and `WITHHELD.md` lists every citation so marked; some names of unpublished files, such as review records and pin files, are left as written and are not listed. The toolchain's install folder is "the ghcup prefix".

## Pin x

The latest agreed pin of the definitions is pin x (`reviews/definitions/AGREED-ingress-20261211x-2fam.sha256`, withheld). It hashes 32 definition files as of commit `c02048edc3e23a141ef6d1d3d364158ad62190ac`; every one of the 32 hashes equals the file's sha256 at the definitions commit (column "Source sha256" below).

## Status of the 37 definitions

A definition counts as formalised when `formal/src/Trill/Formal/` has a module of the same name (Sum also by SumNumeric); `_temporal-model.md` is the model core (Types, Model, Contracts, Encoding, Progress, Punctuation, as `formal/ROUNDS.md` names batch 1). This is slice one as `formal/TOOLCHAIN.md` states it: the model core and the eight starred operators.

| Definition | In pin x | Last pin (outside pin x) | Formalised in `formal/` |
|---|---|---|---|
| `definitions/Aggregate.md` | yes |  | Aggregate |
| `definitions/AlterEventDuration.md` | yes |  | no |
| `definitions/Average.md` | yes |  | no |
| `definitions/Cache.md` | yes |  | no |
| `definitions/Chop.md` | no | `AGREED-conv-b-2fam.sha256` (withheld; added at `83798a25e58c3d2fb400fce71c90424da9bb9e69`), sha256 `fe0de671b677a0532bb2762f25eb5b22127f929af7b95a337fd275a85cceb853`, equal to the definitions commit's | no |
| `definitions/ClipEventDuration.md` | yes |  | no |
| `definitions/Count.md` | yes |  | Count |
| `definitions/Detect.md` | yes |  | no |
| `definitions/ExtendLifetime.md` | no | `AGREED-conv-b-2fam.sha256` (withheld; added at `83798a25e58c3d2fb400fce71c90424da9bb9e69`), sha256 `67a5accb1e8466bb56b50e53d8ba1ed2a80656a4f345ec62f63313a553ed8df8`, equal to the definitions commit's | no |
| `definitions/FlushPolicy.md` | yes |  | no |
| `definitions/GroupApply.md` | yes |  | GroupApply |
| `definitions/HoppingWindowLifetime.md` | no | `AGREED-conv-b-2fam.sha256` (withheld; added at `83798a25e58c3d2fb400fce71c90424da9bb9e69`), sha256 `c32f942d5b24a9e789b90ae525c4746166f1ad413b4068bdba4a46535c422aee`, equal to the definitions commit's | no |
| `definitions/Ingress.md` | yes |  | no |
| `definitions/Join.md` | yes |  | Join |
| `definitions/Max.md` | yes |  | no |
| `definitions/Min.md` | yes |  | no |
| `definitions/OnCompletedPolicy.md` | yes |  | no |
| `definitions/PercentileContinuous.md` | yes |  | no |
| `definitions/PercentileDiscrete.md` | yes |  | no |
| `definitions/Pivot.md` | yes |  | no |
| `definitions/PointAtEnd.md` | yes |  | no |
| `definitions/RULINGS.md` | yes |  | no |
| `definitions/Reduce.md` | yes |  | no |
| `definitions/RepetitiveHoppingWindowLifetime.md` | no | `AGREED-conv-b-2fam.sha256` (withheld; added at `83798a25e58c3d2fb400fce71c90424da9bb9e69`), sha256 `42d2159f971899a250b38b98834356c8fe77cdc688f07153d6e91a8be5497136`, equal to the definitions commit's | no |
| `definitions/Select.md` | yes |  | Select |
| `definitions/SessionTimeoutWindow.md` | no | `AGREED-stw-20261126-2fam.sha256` (withheld; added at `4f350329c8c3dee661c20c1547767fafd37c7cbd`), sha256 `991efd7738258f1ae8b1e6f22b4042eb890805d487c378b1362a83f0f1aaf905`, equal to the definitions commit's | no |
| `definitions/SetProperty.md` | yes |  | no |
| `definitions/Sum.md` | yes |  | Sum, SumNumeric |
| `definitions/TimelinePolicy.md` | yes |  | no |
| `definitions/TopK.md` | yes |  | no |
| `definitions/TumblingWindowLifetime.md` | yes |  | TumblingWindowLifetime |
| `definitions/Union.md` | yes |  | no |
| `definitions/Unpivot.md` | yes |  | no |
| `definitions/Where.md` | yes |  | Where |
| `definitions/WhereNotExists.md` | yes |  | no |
| `definitions/_inexact-compare.md` | yes |  | no |
| `definitions/_temporal-model.md` | yes |  | model core: Types, Model, Contracts, Encoding, Progress, Punctuation |

All 37 are published.

## Files

Source sha256 is the file as read: at the definitions commit for `definitions/`, at the source commit for the rest; snapshot sha256 is the file here. The generated files have no source; this file cannot list its own hash.

| Path | Source sha256 | Snapshot sha256 |
|---|---|---|
| `PROCESS.md` | `f3934f5d7b7b191cea93fd2a4132ebc78d4f59779f12602be8e3ddbdedcc98ea` | `5bec9397cda5a7610e4d2eca6624ea34b599c9890576540ec96705d86c8265f3` |
| `SOURCES.md` | `91ed94008664121dbea3cbb83ead9aec876ff569bb70b62201c15490dbf7c741` | `98c2de34a928b64b2ab7046cdb81b03329e547f868223c49bf5cd1c649caf59f` |
| `definitions/Aggregate.md` | `f96356cb532db36e6b324d01b574414d69d045c834ddab94f0c8822839438234` | `f96356cb532db36e6b324d01b574414d69d045c834ddab94f0c8822839438234` |
| `definitions/AlterEventDuration.md` | `fd08fc51744fbbe49df8787535f9a7496d27ae202f256a909b7cdc5dcbb540c7` | `0156c46ddbbcc4dceb1947577cf767cdf75210b5747da1b098fe80c345473435` |
| `definitions/Average.md` | `5a7103b6de743895f8b3a2af9c4d08147020dfa05567f3ee46a7ff5a7867d120` | `03a46a33a7b072cbea45b9d8271b93e137282557595dab218bd6c7261d594e29` |
| `definitions/Cache.md` | `17aa1f6bdcee63f57c3ea7aa662cd9efed4e8f6ab521bad6c500fbe039630062` | `71fac683610d9cd33effebe4f1975d7af34452c74789bf181c54ee82dda8dc44` |
| `definitions/Chop.md` | `fe0de671b677a0532bb2762f25eb5b22127f929af7b95a337fd275a85cceb853` | `fe0de671b677a0532bb2762f25eb5b22127f929af7b95a337fd275a85cceb853` |
| `definitions/ClipEventDuration.md` | `63b3e0032585cc8305e825f6a03a502d7af6fbe61a31cf6417008997ab4a30be` | `63b3e0032585cc8305e825f6a03a502d7af6fbe61a31cf6417008997ab4a30be` |
| `definitions/Count.md` | `bd9d5e3e8e996f912a40e765f1537ad3171711e63a4b9ccd0beb62b3a0138ac4` | `54377e08581bd859599fee9c78416544fcbc87006d31119082f16e3da9c8f0f8` |
| `definitions/Detect.md` | `ce97fb9d76518cb80c82c18561581c562fc477ac30210719f20319ba1043350f` | `6f824f8d027cba8d44be2319b36b8866dac4d67677eeaa3b55f7361f16937f08` |
| `definitions/ExtendLifetime.md` | `67a5accb1e8466bb56b50e53d8ba1ed2a80656a4f345ec62f63313a553ed8df8` | `67a5accb1e8466bb56b50e53d8ba1ed2a80656a4f345ec62f63313a553ed8df8` |
| `definitions/FlushPolicy.md` | `1b23db880dff35c157a08f8c9990ca7f083e5e1519e0f0900037584122b91408` | `9c0e30bfd18433ca354f770100002becb151e737e7623521a538994e6d5e031e` |
| `definitions/GroupApply.md` | `2cea243832ddd659aab9a779c61ddedfa9a56273f6f6f73bfdf3083fe0fc752d` | `c877c8d08a84c7c17521ac62b7d4342c41d215b29db7a671c2963c6def5961b7` |
| `definitions/HoppingWindowLifetime.md` | `c32f942d5b24a9e789b90ae525c4746166f1ad413b4068bdba4a46535c422aee` | `7b58682878cf06b4b5a63175ec3afbaa5000ede44577429e8c66f23ee27d4eba` |
| `definitions/Ingress.md` | `a19335b88bdc803531f04c130935f45ffb50a84df21cc45f60a28ecc22086626` | `2ec8edfe9beabecbb84c404be69a3ae6afc49d9ec4233c35bea98bdcd432eb81` |
| `definitions/Join.md` | `3c8dcaf0ae2a26cda3da1cec7543f6d4e578dc92904e87bd8c2f2e0a88515e94` | `66348c6f3d6ce2d17230dc7f1240b79ea9b599ebf476532a4998eacceea8394f` |
| `definitions/Max.md` | `59b5247bfe29baa6ba2cd26acba82e57beb907b1f21b62e4427267b57c21c993` | `3cf2eec8f83164f7ca9da426155f0bb9976b03e3d349f7a8e2f41f2e3d5deb98` |
| `definitions/Min.md` | `4c828c5000d4628023cc71e19c30723fccc59ede4c61d9599aabb2e8e927f200` | `ec33fde474ae67ab1e96c5aa92e2f5fd9ce928ef0b957d266666712e4080db09` |
| `definitions/OnCompletedPolicy.md` | `b18b722918b017c910ca79876c11871067cae73321cab8490942274fd7b05592` | `4400da5c548f58d6a38096c309f979c5fbc4b21e5654995474997f7fdee89aa2` |
| `definitions/PercentileContinuous.md` | `e9d2072d4383d7c21c2122a837a82ec12fbf0a8eb8e3cbf9f0147d610630783e` | `c4c9fd56e7227a9f3dc991c5d6f1eb549035693d1f9acfcbcd8917e3d7e44d14` |
| `definitions/PercentileDiscrete.md` | `14c9d0334ffb4ac9a9e188008d68a93c312188946c65e5b13276c353a4c0e677` | `dcccffb893152b235a1b4ce4bb54a2dcb48e6b93ca5e15f95bcc2d74bb7195f2` |
| `definitions/Pivot.md` | `d9c4f0dea2c33cd9facfacfb1d9106f3548995d9cc41bcaeb309308b78977eda` | `7a5700766914a0c024413db52781aed79ca52a06ce9417fa7980f796123b4556` |
| `definitions/PointAtEnd.md` | `76c37ce34a52549b3d531f8856d2be369117799d2c5fc84b72d0250fe95db28e` | `ff8a2e59db9eaadd1d9d8176f3890ede0e676fc3435761489c4e40d7f42ed9ed` |
| `definitions/RULINGS.md` | `5aa35799ba9d943442bc626f2a743fe3f936c15db658885282c700b9fa2264bd` | `11fdd7867cc6a86cea34334f13d59042189f0170f44734d8a1b30bdd195f4047` |
| `definitions/Reduce.md` | `5aad869b4047ba1da747b4b17a64c0a0463b1b277e8c3acb01c16513d1551079` | `5aad869b4047ba1da747b4b17a64c0a0463b1b277e8c3acb01c16513d1551079` |
| `definitions/RepetitiveHoppingWindowLifetime.md` | `42d2159f971899a250b38b98834356c8fe77cdc688f07153d6e91a8be5497136` | `42d2159f971899a250b38b98834356c8fe77cdc688f07153d6e91a8be5497136` |
| `definitions/Select.md` | `60c381bf08d63f508c3e89d053332826ec3fadb8f18b5148878cb2c5e016159f` | `b8fefb51ca33d4fadfa1e1a42f8cf8b26f9ecbc6d0f3c6f50370d5bed662caac` |
| `definitions/SessionTimeoutWindow.md` | `991efd7738258f1ae8b1e6f22b4042eb890805d487c378b1362a83f0f1aaf905` | `a98c7e1a754ed477385f6a49095d766d7189ffec85dca2d3ff0abf36e9d6cf12` |
| `definitions/SetProperty.md` | `1d907e12981988568d9bd739686a8b3fde37cbedd3523e101b44b0af45077fe6` | `1d907e12981988568d9bd739686a8b3fde37cbedd3523e101b44b0af45077fe6` |
| `definitions/Sum.md` | `1bb13630c45f988c40746d5082f48dd11ae70708ad264ade4c8dfc1558a19eb5` | `135b7aebbde9c597e9fa3473ccc98cf4118464b008a3fa53f9868420662baf18` |
| `definitions/TimelinePolicy.md` | `593d46a5c3fb8c076e9a34ebb48f3fceadf430fb6ba90f7835f10cd20b7510f6` | `2eb821e51d6e451ded8d974b05bade05680f4b7db8883f7f5ee2573ab0edb5e1` |
| `definitions/TopK.md` | `cc84a39be9ea2531a30383a96c6683e5287af1e977a16a6f0802451991da4765` | `6a4238819f7e7060ace33d0704b28afdfcf9265450ee9c0184b236cfcd2773e0` |
| `definitions/TumblingWindowLifetime.md` | `00038d29430f8ba8bc08eb8e1ed7c261d399d54375ca30736492e57bd6786641` | `dc4134f728eb669df53dc24722df4bd0098d4af2f6e98d8c50e86b5f34a082e0` |
| `definitions/Union.md` | `e8a91183469009caf26bb67ab6d0a4385ccc18c64a346c34a2af6f769a1bbf26` | `25e26543cf0ea6a7b6c3ee7ed3a8e7f8fb7ccb44dbe53610f30567effb76fc66` |
| `definitions/Unpivot.md` | `c84b132ad5e038bca9b1d31d486e7d082facd5573bb606112e025e8b7d8df653` | `c84b132ad5e038bca9b1d31d486e7d082facd5573bb606112e025e8b7d8df653` |
| `definitions/Where.md` | `211e9f78d621325a34034bd455676d290fe22f48c21140e10f147631d792d851` | `211e9f78d621325a34034bd455676d290fe22f48c21140e10f147631d792d851` |
| `definitions/WhereNotExists.md` | `f7beb4c4dca7ee19c522f46fb58b79fa63dbb19f586cdd3b6a9201ece38d228c` | `f7beb4c4dca7ee19c522f46fb58b79fa63dbb19f586cdd3b6a9201ece38d228c` |
| `definitions/_inexact-compare.md` | `a0a3617a5a357f84377305454e2992e31461a53f489bb529b05c0b3e3c71ac35` | `1a2b3cbab5f65bb8ccb7a0df1daa1f75258b10209b0c3ae70162383479443482` |
| `definitions/_temporal-model.md` | `983c0b988057ccdc2827bd2095765c423d2ca0fb5ad1412d80050d43d5f0ab68` | `2bb631a67002bc03fdb96516b066abd11235e0261726b0ffdffc11bf96d212fc` |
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
| `README.md` | (generated) | `90ad8925552e7874925de38ef4f32ce8c50ed4df614c4495b8852942cad74c28` |
| `LICENSE` | (generated) | `eaccad14c12e153570f0f93d2017b25c61d1f85e22981e0b8412fe6994c7f107` |
| `WITHHELD.md` | (generated) | `75999b70e91de4f59ede61172680bf5f72dc2befa970d1d1900edb141825b495` |
| `PROVENANCE.md` | (generated) | (this file) |
