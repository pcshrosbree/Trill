module Trill.Formal.SumNumericProps where

import Data.List (nub, sort)
import Test.QuickCheck
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus(..))
import Trill.Formal.Model
import Trill.Formal.Sum
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper: the assumed sbyte bounds of Sum.md A3's examples.
bounded :: SumOverflowReading -> SumNumeric Integer
bounded reading =
  SumBoundedInteger id id (-128) 127 reading Shared.saturationChoice

-- helper: an abstract inexact algebra, not a claim about a .NET type.
toySaturate :: reading -> Integer -> Integer -> [SumNumber Integer]
toySaturate _ left right = [SumValue (max (-128) (min 127 (left + right)))]

-- helper: an abstract partial-addition failure algebra.
toyRaise :: reading -> Integer -> Integer -> [SumNumber Integer]
toyRaise _ left right
  | (-128) <= result && result <= 127 = [SumValue result]
  | otherwise = [SumArithmeticFailure]
  where
    -- helper
    result = left + right

-- Sum.md A3 part 2; RG29, RG30: CONVENTION, not derived from M9.
-- Removing the representability guard sends SumRaise witnesses to failure.
prop_integerConvention :: Property
prop_integerConvention = conjoin
  [ conjoin
      [ sumNumbers (bounded reading) [(100, 2), (-100, 1)] === [SumValue 100]
      , sumNumbers (bounded reading) [(-128, 1)] === [SumValue (-128)]
      , sumNumbers (bounded reading) [(127, 1)] === [SumValue 127]
      , sumNumbers (bounded reading) [(5, 3)] === [SumValue 15]
      , sumNumbers (bounded reading) [] === [SumValue 0]
      ]
  | reading <- [SumWrap, SumRaise, SumSaturate]
  ]

-- Sum.md A3(a)-(c); RG29 part 1 and its wrapping fact.
-- A saturation reading selects one value per selected-value multiset.
prop_outOfRange :: Property
prop_outOfRange = conjoin
  [ sumNumbers (bounded SumRaise) [(100, 2), (1, 1)] === [SumArithmeticFailure]
  , sumNumbers (bounded SumRaise) [(-128, 1), (-1, 1)] === [SumArithmeticFailure]
  , sumNumbers (bounded SumWrap) [(100, 2), (1, 1)] === [SumValue (-55)]
  , sumNumbers (bounded SumWrap) [(-128, 1), (-1, 1)] === [SumValue 127]
  , nub (sumNumbers (bounded SumSaturate) [(100, 2), (1, 1)]) === [SumValue 127]
  , nub (sumNumbers (bounded SumSaturate) [(100, 3), (-99, 1)]) ===
      [SumValue 127]
  , sumNumbers (bounded SumSaturate) [(-128, 2)] === [SumValue (-128)]
  ]

-- Sum.md A4(a); RG30, RG31 item 1: part 2 does not govern these constructors.
prop_inexactOrders :: Property
prop_inexactOrders =
  let values = [(100, 2), (-100, 1)]
      floating = SumFloating 0 (SumFiniteOverflow SumSaturate) toySaturate
      decimal = SumDecimal 0 SumSaturate toySaturate
      throwing = SumFloating 0 (SumFiniteOverflow SumRaise) toyRaise
  in conjoin
    [ sort (nub (sumNumbers floating values)) === [SumValue 27, SumValue 100]
    , sort (nub (sumNumbers decimal values)) === [SumValue 27, SumValue 100]
    , sort (nub (sumNumbers throwing values)) ===
        [SumValue 100, SumArithmeticFailure]
    , sort (sumNumbers floating values) ===
        sort (sumNumbers floating (reverse values))
    , sumNumbers floating [(5, 3)] === [SumValue 15]
    , sumNumbers decimal [] === [SumValue 0]
    ]

-- Sum.md A3, BigInteger; RG31 item 2, RG32 item 1.
prop_bigIntegerRange :: Property
prop_bigIntegerRange =
  let huge = 2 ^ (100 :: Int)
      numeric = SumBigInteger id id
  in conjoin
    [ sumNumbers numeric [(huge, huge)] === [SumValue (huge * huge)]
    , sumNumbers numeric [(huge, 1), (-huge, 1)] === [SumValue 0]
    , sumNumbers numeric [] === [SumValue (0 :: Integer)]
    , sumIsBigInteger numeric === yes
    , sumIsBigInteger (bounded SumRaise) === no
    ]

-- Sum.md A4, decimal sufficient test; RG30.
-- Each invalid-input guard has an otherwise valid witness.
prop_decimalBound :: Property
prop_decimalBound =
  let limit = decimalCoefficientLimit
  in conjoin
    [ decimalPartialsFit [] === Just yes
    , decimalPartialsFit [(limit, 0)] === Just yes
    , decimalPartialsFit [(limit, 0), (-limit, 0)] === Just no
    , decimalPartialsFit [(1, 0), (1, 28)] === Just yes
    , decimalPartialsFit [(8, 0), (1, 28)] === Just no
    , decimalPartialsFit [(limit + 1, 0)] === Nothing
    , decimalPartialsFit [(0, -1)] === Nothing
    , decimalPartialsFit [(0, 29)] === Nothing
    ]

-- helper: lawful symbolic equality for nonfinite arithmetic fixtures.
data Extended = Finite Rational | PositiveInfinity | NegativeInfinity | NotANumber
  deriving (Eq, Ord, Show)

-- helper: illustrative extended arithmetic, not an asserted platform adapter.
extendedAdd ::
  SumFloatingOverflow -> Extended -> Extended -> [SumNumber Extended]
extendedAdd _ left right = [SumValue (add left right)]
  where
    -- helper
    add NotANumber _ = NotANumber
    add _ NotANumber = NotANumber
    add PositiveInfinity NegativeInfinity = NotANumber
    add NegativeInfinity PositiveInfinity = NotANumber
    add PositiveInfinity _ = PositiveInfinity
    add _ PositiveInfinity = PositiveInfinity
    add NegativeInfinity _ = NegativeInfinity
    add _ NegativeInfinity = NegativeInfinity
    add (Finite a) (Finite b) = Finite (a + b)

-- helper
extendedReadings :: SumReadings Int (Maybe Extended) Extended ()
extendedReadings = SumReadings (const OrdinaryLambdas) (PureSumSelector Right)
  (SumFloating (Finite 0) SumInfinite extendedAdd)
  (\_ _ _ -> False) (const no) SumInputChanges (const yes)
  (\_ controls -> null controls) (\_ _ _ -> True)

-- helper
extendedReturned :: [Event Int Extended] -> SumObservation Int Extended
extendedReturned = SumReturned . Accepted . Shared.wf . asIntervals

-- Sum.md A4(a), A5, C3; RG27, RG28, RG30.
prop_nonfiniteHistory :: Property
prop_nonfiniteHistory = conjoin
  [ let input = Shared.wf (asIntervals
          [Event 0 (Just departed) 0 1, Event 0 (Just (Finite 1)) 1 3])
        nullInput = Shared.wf (asIntervals
          [Event 0 (Just departed) 0 1, Event 0 Nothing 1 3])
    in conjoin
      [ sumPermitted extendedReadings input
          (extendedReturned [Event 0 departed 0 1, Event 0 (Finite 1) 1 3]) === yes
      , sumPermitted extendedReadings input
          (extendedReturned [Event 0 departed 0 1, Event 0 departed 1 3]) === no
      , sumPermitted extendedReadings nullInput
          (extendedReturned [Event 0 departed 0 1, Event 0 (Finite 0) 1 3]) === yes
      , sumPermitted extendedReadings nullInput
          (extendedReturned [Event 0 departed 0 1, Event 0 departed 1 3]) === no
      ]
  | departed <- [PositiveInfinity, NegativeInfinity, NotANumber]
  ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("SumNumeric.integerConvention", prop_integerConvention)
  , ("SumNumeric.outOfRange", prop_outOfRange)
  , ("SumNumeric.inexactOrders", prop_inexactOrders)
  , ("SumNumeric.bigIntegerRange", prop_bigIntegerRange)
  , ("SumNumeric.decimalBound", prop_decimalBound)
  , ("SumNumeric.nonfiniteHistory", prop_nonfiniteHistory)
  ]
