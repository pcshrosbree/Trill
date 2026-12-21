{-# LANGUAGE GADTs #-}
module Trill.Formal.Aggregate where
import Data.List (delete, isPrefixOf)
import qualified Data.Map.Strict as Map
import qualified Data.Set as Set
import Trill.Formal.Contracts
  ( OutputPunctuationPolicy, aggregateStartPermitted, keyPart
  , punctuationsPermitted )
import Trill.Formal.Encoding
import Trill.Formal.Lambda
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types
import Trill.Formal.Where (FilteredEmptyReading(..))
-- Aggregate.md R3, R13; Where.md R9. No constructor contains events.
data Window payload = Window | FilteredWindow (payload -> Bool)
-- Aggregate.md R1, R3, R10, R11, A4.
-- Parameters establish the selected aggregate's domain and snapshot result,
-- including its empty-input reading. A declared result must exist (Right).
-- A Left establishes neither merger ambiguity nor a new failure rule.
-- Sum adapters obey Sum.md A3/A4, C3; RG27, RG28, RG29, RG30,
-- RG31 items 1 and 2, RG32 item 1. RG34/RG35 govern reporting/inventory.
data Position payload result fault = Position
  (Window payload)
  (Bag payload -> Bool)
  (Bag payload -> Either fault result)
-- Aggregate.md R3.
positionRows :: Position payload result fault -> Bag payload -> Bag payload
positionRows (Position window _ _) snapshot =
  case window of
    Window -> normalizeBag snapshot
    FilteredWindow predicate ->
      Map.filterWithKey (\payload _ -> predicate payload) (normalizeBag snapshot)
-- Aggregate.md R10.
positionDefined :: Position payload result fault -> Bag payload -> Bool
positionDefined position@(Position _ defined _) snapshot =
  defined (positionRows position snapshot)
-- Aggregate.md R1, R3, R11.
positionValue ::
  Position payload result fault -> Bag payload -> Either fault result
positionValue position@(Position _ _ value) snapshot =
  value (positionRows position snapshot)
-- Aggregate.md G1-G15, R2, R3.
data Positions payload values fault where
  LastPosition ::
    Position payload value fault -> Positions payload value fault
  MorePositions ::
    Position payload value fault -> Positions payload rest fault ->
    Positions payload (value, rest) fault
-- Aggregate.md G1-G15, R1, R2, R6.
data AggregateCall payload values result fault where
  One ::
    Position payload result fault -> AggregateCall payload result result fault
  Many ::
    Positions payload values fault -> (values -> Either fault result) ->
    AggregateCall payload values result fault
-- Aggregate.md G1-G15.
positionsCount :: Positions payload values fault -> Integer
positionsCount (LastPosition _) = 1
positionsCount (MorePositions _ rest) = 1 + positionsCount rest
-- Aggregate.md G1-G15.
validAggregateCall :: AggregateCall payload values result fault -> Bool
validAggregateCall (One _) = True
validAggregateCall (Many positions _) =
  2 <= positionsCount positions && positionsCount positions <= 15
-- Aggregate.md R3.
positionsRows :: Positions payload values fault -> Bag payload -> [Bag payload]
positionsRows (LastPosition position) snapshot = [positionRows position snapshot]
positionsRows (MorePositions position rest) snapshot =
  positionRows position snapshot : positionsRows rest snapshot
-- Aggregate.md R10.
positionsDefined :: Positions payload values fault -> Bag payload -> Bool
positionsDefined (LastPosition position) snapshot =
  positionDefined position snapshot
positionsDefined (MorePositions position rest) snapshot =
  positionDefined position snapshot && positionsDefined rest snapshot
-- Aggregate.md R2, R3, A6: denotations, not an execution schedule.
positionsValue ::
  Positions payload values fault -> Bag payload -> Either fault values
positionsValue (LastPosition position) snapshot = positionValue position snapshot
positionsValue (MorePositions position rest) snapshot =
  (,) <$> positionValue position snapshot <*> positionsValue rest snapshot
-- Aggregate.md R3.
callRows :: AggregateCall payload values result fault -> Bag payload -> [Bag payload]
callRows (One position) snapshot = [positionRows position snapshot]
callRows (Many positions _) snapshot = positionsRows positions snapshot
-- Aggregate.md R10.
callDefined :: AggregateCall payload values result fault -> Bag payload -> Bool
callDefined (One position) snapshot = positionDefined position snapshot
callDefined (Many positions _) snapshot = positionsDefined positions snapshot
-- Aggregate.md R1-R3, R6.
callValue ::
  AggregateCall payload values result fault -> Bag payload -> Either fault result
callValue (One position) snapshot = positionValue position snapshot
callValue (Many positions merger) snapshot =
  positionsValue positions snapshot >>= merger
-- Aggregate.md A4(ii).
data MixedEmptyReading = SupplyEmptyPositionValues | SuppressMixedPositions
  deriving (Eq, Show)
-- Aggregate.md A4(i), A4(ii); Where.md A4.
data AggregateEmptiness = AggregateEmptiness
  { allPositionsEmpty :: FilteredEmptyReading
  , somePositionsEmpty :: MixedEmptyReading
  }
  deriving (Eq, Show)
-- Aggregate.md R4, R5, A4.
aggregatePresent ::
  AggregateEmptiness -> AggregateCall payload values result fault ->
  Bag payload -> Bool
aggregatePresent reading call snapshot
  | Map.null (normalizeBag snapshot) = False
  | and occupied = True
  | not (or occupied) = allPositionsEmpty reading == ReportZeroPassingValue
  | otherwise = somePositionsEmpty reading == SupplyEmptyPositionValues
  where
    -- helper
    occupied = map (not . Map.null) (callRows call snapshot)
-- Aggregate.md R1-R6, R9, R10, A4.
aggregateValue ::
  AggregateEmptiness -> AggregateCall payload values result fault ->
  Bag payload -> Either fault (Maybe result)
aggregateValue reading call snapshot
  | aggregatePresent reading call snapshot = Just <$> callValue call snapshot
  | otherwise = Right Nothing
-- Aggregate.md R12; _temporal-model.md M14.
aggregateSnapshot ::
  (Ord key, Ord payload, Ord result) =>
  AggregateEmptiness -> AggregateCall payload values result fault ->
  Bag (key, payload) -> Either fault (Bag (key, result))
aggregateSnapshot reading call snapshot = do
  results <- traverse perGroup keys
  pure (Map.fromList [((key, value), 1) | (key, Just value) <- results])
  where
    -- helper
    keys = Set.toList (Set.fromList
      [key | ((key, _), _) <- Map.toList (normalizeBag snapshot)])
    -- helper
    perGroup key = do
      value <- aggregateValue reading call (keyPart key snapshot)
      pure (key, value)
-- Aggregate.md A1.
data AggregateCuts = AggregateInputChanges | AggregateValueChanges
  deriving (Eq, Show)
-- Aggregate.md A3, A5, A6.
data AggregateCase
  = SnapshotAggregate | OpenMergerBehavior
  | OutsideAggregateRules | OpenEvaluationOrder
  deriving (Eq, Show)
-- Aggregate.md A3, A5, A6, R10; RULINGS.md RG40, Not decided.
data AggregateIssue
  = SelectedOpenCase AggregateCase
  | SelectedAggregateOutsideDomain
  | ThrownOrNullMergerResult
  | RequestedExceptionOutput
  deriving (Eq, Show)
-- Aggregate.md A3-A6; RULINGS.md RG5, RG6.
data AggregateObservation key result
  = AggregateReturned (Outcome key result)
  | AggregateInterrupted [Item key result] ErrorExplanation
  deriving (Eq, Show)
-- Aggregate.md A1-A6; _temporal-model.md MA4; RULINGS.md RG39, RG40.
-- Lambda status is evidence about this query/input, including position lambdas.
-- Null-result classification applies only to a Many call's merger result.
-- RequestedExceptionOutput parameterizes nonempty interrupted output;
-- it cannot reject a bare exception or replace it with successful completion.
data AggregateReadings key payload result = AggregateReadings
  { aggregateLambdas :: WellFormed key payload -> LambdaStatus
  , aggregateEmptiness :: AggregateEmptiness
  , aggregateCuts :: AggregateCuts
  , aggregatePhysical :: [Item key result] -> Bool
  , aggregateControls :: OutputPunctuationPolicy
  , aggregateNullResult :: result -> Bool
  , aggregateOpen ::
      AggregateIssue -> WellFormed key payload ->
      AggregateObservation key result -> Bool
  }
-- Aggregate.md G1, A3: no merger means no merger-behavior selection.
aggregateCaseFor ::
  AggregateCase -> AggregateCall payload values result fault -> AggregateCase
aggregateCaseFor OpenMergerBehavior (One _) = SnapshotAggregate
aggregateCaseFor selectedCase _ = selectedCase
-- Aggregate.md A3: position failures are not merger failures.
aggregateMergerExceptional ::
  (result -> Bool) -> AggregateCall payload values result fault ->
  Bag payload -> Bool
aggregateMergerExceptional _ (One _) _ = False
aggregateMergerExceptional isNull (Many positions merger) rows =
  case positionsValue positions rows of
    Left _ -> False
    Right values ->
      case merger values of
        Left _ -> True
        Right result -> isNull result
-- Aggregate.md A1: cut choices, independently of R7's conditional restriction.
aggregateCutForm ::
  (Eq key, Eq result) =>
  AggregateCuts -> WellFormed key payload -> WellFormed key result -> Bool
aggregateCutForm cuts input output =
  case cuts of
    AggregateInputChanges -> all containsNoEndpoint events
    AggregateValueChanges -> not (any equalNeighbours pairs)
  where
    -- helper
    events = logicalEvents output
    -- helper
    pairs = [(left, right) | left <- events, right <- events]
    -- helper
    containsNoEndpoint (Event key _ start end) =
      not (or [start < time && time < end |
        Event other _ begin finish <- logicalEvents input,
        other == key, time <- [begin, finish]])
    -- helper
    equalNeighbours (Event key value _ end, Event other next start _) =
      key == other && value == next && end == start
-- Aggregate.md R4, Event form; _temporal-model.md M1, M12.
-- Open coverage may omit support, but cannot add support or overlap.
aggregateOpenShape ::
  (Ord key, Ord payload, Ord result) =>
  WellFormed key payload -> WellFormed key result -> Bool
aggregateOpenShape input output =
  domainOf input == domainOf output && all check times
  where
    -- helper
    times = Set.toList (Set.fromList (changeTimes input ++ changeTimes output))
    -- helper
    check time =
      case (snapshotAt time input, snapshotAt time output) of
        (Just before, Just after) ->
          let live = Set.fromList [key | ((key, _), _) <- Map.toList before]
              counts = Map.fromListWith (+)
                [(key, n) | ((key, _), n) <- Map.toList after]
          in all (\(key, n) -> n == 1 && Set.member key live) (Map.toList counts)
        -- _temporal-model.md M1, M8; RULINGS.md RG6.
        -- Unreachable: equal valid domains make both change-time lookups Just.
        -- Checked by Round12Props.prop_batch3LookupsTotal and
        -- GuardProps.prop_wellFormedLookupsTotal.
        _ -> False
-- helper
aggregateControlTimes :: [Item key payload] -> [Time]
aggregateControlTimes items = [time | Punctuation time <- items]
-- Aggregate.md A3; RULINGS.md RG40, Not decided.
-- A bare requested exception is required in either no-output representation.
-- Only nonempty interrupted output requires the partial-output reading.
aggregateIsLambdaException ::
  (AggregateObservation key result -> Bool) ->
  AggregateObservation key result -> Bool
aggregateIsLambdaException partialAllowed observation =
  case observation of
    AggregateReturned (Failed explanation) -> lambdaException explanation
    AggregateInterrupted items explanation ->
      lambdaException explanation && (null items || partialAllowed observation)
    _ -> False
-- Aggregate.md R1-R7, R10, R12, A1-A6; _temporal-model.md MA4;
-- RULINGS.md RG5, RG6, RG39, RG40.
aggregatePermitted ::
  (Ord key, Ord payload, Ord result) =>
  AggregateReadings key payload result -> AggregateCase ->
  AggregateCall payload values result fault -> WellFormed key payload ->
  AggregateObservation key result -> Bool
aggregatePermitted readings selectedCase call input observation
  | not (validAggregateCall call) = False
  | refusal = True
  | Just allowed <- lambdaDecision (aggregateLambdas readings input)
      (aggregateIsLambdaException
        (aggregateOpen readings RequestedExceptionOutput input) observation) = allowed
  | activeCase /= SnapshotAggregate = open (SelectedOpenCase activeCase)
  | not (all known groups) = open SelectedAggregateOutsideDomain
  | any exceptional groups = open ThrownOrNullMergerResult
  | otherwise =
      case observation of
        AggregateReturned (Accepted output) ->
          domainOf input == domainOf output
            && all (check (\_ _ -> True) output) (times output)
            && formAndControls output
        _ -> False
  where
    -- helper
    activeCase = aggregateCaseFor selectedCase call
    -- helper: retain keys for R12's independent premises.
    keyedGroups =
      [(key, keyPart key rows) | time <- changeTimes input,
        Just rows <- [snapshotAt time input],
        key <- Set.toList (Set.fromList [k | ((k, _), _) <- Map.toList rows])]
    -- helper
    groups = map snd keyedGroups
    -- helper
    expected = aggregateSnapshot (aggregateEmptiness readings) call
    -- helper
    times output =
      Set.toList (Set.fromList (changeTimes input ++ changeTimes output))
    -- Aggregate.md R10, A4.
    known rows =
      not (aggregatePresent (aggregateEmptiness readings) call rows)
        || callDefined call rows
    -- Aggregate.md A3, A4.
    exceptional rows =
      aggregatePresent (aggregateEmptiness readings) call rows
        && aggregateMergerExceptional (aggregateNullResult readings) call rows
    -- Aggregate.md R1-R5, R7, R10, R12, Event form.
    -- Select keys from the current input snapshot, then project both sides.
    -- An omitted output key must still be checked against its input.
    check keep output time =
      case (snapshotAt time input, snapshotAt time output) of
        (Just before, Just after) ->
          case expected
            (Map.filterWithKey (\(key, _) _ -> keep before key) before) of
            Right rows ->
              rows == Map.filterWithKey (\(key, _) _ -> keep before key) after
            Left _ -> False
        -- _temporal-model.md M1, M8; RULINGS.md RG6.
        -- Unreachable: equal valid domains make both change-time lookups Just.
        -- Checked by Round12Props.prop_batch3LookupsTotal and
        -- GuardProps.prop_wellFormedLookupsTotal.
        _ -> False
    -- Aggregate.md R7, R10, R12.
    -- R7's premise remains per key: all its nonempty snapshots must be known.
    knownKey key = all known
      [rows | (other, rows) <- keyedGroups, other == key]
    -- Aggregate.md R7, R10, R12, A3.
    -- Only R7's start rule uses this history-wide test.
    -- Values and coverage instead use exactSnapshot.
    exactKey key =
      knownKey key && not (any exceptional
        [rows | (other, rows) <- keyedGroups, other == key])
    -- Aggregate.md R1, R2, R5, R10, R12, A3.
    -- R10 and A3 waive exactness only at the affected key's current snapshot.
    exactSnapshot snapshot key =
      let rows = keyPart key snapshot
      in known rows && not (exceptional rows)
    -- Aggregate.md R7, R12, A3; Count.md R6.
    -- A3 supplies no R7 guarantee for an exceptional key's open output.
    -- This does not classify every throwing or null-returning function as impure.
    startsWhenExact (Event key _ start _) =
      not (exactKey key) || start `elem`
        [time | Event other _ begin end <- logicalEvents input,
                other == key, time <- [begin, end]]
    -- Aggregate.md A1-A3, A5, A6, R7, R10, R12.
    -- Effectful cases do not establish R7. In SnapshotAggregate the start
    -- restriction retains its per-key premise; snapshot exactness is separate.
    -- A1's cut reading remains in every case except A5.
    eventForm output =
      case activeCase of
        OutsideAggregateRules -> True
        SnapshotAggregate ->
          all startsWhenExact (logicalEvents output)
            && aggregateCutForm (aggregateCuts readings) input output
        OpenMergerBehavior -> aggregateCutForm (aggregateCuts readings) input output
        OpenEvaluationOrder -> aggregateCutForm (aggregateCuts readings) input output
    -- Aggregate.md A2, A5; _temporal-model.md MA4.
    -- Explicit physical/control policies also constrain the A5 reading.
    formAndControls output =
      eventForm output
        && aggregatePhysical readings (filter isData (physicalItems output))
        && punctuationsPermitted (domainOf input) (aggregateControls readings)
             [aggregateControlTimes (physicalItems input)]
             (aggregateControlTimes (physicalItems output))
    -- Aggregate.md R1-R5, R7, R10, R12, Event form, A3-A6;
    -- RULINGS.md RG5, RG6, RG40.
    -- Only known snapshots establish merger exceptions independently of R10.
    -- R10 supplies aggregate values within each snapshot's domain; R12 applies
    -- this separately to each key's snapshot. An outside-domain snapshot of
    -- that key does not erase another snapshot's independent A3 obligation.
    -- Checked by Round21Props.prop_partlyKnownKey.
    -- Both applicable readings constrain the whole observation, including
    -- Failed and Interrupted. RG5 and RG40 take precedence above this branch.
    -- Accepted SnapshotAggregate output retains exact values and coverage at
    -- each known, nonexceptional snapshot, even within an otherwise open key.
    open issue =
      aggregateOpen readings issue input observation
        && (issue /= SelectedAggregateOutsideDomain
              || not (any exceptional (filter known groups))
              || aggregateOpen readings ThrownOrNullMergerResult input observation)
        && case observation of
             AggregateReturned (Accepted output) ->
               formAndControls output
                 && (if activeCase == OutsideAggregateRules
                       then domainOf input == domainOf output
                       else aggregateOpenShape input output)
                 && (activeCase /= SnapshotAggregate
                       || all (check exactSnapshot output) (times output))
             AggregateReturned (Failed _) -> True
             AggregateInterrupted _ _ -> True
             _ -> False
    -- RULINGS.md RG5, addition 1 and Scope points 1, 4; RG40, Overrides.
    -- Empty interrupted output and Failed carry the same independent refusal.
    -- Nonempty interrupted evidence is not a bare refusal.
    refusal =
      case observation of
        AggregateReturned (Failed explanation) -> namedRefusal explanation
        AggregateInterrupted items explanation ->
          null items && namedRefusal explanation
        _ -> False
    -- RULINGS.md RG5, addition 1 and Scope point 4.
    namedRefusal explanation =
      any edge (physicalItems input) && edgeRefusalPermitted explanation
    -- helper
    edge (Start _ _ _) = True
    -- _temporal-model.md M4-M6, C3; RULINGS.md RG6.
    -- Unreachable in this any: a WellFormed End has an earlier Start,
    -- which already makes any True. Changing this result cannot matter.
    -- Checked by Round12Props.prop_endRequiresStart.
    edge (End _ _ _ _) = True
    edge _ = False
-- Aggregate.md R8; Count.md R11, R13; RULINGS.md RG23.
aggregateRelease ::
  TimeDomain -> RemainingOutput -> Time -> Item key result -> Bool
aggregateRelease domain remaining frontier item =
  validItem domain item
    && case item of
         Interval _ _ start _ -> aggregateStartPermitted domain frontier start
         Start _ _ start -> aggregateStartPermitted domain frontier start
         End _ _ _ end -> endpointTime domain frontier && end <= frontier
         Punctuation time -> punctuationBound domain remaining time
-- _temporal-model.md M4-M6, M22; Aggregate.md Event form.
aggregateCompatible ::
  (Eq key, Eq result) =>
  WellFormed key result -> WellFormed key result -> Bool
aggregateCompatible reference produced = matchClosed closed (logicalEvents reference)
  where
    -- helper
    intervals = [Event key value start end |
      Interval key value start end <- physicalItems produced]
    -- helper
    edges = foldl (flip delete) (logicalEvents produced) intervals
    -- helper
    infinity = infinitySyncTime (domainOf produced)
    -- helper
    closed = intervals ++ [event | event@(Event _ _ _ end) <- edges, end /= infinity]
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
-- Aggregate.md R8; _temporal-model.md M4-M6, M22, M30, M32.
aggregateProduction ::
  (Ord key, Ord result) =>
  RemainingOutput -> Time -> WellFormed key result ->
  WellFormed key result -> Bool
aggregateProduction remaining frontier reference produced =
  domainOf reference == domainOf produced
    && endpointTime domain frontier
    && all (aggregateRelease domain remaining frontier) (physicalItems produced)
    && aggregateCompatible reference produced
    && all (\time -> snapshotAt time reference == snapshotAt time produced)
         [minSyncTime .. frontier - 1]
  where
    -- helper
    domain = domainOf reference
-- helper
aggregateObservedItems :: AggregateObservation key result -> [Item key result]
aggregateObservedItems observation =
  case observation of
    AggregateReturned (Accepted output) -> physicalItems output
    AggregateInterrupted items _ -> items
    _ -> []
-- helper: exact existential quantification.
type AggregateExists key payload result =
  ((WellFormed key payload, AggregateObservation key result) -> Bool) -> Bool
-- RULINGS.md RG23, Consequences; aggregatePermitted supplies call semantics.
aggregateRemaining ::
  (Ord key, Ord payload, Ord result) =>
  AggregateExists key payload result -> AggregateReadings key payload result ->
  AggregateCase -> AggregateCall payload values result fault ->
  WellFormed key payload -> [Item key result] -> RemainingOutput
aggregateRemaining exists readings selectedCase call prefix delivered =
  RemainingOutput [] possible
  where
    -- helper
    possible time = exists $ \(whole, observation) ->
      domainOf whole == domainOf prefix
        && physicalItems prefix `isPrefixOf` physicalItems whole
        && aggregatePermitted readings selectedCase call whole observation
        && delivered `isPrefixOf` aggregateObservedItems observation
        && any (\item -> isData item && syncTime item == time)
             (drop (length delivered) (aggregateObservedItems observation))
