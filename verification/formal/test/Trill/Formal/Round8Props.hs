module Trill.Formal.Round8Props where

import Data.List (nub)
import qualified Data.Map.Strict as Map
import Test.QuickCheck
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Model
import qualified Trill.Formal.Sum as S
import qualified Trill.Formal.SumNumericProps as NP
import qualified Trill.Formal.SumProps as SP
import Trill.Formal.Types
import Trill.Formal.Where (FilteredEmptyReading(..))

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- Aggregate.md A3, R1, R11.
-- Isolates a927cdab85 with Many and 68171bb58b with a successful observation.
prop_failedPositions :: Property
prop_failedPositions =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      position :: A.Position (Maybe Integer) Integer ()
      position = A.Position A.Window (const yes) (\_ -> Left ())
      call = A.Many (A.MorePositions position (A.LastPosition position))
        (\_ -> Right (0 :: Integer))
      configured = AP.readings {A.aggregateOpen = \_ _ _ -> True}
  in conjoin
    [ A.aggregatePermitted configured A.SnapshotAggregate call input
        (A.AggregateReturned (Failed AP.other)) === no
    , A.aggregatePermitted AP.readings A.SnapshotAggregate (A.One position)
        input (AP.returned [Event 0 99 1 3]) === no
    ]

-- Sum.md R1, R5, A3, A4, A8.
-- Distinct outputs reach 6a165f85e6; selector failure reaches 54eb954c9d.
prop_sumSurvivors :: Property
prop_sumSurvivors =
  let input = Shared.wf [Interval (0 :: Int) (Just (1 :: Integer)) 1 3]
  in conjoin
    [ S.sumPermitted SP.readings input
        (SP.returned [Event 0 1 1 3, Event 0 2 1 3]) === no
    , S.sumMayFail (const (Left ())) (S.SumBigInteger id id) input === no
    ]

-- Sum.md R8, R15, C3; RG28.
-- Isolates 51c80856eb in the resource-open branch, not the exact branch.
prop_mixedNullOpen :: Property
prop_mixedNullOpen =
  let huge = 2 ^ (100 :: Int)
      input = Shared.wf [Interval 0 Nothing 1 3, Interval 0 (Just huge) 1 3]
      configured = SP.readings
        { S.sumCapacityExceeded = \_ _ _ -> True
        , S.sumOpen = \_ _ _ -> True
        }
  in conjoin
    [ S.sumIssues configured input === [S.SumResourceLimit]
    , S.sumPermitted configured input (SP.returned [Event 0 99 1 3]) === yes
    ]

-- _temporal-model.md M11; Sum.md R2, R5.
prop_zeroEntries :: Property
prop_zeroEntries =
  let zeroInput = Map.singleton (0 :: Int, Just (1 :: Integer)) 0
      zeroOutput = Map.singleton (0 :: Int, 1 :: Integer) 0
      numeric = S.SumBigInteger id id
  in conjoin
    [ S.sumSnapshotPermitted Right numeric zeroInput Map.empty === yes
    , S.sumSnapshotPermitted Right numeric
        (Map.empty :: Bag (Int, Maybe Integer)) zeroOutput === yes
    , S.sumSnapshotPermitted Right numeric
        (Map.insert (9, Just 99) 0 (bag [(0 :: Int, Just (1 :: Integer))]))
        (Map.insert (8, 88) 0 (bag [(0 :: Int, 1 :: Integer)])) === yes
    ]

-- Sum.md A3 part 1; RG29. The reading is fixed across times and keys.
-- Candidate membership also rejects a chooser that returns an impossible 99.
prop_saturationFunction :: Property
prop_saturationFunction =
  let events =
        [Event key (Just value) start end |
          (key, start, end) <- [(0, 0, 1), (0, 2, 3), (1, 0, 1)],
          value <- [100, 100, 100, -99]]
      input = Shared.wf (asIntervals events)
      high = SP.bounded S.SumSaturate
      low = high {S.sumNumeric =
        S.SumBoundedInteger id id (-128) 127 S.SumSaturate (const 28)}
      invalid = high {S.sumNumeric =
        S.SumBoundedInteger id id (-128) 127 S.SumSaturate (const 99)}
      saturationOutput value = SP.returned
        [Event 0 value 0 1, Event 0 value 2 3, Event 1 value 0 1]
      values = [(100, 3), (-99, 1)]
  in conjoin
    [ S.sumPermitted high input (saturationOutput 127) === yes
    , S.sumPermitted low input (saturationOutput 28) === yes
    , S.sumPermitted high input
        (SP.returned [Event 0 28 0 1, Event 0 127 2 3, Event 1 127 0 1]) === no
    , S.sumPermitted low input
        (SP.returned [Event 0 28 0 1, Event 0 127 2 3, Event 1 28 0 1]) === no
    , S.sumPermitted high input
        (SP.returned [Event 0 127 0 1, Event 0 127 2 3, Event 1 28 0 1]) === no
    , S.sumPermitted invalid input (saturationOutput 99) === no
    , nub (S.sumNumbers (S.sumNumeric low) values) === [S.SumValue 28]
    , nub (S.sumNumbers (S.sumNumeric low) (reverse values)) === [S.SumValue 28]
    , nub (S.sumNumbers (S.sumNumeric low)
        [(100, 1), (-99, 1), (100, 2)]) === [S.SumValue 28]
    ]

-- Sum.md A3 part 2; RG31 item 2, RG32 item 1.
-- A local resource exception cannot reopen another key or a later snapshot.
prop_resourceScope :: Property
prop_resourceScope =
  let huge = 2 ^ (100 :: Int)
      input = Shared.wf
        [Interval 0 (Just huge) 1 3, Interval 1 (Just 1) 1 3,
         Interval 0 (Just 1) 3 5]
      configured = SP.readings
        { S.sumCapacityExceeded = \_ key time -> key == 0 && 1 <= time && time < 3
        , S.sumOpen = \_ _ _ -> True
        }
  in conjoin
    [ S.sumPermitted configured input
        (SP.returned [Event 0 99 1 3, Event 1 1 1 3, Event 0 1 3 5]) === yes
    , S.sumPermitted configured input
        (SP.returned [Event 0 99 1 3, Event 1 99 1 3, Event 0 1 3 5]) === no
    , S.sumPermitted configured input
        (SP.returned [Event 0 99 1 3, Event 1 1 1 3, Event 0 99 3 5]) === no
    ]

-- Sum.md A1, A2, R6, A8; _temporal-model.md MA4.
-- Each rejected witness otherwise meets the open shape and callback.
prop_sumOpenPolicies :: Property
prop_sumOpenPolicies =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      pureOpen = SP.readings
        {S.sumSelector = S.PureSumSelector (\_ -> Left ()), S.sumOpen = \_ _ _ -> True}
      effectOpen = pureOpen {S.sumSelector = S.EffectfulSumSelector}
      touching = Shared.wf [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 3 5]
      split = SP.returned [Event 0 99 1 3, Event 0 99 3 5]
      joined = SP.returned [Event 0 99 1 5]
  in conjoin
    [ conjoin
        [ S.sumPermitted configured input (SP.returned [Event 0 99 1 3]) === yes
        , S.sumPermitted configured input
            (SP.returned [Event 0 99 1 2, Event 0 98 2 3]) === no
        , S.sumPermitted configured {S.sumPhysical = null} input
            (SP.returned [Event 0 99 1 3]) === no
        , S.sumPermitted configured input (S.SumReturned (Accepted
            (Shared.wf [Interval 0 99 1 3, Punctuation 3]))) === no
        , S.sumPermitted configured touching split === yes
        , S.sumPermitted configured touching joined === no
        , S.sumPermitted configured {S.sumCuts = S.SumValueChanges}
            touching joined === yes
        , S.sumPermitted configured {S.sumCuts = S.SumValueChanges}
            touching split === no
        ]
    | configured <- [pureOpen, effectOpen]
    ]

-- Aggregate.md A1, A2, A3, A6, R7; _temporal-model.md MA4.
-- R7's endpoint premise is absent; A1's cuts and the other policies remain.
prop_aggregateOpenPolicies :: Property
prop_aggregateOpenPolicies =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      configured = AP.readings {A.aggregateOpen = \_ _ _ -> True}
      touching = Shared.wf [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 3 5]
      split = AP.returned [Event 0 101 1 3, Event 0 101 3 5]
      joined = AP.returned [Event 0 101 1 5]
  in conjoin
    [ conjoin
        [ A.aggregatePermitted configured selected AP.combined input
            (AP.returned [Event 0 101 1 3]) === yes
        , A.aggregatePermitted configured selected AP.combined input
            (AP.returned [Event 0 101 1 2, Event 0 102 2 3]) === yes
        , A.aggregatePermitted configured selected AP.combined
            (Shared.wf [Interval 0 (Just 1) 1 5])
            (AP.returned [Event 0 101 2 5]) === yes
        , A.aggregatePermitted configured {A.aggregatePhysical = null}
            selected AP.combined input (AP.returned [Event 0 101 1 3]) === no
        , A.aggregatePermitted configured selected AP.combined input
            (A.AggregateReturned (Accepted
              (Shared.wf [Interval 0 101 1 3, Punctuation 3]))) === no
        , A.aggregatePermitted configured selected AP.combined touching split === yes
        , A.aggregatePermitted configured selected AP.combined touching joined === no
        , A.aggregatePermitted configured {A.aggregateCuts = A.AggregateValueChanges}
            selected AP.combined touching joined === yes
        , A.aggregatePermitted configured {A.aggregateCuts = A.AggregateValueChanges}
            selected AP.combined touching split === no
        ]
    | selected <- [A.OpenMergerBehavior, A.OpenEvaluationOrder]
    ]

-- Sum.md C3, A5; RG28: open-branch zero for every numeric constructor.
prop_allNullConstructors :: Property
prop_allNullConstructors =
  let input = Shared.wf [Interval 0 Nothing 1 3]
      numerics =
        [ NP.bounded S.SumRaise
        , S.SumBigInteger id id
        , S.SumFloating 0 S.SumInfinite (\_ a b -> [S.SumValue (a + b)])
        , S.SumDecimal 0 S.SumRaise (\_ a b -> [S.SumValue (a + b)])
        ]
  in conjoin
    [ let configured = SP.readings
            { S.sumNumeric = numeric
            , S.sumNullInput = const yes
            , S.sumOpen = \_ _ _ -> True
            }
      in conjoin
        [ S.sumIssues configured input === [S.SumNullPayload]
        , S.sumPermitted configured input (SP.returned [Event 0 0 1 3]) === yes
        , S.sumPermitted configured input (SP.returned [Event 0 99 1 3]) === no
        ]
    | numeric <- numerics
    ]

-- helper: lawful equality distinguishes signs of zero.
data SignedZero = NegativeZero | PositiveZero
  deriving (Eq, Ord, Show)

-- Sum.md R1, Edge cases "A single event", A4(a), C3.
-- The adapter deliberately does not make positive zero a left identity.
prop_singletonIdentity :: Property
prop_singletonIdentity =
  let floating = S.SumFloating PositiveZero S.SumInfinite
        (\_ _ _ -> [S.SumValue PositiveZero])
      decimal = S.SumDecimal PositiveZero S.SumRaise
        (\_ _ _ -> [S.SumValue PositiveZero])
  in conjoin
    [ conjoin
        [ S.sumNumbers numeric [(NegativeZero, 1)] === [S.SumValue NegativeZero]
        , S.sumNumbers numeric [] === [S.SumValue PositiveZero]
        , S.sumNumbers numeric [(NegativeZero, 2)] === [S.SumValue PositiveZero]
        ]
    | numeric <- [floating, decimal]
    ]

-- Sum.md A7, C3, A3 part 2; RG29, RG30.
prop_filteredNumeric :: Property
prop_filteredNumeric =
  let rows = bag [Just (100 :: Integer), Just 100, Just (-100), Nothing]
      numeric = NP.bounded S.SumSaturate
      calculate predicate values =
        S.sumFiltered ReportZeroPassingValue predicate Right numeric values
          :: Maybe (Either () [S.SumNumber Integer])
      raised =
        S.sumFiltered ReportZeroPassingValue (maybe no (> 0)) Right
          (NP.bounded S.SumRaise) rows
          :: Maybe (Either () [S.SumNumber Integer])
  in conjoin
    [ calculate (const yes) rows === Just (Right [S.SumValue 100])
    , calculate (const no) rows === Just (Right [S.SumValue 0])
    , calculate (const yes) (bag [Nothing]) === Just (Right [S.SumValue 0])
    , calculate (const yes) Map.empty === Nothing
    , raised === Just (Right [S.SumArithmeticFailure])
    ]

-- Sum.md A4, owner's decimal test and verdict; RG30 item 3.
-- The fixture adapter below is used only for scale-zero values.
prop_decimalVerdict :: Property
prop_decimalVerdict =
  let limit = S.decimalCoefficientLimit
      decimal = S.SumDecimal (0, 0) S.SumRaise
        (\_ (a, _) (b, _) -> [S.SumValue (a + b, 0)])
      assess rows result =
        S.sumDecimalAssessment Right decimal id (bag rows) result
          :: Either () (Maybe (Bool, S.DecimalVerdict))
  in conjoin
    [ S.decimalComparison [(1, 1), (2, 1)] (3, 1) === Just S.DecimalPass
    , S.decimalComparison [(1, 1), (2, 1)] (2, 1) === Just S.DecimalFinding
    , S.decimalComparison [(limit, 0), (-limit, 0)] (0, 0) === Just S.DecimalPass
    , S.decimalComparison [(limit, 0), (-limit, 0)] (1, 0) ===
        Just S.DecimalInformational
    , S.decimalComparison [(0, -1)] (0, 0) === Nothing
    , S.decimalComparison [(1, 0)] (1, 29) === Nothing
    , S.decimalComparison [(1, 0)] (limit + 1, 0) === Nothing
    , assess [Just (1, 0), Nothing, Just (1, 0)] (2, 0) ===
        Right (Just (yes, S.DecimalPass))
    , assess [Just (1, 0), Just (1, 0)] (3, 0) ===
        Right (Just (no, S.DecimalFinding))
    , assess [Just (limit, 0), Just (-limit, 0)] (1, 0) ===
        Right (Just (no, S.DecimalInformational))
    , assess [Nothing] (0, 0) === Right (Just (yes, S.DecimalPass))
    , S.sumDecimalVerdict (S.SumBigInteger id id) (\n -> (n, 0))
        [(1, 1)] 1 === Nothing
    ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Round8.failedPositions", prop_failedPositions)
  , ("Round8.sumSurvivors", prop_sumSurvivors)
  , ("Round8.mixedNullOpen", prop_mixedNullOpen)
  , ("Round8.zeroEntries", prop_zeroEntries)
  , ("Round8.saturationFunction", prop_saturationFunction)
  , ("Round8.resourceScope", prop_resourceScope)
  , ("Round8.sumOpenPolicies", prop_sumOpenPolicies)
  , ("Round8.aggregateOpenPolicies", prop_aggregateOpenPolicies)
  , ("Round8.allNullConstructors", prop_allNullConstructors)
  , ("Round8.singletonIdentity", prop_singletonIdentity)
  , ("Round8.filteredNumeric", prop_filteredNumeric)
  , ("Round8.decimalVerdict", prop_decimalVerdict)
  ]
