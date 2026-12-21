module Trill.Formal.WhereSelectLambdaProps (properties) where

import Data.Either (isLeft)
import Test.QuickCheck hiding (output)
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Encoding
import Trill.Formal.Lambda
import Trill.Formal.Model
import qualified Trill.Formal.Select as S
import qualified Trill.Formal.SelectProps as SP
import Trill.Formal.Types
import qualified Trill.Formal.Where as W
import qualified Trill.Formal.WhereProps as WP

-- helper: named Boolean values keep law expressions mutation-compatible.
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper
bits :: [Bool]
bits = [no, yes]

-- helper: all unrestricted normalized cases and overlapping raw facts.
unrestrictedStatuses :: [LambdaStatus]
unrestrictedStatuses =
  [MutatesPayload, FailsThroughNullPayload]
    ++ [LambdaFacts yes n r | n <- bits, r <- bits]
    ++ [LambdaFacts no yes r | r <- bits]

-- helper
requestedStatuses :: [LambdaStatus]
requestedStatuses = [RequestsException, LambdaFacts no no yes]

-- helper
wf :: [Item Int Int] -> WellFormed Int Int
wf = WP.wf WP.domain

-- helper
input :: WellFormed Int Int
input = wf [Punctuation 1, Interval 0 2 1 5]

-- helper
edgeInput :: WellFormed Int Int
edgeInput = wf [Start 0 2 1, End 0 2 1 5]

-- helper: RG40 imposes neither an exception identity nor RG5 message facts.
problem :: ErrorExplanation
problem = ErrorExplanation (FailureIdentity "requested failure")
  OtherFailure no no

-- helper
refusal :: ErrorExplanation
refusal = ErrorExplanation (FailureIdentity "edge limitation")
  EdgeInputRefusal yes yes

-- helper
accepted :: [Outcome Int Int]
accepted =
  [ Accepted input, Accepted (wf []), Accepted (wf [Interval 9 99 0 7])
  , Accepted (WP.wf (TimeDomain 64) [Interval 0 2 1 5])
  ]

-- helper
outcomes :: [Outcome Int Int]
outcomes = accepted ++ [Failed problem, Failed refusal]
  ++ observeOutput WP.domain NoSuppliedComparer [End 0 2 1 5]

-- helper: partial output deliberately includes an orphan end.
partials :: [[Item Int Int]]
partials = [[], [Interval 9 99 0 7], [End 0 2 1 5]]

-- helper
whereObservations :: [W.WhereObservation Int Int]
whereObservations = map W.WhereReturned outcomes
  ++ [W.WhereInterrupted rows explanation |
        rows <- partials, explanation <- [problem, refusal]]

-- helper
selectObservations :: [S.SelectObservation Int Int]
selectObservations = map S.SelectReturned outcomes
  ++ [S.SelectInterrupted rows explanation |
        rows <- partials, explanation <- [problem, refusal]]

-- helper
wRead :: LambdaStatus -> Bool -> Bool -> W.WhereReadings Int Int ()
wRead status exceptional partial = WP.quiet
  { W.whereLambdas = const status
  , W.whereExceptional = \_ _ _ -> exceptional
  , W.whereImpureEdges = \_ _ _ -> exceptional
  , W.wherePartial = const partial
  }

-- helper
sRead :: LambdaStatus -> Bool -> Bool -> S.SelectReadings Int Int Int ()
sRead status exceptional partial = SP.quiet
  { S.selectLambdas = const status
  , S.selectExceptional = \_ _ _ -> exceptional
  , S.selectPartial = const partial
  }

-- helper: check the operator and its LINQ spelling together.
wVerdicts ::
  W.WhereReadings Int Int () -> W.Predicate Int () ->
  WellFormed Int Int -> [Either () Bool] -> W.WhereObservation Int Int ->
  [Bool]
wVerdicts readings expression stream answers observation =
  [ operator readings expression stream answers observation
  | operator <- [W.wherePermitted, W.linqWherePermitted]
  ]

-- helper: check the operator and its LINQ spelling together.
sVerdicts ::
  S.SelectReadings Int Int Int () -> S.Selector Int Int () ->
  WellFormed Int Int -> [Either () Int] -> S.SelectObservation Int Int ->
  [Maybe Bool]
sVerdicts readings expression stream answers observation =
  [ operator readings expression stream answers observation
  | operator <- [S.selectPermitted, S.linqSelectPermitted]
  ]

-- RULINGS.md RG40; Where.md A3: a reading cannot replace required failure.
prop_whereRequestedAccepted :: Property
prop_whereRequestedAccepted = conjoin
  [ wVerdicts (wRead status exceptional partial)
      (W.PurePredicate (const (Left ()))) input [Left ()]
      (W.WhereReturned output) === replicate 2 no
  | status <- requestedStatuses, exceptional <- bits, partial <- bits
  , output <- accepted
  ]

-- RULINGS.md RG40; Select.md A5: a reading cannot replace required failure.
prop_selectRequestedAccepted :: Property
prop_selectRequestedAccepted = conjoin
  [ sVerdicts (sRead status exceptional partial)
      (S.PayloadSelector (const (Left ()))) input [Left ()]
      (S.SelectReturned output) === replicate 2 (Just no)
  | status <- requestedStatuses, exceptional <- bits, partial <- bits
  , output <- accepted
  ]

-- RULINGS.md RG39, RG40; Where.md A2, A3.
-- UNSPECIFIED precedes answer checks and both open relations.
prop_whereUnspecified :: Property
prop_whereUnspecified = conjoin
  [ wVerdicts (wRead status exceptional partial)
      expression stream answers observation
      === replicate 2 yes
  | status <- unrestrictedStatuses, exceptional <- bits, partial <- bits
  , stream <- [input, edgeInput]
  , expression <-
      [W.PurePredicate (const (Left ())), W.ImpurePredicate (\_ _ -> yes)]
  , answers <- [[], [Left ()], [Right yes, Right no]]
  , observation <- whereObservations
  ]

-- RULINGS.md RG39, RG40; Select.md A4, A5.
-- Includes null/request overlap, invalid witnesses and all outcome forms.
prop_selectUnspecified :: Property
prop_selectUnspecified = conjoin
  [ sVerdicts (sRead status exceptional partial)
      (S.PayloadSelector (const (Left ()))) input answers observation
      === replicate 2 (Just yes)
  | status <- unrestrictedStatuses, exceptional <- bits, partial <- bits
  , answers <- [[], [Left ()], [Right 7, Right 8]]
  , observation <- selectObservations
  ]

-- RULINGS.md RG40, RG47; Where.md A3.
-- Isolates failure classification, empty interruption and partial permission.
prop_whereRequestedFailures :: Property
prop_whereRequestedFailures = conjoin
  [ wVerdicts (wRead status exceptional partial)
      (W.PurePredicate (const (Left ()))) input answers observation
      === replicate 2 expected
  | status <- requestedStatuses, exceptional <- bits, partial <- bits
  , answers <- [[], [Left ()], [Right yes]]
  , (observation, expected) <-
      [(W.WhereReturned (Failed problem), yes),
       (W.WhereReturned (Failed refusal), no),
       (W.WhereInterrupted [] problem, yes),
       (W.WhereInterrupted [] refusal, no)]
      ++ [(W.WhereInterrupted rows problem, partial) |
            rows <- drop 1 partials]
      ++ [(W.WhereInterrupted rows refusal, no) | rows <- drop 1 partials]
  ]

-- RULINGS.md RG40, RG47; Select.md A5.
-- Partial permission cannot admit a non-lambda failure.
prop_selectRequestedFailures :: Property
prop_selectRequestedFailures = conjoin
  [ sVerdicts (sRead status exceptional partial)
      (S.PayloadSelector (const (Left ()))) input answers observation
      === replicate 2 (Just expected)
  | status <- requestedStatuses, exceptional <- bits, partial <- bits
  , answers <- [[], [Left ()], [Right 7]]
  , (observation, expected) <-
      [(S.SelectReturned (Failed problem), yes),
       (S.SelectReturned (Failed refusal), no),
       (S.SelectInterrupted [] problem, yes),
       (S.SelectInterrupted [] refusal, no)]
      ++ [(S.SelectInterrupted rows problem, partial) |
            rows <- drop 1 partials]
      ++ [(S.SelectInterrupted rows refusal, no) | rows <- drop 1 partials]
  ]

-- RULINGS.md RG5, RG40: the existing independent refusal precedes RG40.
prop_whereRefusalFirst :: Property
prop_whereRefusalFirst = conjoin
  [ wVerdicts (wRead RequestsException no no)
      (W.PurePredicate (const (Left ()))) stream [] observation
      === replicate 2 expected
  | (stream, observation, expected) <-
      [(edgeInput, W.WhereReturned (Failed refusal), yes),
       (input, W.WhereReturned (Failed refusal), no),
       (edgeInput, W.WhereInterrupted [] refusal, no),
       (edgeInput, W.WhereReturned
          (Failed (refusal { messageTrueOfInput = no })), no),
       (edgeInput, W.WhereReturned
          (Failed (refusal { messageExplainsLimitation = no })), no)]
  ]

-- Select.md R1-R5 (S1); owner's interval scope; RULINGS.md RG39, RG40.
prop_selectScopeFirst :: Property
prop_selectScopeFirst = conjoin
  [ sVerdicts (sRead status yes yes)
      (S.PayloadSelector (const (Left ()))) stream [] observation
      === replicate 2 Nothing
  | status <- OrdinaryLambdas : requestedStatuses ++ unrestrictedStatuses
  , stream <- [edgeInput, wf [Start 0 2 1]]
  , observation <- selectObservations
  ]

-- helper: copy of the settled Where top level over live helpers.
-- Specialized only in its types; helper changes also change this baseline.
-- Where.md R1-R7, A1-A3; RULINGS.md RG5, RG6.
legacyWhere ::
  W.WhereReadings Int Int () -> W.Predicate Int () ->
  WellFormed Int Int -> [Either () Bool] -> W.WhereObservation Int Int -> Bool
legacyWhere readings expression stream answers observation =
  if W.whereRefusal stream observation then yes else
    length answers == length payloads
      && W.predicateAnswers expression payloads answers
      && if any (W.whereNullPayload readings) payloads || any isLeft answers
           then W.whereExceptional readings stream answers observation
           else case expression of
             W.ImpurePredicate _ ->
               any (\disagrees ->
                 if disagrees
                   then W.whereImpureObservation readings stream decisions observation
                   else W.whereNormal readings expression stream decisions observation)
                 (W.whereEdgeCases (W.whereInputMatching readings) stream decisions)
             _ -> W.whereNormal readings expression stream decisions observation
  where
    -- helper
    payloads = W.wherePayloads (physicalItems stream)
    -- helper
    decisions = [answer | Right answer <- answers]

-- helper: copy of the settled Select top level over live helpers.
-- Specialized only in its types; helper changes also change this baseline.
-- Select.md R1-R5, R8, R12, A2, A4, A5; owner's interval scope.
legacySelect ::
  S.SelectReadings Int Int Int () -> S.Selector Int Int () ->
  WellFormed Int Int -> [Either () Int] -> S.SelectObservation Int Int ->
  Maybe Bool
legacySelect readings expression stream answers observation =
  if not (S.intervalSelectInput items) then Nothing else Just $
    length answers == length payloads
      && S.selectorAnswers expression payloads answers
      && if exceptional
           then S.selectExceptional readings stream answers observation
           else case observation of
             S.SelectReturned (Accepted output) ->
               domainOf output == domainOf stream
                 && filter isData (physicalItems output) == S.selectRows items answers
                 && S.selectControlsPermitted
                      (domainOf stream) (S.selectPunctuations readings)
                      (S.selectControls items) (S.selectControls (physicalItems output))
             _ -> no
  where
    -- helper
    items = physicalItems stream
    -- helper
    payloads = S.selectPayloads items
    -- helper
    exceptional = any (S.selectNullInput readings) payloads
      || any isLeft answers
      || any (S.selectNullResult readings) [result | Right result <- answers]

-- Where.md R1-R7, A1-A3; RULINGS.md RG5, RG39, RG40.
-- Both deferred statuses preserve the settled decision, including refusals.
-- Enumerate independent impure-answer, A2 and A3 permissions.
prop_whereOrdinary :: Bool -> Bool -> Property
prop_whereOrdinary partial nullInput =
  forAll Core.genStream $ \generated ->
    conjoin
      [ wVerdicts readings expression stream answers observation
          === replicate 2
                (legacyWhere readings expression stream answers observation)
      | status <- [OrdinaryLambdas, LambdaFacts no no no]
      , answersPermitted <- bits, impureEdges <- bits, exceptional <- bits
      , let readings = (wRead status exceptional partial)
              { W.whereImpureEdges = \_ _ _ -> impureEdges
              , W.whereNullPayload = const nullInput
              }
      , stream <- [generated, input, edgeInput]
      , let payloads = W.wherePayloads (physicalItems stream)
      , expression <-
          [W.PurePredicate (Right . even), W.PurePredicate (const (Left ())),
           W.ImpurePredicate (\_ _ -> answersPermitted)]
      , answers <- [[], map (Right . even) payloads,
                    map (const (Left ())) payloads,
                    take (length payloads) (cycle [Right yes, Right no])]
      , observation <- W.WhereReturned (Accepted stream) : whereObservations
      ]

-- Select.md R1-R5, R8, R12, A2, A4, A5; RULINGS.md RG39, RG40.
-- Both deferred statuses preserve the settled decision and edge-input Nothing.
prop_selectOrdinary :: Bool -> Bool -> Bool -> Bool -> Property
prop_selectOrdinary exceptional partial nullInput nullResult =
  forAll Core.genStream $ \generated ->
    conjoin
      [ sVerdicts readings expression stream answers observation
          === replicate 2
                (legacySelect readings expression stream answers observation)
      | status <- [OrdinaryLambdas, LambdaFacts no no no]
      , let readings = (sRead status exceptional partial)
              { S.selectNullInput = const nullInput
              , S.selectNullResult = const nullResult
              }
      , stream <- [generated, input, edgeInput]
      , let payloads = S.selectPayloads (physicalItems stream)
      , expression <-
          [S.PayloadSelector (Right . (+ 1)), S.PayloadSelector (const (Left ())),
           S.ImpureSelector (\_ _ -> exceptional)]
      , answers <- [[], map (Right . (+ 1)) payloads,
                    map (const (Left ())) payloads,
                    take (length payloads) (cycle [Right 7, Right 8])]
      , observation <- S.SelectReturned (Accepted stream) : selectObservations
      ]

-- helper: registration of every new law.
properties :: [(String, Property)]
properties =
  [ ("Where RG40 rejects Accepted", prop_whereRequestedAccepted)
  , ("Select RG40 rejects Accepted", prop_selectRequestedAccepted)
  , ("Where RG39/RG40 unrestricted outcomes", prop_whereUnspecified)
  , ("Select RG39/RG40 unrestricted outcomes", prop_selectUnspecified)
  , ("Where requested failure and partial guards", prop_whereRequestedFailures)
  , ("Select requested failure and partial guards", prop_selectRequestedFailures)
  , ("Where independent refusal remains first", prop_whereRefusalFirst)
  , ("Select scope remains first", prop_selectScopeFirst)
  , ("Where ordinary verdicts unchanged", property prop_whereOrdinary)
  , ("Select ordinary verdicts unchanged", property prop_selectOrdinary)
  ]
