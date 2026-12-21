module Trill.Formal.Contracts
  ( OperatorFamily(..), SemanticBasis(..), semanticBasis
  , snapshotLaw, snapshotLaw2, keyPart, perKey
  , viewUpdateLawAt, viewUpdateLawAt2
  , module Trill.Formal.Encoding
  , OutputPunctuationPolicy, punctuationsPermitted
  , binaryReleasePermitted, binaryItemReleasePermitted, aggregateStartPermitted
  , LifetimeEffect(..), completenessPromised
  , FlushPolicy(..), defaultUnpartitionedFlushPolicy
  , FlushTrigger(..), flushRequired, permittedDelivery, permittedControlFlush
  , CompletionPolicy(..), defaultCompletionPolicy
  , CompletionRequirement(..), completionRequirement, documentedNullCheck
  ) where

import Data.List (isPrefixOf)
import qualified Data.Map.Strict as Map
import qualified Data.Set as Set
import Trill.Formal.Encoding
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- _temporal-model.md M9, M10, M26.
data OperatorFamily
  = Selection
  | Projection
  | Join
  | Union
  | Difference
  | Grouping
  | Aggregate
  | LifetimeAlteration
  | Windowing
  | InsertDeleteSeparation
  | StartTimeSelection
  deriving (Eq, Ord, Show)

-- _temporal-model.md M9, M10, M26.
data SemanticBasis = SnapshotBased | EventBased
  deriving (Eq, Ord, Show)

-- _temporal-model.md M10, M26.
semanticBasis :: OperatorFamily -> SemanticBasis
semanticBasis family =
  case family of
    LifetimeAlteration -> EventBased
    Windowing -> EventBased
    InsertDeleteSeparation -> EventBased
    StartTimeSelection -> EventBased
    _ -> SnapshotBased

-- _temporal-model.md M9, M10, M11, C2.
-- The query is time-independent. Output boundaries are also checked.
-- Output keys may differ, permitting grouping or regrouping.
-- Zero multiplicities in query results denote absence.
snapshotLaw ::
  (Ord key, Ord payload, Ord outKey, Ord result) =>
  ([Bag (key, payload)] -> Bag (outKey, result)) ->
  [WellFormed key payload] -> WellFormed outKey result -> Bool
snapshotLaw query inputs output =
  all ((== domainOf output) . domainOf) inputs
    && all check times
  where
    -- helper
    times =
      Set.toList . Set.fromList $
        changeTimes output ++ concatMap changeTimes inputs
    -- helper
    check time =
      case traverse (snapshotAt time) inputs of
        -- _temporal-model.md M1, M8, M9; RULINGS.md RG6.
        -- Unreachable: WellFormed domains are valid; the preceding equality
        -- guard makes every change time concrete for every input, including
        -- minimum time. All lookups are Just; empty traversal is Just [].
        -- Checked by GuardProps.prop_wellFormedLookupsTotal.
        Nothing -> False
        Just snapshots ->
          snapshotAt time output == Just (normalizeBag (query snapshots))

-- _temporal-model.md M9, M10, M11, C2.
-- A heterogeneous binary instance, including differently typed join inputs.
snapshotLaw2 ::
  (Ord leftKey, Ord leftPayload, Ord rightKey, Ord rightPayload,
   Ord outKey, Ord result) =>
  (Bag (leftKey, leftPayload) -> Bag (rightKey, rightPayload) ->
    Bag (outKey, result)) ->
  WellFormed leftKey leftPayload -> WellFormed rightKey rightPayload ->
  WellFormed outKey result -> Bool
snapshotLaw2 query left right output =
  domainOf left == domainOf output
    && domainOf right == domainOf output
    && all check times
  where
    -- helper
    times =
      Set.toList . Set.fromList $
        changeTimes left ++ changeTimes right ++ changeTimes output
    -- helper
    check time =
      case (snapshotAt time left, snapshotAt time right) of
        (Just leftSnapshot, Just rightSnapshot) ->
          snapshotAt time output ==
            Just (normalizeBag (query leftSnapshot rightSnapshot))
        -- _temporal-model.md M1, M8, M9; RULINGS.md RG6.
        -- Unreachable: both domain guards establish one valid domain.
        -- Every change time, including minimum time, is concrete in it,
        -- so both lookups are Just. Payload types do not affect validity.
        -- Checked by GuardProps.prop_wellFormedLookupsTotal.
        _ -> False

-- _temporal-model.md M11-M14, C2.
keyPart ::
  (Eq key, Ord payload) =>
  key -> Bag (key, payload) -> Bag payload
keyPart key snapshot =
  Map.fromList
    [ (payload, multiplicity)
    | ((otherKey, payload), multiplicity) <- Map.toList (normalizeBag snapshot)
    , key == otherKey
    ]

-- _temporal-model.md M11-M14, C2.
-- Only keys present with nonzero multiplicity constitute groups.
-- Queries over bags must return nonnegative multiplicities; zero is absence.
perKey ::
  (Ord key, Ord payload, Ord result) =>
  ([Bag payload] -> Bag result) ->
  [Bag (key, payload)] -> Bag (key, result)
perKey query snapshots =
  Map.fromList
    [ ((key, result), multiplicity)
    | key <- keys
    , (result, multiplicity) <-
        Map.toList (normalizeBag (query (map (keyPart key) snapshots)))
    ]
  where
    -- helper
    keys =
      Set.toList . Set.fromList $
        [ key
        | snapshot <- snapshots
        , ((key, _), _) <- Map.toList (normalizeBag snapshot)
        ]

-- _temporal-model.md M25; RULINGS.md RG5.
-- Successful unary evaluations; refusals use the encoding contract.
viewUpdateLawAt ::
  (Ord key, Ord payload, Ord outKey, Ord result) =>
  (WellFormed key payload -> WellFormed outKey result) ->
  WellFormed key payload -> WellFormed key payload -> Bool
viewUpdateLawAt query left right =
  not (snapshotEquivalent left right)
    || snapshotEquivalent (query left) (query right)

-- _temporal-model.md M25; RULINGS.md RG5.
-- The two input pairs may have distinct key and payload types.
viewUpdateLawAt2 ::
  (Ord leftKey, Ord leftPayload, Ord rightKey, Ord rightPayload,
   Ord outKey, Ord result) =>
  (WellFormed leftKey leftPayload -> WellFormed rightKey rightPayload ->
    WellFormed outKey result) ->
  WellFormed leftKey leftPayload -> WellFormed rightKey rightPayload ->
  WellFormed leftKey leftPayload -> WellFormed rightKey rightPayload -> Bool
viewUpdateLawAt2 query left1 right1 left2 right2 =
  not (snapshotEquivalent left1 left2 && snapshotEquivalent right1 right2)
    || snapshotEquivalent (query left1 right1) (query left2 right2)

-- _temporal-model.md MA4; RULINGS.md RG23, Does not decide.
type OutputPunctuationPolicy = [[Time]] -> [Time] -> Bool

-- _temporal-model.md M6, M16, M17, MA4; RULINGS.md RG23.
-- Checks only the punctuation subsequence and its chosen MA4 reading.
-- Inputs are punctuation histories from streams validated separately.
-- Each delivery also satisfies its scoped bound and full stream order.
punctuationsPermitted ::
  TimeDomain -> OutputPunctuationPolicy -> [[Time]] -> [Time] -> Bool
punctuationsPermitted domain policy inputs output =
  all (all (endpointTime domain)) inputs
    && all (endpointTime domain) output
    && nondecreasing output
    && policy inputs output

-- _temporal-model.md M20.
-- The frontier comparison, not a lifetime bound.
-- RULINGS.md RG23: this comparison alone is NOT the punctuation bound.
binaryReleasePermitted :: TimeDomain -> Time -> Time -> Time -> Bool
binaryReleasePermitted domain leftFrontier rightFrontier outputSync =
  endpointTime domain leftFrontier
    && endpointTime domain rightFrontier
    && endpointTime domain outputSync
    && outputSync <= leftFrontier
    && outputSync <= rightFrontier

-- _temporal-model.md M3, M4, M20, M22(c); RULINGS.md RG23, Consequences.
-- Unpartitioned release: M20 for data, RG23's bound for punctuations.
-- The exact remaining-output reference is independently derived.
-- MA4 and delivered-output order remain separate obligations.
binaryItemReleasePermitted ::
  TimeDomain -> RemainingOutput ->
  Time -> Time -> Item key payload -> Bool
binaryItemReleasePermitted domain remaining leftFrontier rightFrontier item =
  validItem domain item
    && case item of
         Punctuation time -> punctuationBound domain remaining time
         _ ->
           binaryReleasePermitted domain leftFrontier rightFrontier
             (syncTime item)

-- _temporal-model.md M17, M32.
aggregateStartPermitted :: TimeDomain -> Time -> Time -> Bool
aggregateStartPermitted domain frontier start =
  endpointTime domain frontier
    && concreteTime domain start
    && start < frontier

-- _temporal-model.md M22(a), M26.
data LifetimeEffect
  = PreservesLifetimes
  | RewrittenCompletenessReading ([Time] -> Time -> Bool)

-- _temporal-model.md M20, M21, M22(a), M32.
-- This is an obligation, not a prohibition on earlier production.
completenessPromised ::
  TimeDomain -> LifetimeEffect -> [Time] -> Time -> Bool
completenessPromised domain effect frontiers time =
  not (null frontiers)
    && all (endpointTime domain) frontiers
    && concreteTime domain time
    && (all (== infinitySyncTime domain) frontiers || reading)
  where
    -- helper
    reading =
      case effect of
        PreservesLifetimes -> all (time <) frontiers
        RewrittenCompletenessReading relation -> relation frontiers time

-- _temporal-model.md M18, M30.
data FlushPolicy
  = NoAutomaticFlush
  | FlushOnPunctuation
  | FlushOnBatchBoundary
  deriving (Eq, Ord, Show)

-- _temporal-model.md M30: default only for a non-partitioned stream.
defaultUnpartitionedFlushPolicy :: FlushPolicy
defaultUnpartitionedFlushPolicy = FlushOnPunctuation

-- _temporal-model.md M18, M30.
data FlushTrigger
  = PunctuationObserved
  | BatchBoundaryObserved
  | OtherArrival
  deriving (Eq, Ord, Show)

-- _temporal-model.md M18, M30.
flushRequired :: FlushPolicy -> FlushTrigger -> Bool
flushRequired FlushOnPunctuation PunctuationObserved = True
flushRequired FlushOnBatchBoundary BatchBoundaryObserved = True
flushRequired _ _ = False

-- _temporal-model.md M18, M19, M30.
-- Without a forced flush any prefix of ordered pending output is permitted.
permittedDelivery ::
  Eq item =>
  FlushPolicy -> FlushTrigger -> [item] -> [item] -> Bool
permittedDelivery policy trigger available delivered =
  delivered `isPrefixOf` available
    && (not (flushRequired policy trigger) || delivered == available)

-- RULINGS.md RG13; _temporal-model.md M6, M30.
-- Delivery reaches the triggering control occurrence, possibly farther.
-- This does not require an operator to emit an input punctuation (MA4).
permittedControlFlush ::
  Eq item => [item] -> item -> [item] -> [item] -> Bool
permittedControlFlush before control after delivered =
  (before ++ [control]) `isPrefixOf` delivered
    && delivered `isPrefixOf` (before ++ [control] ++ after)

-- _temporal-model.md M21.
data CompletionPolicy
  = EndOfStream
  | FlushOnCompletion
  | NoneOnCompletion
  deriving (Eq, Ord, Show)

-- OnCompletedPolicy.md R2; _temporal-model.md M21.
defaultCompletionPolicy :: CompletionIngressForm -> CompletionPolicy
defaultCompletionPolicy F4 = NoneOnCompletion
defaultCompletionPolicy _ = EndOfStream

-- _temporal-model.md M21, MC3.
data CompletionRequirement
  = CompleteAtInfinity Time
  | FlushAvailable (Maybe Time)
  | ProduceNothingFurther
  deriving (Eq, Ord, Show)

-- _temporal-model.md M21, MC3.
completionRequirement ::
  TimeDomain -> CompletionPolicy -> Maybe Time ->
  Maybe CompletionRequirement
completionRequirement domain policy latest
  | not (validDomain domain)
      || not (maybe True (endpointTime domain) latest) = Nothing
  | otherwise =
      Just $
        case policy of
          EndOfStream -> CompleteAtInfinity (infinitySyncTime domain)
          FlushOnCompletion -> FlushAvailable latest
          NoneOnCompletion -> ProduceNothingFurther

-- _temporal-model.md M31.
-- Only documented sequence/temporal ingress families.
-- No prohibition is imposed on intermediate well-formed streams.
documentedNullCheck :: [Item key (Maybe payload)] -> Bool
documentedNullCheck = all allowed
  where
    -- helper
    allowed item =
      case itemPayload item of
        Just Nothing -> False
        _ -> True
