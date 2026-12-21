module Trill.Formal.Count where

import Data.List (delete, isPrefixOf)
import qualified Data.Map.Strict as Map
import qualified Data.Set as Set
import Data.Word (Word64)
import Trill.Formal.Contracts
  ( OutputPunctuationPolicy, aggregateStartPermitted, punctuationsPermitted )
import Trill.Formal.Encoding
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types
import Trill.Formal.Where (FilteredEmptyReading, filteredWindow)

-- Count.md A5.
data CountOverflow = CountWrap | CountRaise | CountSaturate
  deriving (Eq, Show)

-- Count.md A5; helper rejection of a non-cardinality argument.
data CountFault = CountOverflowed | NegativeCardinality
  deriving (Eq, Show)

-- Count.md A1.
data CountCuts = CountInputChanges | CountValueChanges
  deriving (Eq, Show)

-- Count.md A5; RULINGS.md RG5, RG6.
data CountObservation key
  = CountReturned (Outcome key Word64)
  | CountInterrupted [Item key Word64] ErrorExplanation
  deriving (Eq, Show)

-- Count.md A1, A2, A5; _temporal-model.md MA4.
-- Physical policy sees data only; overflow policy describes failure evidence.
data CountReadings key payload = CountReadings
  { countOverflow :: CountOverflow
  , countCuts :: CountCuts
  , countPhysical :: [Item key Word64] -> Bool
  , countControls :: OutputPunctuationPolicy
  , countOnOverflow ::
      WellFormed key payload -> CountObservation key -> Bool
  }

-- Count.md R5, A5.
countLimit :: Integer
countLimit = toInteger (maxBound :: Word64)

-- Count.md R1, R5, A5.
countNumber :: CountOverflow -> Integer -> Either CountFault Word64
countNumber reading number
  | number < 0 = Left NegativeCardinality
  | number <= countLimit = Right (fromInteger number)
  | otherwise =
      case reading of
        CountWrap -> Right (fromInteger (number `mod` (countLimit + 1)))
        CountRaise -> Left CountOverflowed
        CountSaturate -> Right maxBound

-- Count.md R1-R5; _temporal-model.md C2; RULINGS.md RG1.
-- Domain: genuine bags, with nonnegative multiplicities.
countSnapshot ::
  (Ord key, Ord payload) =>
  CountOverflow -> Bag (key, payload) ->
  Either CountFault (Bag (key, Word64))
countSnapshot reading snapshot = do
  values <- traverse (countNumber reading) totals
  pure (Map.fromList [((key, value), 1) | (key, value) <- Map.toList values])
  where
    -- helper
    totals = Map.fromListWith (+)
      [(key, n) | ((key, _), n) <- Map.toList (normalizeBag snapshot)]

-- Count.md R2; Where.md R9, A4.
countFiltered ::
  Ord payload =>
  FilteredEmptyReading -> CountOverflow -> (payload -> Bool) ->
  Bag payload -> Maybe (Either CountFault Word64)
countFiltered reading overflow predicate =
  filteredWindow reading predicate (countNumber overflow . bagSize)

-- Count.md A2, Event form.
countEdgeForm :: [Item key Word64] -> Bool
countEdgeForm = all edge
  where
    -- helper
    edge (Interval _ _ _ _) = False
    edge _ = True

-- helper
countControlTimes :: [Item key payload] -> [Time]
countControlTimes items = [time | Punctuation time <- items]

-- helper
countHasEdges :: [Item key payload] -> Bool
countHasEdges = any edge
  where
    -- helper
    edge (Start _ _ _) = True
    -- _temporal-model.md M4-M6, C3; RULINGS.md RG6.
    -- Equivalent within countPermitted: its WellFormed input has an earlier
    -- Start for every End, so any has already succeeded before this case.
    -- Checked by Round12Props.prop_endRequiresStart and
    -- Round13Props.prop_countEdgeEquivalence. No orphan-end law is imposed.
    edge (End _ _ _ _) = True
    edge _ = False

-- Count.md A1, R6, Event form.
-- Snapshot correctness separately supplies coverage and non-overlap.
countEventForm ::
  (Eq key, Eq result) =>
  CountCuts -> WellFormed key payload -> WellFormed key result -> Bool
countEventForm cuts input output =
  all startsAtEndpoint events
    && case cuts of
         CountInputChanges -> all containsNoEndpoint events
         CountValueChanges -> not (any equalNeighbours pairs)
  where
    -- helper
    events = logicalEvents output
    -- helper
    pairs = [(left, right) | left <- events, right <- events]
    -- helper
    endpoints key =
      [time | Event other _ start end <- logicalEvents input,
              other == key, time <- [start, end]]
    -- helper
    startsAtEndpoint (Event key _ start _) = start `elem` endpoints key
    -- helper
    containsNoEndpoint (Event key _ start end) =
      not (any (\time -> start < time && time < end) (endpoints key))
    -- helper
    equalNeighbours (Event key value _ end, Event other next start _) =
      key == other && value == next && end == start

-- Count.md R1-R7; _temporal-model.md M1, M12.
countSnapshotLaw ::
  (Ord key, Ord payload) =>
  CountOverflow -> WellFormed key payload -> WellFormed key Word64 -> Bool
countSnapshotLaw reading input output =
  domainOf input == domainOf output && all check times
  where
    -- helper
    times = Set.toList (Set.fromList (changeTimes input ++ changeTimes output))
    -- helper
    check time =
      case (snapshotAt time input, snapshotAt time output) of
        (Just before, Just after) -> countSnapshot reading before == Right after
        -- _temporal-model.md M1, M8; RULINGS.md RG6.
        -- Unreachable: equal valid domains make both change-time lookups Just.
        -- Checked by Round12Props.prop_batch3LookupsTotal and
        -- GuardProps.prop_wellFormedLookupsTotal.
        _ -> False

-- Count.md A5: the stream relation derives this fact from actual cardinalities.
countOverflows :: (Ord key, Ord payload) => WellFormed key payload -> Bool
countOverflows input = any overflows (changeTimes input)
  where
    -- helper
    overflows time =
      case snapshotAt time input of
        Just snapshot -> countSnapshot CountRaise snapshot == Left CountOverflowed
        -- _temporal-model.md M1, M8; RULINGS.md RG6.
        -- Unreachable: every change time of a WellFormed input is concrete.
        -- Checked by Round12Props.prop_batch3LookupsTotal and
        -- GuardProps.prop_wellFormedLookupsTotal.
        Nothing -> False

-- Count.md A5.
countIsFailure :: CountObservation key -> Bool
countIsFailure observation =
  case observation of
    CountReturned (Failed _) -> True
    CountInterrupted _ _ -> True
    _ -> False

-- Count.md A5; helper factoring the overflow branch for direct laws.
-- The Bool arguments are established overflow and callback results.
countOverflowDecision ::
  CountOverflow -> Bool -> Bool -> CountObservation key -> Maybe Bool
countOverflowDecision reading overflow allowed observation
  | reading == CountRaise && overflow =
      Just (countIsFailure observation && allowed)
  | otherwise = Nothing

-- Count.md R1-R7, A1, A2, A5; _temporal-model.md MA4;
-- RULINGS.md RG5, RG6. Production and delivery are separate.
countPermitted ::
  (Ord key, Ord payload) =>
  CountReadings key payload -> WellFormed key payload ->
  CountObservation key -> Bool
countPermitted readings input observation
  | refusal = True
  | otherwise =
      case countOverflowDecision (countOverflow readings)
             (countOverflows input)
             (countOnOverflow readings input observation) observation of
        Just allowed -> allowed
        Nothing ->
          case observation of
            CountReturned (Accepted output) ->
              countSnapshotLaw (countOverflow readings) input output
                && countEventForm (countCuts readings) input output
                && countPhysical readings (filter isData (physicalItems output))
                && punctuationsPermitted (domainOf input) (countControls readings)
                     [countControlTimes (physicalItems input)]
                     (countControlTimes (physicalItems output))
            _ -> False
  where
    -- RULINGS.md RG5, addition 1 and Scope points 1, 4.
    -- Both empty-output representations carry the same named refusal.
    -- Nonempty interrupted evidence is not a bare refusal.
    refusal =
      case observation of
        CountReturned (Failed explanation) -> namedRefusal explanation
        CountInterrupted items explanation ->
          null items && namedRefusal explanation
        _ -> False
    -- RULINGS.md RG5, addition 1 and Scope point 4.
    namedRefusal explanation =
      countHasEdges (physicalItems input) && edgeRefusalPermitted explanation

-- Count.md R11, R13; _temporal-model.md M22, M32; RULINGS.md RG23.
countRelease ::
  TimeDomain -> RemainingOutput -> Time -> Item key Word64 -> Bool
countRelease domain remaining frontier item =
  validItem domain item
    && case item of
         Interval _ _ start _ -> aggregateStartPermitted domain frontier start
         Start _ _ start -> aggregateStartPermitted domain frontier start
         End _ _ _ end -> endpointTime domain frontier && end <= frontier
         Punctuation time -> punctuationBound domain remaining time

-- _temporal-model.md M4-M6, M22; Count.md Event form.
-- Closed events match whole events, including multiplicity.
-- Only unmatched starts may acquire ends, not before the latest sync time.
countCompatible ::
  Eq key => WellFormed key Word64 -> WellFormed key Word64 -> Bool
countCompatible reference produced = matchClosed closed (logicalEvents reference)
  where
    -- helper
    intervals =
      [Event key value start end |
        Interval key value start end <- physicalItems produced]
    -- helper
    edges = foldl (flip delete) (logicalEvents produced) intervals
    -- helper
    infinity = infinitySyncTime (domainOf produced)
    -- helper
    closed = intervals ++ [event | event@(Event _ _ _ end) <- edges,
                                    end /= infinity]
    -- helper
    open = [event | event@(Event _ _ _ end) <- edges, end == infinity]
    -- helper
    latest = maximum (minSyncTime : map syncTime (physicalItems produced))
    -- helper
    matchClosed [] candidates = matchOpen open candidates
    matchClosed (event : rest) candidates =
      event `elem` candidates && matchClosed rest (delete event candidates)
    -- helper
    matchOpen [] _ = True
    matchOpen (Event key value start _ : rest) candidates =
      any (\event@(Event other next begin end) ->
        key == other && value == next && start == begin && latest <= end
          && matchOpen rest (delete event candidates)) candidates

-- Count.md R11, R13; _temporal-model.md M4-M6, M22, M30, M32.
-- Reference is an independently permitted complete result.
countProduction ::
  Ord key =>
  RemainingOutput -> Time -> WellFormed key Word64 ->
  WellFormed key Word64 -> Bool
countProduction remaining frontier reference produced =
  domainOf reference == domainOf produced
    && endpointTime domain frontier
    && all (countRelease domain remaining frontier) (physicalItems produced)
    && countCompatible reference produced
    && all (\time -> snapshotAt time reference == snapshotAt time produced)
         [minSyncTime .. frontier - 1]
  where
    -- helper
    domain = domainOf reference

-- helper: no completed denotation is assigned to interrupted evidence.
countObservedItems :: CountObservation key -> [Item key Word64]
countObservedItems observation =
  case observation of
    CountReturned (Accepted output) -> physicalItems output
    CountInterrupted items _ -> items
    _ -> []

-- helper: exact existential quantification, not a chosen sample.
type CountExists key payload =
  ((WellFormed key payload, CountObservation key) -> Bool) -> Bool

-- RULINGS.md RG23, Consequences.
-- Includes continuations, already-caused undelivered data, and partial failures.
countRemaining ::
  (Ord key, Ord payload) =>
  CountExists key payload -> CountReadings key payload ->
  WellFormed key payload -> [Item key Word64] -> RemainingOutput
countRemaining exists readings prefix delivered = RemainingOutput [] possible
  where
    -- helper
    possible time = exists $ \(whole, observation) ->
      domainOf whole == domainOf prefix
        && physicalItems prefix `isPrefixOf` physicalItems whole
        && countPermitted readings whole observation
        && delivered `isPrefixOf` countObservedItems observation
        && any (\item -> isData item && syncTime item == time)
             (drop (length delivered) (countObservedItems observation))
