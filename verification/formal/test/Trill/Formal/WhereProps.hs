module Trill.Formal.WhereProps where

import Test.QuickCheck hiding (output)
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus(OrdinaryLambdas))
import Trill.Formal.Model
import Trill.Formal.Types
import Trill.Formal.Where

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
    [] -> error "WhereProps: invalid fixture"

-- helper
quiet :: WhereReadings Int Int ()
quiet = WhereReadings
  (const False) (\_ _ _ -> False) (\_ _ _ -> False)
  ForwardInputOnly NoSuppliedComparer
  (const OrdinaryLambdas) (const False)

-- helper
run ::
  (Int -> Bool) -> WellFormed Int Int -> Outcome Int Int -> Bool
run predicate input output =
  wherePermitted quiet (PurePredicate (Right . predicate)) input
    (map (Right . predicate) (wherePayloads (physicalItems input)))
    (WhereReturned output)

-- helper
named :: ErrorExplanation
named = ErrorExplanation (FailureIdentity "edge limitation")
  EdgeInputRefusal True True

-- Where.md R1-R7, R10; Event form; _temporal-model.md M7; RULINGS.md RG1.
prop_rowsAndSnapshots :: Property
prop_rowsAndSnapshots =
  forAll Core.genStream $ \input ->
    let kept =
          [ item
          | item <- physicalItems input
          , maybe True even (itemPayload item)
          ]
        output = wf domain kept
        payloads = wherePayloads (physicalItems input)
        answers = map (Right . even) payloads
    in conjoin
      [ property (run even input (Accepted output))
      , property
          (linqWherePermitted quiet (PurePredicate (Right . even))
            input answers (WhereReturned (Accepted output)))
      , whereRows (map even payloads) (physicalItems input) ===
          filter isData kept
      , conjoin
          [ snapshotAt time output ===
              fmap (whereSnapshot even) (snapshotAt time input)
          | time <- [0 .. 31]
          ]
      ]

-- Where.md R1-R3, R6, R7; Event form.
prop_rejectChangedRows :: Property
prop_rejectChangedRows =
  let input = wf domain
        [Interval 0 2 1 5, Interval 0 4 1 5, Interval 0 3 1 5]
      first = Interval 0 2 1 5
      second = Interval 0 4 1 5
      bad =
        [ []
        , [first]
        , [first, second, second]
        , [second, first]
        , [Interval 1 2 1 5, second]
        , [Interval 0 8 1 5, second]
        , [Interval 0 2 1 6, second]
        , [Start 0 2 1, second, End 0 2 1 5]
        ]
  in conjoin
      [ property (run even input (Accepted (wf domain [first, second])))
      , property (all (not . run even input . Accepted . wf domain) bad)
      , property
          (not (run even input (Accepted (wf (TimeDomain 64) [first, second]))))
      ]

-- Where.md R6; RULINGS.md RG1, RG2.
prop_duplicatesAndEdges :: Property
prop_duplicatesAndEdges =
  forAll (choose (1, 6)) $ \count ->
    let events = replicate count (Event 0 2 1 5)
        intervals = wf domain (asIntervals events)
        edges = wf domain (asEdges domain events)
    in conjoin
      [ property (run even intervals (Accepted intervals))
      , property (run even edges (Accepted edges))
      , property (run odd edges (Accepted (wf domain [])))
      , snapshotAt 2 edges === Just (bag (replicate count (0, 2)))
      ]

-- Where.md R4; _temporal-model.md MA8; RULINGS.md RG6.
prop_logicalGuard :: Property
prop_logicalGuard =
  let meanings = interpretations domain
        (SuppliedComparerDecides (\_ _ -> True))
        [Start (0 :: Int) (2 :: Int) 0, End 0 3 0 5]
      output = wf domain [Start 0 2 0]
  in case meanings of
       input : _ -> property (not (run even input (Accepted output)))
       [] -> counterexample "invalid custom-matching fixture" False

-- Where.md A2, A3.
-- Short witnesses isolate length; fabricated throws isolate pure agreement.
prop_evaluationGuards :: Property
prop_evaluationGuards =
  let input = wf domain [Interval 0 2 1 5, Interval 0 2 1 5]
      emptyOutput = WhereReturned (Accepted (wf domain []))
      oneOutput = WhereReturned (Accepted (wf domain [Interval 0 2 1 5]))
      impure = ImpurePredicate (\_ _ -> True)
      constrained = ImpurePredicate
        (\payloads answers ->
          payloads == [2, 2] && answers == [Right True, Right False])
      openReadings = quiet { whereExceptional = \_ _ _ -> True }
      stopped = WhereInterrupted [] named
  in conjoin
      [ property (not (wherePermitted quiet impure input [] emptyOutput))
      , property
          (wherePermitted quiet impure input [Right True, Right False] oneOutput)
      , property
          (wherePermitted quiet constrained input
            [Right True, Right False] oneOutput)
      , property
          (not (wherePermitted quiet constrained input
            [Right False, Right True] oneOutput))
      , property
          (not (wherePermitted openReadings
            (PurePredicate (const (Right True))) input
            [Left (), Left ()] stopped))
      , property
          (wherePermitted openReadings
            (PurePredicate (const (Left ()))) input
            [Left (), Left ()] stopped)
      , property
          (not (wherePermitted quiet
            (PurePredicate (const (Left ()))) input
            [Left (), Left ()] stopped))
      ]

-- Where.md A2, A1; RULINGS.md RG6, RG23.
-- Both disagreement directions consult A2. Each shape guard is isolated
-- with a permissive response relation and the other shape conditions true.
prop_impureEdgeReadings :: Property
prop_impureEdgeReadings =
  let input = wf domain [Start 0 2 1, End 0 2 1 5]
      impure = ImpurePredicate (\_ _ -> True)
      openReadings = quiet { whereImpureEdges = \_ _ _ -> True }
      startOnly = [Right True, Right False]
      endOnly = [Right False, Right True]
      unbounded = WhereReturned (Accepted (wf domain [Start 0 2 1]))
      problem = named { failureKind = OtherFailure }
      stopped = WhereInterrupted [End 0 2 1 5] problem
      failure = WhereReturned (Failed problem)
      wrongDomain = WhereReturned
        (Accepted (wf (TimeDomain 64) [Start 0 2 1]))
      wrongControls = WhereReturned
        (Accepted (wf domain [Start 0 2 1, Punctuation 6]))
      check readings answers observation =
        wherePermitted readings impure input answers observation
      malformed = observeOutput domain NoSuppliedComparer [End 0 2 1 5]
  in conjoin
      [ property (check openReadings startOnly unbounded)
      , property (not (check quiet startOnly unbounded))
      , property (check openReadings endOnly stopped)
      , property (not (check quiet endOnly stopped))
      , property (check openReadings endOnly failure)
      , property (not (check quiet endOnly failure))
      , property (not (check openReadings startOnly wrongDomain))
      , property (not (check openReadings startOnly wrongControls))
      , case malformed of
          [observation] ->
            property (not (check openReadings endOnly (WhereReturned observation)))
          _ -> counterexample "invalid malformed-output fixture" False
      ]

-- Where.md R1-R3, R6, R7, A2; Event form.
-- Removing the disagreement condition rejects valid output under quiet
-- and admits fabricated output under openReadings. All other guards hold.
prop_coherentImpureEdges :: Property
prop_coherentImpureEdges =
  let pair = [Start 0 2 1, End 0 2 1 5]
      mixed = [Start 0 2 1, Interval 1 8 2 3, End 0 2 1 5]
      fixtures =
        [ (pair, [True, True], pair)
        , (pair, [False, False], [])
        , (mixed, [True, False, True], pair)
        , (mixed, [False, True, False], [Interval 1 8 2 3])
        , ([Start 0 2 1], [True], [Start 0 2 1])
        , ([Start 0 2 1], [False], [])
        ]
      impure = ImpurePredicate (\_ _ -> True)
      openReadings = quiet { whereImpureEdges = \_ _ _ -> True }
      problem = named { failureKind = OtherFailure }
      observed rows = WhereReturned (Accepted (wf domain rows))
  in conjoin
      [ let check = wherePermitted readings impure (wf domain items)
                      (map Right decisions)
        in conjoin
          [ property (check (observed kept))
          , property (not (check (observed [Interval 9 9 0 31])))
          , property (not (check (observed (Interval 9 9 0 31 : kept))))
          , property (not (check (WhereReturned (Failed problem))))
          , property (not (check (WhereInterrupted [] problem)))
          , conjoin
              [ property (not (check (observed rows)))
              | rows <- [[], items], rows /= kept
              ]
          ]
      | (items, decisions, kept) <- fixtures
      , readings <- [quiet, openReadings]
      ]

-- Where.md A2; _temporal-model.md C1, C3, MA8; RULINGS.md RG2.
-- Equal end times isolate key, start-time and payload matching guards.
-- Unequal end times isolate agreement with the input's logical witness.
-- Duplicate starts retain both occurrence resolutions; no pairing is chosen.
prop_edgeDecisionMatching :: Property
prop_edgeDecisionMatching =
  let decisions = [True, False, True, False]
      coherent =
        [ [Start (0 :: Int) (2 :: Int) 1, Start 1 2 1, End 0 2 1 5, End 1 2 1 5]
        , [Start 0 2 1, Start 0 2 2, End 0 2 1 5, End 0 2 2 5]
        , [Start 0 2 1, Start 0 4 1, End 0 2 1 5, End 0 4 1 5]
        ]
      duplicate = wf domain [Start (0 :: Int) (2 :: Int) 1, Start 0 2 1, End 0 2 1 5]
      matching = SuppliedComparerDecides (\_ _ -> True)
      meanings = interpretations domain matching
        [Start (0 :: Int) (2 :: Int) 1, Start 0 4 1, End 0 9 1 5, End 0 9 1 6]
      expected = bag [Event 0 2 1 5, Event 0 4 1 6]
      selected = filter ((== expected) . bag . logicalEvents) meanings
      unequal = interpretations domain matching [Start 0 2 1, End 0 3 1 5]
      impure = ImpurePredicate (\_ _ -> True)
      failure = WhereReturned (Failed (named { failureKind = OtherFailure }))
      openReadings = quiet
        { whereInputMatching = matching
        , whereImpureEdges = \_ _ _ -> True
        }
  in conjoin
      [ conjoin
          [ whereEdgeCases NoSuppliedComparer (wf domain items) decisions
              === [False]
          | items <- coherent
          ]
      , bag (whereEdgeCases NoSuppliedComparer duplicate [True, False, True])
          === bag [False, True]
      , case selected of
          input : _ -> whereEdgeCases matching input decisions === [False]
          [] -> counterexample "invalid selected matching fixture" False
      , case unequal of
          input : _ -> conjoin
            [ whereEdgeCases matching input [True, False] === [True]
            , property
                (wherePermitted openReadings impure input
                  [Right True, Right False] failure)
            , property
                (not (wherePermitted
                  (openReadings { whereImpureEdges = \_ _ _ -> False })
                  impure input [Right True, Right False] failure))
            ]
          [] -> counterexample "invalid unequal-payload fixture" False
      ]

-- Where.md A3.
prop_nullReading :: Property
prop_nullReading =
  let input = wf domain [Interval 0 2 1 5]
      stopped = WhereInterrupted [] named
      readsNull = quiet
        { whereNullPayload = (== 2)
        , whereExceptional = \_ _ _ -> True
        }
      expression = PurePredicate (const (Right True :: Either () Bool))
  in conjoin
      [ property
          (wherePermitted readsNull expression input [Right True] stopped)
      , property
          (not (wherePermitted quiet expression input [Right True] stopped))
      , property
          (not (wherePermitted
            (readsNull { whereExceptional = \_ _ _ -> False })
            expression input [Right True] stopped))
      ]

-- Where.md A1; RULINGS.md RG23.
prop_punctuationReadings :: Property
prop_punctuationReadings =
  let input = wf domain [Punctuation 1, Interval 0 3 1 5]
      output controls = WhereReturned (Accepted (wf domain controls))
      added = quiet
        { wherePunctuations = ForwardAndAddForDrops (\_ _ _ -> True) }
      check readings controls =
        wherePermitted readings (PurePredicate (Right . even)) input
          [Right False] (output controls)
      noDrop = wf domain [Punctuation 1]
  in conjoin
      [ property (check quiet [Punctuation 1])
      , property (not (check quiet [Punctuation 1, Punctuation 2]))
      , property (check added [Punctuation 1, Punctuation 2])
      , property (not (check added [Punctuation 2]))
      , property
          (not (check
            (added
              { wherePunctuations = ForwardAndAddForDrops (\_ _ _ -> False) })
            [Punctuation 1, Punctuation 2]))
      , property
          (not (wherePermitted added (PurePredicate (Right . even))
            noDrop [] (output [Punctuation 1, Punctuation 2])))
      ]

-- Where.md R9, A4.
prop_filteredWindow :: Property
prop_filteredWindow =
  conjoin
    [ filteredWindow SuppressWhenNonePass even bagSize
        (bag ([] :: [Int])) === Nothing
    , filteredWindow ReportZeroPassingValue even bagSize
        (bag ([] :: [Int])) === Nothing
    , filteredWindow SuppressWhenNonePass even bagSize
        (bag [1 :: Int, 3]) === Nothing
    , filteredWindow ReportZeroPassingValue even bagSize
        (bag [1 :: Int, 3]) === Just 0
    , filteredWindow SuppressWhenNonePass even bagSize
        (bag [2 :: Int, 2, 3]) === Just 2
    , filteredWindow ReportZeroPassingValue even bagSize
        (bag [2 :: Int, 2, 3]) === Just 2
    ]

-- RULINGS.md RG5, Scope points 1 and 4.
prop_edgeRefusalGuards :: Property
prop_edgeRefusalGuards =
  let edgeInput = wf domain [Start 0 2 1]
      intervalInput = wf domain [Interval 0 2 1 5]
      failure explanation = WhereReturned (Failed explanation)
      check input explanation =
        wherePermitted quiet (PurePredicate (Right . even)) input []
          (failure explanation)
  in conjoin
      [ property (check edgeInput named)
      , property (not (check intervalInput named))
      , property (not (check edgeInput (named { messageTrueOfInput = False })))
      , property
          (not (check edgeInput (named { messageExplainsLimitation = False })))
      , property (not (check edgeInput (named { failureKind = OtherFailure })))
      ]

-- helper law: RG5 edge-detection helper, including arbitrary physical lists.
prop_edgeHelper :: Property
prop_edgeHelper =
  conjoin
    [ whereHasEdges [End (0 :: Int) (2 :: Int) 1 5] === True
    , whereHasEdges [Start (0 :: Int) (2 :: Int) 1] === True
    , whereHasEdges [Interval (0 :: Int) (2 :: Int) 1 5] === False
    , whereHasEdges ([Punctuation 1] :: [Item Int Int]) === False
    ]

-- Where.md A1; RULINGS.md RG23, Consequences.
-- Bool gives an exact finite existential.
prop_punctuationBound :: Property
prop_punctuationBound =
  let prefix = wf domain [Interval (0 :: Int) True 1 5]
      exists predicate = predicate False || predicate True
      pending = [Interval 0 True 2 4]
  in conjoin
      [ property (wherePunctuationAt exists id prefix [] 1)
      , property (not (wherePunctuationAt exists id prefix [] 2))
      , property (wherePunctuationAt exists (const False) prefix [] 32)
      , property
          (not (wherePunctuationAt exists (const False) prefix pending 3))
      , property (not (wherePunctuationAt exists id prefix [] (-1)))
      ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Where rows, snapshots and LINQ", prop_rowsAndSnapshots)
  , ("Where changed rows rejected", prop_rejectChangedRows)
  , ("Where duplicates and edges", prop_duplicatesAndEdges)
  , ("Where logical guard with custom matching", prop_logicalGuard)
  , ("Where evaluation guards", prop_evaluationGuards)
  , ("Where impure edge readings", prop_impureEdgeReadings)
  , ("Where coherent impure edges", prop_coherentImpureEdges)
  , ("Where edge-decision matching", prop_edgeDecisionMatching)
  , ("Where null parameter", prop_nullReading)
  , ("Where punctuation readings", prop_punctuationReadings)
  , ("Where filtered-window emptiness", prop_filteredWindow)
  , ("Where edge-refusal guards", prop_edgeRefusalGuards)
  , ("Where edge helper", prop_edgeHelper)
  , ("Where punctuation bound", prop_punctuationBound)
  ]
