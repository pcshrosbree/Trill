module Trill.Formal.PunctuationProps where

import Test.QuickCheck
import Trill.Formal.Contracts
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- helper: exhaustive continuation alternatives for an unpartitioned fixture.
-- Production semantics supplies the exact existential predicate directly.
fromTimes :: [Time] -> [[Time]] -> RemainingOutput
fromTimes pending alternatives =
  RemainingOutput pending (\at -> any (elem at) alternatives)

-- helper: exact per-partition projection of finite fixture alternatives.
-- No whole-stream projection is exposed for this partitioned reference.
fromAlternatives ::
  [(Int, Time)] -> [[(Int, Time)]] -> PartitionedRemainingOutput Int
fromAlternatives pending alternatives wanted =
  RemainingOutput
    [time | (partition, time) <- pending, partition == wanted]
    (\at -> any (elem (wanted, at)) alternatives)

-- RULINGS.md RG23, Consequences; _temporal-model.md M20.
-- No remaining data permits punctuation while an input lags.
-- The data branch still applies M20's unconditional comparison.
prop_boundAllowsLaggingInput :: Property
prop_boundAllowsLaggingInput =
  let control :: Item Int Int
      control = Punctuation 5
      datum :: Item Int Int
      datum = Start 0 7 5
      -- helper
      release = binaryItemReleasePermitted Core.testDomain noRemainingOutput
  in conjoin
    [ binaryReleasePermitted Core.testDomain 1 5 5 === False
    , release 1 5 control === True
    , release 5 1 control === True
    , release 1 5 datum === False
    , release 5 1 datum === False
    , release 5 5 datum === True
    ]

-- RULINGS.md RG23, Consequences: ANY consistent continuation.
-- One alternative produces nothing; another produces data at 4.
prop_boundRejectsPossibleFuture :: Property
prop_boundRejectsPossibleFuture =
  let remaining = fromTimes [] [[], [4]]
      harmless = fromTimes [] [[]]
      partitioned = fromAlternatives [] [[], [(0, 4)]]
  in conjoin
    [ punctuationBound Core.testDomain remaining 5 === False
    , punctuationBound Core.testDomain harmless 5 === True
    , partitionPunctuationBound Core.testDomain partitioned 0 5 === False
    ]

-- RULINGS.md RG23, Consequences: already-caused but undelivered data.
-- Both frontiers reach 5; only pending data at 4 prevents punctuation 5.
prop_pendingDataAlsoBoundsPunctuation :: Property
prop_pendingDataAlsoBoundsPunctuation =
  let remaining = RemainingOutput [4] (\_ -> False)
      control :: Item Int Int
      control = Punctuation 5
  in conjoin
    [ binaryReleasePermitted Core.testDomain 5 5 5 === True
    , binaryItemReleasePermitted Core.testDomain remaining 5 5 control === False
    , binaryItemReleasePermitted Core.testDomain noRemainingOutput 5 5 control
        === True
    ]

-- RULINGS.md RG23, Consequences: only the punctuation's partition.
-- Pending and future data are checked separately.
-- The unrelated partition imposes no bound in either case.
prop_boundIsPerPartition :: Property
prop_boundIsPerPartition =
  let pending = fromAlternatives [(1, 2)] [[]]
      future = fromAlternatives [] [[(1, 2)]]
  in conjoin
    [ conjoin
        [ partitionPunctuationBound Core.testDomain remaining 0 5 === True
        , partitionPunctuationBound Core.testDomain remaining 1 5 === False
        , partitionPunctuationBound Core.testDomain remaining 2 5 === True
        ]
    | remaining <- [pending, future]
    ]

-- RULINGS.md RG23, Consequences; _temporal-model.md M17.
-- Data at T may follow punctuation T; data below T may not.
prop_boundAllowsEqualSyncTime :: Property
prop_boundAllowsEqualSyncTime =
  let pending = fromTimes [5] [[]]
      future = fromTimes [] [[5]]
  in conjoin
    [ conjoin
        [ punctuationBound Core.testDomain remaining 5 === True
        , punctuationBound Core.testDomain remaining 6 === False
        ]
    | remaining <- [pending, future]
    ]

-- RULINGS.md RG23, Consequences: use the operator's output sync times.
prop_boundFollowsMovedOutputTimes :: Property
prop_boundFollowsMovedOutputTimes =
  let movedLater = RemainingOutput [] (\at -> at >= 5)
      movedEarlier = RemainingOutput [] (\at -> at == 0)
      control :: Item Int Int
      control = Punctuation 5
  in conjoin
    [ binaryItemReleasePermitted Core.testDomain movedLater 1 1 control === True
    , binaryReleasePermitted Core.testDomain 1 1 5 === False
    , binaryReleasePermitted Core.testDomain 5 5 5 === True
    , binaryItemReleasePermitted Core.testDomain movedEarlier 5 5 control === False
    ]

-- RULINGS.md RG23, Consequences: sufficient gate for non-retrograde output.
-- Reaching T on both inputs PLUS draining pending data below T suffices.
prop_gateIsSufficientWithItsPremises :: Property
prop_gateIsSufficientWithItsPremises =
  forAll (choose (0, 32)) $ \left ->
    forAll (choose (0, 32)) $ \right ->
      forAll (choose (0, 32)) $ \time ->
        forAll (choose (0, 31)) $ \pendingTime ->
          let remaining =
                RemainingOutput [pendingTime] (\at -> at >= min left right)
              sufficient =
                binaryReleasePermitted Core.testDomain left right time
                  && pendingTime >= time
          in property
            (not sufficient || punctuationBound Core.testDomain remaining time)

-- _temporal-model.md M1, M16, M21; RULINGS.md RG23.
-- With no remaining data, only timestamp/domain validity can fail.
prop_boundChecksTimestampDomain :: Property
prop_boundChecksTimestampDomain =
  conjoin
    [ punctuationBound Core.testDomain noRemainingOutput 0 === True
    , punctuationBound Core.testDomain noRemainingOutput 32 === True
    , punctuationBound Core.testDomain noRemainingOutput (-1) === False
    , punctuationBound Core.testDomain noRemainingOutput 33 === False
    , punctuationBound (TimeDomain 0) noRemainingOutput 0 === False
    ]

-- _temporal-model.md MA4; RULINGS.md RG23, Consequences.
-- MA4 selects permissions within the bound; it cannot lift the bound.
prop_ma4RemainsOpenWithinBound :: Property
prop_ma4RemainsOpenWithinBound =
  let remaining = fromTimes [] [[4]]
      -- helper: no intervening output is delivered in these fixtures.
      permit policy times =
        punctuationsPermitted Core.testDomain policy [[1]] times
          && all (punctuationBound Core.testDomain remaining) times
  in conjoin
    [ conjoin
        [ permit (\_ _ -> True) times === True
        | times <- [[], [0], [2, 2], [4]]
        ]
    , permit (\_ _ -> False) [2] === False
    , permit (\_ _ -> True) [5] === False
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("RG23 bound permits lagging input", prop_boundAllowsLaggingInput)
  , ("RG23 every continuation matters", prop_boundRejectsPossibleFuture)
  , ("RG23 pending data matters", prop_pendingDataAlsoBoundsPunctuation)
  , ("RG23 bound is per partition", prop_boundIsPerPartition)
  , ("RG23 equal data time permitted", prop_boundAllowsEqualSyncTime)
  , ("RG23 moved output times", prop_boundFollowsMovedOutputTimes)
  , ("RG23 sufficient gate with premises", prop_gateIsSufficientWithItsPremises)
  , ("RG23 timestamp validity", prop_boundChecksTimestampDomain)
  , ("RG23 MA4 within the bound", prop_ma4RemainsOpenWithinBound)
  ]
