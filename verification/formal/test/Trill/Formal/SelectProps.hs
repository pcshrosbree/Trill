module Trill.Formal.SelectProps where

import Test.QuickCheck hiding (output)
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Encoding
import Trill.Formal.Lambda (LambdaStatus(OrdinaryLambdas))
import Trill.Formal.Model
import Trill.Formal.Select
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
    [] -> error "SelectProps: invalid fixture"

-- helper
quiet :: SelectReadings Int Int Int ()
quiet = SelectReadings
  (const False) (const False) (\_ _ _ -> False) ForwardSelectPunctuations
  (const OrdinaryLambdas) (const False)

-- helper: tests below use this Boolean adapter only on interval inputs.
run ::
  (Int -> Int) -> WellFormed Int Int -> Outcome Int Int -> Bool
run selector input output =
  selectPermitted quiet (PayloadSelector (Right . selector)) input
    (map (Right . selector) (selectPayloads (physicalItems input)))
    (SelectReturned output) == Just True

-- helper
problem :: ErrorExplanation
problem = ErrorExplanation (FailureIdentity "selector fault")
  OtherFailure True True

-- Select.md R1-R5, R8, R12, R13 (S1); Event form; RULINGS.md RG1.
prop_rowsAndSnapshots :: Property
prop_rowsAndSnapshots =
  forAll Core.genEvents $ \events ->
    let input = wf domain (asIntervals events)
        selector payload = payload `mod` 2
        output = wf domain
          [ Interval key (selector payload) start end
          | Interval key payload start end <- physicalItems input
          ]
        answers = map (Right . selector) (selectPayloads (physicalItems input))
    in conjoin
      [ property (run selector input (Accepted output))
      , linqSelectPermitted quiet (PayloadSelector (Right . selector))
          input answers (SelectReturned (Accepted output)) === Just True
      , conjoin
          [ snapshotAt time output ===
              fmap (selectSnapshot selector) (snapshotAt time input)
          | time <- [0 .. 31]
          ]
      ]

-- Select.md R1-R4, R8, R12; Event form.
prop_collisionAndRowGuards :: Property
prop_collisionAndRowGuards =
  let input = wf domain [Interval 0 2 1 5, Interval 1 4 1 5]
      expected = [Interval 0 0 1 5, Interval 1 0 1 5]
      bad =
        [ []
        , [Interval 0 0 1 5]
        , expected ++ [Interval 0 0 1 5]
        , reverse expected
        , [Interval 2 0 1 5, Interval 1 0 1 5]
        , [Interval 0 1 1 5, Interval 1 0 1 5]
        , [Interval 0 0 1 6, Interval 1 0 1 5]
        , [Start 0 0 1, Interval 1 0 1 5, End 0 0 1 5]
        ]
      duplicates = wf domain [Interval 0 2 1 5, Interval 0 4 1 5]
      collision = wf domain [Interval 0 0 1 5, Interval 0 0 1 5]
  in conjoin
      [ property (run (const 0) input (Accepted (wf domain expected)))
      , property
          (all (not . run (const 0) input . Accepted . wf domain) bad)
      , property
          (not (run (const 0) input
            (Accepted (wf (TimeDomain 64) expected))))
      , property (run (const 0) duplicates (Accepted collision))
      , snapshotAt 2 collision === Just (bag [(0, 0), (0, 0)])
      ]

-- Select.md R1-R5, R12 (S1); owner's interval-input scope.
-- Nothing makes no claim about R10 or RG5. Removing the scope guard
-- changes these results to Just, even when the remaining checks reject.
prop_intervalScopeGuard :: Property
prop_intervalScopeGuard =
  let input = wf domain [Start 0 2 1, End 0 2 1 5]
      output = wf domain [Interval 0 9 1 5]
      openReadings = quiet { selectExceptional = \_ _ _ -> True }
      refusal = problem { failureKind = EdgeInputRefusal }
  in conjoin
      [ selectPermitted quiet (PayloadSelector (const (Right 9)))
          input [Right 9, Right 9] (SelectReturned (Accepted output))
          === Nothing
      , selectPermitted openReadings (PayloadSelector (const (Left ())))
          input [Left (), Left ()] (SelectInterrupted [] problem)
          === Nothing
      , selectPermitted quiet (PayloadSelector (const (Right 9)))
          input [Right 9, Right 9] (SelectReturned (Failed refusal))
          === Nothing
      ]

-- Select.md A2, A5.
-- Short answers isolate length; fabricated throws isolate pure agreement.
-- Reversed impure results match their proposed output, isolating A2 rejection.
prop_evaluationGuards :: Property
prop_evaluationGuards =
  let input = wf domain [Interval 0 2 1 5, Interval 0 2 1 5]
      impure = ImpureSelector (\_ _ -> True)
      constrained = ImpureSelector
        (\payloads answers ->
          payloads == [2, 2] && answers == [Right 10, Right 20])
      output = wf domain [Interval 0 10 1 5, Interval 0 20 1 5]
      reversedOutput = wf domain [Interval 0 20 1 5, Interval 0 10 1 5]
      emptyOutput = SelectReturned (Accepted (wf domain []))
      openReadings = quiet { selectExceptional = \_ _ _ -> True }
      stopped = SelectInterrupted [] problem
  in conjoin
      [ selectPermitted quiet impure input [Right 10, Right 20]
          (SelectReturned (Accepted output)) === Just True
      , selectPermitted quiet impure input [] emptyOutput === Just False
      , selectPermitted quiet constrained input [Right 10, Right 20]
          (SelectReturned (Accepted output)) === Just True
      , selectPermitted quiet constrained input [Right 20, Right 10]
          (SelectReturned (Accepted reversedOutput)) === Just False
      , selectPermitted openReadings
          (PayloadSelector (const (Right 7))) input
          [Left (), Left ()] stopped === Just False
      , selectPermitted openReadings
          (PayloadSelector (const (Left ()))) input
          [Left (), Left ()] stopped === Just True
      , selectPermitted quiet
          (PayloadSelector (const (Left ()))) input
          [Left (), Left ()] stopped === Just False
      ]

-- Select.md A5.
prop_nullParameters :: Property
prop_nullParameters =
  let input = wf domain [Interval 0 2 1 5]
      expression = PayloadSelector (const (Right 99 :: Either () Int))
      stopped = SelectInterrupted [Interval 0 99 1 5] problem
      nullInput = quiet
        { selectNullInput = (== 2)
        , selectExceptional = \_ _ _ -> True
        }
      nullResult = quiet
        { selectNullResult = (== 99)
        , selectExceptional = \_ _ _ -> True
        }
  in conjoin
      [ selectPermitted nullInput expression input [Right 99] stopped
          === Just True
      , selectPermitted nullResult expression input [Right 99] stopped
          === Just True
      , selectPermitted quiet expression input [Right 99] stopped
          === Just False
      , selectPermitted
          (nullResult { selectExceptional = \_ _ _ -> False })
          expression input [Right 99] stopped === Just False
      ]

-- Select.md A4.
prop_punctuationReadings :: Property
prop_punctuationReadings =
  let input = wf domain [Punctuation 1, Interval 0 2 1 5]
      expression = PayloadSelector (Right . (+ 1))
      output controls = SelectReturned
        (Accepted (wf domain (Interval 0 3 1 5 : controls)))
      other = quiet
        { selectPunctuations = OtherSelectPunctuations (\_ _ -> True) }
      check readings controls =
        selectPermitted readings expression input [Right 3] (output controls)
  in conjoin
      [ check quiet [Punctuation 1] === Just True
      , check quiet [] === Just False
      , check quiet [Punctuation 2] === Just False
      , check other [] === Just True
      , check other [Punctuation 2, Punctuation 2] === Just True
      , check
          (other
            { selectPunctuations = OtherSelectPunctuations (\_ _ -> False) })
          [Punctuation 2] === Just False
      ]

-- Select.md R1, R3, R12, A4; RULINGS.md RG23.
prop_punctuationBound :: Property
prop_punctuationBound =
  let prefix = wf domain [Interval (0 :: Int) True 1 5]
      exists predicate = predicate False || predicate True
      pending :: [Item Int Int]
      pending = [Interval 0 7 0 4]
      none :: [Item Int Int]
      none = []
      finished = wf domain [Punctuation 32] :: WellFormed Int Bool
  in conjoin
      [ property (selectPunctuationAt exists prefix none 1)
      , property (not (selectPunctuationAt exists prefix none 2))
      , property (not (selectPunctuationAt exists prefix pending 1))
      , property (selectPunctuationAt exists finished none 32)
      , property (not (selectPunctuationAt exists prefix none 33))
      ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("Select rows, snapshots and LINQ", prop_rowsAndSnapshots)
  , ("Select collisions and row guards", prop_collisionAndRowGuards)
  , ("Select interval-only scope", prop_intervalScopeGuard)
  , ("Select evaluation guards", prop_evaluationGuards)
  , ("Select null parameters", prop_nullParameters)
  , ("Select punctuation readings", prop_punctuationReadings)
  , ("Select punctuation bound", prop_punctuationBound)
  ]
