module Trill.Formal.CoreProps where

import Data.List (sortOn)
import qualified Data.Set as Set
import Test.QuickCheck
import Trill.Formal.Contracts
import Trill.Formal.Model
import Trill.Formal.Types

-- helper: a small interpretation of the symbolic domain parameter.
testDomain :: TimeDomain
testDomain = TimeDomain 32

-- helper: small valid events, including infinite lifetimes.
genEvent :: Gen (Event Int Int)
genEvent = do
  key <- choose (0, 2)
  payload <- choose (0, 2)
  start <- choose (0, 12)
  end <- choose (start + 1, infinitySyncTime testDomain)
  pure (Event key payload start end)

-- helper: small multisets, deliberately allowing duplicates.
genEvents :: Gen [Event Int Int]
genEvents = sized $ \size -> do
  count <- choose (0, min 8 size)
  vectorOf count genEvent

-- helper: test-fixture invariant, not a definition-module partial operation.
canonical :: [Event Int Int] -> WellFormed Int Int
canonical events =
  case logicalStream testDomain events of
    Just stream -> stream
    Nothing -> error "CoreProps: invalid logical-event fixture"

-- helper: generate either physical encoding.
genStream :: Gen (WellFormed Int Int)
genStream = do
  events <- genEvents
  oneof
    [ pure (canonical events)
    , elements
        (interpretations testDomain NoSuppliedComparer
          (asEdges testDomain events))
    ]

-- helper; _temporal-model.md M24(b): adjacent-piece fixture.
chopEvent :: Event key payload -> [Event key payload]
chopEvent event@(Event key payload start end)
  | start + 1 < end =
      [Event key payload start (start + 1), Event key payload (start + 1) end]
  | otherwise = [event]

-- helper; _temporal-model.md M26: an actual start-time-reading query.
selectStartTimes :: WellFormed Int Int -> WellFormed Int Int
selectStartTimes stream =
  canonical
    [ Event key (fromInteger start) start end
    | Event key _ start end <- logicalEvents stream
    ]

-- _temporal-model.md M1, M29; RULINGS.md RG3.
prop_timeBounds :: Property
prop_timeBounds =
  conjoin
    [ property (validDomain testDomain)
    , minSyncTime === 0
    , maxSyncTime testDomain + 1 === infinitySyncTime testDomain
    , property (concreteTime testDomain minSyncTime)
    , property (concreteTime testDomain (maxSyncTime testDomain))
    , property (not (concreteTime testDomain (infinitySyncTime testDomain)))
    , property (not (concreteTime testDomain (-1)))
    , property (not (validDomain (TimeDomain 0)))
    ]

-- _temporal-model.md M2, M3, M7.
prop_halfOpen :: Property
prop_halfOpen =
  forAll genEvent $ \event@(Event key payload start end) ->
    let stream = canonical [event]
        atEnd
          | concreteTime testDomain end = Just (bag [])
          | otherwise = Nothing
        beforeStart
          | concreteTime testDomain (start - 1) = Just (bag [])
          | otherwise = Nothing
    in conjoin
      [ snapshotAt start stream === Just (bag [(key, payload)])
      , snapshotAt (end - 1) stream === Just (bag [(key, payload)])
      , snapshotAt end stream === atEnd
      , snapshotAt (start - 1) stream === beforeStart
      ]

-- _temporal-model.md M6; RULINGS.md RG23.
prop_syncTimes :: Property
prop_syncTimes =
  forAll genEvent $ \(Event key payload start end) ->
    conjoin
      [ syncTime (Interval key payload start end) === start
      , syncTime (Start key payload start) === start
      , syncTime (End key payload start end) === end
      , syncTime (Punctuation end :: Item Int Int) === end
      ]

-- _temporal-model.md M6, M17, MA5; RULINGS.md RG23.
-- No segment provenance or other tie-order rule is imposed in this fixture.
prop_allTieOrdersPermitted :: Property
prop_allTieOrdersPermitted =
  let items :: [Item Int Int]
      items = [Punctuation 2, Start 0 1 2, Interval 1 2 2 8]
  in forAll (shuffle items) $ \candidate ->
      property (permittedOrder items candidate
        && wellFormed testDomain NoSuppliedComparer candidate)

-- _temporal-model.md M6, MA5.
prop_orderRelation :: Property
prop_orderRelation =
  forAll genEvents $ \events ->
    let original = asIntervals events
        fixed :: [Item Int Int]
        fixed = [Interval 0 7 1 5]
        changed = [Interval 0 8 1 5]
    in forAll (shuffle original) $ \candidate ->
      conjoin
        [ permittedOrder original candidate === orderedItems candidate
        , property (not (permittedOrder fixed []))
        , property (not (permittedOrder fixed (fixed ++ fixed)))
        , property (not (permittedOrder fixed changed))
        ]

-- _temporal-model.md M6, M17; RULINGS.md RG6, RG23.
prop_decreasingTimeRejected :: Property
prop_decreasingTimeRejected =
  let items :: [Item Int Int]
      items = [Punctuation 4, Start 0 1 3]
  in property (not (wellFormed testDomain NoSuppliedComparer items))

-- _temporal-model.md M8.
prop_changesOnlyAtEndpoints :: Property
prop_changesOnlyAtEndpoints =
  forAll genStream $ \stream ->
    forAll (choose (0, 31)) $ \first ->
      forAll (choose (0, 31)) $ \second ->
        let lower = min first second
            upper = max first second
            crossed =
              any (\time -> lower < time && time <= upper) (changeTimes stream)
        in property
          (crossed || snapshotAt lower stream == snapshotAt upper stream)

-- _temporal-model.md M11, C2; RULINGS.md RG1.
prop_duplicatesKept :: Property
prop_duplicatesKept =
  forAll genEvent $ \event@(Event key payload start _) ->
    (bagCount (key, payload) <$> snapshotAt start (canonical [event, event]))
      === Just 2

-- _temporal-model.md M5, C3; RULINGS.md RG2.
prop_oneEndEndsOne :: Property
prop_oneEndEndsOne =
  forAll (choose (1, 6)) $ \starts ->
    forAll (choose (0, starts)) $ \ends ->
      let items :: [Item Int Int]
          items =
            replicate starts (Start 0 7 1)
              ++ replicate ends (End 0 7 1 5)
          meanings = interpretations testDomain NoSuppliedComparer items
          remaining = toInteger (starts - ends)
      in conjoin
        [ property (not (null meanings))
        , conjoin
            [ (bagCount (0, 7) <$> snapshotAt 5 stream) === Just remaining
            | stream <- meanings
            ]
        ]

-- _temporal-model.md C1; RULINGS.md RG6.
prop_matchingRequiresKeyStartAndValue :: Property
prop_matchingRequiresKeyStartAndValue =
  let badStreams :: [[Item Int Int]]
      badStreams =
        [ [Start 0 7 1, End 1 7 1 5]
        , [Start 0 7 1, End 0 7 2 5]
        , [Start 0 7 1, End 0 8 1 5]
        , [Start 0 7 1, End 0 7 1 5, End 0 7 1 6]
        ]
  in property (all (not . wellFormed testDomain NoSuppliedComparer) badStreams)

-- _temporal-model.md MA7; RULINGS.md RG6.
prop_orphanHasNoMeaning :: Property
prop_orphanHasNoMeaning =
  let items :: [Item Int Int]
      items = [End 0 7 1 5]
  in conjoin
    [ interpretations testDomain NoSuppliedComparer items === []
    , property (not (permittedMeaning testDomain NoSuppliedComparer items []))
    ]

-- _temporal-model.md MA8, C3.
prop_customMatchingRetainsAlternatives :: Property
prop_customMatchingRetainsAlternatives =
  let items :: [Item Int Int]
      items = [Start 0 1 0, Start 0 2 0, End 0 0 0 5]
      meanings =
        interpretations testDomain
          (SuppliedComparerDecides (\_ _ -> True)) items
      expected = Set.fromList [Just (bag [(0, 1)]), Just (bag [(0, 2)])]
  in conjoin
    [ Set.fromList (map (snapshotAt 5) meanings) === expected
    , interpretations testDomain NoSuppliedComparer items === []
    , interpretations testDomain ValueDespiteSuppliedComparer items === []
    , Set.fromList
        (map (snapshotAt 5)
          (interpretations testDomain
            (OtherMatchingReading (\_ _ -> True)) items)) === expected
    ]

-- _temporal-model.md M4, M5, M24(a).
prop_intervalEdgeEquivalence :: Property
prop_intervalEdgeEquivalence =
  forAll genEvents $ \events ->
    let reference = canonical events
        items = asEdges testDomain events
        meanings = interpretations testDomain NoSuppliedComparer items
    in conjoin
      [ property (not (null meanings))
      , property (permittedMeaning testDomain NoSuppliedComparer items events)
      , property (all (snapshotEquivalent reference) meanings)
      ]

-- _temporal-model.md M16, M17, M19.
prop_punctuationDoesNotChangeSnapshots :: Property
prop_punctuationDoesNotChangeSnapshots =
  forAll genEvents $ \events ->
    let allEvents = Event 0 7 1 4 : Event 1 8 3 5 : events
        reference = canonical allEvents
        dataItems = asIntervals allEvents
        controls = [Punctuation 2, Punctuation 3, Punctuation 32]
        presentations =
          [ sortOn syncTime (controls ++ dataItems)
          , sortOn syncTime (dataItems ++ controls)
          ]
    in conjoin
      [ let meanings = interpretations testDomain NoSuppliedComparer items
        in property
          (not (null meanings) && all (snapshotEquivalent reference) meanings)
      | items <- presentations
      ]

-- _temporal-model.md M7, M11, M23; RULINGS.md RG1.
-- Reflexivity, guaranteed distinct multiplicity, independent chronon counts.
prop_equivalenceSelfAndDistinct :: Property
prop_equivalenceSelfAndDistinct =
  forAll genEvents $ \events ->
    let event = Event 0 7 1 5
        stream = canonical (event : events)
        different = canonical (event : event : events)
        -- helper: enumerate occupied chronons directly from the fixture.
        expectedAt time = bag
          [ (key, payload)
          | Event key payload start end <- event : events
          , time `elem` [start .. end - 1]
          ]
    in conjoin
      [ snapshotEquivalent stream stream === True
      , snapshotEquivalent stream different === False
      , conjoin
          [ snapshotAt time stream === Just (expectedAt time)
          | time <- [0 .. 31]
          ]
      ]

-- _temporal-model.md M23, M24; RULINGS.md RG1.
prop_equivalenceSymmetric :: Property
prop_equivalenceSymmetric =
  forAll genEvent $ \event ->
    forAll genEvents $ \events ->
      let left = canonical (event : events)
          same = canonical (concatMap chopEvent (event : events))
          different = canonical (event : event : events)
      in conjoin
        [ conjoin
            [ snapshotEquivalent left right === expected
            , snapshotEquivalent right left === expected
            ]
        | (right, expected) <- [(same, True), (different, False)]
        ]

-- _temporal-model.md M7, M23.
prop_equivalenceMatchesEveryTime :: Property
prop_equivalenceMatchesEveryTime =
  forAll genStream $ \left ->
    forAll genStream $ \right ->
      snapshotEquivalent left right ===
        all (\time -> snapshotAt time left == snapshotAt time right) [0 .. 31]

-- _temporal-model.md M23, M24.
prop_equivalenceTransitive :: Property
prop_equivalenceTransitive =
  forAll genEvents $ \events ->
    let left = canonical events
        pieces = concatMap chopEvent events
        middle = canonical pieces
        rights =
          interpretations testDomain NoSuppliedComparer (asEdges testDomain pieces)
    in conjoin
      [ property (not (null rights))
      , property (snapshotEquivalent left middle)
      , conjoin
          [ property
              (snapshotEquivalent middle right && snapshotEquivalent left right)
          | right <- rights
          ]
      ]

-- _temporal-model.md M24(b).
prop_choppingPreservesSnapshots :: Property
prop_choppingPreservesSnapshots =
  forAll genEvents $ \events ->
    property (snapshotEquivalent
      (canonical events) (canonical (concatMap chopEvent events)))

-- _temporal-model.md M25, M26.
prop_startTimeSelectionCanDistinguishChopping :: Property
prop_startTimeSelectionCanDistinguishChopping =
  let whole = canonical [Event 0 7 1 5]
      pieces = canonical [Event 0 7 1 3, Event 0 7 3 5]
  in conjoin
    [ semanticBasis StartTimeSelection === EventBased
    , property (snapshotEquivalent whole pieces)
    , property
        (not (snapshotEquivalent
          (selectStartTimes whole) (selectStartTimes pieces)))
    , property (not (viewUpdateLawAt selectStartTimes whole pieces))
    ]

-- _temporal-model.md M28, M29.
prop_pointsAreOneChronon :: Property
prop_pointsAreOneChronon =
  forAll (choose (0, 31)) $ \time ->
    pointEvent testDomain (0 :: Int) (7 :: Int) time
      === Just (Event 0 7 time (time + 1))

-- _temporal-model.md M3, M4, M29.
prop_invalidLifetimesRejected :: Property
prop_invalidLifetimesRejected =
  let items :: [Item Int Int]
      items =
        [ Interval 0 7 5 5, Interval 0 7 5 4
        , Interval 0 7 (-1) 2, Interval 0 7 1 33
        , Start 0 7 32, End 0 7 (-1) 5
        , End 0 7 1 32, End 0 7 5 5
        ]
      paired :: [[Item Int Int]]
      paired =
        [ [Start 0 7 1, End 0 7 1 32]
        , [Start 0 7 5, End 0 7 5 5]
        ]
  in conjoin
    [ property (all (not . validItem testDomain) items)
    , property
        (all (not . wellFormed testDomain NoSuppliedComparer . (: [])) items)
    , property (all (not . wellFormed testDomain NoSuppliedComparer) paired)
    , property (validItem testDomain (End (0 :: Int) (7 :: Int) 1 5))
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("M1/M29 time bounds", prop_timeBounds)
  , ("M2/M7 half-open lifetimes", prop_halfOpen)
  , ("M6 sync times", prop_syncTimes)
  , ("MA5 all equal-time orders", prop_allTieOrdersPermitted)
  , ("M6/MA5 ordering relation", prop_orderRelation)
  , ("M17 decreasing time", prop_decreasingTimeRejected)
  , ("M8 endpoint changes", prop_changesOnlyAtEndpoints)
  , ("RG1 duplicate multiplicity", prop_duplicatesKept)
  , ("RG2 one end per event", prop_oneEndEndsOne)
  , ("C1 matching components", prop_matchingRequiresKeyStartAndValue)
  , ("RG6 orphan end", prop_orphanHasNoMeaning)
  , ("MA8 matching alternatives", prop_customMatchingRetainsAlternatives)
  , ("M24(a) encoding equivalence", prop_intervalEdgeEquivalence)
  , ("M19 punctuation invariance", prop_punctuationDoesNotChangeSnapshots)
  , ("M7/M23 self and distinct snapshots", prop_equivalenceSelfAndDistinct)
  , ("M23 symmetry", prop_equivalenceSymmetric)
  , ("M23 exhaustive time comparison", prop_equivalenceMatchesEveryTime)
  , ("M23 transitivity", prop_equivalenceTransitive)
  , ("M24(b) chopping", prop_choppingPreservesSnapshots)
  , ("M26 lifetime sensitivity", prop_startTimeSelectionCanDistinguishChopping)
  , ("M28 points", prop_pointsAreOneChronon)
  , ("M3/M4 invalid lifetimes", prop_invalidLifetimesRejected)
  ]
