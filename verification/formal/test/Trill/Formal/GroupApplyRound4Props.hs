module Trill.Formal.GroupApplyRound4Props where

import Data.Word (Word64)
import Test.QuickCheck
import qualified Trill.Formal.Aggregate as Aggregate
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.GroupApply
import Trill.Formal.GroupApplyProps
  ( yes, no, settings, wf, returned, failure, runIdentity, project
  , aggregateReadings, countPosition )
import Trill.Formal.Lambda
import Trill.Formal.Types

-- GroupApply.md A1, A4, R6; owner ruling 2026-12-08 ~19:37, row B.
-- All four required cases, plus value, capacity and lifetime controls.
prop_collisionThrow :: Property
prop_collisionThrow =
  let readings = settings {groupEquality = \a b -> a `mod` 2 == b `mod` 2}
      source = [Interval () 2 1 3, Interval () 3 1 5, Interval () 4 3 5]
      always :: GroupProjection Int Int Int ()
      always = GroupProject (\_ _ -> Left ())
      sometimes = GroupProject (\key value ->
        if key == 2 then Left () else Right (100 * key + value))
      permits = runIdentity readings ApplyForm Right sometimes source
      fixed = [Interval () 303 1 5]
  in conjoin
    [ runIdentity readings ApplyForm Right always source (returned []) === yes
    , runIdentity settings ApplyForm Right always source (returned []) === yes
    , permits (returned fixed) === yes
    , permits (returned [Interval () 999 1 3, Interval () 303 1 5,
                          Interval () 998 3 5]) === yes
    , permits (returned []) === no
    , permits (returned [Interval () 999 1 3, Interval () 998 3 5]) === no
    , permits (returned (replicate 2 (Interval () 999 1 3) ++ fixed)) === no
    , permits (returned (fixed ++ [Interval () 999 5 6])) === no
    , permits (GroupReturned (Failed failure)) === yes
    ]

-- GroupApply.md A1: "an error"; owner ruling 2026-12-08 ~19:37, row C.
-- A null key admits failure; a total ordinary selector does not.
prop_nullGroupFailureScope :: Property
prop_nullGroupFailureScope =
  let permits source = runIdentity settings ApplyForm Right project source
        (GroupReturned (Failed failure))
  in conjoin
    [ permits [Interval () (-1) 1 4, Interval () 2 1 4] === yes
    , permits [Interval () 2 1 4] === no
    ]

-- GroupApply.md R1, A4; RULINGS.md RG40.
-- Owner ruling 2026-12-08 ~19:37, row D.
-- Whole-call admission includes malformed observations and errors. The
-- ordinary-input control prevents an unconditional whole-call waiver.
prop_nullSource :: Property
prop_nullSource =
  let readings = settings {groupNullInput = (== 0)}
      source = [Interval () 0 1 4, Interval () 2 1 4]
      permits selected = runIdentity selected ApplyForm Right project source
      arbitraryOutput = returned [Interval () 999 10 12]
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End () (99 :: Int) 1 4]
  in conjoin
    [ permits readings (returned []) === yes
    , permits readings arbitraryOutput === yes
    , permits readings (GroupReturned (Failed failure)) === yes
    , conjoin [permits readings (GroupReturned candidate) === yes |
                 candidate <- malformed]
    , permits settings arbitraryOutput === no
    , runIdentity readings ApplyForm Right project [Interval () 2 1 4]
        arbitraryOutput === no
    , permits readings {groupLambdas = const RequestsException}
        arbitraryOutput === no
    , permits readings {groupLambdas = const RequestsException}
        (GroupReturned (Failed failure)) === yes
    , permits readings {groupLambdas = const (LambdaFacts no yes yes)}
        arbitraryOutput === yes
    ]

-- GroupApply.md R6, R7, A4; RULINGS.md RG40.
-- Owner rulings 2026-12-08 ~19:37, row D; round 6 row H.
-- Under G1 the null output is optional; other events remain mandatory.
-- Under G2 R7 requires that same null-payload event.
prop_nullSubEvent :: Property
prop_nullSubEvent =
  let readings = settings {groupNullSub = (== 1)}
      selector value = Right (if value <= 2 then 0 else 1)
      projection = GroupProject (\_ value -> Right value)
      source = [Interval () 1 1 5, Interval () 2 1 5, Interval () 3 6 8]
      fixed = [Interval () 2 1 5, Interval () 3 6 8]
      permits selected = runIdentity selected ApplyForm selector projection source
  in conjoin
    [ permits readings (returned fixed) === yes
    , permits readings (returned (Interval () 999 1 5 : fixed)) === yes
    , permits readings (returned [Interval () 999 1 3, Interval () 2 1 5,
                                   Interval () 998 3 5, Interval () 3 6 8]) === yes
    , permits settings (returned fixed) === no
    , permits readings (returned [Interval () 3 6 8]) === no
    , permits readings (returned [Interval () 2 1 5]) === no
    , permits readings (returned (replicate 2 (Interval () 999 1 5) ++ fixed)) === no
    , permits readings (returned [Interval () 2 1 5, Interval () 999 5 6,
                                   Interval () 3 6 8]) === no
    , permits readings (returned [Interval () 999 10 12]) === no
    , permits readings (GroupReturned (Failed failure)) === yes
    , permits settings (GroupReturned (Failed failure)) === no
    , runIdentity readings ApplyForm selector GroupKeep source
        (returned fixed) === no
    , permits readings {groupLambdas = const FailsThroughNullPayload}
        (returned [Interval () 999 10 12]) === yes
    ]

-- GroupApply.md A1, A4, R6; owner ruling 2026-12-08 ~19:37, rows B, D.
-- A null sub-query event overrides its own G5b slot, not the next event's.
prop_nullSubCollision :: Property
prop_nullSubCollision =
  let readings = settings
        { groupEquality = \a b -> a `mod` 2 == b `mod` 2
        , groupNullSub = (== 2)
        }
      source = [Interval () 2 1 3, Interval () 3 1 5, Interval () 4 3 5]
      permits = runIdentity readings ApplyForm Right project source
  in conjoin
    [ permits (returned [Interval () 303 1 5, Interval () 999 3 5]) === yes
    , permits (returned [Interval () 303 1 5]) === no
    , permits (returned [Interval () 999 3 5]) === no
    , permits (returned [Interval () 998 1 3, Interval () 303 1 5,
                          Interval () 999 3 5]) === yes
    ]

-- GroupApply.md R6, R17, A4; owner rulings 2026-12-08 ~18:45, row G9,
-- and ~19:37, row E; term C's round 4 row A fallback.
prop_eligiblePairs :: Property
prop_eligiblePairs =
  let source = [Interval () 2 1 3, Interval () 3 4 6]
      throwing = GroupProject (\key value ->
        if key == 2 && value == 3 then Left () else Right value)
      nulling :: GroupProjection Int Int (Maybe Int) ()
      nulling = GroupProject (\key value ->
        if key == 2 && value == 3 then Right Nothing else Right (Just value))
      nullReadings = settings {groupNullResult = maybe yes (const no)}
      collided = settings {groupEquality = \a b -> a `mod` 2 == b `mod` 2}
      reachable = GroupProject (\key value ->
        if key == 4 && value == 2 then Left () else Right value)
      collisionSource = [Interval () 2 1 3, Interval () 4 3 5]
      collisionPermits = runIdentity collided ApplyForm Right reachable collisionSource
  in conjoin
    [ conjoin
        [ runIdentity settings flavor Right throwing source (returned source) === yes
        , runIdentity settings flavor Right throwing source
            (GroupReturned (Failed failure)) === no
        , runIdentity settings flavor Right throwing source
            (returned [Interval () 999 10 12]) === no
        , runIdentity nullReadings flavor Right nulling source
            (returned [Interval () (Just 2) 1 3, Interval () (Just 3) 4 6]) === yes
        , runIdentity nullReadings flavor Right nulling source
            (returned [Interval () (Just 999) 10 12]) === no
        ] | flavor <- [ApplyForm, AggregateForm, AggregateManyForm]
    ] .&&. conjoin
    [ collisionPermits (GroupReturned (Failed failure)) === yes
    , collisionPermits (returned [Interval () 999 3 5]) === yes
    , collisionPermits (returned []) === no
    ]

-- GroupApply.md R6, R17, A4; owner ruling 2026-12-08 ~18:45, row G9.
-- Single-aggregate throws waive one event; null results remain exact.
prop_singleAggregateMerger :: Property
prop_singleAggregateMerger =
  let readings = settings {groupNullResult = maybe yes (const no)}
      source = [Interval () 2 1 3, Interval () 3 4 6]
      throwing :: GroupProjection Int Int (Maybe Int) ()
      throwing = GroupProject (\key value ->
        if key == 2 then Left () else Right (Just value))
      nulling :: GroupProjection Int Int (Maybe Int) ()
      nulling = GroupProject (\key value ->
        if key == 2 then Right Nothing else Right (Just value))
      fixed = [Interval () (Just 3) 4 6]
      permits projection = runIdentity readings AggregateForm Right projection source
  in conjoin
    [ permits throwing (returned fixed) === yes
    , permits throwing (returned (Interval () (Just 999) 1 3 : fixed)) === yes
    , permits throwing (returned []) === no
    , permits throwing (returned (replicate 2 (Interval () (Just 999) 1 3)
                                   ++ fixed)) === no
    , permits throwing (returned (Interval () (Just 999) 3 4 : fixed)) === no
    , permits throwing (GroupReturned (Failed failure)) === yes
    , permits nulling (returned (Interval () Nothing 1 3 : fixed)) === yes
    , permits nulling (returned fixed) === no
    , permits nulling (returned (Interval () (Just 999) 1 3 : fixed)) === no
    , permits nulling (GroupReturned (Failed failure)) === no
    ]

-- GroupApply.md R17, A4; owner ruling 2026-12-08 ~18:45, row G9,
-- term C's round 4 row A fallback, and ~19:37, row E; RULINGS.md RG40.
prop_mergerPurityScope :: Property
prop_mergerPurityScope =
  let source = [Interval () 2 1 4]
      impure = settings {groupResultPure = no}
      arbitraryOutput = returned [Interval () 999 10 12]
      permits readings flavor items =
        runIdentity readings flavor Right project items
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End () (99 :: Int) 1 4]
  in conjoin
    [ permits impure AggregateForm source arbitraryOutput === yes
    , permits impure AggregateManyForm source arbitraryOutput === yes
    , permits settings AggregateManyForm source arbitraryOutput === no
    , permits impure AggregateManyForm [] arbitraryOutput === no
    , permits impure AggregateManyForm [] (returned []) === yes
    , permits impure AggregateManyForm [] (GroupReturned (Failed failure)) === no
    , conjoin [permits impure AggregateManyForm source
                  (GroupReturned candidate) === yes | candidate <- malformed]
    , permits impure {groupLambdas = const RequestsException}
        AggregateManyForm source arbitraryOutput === no
    , permits impure {groupLambdas = const RequestsException}
        AggregateManyForm source (GroupReturned (Failed failure)) === yes
    ]

-- GroupApply.md R17; owner ruling 2026-12-08 ~18:45, row G9,
-- and term C's round 4 row A fallback.
-- Exercise overload dispatch through actual settled aggregate sub-queries.
prop_aggregateOverloads :: Property
prop_aggregateOverloads =
  let source = wf [Interval () 2 1 4, Interval () 3 1 4]
      selector :: Int -> Either () Int
      selector = Right
      oneSub = SubReturned (Accepted (wf
        [Interval ((), [2]) (1 :: Word64) 1 4,
         Interval ((), [3]) 1 1 4]))
      manySub = SubReturned (Accepted (wf
        [Interval ((), [2]) (1 :: Word64, 1 :: Word64) 1 4,
         Interval ((), [3]) (1, 1) 1 4]))
      oneExists predicate = predicate oneSub
      manyExists predicate = predicate manySub
      manyCall = Aggregate.Many
        (Aggregate.MorePositions countPosition (Aggregate.LastPosition countPosition))
        Right
      oneMerger key value =
        if key == 2 then Left () else Right (toInteger value)
      manyMerger key (left, right) =
        if key == 2 then Left () else Right (toInteger left + toInteger right)
      onePermits = groupAggregatePermitted oneExists settings selector aggregateReadings
        Aggregate.SnapshotAggregate (Aggregate.One countPosition) oneMerger source
      manyPermits = groupAggregatePermitted manyExists settings selector aggregateReadings
        Aggregate.SnapshotAggregate manyCall manyMerger source
  in conjoin
    [ onePermits (returned [Interval () 1 1 4]) === yes
    , onePermits (returned []) === no
    , onePermits (returned [Interval () 999 10 12]) === no
    , manyPermits (returned [Interval () 999 10 12]) === yes
    , groupAggregatePermitted manyExists settings selector aggregateReadings
        Aggregate.SnapshotAggregate manyCall
        (\_ (left, right) -> Right (toInteger left + toInteger right) :: Either () Integer)
        source (returned [Interval () 2 1 4, Interval () 2 1 4]) === yes
    , groupAggregatePermitted manyExists settings selector aggregateReadings
        Aggregate.SnapshotAggregate manyCall
        (\_ (left, right) -> Right (toInteger left + toInteger right) :: Either () Integer)
        source (returned []) === no
    ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("GroupApply.collisionThrow", prop_collisionThrow)
  , ("GroupApply.nullGroupFailureScope", prop_nullGroupFailureScope)
  , ("GroupApply.nullSource", prop_nullSource)
  , ("GroupApply.nullSubEvent", prop_nullSubEvent)
  , ("GroupApply.nullSubCollision", prop_nullSubCollision)
  , ("GroupApply.eligiblePairs", prop_eligiblePairs)
  , ("GroupApply.singleAggregateMerger", prop_singleAggregateMerger)
  , ("GroupApply.mergerPurityScope", prop_mergerPurityScope)
  , ("GroupApply.aggregateOverloads", prop_aggregateOverloads)
  ]
