module Trill.Formal.Round18Props (properties) where

import qualified Data.Map.Strict as Map
import Test.QuickCheck (Property, conjoin, (===))
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Model
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper: the domain and mixed input from the finding.
position :: A.Position (Maybe Integer) Integer ()
position = A.Position A.Window (Map.member (Just 1)) (Right . bagSize)

-- helper
zeroPosition :: A.Position (Maybe Integer) Integer ()
zeroPosition = A.Position A.Window (Map.member (Just 1)) (const (Right 0))

-- helper
paired ::
  ((Integer, Integer) -> Either () Integer) ->
  A.AggregateCall (Maybe Integer) (Integer, Integer) Integer ()
paired = A.Many (A.MorePositions position (A.LastPosition position))

-- helper: permit only the selected outside-domain reading.
configured :: A.AggregateReadings Int (Maybe Integer) Integer
configured = AP.readings
  { A.aggregateCuts = A.AggregateValueChanges
  , A.aggregateOpen = \issue _ _ ->
      issue == A.SelectedAggregateOutsideDomain
  }

-- helper
mixedInput :: WellFormed Int (Maybe Integer)
mixedInput = Shared.wf
  [Interval 0 (Just 1) 1 5, Interval 1 (Just 2) 1 5]

-- helper
permits ::
  A.AggregateCall (Maybe Integer) values Integer () ->
  WellFormed Int (Maybe Integer) -> [Event Int Integer] -> Bool
permits call input events =
  A.aggregatePermitted configured A.SnapshotAggregate call input
    (AP.returned events)

-- Aggregate.md R1, R5, R7, R10, R12, Event form; Count.md R6.
-- Every candidate meets the old start, cut, support and non-overlap checks.
-- Removing the mixed-call snapshot guard admits the early end and omission.
-- Ignoring output change times misses the early end at 3.
-- Extending exactness to the open key rejects the positive controls.
prop_knownCoverage :: Property
prop_knownCoverage = conjoin
  [ permits (A.One position) mixedInput events === expected
  | (events, expected) <-
      [ ([Event 0 1 1 5, Event 1 101 1 5], yes)
      , ([Event 0 1 1 3, Event 1 101 1 5], no)
      , ([Event 1 101 1 5], no)
      , ([Event 0 1 1 5], yes)
      , ([Event 0 1 1 5, Event 1 101 1 3], yes)
      ]
  ]

-- helper: full coverage with a wrong value isolates snapshot correctness;
-- omission separately checks presence, including a result equal to zero.
valueLaw ::
  A.AggregateCall (Maybe Integer) values Integer () -> Integer -> Property
valueLaw call value = conjoin
  [ permits call mixedInput
      [Event 0 value 1 5, Event 1 101 1 5] === yes
  , permits call mixedInput
      [Event 0 (value + 1) 1 5, Event 1 101 1 5] === no
  , permits call mixedInput [Event 1 101 1 5] === no
  ]

-- Aggregate.md R1-R3, R5, R10, R12.
-- R10 cannot waive a known key's value, merger result, or zero-valued output.
-- Deleting the snapshot comparison admits each wrong-value witness.
prop_knownValues :: Property
prop_knownValues = conjoin
  [ valueLaw (A.One position) 1
  , valueLaw (paired (\(left, right) -> Right (left + 10 * right))) 11
  , valueLaw (A.One zeroPosition) 0
  ]

-- Aggregate.md R1, R3, R7, R10, R12; _temporal-model.md M7, M8.
-- Ignoring input change times misses the changed count at 3.
-- The constant candidate otherwise satisfies all retained shape constraints.
prop_knownTransitions :: Property
prop_knownTransitions =
  let input = Shared.wf
        [ Interval 0 (Just 1) 1 5
        , Interval 1 (Just 2) 1 5
        , Interval 0 (Just 1) 3 5
        ]
  in conjoin
    [ permits (A.One position) input
        [Event 0 1 1 3, Event 0 2 3 5, Event 1 101 1 5] === yes
    , permits (A.One position) input
        [Event 0 1 1 5, Event 1 101 1 5] === no
    ]

-- Aggregate.md R7, R10, R12, A1; Count.md R6.
-- Both candidates have exactly correct known-key snapshots.
-- Input-change cuts allow the redundant split unless its start is checked.
-- Deleting startsWhenExact, or allowing another key's endpoint, admits it.
-- The positive control distinguishes reversing the endpoint key comparison.
prop_knownEndpointCuts :: Property
prop_knownEndpointCuts =
  let input = Shared.wf
        [Interval 0 (Just 1) 1 5, Interval 1 (Just 2) 3 5]
      -- helper
      permitted events =
        A.aggregatePermitted
          configured {A.aggregateCuts = A.AggregateInputChanges}
          A.SnapshotAggregate (A.One position) input (AP.returned events)
  in conjoin
    [ permitted [Event 0 1 1 5] === yes
    , permitted [Event 0 1 1 3, Event 0 1 3 5] === no
    ]

-- Aggregate.md R1, R2, R10, R12, A3.
-- The independent A3 reading is required even in a mixed-domain call.
-- With that reading admitted, deleting the exceptional-key exclusion rejects
-- the positive witnesses. Waiving checks for every key admits the negative
-- witnesses. With A3 refused, even the otherwise valid witnesses are refused.
prop_mergerExceptionScope :: Property
prop_mergerExceptionScope =
  let input = Shared.wf
        [ Interval 0 (Just 1) 1 5
        , Interval 1 (Just 2) 1 5
        , Interval 2 (Just 1) 1 5
        , Interval 2 (Just 1) 1 5
        ]
      mergers =
        [ \(left, right) ->
            if left == 1 then Left () else Right (left + right)
        , \(left, right) ->
            if left == 1 then Right 0 else Right (left + right)
        ]
      cases =
        [ ([Event 2 4 1 5], yes)
        , ([Event 0 99 1 3, Event 2 4 1 5], yes)
        , ([Event 2 4 1 3], no)
        , ([Event 2 99 1 5], no)
        ]
  in conjoin
    [ A.aggregatePermitted
        configured
          { A.aggregateNullResult = (== 0)
          , A.aggregateOpen = \issue _ _ ->
              issue == A.SelectedAggregateOutsideDomain
                || (allowMerger && issue == A.ThrownOrNullMergerResult)
          }
        A.SnapshotAggregate (paired merger) input (AP.returned events)
          === (allowMerger && expected)
    | merger <- mergers
    , allowMerger <- [no, yes]
    , (events, expected) <- cases
    ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round18.knownCoverage", prop_knownCoverage)
  , ("Round18.knownValues", prop_knownValues)
  , ("Round18.knownTransitions", prop_knownTransitions)
  , ("Round18.knownEndpointCuts", prop_knownEndpointCuts)
  , ("Round18.mergerExceptionScope", prop_mergerExceptionScope)
  ]
