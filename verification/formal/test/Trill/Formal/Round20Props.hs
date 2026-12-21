module Trill.Formal.Round20Props (properties) where

import qualified Data.Map.Strict as Map
import Test.QuickCheck (Property, conjoin, (===))
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus(..))
import Trill.Formal.Model
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper: the result function is total, but its declared domain is restricted.
position :: A.Position (Maybe Integer) Integer ()
position = A.Position A.Window (Map.member (Just 1)) (Right . bagSize)

-- helper
paired ::
  ((Integer, Integer) -> Either () Integer) ->
  A.AggregateCall (Maybe Integer) (Integer, Integer) Integer ()
paired = A.Many (A.MorePositions position (A.LastPosition position))

-- helper: the two exceptional fixtures from round 19.
-- Left alone does not establish a reached query-text request under RG40.
mergers :: [(Integer, Integer) -> Either () Integer]
mergers =
  [ \(left, right) ->
      if left == 1 then Left () else Right (left + right)
  , \(left, right) ->
      if left == 1 then Right 0 else Right (left + right)
  ]

-- helper: independently selected permissions for whole observations.
configured :: Bool -> Bool -> A.AggregateReadings Int (Maybe Integer) Integer
configured allowOutside allowMerger = AP.readings
  { A.aggregateCuts = A.AggregateValueChanges
  , A.aggregateNullResult = (== 0)
  , A.aggregateOpen = \issue _ _ ->
      (allowOutside && issue == A.SelectedAggregateOutsideDomain)
        || (allowMerger && issue == A.ThrownOrNullMergerResult)
  }

-- helper
outsideInput :: WellFormed Int (Maybe Integer)
outsideInput = Shared.wf [Interval 1 (Just 2) 1 5]

-- helper: key zero is known and exceptional; key one is outside the domain.
mixedInput :: WellFormed Int (Maybe Integer)
mixedInput = Shared.wf
  [Interval 0 (Just 1) 1 5, Interval 1 (Just 2) 1 5]

-- helper: neither RG5 refusal nor RG40 request is established by these values.
failures :: [A.AggregateObservation Int Integer]
failures =
  [ A.AggregateReturned (Failed AP.other)
  , A.AggregateInterrupted [] AP.other
  , A.AggregateInterrupted [Interval 1 101 1 5] AP.other
  ]

-- helper
permits ::
  A.AggregateReadings Int (Maybe Integer) Integer ->
  ((Integer, Integer) -> Either () Integer) ->
  WellFormed Int (Maybe Integer) ->
  A.AggregateObservation Int Integer -> Bool
permits readings merger =
  A.aggregatePermitted readings A.SnapshotAggregate (paired merger)

-- Aggregate.md R10, R12, A3.
-- Outside-domain position values establish no independent A3 requirement.
-- Removing only filter known restores round 19's rejection when outside
-- permission is yes and merger permission is no, for either exceptional merger.
-- The second fixture also has a known, ordinary key: the exemption is not
-- conditional on there being no known groups. Ordinary mergers are controls.
prop_outsideDomainMerger :: Property
prop_outsideDomainMerger = conjoin
  [ permits (configured allowOutside allowMerger) merger input observation
      === allowOutside
  | merger <- mergers ++ [Right . uncurry (+)]
  , allowOutside <- [no, yes]
  , allowMerger <- [no, yes]
  , (input, events) <-
      [ (outsideInput, [Event 1 101 1 5])
      , ( Shared.wf
            [ Interval 0 (Just 1) 1 5
            , Interval 0 (Just 1) 1 5
            , Interval 1 (Just 2) 1 5
            ]
        , [Event 0 4 1 5, Event 1 101 1 5]
        )
      ]
  , observation <- AP.returned events : failures
  ]

-- Aggregate.md R10, R12, A3; RULINGS.md RG5, RG40, Not decided.
-- Ordinary whole-call failure observations require both applicable readings.
-- With outside permission yes and merger permission no, moving the A3
-- conjunct into only the Accepted arm admits all three negative witnesses.
-- Interval input and OrdinaryLambdas exclude the independent overrides.
prop_mixedFailureReadings :: Property
prop_mixedFailureReadings = conjoin
  [ permits (configured allowOutside allowMerger) merger mixedInput observation
      === (allowOutside && allowMerger)
  | merger <- mergers
  , allowOutside <- [no, yes]
  , allowMerger <- [no, yes]
  , observation <- failures
  ]

-- Aggregate.md A3, R10; RULINGS.md RG5, Scope 1 and 4; RG40, Overrides.
-- Independent named edge refusal and established requested exceptions precede
-- the two open readings. Requested nonempty output retains its own parameter.
prop_failureOverrides :: Property
prop_failureOverrides =
  let named = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
      edgeInput = Shared.wf
        [Start 0 (Just 1) 1, Start 1 (Just 2) 1]
      -- helper
      requested allowPartial = (configured no no)
        { A.aggregateLambdas = const RequestsException
        , A.aggregateOpen = \issue _ _ ->
            allowPartial && issue == A.RequestedExceptionOutput
        }
  in conjoin
    [ conjoin
        [ permits (configured no no) merger edgeInput observation === yes
        | merger <- mergers
        , observation <-
            [ A.AggregateReturned (Failed named)
            , A.AggregateInterrupted [] named
            ]
        ]
    , conjoin
        [ permits (requested allowPartial) merger mixedInput observation
            === expected
        | merger <- mergers
        , allowPartial <- [no, yes]
        , (observation, expected) <-
            [ (A.AggregateReturned (Failed AP.other), yes)
            , (A.AggregateInterrupted [] AP.other, yes)
            , ( A.AggregateInterrupted [Interval 1 101 1 5] AP.other
              , allowPartial
              )
            ]
        ]
    ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round20.outsideDomainMerger", prop_outsideDomainMerger)
  , ("Round20.mixedFailureReadings", prop_mixedFailureReadings)
  , ("Round20.failureOverrides", prop_failureOverrides)
  ]
