module Trill.Formal.Round10Props where

import Test.QuickCheck
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Lambda
import qualified Trill.Formal.Sum as S
import qualified Trill.Formal.SumProps as SP
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- Sum.md R2, A3 part 2; RG31 item 2, RG32 item 1.
-- Gap evidence must reach the callback; it cannot suspend empty preservation.
prop_capacityGap :: Property
prop_capacityGap =
  let input = Shared.wf
        [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 5 7]
      configured = SP.readings
        {S.sumCapacityExceeded = \_ key time -> key == 0 && 3 <= time && time < 5}
      opened = configured {S.sumOpen = \_ _ _ -> True}
      correct = SP.returned [Event 0 1 1 3, Event 0 2 5 7]
      invented = SP.returned
        [Event 0 1 1 3, Event 0 99 3 5, Event 0 2 5 7]
  in conjoin
    [ S.sumIssues configured input === [S.SumResourceLimit]
    , S.sumPermitted configured input invented === no
    , S.sumPermitted configured input correct === no
    , S.sumPermitted opened input correct === yes
    , S.sumPermitted opened input invented === no
    , S.sumPermitted opened input (S.SumReturned (Failed SP.other)) === yes
    ]

-- Sum.md A3 part 2; RG31 item 2, RG32 item 1.
-- Removing full-time checking admits 99 at unmarked times 2 through 4.
-- The second fixture also requires issue detection away from input endpoints.
prop_capacityTimes :: Property
prop_capacityTimes =
  let huge = 2 ^ (100 :: Int)
      input = Shared.wf [Interval 0 (Just huge) 1 5]
      configured = SP.readings
        { S.sumCapacityExceeded = \_ key time -> key == 0 && time == 1
        , S.sumOpen = \_ _ _ -> True
        }
      interior = configured
        {S.sumCapacityExceeded = \_ key time -> key == 0 && time == 2}
      throughout = configured
        {S.sumCapacityExceeded = \_ key time -> key == 0 && 1 <= time && time < 5}
      candidateOutput = SP.returned [Event 0 99 1 5]
      exact = SP.returned [Event 0 huge 1 5]
  in conjoin
    [ S.sumPermitted configured input candidateOutput === no
    , S.sumPermitted configured input exact === yes
    , S.sumPermitted throughout input candidateOutput === yes
    , S.sumIssues interior input === [S.SumResourceLimit]
    , S.sumPermitted interior input (S.SumReturned (Failed SP.other)) === yes
    , S.sumPermitted interior input candidateOutput === no
    ]

-- Aggregate.md A2, A5; _temporal-model.md MA4.
-- Each negative witness satisfies the other policy and A5's domain check.
prop_outsidePolicies :: Property
prop_outsidePolicies =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      configured = AP.readings {A.aggregateOpen = \_ _ _ -> True}
      outside = AP.returned [Event 0 1 10 20]
      controls = A.AggregateReturned
        (Accepted (Shared.wf [Interval 0 1 10 20, Punctuation 20]))
  in conjoin
    [ A.aggregatePermitted configured A.OutsideAggregateRules
        AP.combined input outside === yes
    , A.aggregatePermitted configured {A.aggregatePhysical = null}
        A.OutsideAggregateRules AP.combined input outside === no
    , A.aggregatePermitted configured A.OutsideAggregateRules
        AP.combined input controls === no
    , A.aggregatePermitted configured {A.aggregateControls = \_ _ -> True}
        A.OutsideAggregateRules AP.combined input controls === yes
    ]

-- RULINGS.md RG39, RG40.
-- Direct classification laws distinguish absence of a ruling, UNSPECIFIED,
-- and the mandatory exception; Bool expectations are expressions.
prop_lambdaDecision :: Property
prop_lambdaDecision = conjoin
  [ lambdaDecision OrdinaryLambdas yes === Nothing
  , lambdaDecision OrdinaryLambdas no === Nothing
  , lambdaDecision MutatesPayload yes === Just yes
  , lambdaDecision MutatesPayload no === Just yes
  , lambdaDecision FailsThroughNullPayload yes === Just yes
  , lambdaDecision FailsThroughNullPayload no === Just yes
  , lambdaDecision RequestsException yes === Just yes
  , lambdaDecision RequestsException no === Just no
  ]

-- RULINGS.md RG39, RG40; Sum.md A8.
-- UNSPECIFIED does not retain an output-shape, callback or well-formedness test.
prop_sumUnspecified :: Property
prop_sumUnspecified =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End (0 :: Int) (99 :: Integer) 1 3]
      observations =
        [ SP.returned [Event 9 99 10 20]
        , SP.returned []
        , S.SumReturned (Failed SP.other)
        , S.SumInterrupted [End 0 99 1 3] SP.other
        ] ++ map S.SumReturned malformed
  in conjoin
    [ S.sumPermitted SP.readings {S.sumLambdas = const status}
        input observation === yes
    | status <- [MutatesPayload, FailsThroughNullPayload]
    , observation <- observations
    ]

-- RULINGS.md RG39, RG40; Aggregate.md A3, A6.
prop_aggregateUnspecified :: Property
prop_aggregateUnspecified =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End (0 :: Int) (99 :: Integer) 1 3]
      observations =
        [ AP.returned [Event 9 99 10 20]
        , AP.returned []
        , A.AggregateReturned (Failed AP.other)
        , A.AggregateInterrupted [End 0 99 1 3] AP.other
        ] ++ map A.AggregateReturned malformed
  in conjoin
    [ A.aggregatePermitted AP.readings {A.aggregateLambdas = const status}
        A.SnapshotAggregate AP.combined input observation === yes
    | status <- [MutatesPayload, FailsThroughNullPayload]
    , observation <- observations
    ]

-- RULINGS.md RG40; Sum.md A8; Aggregate.md A3.
-- Requested failure excludes successful completion independently of open
-- callbacks. Both no-output representations permit the bare exception.
-- RG5's independent refusal is covered separately in Round13Props.
prop_requestedExceptions :: Property
prop_requestedExceptions =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End (0 :: Int) (99 :: Integer) 1 3]
      sumConfigured allow = SP.readings
        { S.sumLambdas = const RequestsException
        , S.sumSelector = S.PureSumSelector (\_ -> Left ())
        , S.sumOpen = \_ _ _ -> allow
        }
      aggregateConfigured allow = AP.readings
        { A.aggregateLambdas = const RequestsException
        , A.aggregateOpen = \_ _ _ -> allow
        }
  in conjoin
    [ conjoin
        [ S.sumPermitted (sumConfigured allow) input
            (S.SumReturned (Failed SP.other)) === yes
        , S.sumPermitted (sumConfigured allow) input
            (S.SumInterrupted [] SP.other) === yes
        , S.sumPermitted (sumConfigured allow) input
            (SP.returned [Event 0 1 1 3]) === no
        , A.aggregatePermitted (aggregateConfigured allow) A.OpenMergerBehavior
            AP.combined input (A.AggregateReturned (Failed AP.other)) === yes
        , A.aggregatePermitted (aggregateConfigured allow) A.OpenMergerBehavior
            AP.combined input (A.AggregateInterrupted [] AP.other) === yes
        , A.aggregatePermitted (aggregateConfigured allow) A.OpenMergerBehavior
            AP.combined input (AP.returned [Event 0 101 1 3]) === no
        , conjoin
            [ conjoin
                [ S.sumPermitted (sumConfigured allow) input
                    (S.SumReturned candidate) === no
                , A.aggregatePermitted (aggregateConfigured allow)
                    A.OpenMergerBehavior AP.combined input
                    (A.AggregateReturned candidate) === no
                ]
            | candidate <- malformed
            ]
        ]
    | allow <- [no, yes]
    ]

-- RULINGS.md RG40, "Not decided": null presence alone is not a null-read failure,
-- and a query containing checked arithmetic need not fail on every input.
prop_lambdaEvidenceScope :: Property
prop_lambdaEvidenceScope =
  let nullInput = Shared.wf [Interval 0 Nothing 1 3]
      ordinaryInput = Shared.wf [Interval 0 (Just 1) 1 3]
      sumConfigured = SP.readings
        { S.sumLambdas = \whole ->
            if whole == ordinaryInput then RequestsException else OrdinaryLambdas
        }
      aggregateConfigured = AP.readings
        { A.aggregateLambdas = \whole ->
            if whole == ordinaryInput then RequestsException else OrdinaryLambdas
        }
  in conjoin
    [ S.sumPermitted sumConfigured nullInput (SP.returned [Event 0 0 1 3]) === yes
    , S.sumPermitted sumConfigured nullInput (S.SumReturned (Failed SP.other)) === no
    , S.sumPermitted sumConfigured ordinaryInput
        (S.SumReturned (Failed SP.other)) === yes
    , A.aggregatePermitted aggregateConfigured A.SnapshotAggregate
        (A.One AP.sumPosition) nullInput (AP.returned [Event 0 0 1 3]) === yes
    , A.aggregatePermitted aggregateConfigured A.SnapshotAggregate
        (A.One AP.sumPosition) nullInput (A.AggregateReturned (Failed AP.other)) === no
    , A.aggregatePermitted aggregateConfigured A.SnapshotAggregate
        (A.One AP.sumPosition) ordinaryInput
        (A.AggregateReturned (Failed AP.other)) === yes
    ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Round10.capacityGap", prop_capacityGap)
  , ("Round10.capacityTimes", prop_capacityTimes)
  , ("Round10.outsidePolicies", prop_outsidePolicies)
  , ("Round10.lambdaDecision", prop_lambdaDecision)
  , ("Round10.sumUnspecified", prop_sumUnspecified)
  , ("Round10.aggregateUnspecified", prop_aggregateUnspecified)
  , ("Round10.requestedExceptions", prop_requestedExceptions)
  , ("Round10.lambdaEvidenceScope", prop_lambdaEvidenceScope)
  ]
