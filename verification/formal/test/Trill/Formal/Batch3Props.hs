module Trill.Formal.Batch3Props where

import qualified Data.Map.Strict as Map
import Test.QuickCheck (Property, conjoin, (===))
import Trill.Formal.Encoding
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper
domain :: TimeDomain
domain = TimeDomain 32

-- helper: one snapshot-function reading for the assumed sbyte fixture range.
saturationChoice :: Map.Map Integer Integer -> Integer
saturationChoice rows =
  max (-128) (min 127 (sum [value * n | (value, n) <- Map.toList rows]))

-- helper
wfIn ::
  (Eq key, Eq value) =>
  TimeDomain -> [Item key value] -> WellFormed key value
wfIn selectedDomain items =
  case interpretations selectedDomain NoSuppliedComparer items of
    stream : _ -> stream
    [] -> error "Batch3Props: invalid fixture"

-- helper
wf :: (Eq key, Eq value) => [Item key value] -> WellFormed key value
wf = wfIn domain

-- Count.md R11, R13; Sum.md R11; Aggregate.md R8;
-- _temporal-model.md M1, M4-M6, M22, M32; RULINGS.md RG23.
-- Each operator instantiates this law with its own three functions.
productionLaws ::
  (Ord value, Num value) =>
  (TimeDomain -> RemainingOutput -> Time -> Item Int value -> Bool) ->
  (RemainingOutput -> Time ->
    WellFormed Int value -> WellFormed Int value -> Bool) ->
  (WellFormed Int value -> WellFormed Int value -> Bool) ->
  Property
productionLaws release production compatible =
  let complete = wf [Interval 0 1 1 3]
      started = wf [Start 0 1 1]
      finished = wf [Start 0 1 1, End 0 1 1 3]
      laterEnd = wf [Interval 0 1 1 4]
      mixedReference = wf [Interval 0 1 1 3, Interval 1 1 2 4]
      mixedStarts = wf [Start 0 1 1, Start 1 1 2]
      pending = RemainingOutput [1] (const no)
      empty = wf []
  in conjoin
    [ release domain noRemainingOutput 1 (Interval 0 1 1 3) === no
    , release domain noRemainingOutput 2 (Interval 0 1 1 3) === yes
    , release domain noRemainingOutput 2 (Interval 0 1 1 1) === no
    , release domain noRemainingOutput 1 (Start 0 1 1) === no
    , release domain noRemainingOutput 2 (Start 0 1 1) === yes
    , release domain noRemainingOutput 2 (End 0 1 1 3) === no
    , release domain noRemainingOutput 3 (End 0 1 1 3) === yes
    , release domain pending 3 (Punctuation 2) === no
    , production noRemainingOutput 2 complete started === yes
    , production noRemainingOutput 2 complete complete === yes
    , production noRemainingOutput 2 complete laterEnd === no
    , production noRemainingOutput 2 complete empty === no
    , production noRemainingOutput 4 complete started === no
    , production noRemainingOutput 4 complete finished === yes
    , production noRemainingOutput 2 mixedReference mixedStarts === no
    , production noRemainingOutput 2 complete
        (wfIn (TimeDomain 64) [Interval 0 1 1 3]) === no
    , production noRemainingOutput (-1) empty empty === no
    , production noRemainingOutput 33 empty empty === no
    , compatible complete empty === yes
    , compatible complete complete === yes
    , compatible complete finished === yes
    , compatible complete started === yes
    , compatible complete laterEnd === no
    , compatible complete (wf [Start 1 1 1]) === no
    , compatible complete (wf [Start 0 2 1]) === no
    , compatible complete (wf [Start 0 1 2]) === no
    , compatible complete (wf [Start 0 1 1, Punctuation 4]) === no
    , compatible complete (wf [Start 0 1 1, Punctuation 3]) === yes
    , compatible complete (wf [Start 0 1 1, Start 0 1 1]) === no
    , compatible complete
        (wf [Interval 0 1 1 3, Interval 0 1 1 3]) === no
    , compatible (wf [Interval 0 1 1 32]) (wf [Start 0 1 1]) === yes
    , compatible complete (wf [Interval 0 1 1 32]) === no
    , compatible mixedReference
        (wf [Interval 0 1 1 3, Start 1 1 2]) === yes
    ]

-- RULINGS.md RG23, Consequences.
-- Finite witness universes test the predicate, not its universal adapter.
-- Each exclusion has a fixture satisfying the other conjuncts.
remainingLaws ::
  (Ord value, Num value) =>
  (WellFormed Int value -> observation) ->
  ((((WellFormed Int (Maybe Integer), observation) -> Bool) -> Bool) ->
    Bool -> WellFormed Int (Maybe Integer) -> [Item Int value] ->
    RemainingOutput) ->
  Property
remainingLaws returned derive =
  let input = wf [Interval 0 (Just 1) 1 3]
      result = returned (wf [Interval 0 1 1 3])
      empty = wf []
      -- helper
      bound whole observation prefix delivered time allowControls =
        punctuationBound domain
          (derive (\predicate -> predicate (whole, observation))
            allowControls prefix delivered) time
      otherDomain = TimeDomain 64
      twoInputs = wf
        [Interval 0 (Just 1) 1 3, Interval 0 (Just 1) 4 6]
      twoOutputs = returned (wf [Interval 0 1 1 3, Interval 0 1 4 6])
  in conjoin
    [ bound input result empty [] 1 no === yes
    , bound input result empty [] 2 no === no
    , bound input result input [Interval 0 1 1 3] 32 no === yes
    , bound (wfIn otherDomain [Interval 0 (Just 1) 1 3])
        (returned (wfIn otherDomain [Interval 0 1 1 3]))
        empty [] 2 no === yes
    , bound input result (wf [Interval 0 (Just 2) 1 3]) [] 2 no === yes
    , bound input (returned (wf [Interval 0 99 1 3]))
        empty [] 2 no === yes
    , bound twoInputs twoOutputs empty [Punctuation 0] 5 no === yes
    , bound empty (returned (wf [Punctuation 1])) empty [] 2 yes === yes
    ]

-- RULINGS.md RG5: refusal requires edge input and both explanatory facts.
refusalLaws ::
  (WellFormed Int (Maybe Integer) -> ErrorExplanation -> Bool) -> Property
refusalLaws permits =
  let named = ErrorExplanation (FailureIdentity "edges") EdgeInputRefusal yes yes
      input = wf [Start 0 (Just 1) 1]
  in conjoin
    [ permits input named === yes
    , permits input named {messageTrueOfInput = no} === no
    , permits input named {messageExplainsLimitation = no} === no
    , permits input named {failureKind = OtherFailure} === no
    , permits (wf [Interval 0 (Just 1) 1 3]) named === no
    ]
