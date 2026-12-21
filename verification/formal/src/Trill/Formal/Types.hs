module Trill.Formal.Types where

import qualified Data.Map.Strict as Map

-- _temporal-model.md M1: integers checked against the time domain.
type Time = Integer

-- _temporal-model.md M1, M29; [withheld: record/sources/xmldoc/UtcTicks.md].
-- The parameter denotes DateTimeOffset.MaxValue.UtcTicks.
-- Its numeric value and a numeric platform ceiling are not supplied here.
data TimeDomain = TimeDomain Time
  deriving (Eq, Ord, Show)

-- _temporal-model.md M1; RULINGS.md RG3.
minSyncTime :: Time
minSyncTime = 0

-- _temporal-model.md M1; [withheld: record/sources/xmldoc/UtcTicks.md].
infinitySyncTime :: TimeDomain -> Time
infinitySyncTime (TimeDomain infinity) = infinity

-- _temporal-model.md M29.
maxSyncTime :: TimeDomain -> Time
maxSyncTime domain = infinitySyncTime domain - 1

-- _temporal-model.md M1, M29; RULINGS.md RG3.
-- Admissibility of the symbolic domain, not identification of a platform value.
validDomain :: TimeDomain -> Bool
validDomain domain = minSyncTime < infinitySyncTime domain

-- _temporal-model.md M1, M29.
concreteTime :: TimeDomain -> Time -> Bool
concreteTime domain time =
  validDomain domain
    && minSyncTime <= time
    && time <= maxSyncTime domain

-- _temporal-model.md M1, M3, M16, M21.
endpointTime :: TimeDomain -> Time -> Bool
endpointTime domain time =
  validDomain domain
    && minSyncTime <= time
    && time <= infinitySyncTime domain

-- _temporal-model.md M2, M3, M12, M13.
-- Arguments: key, payload, included start, excluded end.
-- Lawful Eq/Ord instances represent value equality.
data Event key payload = Event key payload Time Time
  deriving (Eq, Ord, Show)

-- _temporal-model.md M4, M6, M16.
-- End carries the original start followed by its finite end.
data Item key payload
  = Interval key payload Time Time
  | Start key payload Time
  | End key payload Time Time
  | Punctuation Time
  deriving (Eq, Ord, Show)

-- _temporal-model.md M12.
type Ungrouped payload = Event () payload

-- _temporal-model.md M13.
type PayloadExpression payload result = payload -> result

-- OnCompletedPolicy.md R2: ingress-form identifiers for declared defaults.
data CompletionIngressForm = F1 | F2 | F3 | F4 | F5 | F6
  deriving (Eq, Ord, Show)

-- _temporal-model.md M2, M3.
validEvent :: TimeDomain -> Event key payload -> Bool
validEvent domain (Event _ _ start end) =
  concreteTime domain start
    && endpointTime domain end
    && start < end

-- _temporal-model.md M3, M4, M16.
validItem :: TimeDomain -> Item key payload -> Bool
validItem domain item =
  case item of
    Interval key payload start end ->
      validEvent domain (Event key payload start end)
    Start _ _ start ->
      concreteTime domain start
    End _ _ start end ->
      concreteTime domain start
        && concreteTime domain end
        && start < end
    Punctuation time ->
      endpointTime domain time

-- _temporal-model.md M6, M16, M17; RULINGS.md RG23.
syncTime :: Item key payload -> Time
syncTime item =
  case item of
    Interval _ _ start _ -> start
    Start _ _ start -> start
    End _ _ _ end -> end
    Punctuation time -> time

-- _temporal-model.md M16.
isData :: Item key payload -> Bool
isData (Punctuation _) = False
isData _ = True

-- _temporal-model.md M13, M16.
itemPayload :: Item key payload -> Maybe payload
itemPayload item =
  case item of
    Interval _ payload _ _ -> Just payload
    Start _ payload _ -> Just payload
    End _ payload _ _ -> Just payload
    Punctuation _ -> Nothing

-- _temporal-model.md M13, M16.
-- The expression receives only the payload; controls have no payload.
applyPayloadExpression ::
  PayloadExpression payload result -> Item key payload -> Maybe result
applyPayloadExpression expression = fmap expression . itemPayload

-- _temporal-model.md M28, M3, M29.
-- Arithmetic is checked; a point at MaxSyncTime ends at infinity.
pointEvent :: TimeDomain -> key -> payload -> Time -> Maybe (Event key payload)
pointEvent domain key payload time
  | concreteTime domain time = Just (Event key payload time (time + 1))
  | otherwise = Nothing

-- _temporal-model.md M7, M11, C2; RULINGS.md RG1.
-- A finite multiplicity representation. Zero entries denote absence.
-- Negative multiplicities are not multisets; they cannot match a snapshot.
type Bag value = Map.Map value Integer

-- _temporal-model.md M11, C2; RULINGS.md RG1.
-- Remove representation-only zero entries, without erasing negative entries.
normalizeBag :: Bag value -> Bag value
normalizeBag = Map.filter (/= 0)

-- _temporal-model.md M11, C2; RULINGS.md RG1.
bag :: Ord value => [value] -> Bag value
bag values = Map.fromListWith (+) [(value, 1) | value <- values]

-- _temporal-model.md M11, C2; RULINGS.md RG1.
bagCount :: Ord value => value -> Bag value -> Integer
bagCount = Map.findWithDefault 0

-- _temporal-model.md M11, C2; RULINGS.md RG1.
bagSize :: Bag value -> Integer
bagSize = sum . Map.elems

-- _temporal-model.md M6, MA5: non-decreasing includes equality.
nondecreasing :: Ord value => [value] -> Bool
nondecreasing values = and (zipWith (<=) values (drop 1 values))

-- RULINGS.md RG23, Decides and Does not decide; _temporal-model.md M6, M17.
-- Delivered order of one unpartitioned stream or one partition.
-- Covers ingress-delivered and operator-produced data and punctuations.
-- This is not an ingress-arrival precondition.
-- Item validity, matching, other tie-order rules and low watermarks are separate.
orderedItems :: [Item key payload] -> Bool
orderedItems = nondecreasing . map syncTime

-- RULINGS.md RG23; _temporal-model.md M6, MA5.
-- Every equal-time permutation satisfies this order rule alone.
-- Other applicable rules, including RG10 and Ingress A2, still stand.
permittedOrder ::
  (Ord key, Ord payload) =>
  [Item key payload] -> [Item key payload] -> Bool
permittedOrder original candidate =
  bag original == bag candidate && orderedItems candidate

-- RULINGS.md RG23, Scope.
data OrderingScope
  = ArrivalsSuppliedToIngress
  | StreamDeliveredByIngress
  | StreamProducedByOperator
  deriving (Eq, Ord, Show)

-- RULINGS.md RG23, Decides.
data OrderingLayout = UnpartitionedOrder | PartitionedOrder
  deriving (Eq, Ord, Show)

-- RULINGS.md RG23, Decides and Does not decide.
-- A partition identifier is distinct from the event's grouping key.
-- LowWatermark makes its exclusion explicit, without defining its validity.
data OrderingItem partition key payload
  = PartitionItem partition (Item key payload)
  | LowWatermark Time
  deriving (Eq, Ord, Show)

-- RULINGS.md RG23, Decides and Does not decide.
-- Checks RG23 alone, not complete stream or ingress validity.
-- True for arrivals means RG23 imposes no condition on them.
-- Other tie-order and cross-partition rules must be checked separately.
-- Low watermarks are governed separately by RG19 and RG21.
streamOrderCondition ::
  Eq partition =>
  OrderingScope -> OrderingLayout ->
  [OrderingItem partition key payload] -> Bool
streamOrderCondition scope layout entries =
  case scope of
    ArrivalsSuppliedToIngress -> True
    StreamDeliveredByIngress -> deliveredOrder
    StreamProducedByOperator -> deliveredOrder
  where
    -- helper: scope and projection implement RG23.
    deliveredOrder =
      case layout of
        UnpartitionedOrder ->
          orderedItems [item | PartitionItem _ item <- entries]
        PartitionedOrder ->
          and
            [ orderedItems
                [ item
                | PartitionItem other item <- entries
                , other == partition
                ]
            | PartitionItem partition _ <- entries
            ]

-- _temporal-model.md C1, MA8.
-- The last constructor retains MA8's non-exhaustive readings.
data Matching payload
  = NoSuppliedComparer
  | SuppliedComparerDecides (payload -> payload -> Bool)
  | ValueDespiteSuppliedComparer
  | OtherMatchingReading (payload -> payload -> Bool)

-- _temporal-model.md C1, MA8.
payloadMatches :: Eq payload => Matching payload -> payload -> payload -> Bool
payloadMatches matching =
  case matching of
    NoSuppliedComparer -> (==)
    SuppliedComparerDecides comparer -> comparer
    ValueDespiteSuppliedComparer -> (==)
    OtherMatchingReading relation -> relation

-- _temporal-model.md MA7; RULINGS.md RG6.
-- These concern malformed-input processing, not snapshot denotation.
data UnmatchedInputReading
  = OutsideModelReading
  | IgnoreUnmatchedEndReading
  | ErrorOnUnmatchedEndReading
  deriving (Eq, Ord, Show)

-- _temporal-model.md MA7.
data UnmatchedInputAction
  = ExcludeInput
  | DropUnmatchedEnd
  | ReportInputError
  deriving (Eq, Ord, Show)

-- _temporal-model.md MA7.
unmatchedInputAction :: UnmatchedInputReading -> UnmatchedInputAction
unmatchedInputAction reading =
  case reading of
    OutsideModelReading -> ExcludeInput
    IgnoreUnmatchedEndReading -> DropUnmatchedEnd
    ErrorOnUnmatchedEndReading -> ReportInputError

-- _temporal-model.md MA6.
-- The sources supply no exhaustive list of ingress responses.
type ReversedIntervalPolicy key payload result =
  Item key payload -> result -> Bool

-- _temporal-model.md MA6.
-- Nothing means outside MA6's scope, not a forbidden response.
reversedIntervalResponsePermitted ::
  ReversedIntervalPolicy key payload result ->
  Item key payload -> result -> Maybe Bool
reversedIntervalResponsePermitted policy item result =
  case item of
    Interval _ _ start end
      | end < start -> Just (policy item result)
    _ -> Nothing
