module Trill.Formal.Where where

import Data.Either (isLeft)
import Data.List (isSubsequenceOf)
import qualified Data.Map.Strict as Map
import Trill.Formal.Contracts (punctuationsPermitted)
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus, lambdaDecision, lambdaException)
import Trill.Formal.Model
import Trill.Formal.Progress (prefixFrontier)
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- Where.md R5, A2, A3.
-- Left represents a thrown evaluation without using Haskell exceptions.
-- Impure answers describe observable decisions, not invocation counts.
data Predicate payload fault
  = PurePredicate (payload -> Either fault Bool)
  | ImpurePredicate ([payload] -> [Either fault Bool] -> Bool)

-- Where.md A2, A3; RULINGS.md RG5, RG6.
-- Interrupted retains partial physical output without assigning a snapshot.
data WhereObservation key payload
  = WhereReturned (Outcome key payload)
  | WhereInterrupted [Item key payload] ErrorExplanation
  deriving (Eq, Show)

-- Where.md A1; _temporal-model.md MA4.
-- Arguments are dropped rows, supplied timestamps and output timestamps.
data WherePunctuations key payload
  = ForwardInputOnly
  | ForwardAndAddForDrops
      ([Item key payload] -> [Time] -> [Time] -> Bool)

-- Where.md A1-A3; _temporal-model.md C1, C3, MA8; RULINGS.md RG39, RG40.
-- A2's edge-response relation applies only to a matching interpretation
-- containing a start/end decision disagreement, in either direction.
-- Coherent decisions retain ordinary filtering independently of that relation.
-- A3 covers nulls and throws only where RG39 and RG40 leave them undecided.
-- Input matching is explicit because WellFormed does not retain its comparer.
data WhereReadings key payload fault = WhereReadings
  { whereNullPayload :: payload -> Bool
  , whereExceptional ::
      WellFormed key payload ->
      [Either fault Bool] ->
      WhereObservation key payload -> Bool
  , whereImpureEdges ::
      WellFormed key payload -> [Bool] ->
      WhereObservation key payload -> Bool
  , wherePunctuations :: WherePunctuations key payload
  , whereInputMatching :: Matching payload
  -- RULINGS.md RG39, RG40: established facts about this query and input.
  , whereLambdas :: WellFormed key payload -> LambdaStatus
  -- Where.md A3; RULINGS.md RG40, Not decided.
  -- Delivery before an error is not decided.
  -- Read only under a reached requested failure (RG40); when lambdaDecision
  -- defers, Where.md A3 stays as settled.
  , wherePartial :: WhereObservation key payload -> Bool
  }

-- helper
wherePayloads :: [Item key payload] -> [payload]
wherePayloads items =
  [payload | item <- items, Just payload <- [itemPayload item]]

-- helper
whereControls :: [Item key payload] -> [Time]
whereControls items = [time | Punctuation time <- items]

-- helper
whereHasEdges :: [Item key payload] -> Bool
whereHasEdges = any edge
  where
    -- helper
    edge (Start _ _ _) = True
    edge (End _ _ _ _) = True
    edge _ = False

-- Where.md R1-R3, R6, R7; Event form.
-- The enclosing relation checks one answer per physical data row.
whereRows :: [Bool] -> [Item key payload] -> [Item key payload]
whereRows answers items =
  [item | (item, answer) <- zip (filter isData items) answers, answer]

-- helper: remove exactly one occurrence without choosing a preferred one.
whereRemoveOne :: [value] -> [(value, [value])]
whereRemoveOne [] = []
whereRemoveOne (value : rest) =
  (value, rest)
    : [(chosen, value : remaining)
      | (chosen, remaining) <- whereRemoveOne rest]

-- Where.md A2; _temporal-model.md M4, M5, C1, C3, MA8; RULINGS.md RG2.
-- Refine the core's matching resolution with each start's decision.
-- Only an end matched to an actual open start can introduce disagreement.
-- Intervals and starts without ends introduce no disagreement.
whereResolveDecisions ::
  Eq key =>
  (payload -> payload -> Bool) -> Time ->
  [(Event key payload, Bool)] -> [Event key payload] -> Bool ->
  [(Item key payload, Bool)] -> [([Event key payload], Bool)]
whereResolveDecisions _ _ open closed disagrees [] =
  [(closed ++ map fst open, disagrees)]
whereResolveDecisions equal infinity open closed disagrees
    ((item, answer) : rest) =
  case item of
    Interval key payload start end ->
      whereResolveDecisions equal infinity open
        (Event key payload start end : closed) disagrees rest
    Start key payload start ->
      whereResolveDecisions equal infinity
        ((Event key payload start infinity, answer) : open)
        closed disagrees rest
    End key payload start end ->
      concat
        [ whereResolveDecisions equal infinity remaining
            (Event oldKey oldPayload oldStart end : closed)
            (disagrees || oldAnswer /= answer) rest
        | ((Event oldKey oldPayload oldStart _, oldAnswer), remaining) <-
            whereRemoveOne open
        , oldKey == key
        , oldStart == start
        , equal oldPayload payload
        ]
    Punctuation _ ->
      whereResolveDecisions equal infinity open closed disagrees rest

-- Where.md A2; _temporal-model.md M4, M5, C1, C3, MA8; RULINGS.md RG2.
-- Retain only resolutions of this input's logical witness under its matching
-- reading. Each result says whether some paired decisions disagree.
-- Ambiguous occurrences retain all resolutions; duplicate flags add nothing.
-- The enclosing relation supplies exactly one successful decision per data row.
whereEdgeCases ::
  (Ord key, Ord payload) =>
  Matching payload -> WellFormed key payload -> [Bool] -> [Bool]
whereEdgeCases matching input answers =
  [ disagrees
  | (events, disagrees) <-
      whereResolveDecisions (payloadMatches matching)
        (infinitySyncTime (domainOf input)) [] [] initialDisagreement
        (zip (filter isData (physicalItems input)) answers)
  , bag events == bag (logicalEvents input)
  ]
  where
    -- helper
    initialDisagreement = False

-- Where.md R4; _temporal-model.md M7, M9, C2; RULINGS.md RG1.
whereSnapshot ::
  (payload -> Bool) -> Bag (key, payload) -> Bag (key, payload)
whereSnapshot predicate =
  Map.filterWithKey (\(_, payload) _ -> predicate payload) . normalizeBag

-- Where.md R5, A2, A3.
predicateAnswers ::
  Eq fault =>
  Predicate payload fault -> [payload] -> [Either fault Bool] -> Bool
predicateAnswers expression payloads answers =
  case expression of
    PurePredicate predicate -> answers == map predicate payloads
    ImpurePredicate permitted -> permitted payloads answers

-- Where.md A1; _temporal-model.md M16, MA4; RULINGS.md RG23.
-- Both readings forward supplied punctuations unchanged.
-- With no dropped data, reading (b) has no replacement occasion.
whereControlsPermitted ::
  TimeDomain -> WherePunctuations key payload ->
  [Item key payload] -> [Time] -> [Time] -> Bool
whereControlsPermitted domain reading dropped supplied candidate =
  punctuationsPermitted domain policy [supplied] candidate
  where
    -- Where.md A1.
    policy _ output =
      case reading of
        ForwardInputOnly -> output == supplied
        ForwardAndAddForDrops permitted ->
          supplied `isSubsequenceOf` output
            && (not (null dropped) || output == supplied)
            && permitted dropped supplied output

-- Where.md R1-R4; _temporal-model.md M5, C1, MA8; RULINGS.md RG6.
-- Physical filtering must have the required logical meaning.
-- No congruence between predicate and supplied comparer is assumed.
whereLogicalCondition ::
  (Ord key, Ord payload) =>
  Predicate payload fault ->
  WellFormed key payload -> WellFormed key payload -> Bool
whereLogicalCondition expression input output =
  case expression of
    ImpurePredicate _ -> True
    PurePredicate predicate ->
      bag (logicalEvents output) ==
        bag
          [ event
          | event@(Event _ payload _ _) <- logicalEvents input
          , Right answer <- [predicate payload]
          , answer
          ]

-- Where.md R1-R7, A1, A2; Event form; RULINGS.md RG1, RG2, RG6, RG23.
-- Normal filtering, including coherent impure edge decisions.
whereNormal ::
  (Ord key, Ord payload) =>
  WhereReadings key payload fault -> Predicate payload fault ->
  WellFormed key payload -> [Bool] ->
  WhereObservation key payload -> Bool
whereNormal readings expression input answers observation =
  case observation of
    WhereReturned (Accepted output) ->
      domainOf output == domainOf input
        && filter isData (physicalItems output) == whereRows answers items
        && whereLogicalCondition expression input output
        && whereControlsPermitted
             (domainOf input) (wherePunctuations readings)
             (whereRows (map not answers) items)
             (whereControls items) (whereControls (physicalItems output))
    _ -> False
  where
    -- helper
    items = physicalItems input

-- Where.md A2, A1; _temporal-model.md M1, M12; RULINGS.md RG6, RG23.
-- Called only for a matching resolution with a decision disagreement.
-- A2 leaves both disagreement directions open. The selected relation
-- determines data and failure behavior in that case.
-- A successful stream still has the input domain and the selected controls.
-- Malformed returned output is not admitted or assigned a snapshot.
whereImpureObservation ::
  WhereReadings key payload fault ->
  WellFormed key payload -> [Bool] ->
  WhereObservation key payload -> Bool
whereImpureObservation readings input answers observation =
  whereImpureEdges readings input answers observation
    && case observation of
         WhereReturned (Accepted output) ->
           domainOf output == domainOf input
             && whereControlsPermitted
                  (domainOf input) (wherePunctuations readings)
                  (whereRows (map not answers) items)
                  (whereControls items) (whereControls (physicalItems output))
         WhereReturned (Failed _) -> True
         WhereInterrupted _ _ -> True
         _ -> False
  where
    -- helper
    items = physicalItems input

-- RULINGS.md RG5, Scope points 1 and 4.
-- Refusal stands independently of predicate evaluation.
whereRefusal ::
  WellFormed key payload -> WhereObservation key payload -> Bool
whereRefusal input observation =
  case observation of
    WhereReturned (Failed explanation) ->
      whereHasEdges (physicalItems input) && edgeRefusalPermitted explanation
    _ -> False

-- Where.md A3; RULINGS.md RG40, Not decided.
-- A bare lambda exception needs no partial-output reading.
-- Delivery before an error is open; nonempty partial output uses the relation.
whereException ::
  (WhereObservation key payload -> Bool) ->
  WhereObservation key payload -> Bool
whereException partial observation =
  case observation of
    WhereReturned (Failed explanation) -> lambdaException explanation
    WhereInterrupted items explanation ->
      lambdaException explanation && (null items || partial observation)
    _ -> False

-- Where.md R1-R7, A1-A3; _temporal-model.md C1, C3, MA8;
-- RULINGS.md RG5, RG6, RG39, RG40.
-- Permission existentially quantifies over answer and matching witnesses.
-- Slots describe observable decisions, not one invocation per row.
-- When lambdaDecision defers, nulls/throws consult A3 and paired
-- impure disagreements consult A2, with their existing conditions unchanged.
wherePermitted ::
  (Ord key, Ord payload, Eq fault) =>
  WhereReadings key payload fault -> Predicate payload fault ->
  WellFormed key payload -> [Either fault Bool] ->
  WhereObservation key payload -> Bool
wherePermitted readings expression input answers observation
  | whereRefusal input observation = True
  | Just allowed <- lambdaDecision (whereLambdas readings input)
      (whereException (wherePartial readings) observation) = allowed
  | otherwise =
      length answers == length payloads
        && predicateAnswers expression payloads answers
        && if any (whereNullPayload readings) payloads || any isLeft answers
             then whereExceptional readings input answers observation
             else case expression of
               ImpurePredicate _ ->
                 any
                   (\disagrees ->
                     if disagrees
                       then whereImpureObservation
                              readings input decisions observation
                       else whereNormal
                              readings expression input decisions observation)
                   (whereEdgeCases (whereInputMatching readings) input decisions)
               _ -> whereNormal readings expression input decisions observation
  where
    -- helper
    items = physicalItems input
    -- helper
    payloads = wherePayloads items
    -- helper
    decisions = [answer | Right answer <- answers]

-- Where.md R10.
linqWherePermitted ::
  (Ord key, Ord payload, Eq fault) =>
  WhereReadings key payload fault -> Predicate payload fault ->
  WellFormed key payload -> [Either fault Bool] ->
  WhereObservation key payload -> Bool
linqWherePermitted = wherePermitted

-- Where.md A4.
data FilteredEmptyReading
  = SuppressWhenNonePass
  | ReportZeroPassingValue
  deriving (Eq, Show)

-- Where.md R9, A4; _temporal-model.md M7, M14.
-- One key's snapshot; aggregate and empty-input value remain parameters.
-- An originally empty snapshot produces no aggregate output.
filteredWindow ::
  FilteredEmptyReading -> (payload -> Bool) ->
  (Bag payload -> result) -> Bag payload -> Maybe result
filteredWindow reading predicate aggregate snapshot
  | Map.null original = Nothing
  | Map.null passing && reading == SuppressWhenNonePass = Nothing
  | otherwise = Just (aggregate passing)
  where
    -- helper
    original = normalizeBag snapshot
    -- Where.md R9.
    passing = Map.filterWithKey (\payload _ -> predicate payload) original

-- helper: exact existential quantification, not a sample or chosen reading.
type WhereExists payload = (payload -> Bool) -> Bool

-- Where.md R1, R5, R7; _temporal-model.md M6, M17; RULINGS.md RG23.
-- Normal, total, non-null predicate branch, one unpartitioned stream.
-- pending is exact undelivered physical data, including outstanding ends.
-- New passing intervals can start at any concrete time at/after progress.
whereRemaining ::
  WhereExists payload -> (payload -> Bool) ->
  WellFormed key payload -> [Item key payload] -> RemainingOutput
whereRemaining exists predicate prefix pending =
  RemainingOutput
    (map syncTime (filter isData pending))
    (\time ->
      concreteTime domain time
        && frontier <= time
        && exists predicate)
  where
    -- helper
    domain = domainOf prefix
    -- _temporal-model.md M6, M17.
    frontier = maybe minSyncTime id (prefixFrontier prefix)

-- Where.md A1; RULINGS.md RG23, Consequences.
-- Conjoin this release obligation with the selected punctuation relation.
wherePunctuationAt ::
  WhereExists payload -> (payload -> Bool) ->
  WellFormed key payload -> [Item key payload] -> Time -> Bool
wherePunctuationAt exists predicate prefix pending =
  punctuationBound (domainOf prefix)
    (whereRemaining exists predicate prefix pending)
