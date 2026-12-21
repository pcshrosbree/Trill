module Trill.Formal.Round7Props where

import Test.QuickCheck (Property, conjoin, (===))
import Trill.Formal.Batch3Props (no, yes, wf, wfIn)
import Trill.Formal.Encoding (Outcome(..))
import qualified Trill.Formal.GroupApply as G
import qualified Trill.Formal.GroupApplyProps as GP
import qualified Trill.Formal.Join as J
import qualified Trill.Formal.JoinProps as JP
import Trill.Formal.Punctuation (noRemainingOutput)
import Trill.Formal.Types

-- helper
partnersWith ::
  J.JoinReadings Int Int Int Int -> J.JoinCondition Int Int Int () ->
  (Int -> Int -> Either () Int) -> [Item Int Int] -> [Item Int Int] ->
  Item Int Int -> [J.JoinPartner]
partnersWith readings condition selector left right =
  J.joinPartners readings condition selector (wf left) (wf right)

-- helper
partners :: [Item Int Int] -> [Item Int Int] -> Item Int Int -> [J.JoinPartner]
partners = partnersWith JP.settings JP.cross JP.merge

-- helper
release :: [Item Int Int] -> [Item Int Int] -> Time -> Item Int Int -> Bool
release left right frontier =
  J.joinRelease JP.settings JP.cross JP.merge (wf left) (wf right)
    noRemainingOutput frontier frontier

-- helper
edges :: Int -> Int -> Time -> Time -> [Item Int Int]
edges key value start end = [Start key value start, End key value start end]

-- helper
failedKey :: J.JoinCondition Int Int Int ()
failedKey = J.JoinEqui (\_ -> Left ()) Right (==) (const no)

-- helper
throwing :: Int -> Int -> Either () Int
throwing _ _ = Left ()

-- helper
both :: [J.JoinPartner]
both = [J.StoredStartEdge, J.StoredInterval]

-- helper: waived pair with overlap [2,5), independent of physical edge form.
unknownWith ::
  J.JoinReadings Int Int Int Int -> J.JoinCondition Int Int Int () ->
  (Int -> Int -> Either () Int) -> Time -> [J.JoinPartner]
unknownWith readings condition selector time =
  partnersWith readings condition selector
    [Interval 0 1 1 5] [Interval 0 2 2 6] (Start 0 999 time)

-- helper
unknownPaths :: [Time -> [J.JoinPartner]]
unknownPaths =
  [ unknownWith JP.settings failedKey JP.merge
  , unknownWith JP.settings JP.cross throwing
  ]

-- Join.md R1, R7; round 7 row N.
prop_partnerGrouping :: Property
prop_partnerGrouping =
  partners (edges 0 1 1 5) [Interval 1 2 2 4] (Start 0 12 2) === []

-- Join.md R3, R7; round 7 row N.
prop_partnerOutputKey :: Property
prop_partnerOutputKey =
  partners (edges 0 1 1 5) [Interval 0 2 2 4] (Start 1 12 2) === []

-- Join.md R2; round 7 row N, b753ac226d.
prop_partnerOverlap :: Property
prop_partnerOverlap = conjoin
  [ partners [Interval 0 1 1 3] (edges 0 2 3 5) (Start 0 12 3) === []
  , partners [Interval 0 1 1 2] (edges 0 2 3 5) (Start 0 12 3) === []
  , partners [Interval 0 1 1 4] (edges 0 2 3 5) (Start 0 12 3)
      === [J.StoredInterval]
  ]

-- Join.md R3; round 7 row N, 4e353b5302.
prop_partnerValue :: Property
prop_partnerValue =
  partners (edges 0 1 1 5) [Interval 0 2 2 4] (Start 0 99 2) === []

-- Join.md R3; round 7 row N.
prop_partnerTime :: Property
prop_partnerTime =
  partners (edges 0 1 1 5) [Interval 0 2 2 4] (Start 0 12 3) === []

-- Join.md Event form; round 7 row N, ab3aeac337.
prop_partnerForm :: Property
prop_partnerForm =
  partners [Interval 0 1 1 5] [Interval 0 2 2 4] (Start 0 12 2) === []

-- Join.md R14; _temporal-model.md M32; round 7 row N.
prop_partnerEarlierLeft :: Property
prop_partnerEarlierLeft = conjoin
  [ partners (edges 0 1 1 5) [Interval 0 2 2 4] (Start 0 12 2)
      === [J.StoredStartEdge]
  , partners [Interval 0 1 1 5] (edges 0 2 2 4) (Start 0 12 2)
      === [J.StoredInterval]
  ]

-- Join.md R14; _temporal-model.md M32; round 7 row N.
prop_partnerEarlierRight :: Property
prop_partnerEarlierRight = conjoin
  [ partners (edges 0 1 2 5) [Interval 0 2 1 4] (Start 0 12 2)
      === [J.StoredInterval]
  , partners [Interval 0 1 2 5] (edges 0 2 1 4) (Start 0 12 2)
      === [J.StoredStartEdge]
  ]

-- helper: bind candidate-list, logical-output, release and production checks.
equalTime ::
  [Item Int Int] -> [Item Int Int] -> [J.JoinPartner] -> Property
equalTime left right expected =
  let item = Start 0 12 2
      reference = wf [item, End 0 12 2 4]
      begun = wf [item]
  in conjoin
    [ partners left right item === expected
    , J.joinPermitted JP.settings JP.cross JP.merge (wf left) (wf right)
        (J.JoinReturned (Accepted reference)) === yes
    , conjoin [release left right frontier item === yes | frontier <- [2, 3]]
    , conjoin
        [ J.joinProduction JP.settings JP.cross JP.merge (wf left) (wf right)
            noRemainingOutput frontier frontier reference begun === yes
        | frontier <- [2, 3] ]
    ]

-- Join.md R14, A6, Event form; _temporal-model.md M32; row N, acdfafadc3.
prop_equalTimeLeftEdge :: Property
prop_equalTimeLeftEdge =
  equalTime (edges 0 1 2 5) [Interval 0 2 2 4]
    [J.StoredStartEdge, J.StoredInterval]

-- Join.md R14, A6, Event form; _temporal-model.md M32; row N, acdfafadc3.
prop_equalTimeRightEdge :: Property
prop_equalTimeRightEdge =
  equalTime [Interval 0 1 2 5] (edges 0 2 2 4)
    [J.StoredInterval, J.StoredStartEdge]

-- Join.md A7; owner ruling 2026-12-08 ~18:24, term B, rows J4, J5; row N.
prop_openPath :: Property
prop_openPath = conjoin
  [ unknownWith JP.settings failedKey JP.merge 3 === both
  , unknownWith JP.settings {J.joinNullLeft = const yes}
      JP.cross JP.merge 3 === both
  , unknownWith JP.settings JP.equalKeys JP.merge 3 === []
  ]

-- Join.md A7; owner ruling 2026-12-08 ~18:24, term B, row J4; row N.
prop_throwPath :: Property
prop_throwPath =
  unknownWith JP.settings JP.cross throwing 3 === both

-- Join.md R2, A7; owner ruling 2026-12-08 ~18:24, term B; row N.
prop_unknownLowerBound :: Property
prop_unknownLowerBound = conjoin [path 1 === [] | path <- unknownPaths]

-- Join.md R2, A7; owner ruling 2026-12-08 ~18:24, term B; row N, 75e5e8b182.
prop_unknownAtStart :: Property
prop_unknownAtStart = conjoin [path 2 === both | path <- unknownPaths]

-- Join.md R2, A7; owner ruling 2026-12-08 ~18:24, term B; row N, 1dae0ceba5.
prop_unknownUpperBound :: Property
prop_unknownUpperBound = conjoin [path 5 === [] | path <- unknownPaths]

-- Join.md Event form; _temporal-model.md M32; round 7 row N.
prop_releaseOnlyStarts :: Property
prop_releaseOnlyStarts =
  release [Start 0 1 1] [Start 0 2 2] 2 (Start 0 12 2) === yes

-- Join.md A6, A7; owner ruling 2026-12-08, round 6 row J; round 7 row N.
prop_releaseNoPartners :: Property
prop_releaseNoPartners =
  let left = edges 0 1 1 5
      right = [Interval 0 2 2 4]
  in conjoin
    [ partners left right (Start 0 99 2) === []
    , release left right 2 (Start 0 99 2) === yes
    , release left right 2 (Start 0 12 2) === no
    ]

-- Join.md Event form; _temporal-model.md M32; round 7 row N.
prop_releaseStoredInterval :: Property
prop_releaseStoredInterval =
  release [Interval 0 1 1 5] (edges 0 2 2 4) 2 (Start 0 12 2) === yes

-- Join.md Event form; _temporal-model.md M32; round 7 row N.
prop_releaseAdvanced :: Property
prop_releaseAdvanced =
  let left = edges 0 1 1 5
      right = [Interval 0 2 2 4]
  in conjoin
    [ release left right 2 (Start 0 12 2) === no
    , release left right 3 (Start 0 12 2) === yes
    ]

-- Join.md R3, R8, R14, A6; round 6 row J; round 7 row N.
prop_multiplePartners :: Property
prop_multiplePartners =
  let left = [Interval 0 1 1 5, Start 0 1 1, End 0 1 1 5]
      right = edges 0 2 2 4
      item = Start 0 12 2
      reference = wf [item, item, End 0 12 2 4, End 0 12 2 4]
  in conjoin
    [ partners left right item === [J.StoredInterval, J.StoredStartEdge]
    , J.joinPermitted JP.settings JP.cross JP.merge (wf left) (wf right)
        (J.JoinReturned (Accepted reference)) === yes
    , release left right 2 item === yes
    , J.joinProduction JP.settings JP.cross JP.merge (wf left) (wf right)
        noRemainingOutput 2 2 reference (wf [item]) === yes
    ]

-- GroupApply.md R8; _temporal-model.md M1, M7; row O, 3ba1d85fe7.
prop_groupOutputOutsideDomain :: Property
prop_groupOutputOutsideDomain =
  G.groupOutputPermitted GP.settings G.AggregateForm no G.GroupKeep
    (wf []) (wfIn (TimeDomain 64) [Interval ((), [2]) (2 :: Int) 40 41])
    (wf []) === no

-- Join.md R5: leftKeySelector(l.payload) equals rightKeySelector(r.payload).
-- Owner ruling 2026-12-08 ~18:24, row J4; row O, 8ce99143a1.
prop_conditionThrow :: Property
prop_conditionThrow = conjoin
  [ J.joinConditionHolds failedKey 1 1 === no
  , J.joinConditionHolds JP.equalKeys 1 1 === yes
  ]

-- helper: total exported-helper cases retained under round 7 row P.
prop_totalHelpers :: Property
prop_totalHelpers = conjoin
  [ partners (edges 0 1 1 5) [Interval 0 2 2 4] (Interval 0 12 2 4) === []
  , G.groupPieces GP.settings G.GroupKeep
      (wf [Interval ((), []) (2 :: Int) 1 4]) === []
  ]

-- _temporal-model.md M1; round 7 row Q1.
prop_releaseDomains :: Property
prop_releaseDomains =
  let left = wf (edges 0 1 1 5)
      right domain = wfIn domain [Interval 0 2 2 4]
      permits domain = J.joinRelease JP.settings JP.cross JP.merge
        left (right domain) noRemainingOutput 3 3 (Start 0 12 2)
  in conjoin
    [ permits (TimeDomain 32) === yes
    , permits (TimeDomain 64) === no
    ]

-- helper: empty production isolates domain tests from per-item release.
emptyProduction :: TimeDomain -> TimeDomain -> TimeDomain -> TimeDomain -> Bool
emptyProduction leftDomain rightDomain referenceDomain producedDomain =
  J.joinProduction JP.settings JP.cross JP.merge
    (wfIn leftDomain []) (wfIn rightDomain []) noRemainingOutput 0 0
    (wfIn referenceDomain []) (wfIn producedDomain [])

-- _temporal-model.md M1; round 7 row Q1.
prop_productionInputDomains :: Property
prop_productionInputDomains = conjoin
  [ emptyProduction (TimeDomain 32) (TimeDomain 32)
      (TimeDomain 32) (TimeDomain 32) === yes
  , emptyProduction (TimeDomain 32) (TimeDomain 64)
      (TimeDomain 32) (TimeDomain 32) === no
  ]

-- _temporal-model.md M1; round 7 row Q1.
prop_productionReferenceDomain :: Property
prop_productionReferenceDomain =
  emptyProduction (TimeDomain 32) (TimeDomain 32)
    (TimeDomain 64) (TimeDomain 64) === no

-- _temporal-model.md M1; round 7 row Q1, retained output-domain guard.
prop_productionOutputDomain :: Property
prop_productionOutputDomain =
  emptyProduction (TimeDomain 32) (TimeDomain 32)
    (TimeDomain 32) (TimeDomain 64) === no

-- helper
inputForm :: [Item Int Int] -> [Item Int Int] -> J.JoinInputForm
inputForm left right = J.joinInputForm (wf left) (wf right)

-- Join.md Event form; row Q3: 6892c8856f, cf93912a70, ce533b62b4.
prop_formLeft :: Property
prop_formLeft = conjoin
  [ inputForm [Interval 0 1 1 4] [] === J.ArbitraryInputs
  , inputForm (edges 0 1 1 4) [] === J.ArbitraryInputs
  ]

-- Join.md Event form; row Q3: c36263a2e1, cf93912a70.
prop_formRight :: Property
prop_formRight = conjoin
  [ inputForm [] [Interval 0 2 2 4] === J.ArbitraryInputs
  , inputForm [] (edges 0 2 2 4) === J.ArbitraryInputs
  ]

-- Join.md Event form; row Q3: 391b6f13a1.
prop_formStarts :: Property
prop_formStarts = conjoin
  [ inputForm [Start 0 1 1] [Start 0 2 2] === J.OnlyStartInputs
  , inputForm [] [] === J.OnlyStartInputs
  ]

-- Join.md Event form; row Q3: c7f94d7a66.
prop_formControls :: Property
prop_formControls = conjoin
  [ inputForm [Punctuation 2] [] === J.OnlyStartInputs
  , inputForm [] [Punctuation 2] === J.OnlyStartInputs
  ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Round7.partnerGrouping", prop_partnerGrouping)
  , ("Round7.partnerOutputKey", prop_partnerOutputKey)
  , ("Round7.partnerOverlap", prop_partnerOverlap)
  , ("Round7.partnerValue", prop_partnerValue)
  , ("Round7.partnerTime", prop_partnerTime)
  , ("Round7.partnerForm", prop_partnerForm)
  , ("Round7.partnerEarlierLeft", prop_partnerEarlierLeft)
  , ("Round7.partnerEarlierRight", prop_partnerEarlierRight)
  , ("Round7.equalTimeLeftEdge", prop_equalTimeLeftEdge)
  , ("Round7.equalTimeRightEdge", prop_equalTimeRightEdge)
  , ("Round7.openPath", prop_openPath)
  , ("Round7.throwPath", prop_throwPath)
  , ("Round7.unknownLowerBound", prop_unknownLowerBound)
  , ("Round7.unknownAtStart", prop_unknownAtStart)
  , ("Round7.unknownUpperBound", prop_unknownUpperBound)
  , ("Round7.releaseOnlyStarts", prop_releaseOnlyStarts)
  , ("Round7.releaseNoPartners", prop_releaseNoPartners)
  , ("Round7.releaseStoredInterval", prop_releaseStoredInterval)
  , ("Round7.releaseAdvanced", prop_releaseAdvanced)
  , ("Round7.multiplePartners", prop_multiplePartners)
  , ("Round7.groupOutputOutsideDomain", prop_groupOutputOutsideDomain)
  , ("Round7.conditionThrow", prop_conditionThrow)
  , ("Round7.totalHelpers", prop_totalHelpers)
  , ("Round7.releaseDomains", prop_releaseDomains)
  , ("Round7.productionInputDomains", prop_productionInputDomains)
  , ("Round7.productionReferenceDomain", prop_productionReferenceDomain)
  , ("Round7.productionOutputDomain", prop_productionOutputDomain)
  , ("Round7.formLeft", prop_formLeft)
  , ("Round7.formRight", prop_formRight)
  , ("Round7.formStarts", prop_formStarts)
  , ("Round7.formControls", prop_formControls)
  ]
