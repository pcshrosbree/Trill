module Trill.Formal.Round16Props (properties) where

import Test.QuickCheck (Property, conjoin, (===))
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

-- RULINGS.md RG40, addition of 2026-12-06.
-- The nonexception overlap witness fails under the old request-first order
-- and if the null-read guard alone is deleted. The exception stays permitted.
-- The request-only negative control excludes unconditional permission.
prop_nullReadPrecedence :: Property
prop_nullReadPrecedence = conjoin
  [ lambdaDecision (LambdaFacts no yes yes) no === Just yes
  , lambdaDecision (LambdaFacts no yes yes) yes === Just yes
  , lambdaDecision (LambdaFacts no no yes) no === Just no
  , lambdaDecision (LambdaFacts no no yes) yes === Just yes
  ]

-- Sum.md A8; Aggregate.md A3; RULINGS.md RG40, addition of 2026-12-06.
-- Facts are supplied query/input evidence, not inferred from these payloads.
-- Both operators must propagate unrestricted permission for the overlap,
-- including success, malformed output and nonempty interrupted output despite
-- refusing callbacks. This compatibility is not a conformance verdict.
-- With no null read, the same reached request retains its exception requirement
-- and partial-output restriction. Interval input excludes independent RG5 refusal.
-- Deleting the null-read guard alone rejects the overlap's success witnesses;
-- bypassing lambdaDecision in either operator also rejects those witnesses.
prop_operatorNullReadPrecedence :: Property
prop_operatorNullReadPrecedence =
  let input = Shared.wf [Interval 0 (Just 1) 1 3]
      refusal = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End (0 :: Int) (99 :: Integer) 1 3]
      observations =
        [ ( SP.returned [Event 9 99 10 20]
          , AP.returned [Event 9 99 10 20]
          , no
          )
        , (SP.returned [], AP.returned [], no)
        , ( S.SumReturned (Failed SP.other)
          , A.AggregateReturned (Failed AP.other)
          , yes
          )
        , ( S.SumInterrupted [] SP.other
          , A.AggregateInterrupted [] AP.other
          , yes
          )
        , ( S.SumInterrupted [End 0 99 1 3] SP.other
          , A.AggregateInterrupted [End 0 99 1 3] AP.other
          , no
          )
        , ( S.SumReturned (Failed refusal)
          , A.AggregateReturned (Failed refusal)
          , no
          )
        , ( S.SumInterrupted [] refusal
          , A.AggregateInterrupted [] refusal
          , no
          )
        ] ++
        [ (S.SumReturned candidate, A.AggregateReturned candidate, no)
        | candidate <- malformed
        ]
      sumConfigured nullRead = SP.readings
        { S.sumLambdas = const (LambdaFacts no nullRead yes)
        , S.sumOpen = \_ _ _ -> no
        }
      aggregateConfigured nullRead = AP.readings
        { A.aggregateLambdas = const (LambdaFacts no nullRead yes)
        , A.aggregateOpen = \_ _ _ -> no
        }
  in conjoin
    [ conjoin
        [ S.sumPermitted (sumConfigured nullRead) input sumObservation
            === (nullRead || requestOnly)
        , A.aggregatePermitted (aggregateConfigured nullRead)
            A.SnapshotAggregate AP.combined input aggregateObservation
            === (nullRead || requestOnly)
        ]
    | nullRead <- [no, yes]
    , (sumObservation, aggregateObservation, requestOnly) <- observations
    ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round16.nullReadPrecedence", prop_nullReadPrecedence)
  , ("Round16.operatorNullReadPrecedence", prop_operatorNullReadPrecedence)
  ]
