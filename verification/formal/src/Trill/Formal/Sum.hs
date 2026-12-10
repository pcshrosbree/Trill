module Trill.Formal.Sum
  (module Trill.Formal.Sum, module Trill.Formal.SumNumeric) where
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
import Trill.Formal.SumNumeric
import Trill.Formal.Types
import Trill.Formal.Where (FilteredEmptyReading, filteredWindow)
-- Sum.md A8.
data SumSelector payload value fault
  = PureSumSelector (payload -> Either fault (Maybe value))
  | EffectfulSumSelector
-- Sum.md A3, A4, A8; RG31 items 1 and 2, RG32 item 1; RG40, Not decided.
data SumIssue
  = SumSelectorEffects | SumSelectorThrows | SumNullPayload
  | SumResourceLimit | SumArithmeticThrows | SumRequestedExceptionOutput
  deriving (Eq, Show)
-- Sum.md A1.
data SumCuts = SumInputChanges | SumValueChanges
  deriving (Eq, Show)
-- Sum.md A3, A4, A8; RULINGS.md RG5, RG6.
data SumObservation key value
  = SumReturned (Outcome key value)
  | SumInterrupted [Item key value] ErrorExplanation
  deriving (Eq, Show)
-- Sum.md R1-R9, R15, C3, A3, A4, A8;
-- RG27, RG28, RG29, RG30, RG31 items 1 and 2, RG32 item 1, RG39, RG40.
-- Capacity evidence establishes an unholdable sum, partial sum or running
-- value at the supplied key and time. It may vary between input endpoints.
-- No threshold or propagation of an earlier failure is inferred.
-- sumLambdas establishes query/input facts; sumOpen selects remaining readings.
-- SumRequestedExceptionOutput selects nonempty interrupted-output readings:
-- it cannot reject a bare exception or replace it with a successful result.
data SumReadings key payload value fault = SumReadings
  { sumLambdas :: WellFormed key payload -> LambdaStatus
  , sumSelector :: SumSelector payload value fault
  , sumNumeric :: SumNumeric value
  , sumCapacityExceeded :: WellFormed key payload -> key -> Time -> Bool
  , sumNullInput :: payload -> Bool
  , sumCuts :: SumCuts
  , sumPhysical :: [Item key value] -> Bool
  , sumControls :: OutputPunctuationPolicy
  , sumOpen ::
      [SumIssue] -> WellFormed key payload -> SumObservation key value -> Bool
  }
-- Sum.md R3, R8, R9; helper retaining exact multiplicities.
-- Domain: genuine bags with nonnegative multiplicities.
sumSelected ::
  (payload -> Either fault (Maybe value)) ->
  Bag payload -> Either fault [(value, Integer)]
sumSelected selector rows = do
  selected <- traverse select (Map.toList (normalizeBag rows))
  pure [(value, number) | (Just value, number) <- selected]
  where
    -- helper
    select (payload, number) = do
      value <- selector payload
      pure (value, number)
-- Sum.md R1, R3, R8, R9, R15, R16, C3; RG29 part 2, RG31 item 2.
-- Exact Integer specialization; a concrete use separately excludes capacity limits.
sumValues ::
  (payload -> Either fault (Maybe Integer)) ->
  Bag payload -> Either fault Integer
sumValues selector rows = do
  values <- sumSelected selector rows
  pure (sum [value * number | (value, number) <- values])
-- Sum.md R1-R5, R8, R15, R16, C3; RG29 part 2, RG31 item 2.
-- Exact Integer specialization.
sumSnapshot ::
  (Ord key, Ord payload) =>
  (payload -> Either fault (Maybe Integer)) ->
  Bag (key, payload) -> Either fault (Bag (key, Integer))
sumSnapshot selector snapshot = do
  values <- traverse perGroup keys
  pure (Map.fromList [((key, value), 1) | (key, value) <- values])
  where
    -- helper
    keys = Set.toList (Set.fromList
      [key | ((key, _), _) <- Map.toList (normalizeBag snapshot)])
    -- helper
    perGroup key = do
      value <- sumValues selector (keyPart key snapshot)
      pure (key, value)
-- Sum.md A7, R8, C3; Where.md R9, A4.
-- Passing rows use the same numeric readings as the unfiltered relation.
sumFiltered ::
  FilteredEmptyReading -> (payload -> Bool) ->
  (payload -> Either fault (Maybe value)) ->
  SumNumeric value -> Bag payload -> Maybe (Either fault [SumNumber value])
sumFiltered reading predicate selector numeric =
  filteredWindow reading predicate (sumResultOptions selector numeric)
-- Sum.md R3, R8, R9, A3, A4, C3;
-- RG27, RG28, RG29, RG30, RG31 items 1 and 2.
sumResultOptions ::
  (payload -> Either fault (Maybe value)) ->
  SumNumeric value -> Bag payload -> Either fault [SumNumber value]
sumResultOptions selector numeric rows =
  sumNumbers numeric <$> sumSelected selector rows
-- Sum.md A4, decimal comparison; RG30 item 3.
-- Informational comparison is separate from numeric permission.
sumDecimalAssessment ::
  Eq value =>
  (payload -> Either fault (Maybe value)) -> SumNumeric value ->
  (value -> (Integer, Int)) -> Bag payload -> value ->
  Either fault (Maybe (Bool, DecimalVerdict))
sumDecimalAssessment selector numeric decode rows result = do
  selected <- sumSelected selector rows
  let options = sumNumbers numeric selected
  pure (fmap (\verdict -> (SumValue result `elem` options, verdict))
    (sumDecimalVerdict numeric decode selected result))
-- Sum.md R1-R5, R8, R15, R16, A3, A4, C3;
-- RG27, RG28, RG29, RG30; _temporal-model.md M11.
sumSnapshotPermitted ::
  (Ord key, Ord payload, Ord value) =>
  (payload -> Either fault (Maybe value)) -> SumNumeric value ->
  Bag (key, payload) -> Bag (key, value) -> Bool
sumSnapshotPermitted selector numeric before after =
  keys before == keys after && all one (Set.toList (keys before))
  where
    -- helper
    keys rows = Set.fromList
      [key | ((key, _), _) <- Map.toList (normalizeBag rows)]
    -- helper
    one key =
      case (sumResultOptions selector numeric (keyPart key before),
            Map.toList (keyPart key after)) of
        (Right options, [(value, number)]) ->
          number == 1 && SumValue value `elem` options
        _ -> False
-- Sum.md A1, R6, Event form.
sumEventForm ::
  (Eq key, Eq value) =>
  SumCuts -> WellFormed key payload -> WellFormed key value -> Bool
sumEventForm cuts input output =
  all startsAtEndpoint events
    && case cuts of
         SumInputChanges -> all containsNoEndpoint events
         SumValueChanges -> not (any equalNeighbours pairs)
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
-- helper
sumControlTimes :: [Item key payload] -> [Time]
sumControlTimes items = [time | Punctuation time <- items]
-- Sum.md A3, BigInteger resource limit; RG31 item 2, RG32 item 1.
sumResourceAt ::
  SumReadings key payload value fault -> WellFormed key payload ->
  key -> Time -> Bool
sumResourceAt readings input key time =
  sumIsBigInteger (sumNumeric readings)
    && sumCapacityExceeded readings input key time
-- Sum.md A3 part 2; RG31 item 2, RG32 item 1; _temporal-model.md M1.
-- Arbitrary time-indexed capacity evidence requires every concrete time.
-- This finite reference is deliberately not an efficient execution algorithm.
sumTimes ::
  SumReadings key payload value fault -> WellFormed key payload -> [Time]
sumTimes readings input
  | sumIsBigInteger (sumNumeric readings) =
      [minSyncTime .. maxSyncTime (domainOf input)]
  | otherwise = changeTimes input
-- Sum.md A8; A3's BigInteger resource limit; RG31 item 2, RG32 item 1.
-- A known key can have resource evidence during a gap in its live events.
sumIssues ::
  (Ord key, Ord payload) =>
  SumReadings key payload value fault -> WellFormed key payload -> [SumIssue]
sumIssues readings input =
  [SumNullPayload | any (sumNullInput readings) payloads]
    ++ [SumResourceLimit | or
         [sumResourceAt readings input key time |
           time <- sumTimes readings input, key <- keys]]
    ++ case sumSelector readings of
         EffectfulSumSelector -> [SumSelectorEffects]
         PureSumSelector selector ->
           [SumSelectorThrows | any throws (map selector payloads)]
  where
    -- helper
    payloads = [payload | Event _ payload _ _ <- logicalEvents input]
    -- helper
    keys = Set.toList (Set.fromList
      [key | Event key _ _ _ <- logicalEvents input])
    -- helper
    throws (Left _) = True
    throws _ = False
-- Sum.md A3, A4, A8: selector failure is not arithmetic failure.
sumMayFail ::
  (Ord key, Ord payload, Eq value) =>
  (payload -> Either fault (Maybe value)) -> SumNumeric value ->
  WellFormed key payload -> Bool
sumMayFail selector numeric input =
  or [case sumResultOptions selector numeric (keyPart key rows) of
        Right options -> SumArithmeticFailure `elem` options
        Left _ -> False
     | time <- changeTimes input, Just rows <- [snapshotAt time input]
     , key <- Set.toList (Set.fromList [k | ((k, _), _) <- Map.toList rows])]
-- Sum.md R2, R5, R15, C3, Event form; RG28.
-- Even open successful observations respect known all-null values.
sumNumericShape ::
  (Ord key, Ord payload, Ord value) =>
  (payload -> Either fault (Maybe value)) -> value ->
  WellFormed key payload -> WellFormed key value -> Bool
sumNumericShape selector zero input output =
  domainOf input == domainOf output && all check times
  where
    -- helper
    times = Set.toList (Set.fromList (changeTimes input ++ changeTimes output))
    -- helper
    check time =
      case (snapshotAt time input, snapshotAt time output) of
        (Just before, Just after) ->
          let keys = Set.fromList [key | ((key, _), _) <- Map.toList before]
              outputKeys = Set.fromList [key | ((key, _), _) <- Map.toList after]
              -- helper
              one key =
                let result = keyPart key after
                    allNull = all selectedNull (Map.keys (keyPart key before))
                in bagSize result == 1
                     && (not allNull || result == Map.singleton zero 1)
          in outputKeys == keys && all one (Set.toList keys)
        -- _temporal-model.md M1, M8; RULINGS.md RG6.
        -- Unreachable: equal valid domains make both change-time lookups Just.
        -- Checked by Round12Props.prop_batch3LookupsTotal and
        -- GuardProps.prop_wellFormedLookupsTotal.
        _ -> False
    -- helper
    selectedNull payload =
      case selector payload of
        Right Nothing -> True
        _ -> False
-- Sum.md R2, R5, R16, A8, Event form; _temporal-model.md M1, M12.
sumSelectorShape ::
  (Ord key, Ord payload, Ord value) =>
  WellFormed key payload -> WellFormed key value -> Bool
sumSelectorShape input output =
  domainOf input == domainOf output && all check times
  where
    -- helper
    times = Set.toList (Set.fromList (changeTimes input ++ changeTimes output))
    -- helper
    check time =
      case (snapshotAt time input, snapshotAt time output) of
        (Just before, Just after) ->
          Map.fromList [(key, 1 :: Integer) | ((key, _), _) <- Map.toList before]
            == Map.fromListWith (+)
                 [(key, n) | ((key, _), n) <- Map.toList after]
        -- _temporal-model.md M1, M8; RULINGS.md RG6.
        -- Unreachable: equal valid domains make both change-time lookups Just.
        -- Checked by Round12Props.prop_batch3LookupsTotal and
        -- GuardProps.prop_wellFormedLookupsTotal.
        _ -> False
-- Sum.md A8; RULINGS.md RG40, Not decided.
-- A bare requested exception is required in either no-output representation.
-- Only nonempty interrupted output requires the partial-output reading.
sumIsLambdaException ::
  (SumObservation key value -> Bool) -> SumObservation key value -> Bool
sumIsLambdaException partialAllowed observation =
  case observation of
    SumReturned (Failed explanation) -> lambdaException explanation
    SumInterrupted items explanation ->
      lambdaException explanation && (null items || partialAllowed observation)
    _ -> False
-- Sum.md R1-R9, R15, R16, C3, A1-A4, A8;
-- RG5, RG6, RG27, RG28, RG29, RG30, RG31 items 1 and 2, RG32 item 1;
-- RULINGS.md RG39, RG40: unspecified cases bypass ordinary output constraints.
sumPermitted ::
  (Ord key, Ord payload, Ord value) =>
  SumReadings key payload value fault -> WellFormed key payload ->
  SumObservation key value -> Bool
sumPermitted readings input observation
  | refusal = True
  | Just allowed <- lambdaDecision (sumLambdas readings input)
      (sumIsLambdaException
        (sumOpen readings [SumRequestedExceptionOutput] input) observation) = allowed
  | not (null issues) = openExceptional
  | otherwise =
      case sumSelector readings of
        EffectfulSumSelector -> openExceptional
        PureSumSelector selector ->
          case observation of
            SumReturned (Accepted output) ->
              domainOf input == domainOf output
                && all (check selector output) (times output)
                && formAndControls output
            SumReturned (Failed _) -> arithmeticFailure selector
            SumInterrupted _ _ -> arithmeticFailure selector
            _ -> False
  where
    -- helper
    issues = sumIssues readings input
    -- helper
    times output =
      Set.toList (Set.fromList (sumTimes readings input ++ changeTimes output))
    -- Sum.md A3, A4.
    arithmeticFailure selector =
      sumMayFail selector (sumNumeric readings) input
        && sumOpen readings [SumArithmeticThrows] input observation
    -- Sum.md A8, R2, R15, R16, C3; RG6, RG28, RG31 item 2, RG32 item 1.
    openExceptional =
      sumOpen readings issues input observation
        && case observation of
             SumReturned (Accepted output) ->
               formAndControls output
                 && case sumSelector readings of
                      EffectfulSumSelector -> sumSelectorShape input output
                      PureSumSelector selector ->
                        sumNumericShape selector
                          (sumNumericZero (sumNumeric readings)) input output
                          && (any (/= SumResourceLimit) issues
                              || all (check selector output) (times output))
             SumReturned (Failed _) -> True
             SumInterrupted _ _ -> True
             _ -> False
    -- Sum.md A3 part 2; RG31 item 2, RG32 item 1: retain unaffected snapshots.
    known time = Map.filterWithKey
      (\(key, _) _ -> not (sumResourceAt readings input key time))
    -- helper
    check selector output time =
      case (snapshotAt time input, snapshotAt time output) of
        (Just before, Just after) ->
          sumSnapshotPermitted selector (sumNumeric readings)
            (known time before) (known time after)
        -- _temporal-model.md M1, M8, M29; Sum.md A3;
        -- RULINGS.md RG31 item 2, RG32 item 1.
        -- Unreachable: the normal guard or preceding sumNumericShape
        -- establishes equal valid domains. sumTimes and output changes
        -- are concrete, so both lookups are Just.
        -- Checked by Round12Props.prop_batch3LookupsTotal and
        -- GuardProps.prop_wellFormedLookupsTotal.
        _ -> False
    -- Sum.md A1, A2, R6; _temporal-model.md MA4.
    formAndControls output =
      sumEventForm (sumCuts readings) input output
        && sumPhysical readings (filter isData (physicalItems output))
        && punctuationsPermitted (domainOf input) (sumControls readings)
             [sumControlTimes (physicalItems input)]
             (sumControlTimes (physicalItems output))
    -- RULINGS.md RG5, addition 1 and Scope points 1, 4; RG40, Overrides.
    -- Empty interrupted output and Failed carry the same independent refusal.
    -- Nonempty interrupted evidence is not a bare refusal.
    refusal =
      case observation of
        SumReturned (Failed explanation) -> namedRefusal explanation
        SumInterrupted items explanation ->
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
-- Sum.md R11; Count.md R11, R13; RULINGS.md RG23.
sumRelease :: TimeDomain -> RemainingOutput -> Time -> Item key value -> Bool
sumRelease domain remaining frontier item =
  validItem domain item
    && case item of
         Interval _ _ start _ -> aggregateStartPermitted domain frontier start
         Start _ _ start -> aggregateStartPermitted domain frontier start
         End _ _ _ end -> endpointTime domain frontier && end <= frontier
         Punctuation time -> punctuationBound domain remaining time
-- _temporal-model.md M4-M6, M22; Sum.md Event form.
sumCompatible ::
  (Eq key, Eq value) =>
  WellFormed key value -> WellFormed key value -> Bool
sumCompatible reference produced = matchClosed closed (logicalEvents reference)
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
-- Sum.md R11; _temporal-model.md M4-M6, M22, M30, M32.
sumProduction ::
  (Ord key, Ord value) =>
  RemainingOutput -> Time -> WellFormed key value -> WellFormed key value -> Bool
sumProduction remaining frontier reference produced =
  domainOf reference == domainOf produced
    && endpointTime domain frontier
    && all (sumRelease domain remaining frontier) (physicalItems produced)
    && sumCompatible reference produced
    && all (\time -> snapshotAt time reference == snapshotAt time produced)
         [minSyncTime .. frontier - 1]
  where
    -- helper
    domain = domainOf reference
-- helper
sumObservedItems :: SumObservation key value -> [Item key value]
sumObservedItems observation =
  case observation of
    SumReturned (Accepted output) -> physicalItems output
    SumInterrupted items _ -> items
    _ -> []
-- helper: exact existential quantification.
type SumExists key payload value =
  ((WellFormed key payload, SumObservation key value) -> Bool) -> Bool
-- RULINGS.md RG23, Consequences; sumPermitted supplies operator semantics.
sumRemaining ::
  (Ord key, Ord payload, Ord value) =>
  SumExists key payload value -> SumReadings key payload value fault ->
  WellFormed key payload -> [Item key value] -> RemainingOutput
sumRemaining exists readings prefix delivered = RemainingOutput [] possible
  where
    -- helper
    possible time = exists $ \(whole, observation) ->
      domainOf whole == domainOf prefix
        && physicalItems prefix `isPrefixOf` physicalItems whole
        && sumPermitted readings whole observation
        && delivered `isPrefixOf` sumObservedItems observation
        && any (\item -> isData item && syncTime item == time)
             (drop (length delivered) (sumObservedItems observation))
