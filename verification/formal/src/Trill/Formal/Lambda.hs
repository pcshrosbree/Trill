module Trill.Formal.Lambda where

import Trill.Formal.Encoding

-- RULINGS.md RG39, RG40, including the addition of 2026-12-06.
-- Established query/input facts, not selectable readings.
-- The four named cases are normalized classifications.
-- RequestsException means evaluation reaches a failure requested by the text;
-- it excludes payload mutation and an established null read.
-- MutatesPayload includes queries that also request an exception.
-- Fields of LambdaFacts, in declaration order:
-- payload mutation, established null read, reached query-requested failure.
-- Decision precedence is mutation, established null read, then reached request.
-- RG40's addition of 2026-12-06 makes the request/null overlap UNSPECIFIED:
-- the exception is permitted, not required. Both facts must be established;
-- this specifies no evaluation order or evaluation frequency.
-- Other effects remain open under the operator's own ambiguity.
data LambdaStatus
  = OrdinaryLambdas
  | MutatesPayload
  | FailsThroughNullPayload
  | RequestsException
  | LambdaFacts Bool Bool Bool
  deriving (Eq, Show)

-- RULINGS.md RG39, RG40, including the addition of 2026-12-06.
-- RG39 makes a payload-mutating query UNSPECIFIED even if it requests failure.
-- RG40 makes an established null read UNSPECIFIED even if a request is reached.
-- Nothing leaves the operator's ordinary rules in force.
-- An unrestricted result is UNSPECIFIED, not a successful conformance verdict.
-- It backs no DIFF or finding, and execution modes need not agree on it.
lambdaDecision :: LambdaStatus -> Bool -> Maybe Bool
lambdaDecision status isException =
  case status of
    OrdinaryLambdas -> Nothing
    MutatesPayload -> Just unrestricted
    FailsThroughNullPayload -> Just unrestricted
    RequestsException -> Just isException
    LambdaFacts mutation nullRead requested
      | mutation -> Just unrestricted
      | nullRead -> Just unrestricted
      | requested -> Just isException
      | otherwise -> Nothing
  where
    -- helper
    unrestricted = True

-- RULINGS.md RG40; RG5's distinct edge-refusal classification.
-- This classifies a lambda exception, not the independently permitted RG5
-- refusal. Operators test that refusal first. No exception type is imposed;
-- nonempty interrupted-output readings remain operator-relation parameters.
lambdaException :: ErrorExplanation -> Bool
lambdaException explanation = failureKind explanation == OtherFailure
