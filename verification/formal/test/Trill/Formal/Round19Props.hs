module Trill.Formal.Round19Props (properties) where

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

-- helper: a total result with an explicitly restricted snapshot domain.
position :: A.Position (Maybe Integer) Integer ()
position = A.Position A.Window (Map.member (Just 1)) (Right . bagSize)

-- helper
paired ::
  ((Integer, Integer) -> Either () Integer) ->
  A.AggregateCall (Maybe Integer) (Integer, Integer) Integer ()
paired = A.Many (A.MorePositions position (A.LastPosition position))

-- helper: exceptional at count one, ordinary at count two.
-- Left is fixture evidence of a merger failure, not of a query-text request
-- under RULINGS.md RG40. OrdinaryLambdas remains the supplied classification.
mergers :: [(Integer, Integer) -> Either () Integer]
mergers =
  [ \(left, right) ->
      if left == 1 then Left () else Right (left + right)
  , \(left, right) ->
      if left == 1 then Right 0 else Right (left + right)
  ]

-- helper: independent selections for R10 and A3.
configured :: Bool -> Bool -> A.AggregateReadings Int (Maybe Integer) Integer
configured allowOutside allowMerger = AP.readings
  { A.aggregateCuts = A.AggregateValueChanges
  , A.aggregateNullResult = (== 0)
  , A.aggregateOpen = \issue _ _ ->
      (allowOutside && issue == A.SelectedAggregateOutsideDomain)
        || (allowMerger && issue == A.ThrownOrNullMergerResult)
  }

-- helper: key zero is exceptional; key two is wholly known and ordinary.
inputFor :: Bool -> WellFormed Int (Maybe Integer)
inputFor mixed = Shared.wf
  ([ Interval 0 (Just 1) 1 5
   , Interval 2 (Just 1) 1 5
   , Interval 2 (Just 1) 1 5
   ] ++ [Interval 1 (Just 2) 1 5 | mixed])

-- helper
permits ::
  A.AggregateReadings Int (Maybe Integer) Integer ->
  ((Integer, Integer) -> Either () Integer) ->
  WellFormed Int (Maybe Integer) -> [Event Int Integer] -> Bool
permits readings merger input events =
  A.aggregatePermitted readings A.SnapshotAggregate (paired merger) input
    (AP.returned events)

-- Aggregate.md R1, R2, R7, R10, R12, A3.
-- Key zero is exceptional on [1,3) and ordinary on [3,5).
-- The ordinary snapshot has exact value and coverage. The exceptional
-- snapshot permits the late start at 2 because R7 remains per key.
-- Replacing any with all in exactKey alone establishes its start restriction
-- and rejects that start; both mergers otherwise satisfy every check.
prop_exceptionalHistory :: Property
prop_exceptionalHistory =
  let input = Shared.wf
        [ Interval 0 (Just 1) 1 3
        , Interval 1 (Just 2) 1 5
        , Interval 0 (Just 1) 3 5
        , Interval 0 (Just 1) 3 5
        ]
  in conjoin
    [ permits (configured yes yes) merger input
        [Event 0 99 2 3, Event 0 4 3 5] === yes
    | merger <- mergers
    ]

-- Aggregate.md R1, R2, R5, R12, A3, Event form.
-- There is no outside-domain key. A3 permits key zero's open output but
-- cannot waive key two's value, coverage or end. Restoring the old
-- issue /= SelectedAggregateOutsideDomain bypass admits each negative.
prop_exceptionalKnownKeyScope :: Property
prop_exceptionalKnownKeyScope = conjoin
  [ permits (configured no yes) merger (inputFor no) events === expected
  | merger <- mergers
  , (events, expected) <-
      [ ([Event 2 4 1 5], yes)
      , ([Event 0 99 1 3, Event 2 4 1 5], yes)
      , ([Event 2 99 1 5], no)
      , ([Event 2 4 1 3], no)
      , ([], no)
      ]
  ]

-- Aggregate.md R10, R12, A3.
-- Both applicable readings are required, including when the exceptional
-- key is omitted from output. Deleting the mixed-call A3 conjunct admits
-- allowOutside=yes, allowMerger=no. Requiring A3 without an exceptional
-- merger rejects the ordinary-merger positive control.
prop_independentOpenReadings :: Property
prop_independentOpenReadings = conjoin
  [ conjoin
      [ permits (configured allowOutside allowMerger) merger
          (inputFor yes) events === (allowOutside && allowMerger)
      | merger <- mergers
      , allowOutside <- [no, yes]
      , allowMerger <- [no, yes]
      , events <-
          [ [Event 2 4 1 5]
          , [Event 0 99 1 3, Event 2 4 1 5]
          ]
      ]
  , permits (configured yes no) (Right . uncurry (+)) (inputFor yes)
      [Event 0 2 1 5, Event 2 4 1 5] === yes
  , permits (configured no yes) (Right . uncurry (+)) (inputFor yes)
      [Event 0 2 1 5, Event 2 4 1 5] === no
  ]

-- Aggregate.md R7, R12, A1, A3.
-- A3 establishes no R7 premise for the exceptional key's permitted output.
-- Replacing exactKey with knownKey rejects the late-start positive.
-- Deleting the start check admits the redundant split of ordinary key two:
-- its snapshots are exact, and input-change cuts allow that split.
-- Both witnesses work with and without the outside-domain key.
prop_exceptionalStarts :: Property
prop_exceptionalStarts =
  let readings = (configured yes yes)
        {A.aggregateCuts = A.AggregateInputChanges}
  in conjoin
    [ conjoin
        [ permits readings merger (inputFor mixed)
            [Event 0 99 2 3, Event 2 4 1 5] === yes
        , permits readings merger (inputFor mixed)
            [Event 0 99 2 3, Event 2 4 1 2, Event 2 4 2 5] === no
        ]
    | merger <- mergers
    , mixed <- [no, yes]
    ]

-- helper: every new law is registered.
properties :: [(String, Property)]
properties =
  [ ("Round19.exceptionalHistory", prop_exceptionalHistory)
  , ("Round19.exceptionalKnownKeyScope", prop_exceptionalKnownKeyScope)
  , ("Round19.independentOpenReadings", prop_independentOpenReadings)
  , ("Round19.exceptionalStarts", prop_exceptionalStarts)
  ]
