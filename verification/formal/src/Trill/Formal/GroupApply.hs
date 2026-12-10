{-# LANGUAGE GADTs #-}
module Trill.Formal.GroupApply where

import Data.Either (isLeft)
import Data.List ((\\), nub, sort)
import qualified Data.Map.Strict as Map
import qualified Data.Set as Set
import Data.Word (Word64)
import qualified Trill.Formal.Aggregate as Aggregate
import Trill.Formal.Contracts (OutputPunctuationPolicy, punctuationsPermitted)
import qualified Trill.Formal.Count as Count
import Trill.Formal.Encoding
import Trill.Formal.Lambda
import Trill.Formal.Model
import Trill.Formal.Punctuation
import qualified Trill.Formal.Sum as Sum
import Trill.Formal.Types

-- GroupApply.md R1-R5, A1; RULINGS.md RG46.
-- Owner ruling 2026-12-08 ~18:24, term D.
-- A sorted class of actual key values represents one equivalence-class key.
-- The outer component is Empty. Eq/Ord compare these quotient keys.
type Grouped key payload = WellFormed ((), [key]) payload

-- GroupApply.md G1, G2, R6, R7.
data GroupProjection key bind result fault where
  GroupProject ::
    (key -> bind -> Either fault result) ->
    GroupProjection key bind result fault
  GroupKeep :: GroupProjection key bind bind fault

-- GroupApply.md R6, R7.
projectGroup ::
  GroupProjection key bind result fault -> key -> bind -> Either fault result
projectGroup (GroupProject selector) = selector
projectGroup GroupKeep = \_ value -> Right value

-- GroupApply.md G1, G2, R6, R7, A1.
-- Owner ruling 2026-12-08 ~18:24, row G5b; round 6 rows H, I.
groupUsesKey :: GroupProjection key bind result fault -> Bool
groupUsesKey (GroupProject _) = True
groupUsesKey GroupKeep = False

-- GroupApply.md A4, A5; RULINGS.md RG40, RG47.
data GroupObservation result
  = GroupReturned (Outcome () result)
  | GroupInterrupted [Item () result] ErrorExplanation
  deriving (Eq, Show)

-- GroupApply.md R3, R4; sub-query outcome supplied by its own definition.
data SubObservation key bind
  = SubReturned (Outcome ((), [key]) bind)
  | SubInterrupted [Item ((), [key]) bind] ErrorExplanation
  deriving (Eq, Show)

-- GroupApply.md R3, R4.
-- A deterministic applyFunc has a singleton denotation. Relations also retain
-- every result admitted by a settled sub-query's readings.
type Apply key payload bind = Grouped key payload -> SubObservation key bind -> Bool

-- helper: exact existential quantification over the sub-query's outcomes.
type SubExists key bind = (SubObservation key bind -> Bool) -> Bool

-- GroupApply.md R17, A6; owner ruling 2026-12-08 ~18:45, row G9,
-- and term C's several-aggregate fallback confirmed for round 4 row A.
data GroupFlavor = ApplyForm | AggregateForm | AggregateManyForm
  deriving (Eq, Show)

-- GroupApply.md A1-A6, R16, R17; RULINGS.md RG39, RG40.
-- Owner rulings 2026-12-08 ~18:24, rows G3, G5-G7; ~18:45, row G9;
-- and ~19:37, rows D, E; round 6 rows H, I.
-- Equality, scope, purity and null classifiers are established facts.
-- groupPure covers user functions other than the outer result selector;
-- groupResultPure is consulted only when a result selector is present.
-- Separating them bounds the several-aggregate impurity fallback to calls
-- with an eligible merger pair. groupAggregatePhysical supplies A6's relation.
data GroupReadings key payload bind result = GroupReadings
  { groupLambdas :: WellFormed () payload -> LambdaStatus
  , groupPure :: Bool
  , groupResultPure :: Bool
  , groupFromParameter :: Bool
  , groupStateLocal :: Bool
  , groupEquality :: key -> key -> Bool
  , groupNullKey :: key -> Bool
  , groupNullInput :: payload -> Bool
  , groupNullSub :: bind -> Bool
  , groupNullResult :: result -> Bool
  , groupMatching :: Matching payload
  , groupControls :: OutputPunctuationPolicy
  , groupOrder :: [Item () result] -> Bool
  , groupAggregatePhysical :: [Item () result] -> Bool
  , groupPartial :: GroupObservation result -> Bool
  }

-- GroupApply.md Event form.
data GroupForm = GroupInterval | GroupEdges
  deriving (Eq, Show)

-- GroupApply.md R6-R8, A1, A4; owner rulings 2026-12-08 ~18:24,
-- term B, rows G2b, G5b, and ~19:37, rows B, D.
data GroupPiece result
  = GroupExact (Event () result) GroupForm
  | GroupValues Time Time GroupForm
  | GroupOptional Time Time
  deriving (Eq, Show)

-- helper
groupPayloads :: WellFormed outer payload -> [payload]
groupPayloads input =
  [value | item <- physicalItems input, Just value <- [itemPayload item]]

-- GroupApply.md R1, A1.
groupKeys :: (payload -> Either fault key) -> WellFormed () payload -> [key]
groupKeys selector source =
  [key | value <- groupPayloads source, Right key <- [selector value]]

-- GroupApply.md R1, R4, A1; owner ruling 2026-12-08 ~18:24, term D.
groupClass :: Ord key => (key -> key -> Bool) -> [key] -> key -> [key]
groupClass equal keys key = sort (nub (filter (equal key) keys))

-- GroupApply.md R1, R2, R4, R5; _temporal-model.md MA8.
-- All physical items, including every punctuation, retain their order/time.
-- The logical-witness check retains the source's chosen edge interpretation.
groupInputs ::
  (Ord key, Ord payload) =>
  GroupReadings key payload bind result -> (payload -> Either fault key) ->
  WellFormed () payload -> [Grouped key payload]
groupInputs readings selector source =
  case traverse rekey (physicalItems source) of
    Left _ -> []
    Right items ->
      [input | input <- interpretations (domainOf source)
                   (groupMatching readings) items,
               bag (logicalEvents input) == bag expected]
  where
    -- helper
    keys = groupKeys selector source
    -- helper
    quotient key = ((), groupClass (groupEquality readings) keys key)
    -- helper
    rekey item =
      case item of
        Interval () value start end ->
          (\key -> Interval (quotient key) value start end) <$> selector value
        Start () value start ->
          (\key -> Start (quotient key) value start) <$> selector value
        End () value start end ->
          (\key -> End (quotient key) value start end) <$> selector value
        Punctuation time -> Right (Punctuation time)
    -- helper
    expected =
      [Event (quotient key) value start end |
        Event () value start end <- logicalEvents source,
        Right key <- [selector value]]

-- helper
groupTagged ::
  (Eq key, Eq payload) =>
  WellFormed key payload -> [(Event key payload, GroupForm)]
groupTagged input =
  [(event, GroupInterval) | event <- intervals]
    ++ [(event, GroupEdges) | event <- logicalEvents input \\ intervals]
  where
    -- helper
    intervals = [Event key value start end |
      Interval key value start end <- physicalItems input]

-- GroupApply.md R6-R8, A1, A4; RULINGS.md RG40.
-- Owner rulings 2026-12-08 ~18:24, rows G2b, G5, G5b, G10;
-- ~18:45, row G9; ~19:37, rows B, D, E; round 6 rows H, I, K.
-- G2 has no result-selector waiver. Under G1 an event waiver precedes
-- G5b's mandatory value-only slot. The throw guard covers every key.
groupPieces ::
  (Ord key, Eq bind) =>
  GroupReadings key payload bind result ->
  GroupProjection key bind result fault -> Grouped key bind -> [GroupPiece result]
groupPieces readings projection sub = concatMap one (groupTagged sub)
  where
    -- helper
    one (Event ((), keys) value start end, form)
      | any (groupNullKey readings) keys = []
      | groupUsesKey projection
          && (groupNullSub readings value
                || any (isLeft . (\key -> projectGroup projection key value)) keys) =
          [GroupOptional start end]
      | groupUsesKey projection && length keys > 1 =
          [GroupValues start end form]
      | otherwise =
          -- helper: the comprehension supplies total empty-list and
          -- non-Right handling; no incomplete case needs adding.
          -- groupInputs produces nonempty classes for an equivalence
          -- relation, and groupKnown excludes other classes on the
          -- groupPermitted path. Direct calls can supply an empty class.
          -- The earlier throw guard excludes Left for GroupProject;
          -- projectGroup GroupKeep always returns Right.
          [GroupExact (Event () result start end) form |
            key <- take 1 keys, Right result <- [projectGroup projection key value]]

-- helper: all occurrence removals, without choosing a preferred match.
groupRemovals :: [value] -> [(value, [value])]
groupRemovals [] = []
groupRemovals (value : rest) =
  (value, rest) : [(chosen, value : remaining) |
                   (chosen, remaining) <- groupRemovals rest]

-- GroupApply.md R6-R8, Event form, A1.
-- Owner ruling 2026-12-08 ~18:24, row G5b.
groupShape :: Eq result =>
  [GroupPiece result] -> [(Event () result, GroupForm)] -> Bool
groupShape pieces actual = assign pieces actual
  where
    -- helper
    assign [] _ = True
    assign (GroupOptional _ _ : rest) candidates = assign rest candidates
    assign (piece : rest) candidates =
      any (\(candidate, remaining) -> matches piece candidate
             && assign rest remaining) (groupRemovals candidates)
    -- helper
    matches (GroupExact event form) (other, otherForm) =
      event == other && form == otherForm
    matches (GroupValues start end form) (Event () _ begin finish, otherForm) =
      start == begin && end == finish && form == otherForm
    -- helper: the compiler requires this case for matches. The second
    -- assign clause consumes every GroupOptional before calling matches.
    matches (GroupOptional _ _) _ = False

-- GroupApply.md R8, A1, A4; owner rulings 2026-12-08 ~18:24,
-- term B, rows G2b, G5, G5b; ~18:45, row G9; ~19:37, rows B, D.
-- Exact values are subtracted first. Value-only slots are mandatory;
-- event waivers are optional slots. A null group has no upper bound.
groupSnapshotPermitted ::
  Ord result => Bool -> [GroupPiece result] -> Time -> Bag ((), result) -> Bool
groupSnapshotPermitted nullGroup pieces time actual =
  all (>= 0) (Map.elems residual)
    && requiredValues <= bagSize residual
    && (nullGroup || bagSize residual <= requiredValues + optionalValues)
  where
    -- helper
    exact = bag [((), value) |
      GroupExact (Event () value start end) _ <- pieces,
      start <= time, time < end]
    -- helper
    residual = normalizeBag (Map.unionWith (+) actual (Map.map negate exact))
    -- helper
    requiredValues = toInteger (length
      [() | GroupValues start end _ <- pieces, start <= time, time < end])
    -- helper
    optionalValues = toInteger (length
      [() | GroupOptional start end <- pieces, start <= time, time < end])

-- GroupApply.md R3, R4, R10: the sub-query cannot invent another group.
groupKnown :: Eq key => Grouped key payload -> Grouped key bind -> Bool
groupKnown input sub =
  domainOf input == domainOf sub
    && all (`elem` keys) [key | Event key _ _ _ <- logicalEvents sub]
  where
    -- helper
    keys = [key | Event key _ _ _ <- logicalEvents input]

-- helper
groupControlTimes :: WellFormed key payload -> [Time]
groupControlTimes input = [time | Punctuation time <- physicalItems input]

-- GroupApply.md R6-R10, R14, R17, Event form, A2, A3, A6.
groupOutputPermitted ::
  (Ord key, Ord bind, Ord result) =>
  GroupReadings key payload bind result -> GroupFlavor -> Bool ->
  GroupProjection key bind result fault -> WellFormed () payload ->
  Grouped key bind -> WellFormed () result -> Bool
groupOutputPermitted readings flavor nullGroup projection source sub output =
  domainOf source == domainOf output
    && all check times
    && (case flavor of
          ApplyForm -> groupShape pieces (groupTagged output)
          AggregateForm -> groupAggregatePhysical readings (physicalItems output)
          AggregateManyForm -> groupAggregatePhysical readings (physicalItems output))
    && punctuationsPermitted (domainOf source) (groupControls readings)
         [groupControlTimes source, groupControlTimes sub] (groupControlTimes output)
    && groupOrder readings (physicalItems output)
  where
    -- helper
    pieces = groupPieces readings projection sub
    -- helper
    times = Set.toList (Set.fromList
      (changeTimes source ++ changeTimes sub ++ changeTimes output))
    -- helper
    check time =
      case snapshotAt time output of
        Just actual -> groupSnapshotPermitted nullGroup pieces time actual
        -- _temporal-model.md M1, M7: reject a required comparison outside
        -- the output's concrete time domain. A direct call may supply a
        -- sub-query in another domain; groupKnown is not checked here.
        Nothing -> False

-- GroupApply.md R6, Event form, A1, A4.
-- Owner ruling 2026-12-08 ~19:37, row E.
-- Each physical payload is paired only with its own group's representatives.
groupAnswers ::
  GroupProjection key bind result fault -> Grouped key bind ->
  [Either fault result]
groupAnswers projection sub =
  [projectGroup projection key value |
    item <- physicalItems sub, (keys, value) <- keyed item, key <- keys]
  where
    -- helper
    keyed (Interval ((), keys) value _ _) = [(keys, value)]
    keyed (Start ((), keys) value _) = [(keys, value)]
    keyed (End ((), keys) value _ _) = [(keys, value)]
    keyed (Punctuation _) = []

-- GroupApply.md R17, A4; owner ruling 2026-12-08 ~18:45, row G9,
-- term C's several-aggregate fallback (round 4 row A), and ~19:37, row E.
-- Called only with a result selector. Single-aggregate throws/nulls use R6.
groupGAExceptional ::
  GroupReadings key payload bind result ->
  GroupFlavor -> [Either fault result] -> Bool
groupGAExceptional readings flavor answers =
  flavor == AggregateManyForm && not (null answers)
    && (not (groupResultPure readings)
          || any (\answer -> case answer of
                    Left _ -> True
                    Right value -> groupNullResult readings value) answers)

-- GroupApply.md A1, A4; RULINGS.md RG40, RG47.
-- Owner rulings 2026-12-08 ~18:24, term B, and ~19:37, rows C, D.
groupFailureAllowed ::
  (GroupObservation result -> Bool) -> GroupObservation result -> Bool
groupFailureAllowed partial observation =
  case observation of
    GroupReturned (Failed _) -> True
    GroupInterrupted items _ -> null items || partial observation
    _ -> False

-- RULINGS.md RG40.
groupException ::
  (GroupObservation result -> Bool) -> GroupObservation result -> Bool
groupException partial observation =
  case observation of
    GroupReturned (Failed explanation) -> lambdaException explanation
    GroupInterrupted items explanation ->
      lambdaException explanation && (null items || partial observation)
    _ -> False

-- RULINGS.md RG5.
groupRefusal :: WellFormed () payload -> GroupObservation result -> Bool
groupRefusal source observation =
  any edge (physicalItems source)
    && case observation of
         GroupReturned (Failed explanation) -> edgeRefusalPermitted explanation
         GroupInterrupted items explanation ->
           null items && edgeRefusalPermitted explanation
         _ -> False
  where
    -- helper
    edge (Start _ _ _) = True
    -- RULINGS.md RG5: an operator may refuse edge input with a named cause.
    edge (End _ _ _ _) = True
    edge _ = False

-- GroupApply.md G1, G2, R1-R10, R14, R16, R17, A1-A6;
-- RULINGS.md RG5, RG6, RG39, RG40; owner rulings 2026-12-08 ~18:24,
-- terms B, C, rows G2b, G5-G10; ~18:45, row G9; ~19:37, rows B-E;
-- round 6 rows H, I.
groupPermitted ::
  (Ord key, Ord payload, Ord bind, Ord result) =>
  SubExists key bind -> GroupReadings key payload bind result -> GroupFlavor ->
  (payload -> Either fault key) -> GroupProjection key bind result fault ->
  Apply key payload bind -> WellFormed () payload -> GroupObservation result -> Bool
groupPermitted exists readings flavor selector projection apply source observation
  | groupRefusal source observation = True
  -- GroupApply.md G2, R7; RULINGS.md RG39, RG40; round 7 row Q4.
  -- groupLambdas supplies established facts about the actual query.
  -- G2 has no outer resultSelector, so a fact about evaluating that
  -- absent function cannot be established. This is not a free reading.
  -- RG39/RG40 still cover the query's actual lambdas, including those
  -- inside applyFunc or elsewhere in the query. Locally G2 supplies
  -- keySelector and applyFunc; it does not suppress their lambda facts.
  | Just allowed <- lambdaDecision (groupLambdas readings source)
      (groupException (groupPartial readings) observation) = allowed
  | not (groupPure readings && groupFromParameter readings
           && groupStateLocal readings) = True
  | groupUsesKey projection && flavor /= AggregateManyForm
      && not (groupResultPure readings) = True
  | any (groupNullInput readings) (groupPayloads source) = True
  | any (isLeft . selector) (groupPayloads source) = True
  -- GroupApply.md A1: "whether null is a key value, an error, or dropped".
  -- Owner ruling 2026-12-08 ~19:37, row C: Failed is admitted for a null group.
  | nullGroup && groupFailureAllowed (groupPartial readings) observation = True
  | otherwise = any withInput (groupInputs readings selector source)
  where
    -- helper
    keys = groupKeys selector source
    -- helper
    nullGroup = any (groupNullKey readings) keys
    -- helper
    withInput input = exists $ \subObservation ->
      apply input subObservation && case subObservation of
        SubReturned (Accepted sub) ->
          groupKnown input sub && finish sub
        SubReturned (Failed _) ->
          groupFailureAllowed (groupPartial readings) observation
        SubInterrupted _ _ ->
          groupFailureAllowed (groupPartial readings) observation
        _ -> False
    -- helper
    finish sub =
      let answers = groupAnswers projection sub
      in if groupUsesKey projection && groupGAExceptional readings flavor answers
           then unrestricted
           else case observation of
             GroupReturned (Accepted output) ->
               groupOutputPermitted readings flavor nullGroup
                 projection source sub output
             _ -> groupUsesKey projection
                    && (any isLeft answers
                          || any (groupNullSub readings) (groupPayloads sub))
                    && groupFailureAllowed (groupPartial readings) observation
    -- helper
    unrestricted = True

-- GroupApply.md R11; Count.md R1-R13.
countApply ::
  (Ord key, Ord payload) =>
  Count.CountReadings ((), [key]) payload -> Apply key payload Word64
countApply readings input observation =
  Count.countPermitted readings input $ case observation of
    SubReturned outcome -> Count.CountReturned outcome
    SubInterrupted items explanation -> Count.CountInterrupted items explanation

-- GroupApply.md R12; Sum.md R1-R16.
sumApply ::
  (Ord key, Ord payload, Ord value) =>
  Sum.SumReadings ((), [key]) payload value fault -> Apply key payload value
sumApply readings input observation =
  Sum.sumPermitted readings input $ case observation of
    SubReturned outcome -> Sum.SumReturned outcome
    SubInterrupted items explanation -> Sum.SumInterrupted items explanation

-- GroupApply.md R11, R12, R17; Aggregate.md R1-R12.
aggregateApply ::
  (Ord key, Ord payload, Ord bind) =>
  Aggregate.AggregateReadings ((), [key]) payload bind ->
  Aggregate.AggregateCase -> Aggregate.AggregateCall payload values bind fault ->
  Apply key payload bind
aggregateApply readings selectedCase call input observation =
  Aggregate.aggregatePermitted readings selectedCase call input $
    case observation of
      SubReturned outcome -> Aggregate.AggregateReturned outcome
      SubInterrupted items explanation -> Aggregate.AggregateInterrupted items explanation

-- GroupApply.md R17; Aggregate.md G1-G15.
-- Owner ruling 2026-12-08 ~18:45, row G9, and term C's round 4 row A fallback.
groupAggregateFlavor :: Aggregate.AggregateCall payload values bind fault -> GroupFlavor
groupAggregateFlavor (Aggregate.One _) = AggregateForm
groupAggregateFlavor (Aggregate.Many _ _) = AggregateManyForm

-- GroupApply.md R17, A6; owner ruling 2026-12-08 ~18:45, row G9,
-- and term C's round 4 row A fallback.
groupAggregatePermitted ::
  (Ord key, Ord payload, Ord bind, Ord result) =>
  SubExists key bind -> GroupReadings key payload bind result ->
  (payload -> Either fault key) ->
  Aggregate.AggregateReadings ((), [key]) payload bind ->
  Aggregate.AggregateCase -> Aggregate.AggregateCall payload values bind innerFault ->
  (key -> bind -> Either fault result) ->
  WellFormed () payload -> GroupObservation result -> Bool
groupAggregatePermitted exists readings selector aggregateReadings selectedCase call merger =
  groupPermitted exists readings (groupAggregateFlavor call) selector (GroupProject merger)
    (aggregateApply aggregateReadings selectedCase call)

-- GroupApply.md R5, R13; Count.md R13; Aggregate.md R8.
-- The frontier is the common source frontier, irrespective of the causing key.
groupAggregateRelease ::
  TimeDomain -> RemainingOutput -> Time -> Item () result -> Bool
groupAggregateRelease = Aggregate.aggregateRelease

-- GroupApply.md R5, R13; _temporal-model.md M22, M30.
groupAggregateProduction ::
  Ord result => RemainingOutput -> Time ->
  WellFormed () result -> WellFormed () result -> Bool
groupAggregateProduction = Aggregate.aggregateProduction

-- GroupApply.md R15: structural rule only; nested execution is outside scope.
compoundGroupKey :: outer -> inner -> (outer, inner)
compoundGroupKey = (,)

-- GroupApply.md R15.
ungroupKey :: (outer, inner) -> outer
ungroupKey = fst
