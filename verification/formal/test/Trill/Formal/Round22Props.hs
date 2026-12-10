module Trill.Formal.Round22Props (properties) where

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

-- helper: total fixture values, with an independently declared domain.
position :: A.Position (Maybe Integer) Integer ()
position = A.Position A.Window (Map.member (Just 1)) (Right . bagSize)

-- helper
paired ::
  ((Integer, Integer) -> Either () Integer) ->
  A.AggregateCall (Maybe Integer) (Integer, Integer) Integer ()
paired = A.Many (A.MorePositions position (A.LastPosition position))

-- helper: independently allow R10 and A3 observations.
configured :: Bool -> Bool -> A.AggregateReadings Int (Maybe Integer) Integer
configured allowOutside allowMerger = AP.readings
  { A.aggregateCuts = A.AggregateValueChanges
  , A.aggregateNullResult = (== 0)
  , A.aggregateOpen = \issue _ _ ->
      (allowOutside && issue == A.SelectedAggregateOutsideDomain)
        || (allowMerger && issue == A.ThrownOrNullMergerResult)
  }

-- helper
permits ::
  A.AggregateReadings Int (Maybe Integer) Integer ->
  ((Integer, Integer) -> Either () Integer) ->
  WellFormed Int (Maybe Integer) -> [Event Int Integer] -> Bool
permits readings merger input events =
  A.aggregatePermitted readings A.SnapshotAggregate (paired merger) input
    (AP.returned events)

-- helper: every registered law includes both admission and rejection.
-- Replacing check's exactSnapshot with const exactKey alone admits each
-- negative witness: its single key is not exact over its whole history.
-- Deleting the snapshot check has the same distinguishing consequence.
comparisonLaw ::
  A.AggregateReadings Int (Maybe Integer) Integer ->
  ((Integer, Integer) -> Either () Integer) ->
  WellFormed Int (Maybe Integer) ->
  [Event Int Integer] -> [Event Int Integer] -> Property
comparisonLaw readings merger input correct incorrect = conjoin
  [ permits readings merger input correct === yes
  , permits readings merger input incorrect === no
  ]

-- helper: the owner's witness, known first and outside the domain second.
domainInput :: WellFormed Int (Maybe Integer)
domainInput = Shared.wf
  [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 3 5]

-- Aggregate.md R1, R2, R5, R10, R12; TopK.md R1.
-- Outside permission is allowed and merger permission refused.
-- The ordinary value at the known snapshot is 2, not 999.
prop_domainValues :: Property
prop_domainValues =
  comparisonLaw (configured yes no) (Right . uncurry (+)) domainInput
    [Event 0 2 1 3] [Event 0 999 1 3]

-- Aggregate.md R1, R2, R5, R10, R12, Event form.
-- At output endpoint 2 the input remains known and nonempty.
-- The early end meets the other shape, start and cut requirements.
prop_domainEarlyEnd :: Property
prop_domainEarlyEnd =
  comparisonLaw (configured yes no) (Right . uncurry (+)) domainInput
    [Event 0 2 1 3] [Event 0 2 1 2]

-- Aggregate.md R1, R2, R5, R10, R12; TopK.md R1.
-- Reversing the two snapshots does not waive the later known value or cover.
prop_domainOutsideFirst :: Property
prop_domainOutsideFirst =
  let input = Shared.wf
        [Interval 0 (Just 2) 1 3, Interval 0 (Just 1) 3 5]
  in conjoin
    [ comparisonLaw (configured yes no) (Right . uncurry (+)) input
        [Event 0 2 3 5] incorrect
    | incorrect <- [[Event 0 999 3 5], [Event 0 2 3 4]]
    ]

-- Aggregate.md R1, R2, R5, R7, R10, R12, Event form.
-- R7's per-key premise is absent here. Exact snapshot coverage alone rejects
-- the late start: the required output is already present at input time 1.
prop_domainLateStart :: Property
prop_domainLateStart =
  comparisonLaw (configured yes no) (Right . uncurry (+)) domainInput
    [Event 0 2 1 3] [Event 0 2 2 3]

-- helper: exceptional at count one, ordinary at count two.
-- A Left supplies no evidence of a requested exception under RG40.
mergers :: [(Integer, Integer) -> Either () Integer]
mergers =
  [ \(left, right) ->
      if left == 1 then Left () else Right (left + right)
  , \(left, right) ->
      if left == 1 then Right 0 else Right (left + right)
  ]

-- helper: every snapshot is in the declared domain.
-- Include both temporal orders and identify the ordinary snapshot's bounds.
mergerInputs :: [(WellFormed Int (Maybe Integer), Time, Time)]
mergerInputs =
  [ ( Shared.wf
        [ Interval 0 (Just 1) 1 3
        , Interval 0 (Just 1) 1 3
        , Interval 0 (Just 1) 3 5
        ]
    , 1, 3
    )
  , ( Shared.wf
        [ Interval 0 (Just 1) 1 3
        , Interval 0 (Just 1) 3 5
        , Interval 0 (Just 1) 3 5
        ]
    , 3, 5
    )
  ]

-- Aggregate.md R2, R5, R12, A3.
-- With only A3 permission, either exceptional merger leaves the ordinary
-- snapshot's value fixed at 4. Each temporal order rejects 999 there.
prop_mergerValues :: Property
prop_mergerValues = conjoin
  [ comparisonLaw (configured no yes) merger input
      [Event 0 4 start end] [Event 0 999 start end]
  | merger <- mergers
  , (input, start, end) <- mergerInputs
  ]

-- Aggregate.md R2, R5, R12, A3, Event form.
-- The ordinary snapshot requires full coverage despite the other snapshot's
-- thrown or null merger result. Its early end is an output change time.
prop_mergerEarlyEnd :: Property
prop_mergerEarlyEnd = conjoin
  [ comparisonLaw (configured no yes) merger input
      [Event 0 4 start end] [Event 0 4 start (end - 1)]
  | merger <- mergers
  , (input, start, end) <- mergerInputs
  ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round22.domainValues", prop_domainValues)
  , ("Round22.domainEarlyEnd", prop_domainEarlyEnd)
  , ("Round22.domainOutsideFirst", prop_domainOutsideFirst)
  , ("Round22.domainLateStart", prop_domainLateStart)
  , ("Round22.mergerValues", prop_mergerValues)
  , ("Round22.mergerEarlyEnd", prop_mergerEarlyEnd)
  ]
