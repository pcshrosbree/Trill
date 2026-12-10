module Trill.Formal.Round21Props (properties) where

import qualified Data.Map.Strict as Map
import Test.QuickCheck (Property, conjoin, (===))
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Encoding
import Trill.Formal.Model
import Trill.Formal.Types

-- helper
yes :: Bool
yes = True

-- helper
no :: Bool
no = False

-- helper: total fixture values with a separately restricted declared domain.
position :: A.Position (Maybe Integer) Integer ()
position = A.Position A.Window (Map.member (Just 1)) (Right . bagSize)

-- helper
paired ::
  ((Integer, Integer) -> Either () Integer) ->
  A.AggregateCall (Maybe Integer) (Integer, Integer) Integer ()
paired = A.Many (A.MorePositions position (A.LastPosition position))

-- helper: each flag says whether the known snapshot's merger is exceptional.
-- Left alone establishes no reached query-text request under RG40.
mergers :: [((Integer, Integer) -> Either () Integer, Bool)]
mergers =
  [ (\(left, right) ->
        if left == 1 then Left () else Right (left + right), yes)
  , (\(left, right) ->
        if left == 1 then Right 0 else Right (left + right), yes)
  , (Right . uncurry (+), no)
  ]

-- helper: independent permissions for the two whole-observation readings.
configured :: Bool -> Bool -> A.AggregateReadings Int (Maybe Integer) Integer
configured allowOutside allowMerger = AP.readings
  { A.aggregateCuts = A.AggregateValueChanges
  , A.aggregateNullResult = (== 0)
  , A.aggregateOpen = \issue _ _ ->
      (allowOutside && issue == A.SelectedAggregateOutsideDomain)
        || (allowMerger && issue == A.ThrownOrNullMergerResult)
  }

-- helper: the same key is inside the domain at 1 and outside it at 3.
partlyKnownInput :: WellFormed Int (Maybe Integer)
partlyKnownInput = Shared.wf
  [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 3 5]

-- Aggregate.md R10, A3, R12; RULINGS.md RG5, RG40, Not decided.
-- R10 leaves the position values open only outside their declared domain.
-- R12 applies this to each key's snapshot separately: the outside snapshot
-- at 3 does not erase the known snapshot at 1 or its independent A3 issue.
-- With allowOutside=yes and allowMerger=no, both exceptional mergers reject
-- Failed AP.other. Filtering to wholly known keys removes key zero entirely
-- and admits that observation, so this law fails under that change alone.
-- Deleting the additional A3 requirement also admits those witnesses.
-- Interval input and AP.readings' OrdinaryLambdas exclude ruling overrides.
-- The ordinary merger controls that domain crossing alone adds no A3 demand.
prop_partlyKnownKey :: Property
prop_partlyKnownKey = conjoin
  [ A.aggregatePermitted (configured allowOutside allowMerger)
      A.SnapshotAggregate (paired merger) partlyKnownInput
      (A.AggregateReturned (Failed AP.other))
      === (allowOutside && (not needsMerger || allowMerger))
  | (merger, needsMerger) <- mergers
  , allowOutside <- [no, yes]
  , allowMerger <- [no, yes]
  ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [("Round21.partlyKnownKey", prop_partlyKnownKey)]
