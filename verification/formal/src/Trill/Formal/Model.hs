module Trill.Formal.Model
  ( WellFormed
  , domainOf
  , physicalItems
  , logicalEvents
  , interpretations
  , wellFormed
  , permittedMeaning
  , logicalStream
  , asIntervals
  , asEdges
  , snapshotAt
  , changeTimes
  , snapshotEquivalent
  , UnmatchedEndResponse(..)
  , unmatchedEndResponsePermitted
  ) where

import Data.List (sortOn)
import qualified Data.Set as Set
import Trill.Formal.Types

-- _temporal-model.md M2-M7, C1-C3; RULINGS.md RG6.
-- A witness includes one permitted resolution of all edge matches.
-- Its private constructor prevents malformed streams acquiring snapshots.
-- Executable decisions operate on finite presentations.
data WellFormed key payload =
  WellFormed TimeDomain [Item key payload] [Event key payload]
  deriving (Eq, Show)

-- _temporal-model.md M1, M12.
domainOf :: WellFormed key payload -> TimeDomain
domainOf (WellFormed domain _ _) = domain

-- _temporal-model.md M23.
physicalItems :: WellFormed key payload -> [Item key payload]
physicalItems (WellFormed _ items _) = items

-- _temporal-model.md M4, M5, M23.
logicalEvents :: WellFormed key payload -> [Event key payload]
logicalEvents (WellFormed _ _ events) = events

-- helper: choose one occurrence and remove exactly that occurrence.
oneRemoval :: [value] -> [(value, [value])]
oneRemoval [] = []
oneRemoval (value : rest) =
  (value, rest)
    : [(chosen, value : remaining) | (chosen, remaining) <- oneRemoval rest]

-- _temporal-model.md M4, M5, C1, C3, MA8; RULINGS.md RG2, RG6.
-- No eligible start is privileged. Duplicate witnesses add no permissions.
resolve ::
  Eq key =>
  (payload -> payload -> Bool) ->
  Time ->
  [Event key payload] ->
  [Event key payload] ->
  [Item key payload] ->
  [[Event key payload]]
resolve _ _ open closed [] = [closed ++ open]
resolve equal infinity open closed (item : rest) =
  case item of
    Interval key payload start end ->
      resolve equal infinity open (Event key payload start end : closed) rest
    Start key payload start ->
      resolve equal infinity (Event key payload start infinity : open) closed rest
    End key payload start end ->
      concat
        [ resolve equal infinity remaining
            (Event oldKey oldPayload oldStart end : closed) rest
        | (Event oldKey oldPayload oldStart _, remaining) <- oneRemoval open
        , oldKey == key
        , oldStart == start
        , equal oldPayload payload
        ]
    Punctuation _ ->
      resolve equal infinity open closed rest

-- _temporal-model.md M3-M6, M17, C1-C3, MA8; RULINGS.md RG6, RG23.
-- Items present a delivered stream, not arrivals supplied to ingress.
-- An orphan end gives no interpretation. Dropping it changes the stream.
interpretations ::
  (Eq key, Eq payload) =>
  TimeDomain -> Matching payload -> [Item key payload] ->
  [WellFormed key payload]
interpretations domain matching items
  | validDomain domain
      && all (validItem domain) items
      && orderedItems items =
      map (WellFormed domain items)
        (resolve (payloadMatches matching) (infinitySyncTime domain) [] [] items)
  | otherwise = []

-- _temporal-model.md M3-M6, C3; RULINGS.md RG6.
wellFormed ::
  (Eq key, Eq payload) =>
  TimeDomain -> Matching payload -> [Item key payload] -> Bool
wellFormed domain matching = not . null . interpretations domain matching

-- _temporal-model.md M4, M5, C1-C3, MA8.
-- Relates a physical presentation to a candidate logical multiset.
permittedMeaning ::
  (Ord key, Ord payload) =>
  TimeDomain -> Matching payload ->
  [Item key payload] -> [Event key payload] -> Bool
permittedMeaning domain matching items events =
  all (validEvent domain) events
    && any ((== bag events) . bag . logicalEvents)
      (interpretations domain matching items)

-- _temporal-model.md M4, M6.
-- A canonical presentation, not the complete set of permitted orders.
asIntervals :: [Event key payload] -> [Item key payload]
asIntervals events =
  sortOn syncTime
    [Interval key payload start end | Event key payload start end <- events]

-- _temporal-model.md M4-M6.
-- A canonical presentation, not an operator's required output form.
asEdges :: TimeDomain -> [Event key payload] -> [Item key payload]
asEdges domain events = sortOn syncTime (concatMap encode events)
  where
    -- _temporal-model.md M4, M5.
    encode (Event key payload start end)
      | end == infinitySyncTime domain = [Start key payload start]
      | otherwise = [Start key payload start, End key payload start end]

-- _temporal-model.md M2-M6, M11; RULINGS.md RG1.
logicalStream ::
  TimeDomain -> [Event key payload] -> Maybe (WellFormed key payload)
logicalStream domain events
  | validDomain domain && all (validEvent domain) events =
      Just (WellFormed domain (asIntervals events) events)
  | otherwise = Nothing

-- _temporal-model.md M2, M7, M11; RULINGS.md RG1.
-- Used only with the validated logical events of a witness.
snapshotOf ::
  (Ord key, Ord payload) =>
  Time -> [Event key payload] -> Bag (key, payload)
snapshotOf time events =
  bag
    [ (key, payload)
    | Event key payload start end <- events
    , start <= time
    , time < end
    ]

-- _temporal-model.md M2, M7, M11, M16, M19; RULINGS.md RG1, RG6.
-- Infinity is a boundary, not a concrete snapshot time.
snapshotAt ::
  (Ord key, Ord payload) =>
  Time -> WellFormed key payload -> Maybe (Bag (key, payload))
snapshotAt time stream
  | concreteTime (domainOf stream) time =
      Just (snapshotOf time (logicalEvents stream))
  | otherwise = Nothing

-- _temporal-model.md M8, M23.
-- Minimum plus concrete endpoints covers every region of a finite stream.
changeTimes :: WellFormed key payload -> [Time]
changeTimes stream =
  Set.toAscList . Set.fromList $
    minSyncTime :
      [ time
      | Event _ _ start end <- logicalEvents stream
      , time <- [start, end]
      , concreteTime (domainOf stream) time
      ]

-- _temporal-model.md M7, M8, M23; RULINGS.md RG6.
-- Compares specified denotations, not sets of ambiguous interpretations.
snapshotEquivalent ::
  (Ord key, Ord payload) =>
  WellFormed key payload -> WellFormed key payload -> Bool
snapshotEquivalent left right =
  domainOf left == domainOf right
    && all
      (\time -> snapshotAt time left == snapshotAt time right)
      (Set.toList (Set.fromList (changeTimes left ++ changeTimes right)))

-- _temporal-model.md MA7; RULINGS.md RG6.
-- The retained items are the input after ignoring this unmatched end.
data UnmatchedEndResponse key payload
  = InputOutsideModel
  | DroppedUnmatchedEnd [Item key payload]
  | InputReportedError
  deriving (Eq, Show)

-- _temporal-model.md MA7, C1, C3; RULINGS.md RG6.
-- Prefix must be well formed; the otherwise valid, ordered end must match
-- no interpretation. Nothing means these premises are not established.
-- This assigns no snapshots to the unchanged malformed stream.
unmatchedEndResponsePermitted ::
  (Eq key, Eq payload) =>
  TimeDomain -> Matching payload -> UnmatchedInputReading ->
  [Item key payload] -> Item key payload ->
  UnmatchedEndResponse key payload -> Maybe Bool
unmatchedEndResponsePermitted domain matching reading prefix item response =
  case item of
    End _ _ _ _
      | wellFormed domain matching prefix
          && validItem domain item
          && orderedItems (prefix ++ [item])
          && not (wellFormed domain matching (prefix ++ [item])) ->
          Just (response == expected)
    _ -> Nothing
  where
    -- _temporal-model.md MA7.
    expected =
      case unmatchedInputAction reading of
        ExcludeInput -> InputOutsideModel
        DropUnmatchedEnd -> DroppedUnmatchedEnd prefix
        ReportInputError -> InputReportedError
