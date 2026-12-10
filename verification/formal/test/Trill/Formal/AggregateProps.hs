{-# LANGUAGE GADTs #-}

module Trill.Formal.AggregateProps where

import qualified Data.Map.Strict as Map
import Data.Word (Word64)
import Test.QuickCheck hiding (total)
import Trill.Formal.Aggregate
import qualified Trill.Formal.Batch3Props as Shared
import qualified Trill.Formal.Count as Count
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus(..))
import Trill.Formal.Model
import Trill.Formal.Punctuation
import qualified Trill.Formal.Sum as Sum
import Trill.Formal.Types
import Trill.Formal.Where (FilteredEmptyReading(..))

-- helper
domain :: TimeDomain
domain = TimeDomain 32

-- helper
wf :: (Eq key, Eq payload) => [Item key payload] -> WellFormed key payload
wf = Shared.wf

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper
emptiness :: AggregateEmptiness
emptiness = AggregateEmptiness SuppressWhenNonePass SupplyEmptyPositionValues

-- helper
settings :: AggregateReadings Int (Maybe Integer) result
settings = AggregateReadings (const OrdinaryLambdas) emptiness AggregateInputChanges
  (const yes) (\_ controls -> null controls) (const no) (\_ _ _ -> False)

-- helper
readings :: AggregateReadings Int (Maybe Integer) Integer
readings = settings

-- Count.md R1, R3, R5; Aggregate.md R9.
countPosition :: Position (Maybe Integer) Word64 Count.CountFault
countPosition = Position Window (const yes)
  (Count.countNumber Count.CountRaise . bagSize)

-- Sum.md R1, R8, R15, C3, A3; RG29 part 2, RG31 item 2; Aggregate.md R9.
-- Exact Integer specialization; fixtures establish no capacity exhaustion.
sumPosition :: Position (Maybe Integer) Integer Count.CountFault
sumPosition = Position Window (const yes) (Sum.sumValues Right)

-- helper
combined :: AggregateCall (Maybe Integer) (Word64, Integer) Integer Count.CountFault
combined = Many (MorePositions countPosition (LastPosition sumPosition))
  (\(count, total) -> Right (100 * toInteger count + total))

-- helper
returned :: [Event Int Integer] -> AggregateObservation Int Integer
returned = AggregateReturned . Accepted . wf . asIntervals

-- helper
other :: ErrorExplanation
other = ErrorExplanation (FailureIdentity "open") OtherFailure yes yes

-- Aggregate.md R1-R6, R9, R12.
prop_sameSnapshotAndKeys :: Property
prop_sameSnapshotAndKeys =
  let snapshot = bag [(0 :: Int, Just 5), (0, Nothing), (0, Just 5), (1, Just 9)]
  in conjoin
    [ aggregateSnapshot emptiness combined snapshot ===
        Right (bag [(0 :: Int, 310 :: Integer), (1, 109)])
    , aggregateSnapshot emptiness combined
        (Map.empty :: Bag (Int, Maybe Integer)) === Right Map.empty
    , aggregateSnapshot emptiness (One sumPosition)
        (bag [(0 :: Int, Just 5), (0, Just (-5))]) === Right (bag [(0, 0)])
    , aggregateSnapshot emptiness (One sumPosition)
        (bag [(0 :: Int, Nothing)]) === Right (bag [(0, 0)])
    ]

-- Aggregate.md R3, A4(i), A4(ii); Where.md R9, A4.
prop_filteredPositions :: Property
prop_filteredPositions =
  let rejected = Position (FilteredWindow (const no)) (const yes) (Right . bagSize)
      passing = Position Window (const yes) (Right . bagSize)
      mixed :: AggregateCall (Maybe Integer) (Integer, Integer) Integer ()
      mixed = Many (MorePositions passing (LastPosition rejected))
        (\(left, right) -> Right (10 * left + right))
      allRejected :: AggregateCall (Maybe Integer) Integer Integer ()
      allRejected = One rejected
      rows = bag [Just (5 :: Integer)]
      reportAll = emptiness {allPositionsEmpty = ReportZeroPassingValue}
      suppressMixed = emptiness {somePositionsEmpty = SuppressMixedPositions}
  in conjoin
    [ aggregateValue emptiness mixed rows === Right (Just 10)
    , aggregateValue suppressMixed mixed rows === Right Nothing
    , aggregateValue emptiness allRejected rows === Right Nothing
    , aggregateValue reportAll allRejected rows === Right (Just 0)
    , aggregateValue reportAll allRejected Map.empty === Right Nothing
    ]

-- Aggregate.md R3, R6.
prop_positionIndependence :: Property
prop_positionIndependence =
  forAll (resize 10 (listOf (choose (-20, 20)))) $ \values ->
    let rows = bag (map Just values)
        swapped = Many (MorePositions sumPosition (LastPosition countPosition))
          (\(total, count) -> Right (100 * toInteger count + total))
    in conjoin
      [ callValue combined rows === callValue swapped rows
      , positionValue sumPosition rows === Right (sum values)
      , positionValue countPosition rows === Right (fromIntegral (length values))
      ]

-- helper
data PackedPositions where
  PackedPositions :: Positions (Maybe Integer) values () -> PackedPositions

-- helper
packed :: Int -> PackedPositions
packed number
  | number <= 1 = PackedPositions (LastPosition position)
  | otherwise =
      case packed (number - 1) of
        PackedPositions rest -> PackedPositions (MorePositions position rest)
  where
    -- helper
    position = Position Window (const yes) (Right . bagSize)

-- helper
validPacked :: Int -> Bool
validPacked number =
  case packed number of
    PackedPositions positions ->
      validAggregateCall (Many positions (\_ -> Right (0 :: Integer)))

-- Aggregate.md G1-G15.
prop_arities :: Property
prop_arities = conjoin
  [ validAggregateCall (One sumPosition) === yes
  , validPacked 1 === no
  , validPacked 2 === yes
  , validPacked 15 === yes
  , validPacked 16 === no
  , aggregatePermitted readings SnapshotAggregate
      (Many (LastPosition sumPosition) Right)
      (wf [Interval 0 (Just 1) 1 3]) (returned [Event 0 1 1 3]) === no
  ]

-- Aggregate.md R1, R2, R4, R5, R12, A2; _temporal-model.md MA4, M1, M12.
prop_relationGuards :: Property
prop_relationGuards =
  let input = wf [Interval 0 (Just 1) 1 3]
      correct = returned [Event 0 1 1 3]
      -- helper
      permits = aggregatePermitted readings SnapshotAggregate (One sumPosition)
  in conjoin
    [ permits input correct === yes
    , permits (wf []) (returned []) === yes
    , permits input (returned [Event 0 99 1 3]) === no
    , permits input (returned [Event 1 1 1 3]) === no
    , permits input (returned [Event 0 1 1 4]) === no
    , permits input (returned []) === no
    , permits input (returned [Event 0 1 1 3, Event 0 1 1 3]) === no
    , permits (wf []) correct === no
    , aggregatePermitted readings {aggregatePhysical = null}
        SnapshotAggregate (One sumPosition) input correct === no
    , permits input (AggregateReturned (Accepted
        (wf [Interval 0 1 1 3, Punctuation 3]))) === no
    , permits input (AggregateReturned (Accepted
        (Shared.wfIn (TimeDomain 64) [Interval 0 1 1 3]))) === no
    ]

-- Aggregate.md R9; Count.md R10; Sum.md R10.
-- Independent relations, multiple keys and changes, admitted and rejected outputs.
prop_directOperatorEquivalence :: Property
prop_directOperatorEquivalence =
  forAll (choose (1, 10)) $ \number ->
    forAll (choose (-10, 10)) $ \value ->
      let input = wf (asIntervals
            (replicate number (Event 0 (Just value) 1 3)
              ++ [Event 0 (Just 7) 3 5, Event 1 (Just 9) 1 5]))
          countEvents = [Event 0 (fromIntegral number :: Word64) 1 3,
                         Event 0 1 3 5, Event 1 1 1 5]
          sumEvents = [Event 0 (toInteger number * value) 1 3,
                       Event 0 7 3 5, Event 1 9 1 5]
          countReadings = Count.CountReadings Count.CountRaise Count.CountInputChanges
            (const yes) (\_ controls -> null controls) (\_ _ -> False)
          sumReadings = Sum.SumReadings (const OrdinaryLambdas)
            (Sum.PureSumSelector Right) (Sum.SumBigInteger id id)
            (\_ _ _ -> False) (const no) Sum.SumInputChanges (const yes)
            (\_ controls -> null controls) (\_ _ _ -> False)
          -- helper
          candidates events =
            [ (asIntervals events, yes), ([], no)
            , (asIntervals [Event key (v + 1) a b | Event key v a b <- events], no)
            , (asIntervals [Event (key + 10) v a b | Event key v a b <- events], no)
            , (asIntervals events ++ [Punctuation 5], no)
            ]
      in conjoin
        [ conjoin
            [ Count.countPermitted countReadings input
                (Count.CountReturned (Accepted (wf items))) === expected
            , aggregatePermitted settings SnapshotAggregate (One countPosition)
                input (AggregateReturned (Accepted (wf items))) === expected
            ] | (items, expected) <- candidates countEvents
        ] .&&. conjoin
        [ conjoin
            [ Sum.sumPermitted
                (sumReadings :: Sum.SumReadings Int (Maybe Integer) Integer ())
                input (Sum.SumReturned (Accepted (wf items))) === expected
            , aggregatePermitted readings SnapshotAggregate (One sumPosition)
                input (AggregateReturned (Accepted (wf items))) === expected
            ] | (items, expected) <- candidates sumEvents
        ]

-- Aggregate.md A1, R7.
prop_mergedEventForm :: Property
prop_mergedEventForm =
  let call = Many (MorePositions countPosition (LastPosition sumPosition))
        (\_ -> Right (7 :: Integer))
      input = wf [Interval 0 (Just 1) 1 3, Interval 0 (Just 9) 3 5]
      split = returned [Event 0 7 1 3, Event 0 7 3 5]
      joined = returned [Event 0 7 1 5]
      valuesOnly = readings {aggregateCuts = AggregateValueChanges}
  in conjoin
    [ aggregatePermitted readings SnapshotAggregate call input split === yes
    , aggregatePermitted readings SnapshotAggregate call input joined === no
    , aggregatePermitted valuesOnly SnapshotAggregate call input joined === yes
    , aggregatePermitted valuesOnly SnapshotAggregate call input split === no
    , aggregatePermitted readings SnapshotAggregate call
        (wf [Interval 0 (Just 1) 1 5])
        (returned [Event 0 7 1 2, Event 0 7 2 5]) === no
    ]

-- Aggregate.md G1, R1, A3: null G1 values are ordinary results.
-- These Left fixtures do not establish a query-text request under RG40.
prop_nullAndThrownPositions :: Property
prop_nullAndThrownPositions =
  let input = wf [Interval 0 (Just 1) 1 3]
      nullPosition :: Position (Maybe Integer) (Maybe Integer) ()
      nullPosition = Position Window (const yes) (\_ -> Right Nothing)
      nullSettings = settings
        {aggregateNullResult = maybe yes (const no), aggregateOpen = \_ _ _ -> True}
      nullResult = AggregateReturned (Accepted (wf [Interval 0 Nothing 1 3]))
      failedPosition :: Position (Maybe Integer) Integer ()
      failedPosition = Position Window (const yes) (\_ -> Left ())
      openSettings = readings {aggregateOpen = \_ _ _ -> True}
      throwingMerger = Many (MorePositions sumPosition (LastPosition sumPosition))
        (\_ -> Left Count.CountOverflowed)
      nullMerger = Many (MorePositions nullPosition (LastPosition nullPosition))
        (\_ -> Right (Nothing :: Maybe Integer))
  in conjoin
    [ aggregatePermitted nullSettings SnapshotAggregate (One nullPosition)
        input nullResult === yes
    , aggregatePermitted nullSettings SnapshotAggregate (One nullPosition)
        input (AggregateReturned (Failed other)) === no
    , aggregatePermitted nullSettings OpenMergerBehavior (One nullPosition)
        input (AggregateReturned (Failed other)) === no
    , aggregatePermitted openSettings SnapshotAggregate (One failedPosition)
        input (AggregateReturned (Failed other)) === no
    , aggregatePermitted openSettings SnapshotAggregate throwingMerger
        input (AggregateReturned (Failed other)) === yes
    , aggregatePermitted nullSettings SnapshotAggregate nullMerger
        input (AggregateReturned (Failed other)) === yes
    ]

-- Aggregate.md R10, A3, A5, A6; RULINGS.md RG6.
prop_openCases :: Property
prop_openCases =
  let input = wf [Interval 0 (Just 1) 1 3]
      failure = AggregateReturned (Failed other)
      configured = readings {aggregateOpen = \_ _ _ -> True}
      undefinedPosition :: Position (Maybe Integer) Integer Count.CountFault
      undefinedPosition = Position Window (const no) (Right . bagSize)
      undefinedCall = One undefinedPosition
      mixed = Many (MorePositions undefinedPosition (LastPosition sumPosition))
        (\(left, right) -> Right (left + right))
      malformed = observeOutput domain NoSuppliedComparer
        [End (0 :: Int) (1 :: Integer) 1 3]
      -- helper: explicit polymorphism survives GADTs/MonoLocalBinds.
      permits ::
        AggregateCase ->
        AggregateCall (Maybe Integer) values Integer Count.CountFault ->
        AggregateObservation Int Integer -> Bool
      permits selectedCase call = aggregatePermitted configured selectedCase call input
  in conjoin
    [ permits SnapshotAggregate undefinedCall failure === yes
    , permits SnapshotAggregate mixed failure === yes
    , aggregatePermitted readings SnapshotAggregate undefinedCall input failure === no
    , conjoin
        [ conjoin
            [ permits selectedCase combined failure === yes
            , permits selectedCase combined (AggregateInterrupted [] other) === yes
            , conjoin [permits selectedCase combined (AggregateReturned candidate) === no |
                        candidate <- malformed]
            ]
        | selectedCase <- [OpenMergerBehavior, OutsideAggregateRules, OpenEvaluationOrder]
        ]
    , permits OpenMergerBehavior combined (returned [Event 0 101 1 3]) === yes
    , permits OpenMergerBehavior combined (returned []) === yes
    , permits OpenMergerBehavior combined (returned [Event 0 101 10 20]) === no
    , permits OpenMergerBehavior combined (returned [Event 1 101 1 3]) === no
    , permits OpenMergerBehavior combined
        (returned [Event 0 101 1 3, Event 0 101 1 3]) === no
    , permits SnapshotAggregate undefinedCall (returned [Event 0 1 10 20]) === no
    , permits OpenEvaluationOrder combined (returned [Event 0 1 10 20]) === no
    , permits OutsideAggregateRules combined (returned [Event 0 1 10 20]) === yes
    , conjoin
        [ permits selectedCase combined (AggregateReturned (Accepted
            (Shared.wfIn (TimeDomain 64) [Interval 0 101 1 3]))) === no
        | selectedCase <- [OpenMergerBehavior, OutsideAggregateRules]
        ]
    , aggregatePermitted readings SnapshotAggregate combined input failure === no
    ]

-- Aggregate.md R8; _temporal-model.md M4-M6, M22, M32.
prop_production :: Property
prop_production = Shared.productionLaws
  (aggregateRelease :: TimeDomain -> RemainingOutput ->
    Time -> Item Int Integer -> Bool)
  aggregateProduction aggregateCompatible

-- RULINGS.md RG5.
prop_refusal :: Property
prop_refusal = Shared.refusalLaws
  (\input explanation -> aggregatePermitted readings SnapshotAggregate
    (One sumPosition) input (AggregateReturned (Failed explanation)))

-- RULINGS.md RG23, Consequences.
prop_remaining :: Property
prop_remaining = Shared.remainingLaws (AggregateReturned . Accepted)
  (\exists allowControls ->
    aggregateRemaining exists
      readings {aggregateControls = \_ controls -> allowControls || null controls}
      SnapshotAggregate (One sumPosition))

-- helper
properties :: [(String, Property)]
properties =
  [ ("Aggregate.sameSnapshotAndKeys", prop_sameSnapshotAndKeys)
  , ("Aggregate.filteredPositions", prop_filteredPositions)
  , ("Aggregate.positionIndependence", prop_positionIndependence)
  , ("Aggregate.arities", prop_arities)
  , ("Aggregate.relationGuards", prop_relationGuards)
  , ("Aggregate.directOperatorEquivalence", prop_directOperatorEquivalence)
  , ("Aggregate.mergedEventForm", prop_mergedEventForm)
  , ("Aggregate.nullAndThrownPositions", prop_nullAndThrownPositions)
  , ("Aggregate.openCases", prop_openCases)
  , ("Aggregate.production", prop_production)
  , ("Aggregate.refusal", prop_refusal)
  , ("Aggregate.remaining", prop_remaining)
  ]
