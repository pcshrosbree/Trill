module Trill.Formal.Round12Props where

import Data.List (inits, sortOn)
import Data.Maybe (isJust, isNothing)
import Data.Word (Word64)
import Test.QuickCheck
  (Gen, Property, arbitrary, conjoin, forAll, property, (===))
import qualified Trill.Formal.Batch3Props as Shared
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Model
import qualified Trill.Formal.Sum as S
import qualified Trill.Formal.SumProps as SP
import qualified Trill.Formal.TumblingWindowLifetime as T
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper: check lookups without filtering away an invalid supplied time.
lookupsTotal ::
  (Ord key, Ord payload) =>
  [Time] -> WellFormed key payload -> Property
lookupsTotal times stream =
  conjoin [isJust (snapshotAt time stream) === yes | time <- times]

-- Count.md R1-R7, A5; Sum.md R1-R5, A3; Aggregate.md R1-R4;
-- _temporal-model.md M1, M8, M29; RG6, RG31 item 2, RG32 item 1.
-- Check the union of input/output changes with heterogeneous payloads.
-- Exercise both sumTimes branches, including every concrete BigInteger time.
-- GuardProps.prop_wellFormedLookupsTotal separately checks constructor probes
-- across valid and invalid domains; it remains unchanged.
prop_batch3LookupsTotal :: Property
prop_batch3LookupsTotal =
  forAll Core.genStream $ \left ->
    forAll Core.genStream $ \right ->
      conjoin
        [ checkPair input output
        | input <-
            [left, Core.canonical [], Core.canonical [Event 0 7 31 32]]
        , output <-
            [right, Core.canonical [], Core.canonical [Event 0 7 0 32]]
        ]
  where
    -- helper: all fixtures retain the common domain and original endpoints.
    checkPair :: WellFormed Int Int -> WellFormed Int Int -> Property
    checkPair input output =
      let countOutput :: WellFormed Int Word64
          countOutput = Shared.wf (asIntervals
            [ Event key (fromIntegral payload) start end
            | Event key payload start end <- logicalEvents output
            ])
          sumInput :: WellFormed Int (Maybe Integer)
          sumInput = Shared.wf (asIntervals
            [ Event key (Just (toInteger payload)) start end
            | Event key payload start end <- logicalEvents input
            ])
          sumOutput :: WellFormed Int Integer
          sumOutput = Shared.wf (asIntervals
            [ Event key (toInteger payload) start end
            | Event key payload start end <- logicalEvents output
            ])
          times =
            changeTimes input ++ changeTimes output
              ++ changeTimes countOutput ++ changeTimes sumInput
              ++ changeTimes sumOutput
              ++ concat
                   [ S.sumTimes configured sumInput
                   | configured <- [SP.readings, SP.bounded S.SumWrap]
                   ]
      in conjoin
        [ domainOf input === domainOf output
        , domainOf input === domainOf countOutput
        , domainOf input === domainOf sumInput
        , domainOf input === domainOf sumOutput
        , lookupsTotal times input
        , lookupsTotal times output
        , lookupsTotal times countOutput
        , lookupsTotal times sumInput
        , lookupsTotal times sumOutput
        ]

-- helper: recognize physical constructors independently of the operators.
isStart :: Item key payload -> Bool
isStart (Start _ _ _) = True
isStart _ = False

-- helper: recognize physical constructors independently of the operators.
isEnd :: Item key payload -> Bool
isEnd (End _ _ _ _) = True
isEnd _ = False

-- helper: each prefix containing an End must already contain a Start.
-- Checking every prefix establishes the order needed by short-circuiting any.
startsBeforeEnds :: WellFormed key payload -> Property
startsBeforeEnds stream =
  conjoin
    [ property (not (any isEnd prefix) || any isStart prefix)
    | prefix <- inits (physicalItems stream)
    ]

-- _temporal-model.md M4-M6, C3, MA7, MA8; RULINGS.md RG2, RG6.
-- End-only presentations have no WellFormed witness, even with a comparer
-- that accepts every payload pair. Intervals cannot supply matching starts.
-- Positive controls include duplicate closed edges, an open start,
-- intervals and punctuation; generated witnesses cover both encodings.
prop_endRequiresStart :: Property
prop_endRequiresStart =
  forAll Core.genStream $ \stream ->
    forAll Core.genEvents $ \events ->
      let paired = sortOn syncTime
            (asIntervals events ++
              [ Start 0 7 1, Start 0 7 1
              , End 0 7 1 5, End 0 7 1 5
              , Start 1 8 6, Punctuation 32
              ])
          orphaned = filter (not . isStart) paired
          matchingReadings :: [Matching Int]
          matchingReadings =
            [ NoSuppliedComparer
            , SuppliedComparerDecides (\_ _ -> yes)
            , ValueDespiteSuppliedComparer
            , OtherMatchingReading (\_ _ -> yes)
            ]
      in conjoin
        [ startsBeforeEnds stream
        , any isEnd orphaned === yes
        , any isStart orphaned === no
        , conjoin
            [ let witnesses =
                    interpretations Core.testDomain matching paired
              in conjoin
                [ null witnesses === no
                , conjoin (map startsBeforeEnds witnesses)
                , interpretations Core.testDomain matching orphaned === []
                ]
            | matching <- matchingReadings
            ]
        ]

-- TumblingWindowLifetime.md R1-R4, C1, A3, A4; RULINGS.md RG3, RG4.
-- On finite, defined event lists, Nothing occurs exactly for a nonpositive
-- duration and a nonempty list. Empty traversal succeeds for every duration.
-- Positive duration is tested on every run, including noncanonical offsets
-- and endpoints beyond MaxSyncTime; these are later issues, not Nothing.
prop_tumblingEventsNothingIff :: Property
prop_tumblingEventsNothingIff =
  forAll Core.genStream $ \input ->
    forAll (arbitrary :: Gen Integer) $ \duration ->
      forAll (arbitrary :: Gen Integer) $ \offset ->
        conjoin
          [ isNothing (T.tumblingEvents selectedDuration selectedOffset events)
              === (selectedDuration <= 0 && not (null events))
          | selectedDuration <- [duration, 0, -1, 1, 33, abs duration + 1]
          , selectedOffset <- [offset, -100, 0, 100]
          , events <-
              [ []
              , logicalEvents input
              , [Event 0 7 0 1]
              , [Event 0 7 31 32]
              ]
          ]

-- helper: every retained law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round12.batch3LookupsTotal", prop_batch3LookupsTotal)
  , ("Round12.endRequiresStart", prop_endRequiresStart)
  , ("Round12.tumblingEventsNothingIff", prop_tumblingEventsNothingIff)
  ]
