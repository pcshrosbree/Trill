module Trill.Formal.TumblingWindowLifetime where

import qualified Data.Map.Strict as Map
import Trill.Formal.Contracts
  (OutputPunctuationPolicy, keyPart, punctuationsPermitted)
import Trill.Formal.Encoding
import Trill.Formal.Model
import Trill.Formal.Progress (prefixFrontier)
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- TumblingWindowLifetime.md Parameters, A3.
defaultOffset :: Time
defaultOffset = 0

-- TumblingWindowLifetime.md A3 (last sentence), A4.
-- RG3 decides the grid, not admission of noncanonical offsets.
data TumblingIssue
  = NonPositiveDuration
  | OffsetOutsideCanonicalRange
  | EndpointBeyondMaxSyncTime
  deriving (Eq, Show)

-- TumblingWindowLifetime.md A3, A4; RULINGS.md RG5, RG6.
data TumblingObservation key payload
  = TumblingReturned (Outcome key payload)
  | TumblingInterrupted [Item key payload] ErrorExplanation
  deriving (Eq, Show)

-- TumblingWindowLifetime.md A3-A5.
-- No default error, clamping, wrapping or normalization is selected.
data TumblingReadings key payload = TumblingReadings
  { tumblingOpen ::
      [TumblingIssue] -> Time -> Time ->
      WellFormed key payload -> TumblingObservation key payload -> Bool
  , tumblingPunctuations :: OutputPunctuationPolicy
  }

-- TumblingWindowLifetime.md C1, R4; RULINGS.md RG3.
-- Integer-grid arithmetic before stream-domain validation.
-- div rounds down, so this ceiling also handles negative offsets.
-- Nothing identifies the open nonpositive-duration case, not a refusal.
boundaryAtOrAfter :: Time -> Time -> Time -> Maybe Time
boundaryAtOrAfter duration offset start
  | duration <= 0 = Nothing
  | otherwise =
      Just (offset + ((start - offset + duration - 1) `div` duration) * duration)

-- TumblingWindowLifetime.md R1-R4, C1; RULINGS.md RG3, RG4.
-- The original end is absent; returned arithmetic endpoints are unvalidated.
tumbleEvent ::
  Time -> Time -> Event key payload -> Maybe (Event key payload)
tumbleEvent duration offset (Event key payload start _) = do
  boundary <- boundaryAtOrAfter duration offset start
  pure (Event key payload boundary (boundary + duration))

-- TumblingWindowLifetime.md R1, R2, R8; RULINGS.md RG1-RG4.
-- Every logical occurrence, including duplicate starts, is retained.
tumblingEvents ::
  Time -> Time -> [Event key payload] -> Maybe [Event key payload]
tumblingEvents duration offset = traverse (tumbleEvent duration offset)

-- TumblingWindowLifetime.md A3 (last sentence), A4; _temporal-model.md M29.
-- Infinity is beyond MaxSyncTime even though it is a valid core endpoint.
tumblingIssues ::
  TimeDomain -> Time -> Time -> [Event key payload] -> [TumblingIssue]
tumblingIssues domain duration offset expected
  | duration <= 0 = [NonPositiveDuration]
  | otherwise =
      [OffsetOutsideCanonicalRange | offset < 0 || duration <= offset]
        ++ [EndpointBeyondMaxSyncTime | any beyond expected]
  where
    -- helper
    beyond (Event _ _ _ end) = maxSyncTime domain < end

-- helper
tumblingControls :: [Item key payload] -> [Time]
tumblingControls items = [time | Punctuation time <- items]

-- helper
tumblingHasEdges :: [Item key payload] -> Bool
tumblingHasEdges = any edge
  where
    -- helper
    edge (Start _ _ _) = True
    edge (End _ _ _ _) = True
    edge _ = False

-- TumblingWindowLifetime.md A5; _temporal-model.md MA4; RULINGS.md RG23.
-- Accepted supplies complete-stream order, including data/control ties.
tumblingControlsPermitted ::
  TumblingReadings key payload ->
  WellFormed key payload -> WellFormed key payload -> Bool
tumblingControlsPermitted readings input output =
  punctuationsPermitted (domainOf input) (tumblingPunctuations readings)
    [tumblingControls (physicalItems input)]
    (tumblingControls (physicalItems output))

-- TumblingWindowLifetime.md R1-R4, R6, R7; Event form;
-- RULINGS.md RG1-RG4, RG6, RG23.
-- Event bags, not just snapshots, must agree.
-- Output encoding and equal-sync-time order are not selected.
tumblingNormal ::
  (Ord key, Ord payload) =>
  TumblingReadings key payload -> WellFormed key payload ->
  [Event key payload] -> TumblingObservation key payload -> Bool
tumblingNormal readings input expected observation =
  case observation of
    TumblingReturned (Accepted output) ->
      domainOf output == domainOf input
        && bag (logicalEvents output) == bag expected
        && tumblingControlsPermitted readings input output
    _ -> False

-- RULINGS.md RG5, Scope points 1 and 4.
tumblingRefusal ::
  WellFormed key payload -> TumblingObservation key payload -> Bool
tumblingRefusal input observation =
  case observation of
    TumblingReturned (Failed explanation) ->
      tumblingHasEdges (physicalItems input) && edgeRefusalPermitted explanation
    _ -> False

-- TumblingWindowLifetime.md A3, A4; RULINGS.md RG3, RG4, RG6, RG23.
-- Offset admission alone still requires the ruled grid on success.
-- Nonpositive duration or overflow has no fixed numeric response.
-- Accepted still requires a well-formed stream in the same time domain.
tumblingOpenShape ::
  (Ord key, Ord payload) =>
  TumblingReadings key payload -> WellFormed key payload ->
  [TumblingIssue] -> [Event key payload] ->
  TumblingObservation key payload -> Bool
tumblingOpenShape readings input issues expected observation =
  case observation of
    TumblingReturned (Accepted output)
      | NonPositiveDuration `elem` issues
          || EndpointBeyondMaxSyncTime `elem` issues ->
          domainOf output == domainOf input
            && tumblingControlsPermitted readings input output
      | otherwise -> tumblingNormal readings input expected observation
    TumblingReturned (Failed _) -> True
    TumblingInterrupted _ _ -> True
    _ -> False

-- TumblingWindowLifetime.md R1-R8, C1, A3-A5;
-- RULINGS.md RG1-RG6, RG23.
-- Named edge refusal stands independently, including open argument cases.
tumblingPermitted ::
  (Ord key, Ord payload) =>
  TumblingReadings key payload -> Time -> Time ->
  WellFormed key payload -> TumblingObservation key payload -> Bool
tumblingPermitted readings duration offset input observation
  | tumblingRefusal input observation = True
  | duration <= 0 =
      open [NonPositiveDuration] []
  | otherwise =
      case tumblingEvents duration offset (logicalEvents input) of
        Nothing -> False
        Just expected ->
          let issues = tumblingIssues (domainOf input) duration offset expected
          in if null issues
               then tumblingNormal readings input expected observation
               else open issues expected
  where
    -- TumblingWindowLifetime.md A3, A4.
    open issues expected =
      tumblingOpen readings issues duration offset input observation
        && tumblingOpenShape readings input issues expected observation

-- TumblingWindowLifetime.md R9; _temporal-model.md M7, M9, M14.
-- One key's aggregate changes only with its bag; empty bags give no output.
-- Filtered-window aggregates instead use Where.md A4.
tumblingAggregateAt ::
  (Ord key, Ord payload) =>
  (Bag payload -> result) -> key -> Time ->
  WellFormed key payload -> Maybe result
tumblingAggregateAt aggregate key time stream = do
  snapshot <- snapshotAt time stream
  let values = keyPart key snapshot
  if Map.null values then Nothing else Just (aggregate values)

-- helper: exact existential quantification, not a sample or chosen reading.
type TumblingExists payload = (payload -> Bool) -> Bool

-- TumblingWindowLifetime.md C1, R1, R3, R4; RULINGS.md RG3, RG4, RG23.
-- pending is exact undelivered physical data, including scheduled end edges.
-- exceptionalFutureAt is the independently established exact consequence
-- of the selected A3/A4 relation over all consistent continuations.
-- It is not a freely chosen relaxation of RG23.
-- Ordinary future starts are derived below; their ends cannot precede them.
tumblingRemaining ::
  TumblingExists payload -> (Time -> Bool) -> Time -> Time ->
  WellFormed key payload -> [Item key payload] -> RemainingOutput
tumblingRemaining exists exceptionalFutureAt duration offset prefix pending =
  RemainingOutput (map syncTime (filter isData pending)) future
  where
    -- helper
    domain = domainOf prefix
    -- _temporal-model.md M6, M17.
    frontier = maybe minSyncTime id (prefixFrontier prefix)
    -- TumblingWindowLifetime.md C1; RULINGS.md RG3, RG4, RG23.
    future time =
      exceptionalFutureAt time
        || (concreteTime domain time
              && exists (const True)
              && any (assigned time) [frontier .. maxSyncTime domain])
    -- TumblingWindowLifetime.md R3, R4, A4; RULINGS.md RG3, RG4.
    assigned time start =
      boundaryAtOrAfter duration offset start == Just time
        && time + duration <= maxSyncTime domain

-- TumblingWindowLifetime.md A5; RULINGS.md RG23, Consequences.
-- The derived next boundary can exceed the input frontier.
tumblingPunctuationAt ::
  TumblingExists payload -> (Time -> Bool) -> Time -> Time ->
  WellFormed key payload -> [Item key payload] -> Time -> Bool
tumblingPunctuationAt exists exceptionalFutureAt duration offset prefix pending =
  punctuationBound (domainOf prefix)
    (tumblingRemaining exists exceptionalFutureAt duration offset prefix pending)
