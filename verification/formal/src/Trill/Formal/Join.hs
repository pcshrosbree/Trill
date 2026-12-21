module Trill.Formal.Join where

import Data.Either (isLeft)
import Data.List ((\\), isPrefixOf)
import qualified Data.Map.Strict as Map
import qualified Data.Set as Set
import Trill.Formal.Contracts
  ( OutputPunctuationPolicy, binaryItemReleasePermitted
  , punctuationsPermitted )
import Trill.Formal.Encoding
import Trill.Formal.Lambda
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- Join.md J1-J3, R5, R6, R15, A1, A8; RULINGS.md RG46.
-- Owner ruling 2026-12-08 ~18:24, term D: explicit key equality.
-- The supplied equality is an established equivalence relation.
-- The last argument classifies null keys; it does not select equality.
data JoinCondition left right joinKey fault
  = JoinEqui
      (left -> Either fault joinKey)
      (right -> Either fault joinKey)
      (joinKey -> joinKey -> Bool)
      (joinKey -> Bool)
  | JoinCross

-- Join.md A7; RULINGS.md RG40, RG47.
data JoinObservation key result
  = JoinReturned (Outcome key result)
  | JoinInterrupted [Item key result] ErrorExplanation
  deriving (Eq, Show)

-- Join.md A4, A6, A7; RULINGS.md RG39, RG40.
-- Purity and null classifiers are facts, not freely selectable readings.
-- Order and control relations retain the unresolved permitted sets.
data JoinReadings key left right result = JoinReadings
  { joinLambdas ::
      WellFormed key left -> WellFormed key right -> LambdaStatus
  , joinPure :: Bool
  , joinNullLeft :: left -> Bool
  , joinNullRight :: right -> Bool
  , joinControls :: OutputPunctuationPolicy
  , joinOrder ::
      [Item key left] -> [Item key right] -> [Item key result] -> Bool
  , joinPartial :: JoinObservation key result -> Bool
  }

-- Join.md Event form.
data JoinForm = JoinInterval | JoinEdges
  deriving (Eq, Show)

-- Join.md R1-R4, A7; owner ruling 2026-12-08 ~18:24, term B, rows J4-J6.
data JoinPiece key result
  = JoinExact (Event key result) JoinForm
  | JoinWaived key Time Time
  deriving (Eq, Show)

-- Join.md R5, R6, R15, A7; owner ruling 2026-12-08 ~18:24, rows J4-J6.
data JoinTest = JoinMatches | JoinRejects | JoinOpen
  deriving (Eq, Show)

-- helper: retain one form tag for every logical occurrence.
joinTagged ::
  (Eq key, Eq payload) =>
  WellFormed key payload -> [(Event key payload, JoinForm)]
joinTagged input =
  [(event, JoinInterval) | event <- intervals]
    ++ [(event, JoinEdges) | event <- logicalEvents input \\ intervals]
  where
    -- helper
    intervals =
      [Event key value start end |
        Interval key value start end <- physicalItems input]

-- Join.md R5, R6, R15, A7; owner ruling 2026-12-08 ~18:24, rows J4-J6.
joinTest ::
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault -> left -> right -> JoinTest
joinTest readings condition left right
  | joinNullLeft readings left || joinNullRight readings right = JoinOpen
  | otherwise =
      case condition of
        JoinCross -> JoinMatches
        JoinEqui leftKey rightKey equal isNull ->
          case (leftKey left, rightKey right) of
            (Right a, Right b)
              | isNull a && isNull b -> JoinOpen
              | equal a b -> JoinMatches
              | otherwise -> JoinRejects
            _ -> JoinOpen

-- Join.md R1-R9, R15, Event form, A7.
-- Owner ruling 2026-12-08 ~18:24, term B, rows J4-J7.
joinPieces ::
  (Eq key, Eq left, Eq right) =>
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right -> [JoinPiece key result]
joinPieces readings condition selector left right = concat
  [ one key a b start end leftForm rightForm
  | (Event key a ls le, leftForm) <- joinTagged left
  , (Event other b rs re, rightForm) <- joinTagged right
  , key == other
  , let start = max ls rs
  , let end = min le re
  , start < end
  ]
  where
    -- helper
    one key a b start end leftForm rightForm =
      case joinTest readings condition a b of
        JoinRejects -> []
        JoinOpen -> [JoinWaived key start end]
        JoinMatches ->
          case selector a b of
            Left _ -> [JoinWaived key start end]
            Right value ->
              [JoinExact (Event key value start end)
                (if leftForm == JoinInterval && rightForm == JoinInterval
                   then JoinInterval else JoinEdges)]

-- helper
joinPayloads :: WellFormed key payload -> [payload]
joinPayloads input =
  [value | item <- physicalItems input, Just value <- [itemPayload item]]

-- Join.md R5, R6, R15; owner ruling 2026-12-08 ~19:37, row E.
-- This tests selector eligibility, not the null-key output waiver.
joinConditionHolds ::
  JoinCondition left right joinKey fault -> left -> right -> Bool
joinConditionHolds JoinCross _ _ = True
joinConditionHolds (JoinEqui leftKey rightKey equal _) left right =
  case (leftKey left, rightKey right) of
    (Right a, Right b) -> equal a b
    _ -> False

-- Join.md R1-R3, A7; owner rulings 2026-12-08 ~18:24, term B, rows J4, J5,
-- and 2026-12-08 ~19:37, row E.
-- Key selectors may receive any input payload. The result selector receives
-- only a pair that satisfies grouping, overlap and the join condition.
joinMayFail ::
  Eq key =>
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right -> Bool
joinMayFail readings condition selector left right =
  any (joinNullLeft readings) ls
    || any (joinNullRight readings) rs
    || keyFailure
    || or [isLeft (selector a b) |
             Event key a lsTime le <- logicalEvents left,
             Event other b rsTime re <- logicalEvents right,
             key == other,
             max lsTime rsTime < min le re,
             joinConditionHolds condition a b]
  where
    -- helper
    ls = joinPayloads left
    -- helper
    rs = joinPayloads right
    -- helper
    keyFailure =
      case condition of
        JoinCross -> False
        JoinEqui leftKey rightKey _ _ ->
          any (isLeft . leftKey) ls || any (isLeft . rightKey) rs

-- Join.md R3, Event form.
joinExactItems :: TimeDomain -> [JoinPiece key result] -> [Item key result]
joinExactItems domain = concatMap encode
  where
    -- helper
    encode (JoinWaived _ _ _) = []
    encode (JoinExact event form) =
      case form of
        JoinInterval -> asIntervals [event]
        JoinEdges -> asEdges domain [event]

-- helper: multiplicity-preserving inclusion.
joinSubbag :: Ord value => Bag value -> Bag value -> Bool
joinSubbag required actual =
  all (\(value, number) -> number <= bagCount value actual)
    (Map.toList required)

-- Join.md R4, R7, R8; owner ruling 2026-12-08 ~18:24, term B, rows J4-J6.
-- Subtract exact contributions before counting arbitrary residual elements.
joinSnapshotPermitted ::
  (Ord key, Ord result) =>
  [JoinPiece key result] -> Time -> Bag (key, result) -> Bool
joinSnapshotPermitted pieces time actual =
  all (>= 0) (Map.elems residual)
    && all within (Map.toList residualCounts)
  where
    -- helper
    exact = bag
      [(key, value) | JoinExact (Event key value start end) _ <- pieces,
                       start <= time, time < end]
    -- helper
    residual = normalizeBag (Map.unionWith (+) actual (Map.map negate exact))
    -- helper
    residualCounts = Map.fromListWith (+)
      [(key, number) | ((key, _), number) <- Map.toList residual]
    -- helper
    capacity = Map.fromListWith (+)
      [(key, 1 :: Integer) | JoinWaived key start end <- pieces,
                            start <= time, time < end]
    -- helper
    within (key, number) = number <= Map.findWithDefault 0 key capacity

-- helper
joinControlTimes :: WellFormed key payload -> [Time]
joinControlTimes input = [time | Punctuation time <- physicalItems input]

-- Join.md R1-R12, R15, Event form, A4, A6.
-- Owner ruling 2026-12-08 ~18:24, term B.
joinOutputPermitted ::
  (Ord key, Ord left, Ord right, Ord result) =>
  JoinReadings key left right result -> [JoinPiece key result] ->
  WellFormed key left -> WellFormed key right ->
  WellFormed key result -> Bool
joinOutputPermitted readings pieces left right output =
  domainOf left == domainOf right
    && domainOf left == domainOf output
    && all check times
    && joinSubbag (bag (joinExactItems (domainOf left) pieces))
         (bag (filter isData (physicalItems output)))
    && punctuationsPermitted (domainOf left) (joinControls readings)
         [joinControlTimes left, joinControlTimes right] (joinControlTimes output)
    && joinOrder readings
         (physicalItems left) (physicalItems right) (physicalItems output)
  where
    -- helper
    times = Set.toList (Set.fromList
      (changeTimes left ++ changeTimes right ++ changeTimes output))
    -- helper
    check time =
      case snapshotAt time output of
        Just actual -> joinSnapshotPermitted pieces time actual
        -- helper: the compiler requires the Nothing case. Both domain
        -- equalities above, and changeTimes' concrete-time filter, keep
        -- every call reaching check from this case.
        Nothing -> False

-- RULINGS.md RG5.
joinHasEdges :: WellFormed key payload -> Bool
joinHasEdges input = any edge (physicalItems input)
  where
    -- helper
    edge (Start _ _ _) = True
    -- RULINGS.md RG5: an operator may refuse edge input with a named cause.
    edge (End _ _ _ _) = True
    edge _ = False

-- Join.md A7; RULINGS.md RG40, RG47.
-- Owner ruling 2026-12-08 ~18:24, term B.
joinFailureAllowed ::
  (JoinObservation key result -> Bool) -> JoinObservation key result -> Bool
joinFailureAllowed partial observation =
  case observation of
    JoinReturned (Failed _) -> True
    JoinInterrupted items _ -> null items || partial observation
    _ -> False

-- RULINGS.md RG40: a requested failure cannot become an Accepted outcome.
joinException ::
  (JoinObservation key result -> Bool) -> JoinObservation key result -> Bool
joinException partial observation =
  case observation of
    JoinReturned (Failed explanation) -> lambdaException explanation
    JoinInterrupted items explanation ->
      lambdaException explanation && (null items || partial observation)
    _ -> False

-- Join.md J1-J3, R1-R12, R15, A4, A6, A7; RULINGS.md RG5, RG6, RG39, RG40.
-- Owner rulings 2026-12-08 ~18:24, term B, rows J3-J7, and ~19:37, row E.
joinPermitted ::
  (Ord key, Ord left, Ord right, Ord result) =>
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right ->
  JoinObservation key result -> Bool
joinPermitted readings condition selector left right observation
  | refusal = True
  | Just allowed <- lambdaDecision (joinLambdas readings left right)
      (joinException (joinPartial readings) observation) = allowed
  | not (joinPure readings) = True
  | otherwise =
      case observation of
        JoinReturned (Accepted output) ->
          joinOutputPermitted readings
            (joinPieces readings condition selector left right) left right output
        _ ->
          joinMayFail readings condition selector left right
            && joinFailureAllowed (joinPartial readings) observation
  where
    -- RULINGS.md RG5: independent bare refusal, as in the settled layers.
    refusal =
      (joinHasEdges left || joinHasEdges right)
        && case observation of
             JoinReturned (Failed explanation) -> edgeRefusalPermitted explanation
             JoinInterrupted items explanation ->
               null items && edgeRefusalPermitted explanation
             _ -> False

-- Join.md J2, R12, A3: R12 resolves the hint's logical effect.
joinWithHintPermitted ::
  (Ord key, Ord left, Ord right, Ord result) =>
  hint -> JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right ->
  JoinObservation key result -> Bool
joinWithHintPermitted _ = joinPermitted

-- Join.md R13.
linqJoinPermitted ::
  (Ord key, Ord left, Ord right, Ord result) =>
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right ->
  JoinObservation key result -> Bool
linqJoinPermitted = joinPermitted

-- Join.md Event form.
data JoinInputForm = OnlyStartInputs | ArbitraryInputs
  deriving (Eq, Show)

-- Join.md Event form.
joinInputForm ::
  WellFormed key left -> WellFormed key right -> JoinInputForm
joinInputForm left right
  | all startOrControl (physicalItems left)
      && all startOrControl (physicalItems right) = OnlyStartInputs
  | otherwise = ArbitraryInputs
  where
    -- helper
    startOrControl (Start _ _ _) = True
    startOrControl (Punctuation _) = True
    startOrControl _ = False

-- Join.md R14, A6, Event form; _temporal-model.md M32.
-- Owner ruling 2026-12-08, round 6 row J.
-- A computed possibility, never a caller-supplied provenance fact.
data JoinPartner = StoredStartEdge | StoredInterval
  deriving (Eq, Show)

-- Join.md R1-R3, R14, A6, Event form; _temporal-model.md M32.
-- Owner ruling 2026-12-08, round 6 row J.
-- Match a start to every eligible pair that could produce it.
-- Equal output items retain all possible pair associations. Waived outputs
-- have no established association and impose no additional release delay.
joinPartners ::
  (Eq key, Eq left, Eq right, Eq result) =>
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right ->
  Item key result -> [JoinPartner]
joinPartners readings condition selector left right item =
  case item of
    Start outputKey outputValue outputStart -> concat
      [ candidates a b ls rs start end leftForm rightForm outputValue outputStart
      | (Event key a ls le, leftForm) <- joinTagged left
      , (Event other b rs re, rightForm) <- joinTagged right
      , key == other, key == outputKey
      , let start = max ls rs
      , let end = min le re
      , start < end
      ]
    -- helper: the compiler requires the non-Start case. joinRelease's
    -- Start branch guards its demand for partners, excluding this case
    -- there. Direct calls with other items do reach it and return [].
    _ -> []
  where
    -- helper
    candidates a b ls rs start end leftForm rightForm value time =
      case joinTest readings condition a b of
        JoinRejects -> []
        JoinOpen -> unknown start end time
        JoinMatches ->
          case selector a b of
            Left _ -> unknown start end time
            Right result
              | result == value && time == start
                  && (leftForm == JoinEdges || rightForm == JoinEdges) ->
                  if ls < rs then [stored leftForm]
                  else if rs < ls then [stored rightForm]
                  else [stored leftForm, stored rightForm]
              | otherwise -> []
    -- helper
    unknown start end time
      | start <= time && time < end = [StoredStartEdge, StoredInterval]
      | otherwise = []
    -- helper
    stored JoinInterval = StoredInterval
    stored JoinEdges = StoredStartEdge

-- Join.md R14, Event form, A6; _temporal-model.md M1, M32; RULINGS.md RG23.
-- Owner rulings 2026-12-08 ~19:37, row F; round 6 row J; round 7 row Q1.
-- Unsettled provenance admits release; binary progress still applies.
joinRelease ::
  (Eq key, Eq left, Eq right, Eq result) =>
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right ->
  RemainingOutput -> Time -> Time -> Item key result -> Bool
joinRelease readings condition selector left right remaining
    leftFrontier rightFrontier item =
  domainOf left == domainOf right
    && binaryItemReleasePermitted (domainOf left) remaining
         leftFrontier rightFrontier item
    && case item of
         Start _ _ start ->
           joinInputForm left right /= ArbitraryInputs
             || null partners || StoredInterval `elem` partners
             || start < min leftFrontier rightFrontier
         _ -> True
  where
    -- helper
    partners = joinPartners readings condition selector left right item

-- Join.md R14, Event form; _temporal-model.md M1, M22, M30, M32.
-- Owner ruling 2026-12-08, round 6 row J; round 7 row Q1.
-- Reference is an independently permitted complete result of these inputs.
-- Equal items use the candidate pair relation, never an occurrence-index fact.
joinProduction ::
  (Ord key, Ord left, Ord right, Ord result) =>
  JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right ->
  RemainingOutput -> Time -> Time ->
  WellFormed key result -> WellFormed key result -> Bool
joinProduction readings condition selector left right remaining
    leftFrontier rightFrontier reference produced =
  domainOf left == domainOf right
    && domainOf left == domainOf reference
    && domainOf reference == domainOf produced
    && endpointTime domain leftFrontier
    && endpointTime domain rightFrontier
    && and [joinRelease readings condition selector left right remaining
              leftFrontier rightFrontier item |
              item <- physicalItems produced]
    && joinSubbag (bag (filter isData (physicalItems produced)))
         (bag (filter isData (physicalItems reference)))
    && all (\time -> snapshotAt time reference == snapshotAt time produced)
         [minSyncTime .. min leftFrontier rightFrontier - 1]
  where
    -- helper
    domain = domainOf reference

-- helper
joinObservedItems :: JoinObservation key result -> [Item key result]
joinObservedItems observation =
  case observation of
    JoinReturned (Accepted output) -> physicalItems output
    JoinInterrupted items _ -> items
    _ -> []

-- helper: exact existential quantification over continuations, not sampling.
type JoinExists key left right result =
  ((WellFormed key left, WellFormed key right,
    JoinObservation key result) -> Bool) -> Bool

-- RULINGS.md RG23, Consequences; Join.md A4.
joinRemaining ::
  (Ord key, Ord left, Ord right, Ord result) =>
  JoinExists key left right result -> JoinReadings key left right result ->
  JoinCondition left right joinKey fault ->
  (left -> right -> Either fault result) ->
  WellFormed key left -> WellFormed key right ->
  [Item key result] -> RemainingOutput
joinRemaining exists readings condition selector left right delivered =
  RemainingOutput [] possible
  where
    -- helper
    possible time = exists $ \(wholeLeft, wholeRight, observation) ->
      domainOf wholeLeft == domainOf left
        && domainOf wholeRight == domainOf right
        && physicalItems left `isPrefixOf` physicalItems wholeLeft
        && physicalItems right `isPrefixOf` physicalItems wholeRight
        && joinPermitted readings condition selector
             wholeLeft wholeRight observation
        && delivered `isPrefixOf` joinObservedItems observation
        && any (\item -> isData item && syncTime item == time)
             (drop (length delivered) (joinObservedItems observation))
