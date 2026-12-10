module Trill.Formal.Encoding
  ( FailureIdentity(..), FailureKind(..), ErrorExplanation(..)
  , namesCause, edgeRefusalPermitted
  , Outcome(Accepted, Failed), malformedOutputItems, observeOutput
  , EncodingForm(..), ParityAssessment(..), EncodingVerdict(..)
  , encodingPairPermitted, encodingVerdict
  ) where

import Trill.Formal.Model
import Trill.Formal.Types

-- RULINGS.md RG5, Scope point 3.
-- Identities are equal iff the failure results are semantically equal.
-- An adapter establishes this; literal message equality is not required.
newtype FailureIdentity = FailureIdentity String
  deriving (Eq, Ord, Show)

-- RULINGS.md RG5, additions 1 and 2; Scope points 1 and 2.
data FailureKind = EdgeInputRefusal | OtherFailure
  deriving (Eq, Ord, Show)

-- RULINGS.md RG5, Scope point 4.
-- Both message facts concern this actual input and operator.
-- An adapter supplies their established truth values, not a chosen reading.
data ErrorExplanation = ErrorExplanation
  { failureIdentity :: FailureIdentity
  , failureKind :: FailureKind
  , messageTrueOfInput :: Bool
  , messageExplainsLimitation :: Bool
  }
  deriving (Eq, Ord, Show)

-- RULINGS.md RG5, Scope point 4: both parts of the standing test.
namesCause :: ErrorExplanation -> Bool
namesCause explanation =
  messageTrueOfInput explanation && messageExplainsLimitation explanation

-- RULINGS.md RG5, Scope points 1 and 4.
-- Applied to the edge outcome independently of the interval outcome.
edgeRefusalPermitted :: ErrorExplanation -> Bool
edgeRefusalPermitted explanation =
  failureKind explanation == EdgeInputRefusal && namesCause explanation

-- RULINGS.md RG5, RG6.
-- MalformedOutput is private: observeOutput alone constructs this alternative.
data Outcome key payload
  = Accepted (WellFormed key payload)
  | MalformedOutput [Item key payload]
  | Failed ErrorExplanation
  deriving (Eq, Show)

-- RULINGS.md RG6: inspect a validated malformed classification.
malformedOutputItems :: Outcome key payload -> Maybe [Item key payload]
malformedOutputItems (MalformedOutput items) = Just items
malformedOutputItems _ = Nothing

-- RULINGS.md RG5, RG6; _temporal-model.md MA8.
-- Each possible successful interpretation remains a separate outcome.
observeOutput ::
  (Eq key, Eq payload) =>
  TimeDomain -> Matching payload -> [Item key payload] ->
  [Outcome key payload]
observeOutput domain matching items =
  case interpretations domain matching items of
    [] -> [MalformedOutput items]
    witnesses -> map Accepted witnesses

-- RULINGS.md RG5, Scope point 5.
-- Each reported form belongs to the operator whose outcome pair is supplied.
data EncodingForm = IntervalForm | EdgeForm
  deriving (Eq, Ord, Show)

-- RULINGS.md RG5, Scope points 2, 3 and 5; RG6.
-- NoEncodingParityQuestion is not successful evaluation or error correctness.
data ParityAssessment
  = EncodingParitySatisfied
  | EncodingParityDefect
  | NoEncodingParityQuestion
  deriving (Eq, Ord, Show)

-- RULINGS.md RG5, Scope points 1-5; RG6.
-- apiContractNote records differing named failures, interval identity first.
-- misleadingErrorCandidates records forms with unnamed errors when both fail.
-- These are a note and candidates, NOT classes defined by this register.
-- Each candidate is against the supplied operator and the listed form;
-- any eventual classification belongs to that operator's own class.
data EncodingVerdict = EncodingVerdict
  { parityAssessment :: ParityAssessment
  , permittedEdgeRefusal :: Bool
  , apiContractNote :: Maybe (FailureIdentity, FailureIdentity)
  , misleadingErrorCandidates :: [EncodingForm]
  }
  deriving (Eq, Ord, Show)

-- RULINGS.md RG5, Scope points 1-5; RG6.
-- Arguments: interval outcome, then edge outcome, for the same logical input.
-- Both Failed means neither form delivered output. A partial-output failure
-- requires a richer observation contract and must not be labelled Failed.
-- A malformed output still fails RG6, even alongside a permitted refusal.
encodingVerdict ::
  (Ord key, Ord payload) =>
  Outcome key payload -> Outcome key payload -> EncodingVerdict
encodingVerdict reference candidate =
  EncodingVerdict assessment refusal note misleading
  where
    -- RULINGS.md RG5, Scope point 1: independent permission.
    refusal =
      case candidate of
        Failed explanation -> edgeRefusalPermitted explanation
        _ -> False
    -- RULINGS.md RG5, Scope points 2, 3 and 5; RG6.
    assessment =
      case (reference, candidate) of
        (Failed _, Failed _) -> NoEncodingParityQuestion
        (Accepted left, Accepted right)
          | snapshotEquivalent left right -> EncodingParitySatisfied
        (Accepted _, Failed _)
          | refusal -> EncodingParitySatisfied
        _ -> EncodingParityDefect
    -- RULINGS.md RG5, Scope points 3 and 4.
    note =
      case (reference, candidate) of
        (Failed left, Failed right)
          | namesCause left
              && namesCause right
              && failureIdentity left /= failureIdentity right ->
              Just (failureIdentity left, failureIdentity right)
        _ -> Nothing
    -- RULINGS.md RG5, Scope points 4 and 5.
    misleading =
      case (reference, candidate) of
        (Failed left, Failed right) ->
          [form | (form, explanation) <- [(IntervalForm, left), (EdgeForm, right)]
                , not (namesCause explanation)]
        _ -> []

-- _temporal-model.md M27; RULINGS.md RG5, Scope points 1-5; RG6, RG8.
-- Compatibility predicate: True means no ENCODING-PARITY defect.
-- For both failures this means no parity question, not that either error is
-- correct. Use encodingVerdict to retain the notes and form-specific candidates.
encodingPairPermitted ::
  (Ord key, Ord payload) =>
  Outcome key payload -> Outcome key payload -> Bool
encodingPairPermitted reference candidate =
  parityAssessment (encodingVerdict reference candidate) /= EncodingParityDefect
