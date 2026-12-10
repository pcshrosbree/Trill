module Trill.Formal.SumProps where

import qualified Data.Map.Strict as Map
import Test.QuickCheck
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus(..))
import Trill.Formal.Model
import Trill.Formal.Punctuation (RemainingOutput)
import Trill.Formal.Sum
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

-- helper: exact unbounded arithmetic, with no capacity exhaustion in fixtures.
readings :: SumReadings Int (Maybe Integer) Integer ()
readings = SumReadings (const OrdinaryLambdas)
  (PureSumSelector Right) (SumBigInteger id id)
  (\_ _ _ -> False) (const no) SumInputChanges (const yes)
  (\_ controls -> null controls) (\_ _ _ -> False)

-- helper: the assumed range in Sum.md A3's examples.
bounded :: SumOverflowReading -> SumReadings Int (Maybe Integer) Integer ()
bounded reading = readings
  {sumNumeric =
    SumBoundedInteger id id (-128) 127 reading Shared.saturationChoice}

-- helper
returned :: [Event Int Integer] -> SumObservation Int Integer
returned = SumReturned . Accepted . wf . asIntervals

-- helper
other :: ErrorExplanation
other = ErrorExplanation (FailureIdentity "open") OtherFailure yes yes

-- Sum.md R1-R5, R8, R9, R15, R16, C3; RG29 part 2, RG31 item 2.
prop_snapshotArithmetic :: Property
prop_snapshotArithmetic =
  forAll (resize 20 (listOf (choose (-100, 100)))) $ \values ->
    let input = bag [(0 :: Int, Just value) | value <- values]
        expected =
          if null values then Map.empty
          else bag [(0 :: Int, sum values)]
    in conjoin
      [ sumSnapshot Right input ===
          (Right expected :: Either () (Bag (Int, Integer)))
      , sumSnapshot Right
          (bag [(0 :: Int, Just (4 :: Integer)), (0, Nothing),
                (0, Just 4), (0, Just (-8))]) ===
          (Right (bag [(0, 0)]) :: Either () (Bag (Int, Integer)))
      , sumSnapshot Right
          (bag [(0 :: Int, Nothing :: Maybe Integer)]) ===
          (Right (bag [(0, 0)]) :: Either () (Bag (Int, Integer)))
      ]

-- Sum.md R2-R7, R13, R16.
prop_temporalKeysAndParity :: Property
prop_temporalKeysAndParity =
  let events =
        [ Event 0 (Just 5) 1 3, Event 0 (Just (-5)) 1 3
        , Event 0 (Just 7) 3 5, Event 1 (Just 20) 1 5 ]
      expected = [Event 0 0 1 3, Event 0 7 3 5, Event 1 20 1 5]
      input = wf (asIntervals events)
  in conjoin
    [ sumPermitted readings input (returned expected) === yes
    , sumPermitted readings (wf (asEdges domain events)) (returned expected) === yes
    , sumPermitted readings input
        (returned [Event 0 7 3 5, Event 1 20 1 5]) === no
    , sumPermitted readings input (returned [Event 0 20 1 5]) === no
    , sumPermitted readings input
        (returned [Event 0 0 1 4, Event 0 7 4 5, Event 1 20 1 5]) === no
    , sumPermitted readings input
        (returned (expected ++ [Event 2 99 1 3])) === no
    , sumPermitted readings input
        (returned (expected ++ [Event 0 0 1 3])) === no
    , sumPermitted readings input
        (returned [Event 0 1 1 3, Event 0 7 3 5, Event 1 20 1 5]) === no
    , sumPermitted readings (wf []) (returned [Event 0 0 1 2]) === no
    , sumPermitted readings (wf []) (returned []) === yes
    ]

-- Sum.md A1, A2.
prop_eventForm :: Property
prop_eventForm =
  let input = wf [Interval 0 (Just 5) 1 3, Interval 0 (Just 5) 3 5]
      split = returned [Event 0 5 1 3, Event 0 5 3 5]
      joined = returned [Event 0 5 1 5]
      valuesOnly = readings {sumCuts = SumValueChanges}
  in conjoin
    [ sumPermitted readings input split === yes
    , sumPermitted readings input joined === no
    , sumPermitted valuesOnly input joined === yes
    , sumPermitted valuesOnly input split === no
    , sumPermitted readings input
        (returned [Event 0 5 1 2, Event 0 5 2 3, Event 0 5 3 5]) === no
    , sumPermitted readings {sumPhysical = null} input split === no
    ]

-- Sum.md A3 part 1, A4, C3; RG27, RG28, RG29.
prop_nonExactHistory :: Property
prop_nonExactHistory =
  let input = wf (asIntervals
        [Event 0 (Just 100) 0 1, Event 0 (Just 100) 0 1,
         Event 0 (Just 1) 0 2])
      nullInput = wf (asIntervals
        [Event 0 (Just 100) 0 1, Event 0 (Just 100) 0 1,
         Event 0 Nothing 0 2])
      configured = (bounded SumSaturate) {sumOpen = \_ _ _ -> True}
  in conjoin
    [ sumPermitted configured input
        (returned [Event 0 127 0 1, Event 0 1 1 2]) === yes
    , sumPermitted configured input
        (returned [Event 0 127 0 1, Event 0 (-73) 1 2]) === no
    , sumPermitted configured nullInput
        (returned [Event 0 127 0 1, Event 0 0 1 2]) === yes
    , sumPermitted configured nullInput
        (returned [Event 0 127 0 1, Event 0 99 1 2]) === no
    , sumPermitted configured input (returned []) === no
    , sumPermitted configured
        (wf [Interval 0 Nothing 1 3, Interval 0 (Just 5) 1 3])
        (returned [Event 0 99 1 3]) === no
    ]

-- Sum.md A8: throws not established as RG40's requested exception remain open.
prop_selectorOpen :: Property
prop_selectorOpen =
  let input = wf [Interval 0 (Just 1) 1 3]
      failure = SumReturned (Failed other)
      throwing = readings
        { sumSelector = PureSumSelector (\_ -> Left ())
        , sumOpen = \issues _ observation ->
            SumSelectorThrows `elem` issues && observation == failure
        }
      effectful = readings
        { sumSelector = EffectfulSumSelector
        , sumOpen = \issues _ observation ->
            SumSelectorEffects `elem` issues && observation == failure
        }
      nullCase = readings
        { sumNullInput = const yes
        , sumOpen = \issues _ observation ->
            SumNullPayload `elem` issues && observation == failure
        }
  in conjoin
    [ sumPermitted throwing input failure === yes
    , sumPermitted effectful input failure === yes
    , sumPermitted nullCase input failure === yes
    , sumPermitted readings input failure === no
    , sumPermitted throwing input (returned [Event 0 1 1 3]) === no
    ]

-- Sum.md R2, R5, R16, A8; _temporal-model.md M1, M12.
prop_selectorShape :: Property
prop_selectorShape =
  let input = wf [Interval 0 (Just 1) 1 3]
      configured = readings
        {sumSelector = PureSumSelector (\_ -> Left ()), sumOpen = \_ _ _ -> True}
      effectful = configured {sumSelector = EffectfulSumSelector}
  in conjoin
    [ conjoin
        [ sumPermitted selected input (returned [Event 0 99 1 3]) === yes
        , sumPermitted selected input (returned []) === no
        , sumPermitted selected input (returned [Event 1 99 1 3]) === no
        , sumPermitted selected input (returned [Event 0 99 1 4]) === no
        , sumPermitted selected input
            (returned [Event 0 99 1 3, Event 0 99 1 3]) === no
        , sumPermitted selected input
            (returned [Event 0 99 1 3, Event 1 99 1 3]) === no
        , sumPermitted selected (wf []) (returned []) === yes
        , sumPermitted selected (wf []) (returned [Event 0 99 1 3]) === no
        , sumPermitted selected {sumOpen = \_ _ _ -> False}
            input (returned [Event 0 99 1 3]) === no
        ]
    | selected <- [configured, effectful]
    ]

-- Sum.md A3, A4, A8; RG6, RG29 part 2 (CONVENTION).
prop_openObservations :: Property
prop_openObservations =
  let input = wf [Interval 0 (Just 100) 1 3, Interval 0 (Just 100) 1 3]
      numeric = (bounded SumRaise) {sumOpen = \_ _ _ -> True}
      selector = readings
        {sumSelector = PureSumSelector (\_ -> Left ()), sumOpen = \_ _ _ -> True}
      malformed = observeOutput domain NoSuppliedComparer
        [End (0 :: Int) (1 :: Integer) 1 3]
      fits = wf [Interval 0 (Just 100) 1 3, Interval 0 (Just 100) 1 3,
                 Interval 0 (Just (-100)) 1 3]
  in conjoin
    [ conjoin
        [ conjoin
            [ sumPermitted configured input (SumReturned (Failed other)) === yes
            , sumPermitted configured input (SumInterrupted [] other) === yes
            , conjoin [sumPermitted configured input (SumReturned candidate) === no |
                        candidate <- malformed]
            ]
        | configured <- [numeric, selector]
        ]
    , sumPermitted numeric {sumOpen = \_ _ _ -> False}
        input (SumReturned (Failed other)) === no
    , sumPermitted numeric fits (SumReturned (Failed other)) === no
    , sumPermitted numeric fits (SumInterrupted [] other) === no
    , sumPermitted numeric fits (returned [Event 0 100 1 3]) === yes
    , sumPermitted numeric input (returned [Event 0 127 1 3]) === no
    ]

-- Sum.md A3, BigInteger resource limit; C3; RG28, RG31 item 2, RG32 item 1.
-- Capacity exhaustion is a supplied fixture premise, not a numeric threshold.
prop_resourceLimit :: Property
prop_resourceLimit =
  let huge = 2 ^ (100 :: Int)
      input = wf [Interval 0 (Just huge) 1 3]
      failure = SumReturned (Failed other)
      configured = readings
        { sumCapacityExceeded = \_ _ _ -> True
        , sumOpen = \_ _ _ -> True
        }
      nullInput = wf [Interval 0 Nothing 1 3]
  in conjoin
    [ sumPermitted configured input failure === yes
    , sumPermitted configured input (SumInterrupted [] other) === yes
    , sumPermitted configured {sumCapacityExceeded = \_ _ _ -> False}
        input failure === no
    , sumPermitted configured
        {sumNumeric = SumBoundedInteger id id (-128) 127 SumRaise
          Shared.saturationChoice}
        (wf [Interval 0 (Just 1) 1 3]) failure === no
    , sumPermitted configured {sumOpen = \_ _ _ -> False} input failure === no
    , sumPermitted configured input (returned [Event 0 99 1 3]) === yes
    , sumPermitted configured nullInput (returned [Event 0 0 1 3]) === yes
    , sumPermitted configured nullInput (returned [Event 0 99 1 3]) === no
    ]

-- _temporal-model.md M1, M12: isolate accepted-output domain guards.
prop_domains :: Property
prop_domains =
  let input = wf [Interval 0 (Just 1) 1 3]
      candidate = SumReturned (Accepted
        (Shared.wfIn (TimeDomain 64) [Interval 0 1 1 3]))
      resource = readings
        {sumCapacityExceeded = \_ _ _ -> True, sumOpen = \_ _ _ -> True}
      selector = readings
        {sumSelector = EffectfulSumSelector, sumOpen = \_ _ _ -> True}
  in conjoin
    [ sumPermitted configured input candidate === no
    | configured <- [readings, resource, selector]
    ]

-- Sum.md A7; Where.md A4.
prop_filteredEmpty :: Property
prop_filteredEmpty =
  let rows = bag [Just (5 :: Integer)]
      -- helper
      calculate reading =
        sumFiltered reading (const no) Right (SumBigInteger id id)
  in conjoin
    [ calculate SuppressWhenNonePass rows ===
        (Nothing :: Maybe (Either () [SumNumber Integer]))
    , calculate ReportZeroPassingValue rows ===
        (Just (Right [SumValue 0]) :: Maybe (Either () [SumNumber Integer]))
    , calculate ReportZeroPassingValue Map.empty ===
        (Nothing :: Maybe (Either () [SumNumber Integer]))
    ]

-- Sum.md R12, R14; TumblingWindowLifetime.md C1; RULINGS.md RG3, RG4.
prop_tumblingComposition :: Property
prop_tumblingComposition =
  forAll (choose (-100, 100)) $ \value -> conjoin
    [ case tumblingEvents 4 1 [Event 0 (Just value) 2 3] of
        Nothing -> property no
        Just events ->
          sumPermitted readings (wf (asIntervals events))
            (returned [Event 0 value 5 9]) === yes
    , case tumblingEvents 4 1
        [Event 0 (Just value) 2 3, Event 0 (Just 7) 3 4,
         Event 0 (Just 9) 10 11] of
        Nothing -> property no
        Just events ->
          let input = wf (asIntervals events)
          in conjoin
            [ sumPermitted readings input
                (returned [Event 0 (value + 7) 5 9, Event 0 9 13 17]) === yes
            , sumPermitted readings input
                (returned [Event 0 (value + 7) 5 9, Event 0 0 9 13,
                           Event 0 9 13 17]) === no
            ]
    ]

-- Sum.md R11; _temporal-model.md M4-M6, M22, M32.
prop_production :: Property
prop_production = Shared.productionLaws
  (sumRelease :: TimeDomain -> RemainingOutput -> Time -> Item Int Integer -> Bool)
  sumProduction sumCompatible

-- RULINGS.md RG5.
prop_refusal :: Property
prop_refusal = Shared.refusalLaws
  (\input explanation -> sumPermitted readings input (SumReturned (Failed explanation)))

-- RULINGS.md RG23, Consequences; _temporal-model.md MA4.
prop_remaining :: Property
prop_remaining = conjoin
  [ Shared.remainingLaws (SumReturned . Accepted)
      (\exists allowControls -> sumRemaining exists
        readings {sumControls = \_ controls -> allowControls || null controls})
  , sumPermitted readings (wf [Interval 0 (Just 7) 1 3])
      (SumReturned (Accepted (wf [Interval 0 7 1 3, Punctuation 3]))) === no
  ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Sum.snapshotArithmetic", prop_snapshotArithmetic)
  , ("Sum.temporalKeysAndParity", prop_temporalKeysAndParity)
  , ("Sum.eventForm", prop_eventForm)
  , ("Sum.nonExactHistory", prop_nonExactHistory)
  , ("Sum.selectorOpen", prop_selectorOpen)
  , ("Sum.selectorShape", prop_selectorShape)
  , ("Sum.openObservations", prop_openObservations)
  , ("Sum.resourceLimit", prop_resourceLimit)
  , ("Sum.domains", prop_domains)
  , ("Sum.filteredEmpty", prop_filteredEmpty)
  , ("Sum.tumblingComposition", prop_tumblingComposition)
  , ("Sum.production", prop_production)
  , ("Sum.refusal", prop_refusal)
  , ("Sum.remaining", prop_remaining)
  ]
