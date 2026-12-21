module Trill.Formal.Select where

import Data.Either (isLeft)
import qualified Data.Map.Strict as Map
import Trill.Formal.Contracts (punctuationsPermitted)
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus, lambdaDecision, lambdaException)
import Trill.Formal.Model
import Trill.Formal.Progress (prefixFrontier)
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- Select.md R2, R5 (S1), A2, A5.
-- Impure answers are observable results, not internal invocation traces.
data Selector payload result fault
  = PayloadSelector (payload -> Either fault result)
  | ImpureSelector ([payload] -> [Either fault result] -> Bool)

-- Select.md A5; RULINGS.md RG6.
-- Partial physical output is retained without inventing logical meaning.
data SelectObservation key result
  = SelectReturned (Outcome key result)
  | SelectInterrupted [Item key result] ErrorExplanation
  deriving (Eq, Show)

-- Select.md A4.
data SelectPunctuations
  = ForwardSelectPunctuations
  | OtherSelectPunctuations ([Time] -> [Time] -> Bool)

-- Select.md A4, A5; RULINGS.md RG39, RG40.
-- Null classifiers belong to the meanings of the respective payload types.
-- A5 retains only cases RG39 and RG40 leave undecided.
data SelectReadings key payload result fault = SelectReadings
  { selectNullInput :: payload -> Bool
  , selectNullResult :: result -> Bool
  , selectExceptional ::
      WellFormed key payload ->
      [Either fault result] ->
      SelectObservation key result -> Bool
  , selectPunctuations :: SelectPunctuations
  -- RULINGS.md RG39, RG40: established facts about this query and input.
  , selectLambdas :: WellFormed key payload -> LambdaStatus
  -- Select.md A5; RULINGS.md RG40, Not decided.
  -- Delivery before an error is not decided.
  -- Read only under a reached requested failure (RG40); when lambdaDecision
  -- defers, Select.md A5 stays as settled.
  , selectPartial :: SelectObservation key result -> Bool
  }

-- Select.md R1-R4, R12 (S1); owner's interval-input scope.
intervalSelectInput :: [Item key payload] -> Bool
intervalSelectInput = all admitted
  where
    -- helper
    admitted (Interval _ _ _ _) = True
    admitted (Punctuation _) = True
    admitted _ = False

-- helper
selectPayloads :: [Item key payload] -> [payload]
selectPayloads items =
  [payload | item <- items, Just payload <- [itemPayload item]]

-- helper
selectControls :: [Item key payload] -> [Time]
selectControls items = [time | Punctuation time <- items]

-- Select.md R2, R5 (S1), A2, A5.
selectorAnswers ::
  (Eq result, Eq fault) =>
  Selector payload result fault -> [payload] -> [Either fault result] -> Bool
selectorAnswers expression payloads answers =
  case expression of
    PayloadSelector selector -> answers == map selector payloads
    ImpureSelector permitted -> permitted payloads answers

-- Select.md R1-R4, R12; Event form (S1).
-- Enclosing guards establish intervals, successful answers and equal lengths.
selectRows ::
  [Item key payload] -> [Either fault result] -> [Item key result]
selectRows items answers =
  [ Interval key result start end
  | (Interval key _ start end, Right result) <-
      zip (filter isData items) answers
  ]

-- Select.md R8 (S1); _temporal-model.md M7, M11, C2; RULINGS.md RG1.
selectSnapshot ::
  (Ord key, Ord result) =>
  (payload -> result) -> Bag (key, payload) -> Bag (key, result)
selectSnapshot selector snapshot =
  normalizeBag $
    Map.fromListWith (+)
      [ ((key, selector payload), multiplicity)
      | ((key, payload), multiplicity) <- Map.toList (normalizeBag snapshot)
      ]

-- Select.md A4; _temporal-model.md MA4; RULINGS.md RG23.
selectControlsPermitted ::
  TimeDomain -> SelectPunctuations -> [Time] -> [Time] -> Bool
selectControlsPermitted domain reading supplied candidate =
  punctuationsPermitted domain policy [supplied] candidate
  where
    -- Select.md A4.
    policy _ output =
      case reading of
        ForwardSelectPunctuations -> output == supplied
        OtherSelectPunctuations permitted -> permitted supplied output

-- Select.md A5; RULINGS.md RG40, Not decided.
-- A bare lambda exception needs no partial-output reading.
-- Delivery before an error is open; nonempty partial output uses the relation.
selectException ::
  (SelectObservation key result -> Bool) ->
  SelectObservation key result -> Bool
selectException partial observation =
  case observation of
    SelectReturned (Failed explanation) -> lambdaException explanation
    SelectInterrupted items explanation ->
      lambdaException explanation && (null items || partial observation)
    _ -> False

-- Select.md R1-R5, R8, R12 (S1), A2, A4, A5;
-- RULINGS.md RG1, RG6, RG39, RG40.
-- Owner's scope: Nothing means edge input is outside this formal slice.
-- It says nothing about permission or refusal for that input.
-- Within scope, RG39 and RG40 precede answer witnesses and operator rules.
-- When they defer, every existing condition remains in force.
-- One interval row is one logical event, so A2(a) and A2(b) coincide.
selectPermitted ::
  (Eq key, Eq payload, Eq result, Eq fault) =>
  SelectReadings key payload result fault ->
  Selector payload result fault ->
  WellFormed key payload -> [Either fault result] ->
  SelectObservation key result -> Maybe Bool
selectPermitted readings expression input answers observation
  | not (intervalSelectInput items) = Nothing
  | Just allowed <- lambdaDecision (selectLambdas readings input)
      (selectException (selectPartial readings) observation) = Just allowed
  | otherwise = Just $
      length answers == length payloads
        && selectorAnswers expression payloads answers
        && if exceptional
             then selectExceptional readings input answers observation
             else normal
  where
    -- helper
    items = physicalItems input
    -- helper
    payloads = selectPayloads items
    -- Select.md A5.
    exceptional =
      any (selectNullInput readings) payloads
        || any isLeft answers
        || any (selectNullResult readings) [result | Right result <- answers]
    -- Select.md R1-R4, R12, A4; Event form; C2 (S1).
    normal =
      case observation of
        SelectReturned (Accepted output) ->
          domainOf output == domainOf input
            && filter isData (physicalItems output) == selectRows items answers
            && selectControlsPermitted
                 (domainOf input) (selectPunctuations readings)
                 (selectControls items) (selectControls (physicalItems output))
        _ -> False

-- Select.md R13; same explicit scope as selectPermitted.
linqSelectPermitted ::
  (Eq key, Eq payload, Eq result, Eq fault) =>
  SelectReadings key payload result fault ->
  Selector payload result fault ->
  WellFormed key payload -> [Either fault result] ->
  SelectObservation key result -> Maybe Bool
linqSelectPermitted = selectPermitted

-- helper: exact existential quantification, not a payload sample.
type SelectExists payload = (payload -> Bool) -> Bool

-- Select.md R1, R3, R12; RULINGS.md RG23, Consequences.
-- Normal, total, non-null S1 branch on interval prefixes.
-- pending is exact undelivered physical output; future starts are unchanged.
selectRemaining ::
  SelectExists payload ->
  WellFormed key payload -> [Item key result] -> RemainingOutput
selectRemaining exists prefix pending =
  RemainingOutput
    (map syncTime (filter isData pending))
    (\time ->
      concreteTime domain time
        && frontier <= time
        && exists (const True))
  where
    -- helper
    domain = domainOf prefix
    -- _temporal-model.md M6, M17.
    frontier = maybe minSyncTime id (prefixFrontier prefix)

-- Select.md A4; RULINGS.md RG23, Consequences.
-- A4 selects emissions; this separately checks their release bound.
selectPunctuationAt ::
  SelectExists payload ->
  WellFormed key payload -> [Item key result] -> Time -> Bool
selectPunctuationAt exists prefix pending =
  punctuationBound (domainOf prefix) (selectRemaining exists prefix pending)
