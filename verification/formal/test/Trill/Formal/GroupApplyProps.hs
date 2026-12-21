module Trill.Formal.GroupApplyProps where

import Data.Word (Word64)
import Test.QuickCheck
import qualified Trill.Formal.Aggregate as Aggregate
import qualified Trill.Formal.Batch3Props as Shared
import qualified Trill.Formal.Count as Count
import Trill.Formal.Encoding
import Trill.Formal.GroupApply
import Trill.Formal.Lambda
import Trill.Formal.Model
import Trill.Formal.Punctuation
import qualified Trill.Formal.Sum as Sum
import Trill.Formal.Types
import Trill.Formal.Where (FilteredEmptyReading(..))

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper
settings :: GroupReadings Int Int bind result
settings = GroupReadings
  { groupLambdas = const OrdinaryLambdas
  , groupPure = yes
  , groupResultPure = yes
  , groupFromParameter = yes
  , groupStateLocal = yes
  , groupEquality = (==)
  , groupNullKey = (== (-1))
  , groupNullInput = const no
  , groupNullSub = const no
  , groupNullResult = const no
  , groupMatching = NoSuppliedComparer
  , groupControls = \_ controls -> null controls
  , groupOrder = const yes
  , groupAggregatePhysical = const yes
  , groupPartial = const no
  }

-- helper
wf :: (Eq key, Eq value) => [Item key value] -> WellFormed key value
wf = Shared.wf

-- helper
returned :: Eq result => [Item () result] -> GroupObservation result
returned = GroupReturned . Accepted . wf

-- helper
failure :: ErrorExplanation
failure = ErrorExplanation (FailureIdentity "selector") OtherFailure yes yes

-- helper: singleton denotation of the identity applyFunc.
identityApply :: Apply Int Int Int
identityApply input observation =
  case observation of
    SubReturned (Accepted actualOutput) -> input == actualOutput
    _ -> False

-- helper
identityExists ::
  GroupReadings Int Int Int result -> (Int -> Either () Int) ->
  WellFormed () Int -> SubExists Int Int
identityExists readings selector input predicate =
  any (predicate . SubReturned . Accepted) (groupInputs readings selector input)

-- helper
runIdentity ::
  Ord result =>
  GroupReadings Int Int Int result -> GroupFlavor ->
  (Int -> Either () Int) -> GroupProjection Int Int result () ->
  [Item () Int] -> GroupObservation result -> Bool
runIdentity readings flavor selector projection items observation =
  let input = wf items
  in groupPermitted (identityExists readings selector input)
       readings flavor selector projection identityApply input observation

-- helper
project :: GroupProjection Int Int Int ()
project = GroupProject (\key value -> Right (100 * key + value))

-- GroupApply.md R1-R5, R9, R10.
prop_groupInput :: Property
prop_groupInput =
  let source = wf [Start () 2 1, Interval () 3 2 5,
                   End () 2 1 4, Punctuation 6]
      inputs = groupInputs settings Right source
      expected = [Start ((), [2]) 2 1, Interval ((), [3]) 3 2 5,
                  End ((), [2]) 2 1 4, Punctuation 6]
  in conjoin
    [ length inputs === 1
    , conjoin [physicalItems input === expected | input <- inputs]
    , conjoin [domainOf input === domainOf source | input <- inputs]
    , groupInputs settings Right (wf []) === [wf []]
    , groupInputs settings (\_ -> Left ()) source === []
    ]

-- GroupApply.md R6-R10, Event form: preserve multiplicity, cuts and form.
prop_projectionAndUnion :: Property
prop_projectionAndUnion =
  forAll (choose (1, 5)) $ \number ->
    let source = replicate number (Interval () 2 1 4)
                   ++ [Interval () 3 1 4]
        correct = replicate number (Interval () 202 1 4)
                    ++ [Interval () 303 1 4]
        permits = runIdentity settings ApplyForm Right project source
    in conjoin
      [ permits (returned correct) === yes
      , permits (returned (drop 1 correct)) === no
      , permits (returned (Interval () 202 1 4 : correct)) === no
      , permits (returned [Interval () 202 1 4]) === no
      , permits (returned (replicate number (Interval () 202 1 5)
                            ++ [Interval () 303 1 4])) === no
      , runIdentity settings ApplyForm Right GroupKeep source
          (returned source) === yes
      , runIdentity settings ApplyForm Right GroupKeep
          [Interval () 2 1 3, Interval () 2 3 5]
          (returned [Interval () 2 1 5]) === no
      , runIdentity settings ApplyForm Right GroupKeep
          [Start () 2 1, End () 2 1 4]
          (returned [Start () 2 1, End () 2 1 4]) === yes
      , runIdentity settings ApplyForm Right GroupKeep
          [Start () 2 1, End () 2 1 4]
          (returned [Interval () 2 1 4]) === no
      , runIdentity settings ApplyForm Right GroupKeep []
          (returned [Interval () 2 1 4]) === no
      ]

-- GroupApply.md R8: equal results from distinct groups remain separate.
prop_equalResults :: Property
prop_equalResults =
  let projection = GroupProject (\_ _ -> Right (7 :: Int))
      permits = runIdentity settings ApplyForm Right projection
        [Interval () 2 1 4, Interval () 3 1 4]
  in conjoin
    [ permits (returned [Interval () 7 1 4, Interval () 7 1 4]) === yes
    , permits (returned [Interval () 7 1 4]) === no
    ]

-- GroupApply.md R6, A4; owner ruling 2026-12-08 ~18:24, term B, row G2b.
prop_outputEventWaiver :: Property
prop_outputEventWaiver =
  let projection = GroupProject (\_ value ->
        if value == 1 then Left () else Right value)
      selector _ = Right (0 :: Int)
      source = [Interval () 1 1 5, Interval () 2 1 5,
                Interval () 3 6 8]
      permits = runIdentity settings ApplyForm selector projection source
      fixed = [Interval () 2 1 5, Interval () 3 6 8]
  in conjoin
    [ permits (returned fixed) === yes
    , permits (returned (Interval () 999 1 5 : fixed)) === yes
    , permits (returned [Interval () 999 1 3, Interval () 2 1 5,
                          Interval () 998 3 5, Interval () 3 6 8]) === yes
    , permits (returned [Interval () 3 6 8]) === no
    , permits (returned [Interval () 2 1 5]) === no
    , permits (returned (replicate 2 (Interval () 999 1 5) ++ fixed)) === no
    , permits (returned [Interval () 2 1 5, Interval () 999 5 6,
                          Interval () 3 6 8]) === no
    , permits (GroupReturned (Failed failure)) === yes
    ]

-- GroupApply.md R1, A4; owner ruling 2026-12-08 ~18:24, term B, row G2b.
prop_keyThrowWholeCall :: Property
prop_keyThrowWholeCall =
  let selector value = if value == 1 then Left () else Right value
      source = [Interval () 1 1 4, Interval () 2 1 4]
      permits = runIdentity settings ApplyForm selector project source
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End () (99 :: Int) 1 4]
  in conjoin
    [ permits (returned []) === yes
    , permits (returned [Interval () 999 10 12]) === yes
    , permits (GroupReturned (Failed failure)) === yes
    , conjoin [permits (GroupReturned candidate) === yes | candidate <- malformed]
    , runIdentity settings ApplyForm Right project source
        (returned [Interval () 999 10 12]) === no
    ]

-- GroupApply.md A1, R8; owner rulings 2026-12-08 ~18:24, term B, row G5,
-- and ~19:37, row C: A1's "an error" admits Failed.
prop_nullGroup :: Property
prop_nullGroup =
  let source = [Interval () (-1) 1 4, Interval () 2 1 4]
      permits = runIdentity settings ApplyForm Right project source
      fixed = [Interval () 202 1 4]
  in conjoin
    [ permits (returned fixed) === yes
    , permits (returned (fixed ++ replicate 3 (Interval () 999 10 12))) === yes
    , permits (returned []) === no
    , permits (returned [Interval () 999 10 12]) === no
    , permits (GroupReturned (Failed failure)) === yes
    , runIdentity settings ApplyForm Right project [Interval () 2 1 4]
        (returned (fixed ++ [Interval () 999 10 12])) === no
    ]

-- GroupApply.md A1, R6; owner ruling 2026-12-08 ~18:24, terms B, D, row G5b.
prop_comparerCollision :: Property
prop_comparerCollision =
  let readings = settings {groupEquality = \a b -> a `mod` 2 == b `mod` 2}
      source = [Interval () 2 1 3, Interval () 3 1 5, Interval () 4 3 5]
      permits = runIdentity readings ApplyForm Right project source
      freeValues = [Interval () 999 1 3, Interval () 303 1 5,
                    Interval () 998 3 5]
  in conjoin
    [ permits (returned freeValues) === yes
    , permits (returned [Interval () 303 1 5]) === no
    , permits (returned [Interval () 999 1 5, Interval () 303 1 5]) === no
    , permits (returned [Interval () 999 1 4, Interval () 303 1 5,
                          Interval () 998 4 5]) === no
    , permits (returned (Interval () 999 1 3 : freeValues)) === no
    , permits (returned [Interval () 999 1 3, Interval () 998 3 5]) === no
    , runIdentity readings ApplyForm Right GroupKeep source
        (returned source) === yes
    , runIdentity readings ApplyForm Right GroupKeep source
        (returned freeValues) === no
    , runIdentity settings ApplyForm Right project source
        (returned freeValues) === no
    ]

-- GroupApply.md R6; owner ruling 2026-12-08 ~18:24, row G10.
prop_nullResult :: Property
prop_nullResult =
  let projection :: GroupProjection Int Int (Maybe Int) ()
      projection = GroupProject (\_ _ -> Right Nothing)
      permits = runIdentity settings ApplyForm Right projection [Interval () 2 1 4]
  in conjoin
    [ permits (returned [Interval () Nothing 1 4]) === yes
    , permits (returned []) === no
    , permits (returned [Interval () (Just 99) 1 4]) === no
    , permits (GroupReturned (Failed failure)) === no
    ]

-- GroupApply.md A4, A5, R16; owner ruling 2026-12-08 ~18:24, rows G3, G6, G7.
-- RULINGS.md RG39, RG40.
prop_wholeCallAndPrecedence :: Property
prop_wholeCallAndPrecedence =
  let source = [Interval () 2 1 4]
      arbitraryOutput = returned [Interval () 999 10 12]
      permits readings = runIdentity readings ApplyForm Right project source
      requested = settings {groupLambdas = const RequestsException, groupPure = no}
  in conjoin
    [ permits settings arbitraryOutput === no
    , permits settings {groupPure = no} arbitraryOutput === yes
    , permits settings {groupFromParameter = no} arbitraryOutput === yes
    , permits settings {groupStateLocal = no} arbitraryOutput === yes
    , permits requested arbitraryOutput === no
    , permits requested (GroupReturned (Failed failure)) === yes
    , permits settings {groupLambdas = const MutatesPayload} arbitraryOutput === yes
    , permits settings {groupLambdas = const FailsThroughNullPayload}
        arbitraryOutput === yes
    , permits settings {groupLambdas = const (LambdaFacts no yes yes)}
        arbitraryOutput === yes
    , permits settings {groupLambdas = const (LambdaFacts yes no yes)}
        arbitraryOutput === yes
    , permits settings {groupLambdas = const (LambdaFacts no no yes)}
        arbitraryOutput === no
    ]

-- helper
countReadings :: Count.CountReadings ((), [Int]) Int
countReadings = Count.CountReadings Count.CountRaise Count.CountInputChanges
  (const yes) (\_ controls -> null controls) (\_ _ -> False)

-- helper
sumReadings :: Sum.SumReadings ((), [Int]) Int Integer ()
sumReadings = Sum.SumReadings (const OrdinaryLambdas)
  (Sum.PureSumSelector (Right . Just . toInteger)) (Sum.SumBigInteger id id)
  (\_ _ _ -> False) (const no) Sum.SumInputChanges
  (const yes) (\_ controls -> null controls) (\_ _ _ -> False)

-- helper
aggregateReadings :: Aggregate.AggregateReadings ((), [Int]) Int bind
aggregateReadings = Aggregate.AggregateReadings (const OrdinaryLambdas)
  (Aggregate.AggregateEmptiness SuppressWhenNonePass Aggregate.SupplyEmptyPositionValues)
  Aggregate.AggregateInputChanges (const yes) (\_ controls -> null controls)
  (const no) (\_ _ _ -> False)

-- helper
countPosition :: Aggregate.Position Int Word64 Count.CountFault
countPosition = Aggregate.Position Aggregate.Window (const yes)
  (Count.countNumber Count.CountRaise . bagSize)

-- GroupApply.md R11, R12, R17; Count.md R10; Aggregate.md R9.
prop_settledSubqueries :: Property
prop_settledSubqueries =
  let source = wf [Interval () 2 1 3, Interval () 4 1 3, Interval () 7 1 4]
      selector value = Right (value `mod` 2) :: Either () Int
      counted = SubReturned (Accepted (wf
        [Interval ((), [0]) (2 :: Word64) 1 3, Interval ((), [1]) 1 1 4]))
      summed = SubReturned (Accepted (wf
        [Interval ((), [0]) (6 :: Integer) 1 3, Interval ((), [1]) 7 1 4]))
      countExists predicate = predicate counted
      sumExists predicate = predicate summed
      countOutput = returned [Interval () (2 :: Word64) 1 3, Interval () 1 1 4]
      sumOutput = returned [Interval () (6 :: Integer) 1 3, Interval () 7 1 4]
  in conjoin
    [ groupPermitted countExists settings ApplyForm selector GroupKeep
        (countApply countReadings) source countOutput === yes
    , groupPermitted countExists settings ApplyForm selector GroupKeep
        (countApply countReadings) source (returned []) === no
    , groupPermitted countExists settings ApplyForm selector GroupKeep
        (aggregateApply aggregateReadings Aggregate.SnapshotAggregate
          (Aggregate.One countPosition)) source countOutput === yes
    , groupPermitted sumExists settings ApplyForm selector GroupKeep
        (sumApply sumReadings) source sumOutput === yes
    , groupPermitted sumExists settings ApplyForm selector GroupKeep
        (sumApply sumReadings) source
        (returned [Interval () 7 1 3, Interval () 7 1 4]) === no
    , groupAggregatePermitted countExists settings selector aggregateReadings
        Aggregate.SnapshotAggregate (Aggregate.One countPosition)
        (\key value -> Right (100 * toInteger key + toInteger value))
        source (returned [Interval () 2 1 3, Interval () 101 1 4]) === yes
    ]

-- GroupApply.md R17, A4, A6; owner ruling 2026-12-08 ~18:45, row G9,
-- and term C's several-aggregate fallback (round 4 row A).
-- Only the several-aggregate overload retains this whole-call fallback.
prop_groupAggregateFallback :: Property
prop_groupAggregateFallback =
  let readings = settings {groupNullResult = maybe yes (const no)}
      source = [Interval () 2 1 3, Interval () 3 4 6]
      nullMerger :: GroupProjection Int Int (Maybe Int) ()
      nullMerger = GroupProject (\key value ->
        if key == 2 then Right Nothing else Right (Just value))
      throwMerger :: GroupProjection Int Int (Maybe Int) ()
      throwMerger = GroupProject (\key value ->
        if key == 2 then Left () else Right (Just value))
      arbitraryOutput = returned [Interval () (Just 999) 10 12]
  in conjoin
    [ runIdentity readings AggregateManyForm Right nullMerger source arbitraryOutput === yes
    , runIdentity readings AggregateManyForm Right throwMerger source arbitraryOutput === yes
    , runIdentity readings ApplyForm Right nullMerger source arbitraryOutput === no
    , runIdentity readings ApplyForm Right throwMerger source arbitraryOutput === no
    , runIdentity readings AggregateManyForm Right
        (GroupProject (\_ value -> Right (Just value))) source arbitraryOutput === no
    ]

-- GroupApply.md A2, A3, A6, R10; _temporal-model.md M1.
prop_guards :: Property
prop_guards =
  let source = [Interval () 2 1 4]
      correct = returned [Interval () 202 1 4]
      permits readings = runIdentity readings ApplyForm Right project source
      input = wf source
      invented = SubReturned (Accepted (wf [Interval ((), [9]) 2 1 4]))
  in conjoin
    [ permits settings {groupOrder = const no} correct === no
    , permits settings (returned [Interval () 202 1 4, Punctuation 4]) === no
    , permits settings {groupControls = \_ _ -> True}
        (returned [Interval () 202 1 4, Punctuation 4]) === yes
    , permits settings (GroupReturned (Accepted
        (Shared.wfIn (TimeDomain 64) [Interval () 202 1 4]))) === no
    , groupPermitted (\predicate -> predicate invented) settings ApplyForm
        Right project (\_ _ -> True) input correct === no
    , runIdentity settings {groupAggregatePhysical = const no} AggregateForm
        Right project source correct === no
    , groupPermitted (\_ -> False) settings ApplyForm Right project
        identityApply input correct === no
    ]

-- GroupApply.md R5, R13, R15; Count.md R13.
prop_progressAndNestedKeys :: Property
prop_progressAndNestedKeys =
  let item = Start () (1 :: Int) 2
      reference = wf [Start () (1 :: Int) 2, End () 1 2 4]
      begun = wf [item]
  in conjoin
    [ groupAggregateRelease Shared.domain noRemainingOutput 2 item === no
    , groupAggregateRelease Shared.domain noRemainingOutput 3 item === yes
    , groupAggregateProduction noRemainingOutput 3 reference begun === yes
    , groupAggregateProduction noRemainingOutput 3 reference (wf []) === no
    , ungroupKey (compoundGroupKey (7 :: Int) (9 :: Int)) === 7
    ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("GroupApply.groupInput", prop_groupInput)
  , ("GroupApply.projectionAndUnion", prop_projectionAndUnion)
  , ("GroupApply.equalResults", prop_equalResults)
  , ("GroupApply.outputEventWaiver", prop_outputEventWaiver)
  , ("GroupApply.keyThrowWholeCall", prop_keyThrowWholeCall)
  , ("GroupApply.nullGroup", prop_nullGroup)
  , ("GroupApply.comparerCollision", prop_comparerCollision)
  , ("GroupApply.nullResult", prop_nullResult)
  , ("GroupApply.wholeCallAndPrecedence", prop_wholeCallAndPrecedence)
  , ("GroupApply.settledSubqueries", prop_settledSubqueries)
  , ("GroupApply.groupAggregateFallback", prop_groupAggregateFallback)
  , ("GroupApply.guards", prop_guards)
  , ("GroupApply.progressAndNestedKeys", prop_progressAndNestedKeys)
  ]
