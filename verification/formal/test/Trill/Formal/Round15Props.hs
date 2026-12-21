module Trill.Formal.Round15Props (properties) where

import Test.QuickCheck (Property, conjoin, (===))
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus(..))
import qualified Trill.Formal.Sum as S
import qualified Trill.Formal.SumProps as SP
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- RULINGS.md RG40; Sum.md A8; Aggregate.md A3.
-- Empty interrupted output and Failed both deliver no output.
-- With a refusing callback, deleting either null-items alternative rejects
-- the required empty interrupted exception. The nonempty negative controls
-- distinguish deleting the partial-output restriction. The wrong-kind
-- controls distinguish deleting the lambda-exception requirement, including
-- on the empty path. Interval input cannot independently permit edge refusal.
prop_requestedFailureObservations :: Property
prop_requestedFailureObservations =
  let input = Shared.wf [Interval 0 (Just 1) 1 5]
      refusal = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
      sumConfigured allow = SP.readings
        { S.sumLambdas = const RequestsException
        , S.sumOpen = \_ _ _ -> allow
        }
      aggregateConfigured allow = AP.readings
        { A.aggregateLambdas = const RequestsException
        , A.aggregateOpen = \_ _ _ -> allow
        }
  in conjoin
    [ conjoin
        [ S.sumPermitted (sumConfigured allow) input
            (S.SumReturned (Failed explanation)) === expected
        , S.sumPermitted (sumConfigured allow) input
            (S.SumInterrupted [] explanation) === expected
        , S.sumPermitted (sumConfigured allow) input
            (S.SumInterrupted [Start 0 99 2] explanation) === (expected && allow)
        , A.aggregatePermitted (aggregateConfigured allow) A.SnapshotAggregate
            AP.combined input
            (A.AggregateReturned (Failed explanation)) === expected
        , A.aggregatePermitted (aggregateConfigured allow) A.SnapshotAggregate
            AP.combined input
            (A.AggregateInterrupted [] explanation) === expected
        , A.aggregatePermitted (aggregateConfigured allow) A.SnapshotAggregate
            AP.combined input
            (A.AggregateInterrupted [Start 0 99 2] explanation)
              === (expected && allow)
        ]
    | allow <- [no, yes]
    , (explanation, expected) <- [(SP.other, yes), (refusal, no)]
    ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round15.requestedFailureObservations", prop_requestedFailureObservations)
  ]
