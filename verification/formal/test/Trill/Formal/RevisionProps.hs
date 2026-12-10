module Trill.Formal.RevisionProps where

import qualified Data.Map.Strict as Map
import Test.QuickCheck
import Trill.Formal.Contracts
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Progress
import qualified Trill.Formal.ProgressProps as Progress
import Trill.Formal.Types

-- RULINGS.md RG5, Scope points 1-5; RG6; _temporal-model.md M27.
-- Rows/columns: good, different, malformed, unnamed, refusal A, other A,
-- refusal B, other B. Every cell checks the ENTIRE verdict, including notes,
-- candidates and the interval-independent permission for a named edge refusal.
-- An API CONTRACT note is not a class; nor is MISLEADING-ERROR a class here.
prop_bothEncodingOutcomesAreJudged :: Property
prop_bothEncodingOutcomesAreJudged =
  let good = Accepted (Core.canonical [Event 0 7 1 5])
      different = Accepted (Core.canonical [Event 0 8 1 5])
      malformedItems :: [Item Int Int]
      malformedItems = [End 0 7 1 5]
      identityA = FailureIdentity "failure A"
      identityB = FailureIdentity "failure B"
      -- helper: literal expected verdicts, not calls to the classifier.
      s = EncodingVerdict EncodingParitySatisfied False Nothing []
      r = EncodingVerdict EncodingParitySatisfied True Nothing []
      d = EncodingVerdict EncodingParityDefect False Nothing []
      dr = EncodingVerdict EncodingParityDefect True Nothing []
      n = EncodingVerdict NoEncodingParityQuestion False Nothing []
      nr = EncodingVerdict NoEncodingParityQuestion True Nothing []
      ab = EncodingVerdict NoEncodingParityQuestion False
             (Just (identityA, identityB)) []
      abr = EncodingVerdict NoEncodingParityQuestion True
              (Just (identityA, identityB)) []
      ba = EncodingVerdict NoEncodingParityQuestion False
             (Just (identityB, identityA)) []
      bar = EncodingVerdict NoEncodingParityQuestion True
              (Just (identityB, identityA)) []
      ui = EncodingVerdict NoEncodingParityQuestion False Nothing [IntervalForm]
      uir = EncodingVerdict NoEncodingParityQuestion True Nothing [IntervalForm]
      ue = EncodingVerdict NoEncodingParityQuestion False Nothing [EdgeForm]
      ub = EncodingVerdict NoEncodingParityQuestion False Nothing
             [IntervalForm, EdgeForm]
      expected =
        [ [s, d, d, d, r, d, r, d]
        , [d, s, d, d, r, d, r, d]
        , [d, d, d, d, dr, d, dr, d]
        , [d, d, d, ub, uir, ui, uir, ui]
        , [d, d, d, ue, nr, n, abr, ab]
        , [d, d, d, ue, nr, n, abr, ab]
        , [d, d, d, ue, bar, ba, nr, n]
        , [d, d, d, ue, bar, ba, nr, n]
        ]
  in case observeOutput Core.testDomain NoSuppliedComparer malformedItems of
       [malformed] ->
         let outcomes =
               [ good, different, malformed
               , Failed (ErrorExplanation identityA OtherFailure False False)
               , Failed (ErrorExplanation identityA EdgeInputRefusal True True)
               , Failed (ErrorExplanation identityA OtherFailure True True)
               , Failed (ErrorExplanation identityB EdgeInputRefusal True True)
               , Failed (ErrorExplanation identityB OtherFailure True True)
               ]
         in conjoin
           [ malformedOutputItems malformed === Just malformedItems
           , conjoin
               [ conjoin
                   [ encodingVerdict reference candidate === verdict
                   , encodingPairPermitted reference candidate ===
                       (parityAssessment verdict /= EncodingParityDefect)
                   ]
               | (reference, row) <- zip outcomes expected
               , (candidate, verdict) <- zip outcomes row
               ]
           ]
       _ -> counterexample "expected one classified malformed output" False

-- RULINGS.md RG6; _temporal-model.md M3-M6, M16; RULINGS.md RG23.
-- Empty and nonempty well-formed lists cannot acquire a malformed label.
-- Each invalid fixture isolates matching, order, or timestamp validity.
prop_observeOutputValidatesClassification :: Property
prop_observeOutputValidatesClassification =
  let goodItems :: [Item Int Int]
      goodItems = [Interval 0 7 1 5]
      invalidItems :: [[Item Int Int]]
      invalidItems =
        [ [End 0 7 1 5]
        , [Punctuation 3, Punctuation 2]
        , [Punctuation 33]
        ]
      unnamed = ErrorExplanation (FailureIdentity "fixture") OtherFailure False False
      -- helper
      observe = observeOutput Core.testDomain NoSuppliedComparer
  in conjoin
    [ observe [] === [Accepted (Core.canonical [])]
    , observe goodItems === [Accepted (Core.canonical [Event 0 7 1 5])]
    , malformedOutputItems (Accepted (Core.canonical [])) === Nothing
    , malformedOutputItems (Failed unnamed :: Outcome Int Int) === Nothing
    , conjoin
        [ map malformedOutputItems (observe items) === [Just items]
        | items <- invalidItems
        ]
    ]

-- _temporal-model.md M9, M11, C2; RULINGS.md RG1.
-- Zero entries are absent elements in either snapshot contract.
-- Negative entries are retained and cannot equal a valid snapshot.
prop_snapshotQueriesIgnoreZeroEntries :: Property
prop_snapshotQueriesIgnoreZeroEntries =
  let empty = Core.canonical []
      input = Core.canonical [Event 0 7 1 5]
      -- helper
      zeroUnary :: [Bag (Int, Int)] -> Bag (Int, Int)
      zeroUnary _ = Map.singleton (0, 7) 0
      -- helper
      zeroBinary :: Bag (Int, Int) -> Bag (Int, Int) -> Bag (Int, Int)
      zeroBinary _ _ = Map.singleton (0, 7) 0
      -- helper
      withZero :: [Bag (Int, Int)] -> Bag (Int, Int)
      withZero [] = Map.singleton (9, 9) 0
      withZero (snapshot : _) = Map.insert (9, 9) 0 snapshot
      -- helper
      negative :: [Bag (Int, Int)] -> Bag (Int, Int)
      negative _ = Map.singleton (0, 7) (-1)
  in conjoin
    [ snapshotLaw zeroUnary [empty] empty === True
    , snapshotLaw2 zeroBinary empty empty empty === True
    , snapshotLaw withZero [input] input === True
    , snapshotLaw negative [empty] empty === False
    , normalizeBag (Map.singleton (0 :: Int) 0) === Map.empty
    , normalizeBag (Map.singleton (0 :: Int) (-1)) === Map.singleton 0 (-1)
    ]

-- _temporal-model.md M11-M14, C2; RULINGS.md RG1.
-- Input zero entries create no groups and do not reach the query.
-- Output zero entries do not appear in the grouped result.
prop_perKeyIgnoresZeroEntries :: Property
prop_perKeyIgnoresZeroEntries =
  let input :: Bag (Int, Int)
      input = Map.fromList [((0, 7), 2), ((0, 8), 0), ((1, 9), 0)]
      onlyZero :: Bag (Int, Int)
      onlyZero = Map.singleton (1, 9) 0
      -- helper: inspect the query arguments as well as returned multiplicities.
      query :: [Bag Int] -> Bag Int
      query snapshots
        | snapshots == [Map.singleton 7 2] =
            Map.fromList [(10, 1), (11, 0)]
        | otherwise = bag [99]
      -- helper: emits for any group it is incorrectly asked to process.
      constant :: [Bag Int] -> Bag Int
      constant _ = bag [10]
      -- helper: isolates output normalization from input normalization.
      zeroResult :: [Bag Int] -> Bag Int
      zeroResult _ = Map.singleton 10 0
  in conjoin
    [ keyPart 0 input === Map.singleton 7 2
    , keyPart 1 input === Map.empty
    , perKey query [input] === bag [(0, 10)]
    , perKey constant [onlyZero] === bag []
    , perKey zeroResult [bag [(0 :: Int, 7 :: Int)]] === bag []
    ]

-- OnCompletedPolicy.md R7, R8, A6(a), A6(b); RULINGS.md RG23.
-- No punctuation past the data is delivered, so reading (a) is still d.
-- Each reading rejects the other timestamp.
prop_undeliveredPunctuationRetainsBothReadings :: Property
prop_undeliveredPunctuationRetainsBothReadings =
  let prefix = Progress.checkedPrefix [Interval 0 7 2 20]
      -- helper
      permit reading controls =
        completionPermitted (UndeliveredPunctuation 5 reading)
          (Progress.controlReadings (\_ -> False))
          FlushOnCompletion prefix controls Progress.pendingFixture [10]
  in conjoin
    [ permit LatestDeliveredSyncTime [2] === True
    , permit LatestDeliveredSyncTime [5] === False
    , permit LaterPunctuationTime [5] === True
    , permit LaterPunctuationTime [2] === False
    , dataFrontier prefix === Just 2
    , dataFrontier
        (Progress.checkedPrefix [Start 0 7 2, End 0 7 2 7, Punctuation 9])
        === Just 7
    ]

-- _temporal-model.md M1, M16, M21; OnCompletedPolicy.md A6, A8; RG23.
-- At 33 only context range fails; at 1 only the later-than-data premise fails.
-- For delivered q=4 and reading (b), [2,5] meets required presence, upper
-- bound, ordering, A8 and delivery; only the delivered-prefix lower bound fails.
-- Deleting that lower-bound guard alone therefore makes this law fail.
prop_completionContextGuardsAreIsolated :: Property
prop_completionContextGuardsAreIsolated =
  let prefix = Progress.checkedPrefix [Start 0 7 2]
      later = Progress.checkedPrefix [Start 0 7 2, Punctuation 4]
      -- helper
      permit input time reading controls =
        completionPermitted (UndeliveredPunctuation time reading)
          (Progress.controlReadings (\_ -> False))
          FlushOnCompletion input controls Progress.pendingFixture [10]
  in conjoin
    [ permit prefix 33 LatestDeliveredSyncTime [2] === False
    , permit prefix 1 LatestDeliveredSyncTime [2] === False
    , permit prefix 5 LatestDeliveredSyncTime [2] === True
    , permit later 5 LaterPunctuationTime [2, 5] === False
    , permit later 5 LaterPunctuationTime [4, 5] === True
    , permit later 5 LatestDeliveredSyncTime [4] === True
    , permit later 5 LaterPunctuationTime [5] === True
    , completionPermitted NoUndeliveredPunctuation
        (Progress.controlReadings (\_ -> False)) FlushOnCompletion
        (Progress.checkedPrefix [Start 0 7 2, Punctuation 5])
        [5] Progress.pendingFixture [10] === True
    ]

-- OnCompletedPolicy.md A3; _temporal-model.md M16, M21.
-- No data and no delivered item: choose A3's no-punctuation reading.
-- A supplied but undelivered control does not supply a data frontier.
-- Changing maybe True to maybe False in completionTimingValid alone rejects
-- this permitted completion; the law still targets dcd3fdded6.
prop_noDataCompletionContextIsAdmitted :: Property
prop_noDataCompletionContextIsAdmitted =
  completionPermitted
    (UndeliveredPunctuation 5 LaterPunctuationTime)
    (Progress.controlReadings null)
    FlushOnCompletion (Progress.checkedPrefix [])
    [] Progress.pendingFixture [10] === True

-- OnCompletedPolicy.md A6 (p > d); RULINGS.md RG23, A6 consequence.
-- At equality, only the context's strict later-than-data guard fails.
-- Deleting that guard, or changing < to <=, admits the rejected completion.
prop_equalDataTimeIsNotLater :: Property
prop_equalDataTimeIsNotLater =
  let prefix = Progress.checkedPrefix [Start 0 7 2]
      -- helper: only the supplied punctuation time varies.
      permit time =
        completionPermitted (UndeliveredPunctuation time LatestDeliveredSyncTime)
          (Progress.controlReadings (\_ -> False)) FlushOnCompletion prefix
          [2] Progress.pendingFixture [10]
  in conjoin
    [ permit 2 === False
    , permit 3 === True
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("RG5/RG6 complete encoding verdict matrix", prop_bothEncodingOutcomesAreJudged)
  , ("RG6 validated outcome classification", prop_observeOutputValidatesClassification)
  , ("M9/M11 query zero multiplicities", prop_snapshotQueriesIgnoreZeroEntries)
  , ("M11/M14 per-key zero multiplicities", prop_perKeyIgnoresZeroEntries)
  , ("RG23 A6 undelivered readings", prop_undeliveredPunctuationRetainsBothReadings)
  , ("RG23 A6 isolated context guards", prop_completionContextGuardsAreIsolated)
  , ("A3 / mutation dcd3fdded6: absent data frontier",
      prop_noDataCompletionContextIsAdmitted)
  , ("Mutation d0d379cba4: equality is not later",
      prop_equalDataTimeIsNotLater)
  ]
