module Trill.Formal.SumNumeric where

import qualified Data.Map.Strict as Map
import Data.Ratio ((%))

-- Sum.md A3(a)-(c).
data SumOverflowReading = SumWrap | SumRaise | SumSaturate
  deriving (Eq, Show)

-- Sum.md A3(d): infinity is an additional reading for float/double/Complex.
data SumFloatingOverflow
  = SumFiniteOverflow SumOverflowReading
  | SumInfinite
  deriving (Eq, Show)

-- Sum.md A3, A4: arithmetic results, before failure delivery is considered.
data SumNumber value = SumValue value | SumArithmeticFailure
  deriving (Eq, Ord, Show)

-- Sum.md A3, A4; RULINGS.md RG27, RG28, RG29, RG30, RG31 items 1 and 2.
-- Numeric adapters establish type facts, not freely chosen arithmetic.
-- Integer encode/decode are inverse on representable values; bounds contain
-- zero and have the actual integral type's power-of-two width.
-- The last bounded-integer parameter selects saturation from a canonical
-- multiset of selected integers. It sees no key, time, or history, and must
-- select an outcome of saturating snapshot addition. Membership is checked.
-- Floating/decimal adapters enumerate the permitted binary-addition results.
-- Nonfinite representations require lawful Eq/Ord, not native NaN equality.
data SumNumeric value
  = SumBoundedInteger
      (value -> Integer) (Integer -> value)
      Integer Integer SumOverflowReading
      (Map.Map Integer Integer -> Integer)
  | SumBigInteger (value -> Integer) (Integer -> value)
  | SumFloating
      value SumFloatingOverflow
      (SumFloatingOverflow -> value -> value -> [SumNumber value])
  | SumDecimal
      value SumOverflowReading
      (SumOverflowReading -> value -> value -> [SumNumber value])

-- Sum.md C3, A5; RULINGS.md RG28.
sumNumericZero :: SumNumeric value -> value
sumNumericZero numeric =
  case numeric of
    SumBoundedInteger _ encode _ _ _ _ -> encode 0
    SumBigInteger _ encode -> encode 0
    SumFloating zero _ _ -> zero
    SumDecimal zero _ _ -> zero

-- Sum.md A3, "What that consequence does not claim"; RG31 item 2, RG32 item 1.
sumIsBigInteger :: SumNumeric value -> Bool
sumIsBigInteger (SumBigInteger _ _) = True
sumIsBigInteger _ = False

-- helper: pick one occurrence without narrowing an Integer multiplicity.
-- Domain: positive multiplicities.
sumPicks :: [(value, Integer)] -> [(value, [(value, Integer)])]
sumPicks [] = []
sumPicks ((value, number) : rest) =
  (value, if number == 1 then rest else (value, number - 1) : rest)
    : [(chosen, (value, number) : remaining) |
        (chosen, remaining) <- sumPicks rest]

-- Sum.md A4(a), R3; RULINGS.md RG27, RG30.
-- Enumerates the remaining additions after an initial value is established.
sumOrders ::
  (value -> value -> [SumNumber value]) ->
  value -> [(value, Integer)] -> [SumNumber value]
sumOrders _ initial [] = [SumValue initial]
sumOrders add initial values =
  concat
    [ advance result remaining
    | (value, remaining) <- sumPicks values
    , result <- add initial value
    ]
  where
    -- helper
    advance SumArithmeticFailure _ = [SumArithmeticFailure]
    advance (SumValue result) remaining = sumOrders add result remaining

-- Sum.md R1, Edge cases "A single event", A4(a), C3.
-- Zero is used only when there are no non-null values.
sumNonemptyOrders ::
  (value -> value -> [SumNumber value]) ->
  value -> [(value, Integer)] -> [SumNumber value]
sumNonemptyOrders _ zero [] = [SumValue zero]
sumNonemptyOrders add _ values =
  concat [sumOrders add first rest | (first, rest) <- sumPicks values]

-- Sum.md A3 parts 1 and 2, A4(a), C3;
-- RG27, RG28, RG29, RG30, RG31 items 1 and 2.
-- Part 2 is CONVENTION: RG34 reporting, RG35 convention inventory.
-- Domain: valid selected values with positive multiplicities.
-- Capacity exhaustion is separate from the absence of a BigInteger range.
sumNumbers :: SumNumeric value -> [(value, Integer)] -> [SumNumber value]
sumNumbers numeric values =
  case numeric of
    SumBoundedInteger decode encode lower upper reading choose ->
      let integers = Map.fromListWith (+)
            [(decode value, number) | (value, number) <- values]
          exact = sum [number * value | (value, number) <- Map.toList integers]
          chosen = choose integers
          -- helper
          saturatingAdd left right =
            [SumValue (max lower (min upper (left + right)))]
      in if lower <= exact && exact <= upper
           then [SumValue (encode exact)]
           else case reading of
             SumWrap ->
               [SumValue (encode
                 (lower + (exact - lower) `mod` (upper - lower + 1)))]
             SumRaise -> [SumArithmeticFailure]
             SumSaturate ->
               [SumValue (encode chosen) |
                 SumValue candidate <- sumOrders saturatingAdd 0
                   (Map.toList integers),
                 candidate == chosen]
    SumBigInteger decode encode ->
      [SumValue (encode (sum [number * decode value | (value, number) <- values]))]
    SumFloating zero reading add ->
      sumNonemptyOrders (add reading) zero values
    SumDecimal zero reading add ->
      sumNonemptyOrders (add reading) zero values

-- Sum.md A4, decimal representation; RULINGS.md RG30.
decimalCoefficientLimit :: Integer
decimalCoefficientLimit = 2 ^ (96 :: Int) - 1

-- Sum.md A4, decimal sufficient test; RULINGS.md RG30.
-- A pair denotes signed coefficient / 10^scale.
-- This establishes representability, not exactness of Decimal.Add.
decimalPartialsFit :: [(Integer, Int)] -> Maybe Bool
decimalPartialsFit values
  | not (all valid values) = Nothing
  | otherwise = Just (magnitude <= decimalCoefficientLimit)
  where
    -- helper
    valid (coefficient, scale) =
      abs coefficient <= decimalCoefficientLimit && 0 <= scale && scale <= 28
    -- helper
    largestScale = maximum (0 : map snd values)
    -- helper
    magnitude =
      sum [abs coefficient * 10 ^ (largestScale - scale) |
            (coefficient, scale) <- values]

-- Sum.md A4, owner's decimal comparison rule; RULINGS.md RG30 item 3.
-- DecimalFinding rests on the explicitly unstated exact-addition premise.
data DecimalVerdict = DecimalPass | DecimalFinding | DecimalInformational
  deriving (Eq, Show)

-- Sum.md A4, owner's decimal sufficient-test verdict; RG30 item 3.
-- Exact equality passes even outside the sufficient bound.
-- Invalid inputs/results have no comparison verdict.
decimalComparison ::
  [(Integer, Int)] -> (Integer, Int) -> Maybe DecimalVerdict
decimalComparison values result = do
  fits <- decimalPartialsFit values
  _ <- decimalPartialsFit [result]
  pure
    (if asRational result == sum (map asRational values)
       then DecimalPass
       else if fits then DecimalFinding else DecimalInformational)
  where
    -- helper
    asRational (coefficient, scale) = coefficient % (10 ^ scale)

-- helper: exact finite expansion, without a machine-sized count.
-- Domain: positive multiplicities, as supplied by sumSelected.
sumExpanded :: [(value, Integer)] -> [value]
sumExpanded [] = []
sumExpanded ((value, number) : rest)
  | number == 1 = value : sumExpanded rest
  | otherwise = value : sumExpanded ((value, number - 1) : rest)

-- Sum.md A4, decimal; RULINGS.md RG30 item 3.
-- decode establishes the actual signed coefficient and scale.
-- This comparison does not change the numeric adapter's permitted outcomes.
sumDecimalVerdict ::
  SumNumeric value -> (value -> (Integer, Int)) ->
  [(value, Integer)] -> value -> Maybe DecimalVerdict
sumDecimalVerdict numeric decode values result =
  case numeric of
    SumDecimal _ _ _ ->
      decimalComparison (map decode (sumExpanded values)) (decode result)
    _ -> Nothing
