module Trill.Formal.PinIProps where

import Test.QuickCheck
import Trill.Formal.Contracts
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Progress
import qualified Trill.Formal.ProgressProps as Progress
import Trill.Formal.Types

-- RULINGS.md RG5, Scope points 1-5.
-- False/True isolates truth of the message; True/False isolates explanation.
-- Deleting either conjunct in namesCause alone changes the expected verdicts.
-- Distinct identities also isolate both cause-naming guards on API notes.
prop_causeNamingNeedsBothParts :: Property
prop_causeNamingNeedsBothParts =
  let identityA = FailureIdentity "A"
      identityB = FailureIdentity "B"
      accepted = Accepted (Core.canonical [])
      named = Failed (ErrorExplanation identityA OtherFailure True True)
      -- helper
      assessLeft explanation =
        encodingVerdict (Failed explanation :: Outcome Int Int) named
      -- helper
      assessRight explanation =
        encodingVerdict named (Failed explanation :: Outcome Int Int)
  in conjoin
    [ let refusal = ErrorExplanation identityB EdgeInputRefusal truth explains
          other = ErrorExplanation identityB OtherFailure truth explains
          successfulPair =
            if expected
              then EncodingVerdict EncodingParitySatisfied True Nothing []
              else EncodingVerdict EncodingParityDefect False Nothing []
          failedLeft =
            if expected
              then EncodingVerdict NoEncodingParityQuestion False
                     (Just (identityB, identityA)) []
              else EncodingVerdict NoEncodingParityQuestion False
                     Nothing [IntervalForm]
          failedRight =
            if expected
              then EncodingVerdict NoEncodingParityQuestion False
                     (Just (identityA, identityB)) []
              else EncodingVerdict NoEncodingParityQuestion False
                     Nothing [EdgeForm]
      in conjoin
        [ namesCause refusal === expected
        , edgeRefusalPermitted refusal === expected
        , encodingVerdict accepted (Failed refusal) === successfulPair
        , assessLeft other === failedLeft
        , assessRight other === failedRight
        ]
    | (truth, explains, expected) <-
        [(False, False, False), (False, True, False),
         (True, False, False), (True, True, True)]
    ]

-- RULINGS.md RG5, Scope points 1, 2 and 4.
-- Both cause tests pass; only the refusal-kind guard distinguishes the cases.
-- Removing that guard incorrectly excuses the other named failure.
prop_refusalKindIsRequired :: Property
prop_refusalKindIsRequired =
  let identity = FailureIdentity "named failure"
      other = ErrorExplanation identity OtherFailure True True
      refusal = ErrorExplanation identity EdgeInputRefusal True True
      accepted = Accepted (Core.canonical [])
  in conjoin
    [ edgeRefusalPermitted other === False
    , edgeRefusalPermitted refusal === True
    , encodingVerdict accepted (Failed other) ===
        EncodingVerdict EncodingParityDefect False Nothing []
    , encodingVerdict accepted (Failed refusal) ===
        EncodingVerdict EncodingParitySatisfied True Nothing []
    ]

-- OnCompletedPolicy.md A6, compound case; RULINGS.md RG23.
-- A6(a)'s meaning is the owner's reading; the lower bound is derived.
-- Enumerates every singleton completion time, allowing exactly q or p under
-- the respective parameter. In particular d and intermediate times fail.
prop_compoundRetainsBothReadings :: Property
prop_compoundRetainsBothReadings =
  let -- helper
      check d q p =
        let prefix = Progress.checkedPrefix [Start 0 7 d, Punctuation q]
            -- helper: A8(a), no extra generated punctuation.
            readings = (Progress.controlReadings (\_ -> False))
              { additionalFlushPunctuations = \_ extras -> null extras }
            -- helper
            permitted reading time =
              completionPermitted (UndeliveredPunctuation p reading) readings
                FlushOnCompletion prefix [time] Progress.pendingFixture [10]
        in conjoin
          [ flushLatest (UndeliveredPunctuation p LatestDeliveredSyncTime)
              prefix === Just q
          , flushLatest (UndeliveredPunctuation p LaterPunctuationTime)
              prefix === Just p
          , conjoin
              [ permitted LatestDeliveredSyncTime time === (time == q)
              | time <- [0 .. 32]
              ]
          , conjoin
              [ permitted LaterPunctuationTime time === (time == p)
              | time <- [0 .. 32]
              ]
          ]
  in conjoin
    [ check 2 4 5
    , forAll (choose (0, 8)) $ \d ->
        forAll (choose (d + 1, 12)) $ \q ->
          forAll (choose (q + 1, 20)) $ \p ->
            check d q p
    ]

-- OnCompletedPolicy.md A9; RULINGS.md RG23, Consequences.
-- Distinct provenance makes equal-time alternatives observably distinct here.
-- Below p, only the order guard rejects pending-first.
-- At equality both orders remain, so choosing either one fails this law.
prop_a9RetainsExactlyTheOrders :: Property
prop_a9RetainsExactlyTheOrders =
  let -- helper
      permit = flushPunctuationOrderPermitted Core.testDomain 5
      -- helper
      pendingFirst time = [PreviouslyUndelivered 5, CompletionGenerated time]
      -- helper
      completionFirst time = [CompletionGenerated time, PreviouslyUndelivered 5]
      closed = Progress.checkedPrefix [Start 0 7 2, Punctuation 5]
  in conjoin
    [ conjoin
        [ permit time (completionFirst time) === True
        , permit time (pendingFirst time) === False
        ]
      | time <- [2, 4]
    ] .&&. conjoin
    [ permit 5 (completionFirst 5) === True
    , permit 5 (pendingFirst 5) === True
    , (completionFirst 5 /= pendingFirst 5)
        === True
    , flushLatest NoUndeliveredPunctuation closed === Just 5
    ]

-- OnCompletedPolicy.md A9; _temporal-model.md M1, M16; RULINGS.md RG23.
-- Each range probe has the exact required occurrences in sorted order.
-- Missing, duplicate, changed-time and changed-provenance probes pass both
-- range checks and ordering: only the occurrence-preservation guard fails.
prop_a9GuardsAreIsolated :: Property
prop_a9GuardsAreIsolated =
  let -- helper
      permit = flushPunctuationOrderPermitted Core.testDomain
  in conjoin
    [ permit (-1) 0
        [PreviouslyUndelivered (-1), CompletionGenerated 0] === False
    , permit 33 0
        [CompletionGenerated 0, PreviouslyUndelivered 33] === False
    , permit 0 (-1)
        [CompletionGenerated (-1), PreviouslyUndelivered 0] === False
    , permit 0 33
        [PreviouslyUndelivered 0, CompletionGenerated 33] === False
    , permit 5 4 [CompletionGenerated 4, PreviouslyUndelivered 5] === True
    , conjoin
        [ permit 5 4 trace === False
        | trace <-
            [ []
            , [CompletionGenerated 4]
            , [PreviouslyUndelivered 5]
            , [CompletionGenerated 4, PreviouslyUndelivered 5,
               PreviouslyUndelivered 5]
            , [CompletionGenerated 4, PreviouslyUndelivered 6]
            , [CompletionGenerated 4, CompletionGenerated 5]
            ]
        ]
    , permit 5 5 [CompletionGenerated 5, CompletionGenerated 5] === False
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("RG5 both cause-naming tests", prop_causeNamingNeedsBothParts)
  , ("RG5 refusal kind", prop_refusalKindIsRequired)
  , ("A6 compound readings", prop_compoundRetainsBothReadings)
  , ("A9 permitted orders", prop_a9RetainsExactlyTheOrders)
  , ("A9 isolated guards", prop_a9GuardsAreIsolated)
  ]
