module Trill.Formal.CountProps where

import Data.List (nub, sort)
import qualified Data.Map.Strict as Map
import Data.Word (Word64)
import Test.QuickCheck
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Count
import Trill.Formal.Encoding
import Trill.Formal.Model
import Trill.Formal.TumblingWindowLifetime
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
readings :: CountReadings Int (Maybe Integer)
readings = CountReadings CountRaise CountInputChanges
  (const yes) (\_ controls -> null controls) (\_ _ -> False)

-- helper: finite valid events, including duplicate, null and unbounded events.
genEvents :: Gen [Event Int (Maybe Integer)]
genEvents = resize 10 $ listOf $ do
  key <- choose (0, 2)
  payload <- elements [Nothing, Just 0, Just 7]
  start <- choose (0, 8)
  end <- elements [start + 1, start + 3, 32]
  pure (Event key payload start end)

-- helper: independent endpoint reference.
reference :: [Event Int payload] -> [Event Int Word64]
reference events =
  [ Event key (fromIntegral (length live)) start end
  | key <- nub [group | Event group _ _ _ <- events]
  , let times = sort (nub
          [time | Event group _ a b <- events, group == key, time <- [a, b]])
  , (start, end) <- zip times (drop 1 times)
  , let live = [() | Event group _ a b <- events,
                     group == key, a <= start, start < b]
  , not (null live)
  ]

-- Count.md R1-R7; RULINGS.md RG1, RG2, RG5.
prop_snapshotsAndEncodings :: Property
prop_snapshotsAndEncodings =
  forAll genEvents $ \events ->
    let result = CountReturned (Accepted (wf (asIntervals (reference events))))
    in conjoin
      [ countPermitted readings (wf (asIntervals events)) result === yes
      , countPermitted readings (wf (asEdges domain events)) result === yes
      ]

-- Count.md R1-R5; _temporal-model.md M1, M12.
prop_wrongSnapshots :: Property
prop_wrongSnapshots =
  let input = wf [Interval 0 Nothing 1 3, Interval 0 Nothing 1 3]
      -- helper
      accepted events = CountReturned (Accepted (wf (asIntervals events)))
  in conjoin
    [ countPermitted readings input (accepted [Event 0 1 1 3]) === no
    , countPermitted readings input (accepted [Event 1 2 1 3]) === no
    , countPermitted readings input (accepted [Event 0 2 1 4]) === no
    , countPermitted readings input (accepted []) === no
    , countPermitted readings (wf []) (accepted [Event 0 0 1 3]) === no
    , countPermitted readings input (CountReturned (Accepted
        (Shared.wfIn (TimeDomain 64) [Interval 0 2 1 3]))) === no
    , countSnapshot CountRaise
        (bag [(0 :: Int, Nothing :: Maybe Integer), (0, Nothing)]) ===
        Right (bag [(0, 2 :: Word64)])
    ]

-- Count.md R5, A5; helper rejection of negative cardinalities.
prop_overflowReadings :: Property
prop_overflowReadings = conjoin
  [ countNumber CountRaise countLimit === Right maxBound
  , countNumber CountRaise (countLimit + 1) === Left CountOverflowed
  , countNumber CountWrap (countLimit + 1) === Right 0
  , countNumber CountWrap (countLimit + 2) === Right 1
  , countNumber CountSaturate (countLimit + 1) === Right maxBound
  , countNumber CountRaise (-1) === Left NegativeCardinality
  , countSnapshot CountRaise
      (Map.singleton (0 :: Int, ()) (countLimit + 1)) === Left CountOverflowed
  ]

-- Count.md A5: direct laws for every overflow decision and failure alternative.
prop_overflowDecision :: Property
prop_overflowDecision =
  let explanation = ErrorExplanation (FailureIdentity "overflow") OtherFailure yes yes
      observations =
        [ (CountReturned (Failed explanation), yes)
        , (CountInterrupted [] explanation, yes)
        , (CountReturned (Accepted (wf [])), no)
        ] :: [(CountObservation Int, Bool)]
  in conjoin
    [ conjoin
        [ countIsFailure observation === failure
        , countOverflowDecision reading overflow allowed observation ===
            (if reading == CountRaise && overflow
               then Just (failure && allowed)
               else Nothing)
        ]
    | reading <- [CountRaise, CountWrap, CountSaturate]
    , overflow <- [no, yes]
    , allowed <- [no, yes]
    , (observation, failure) <- observations
    ]

-- Count.md A1, A2, R6.
prop_eventFormReadings :: Property
prop_eventFormReadings =
  let input = wf [Interval 0 Nothing 1 3, Interval 0 Nothing 3 5]
      joined = wf [Interval 0 (1 :: Word64) 1 5]
      split = wf [Interval 0 (1 :: Word64) 1 3, Interval 0 1 3 5]
      arbitraryCut = wf [Interval 0 (1 :: Word64) 1 2, Interval 0 1 2 5]
      valueReadings = readings {countCuts = CountValueChanges}
      edges = readings {countPhysical = countEdgeForm}
      mixed = wf [Interval 0 (1 :: Word64) 1 3, Start 0 1 3, End 0 1 3 5]
  in conjoin
    [ countPermitted readings input (CountReturned (Accepted split)) === yes
    , countPermitted readings input (CountReturned (Accepted joined)) === no
    , countPermitted valueReadings input (CountReturned (Accepted joined)) === yes
    , countPermitted valueReadings input (CountReturned (Accepted split)) === no
    , countPermitted readings (wf [Interval 0 Nothing 1 5])
        (CountReturned (Accepted arbitraryCut)) === no
    , countPermitted edges input (CountReturned (Accepted split)) === no
    , countPermitted edges input (CountReturned (Accepted mixed)) === no
    , countPermitted edges input
        (CountReturned (Accepted (wf (asEdges domain (logicalEvents split)))))
        === yes
    ]

-- Count.md R2; Where.md A4.
prop_filteredEmpty :: Property
prop_filteredEmpty = conjoin
  [ countFiltered SuppressWhenNonePass CountRaise (const no) (bag [1 :: Int])
      === Nothing
  , countFiltered ReportZeroPassingValue CountRaise (const no) (bag [1 :: Int])
      === Just (Right 0)
  , countFiltered ReportZeroPassingValue CountRaise (const yes)
      (Map.empty :: Bag Int) === Nothing
  ]

-- Count.md R8, R9; TumblingWindowLifetime.md C1; RULINGS.md RG3, RG4.
prop_tumblingComposition :: Property
prop_tumblingComposition = conjoin
  [ forAll (choose (1, 5)) $ \duration ->
      forAll (choose (0, duration - 1)) $ \offset ->
        forAll (choose (0, 8)) $ \start ->
          case [time | time <- [start .. start + duration],
                       (time - offset) `mod` duration == 0] of
            [] -> property no
            boundary : _ ->
              case tumblingEvents duration offset
                     [Event 0 Nothing start (start + 1)] of
                Nothing -> property no
                Just events ->
                  countPermitted readings (wf (asIntervals events))
                    (CountReturned (Accepted
                      (wf [Interval 0 1 boundary (boundary + duration)]))) === yes
  , case tumblingEvents 4 1
           [Event 0 Nothing 2 3, Event 0 Nothing 3 4, Event 0 Nothing 10 11] of
      Nothing -> property no
      Just events ->
        let input = wf (asIntervals events)
        in conjoin
          [ countPermitted readings input (CountReturned (Accepted
              (wf [Interval 0 2 5 9, Interval 0 1 13 17]))) === yes
          , countPermitted readings input (CountReturned (Accepted
              (wf [Interval 0 2 5 9, Interval 0 0 9 13,
                   Interval 0 1 13 17]))) === no
          ]
  ]

-- Count.md R11, R13; _temporal-model.md M4-M6, M22, M32.
prop_production :: Property
prop_production =
  Shared.productionLaws countRelease countProduction countCompatible

-- RULINGS.md RG5.
prop_refusal :: Property
prop_refusal = Shared.refusalLaws
  (\input explanation -> countPermitted readings input
    (CountReturned (Failed explanation)))

-- RULINGS.md RG23, Consequences; _temporal-model.md MA4.
prop_punctuationBound :: Property
prop_punctuationBound = conjoin
  [ Shared.remainingLaws (CountReturned . Accepted)
      (\exists allowControls ->
        countRemaining exists
          readings {countControls = \_ controls -> allowControls || null controls})
  , countPermitted readings (wf [Interval 0 Nothing 1 3])
      (CountReturned (Accepted (wf [Interval 0 1 1 3, Punctuation 3]))) === no
  ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Count.snapshotsAndEncodings", prop_snapshotsAndEncodings)
  , ("Count.wrongSnapshots", prop_wrongSnapshots)
  , ("Count.overflowReadings", prop_overflowReadings)
  , ("Count.overflowDecision", prop_overflowDecision)
  , ("Count.eventFormReadings", prop_eventFormReadings)
  , ("Count.filteredEmpty", prop_filteredEmpty)
  , ("Count.tumblingComposition", prop_tumblingComposition)
  , ("Count.production", prop_production)
  , ("Count.refusal", prop_refusal)
  , ("Count.punctuationBound", prop_punctuationBound)
  ]
