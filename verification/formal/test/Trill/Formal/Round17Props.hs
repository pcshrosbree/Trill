module Trill.Formal.Round17Props (properties) where

import qualified Data.Map.Strict as Map
import Test.QuickCheck (Property, conjoin, (===))
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import qualified Trill.Formal.Count as C
import qualified Trill.Formal.CountProps as CP
import Trill.Formal.Encoding
import Trill.Formal.Lambda
import Trill.Formal.Model
import qualified Trill.Formal.Sum as S
import qualified Trill.Formal.SumProps as SP
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper: one declared snapshot domain, with a total result inside it.
position :: A.Position (Maybe Integer) Integer ()
position = A.Position A.Window (Map.member (Just 1)) (Right . bagSize)

-- helper: select only the outside-domain reading, retaining value cuts.
configured :: A.AggregateReadings Int (Maybe Integer) Integer
configured = AP.readings
  { A.aggregateCuts = A.AggregateValueChanges
  , A.aggregateOpen = \issue _ _ ->
      issue == A.SelectedAggregateOutsideDomain
  }

-- helper
mixedInput :: WellFormed Int (Maybe Integer)
mixedInput = Shared.wf
  [Interval 0 (Just 1) 1 5, Interval 1 (Just 2) 1 5]

-- Aggregate.md R7, R10, R12, Event form.
-- The wholly known key still requires its own input endpoint and coverage.
-- Round18's snapshot check also rejects this late-start witness.
-- Round18Props.prop_knownEndpointCuts separately isolates the endpoint guard.
prop_mixedDomainKnownKey :: Property
prop_mixedDomainKnownKey =
  A.aggregatePermitted configured A.SnapshotAggregate (A.One position)
    mixedInput (AP.returned [Event 0 1 2 5, Event 1 101 1 5]) === no

-- Aggregate.md R7, R10, R12, Event form.
-- The outside-domain key does not acquire R7 from a different, known key.
-- The query-wide any mutant or unconditional endpoint enforcement rejects
-- this otherwise permitted output. Both keys remain within input support.
prop_mixedDomainOpenKey :: Property
prop_mixedDomainOpenKey =
  A.aggregatePermitted configured A.SnapshotAggregate (A.One position)
    mixedInput (AP.returned [Event 0 1 1 5, Event 1 101 2 5]) === yes

-- Aggregate.md R1, R7, R10, R12, A1.
-- A key with an outside-domain snapshot has no established whole-key R7
-- premise, but its known snapshots retain exact values and coverage.
-- The new value starts at 4, inside the outside-domain snapshot. Changing
-- all to any inside knownKey rejects it. Input-change cuts independently
-- reject the first output event, which spans the input endpoint at 3.
prop_mixedHistoryDomain :: Property
prop_mixedHistoryDomain =
  let input = Shared.wf
        [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 3 5]
      output = AP.returned [Event 0 1 1 4, Event 0 101 4 5]
  in conjoin
    [ A.aggregatePermitted configured A.SnapshotAggregate (A.One position)
        input output === yes
    , A.aggregatePermitted
        configured {A.aggregateCuts = A.AggregateInputChanges}
        A.SnapshotAggregate (A.One position) input output === no
    ]

-- Aggregate.md R7, R12; Count.md R6.
-- An endpoint belonging only to the outside-domain key cannot justify
-- a late start for the known key. Round18's coverage check also rejects it;
-- Round18Props.prop_knownEndpointCuts isolates endpoint ownership.
prop_endpointBelongsToKey :: Property
prop_endpointBelongsToKey =
  let input = Shared.wf
        [Interval 0 (Just 1) 1 5, Interval 1 (Just 2) 2 5]
  in A.aggregatePermitted configured A.SnapshotAggregate (A.One position)
       input (AP.returned [Event 0 1 2 5, Event 1 101 2 5]) === no

-- RULINGS.md RG5, addition 1 and Scope points 1, 4; RG40, Overrides.
-- Both no-output representations carry the same independent refusal.
-- Positive witnesses fail if any operator's refusal guard or new alternative
-- is deleted. Interval input and each false explanatory fact separately
-- distinguish weakening the corresponding requirement.
-- Ordinary and requested-failure contexts both retain RG5's permission.
prop_emptyRefusalRepresentations :: Property
prop_emptyRefusalRepresentations =
  let edgeInput = Shared.wf [Start 0 (Just 1) 1]
      intervalInput = Shared.wf [Interval 0 (Just 1) 1 3]
      named = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
      cases =
        [ (edgeInput, named, yes)
        , (intervalInput, named, no)
        , (edgeInput, named {messageTrueOfInput = no}, no)
        , (edgeInput, named {messageExplainsLimitation = no}, no)
        ]
      sumConfigured status = SP.readings {S.sumLambdas = const status}
      aggregateConfigured status = AP.readings
        {A.aggregateLambdas = const status}
  in conjoin
    [ conjoin
        [ C.countPermitted CP.readings input
            (C.CountReturned (Failed explanation)) === expected
        , C.countPermitted CP.readings input
            (C.CountInterrupted [] explanation) === expected
        , conjoin
            [ conjoin
                [ S.sumPermitted (sumConfigured status) input
                    (S.SumReturned (Failed explanation)) === expected
                , S.sumPermitted (sumConfigured status) input
                    (S.SumInterrupted [] explanation) === expected
                , A.aggregatePermitted (aggregateConfigured status)
                    A.SnapshotAggregate AP.combined input
                    (A.AggregateReturned (Failed explanation)) === expected
                , A.aggregatePermitted (aggregateConfigured status)
                    A.SnapshotAggregate AP.combined input
                    (A.AggregateInterrupted [] explanation) === expected
                ]
            | status <- [OrdinaryLambdas, RequestsException]
            ]
        ]
    | (input, explanation, expected) <- cases
    ]

-- RULINGS.md RG5, Scope points 1-5; RG40, Overrides.
-- Nonempty delivered evidence is observably different from a bare refusal.
-- Removing null items from any new branch admits its corresponding witness.
-- A delivered punctuation also makes the interrupted list nonempty.
prop_nonemptyRefusalNeedsOwnReading :: Property
prop_nonemptyRefusalNeedsOwnReading =
  let input = Shared.wf [Start 0 (Just 1) 1]
      named = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
  in conjoin
    [ conjoin
        [ C.countPermitted CP.readings input
            (C.CountInterrupted [Start 0 99 2] named) === no
        , C.countPermitted CP.readings input
            (C.CountInterrupted [Punctuation 2] named) === no
        ]
    , conjoin
        [ conjoin
            [ S.sumPermitted SP.readings {S.sumLambdas = const status}
                input (S.SumInterrupted items named) === no
            , A.aggregatePermitted
                AP.readings {A.aggregateLambdas = const status}
                A.SnapshotAggregate AP.combined input
                (A.AggregateInterrupted items named) === no
            ]
        | status <- [OrdinaryLambdas, RequestsException]
        , items <- [[Start 0 99 2], [Punctuation 2]]
        ]
    ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round17.mixedDomainKnownKey", prop_mixedDomainKnownKey)
  , ("Round17.mixedDomainOpenKey", prop_mixedDomainOpenKey)
  , ("Round17.mixedHistoryDomain", prop_mixedHistoryDomain)
  , ("Round17.endpointBelongsToKey", prop_endpointBelongsToKey)
  , ("Round17.emptyRefusalRepresentations", prop_emptyRefusalRepresentations)
  , ("Round17.nonemptyRefusalNeedsOwnReading",
      prop_nonemptyRefusalNeedsOwnReading)
  ]
