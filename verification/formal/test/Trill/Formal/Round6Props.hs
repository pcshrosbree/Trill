module Trill.Formal.Round6Props where

import Test.QuickCheck
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import qualified Trill.Formal.GroupApply as G
import qualified Trill.Formal.GroupApplyProps as GP
import qualified Trill.Formal.Join as J
import qualified Trill.Formal.JoinProps as JP
import Trill.Formal.Lambda
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper
refusal :: ErrorExplanation
refusal = ErrorExplanation (FailureIdentity "edge input")
  EdgeInputRefusal yes yes

-- GroupApply.md R6, R7, A4; RULINGS.md RG40.
-- Owner ruling 2026-12-08, round 6 rows H, I.
-- Independently exercise each selector-only fact under G2.
prop_keepGuards :: Property
prop_keepGuards =
  let source = [Interval () 2 1 4]
      arbitraryOutput = GP.returned [Interval () 99 10 12]
      nullSub = GP.settings {G.groupNullSub = const yes}
      impure = GP.settings {G.groupResultPure = no}
      nullResult = GP.settings {G.groupNullResult = const yes}
      permits readings flavor projection =
        GP.runIdentity readings flavor Right projection source
      sub = Shared.wf [Interval ((), [2 :: Int]) (2 :: Int) 1 4]
      expected = [G.GroupExact (Event () 2 1 4) G.GroupInterval]
      malformed = observeOutput Shared.domain NoSuppliedComparer
        [End () (99 :: Int) 1 4]
  in conjoin
    [ G.groupPieces nullSub G.GroupKeep sub === expected
    , permits nullSub G.ApplyForm G.GroupKeep (GP.returned source) === yes
    , permits nullSub G.ApplyForm G.GroupKeep (GP.returned []) === no
    , permits nullSub G.ApplyForm G.GroupKeep
        (GP.returned [Interval () 99 1 4]) === no
    , permits nullSub G.ApplyForm G.GroupKeep
        (G.GroupReturned (Failed GP.failure)) === no
    , permits GP.settings G.ApplyForm G.GroupKeep
        (G.GroupReturned (Failed GP.failure)) === no
    , permits impure G.ApplyForm G.GroupKeep arbitraryOutput === no
    , permits impure G.ApplyForm GP.project arbitraryOutput === yes
    , permits GP.settings G.ApplyForm GP.project arbitraryOutput === no
    , conjoin
        [ permits impure G.ApplyForm GP.project (G.GroupReturned candidate) === yes
        | candidate <- malformed ]
    , permits impure G.AggregateManyForm G.GroupKeep arbitraryOutput === no
    , permits nullResult G.AggregateManyForm G.GroupKeep arbitraryOutput === no
    , permits GP.settings G.AggregateManyForm G.GroupKeep
        (G.GroupReturned (Failed GP.failure)) === no
    , GP.runIdentity GP.settings {G.groupNullInput = const yes}
        G.ApplyForm Right G.GroupKeep source arbitraryOutput === yes
    ]

-- GroupApply.md R7, A1; owner ruling 2026-12-08 ~18:24, row G5b.
-- Round 6 row M, e8819f203e: keep the odd group's payload correct.
prop_keepCollision :: Property
prop_keepCollision =
  let readings = GP.settings
        {G.groupEquality = \a b -> a `mod` 2 == b `mod` 2}
      source = [Interval () 2 1 3, Interval () 3 1 5, Interval () 4 3 5]
      changed = [Interval () 999 1 3, Interval () 3 1 5, Interval () 998 3 5]
      permits = GP.runIdentity readings G.ApplyForm Right G.GroupKeep source
  in conjoin
    [ permits (GP.returned source) === yes
    , permits (GP.returned changed) === no
    ]

-- GroupApply.md R3, R4, R10; _temporal-model.md M1.
-- Round 6 row M, 6dda6f6262: all later output checks would pass.
prop_groupKnown :: Property
prop_groupKnown =
  let source = Shared.wf [Interval () (2 :: Int) 1 4]
      invented = Shared.wf [Interval ((), [9 :: Int]) (2 :: Int) 1 4]
      otherDomain = Shared.wfIn (TimeDomain 64)
        [Interval ((), [2 :: Int]) (2 :: Int) 1 4]
      ordinary = Shared.wf [Interval ((), [2 :: Int]) (2 :: Int) 1 4]
      permits sub =
        let candidate = G.SubReturned (Accepted sub)
        in G.groupPermitted (\predicate -> predicate candidate) GP.settings
             G.ApplyForm (Right :: Int -> Either () Int) G.GroupKeep
             (\_ observed -> observed == candidate) source
             (GP.returned [Interval () 2 1 4])
  in conjoin
    [ permits ordinary === yes
    , permits invented === no
    , permits otherDomain === no
    ]

-- GroupApply.md R3, R4; RULINGS.md RG6.
-- Round 6 row M, 49abe78cbb.
prop_malformedSub :: Property
prop_malformedSub =
  let candidates = map G.SubReturned
        (observeOutput Shared.domain NoSuppliedComparer
          [End ((), [2 :: Int]) (2 :: Int) 1 4])
      source = Shared.wf [Interval () (2 :: Int) 1 4]
  in conjoin
    [ G.groupPermitted (\predicate -> predicate candidate) GP.settings
        G.ApplyForm (Right :: Int -> Either () Int) G.GroupKeep
        (\_ observed -> observed == candidate) source (GP.returned []) === no
    | candidate <- candidates ]

-- Join.md A7; RULINGS.md RG6.
-- Round 6 row M, 5effef34b7.
prop_malformedJoin :: Property
prop_malformedJoin =
  let input = Shared.wf [Interval 0 1 1 4]
      throwing :: Int -> Int -> Either () Int
      throwing _ _ = Left ()
      candidates = observeOutput Shared.domain NoSuppliedComparer
        [End (0 :: Int) (9 :: Int) 1 4]
  in conjoin
    [ J.joinPermitted JP.settings JP.cross throwing input input
        (J.JoinReturned candidate) === no
    | candidate <- candidates ]

-- Join.md A7; GroupApply.md A4; RULINGS.md RG40, RG47.
-- Owner ruling 2026-12-08 ~18:24, term B; round 6 rows I, M.
prop_interruptions :: Property
prop_interruptions =
  let source = [Interval () 2 1 4]
      gThrow :: G.GroupProjection Int Int Int ()
      gThrow = G.GroupProject (\_ _ -> Left ())
      gPermits readings projection =
        GP.runIdentity readings G.ApplyForm Right projection source
      requestedG = GP.settings {G.groupLambdas = const RequestsException}
      gItems = [Interval () 99 1 4]
      jInput = Shared.wf [Interval 0 1 1 4]
      requestedJ = JP.settings {J.joinLambdas = \_ _ -> RequestsException}
      jPermits readings =
        J.joinPermitted readings JP.cross JP.merge jInput jInput
      jItems = [Interval 0 99 1 4]
  in conjoin
    [ gPermits GP.settings gThrow (G.GroupInterrupted [] GP.failure) === yes
    , gPermits GP.settings gThrow (G.GroupInterrupted gItems GP.failure) === no
    , gPermits GP.settings {G.groupPartial = const yes} gThrow
        (G.GroupInterrupted gItems GP.failure) === yes
    , gPermits requestedG GP.project
        (G.GroupInterrupted [] GP.failure) === yes
    , gPermits requestedG GP.project (G.GroupInterrupted [] refusal) === no
    , gPermits requestedG GP.project
        (G.GroupInterrupted gItems GP.failure) === no
    , gPermits requestedG {G.groupPartial = const yes} GP.project
        (G.GroupInterrupted gItems GP.failure) === yes
    , jPermits requestedJ (J.JoinInterrupted [] JP.failure) === yes
    , jPermits requestedJ (J.JoinInterrupted [] refusal) === no
    , jPermits requestedJ (J.JoinInterrupted jItems JP.failure) === no
    , jPermits requestedJ {J.joinPartial = const yes}
        (J.JoinInterrupted jItems JP.failure) === yes
    ]

-- RULINGS.md RG5: bare refusal requires actual edge input and its explanation.
-- Round 6 row M: unbounded starts prevent masking by the end-edge case.
prop_refusals :: Property
prop_refusals =
  let gPermits source =
        GP.runIdentity GP.settings G.ApplyForm Right G.GroupKeep source
      gStart = [Start () 2 1]
      jPermits left right =
        J.joinPermitted JP.settings JP.cross JP.merge
          (Shared.wf left) (Shared.wf right)
      jStart = [Start 0 1 1]
      gFailed = G.GroupReturned (Failed refusal)
      jFailed = J.JoinReturned (Failed refusal)
  in conjoin
    [ gPermits gStart gFailed === yes
    , gPermits gStart (G.GroupInterrupted [] refusal) === yes
    , gPermits gStart (G.GroupInterrupted [Start () 2 1] refusal) === no
    , gPermits gStart (G.GroupInterrupted [] GP.failure) === no
    , gPermits [Interval () 2 1 4] gFailed === no
    , gPermits [Punctuation 1] gFailed === no
    , jPermits jStart [] jFailed === yes
    , jPermits [] jStart jFailed === yes
    , jPermits jStart [] (J.JoinInterrupted [] refusal) === yes
    , jPermits jStart [] (J.JoinInterrupted [Start 0 1 1] refusal) === no
    , jPermits jStart [] (J.JoinInterrupted [] JP.failure) === no
    , jPermits [Interval 0 1 1 4] [] jFailed === no
    , jPermits [Punctuation 1] [] jFailed === no
    ]

-- Join.md Event form, R14; _temporal-model.md M32.
-- Round 6 rows J, M: classifications are checked through actual release.
prop_inputForms :: Property
prop_inputForms =
  let left = [Start 0 1 1]
      right = [Start 0 2 2]
      mixedLeft = left ++ [Interval 9 7 3 4]
      mixedRight = right ++ [Interval 9 8 3 4]
      release ls rs = J.joinRelease JP.settings JP.cross JP.merge
        (Shared.wf ls) (Shared.wf rs) noRemainingOutput 2 2 (Start 0 12 2)
  in conjoin
    [ release left right === yes
    , release (left ++ [Punctuation 2]) right === yes
    , release left (right ++ [Punctuation 2]) === yes
    , release mixedLeft right === no
    , release left mixedRight === no
    , release mixedLeft mixedRight === no
    ]

-- Join.md R14; _temporal-model.md M22, M30.
-- Round 6 rows J, M, 12da969ff8: every release in an empty prefix holds.
prop_emptyProduction :: Property
prop_emptyProduction =
  let empty = Shared.wf []
  in J.joinProduction JP.settings JP.cross JP.merge empty empty
       noRemainingOutput 0 0 empty empty === yes

-- RULINGS.md RG23, Consequences; Join.md A4.
-- Round 6 row M: each continuation requirement has an independent witness.
-- The existential ranges over the singleton continuation under examination.
prop_remaining :: Property
prop_remaining =
  let empty = Shared.wf []
      otherEmpty = Shared.wfIn (TimeDomain 64) []
      left = Shared.wf [Interval 0 1 1 4]
      right = Shared.wf [Interval 0 2 1 4]
      correct = JP.returned [Interval 0 12 1 4]
      wrong = JP.returned [Interval 0 99 1 4]
      badPrefix = Shared.wf [Punctuation 1]
      twiceLeft = Shared.wf [Interval 0 1 1 4, Interval 0 1 1 4]
      twice = JP.returned [Interval 0 12 1 4, Interval 0 12 1 4]
      check readings prefixLeft prefixRight delivered wholeLeft wholeRight observed time =
        futureDataAt
          (J.joinRemaining
            (\predicate -> predicate (wholeLeft, wholeRight, observed))
            readings JP.cross JP.merge prefixLeft prefixRight delivered) time
      permits = check JP.settings
      controls = JP.settings {J.joinControls = \_ _ -> True}
  in conjoin
    [ permits empty empty [] left right correct 1 === yes
    , permits empty empty [] left right correct 2 === no
    , permits otherEmpty empty [] left right correct 1 === no
    , permits empty otherEmpty [] left right correct 1 === no
    , permits badPrefix empty [] left right correct 1 === no
    , permits empty badPrefix [] left right correct 1 === no
    , permits empty empty [] left right wrong 1 === no
    , permits empty empty [Punctuation 0] twiceLeft right twice 1 === no
    , permits empty empty [Interval 0 12 1 4] left right correct 1 === no
    , check controls empty empty [] empty empty
        (JP.returned [Punctuation 1]) 1 === no
    ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Round6.keepGuards", prop_keepGuards)
  , ("Round6.keepCollision", prop_keepCollision)
  , ("Round6.groupKnown", prop_groupKnown)
  , ("Round6.malformedSub", prop_malformedSub)
  , ("Round6.malformedJoin", prop_malformedJoin)
  , ("Round6.interruptions", prop_interruptions)
  , ("Round6.refusals", prop_refusals)
  , ("Round6.inputForms", prop_inputForms)
  , ("Round6.emptyProduction", prop_emptyProduction)
  , ("Round6.remaining", prop_remaining)
  ]
