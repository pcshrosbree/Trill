module Trill.Formal.TumblingWindowLifetimeProps where

import Test.QuickCheck hiding (arbitrary, output)
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Encoding
import Trill.Formal.Model
import Trill.Formal.TumblingWindowLifetime
import Trill.Formal.Types

-- helper
domain :: TimeDomain
domain = TimeDomain 32

-- helper
wf ::
  (Eq key, Eq payload) =>
  TimeDomain -> [Item key payload] -> WellFormed key payload
wf timeDomain items =
  case interpretations timeDomain NoSuppliedComparer items of
    stream : _ -> stream
    [] -> error "TumblingProps: invalid fixture"

-- helper
quiet :: TumblingReadings Int Int
quiet = TumblingReadings (\_ _ _ _ _ -> False) (\_ output -> null output)

-- helper
openReadings :: TumblingReadings Int Int
openReadings = quiet { tumblingOpen = \_ _ _ _ _ -> True }

-- helper
named :: ErrorExplanation
named = ErrorExplanation (FailureIdentity "edge limitation")
  EdgeInputRefusal True True

-- helper
returned :: [Event Int Int] -> TumblingObservation Int Int
returned = TumblingReturned . Accepted . wf domain . asIntervals

-- helper: independent bounded search for the next grid point.
referenceBoundary :: Time -> Time -> Time -> Time
referenceBoundary duration offset start =
  minimum
    [ boundary
    | boundary <- [start .. start + duration]
    , (boundary - offset) `mod` duration == 0
    ]

-- TumblingWindowLifetime.md C1, R4; RULINGS.md RG3.
prop_boundaryCeiling :: Property
prop_boundaryCeiling =
  forAll (choose (1, 12)) $ \duration ->
    forAll (choose (-24, 24)) $ \offset ->
      forAll (choose (0, 40)) $ \start ->
        let expected = referenceBoundary duration offset start
        in conjoin
          [ boundaryAtOrAfter duration offset start === Just expected
          , boundaryAtOrAfter duration offset expected === Just expected
          , property (start <= expected && expected < start + duration)
          , boundaryAtOrAfter duration (offset + duration) start ===
              Just expected
          , defaultOffset === 0
          ]

-- TumblingWindowLifetime.md A4.
prop_nonpositiveArithmeticGuard :: Property
prop_nonpositiveArithmeticGuard =
  conjoin
    [ boundaryAtOrAfter 0 0 1 === Nothing
    , boundaryAtOrAfter (-3) 0 1 === Nothing
    , tumbleEvent 0 0 (Event (0 :: Int) (7 :: Int) 1 2) === Nothing
    , tumblingIssues domain 0 0 ([] :: [Event Int Int])
        === [NonPositiveDuration]
    ]

-- TumblingWindowLifetime.md R1-R4, R6, R7; RULINGS.md RG1-RG4.
-- Count, disjointness and snapshots are checked on operator-produced events.
prop_eventAndSnapshotLaws :: Property
prop_eventAndSnapshotLaws =
  forAll Core.genEvents $ \events ->
    forAll (choose (1, 5)) $ \duration ->
      forAll (choose (0, duration - 1)) $ \offset ->
        let expected =
              [ Event key payload boundary (boundary + duration)
              | Event key payload start _ <- events
              , let boundary = referenceBoundary duration offset start
              ]
            input = wf domain (asIntervals events)
            disjoint (Event _ _ a b) (Event _ _ c d) =
              (a == c && b == d) || b <= c || d <= a
            expectedAt time =
              bag
                [ (key, payload)
                | Event key payload start end <- expected
                , start <= time, time < end
                ]
        in case tumblingEvents duration offset events of
          Nothing -> counterexample "positive duration produced no events" False
          Just actual ->
            let output = wf domain (asIntervals actual)
            in conjoin
              [ actual === expected
              , property
                  (tumblingPermitted quiet duration offset input
                    (TumblingReturned (Accepted output)))
              , length actual === length events
              , property (and [disjoint a b | a <- actual, b <- actual])
              , conjoin
                  [ snapshotAt time output === Just (expectedAt time)
                  | time <- [0 .. 31]
                  ]
              ]

-- TumblingWindowLifetime.md R1-R4; RULINGS.md RG1, RG2, RG4, RG5.
prop_endIndependenceAndEncoding :: Property
prop_endIndependenceAndEncoding =
  let short = wf domain [Interval 0 7 1 2]
      long = wf domain [Interval 0 7 1 30]
      unbounded = wf domain [Start 0 7 1]
      edges = wf domain [Start 0 7 1, End 0 7 1 30]
      expected = [Event 0 7 4 8]
      duplicateInput = wf domain
        [Start 0 7 1, Start 0 7 1, End 0 7 1 5]
      duplicateOutput = [Event 0 7 4 8, Event 0 7 4 8]
      outputEdges = wf domain (asEdges domain expected)
  in conjoin
      [ property
          (all
            (\input -> tumblingPermitted quiet 4 0 input (returned expected))
            [short, long, unbounded, edges])
      , property
          (tumblingPermitted quiet 4 0 short
            (TumblingReturned (Accepted outputEdges)))
      , property
          (tumblingPermitted quiet 4 0 duplicateInput (returned duplicateOutput))
      , property
          (not (tumblingPermitted quiet 4 0 duplicateInput (returned expected)))
      ]

-- TumblingWindowLifetime.md R1-R4, R6; RULINGS.md RG1, RG3, RG4.
prop_outputGuardsAndTies :: Property
prop_outputGuardsAndTies =
  let input = wf domain [Interval 0 7 1 2, Interval 1 8 2 3]
      expected = [Event 0 7 4 8, Event 1 8 4 8]
      bad =
        [ []
        , [Event 0 7 4 8]
        , expected ++ [Event 0 7 4 8]
        , [Event 2 7 4 8, Event 1 8 4 8]
        , [Event 0 9 4 8, Event 1 8 4 8]
        , [Event 0 7 0 4, Event 1 8 4 8]
        , [Event 0 7 4 9, Event 1 8 4 8]
        ]
      reverseTies = wf domain [Interval 1 8 4 8, Interval 0 7 4 8]
      wrongDomain = wf (TimeDomain 64) (asIntervals expected)
  in conjoin
      [ property
          (all (not . tumblingPermitted quiet 4 0 input . returned) bad)
      , property
          (tumblingPermitted quiet 4 0 input
            (TumblingReturned (Accepted reverseTies)))
      , property
          (not (tumblingPermitted quiet 4 0 input
            (TumblingReturned (Accepted wrongDomain))))
      ]

-- TumblingWindowLifetime.md A3, A4; RULINGS.md RG3.
-- Quiet rejection at o=d isolates the entire upper-offset admission guard.
prop_numericOpenPoints :: Property
prop_numericOpenPoints =
  let input = wf domain [Interval 0 7 1 2]
      unusual = returned [Event 0 7 3 7]
      wrongUnusual = returned [Event 0 7 4 8]
      stopped = TumblingInterrupted [] (named { failureKind = OtherFailure })
      atMaximum = wf domain [Interval 0 7 31 32]
      infinityEnd = returned [Event 0 7 31 32]
      overflow = wf domain [Interval 0 7 30 31]
      exactMaximum = wf domain [Interval 0 7 28 29]
  in conjoin
      [ property (not (tumblingPermitted quiet 0 0 input stopped))
      , property (tumblingPermitted openReadings 0 0 input stopped)
      , property (tumblingPermitted openReadings (-2) 0 input stopped)
      , property (not (tumblingPermitted quiet 4 (-1) input unusual))
      , property (tumblingPermitted openReadings 4 (-1) input unusual)
      , property (tumblingPermitted openReadings 4 7 input unusual)
      , property (not (tumblingPermitted quiet 4 7 input unusual))
      , property (not (tumblingPermitted quiet 4 4 input wrongUnusual))
      , property (tumblingPermitted openReadings 4 4 input wrongUnusual)
      , property (not (tumblingPermitted openReadings 4 (-1) input wrongUnusual))
      , property (tumblingPermitted openReadings 4 (-1) input stopped)
      , tumblingIssues domain 1 0 [Event (0 :: Int) (7 :: Int) 31 32]
          === [EndpointBeyondMaxSyncTime]
      , property (not (tumblingPermitted quiet 1 0 atMaximum infinityEnd))
      , property (tumblingPermitted openReadings 1 0 atMaximum infinityEnd)
      , property (not (tumblingPermitted quiet 4 0 overflow stopped))
      , property (tumblingPermitted openReadings 4 0 overflow stopped)
      , property
          (tumblingPermitted quiet 2 1 exactMaximum
            (returned [Event 0 7 29 31]))
      ]

-- TumblingWindowLifetime.md A3-A5; RULINGS.md RG6, RG23.
-- Each accepted A4 guard is isolated: correct domain with wrong controls,
-- then wrong domain with permitted controls. Numeric open outputs differ
-- from the ordinary expectation, separately for each side of the disjunction.
prop_openOutputGuards :: Property
prop_openOutputGuards =
  let input = wf domain [Interval 0 7 1 2]
      overflow = wf domain [Interval 0 7 30 31]
      changed = returned [Event 0 7 1 2]
      check = tumblingPermitted openReadings 0 0 input
      control = TumblingReturned (Accepted (wf domain [Punctuation 3]))
      wrongDomain = TumblingReturned (Accepted (wf (TimeDomain 64) []))
      failure = TumblingReturned (Failed (named { failureKind = OtherFailure }))
      malformed = observeOutput domain NoSuppliedComparer [End 0 7 1 5]
  in conjoin
      [ property (check changed)
      , property (tumblingPermitted openReadings 4 0 overflow changed)
      , property (not (check control))
      , property (not (check wrongDomain))
      , property (check failure)
      , property (not (tumblingPermitted quiet 0 0 input failure))
      , case malformed of
          [observation] ->
            property (not (check (TumblingReturned observation)))
          _ -> counterexample "invalid malformed-output fixture" False
      ]

-- TumblingWindowLifetime.md R8; _temporal-model.md M24(b), M26;
-- RULINGS.md RG1, RG4.
prop_choppingCanChangeSnapshots :: Property
prop_choppingCanChangeSnapshots =
  let whole = wf domain [Interval 0 7 0 8]
      pieces = wf domain [Interval 0 7 0 4, Interval 0 7 4 8]
      wholeOutput = wf domain [Interval 0 7 0 4]
      piecesOutput = wf domain [Interval 0 7 0 4, Interval 0 7 4 8]
  in conjoin
      [ property (snapshotEquivalent whole pieces)
      , property
          (tumblingPermitted quiet 4 0 whole
            (TumblingReturned (Accepted wholeOutput)))
      , property
          (tumblingPermitted quiet 4 0 pieces
            (TumblingReturned (Accepted piecesOutput)))
      , property (not (snapshotEquivalent wholeOutput piecesOutput))
      , property
          (not (tumblingPermitted quiet 4 0 pieces
            (returned [Event 0 7 0 8])))
      ]

-- TumblingWindowLifetime.md R9.
prop_aggregateWindows :: Property
prop_aggregateWindows =
  let output = wf domain [Interval 0 7 4 8, Interval 0 7 4 8]
        :: WellFormed Int Int
  in conjoin
      [ tumblingAggregateAt bagSize 0 0 output === Nothing
      , tumblingAggregateAt bagSize 0 4 output === Just 2
      , tumblingAggregateAt bagSize 0 5 output === Just 2
      , tumblingAggregateAt bagSize 0 7 output === Just 2
      , tumblingAggregateAt bagSize 0 8 output === Nothing
      , tumblingAggregateAt bagSize 1 5 output === Nothing
      ]

-- TumblingWindowLifetime.md A5; RULINGS.md RG23.
prop_punctuationReadings :: Property
prop_punctuationReadings =
  let input = wf domain [Interval 0 7 1 2, Punctuation 2]
      output = TumblingReturned
        (Accepted (wf domain [Punctuation 2, Interval 0 7 4 8]))
      forwarding = quiet
        { tumblingPunctuations = \inputs controls -> controls == concat inputs }
      arbitrary = quiet { tumblingPunctuations = \_ _ -> True }
      shifted = TumblingReturned
        (Accepted (wf domain [Interval 0 7 4 8, Punctuation 5]))
      decreasing :: [Item Int Int]
      decreasing = [Interval 0 7 4 8, Punctuation 2]
  in conjoin
      [ property (tumblingPermitted forwarding 4 0 input output)
      , property (not (tumblingPermitted quiet 4 0 input output))
      , property (not (tumblingPermitted forwarding 4 0 input shifted))
      , property (tumblingPermitted arbitrary 4 0 input shifted)
      , property (not (wellFormed domain NoSuppliedComparer decreasing))
      ]

-- RULINGS.md RG5, Scope points 1 and 4.
prop_edgeRefusalGuards :: Property
prop_edgeRefusalGuards =
  let edges = wf domain [Start 0 7 1]
      intervals = wf domain [Interval 0 7 1 2]
      check input explanation =
        tumblingPermitted quiet 4 0 input
          (TumblingReturned (Failed explanation))
  in conjoin
      [ property (check edges named)
      , property (not (check intervals named))
      , property (not (check edges (named { messageTrueOfInput = False })))
      , property
          (not (check edges (named { messageExplainsLimitation = False })))
      , property (not (check edges (named { failureKind = OtherFailure })))
      , property
          (tumblingPermitted quiet 0 0 edges (TumblingReturned (Failed named)))
      ]

-- helper law: RG5 edge-detection helper, including arbitrary physical lists.
prop_edgeHelper :: Property
prop_edgeHelper =
  conjoin
    [ tumblingHasEdges [End (0 :: Int) (7 :: Int) 1 5] === True
    , tumblingHasEdges [Start (0 :: Int) (7 :: Int) 1] === True
    , tumblingHasEdges [Interval (0 :: Int) (7 :: Int) 1 5] === False
    , tumblingHasEdges ([Punctuation 1] :: [Item Int Int]) === False
    ]

-- TumblingWindowLifetime.md C1, A4, A5; RULINGS.md RG3, RG4, RG23.
-- Empty pending output and no exceptional future isolate ordinary futures,
-- including the case whose ordinary output end equals MaxSyncTime.
prop_shiftedPunctuationBound :: Property
prop_shiftedPunctuationBound =
  let prefix = wf domain [Interval (0 :: Int) True 1 2]
      nearMaximum = wf domain [Interval (0 :: Int) True 28 29]
      exists predicate = predicate False || predicate True
      noExceptionalData = const False
      pending = [Interval 0 True 4 8]
      earlierPending = [Interval 0 True 0 4]
      finished = wf domain [Punctuation 32] :: WellFormed Int Bool
  in conjoin
      [ property
          (tumblingPunctuationAt exists noExceptionalData 4 0 prefix pending 4)
      , property
          (not (tumblingPunctuationAt exists noExceptionalData
            4 0 prefix pending 5))
      , property
          (not (tumblingPunctuationAt exists noExceptionalData
            4 0 prefix earlierPending 4))
      , property
          (not (tumblingPunctuationAt exists (== 2) 4 0 prefix pending 4))
      , property
          (tumblingPunctuationAt exists noExceptionalData 4 0 finished [] 32)
      , property
          (tumblingPunctuationAt exists noExceptionalData 4 0 prefix [] 4)
      , property
          (not (tumblingPunctuationAt exists noExceptionalData 4 0 prefix [] 5))
      , property
          (tumblingPunctuationAt exists noExceptionalData 2 1 nearMaximum [] 29)
      , property
          (not (tumblingPunctuationAt exists noExceptionalData
            2 1 nearMaximum [] 30))
      ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Tumbling boundary ceiling", prop_boundaryCeiling)
  , ("Tumbling nonpositive arithmetic guard", prop_nonpositiveArithmeticGuard)
  , ("Tumbling events and snapshots", prop_eventAndSnapshotLaws)
  , ("Tumbling end independence and encodings", prop_endIndependenceAndEncoding)
  , ("Tumbling output guards and ties", prop_outputGuardsAndTies)
  , ("Tumbling numeric open points", prop_numericOpenPoints)
  , ("Tumbling open-output guards", prop_openOutputGuards)
  , ("Tumbling chopping sensitivity", prop_choppingCanChangeSnapshots)
  , ("Tumbling aggregate windows", prop_aggregateWindows)
  , ("Tumbling punctuation readings", prop_punctuationReadings)
  , ("Tumbling edge-refusal guards", prop_edgeRefusalGuards)
  , ("Tumbling edge helper", prop_edgeHelper)
  , ("Tumbling shifted punctuation bound", prop_shiftedPunctuationBound)
  ]
