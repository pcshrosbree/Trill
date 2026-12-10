module Trill.Formal.BoundaryProps where

import Data.List (permutations)
import qualified Data.Map.Strict as Map
import Test.QuickCheck
import Trill.Formal.Contracts
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- helper: polymorphic fixture constructor in the same small domain.
canonicalOther :: [Event key payload] -> WellFormed key payload
canonicalOther events =
  case logicalStream Core.testDomain events of
    Just stream -> stream
    Nothing -> error "BoundaryProps: invalid logical-event fixture"

-- helper: heterogeneous equijoin followed by regrouping and projection.
joinSnapshot ::
  Bag (Int, Int) -> Bag (Int, Bool) -> Bag ((Int, Bool), String)
joinSnapshot left right =
  Map.fromListWith (+)
    [ (((key, flag), show payload), leftCount * rightCount)
    | ((key, payload), leftCount) <- Map.toList left
    , ((otherKey, flag), rightCount) <- Map.toList right
    , key == otherKey
    ]

-- helper: event implementation of that fixture query.
joinExample ::
  WellFormed Int Int -> WellFormed Int Bool -> WellFormed (Int, Bool) String
joinExample left right =
  canonicalOther
    [ Event (key, flag) (show payload) start end
    | Event key payload leftStart leftEnd <- logicalEvents left
    , Event otherKey flag rightStart rightEnd <- logicalEvents right
    , key == otherKey
    , let start = max leftStart rightStart
    , let end = min leftEnd rightEnd
    , start < end
    ]

-- _temporal-model.md M1, M28, M29.
-- Large parameters are symbolic interpretations, not platform constant claims.
prop_domainAndPointBoundaries :: Property
prop_domainAndPointBoundaries =
  conjoin
    [ property (validDomain (TimeDomain 9223372036854775807))
    , property (validDomain (TimeDomain 9223372036854775808))
    , property (not (validDomain (TimeDomain (-1))))
    , conjoin
        [ pointEvent Core.testDomain (0 :: Int) (7 :: Int) time === Nothing
        | time <- [-1, 32, 33]
        ]
    , pointEvent (TimeDomain 0) (0 :: Int) (7 :: Int) 0 === Nothing
    , pointEvent (TimeDomain 9223372036854775808)
        (0 :: Int) (7 :: Int) 0 === Just (Event 0 7 0 1)
    , forAll (elements [0, 1, 31]) $ \time ->
        case pointEvent Core.testDomain (0 :: Int) (7 :: Int) time of
          Nothing -> counterexample "valid point rejected" False
          Just event ->
            let stream = Core.canonical [event]
            in conjoin
              [ snapshotAt at stream ===
                  Just (if at == time then bag [(0, 7)] else bag [])
              | at <- [0 .. 31]
              ]
    ]

-- _temporal-model.md M1, M21, MC3.
prop_completionRejectsInvalidArguments :: Property
prop_completionRejectsInvalidArguments =
  conjoin
    [ conjoin
        [ completionRequirement Core.testDomain policy (Just time) === Nothing
        | time <- [-1, 33]
        ]
      .&&. conjoin
        [ completionRequirement domain policy Nothing === Nothing
        | domain <- [TimeDomain 0, TimeDomain (-1)]
        ]
    | policy <- [EndOfStream, FlushOnCompletion, NoneOnCompletion]
    ]

-- _temporal-model.md M16, M20, M21; RULINGS.md RG23, Consequences.
-- Infinity punctuation is possible when no data remains. Unlike data,
-- its release does not unconditionally require both input frontiers.
prop_completionPunctuationCanBeReleased :: Property
prop_completionPunctuationCanBeReleased =
  case completionRequirement Core.testDomain EndOfStream (Just 1) of
    Just (CompleteAtInfinity time) ->
      let control :: Item Int Int
          control = Punctuation time
          invalidStart :: Item Int Int
          invalidStart = Start 0 7 time
          -- helper
          release = binaryItemReleasePermitted Core.testDomain noRemainingOutput
      in conjoin
        [ property (binaryReleasePermitted Core.testDomain time time time)
        , property (release time time control)
        , property (release 31 time control)
        , property (release time 31 control)
        , property (not (release time time invalidStart))
        , property (not (binaryReleasePermitted Core.testDomain 32 32 33))
        , property (not (binaryReleasePermitted Core.testDomain (-1) 32 0))
        , property (not (binaryReleasePermitted Core.testDomain 32 33 0))
        ]
    _ -> counterexample "EndOfStream did not request infinity" False

-- _temporal-model.md M12, M13, M16.
prop_keysPayloadExpressionsAndControls :: Property
prop_keysPayloadExpressionsAndControls =
  let event :: Ungrouped Int
      event = Event () 7 1 3
      expression :: PayloadExpression Int Int
      expression = (+ 1)
      dataItems :: [Item Int Int]
      dataItems = [Interval 0 7 1 3, Start 42 7 1, End 9 7 1 3]
      control :: Item Int Int
      control = Punctuation 2
  in conjoin
    [ snapshotAt 1 (canonicalOther [event]) === Just (bag [((), 7)])
    , property (all isData dataItems)
    , property (not (isData control))
    , map itemPayload dataItems === replicate 3 (Just 7)
    , map (applyPayloadExpression expression) dataItems === replicate 3 (Just 8)
    , itemPayload control === Nothing
    , applyPayloadExpression expression control === Nothing
    ]

-- _temporal-model.md MA7, C1, C3; RULINGS.md RG6.
prop_unmatchedEndReadingsAffectProcessing :: Property
prop_unmatchedEndReadingsAffectProcessing =
  let prefix :: [Item Int Int]
      prefix = [Start 0 7 1, Interval 1 8 2 6]
      orphan = End 0 9 1 5
      matchingEnd = End 0 7 1 5
      -- helper
      permitted reading response =
        unmatchedEndResponsePermitted Core.testDomain NoSuppliedComparer
          reading prefix orphan response
      responses =
        [ InputOutsideModel, DroppedUnmatchedEnd prefix, InputReportedError ]
      readings =
        [ OutsideModelReading, IgnoreUnmatchedEndReading
        , ErrorOnUnmatchedEndReading
        ]
  in conjoin
    [ conjoin
        [ permitted reading response === Just (response == expected)
        | (reading, expected) <- zip readings responses
        , response <- responses
        ]
    , permitted IgnoreUnmatchedEndReading (DroppedUnmatchedEnd []) === Just False
    , unmatchedEndResponsePermitted Core.testDomain NoSuppliedComparer
        IgnoreUnmatchedEndReading prefix matchingEnd
        (DroppedUnmatchedEnd prefix) === Nothing
    , unmatchedEndResponsePermitted Core.testDomain NoSuppliedComparer
        IgnoreUnmatchedEndReading prefix (End 0 9 1 32)
        (DroppedUnmatchedEnd prefix) === Nothing
    , property
        (not (wellFormed Core.testDomain NoSuppliedComparer (prefix ++ [orphan])))
    , property (wellFormed Core.testDomain NoSuppliedComparer prefix)
    ]

-- _temporal-model.md M9, M10, M25.
prop_heterogeneousBinaryContracts :: Property
prop_heterogeneousBinaryContracts =
  let left = Core.canonical [Event 0 7 1 5]
      leftPieces = Core.canonical [Event 0 7 1 3, Event 0 7 3 5]
      right :: WellFormed Int Bool
      right = canonicalOther [Event 0 True 2 6]
      rightPieces :: WellFormed Int Bool
      rightPieces = canonicalOther [Event 0 True 2 4, Event 0 True 4 6]
      rightDuplicated = canonicalOther [Event 0 True 2 6, Event 0 True 2 6]
      expected = canonicalOther [Event (0, True) "7" 2 5]
      wrong = canonicalOther [Event (0, True) "7" 2 3]
      duplicated = Core.canonical [Event 0 7 1 5, Event 0 7 1 5]
      projected = canonicalOther [Event (0, True) "7" 1 5]
      -- helper: a snapshot query that changes the grouping key.
      regroup snapshots =
        Map.fromListWith (+)
          [ (((key, True), show payload), multiplicity)
          | snapshot <- snapshots
          , ((key, payload), multiplicity) <- Map.toList snapshot
          ]
      -- helper: event-sensitive query depending only on the right input.
      rightStarts :: WellFormed Int Int -> WellFormed Int Bool -> WellFormed Int Int
      rightStarts _ input = Core.canonical
        [ Event key (fromInteger start) start end
        | Event key _ start end <- logicalEvents input
        ]
  in conjoin
    [ property (snapshotLaw2 joinSnapshot left right expected)
    , property (snapshotLaw2 joinSnapshot leftPieces rightPieces expected)
    , property (not (snapshotLaw2 joinSnapshot left right wrong))
    , property (not (snapshotLaw2 joinSnapshot duplicated right expected))
    , property (snapshotLaw regroup [left] projected)
    , property (viewUpdateLawAt2 joinExample left right leftPieces rightPieces)
    , property (not (viewUpdateLawAt2
        (\input _ -> Core.selectStartTimes input)
        left right leftPieces rightPieces))
    , property (viewUpdateLawAt2 joinExample left right duplicated right)
    , property (not (snapshotEquivalent
        (joinExample left right) (joinExample duplicated right)))
    , property (snapshotEquivalent right rightPieces)
    , property (not (viewUpdateLawAt2 rightStarts left right left rightPieces))
    , property (not (snapshotEquivalent right rightDuplicated))
    , property (not (snapshotEquivalent
        (joinExample left right) (joinExample left rightDuplicated)))
    , property (viewUpdateLawAt2 joinExample left right left rightDuplicated)
    ]

-- RULINGS.md RG23, Decides.
-- Every pair of kinds participates, independently of edge matching.
prop_orderIncludesEveryItemKind :: Property
prop_orderIncludesEveryItemKind =
  let -- helper: valid individual items at the specified sync time.
      at :: Time -> [Item Int Int]
      at time =
        [ Interval 0 7 time 20, Start 0 7 time
        , End 0 7 0 time, Punctuation time
        ]
  in conjoin
    [ conjoin
        [ orderedItems [earlier, later] === True
        , orderedItems [later, earlier] === False
        ]
    | earlier <- at 2
    , later <- at 3
    ]

-- RULINGS.md RG23, Scope.
prop_ingressStreamMustBeOrdered :: Property
prop_ingressStreamMustBeOrdered =
  let bad :: [Item Int Int]
      bad = [Start 0 7 3, Punctuation 2]
      check = streamOrderCondition StreamDeliveredByIngress UnpartitionedOrder
      wrap = map (PartitionItem ())
  in conjoin
    [ check (wrap bad) === False
    , check (wrap (reverse bad)) === True
    , wellFormed Core.testDomain NoSuppliedComparer bad === False
    , wellFormed Core.testDomain NoSuppliedComparer (reverse bad) === True
    ]

-- RULINGS.md RG23, Scope.
prop_operatorStreamMustBeOrdered :: Property
prop_operatorStreamMustBeOrdered =
  let bad :: [Item Int Int]
      bad = [Punctuation 3, Punctuation 2]
      check = streamOrderCondition StreamProducedByOperator UnpartitionedOrder
      wrap = map (PartitionItem ())
  in conjoin
    [ check (wrap bad) === False
    , check (wrap (reverse bad)) === True
    , map malformedOutputItems
        (observeOutput Core.testDomain NoSuppliedComparer bad) === [Just bad]
    , wellFormed Core.testDomain NoSuppliedComparer (reverse bad) === True
    ]

-- RULINGS.md RG23, Scope and Does not decide.
prop_ingressArrivalsHaveNoOrderPrecondition :: Property
prop_ingressArrivalsHaveNoOrderPrecondition =
  let arrivals :: [OrderingItem Int Int Int]
      arrivals =
        [ PartitionItem 0 (Punctuation 4), PartitionItem 0 (Start 0 7 3)
        , PartitionItem 0 (Punctuation 3), PartitionItem 0 (Punctuation 2)
        ]
  in conjoin
    [ conjoin
        [ streamOrderCondition ArrivalsSuppliedToIngress layout arrivals === True
        , streamOrderCondition StreamDeliveredByIngress layout arrivals === False
        ]
    | layout <- [UnpartitionedOrder, PartitionedOrder]
    ]

-- RULINGS.md RG23, Decides and Does not decide.
-- Cross-partition decreases pass RG23 alone; grouping keys share a clock.
prop_orderIsWithinEachPartition :: Property
prop_orderIsWithinEachPartition =
  let interleaved :: [OrderingItem Int Int Int]
      interleaved =
        [ PartitionItem 0 (Start 7 1 4), PartitionItem 1 (Punctuation 1)
        , PartitionItem 0 (Punctuation 5), PartitionItem 1 (Start 7 1 2)
        ]
      samePartition :: [OrderingItem Int Int Int]
      samePartition =
        [ PartitionItem 0 (Start 7 1 4), PartitionItem 1 (Punctuation 9)
        , PartitionItem 0 (Start 8 1 3)
        ]
  in conjoin
    [ conjoin
        [ streamOrderCondition scope PartitionedOrder interleaved === True
        , streamOrderCondition scope UnpartitionedOrder interleaved === False
        , streamOrderCondition scope PartitionedOrder samePartition === False
        ]
    | scope <- [StreamDeliveredByIngress, StreamProducedByOperator]
    ]

-- RULINGS.md RG23; _temporal-model.md MA5.
-- Every tie permutation satisfies RG23 alone.
prop_equalSyncOrderIsUnspecified :: Property
prop_equalSyncOrderIsUnspecified =
  let items :: [Item Int Int]
      items = [Punctuation 2, Punctuation 2, Start 0 7 2, End 0 7 0 2]
  in conjoin
    [ conjoin
        [ permittedOrder items candidate === True
        , streamOrderCondition scope layout
            (map (PartitionItem ()) candidate) === True
        ]
    | candidate <- permutations items
    , scope <- [StreamDeliveredByIngress, StreamProducedByOperator]
    , layout <- [UnpartitionedOrder, PartitionedOrder]
    ]

-- RULINGS.md RG23; _temporal-model.md MA4.
-- The subsequence order condition selects neither counts nor timestamps.
prop_orderDoesNotSelectOutputPunctuations :: Property
prop_orderDoesNotSelectOutputPunctuations =
  let permit = punctuationsPermitted Core.testDomain (\_ _ -> True) [[1, 4]]
  in conjoin
    [ conjoin [permit times === True | times <- [[], [0], [2, 2], [31, 32]]]
    , permit [3, 2] === False
    , punctuationsPermitted Core.testDomain (\_ _ -> False) [[1, 4]] [2] === False
    , permit [2] === True
    , orderedItems [Start (0 :: Int) (7 :: Int) 3, Punctuation 2] === False
    ]

-- RULINGS.md RG23, Does not decide; RG19, RG21.
-- Passing this condition does not establish low-watermark validity.
prop_lowWatermarksAreOutsideThisOrderRule :: Property
prop_lowWatermarksAreOutsideThisOrderRule =
  let controls :: [OrderingItem Int Int Int]
      controls = [LowWatermark 9, LowWatermark 1]
      earlier = PartitionItem 0 (Start 0 7 2)
      later = PartitionItem 0 (Punctuation 3)
  in conjoin
    [ conjoin
        [ streamOrderCondition scope layout controls === True
        , streamOrderCondition scope layout
            (earlier : controls ++ [later]) === True
        , streamOrderCondition scope layout
            (later : controls ++ [earlier]) === False
        , streamOrderCondition scope layout
            (LowWatermark 9 : [earlier, later]) === True
        ]
    | scope <- [StreamDeliveredByIngress, StreamProducedByOperator]
    , layout <- [UnpartitionedOrder, PartitionedOrder]
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("M1/M28 domain and point boundaries", prop_domainAndPointBoundaries)
  , ("M21 invalid completion arguments", prop_completionRejectsInvalidArguments)
  , ("RG23/M21 completion punctuation release", prop_completionPunctuationCanBeReleased)
  , ("M12/M13/M16 keys and payload access", prop_keysPayloadExpressionsAndControls)
  , ("MA7 processing responses", prop_unmatchedEndReadingsAffectProcessing)
  , ("M9/M25 heterogeneous binary contracts", prop_heterogeneousBinaryContracts)
  , ("RG23 every item kind", prop_orderIncludesEveryItemKind)
  , ("RG23 delivered ingress stream", prop_ingressStreamMustBeOrdered)
  , ("RG23 operator stream", prop_operatorStreamMustBeOrdered)
  , ("RG23 ingress arrivals excluded", prop_ingressArrivalsHaveNoOrderPrecondition)
  , ("RG23 within each partition", prop_orderIsWithinEachPartition)
  , ("RG23 equal sync times", prop_equalSyncOrderIsUnspecified)
  , ("RG23 MA4 remains open", prop_orderDoesNotSelectOutputPunctuations)
  , ("RG23 low watermarks excluded", prop_lowWatermarksAreOutsideThisOrderRule)
  ]
