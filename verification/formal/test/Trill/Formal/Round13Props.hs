module Trill.Formal.Round13Props where

import Test.QuickCheck (Property, conjoin, forAll, (===))
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import qualified Trill.Formal.CoreProps as Core
import qualified Trill.Formal.Count as C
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

-- RULINGS.md RG5, addition 1 and Scope points 1, 4; RG40, Overrides.
-- Removing either operator's refusal guard rejects the named edge refusal:
-- RequestsException's lambda-exception classification does not accept it.
-- The negative controls isolate the input and both explanatory requirements.
prop_independentRefusal :: Property
prop_independentRefusal =
  let edgeInput = Shared.wf [Start 0 (Just 1) 1]
      intervalInput = Shared.wf [Interval 0 (Just 1) 1 3]
      named = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
      sumConfigured = SP.readings
        {S.sumLambdas = const RequestsException}
      aggregateConfigured = AP.readings
        {A.aggregateLambdas = const RequestsException}
      cases =
        [ (edgeInput, named, yes)
        , (intervalInput, named, no)
        , (edgeInput, named {messageTrueOfInput = no}, no)
        , (edgeInput, named {messageExplainsLimitation = no}, no)
        ]
  in conjoin
    [ conjoin
        [ S.sumPermitted sumConfigured input
            (S.SumReturned (Failed explanation)) === expected
        , A.aggregatePermitted aggregateConfigured A.SnapshotAggregate
            AP.combined input
            (A.AggregateReturned (Failed explanation)) === expected
        ]
    | (input, explanation, expected) <- cases
    ]

-- Aggregate.md R7, R10, R4, Event form, A1, A2; _temporal-model.md MA4.
-- The late start satisfies every retained constraint. Deleting the
-- all-known guard in eventForm restores R7 unconditionally and rejects it.
-- This takes the reading that an undeclared position domain supplies no
-- evidence for R7's conditional snapshot property.
-- The support-at-5 negative uses value cuts, so its cut constraint is satisfied.
prop_outsideDomainEventForm :: Property
prop_outsideDomainEventForm =
  let input = Shared.wf [Interval 0 (Just 1) 1 5]
      position :: A.Position (Maybe Integer) Integer ()
      position = A.Position A.Window (const no) (Right . bagSize)
      call = A.One position
      configured = AP.readings
        { A.aggregateOpen = \issue _ _ ->
            issue == A.SelectedAggregateOutsideDomain
        }
      late = AP.returned [Event 0 101 2 5]
      controls = A.AggregateReturned
        (Accepted (Shared.wf [Interval 0 101 2 5, Punctuation 5]))
      crossing = Shared.wf
        [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 3 5]
  in conjoin
    [ A.aggregatePermitted configured A.SnapshotAggregate call input late === yes
    , A.aggregatePermitted AP.readings A.SnapshotAggregate call input late === no
    , A.aggregatePermitted configured {A.aggregatePhysical = null}
        A.SnapshotAggregate call input late === no
    , A.aggregatePermitted configured A.SnapshotAggregate call input controls === no
    , A.aggregatePermitted configured {A.aggregateControls = \_ _ -> yes}
        A.SnapshotAggregate call input controls === yes
    , A.aggregatePermitted configured {A.aggregateCuts = A.AggregateValueChanges}
        A.SnapshotAggregate call input
        (AP.returned [Event 0 101 2 6]) === no
    , A.aggregatePermitted configured A.SnapshotAggregate call input
        (AP.returned [Event 1 101 2 5]) === no
    , A.aggregatePermitted configured A.SnapshotAggregate call input
        (AP.returned [Event 0 101 2 5, Event 0 101 2 5]) === no
    , A.aggregatePermitted configured A.SnapshotAggregate call crossing late === no
    , A.aggregatePermitted configured {A.aggregateCuts = A.AggregateValueChanges}
        A.SnapshotAggregate call crossing late === yes
    ]

-- RULINGS.md RG39, RG40, including the addition of 2026-12-06.
-- All overlapping evidence combinations are checked. Mutation dominates
-- a request; an established null read also dominates a reached request.
-- Without either fact, a reached request requires the exception.
-- Each facts guard has a distinguishing witness.
prop_lambdaFacts :: Property
prop_lambdaFacts = conjoin
  [ lambdaDecision (LambdaFacts no no no) isException === Nothing
  | isException <- [no, yes]
  ] .&&. conjoin
  [ lambdaDecision (LambdaFacts yes nullRead requested) isException === Just yes
  | nullRead <- [no, yes]
  , requested <- [no, yes]
  , isException <- [no, yes]
  ] .&&. conjoin
  [ lambdaDecision (LambdaFacts no no yes) isException === Just isException
  | isException <- [no, yes]
  ] .&&. conjoin
  [ lambdaDecision (LambdaFacts no yes requested) isException === Just yes
  | requested <- [no, yes]
  , isException <- [no, yes]
  ]
  where
    -- helper: conjunction without extending the restricted import list.
    (.&&.) :: Property -> Property -> Property
    left .&&. right = conjoin [left, right]

-- RULINGS.md RG39; RG40, Overrides and Not decided.
-- A payload-mutating query is UNSPECIFIED even if it requests a failure.
-- Successful, failed, interrupted and malformed observations remain compatible
-- with refusing callbacks; this compatibility is not a conformance pass.
prop_mutationDominatesRequest :: Property
prop_mutationDominatesRequest =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End (0 :: Int) (99 :: Integer) 1 3]
      sumObservations =
        [ SP.returned [Event 9 99 10 20]
        , SP.returned []
        , S.SumReturned (Failed SP.other)
        , S.SumInterrupted [End 0 99 1 3] SP.other
        ] ++ map S.SumReturned malformed
      aggregateObservations =
        [ AP.returned [Event 9 99 10 20]
        , AP.returned []
        , A.AggregateReturned (Failed AP.other)
        , A.AggregateInterrupted [End 0 99 1 3] AP.other
        ] ++ map A.AggregateReturned malformed
  in conjoin
    [ conjoin
        [ conjoin
            [ S.sumPermitted SP.readings
                {S.sumLambdas = const (LambdaFacts yes nullRead yes)}
                input observation === yes
            | observation <- sumObservations
            ]
        , conjoin
            [ A.aggregatePermitted AP.readings
                {A.aggregateLambdas = const (LambdaFacts yes nullRead yes)}
                A.SnapshotAggregate AP.combined input observation === yes
            | observation <- aggregateObservations
            ]
        ]
    | nullRead <- [no, yes]
    ]

-- Sum.md A8; Aggregate.md A3; RULINGS.md RG40, Not decided.
-- Each chosen list is a fixture reading, not a required partial-output form.
-- Different nonempty lists and malformed partial evidence reach the parameter;
-- empty output permits the bare exception independently of that parameter.
-- Removing either partialAllowed conjunct admits a nonselected nonempty list.
-- Even an accepting callback cannot replace the exception.
prop_requestedPartialOutput :: Property
prop_requestedPartialOutput =
  let input = Shared.wf [Interval 0 (Just 1) 1 5]
      prefixes :: [[Item Int Integer]]
      prefixes =
        [ []
        , [Start 0 99 2]
        , [Start 0 99 2, End 0 99 2 4]
        , [End 0 99 2 4]
        ]
      refusal = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
      sumConfigured chosen = SP.readings
        { S.sumLambdas = const RequestsException
        , S.sumOpen = \issues whole observation ->
            issues == [S.SumRequestedExceptionOutput]
              && whole == input
              && observation == S.SumInterrupted chosen SP.other
        }
      aggregateConfigured chosen = AP.readings
        { A.aggregateLambdas = const RequestsException
        , A.aggregateOpen = \issue whole observation ->
            issue == A.RequestedExceptionOutput
              && whole == input
              && observation == A.AggregateInterrupted chosen AP.other
        }
  in conjoin
    [ conjoin
        [ conjoin
            [ conjoin
                [ S.sumPermitted (sumConfigured chosen) input
                    (S.SumInterrupted items SP.other)
                      === (null items || items == chosen)
                , A.aggregatePermitted (aggregateConfigured chosen)
                    A.SnapshotAggregate AP.combined input
                    (A.AggregateInterrupted items AP.other)
                      === (null items || items == chosen)
                ]
            | items <- prefixes
            ]
        , S.sumPermitted (sumConfigured chosen) input
            (S.SumReturned (Failed SP.other)) === yes
        , A.aggregatePermitted (aggregateConfigured chosen) A.SnapshotAggregate
            AP.combined input (A.AggregateReturned (Failed AP.other)) === yes
        , S.sumPermitted (sumConfigured chosen) {S.sumOpen = \_ _ _ -> yes}
            input (SP.returned [Event 0 1 1 5]) === no
        , A.aggregatePermitted (aggregateConfigured chosen)
            {A.aggregateOpen = \_ _ _ -> yes}
            A.SnapshotAggregate AP.combined input
            (AP.returned [Event 0 101 1 5]) === no
        , S.sumPermitted (sumConfigured chosen) {S.sumOpen = \_ _ _ -> yes}
            input (S.SumInterrupted chosen refusal) === no
        , A.aggregatePermitted (aggregateConfigured chosen)
            {A.aggregateOpen = \_ _ _ -> yes}
            A.SnapshotAggregate AP.combined input
            (A.AggregateInterrupted chosen refusal) === no
        ]
    | chosen <- prefixes
    ]

-- _temporal-model.md M4-M6, C3; RULINGS.md RG6.
-- Count's relation sees only WellFormed presentations. Its edge test equals
-- start-only recognition there, justifying the End mutant's equivalence.
-- No assertion is made about countHasEdges on an orphan-end list.
prop_countEdgeEquivalence :: Property
prop_countEdgeEquivalence =
  forAll Core.genStream $ \generated ->
    conjoin
      [ C.countHasEdges (physicalItems stream)
          === any isStart (physicalItems stream)
      | stream <-
          [ generated
          , Core.canonical []
          , Core.canonical [Event 0 7 1 5]
          , Shared.wf [Start 0 7 1]
          , Shared.wf [Start 0 7 1, End 0 7 1 5]
          , Shared.wf
              [Start 0 7 1, Start 0 7 1, End 0 7 1 5, End 0 7 1 5]
          ]
      ]
  where
    -- helper
    isStart :: Item key payload -> Bool
    isStart (Start _ _ _) = True
    isStart _ = False

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round13.independentRefusal", prop_independentRefusal)
  , ("Round13.outsideDomainEventForm", prop_outsideDomainEventForm)
  , ("Round13.lambdaFacts", prop_lambdaFacts)
  , ("Round13.mutationDominatesRequest", prop_mutationDominatesRequest)
  , ("Round13.requestedPartialOutput", prop_requestedPartialOutput)
  , ("Round13.countEdgeEquivalence", prop_countEdgeEquivalence)
  ]
