module Trill.Formal.JoinProps where

import qualified Data.Map.Strict as Map
import Test.QuickCheck
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Join
import Trill.Formal.Lambda
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper
settings :: JoinReadings Int Int Int result
settings = JoinReadings (\_ _ -> OrdinaryLambdas) yes (const no) (const no)
  (\_ controls -> null controls) (\_ _ _ -> True) (const no)

-- helper
cross :: JoinCondition Int Int Int ()
cross = JoinCross

-- helper
equalKeys :: JoinCondition Int Int Int ()
equalKeys = JoinEqui Right Right (==) (const no)

-- helper
allKeys :: JoinCondition Int Int Int ()
allKeys = JoinEqui (const (Right 0)) (const (Right 0)) (==) (const no)

-- helper
merge :: Int -> Int -> Either () Int
merge left right = Right (10 * left + right)

-- helper
wf :: (Eq key, Eq value) => [Item key value] -> WellFormed key value
wf = Shared.wf

-- helper
out :: [Item Int result] -> JoinObservation Int result
out = JoinReturned . Accepted . fixture
  where
    -- helper: this helper needs no payload comparison for interval fixtures.
    fixture items =
      case logicalStream Shared.domain
        [Event key value start end | Interval key value start end <- items] of
        Just stream -> stream
        Nothing -> error "JoinProps: invalid interval fixture"

-- helper
returned :: Eq result => [Item Int result] -> JoinObservation Int result
returned = JoinReturned . Accepted . wf

-- helper
failure :: ErrorExplanation
failure = ErrorExplanation (FailureIdentity "selector") OtherFailure yes yes

-- helper
allows ::
  JoinReadings Int Int Int Int -> JoinCondition Int Int Int () ->
  (Int -> Int -> Either () Int) ->
  [Item Int Int] -> [Item Int Int] -> [Item Int Int] -> Bool
allows readings condition selector left right actualOutput =
  joinPermitted readings condition selector (wf left) (wf right) (returned actualOutput)

-- Join.md R1-R9, R15; RULINGS.md RG46.
prop_pairs :: Property
prop_pairs =
  forAll (choose (1, 5)) $ \m ->
  forAll (choose (1, 5)) $ \n ->
    let left = replicate m (Interval 0 2 1 6)
        right = replicate n (Interval 0 2 3 5)
        expected = replicate (m * n) (Interval 0 22 3 5)
        permits = allows settings equalKeys merge left right
    in conjoin
      [ permits expected === yes
      , permits (drop 1 expected) === no
      , permits (Interval 0 22 3 5 : expected) === no
      , permits (replicate (m * n) (Interval 0 99 3 5)) === no
      , permits (replicate (m * n) (Interval 1 22 3 5)) === no
      , permits (replicate (m * n) (Interval 0 22 2 5)) === no
      , permits (replicate (m * n) (Interval 0 22 3 6)) === no
      , allows settings equalKeys merge left [Interval 0 3 3 5] [] === yes
      , allows settings cross merge left [Interval 0 3 3 5]
          (replicate m (Interval 0 23 3 5)) === yes
      , allows settings cross merge left [Interval 1 2 3 5] [] === yes
      , allows settings cross merge left [Interval 0 2 6 8] [] === yes
      , allows settings cross merge [] right [] === yes
      , allows settings cross merge left [] [] === yes
      ]

-- Join.md R3, R10-R13, Event form.
prop_symmetryHintsAndChopping :: Property
prop_symmetryHintsAndChopping =
  let left = wf [Interval 0 1 1 5]
      chopped = wf [Interval 0 1 1 3, Interval 0 1 3 5]
      right = wf [Interval 0 2 2 4]
      whole = returned [Interval 0 12 2 4]
      split = returned [Interval 0 12 2 3, Interval 0 12 3 4]
      permits = joinPermitted settings cross merge
  in conjoin
    [ permits left right whole === yes
    , permits chopped right split === yes
    , permits chopped right whole === no
    , joinPermitted settings cross (flip merge) right left whole === yes
    , joinWithHintPermitted (17 :: Int) settings cross merge left right whole === yes
    , linqJoinPermitted settings cross merge left right whole === yes
    , snapshotEquivalent
        (wf [Interval (0 :: Int) (12 :: Int) 2 4])
        (wf [Interval 0 12 2 3, Interval 0 12 3 4]) === yes
    ]

-- Join.md Event form: exact interval/edge form and first-removal endpoint.
prop_forms :: Property
prop_forms =
  let leftInterval = [Interval 0 1 1 5]
      leftEdges = [Start 0 1 1, End 0 1 1 5]
      right = [Interval 0 2 2 4]
      correctEdges = [Start 0 12 2, End 0 12 2 4]
  in conjoin
    [ allows settings cross merge leftInterval right [Interval 0 12 2 4] === yes
    , allows settings cross merge leftInterval right correctEdges === no
    , allows settings cross merge leftEdges right correctEdges === yes
    , allows settings cross merge leftEdges right [Interval 0 12 2 4] === no
    , allows settings cross merge leftEdges right
        [Start 0 12 2, End 0 12 2 5] === no
    , allows settings cross merge [Start 0 1 1] [Start 0 2 2]
        [Start 0 12 2] === yes
    ]

-- Join.md R1, R3, R4, R8, A7; owner ruling 2026-12-08 ~18:24, term B, row J4.
-- Omission/arbitrary value exercise narrowing; the other partner exercises
-- widening from a pair to its entire event.
prop_pairWaiver :: Property
prop_pairWaiver =
  let selector leftValue rightValue
        | leftValue == 1 && rightValue == 2 = Left ()
        | otherwise = merge leftValue rightValue
      left = [Interval 0 1 1 5]
      right = [Interval 0 2 2 4, Interval 0 3 2 4]
      permits = allows settings cross selector left right
      fixed = [Interval 0 13 2 4]
  in conjoin
    [ permits fixed === yes
    , permits (Interval 0 999 2 4 : fixed) === yes
    , permits (fixed ++ [Interval 0 999 2 3, Interval 0 998 3 4]) === yes
    , permits [] === no
    , permits [Interval 0 999 2 4] === no
    , permits (replicate 2 (Interval 0 999 2 4) ++ fixed) === no
    , permits (Interval 1 999 2 4 : fixed) === no
    , permits (Interval 0 999 1 2 : fixed) === no
    , permits (fixed ++ [Interval 0 999 4 5]) === no
    ]

-- Join.md A7; owner ruling 2026-12-08 ~18:24, term B, row J4.
-- Both pairs of the failed-key event are waived; another event is exact.
prop_eventWaiver :: Property
prop_eventWaiver =
  let key value = if value == 1 then Left () else Right (0 :: Int)
      condition = JoinEqui key (const (Right 0)) (==) (const no)
      left = [Interval 0 1 1 5, Interval 0 2 1 5]
      right = [Interval 0 2 2 4, Interval 0 3 2 4]
      fixed = [Interval 0 22 2 4, Interval 0 23 2 4]
      permits = allows settings condition merge left right
  in conjoin
    [ permits fixed === yes
    , permits (replicate 2 (Interval 0 777 2 4) ++ fixed) === yes
    , permits (replicate 3 (Interval 0 777 2 4) ++ fixed) === no
    , permits [Interval 0 22 2 4] === no
    , permits [] === no
    , permits (Interval 1 777 2 4 : fixed) === no
    ]

-- Join.md A7; owner ruling 2026-12-08 ~18:24, term B, row J5.
prop_nullInputWaiver :: Property
prop_nullInputWaiver =
  let readings = settings {joinNullLeft = (== 0)}
      left = [Interval 0 0 1 5, Interval 0 2 1 5]
      right = [Interval 0 2 2 4, Interval 0 3 2 4]
      fixed = [Interval 0 22 2 4, Interval 0 23 2 4]
      permits = allows readings equalKeys merge left right
      -- Only 2/2 is an ordinary matching pair.
      exact = [Interval 0 22 2 4]
  in conjoin
    [ permits exact === yes
    , permits (replicate 2 (Interval 0 999 2 4) ++ exact) === yes
    , permits [] === no
    , permits (replicate 3 (Interval 0 999 2 4) ++ exact) === no
    , allows readings cross merge left right fixed === yes
    , joinPermitted readings equalKeys merge (wf left) (wf right)
        (JoinReturned (Failed failure)) === yes
    ]

-- Join.md R15, A8; owner ruling 2026-12-08 ~18:24, row J6.
-- A one-null pair still follows the explicitly supplied equality.
prop_nullKeyWaiver :: Property
prop_nullKeyWaiver =
  let condition = JoinEqui Right Right (\_ _ -> True) (== 0)
      left = [Interval 0 0 1 4, Interval 0 2 1 4]
      right = [Interval 0 0 1 4, Interval 0 3 1 4]
      fixed = [Interval 0 3 1 4, Interval 0 20 1 4, Interval 0 23 1 4]
      permits = allows settings condition merge left right
  in conjoin
    [ permits fixed === yes
    , permits (Interval 0 999 1 4 : fixed) === yes
    , permits (replicate 2 (Interval 0 999 1 4) ++ fixed) === no
    , permits (drop 1 fixed) === no
    , permits [] === no
    ]

-- Join.md R3; owner ruling 2026-12-08 ~18:24, row J7.
prop_nullResult :: Property
prop_nullResult =
  let input = wf [Interval 0 1 1 4]
      selector :: Int -> Int -> Either () (Maybe Int)
      selector _ _ = Right Nothing
      permits = joinPermitted settings cross selector input input
  in conjoin
    [ permits (returned [Interval 0 Nothing 1 4]) === yes
    , permits (returned []) === no
    , permits (returned [Interval 0 (Just 1) 1 4]) === no
    , permits (JoinReturned (Failed failure)) === no
    ]

-- Join.md R1-R3, A7; owner rulings 2026-12-08 ~18:24, term B, rows J2, J4,
-- and ~19:37, row E. Each pair-eligibility condition is tested independently.
prop_failureReach :: Property
prop_failureReach =
  let left = wf [Interval 0 1 1 2]
      right = wf [Interval 9 2 5 6]
      partner = wf [Interval 0 1 1 2]
      failed = JoinReturned (Failed failure)
      throwing :: Int -> Int -> Either () Int
      throwing _ _ = Left ()
      condition = JoinEqui (\_ -> Left ()) Right (==) (const no)
  in conjoin
    [ joinPermitted settings equalKeys throwing left right failed === no
    , joinPermitted settings equalKeys merge left right failed === no
    , joinPermitted settings equalKeys throwing left partner failed === yes
    , joinPermitted settings equalKeys throwing left
        (wf [Interval 9 1 1 2]) failed === no
    , joinPermitted settings equalKeys throwing left
        (wf [Interval 0 1 2 3]) failed === no
    , joinPermitted settings equalKeys throwing left
        (wf [Interval 0 2 1 2]) failed === no
    , joinPermitted settings condition merge left (wf []) failed === yes
    , joinPermitted settings cross throwing left partner
        (JoinInterrupted [] failure) === yes
    , joinPermitted settings cross throwing left partner
        (JoinInterrupted [Interval 0 7 1 2] failure) === no
    , joinPermitted settings {joinPartial = const yes} cross throwing left partner
        (JoinInterrupted [Interval 0 7 1 2] failure) === yes
    ]

-- Join.md A7; owner ruling 2026-12-08 ~18:24, row J3; RULINGS.md RG39, RG40.
prop_precedence :: Property
prop_precedence =
  let input = wf [Interval 0 1 1 3]
      arbitraryOutput = returned [Interval 9 99 10 12]
      failed = JoinReturned (Failed failure)
      permits status pureFact observation =
        joinPermitted settings
          {joinLambdas = \_ _ -> status, joinPure = pureFact}
          cross merge input input observation
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End (0 :: Int) (1 :: Int) 1 2]
  in conjoin
    [ permits OrdinaryLambdas yes arbitraryOutput === no
    , permits OrdinaryLambdas no arbitraryOutput === yes
    , permits RequestsException no arbitraryOutput === no
    , permits RequestsException yes failed === yes
    , permits MutatesPayload yes arbitraryOutput === yes
    , permits FailsThroughNullPayload yes arbitraryOutput === yes
    , permits (LambdaFacts no yes yes) yes arbitraryOutput === yes
    , permits (LambdaFacts yes no yes) yes arbitraryOutput === yes
    , permits (LambdaFacts no no yes) yes arbitraryOutput === no
    , conjoin [permits OrdinaryLambdas no (JoinReturned candidate) === yes |
                 candidate <- malformed]
    ]

-- Join.md A4, A6; _temporal-model.md M1; RULINGS.md RG6.
prop_readingGuards :: Property
prop_readingGuards =
  let input = wf [Interval 0 1 1 3]
      correct = returned [Interval 0 11 1 3]
  in conjoin
    [ joinPermitted settings {joinOrder = \_ _ _ -> False}
        cross merge input input correct === no
    , joinPermitted settings cross merge input input
        (returned [Interval 0 11 1 3, Punctuation 3]) === no
    , joinPermitted settings {joinControls = \_ _ -> True} cross merge input input
        (returned [Interval 0 11 1 3, Punctuation 3]) === yes
    , joinPermitted settings cross merge input input
        (JoinReturned (Accepted
          (Shared.wfIn (TimeDomain 64) [Interval 0 11 1 3]))) === no
    , joinSnapshotPermitted [JoinWaived (0 :: Int) 1 3] 2
        (Map.fromList [((0, 9 :: Int), 2)]) === no
    ]

-- Join.md R14, Event form; _temporal-model.md M32; RULINGS.md RG23.
-- Owner ruling 2026-12-08, round 6 row J: every release uses its input pair.
prop_progress :: Property
prop_progress =
  let start = Start (0 :: Int) (12 :: Int) 2
      interval = Interval (0 :: Int) (12 :: Int) 2 4
      leftEdges = wf [Start 0 1 1, End 0 1 1 5]
      rightInterval = wf [Interval 0 2 2 4]
      reference = wf [start, End 0 12 2 4]
      begun = wf [start]
      pending = RemainingOutput [1] (const no)
      release = joinRelease settings cross merge leftEdges rightInterval
      intervalRelease = joinRelease settings cross merge
        (wf [Interval 0 1 1 5]) rightInterval
      production = joinProduction settings cross merge leftEdges rightInterval
  in conjoin
    [ joinRelease settings cross merge (wf [Start 0 1 1]) (wf [Start 0 2 2])
        noRemainingOutput 2 2 start === yes
    , release noRemainingOutput 2 2 start === no
    , release noRemainingOutput 3 3 start === yes
    , intervalRelease noRemainingOutput 2 2 interval === yes
    , intervalRelease noRemainingOutput 1 3 interval === no
    , intervalRelease noRemainingOutput 3 1 interval === no
    , release pending 4 4 (Punctuation 2) === no
    , production noRemainingOutput 3 3 reference begun === yes
    , production noRemainingOutput 3 3 reference (wf []) === no
    , production noRemainingOutput 5 5 reference begun === no
    , production noRemainingOutput 5 5 reference reference === yes
    ]

-- Join.md R3, R14, A6, Event form; _temporal-model.md M32.
-- Owner ruling 2026-12-08, round 6 row J.
-- Earlier interval, earlier start, and equal-time mixed forms use the
-- very inputs whose logical result is asserted in each fixture.
prop_storedIntervalRelease :: Property
prop_storedIntervalRelease =
  let actualOutput = [Start 0 12 2, End 0 12 2 4]
      reference = wf actualOutput
      begun = wf [Start 0 12 2]
      check left right immediate =
        conjoin
          [ allows settings cross merge left right actualOutput === yes
          , joinRelease settings cross merge (wf left) (wf right)
              noRemainingOutput 2 2 (Start 0 12 2) === immediate
          , joinRelease settings cross merge (wf left) (wf right)
              noRemainingOutput 3 3 (Start 0 12 2) === yes
          , joinProduction settings cross merge (wf left) (wf right)
              noRemainingOutput 2 2 reference begun === immediate
          , joinProduction settings cross merge (wf left) (wf right)
              noRemainingOutput 3 3 reference begun === yes
          ]
      duplicateLeft = wf
        [Interval 0 1 1 5, Start 0 1 1, End 0 1 1 5]
      duplicateRight = wf [Start 0 2 2, End 0 2 2 4]
      duplicateReference = wf
        [Start 0 12 2, Start 0 12 2, End 0 12 2 4, End 0 12 2 4]
  in conjoin
    [ check [Start 0 1 2, End 0 1 2 5] [Interval 0 2 1 4] yes
    , check [Start 0 1 1, End 0 1 1 5] [Interval 0 2 2 4] no
    , check [Start 0 1 2, End 0 1 2 5] [Interval 0 2 2 4] yes
    , joinPermitted settings cross merge duplicateLeft duplicateRight
        (JoinReturned (Accepted duplicateReference)) === yes
    , joinProduction settings cross merge duplicateLeft duplicateRight
        noRemainingOutput 2 2 duplicateReference begun === yes
    ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Join.pairs", prop_pairs)
  , ("Join.symmetryHintsAndChopping", prop_symmetryHintsAndChopping)
  , ("Join.forms", prop_forms)
  , ("Join.pairWaiver", prop_pairWaiver)
  , ("Join.eventWaiver", prop_eventWaiver)
  , ("Join.nullInputWaiver", prop_nullInputWaiver)
  , ("Join.nullKeyWaiver", prop_nullKeyWaiver)
  , ("Join.nullResult", prop_nullResult)
  , ("Join.failureReach", prop_failureReach)
  , ("Join.precedence", prop_precedence)
  , ("Join.readingGuards", prop_readingGuards)
  , ("Join.progress", prop_progress)
  , ("Join.storedIntervalRelease", prop_storedIntervalRelease)
  ]
