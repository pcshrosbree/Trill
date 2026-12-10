module Trill.Formal.ProgressProps where

import Test.QuickCheck
import Trill.Formal.Contracts
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Model
import Trill.Formal.Progress
import Trill.Formal.Types

-- helper: validated finite delivered-prefix fixture.
checkedPrefix :: [Item Int Int] -> WellFormed Int Int
checkedPrefix items =
  case interpretations Core.testDomain NoSuppliedComparer items of
    stream : _ -> stream
    [] -> error "ProgressProps: invalid prefix fixture"

-- helper: different current and infinity references expose policy mistakes.
pendingFixture :: PendingOutput Int
pendingFixture = PendingOutput [10] [10, 20]

-- helper: explicit fixture parameters, not a definition-module default.
-- A8 is unrestricted here so its independent bounds can be isolated.
controlReadings :: EmptyFlushPunctuationPolicy -> CompletionControlReadings
controlReadings empty =
  CompletionControlReadings empty (\_ _ -> True) NoSuppliedInfinity

-- _temporal-model.md M6, M12, M17, M18, M32.
prop_prefixFrontiers :: Property
prop_prefixFrontiers =
  conjoin
    [ prefixFrontier (checkedPrefix items) === expected
    | (items, expected) <-
        [ ([], Nothing)
        , ([Interval 0 7 2 20], Just 2)
        , ([Start 0 7 2], Just 2)
        , ([Start 0 7 2, End 0 7 2 7], Just 7)
        , ([Punctuation 2], Just 2)
        , ([Start 0 7 2, Start 1 8 3], Just 3)
        , ([Start 0 7 2, Punctuation 2], Just 2)
        , ([Start 0 7 2, Punctuation 3], Just 3)
        , ([Punctuation 32], Just 32)
        ]
    ]

-- _temporal-model.md M17, M18, M20, M22(a), M32.
prop_prefixProgressGates :: Property
prop_prefixProgressGates =
  let -- helper: apply strict-frontier obligations to one input prefix.
      strictGates items =
        fmap
          (\frontier ->
            ( aggregateStartPermitted Core.testDomain frontier 2
            , completenessPromised Core.testDomain PreservesLifetimes
                [frontier] 2
            ))
          (prefixFrontier (checkedPrefix items))
      -- helper: a binary data output with sync time 2.
      release leftItems rightItems =
        case ( prefixFrontier (checkedPrefix leftItems)
             , prefixFrontier (checkedPrefix rightItems)
             ) of
          (Just left, Just right) ->
            binaryReleasePermitted Core.testDomain left right 2
          _ -> False
  in conjoin
    [ strictGates [] === Nothing
    , strictGates [Start 0 7 2] === Just (False, False)
    , strictGates [Start 0 7 2, Punctuation 2] === Just (False, False)
    , strictGates [Start 0 7 2, Punctuation 3] === Just (True, True)
    , strictGates [Start 0 7 2, Interval 1 8 3 20] === Just (True, True)
    , strictGates [Start 0 7 2, End 0 7 2 3] === Just (True, True)
    , release [Punctuation 1] [Start 0 7 2] === False
    , release [Start 0 7 2] [Punctuation 1] === False
    , release [Start 0 7 2] [Punctuation 2] === True
    ]

-- _temporal-model.md M21, M22; OnCompletedPolicy.md R4.
-- With no supplied infinity punctuation, exactly one must be generated.
-- The [32,32] probe satisfies presence, time, order and delivery; deleting
-- only infinityControlsPermitted's length <= 1 guard makes this law fail.
prop_endOfStreamEffects :: Property
prop_endOfStreamEffects =
  let prefix = checkedPrefix [Start 0 7 2]
      -- helper
      permit controls delivered =
        completionPermitted NoUndeliveredPunctuation (controlReadings (\_ -> True))
          EndOfStream prefix controls pendingFixture delivered
  in conjoin
    [ permit [32] [10, 20] === True
    , permit [32, 32] [10, 20] === False
    , permit [] [10, 20] === False
    , permit [31] [10, 20] === False
    , permit [32] [10] === False
    , permit [32] [10, 20, 30] === False
    , completionPermitted NoUndeliveredPunctuation (controlReadings (\_ -> False))
        EndOfStream (checkedPrefix []) [32] pendingFixture [10, 20] === True
    ]

-- _temporal-model.md M21, MC3, M32; RULINGS.md RG23, Consequences.
-- A future interval end is not latest sync time. A delivered punctuation
-- later than all data is latest sync time in RG23's closed A6 case.
prop_flushCompletionEffects :: Property
prop_flushCompletionEffects =
  let prefix = checkedPrefix [Interval 0 7 2 20]
      -- helper
      permit controls delivered =
        completionPermitted NoUndeliveredPunctuation (controlReadings (\_ -> False))
          FlushOnCompletion prefix controls pendingFixture delivered
      laterControl = checkedPrefix [Interval 0 7 2 20, Punctuation 5]
  in conjoin
    [ permit [2] [10] === True
    , permit [2, 2] [10] === True
    , permit [] [10] === False
    , permit [3] [10] === False
    , permit [20] [10] === False
    , permit [2] [] === False
    , permit [2] [10, 20] === False
    , completionPermitted NoUndeliveredPunctuation (controlReadings (\_ -> False))
        FlushOnCompletion laterControl [5] pendingFixture [10] === True
    , completionPermitted NoUndeliveredPunctuation (controlReadings (\_ -> False))
        FlushOnCompletion laterControl [2] pendingFixture [10] === False
    ]

-- _temporal-model.md M21.
prop_noneCompletionEffects :: Property
prop_noneCompletionEffects =
  let prefix = checkedPrefix [Start 0 7 2]
      -- helper
      permit controls delivered =
        completionPermitted NoUndeliveredPunctuation (controlReadings (\_ -> False))
          NoneOnCompletion prefix controls pendingFixture delivered
  in conjoin
    [ permit [] [] === True
    , permit [2] [] === False
    , permit [] [10] === False
    , completionPermitted NoUndeliveredPunctuation (controlReadings (\_ -> False))
        NoneOnCompletion (checkedPrefix []) [] pendingFixture [] === True
    ]

-- OnCompletedPolicy.md A3; _temporal-model.md M1, M16, M21.
-- Permissive predicates in the negative probes isolate independent guards;
-- they do not assert that every predicate is an admitted A3 reading.
prop_emptyFlushReadingAndGuards :: Property
prop_emptyFlushReadingAndGuards =
  let prefix = checkedPrefix []
      -- helper
      permit reading controls delivered =
        completionPermitted NoUndeliveredPunctuation (controlReadings reading)
          FlushOnCompletion prefix controls pendingFixture delivered
  in conjoin
    [ permit null [] [10] === True
    , permit null [0] [10] === False
    , permit (== [0]) [0] [10] === True
    , permit (== [0]) [] [10] === False
    , permit (\_ -> True) [] [] === False
    , permit (\_ -> True) [-1] [10] === False
    , permit (\_ -> True) [33] [10] === False
    ]

-- OnCompletedPolicy.md R8, A3; _temporal-model.md M16; RULINGS.md RG23.
-- A punctuation-only prefix must not bypass the A3 predicate.
-- The false predicate cases fail only consultation of that predicate.
-- Replacing the no-data branch by prefixFrontier fails the [Punctuation 5]
-- case with null controls, while all delivery and ordering checks pass.
prop_noDataFlushUsesReading :: Property
prop_noDataFlushUsesReading =
  let -- helper
      permit items timing reading controls =
        completionPermitted timing (controlReadings reading)
          FlushOnCompletion (checkedPrefix items) controls pendingFixture [10]
  in conjoin
    [ permit [Punctuation 5] NoUndeliveredPunctuation null [] === True
    , permit [Punctuation 5] NoUndeliveredPunctuation (\_ -> False) [] === False
    , permit [Punctuation 0] NoUndeliveredPunctuation (== [0]) [0] === True
    , permit [Punctuation 0] NoUndeliveredPunctuation (\_ -> False) [0] === False
    , permit [Punctuation 5] NoUndeliveredPunctuation (== [0]) [0] === False
    , conjoin
        [ conjoin
            [ permit [] (UndeliveredPunctuation 5 reading) null [] === True
            , permit [] (UndeliveredPunctuation 5 reading) null [5] === False
            , flushLatest (UndeliveredPunctuation 5 reading)
                (checkedPrefix []) === Nothing
            ]
        | reading <- [LatestDeliveredSyncTime, LaterPunctuationTime]
        ]
    ]

-- OnCompletedPolicy.md A4, R3; RULINGS.md RG23.
-- The supplied infinity punctuation in this fixture is already delivered.
-- A4's one-total and two-total readings give different generated traces.
-- Removing the selected-reading check admits its rejected opposite trace.
prop_suppliedInfinityReading :: Property
prop_suppliedInfinityReading =
  let prefix = checkedPrefix [Start 0 7 2, Punctuation 32]
      -- helper
      permit reading controls delivered =
        let readings = (controlReadings null)
              { infinityPunctuationContext = SuppliedInfinityPunctuations reading }
        in completionPermitted NoUndeliveredPunctuation readings
             EndOfStream prefix controls pendingFixture delivered
      -- helper: one delivered punctuation in total.
      oneTotal _ controls = null controls
      -- helper: supplied occurrence plus one generated occurrence.
      twoTotal time controls = controls == [time]
  in conjoin
    [ permit oneTotal [] [10, 20] === True
    , permit oneTotal [32] [10, 20] === False
    , permit twoTotal [32] [10, 20] === True
    , permit twoTotal [] [10, 20] === False
    , permit oneTotal [] [10] === False
    , permit twoTotal [32, 32] [10, 20] === False
    ]

-- OnCompletedPolicy.md A8, R7, R8, A6(b); RULINGS.md RG23.
-- With d=2 and undelivered p=5, [2,5] is ordered and bounded.
-- A8(a) rejects the extra 2; an explicit A8(b) permitted set admits it.
-- The required occurrence is removed exactly once before checking extras.
prop_additionalFlushReading :: Property
prop_additionalFlushReading =
  let prefix = checkedPrefix [Start 0 7 2]
      -- helper
      permit additional controls =
        let readings = (controlReadings (\_ -> False))
              { additionalFlushPunctuations = additional }
        in completionPermitted
             (UndeliveredPunctuation 5 LaterPunctuationTime) readings
             FlushOnCompletion prefix controls pendingFixture [10]
      -- helper: A8(a), no other punctuation.
      noneOther _ extras = null extras
      -- helper: A8(b), zero or one other punctuation at or before latest.
      anotherAtOrBefore time extras =
        length extras <= 1 && all (<= time) extras
  in conjoin
    [ permit noneOther [5] === True
    , permit noneOther [2, 5] === False
    , permit noneOther [5, 5] === False
    , permit anotherAtOrBefore [2, 5] === True
    , permit anotherAtOrBefore [5, 5] === True
    , permit anotherAtOrBefore [5] === True
    ]

-- OnCompletedPolicy.md R7, R8, A4, A8; RULINGS.md RG23.
-- Each negative probe below has exactly the named failed conjunct:
-- required occurrence, upper bound, control order, A8 predicate, or
-- supplied-infinity timestamp equality. The last uses the requirement
-- helper to isolate equality from the separate delivered-prefix bound.
prop_completionControlGuards :: Property
prop_completionControlGuards =
  let prefix = checkedPrefix [Start 0 7 2]
      -- helper
      permit additional controls =
        let readings = (controlReadings (\_ -> False))
              { additionalFlushPunctuations = additional }
        in completionPermitted
             (UndeliveredPunctuation 5 LaterPunctuationTime) readings
             FlushOnCompletion prefix controls pendingFixture [10]
      supplied = (controlReadings null)
        { infinityPunctuationContext =
            SuppliedInfinityPunctuations (\_ _ -> True) }
  in conjoin
    [ permit (\_ _ -> True) [2] === False
    , permit (\_ _ -> True) [5, 6] === False
    , permit (\_ _ -> True) [5, 2] === False
    , permit (\_ _ -> False) [5] === False
    , permit (\_ _ -> True) [2, 5] === True
    , completionRequirementSatisfied supplied (CompleteAtInfinity 32)
        [31, 32] pendingFixture [10, 20] === False
    , completionRequirementSatisfied supplied (CompleteAtInfinity 32)
        [32] pendingFixture [10, 20] === True
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("M17 delivered-prefix frontiers", prop_prefixFrontiers)
  , ("M18/M20/M22/M32 progress from prefixes", prop_prefixProgressGates)
  , ("M21 EndOfStream effects", prop_endOfStreamEffects)
  , ("M21/RG23 Flush effects", prop_flushCompletionEffects)
  , ("M21 None effects", prop_noneCompletionEffects)
  , ("A3 empty Flush reading and guards", prop_emptyFlushReadingAndGuards)
  , ("R8/A3 every no-data prefix", prop_noDataFlushUsesReading)
  , ("A4 supplied infinity alternatives", prop_suppliedInfinityReading)
  , ("A8 additional Flush punctuation", prop_additionalFlushReading)
  , ("R7/R8/A4/A8 isolated control guards", prop_completionControlGuards)
  ]
