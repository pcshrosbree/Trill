module Trill.Formal.AggregateImpureMergerProps (properties) where

import Test.QuickCheck hiding (output)
import qualified Trill.Formal.Aggregate as A
import qualified Trill.Formal.AggregateProps as AP
import qualified Trill.Formal.Batch3Props as Shared
import Trill.Formal.Contracts (punctuationsPermitted)
import Trill.Formal.Encoding (Outcome(..))
import Trill.Formal.Model
import Trill.Formal.Types

-- helper
configured :: A.AggregateReadings Int (Maybe Integer) Integer
configured = AP.readings {A.aggregateOpen = \_ _ _ -> True}

-- helper
position :: A.Position (Maybe Integer) Integer ()
position = A.Position A.Window (const AP.yes) (Right . bagSize)

-- helper: constant ordinary results isolate form from snapshot values.
call :: A.AggregateCall (Maybe Integer) (Integer, Integer) Integer ()
call = A.Many (A.MorePositions position (A.LastPosition position))
  (\_ -> Right 7)

-- helper
input :: WellFormed Int (Maybe Integer)
input = AP.wf [Interval 0 (Just 1) 1 3]

-- helper
touching :: WellFormed Int (Maybe Integer)
touching = AP.wf [Interval 0 (Just 1) 1 3, Interval 0 (Just 2) 3 5]

-- helper
single :: WellFormed Int Integer
single = AP.wf [Interval 0 7 1 3]

-- helper
joined :: WellFormed Int Integer
joined = AP.wf [Interval 0 7 1 5]

-- helper
split :: WellFormed Int Integer
split = AP.wf [Interval 0 7 1 3, Interval 0 7 3 5]

-- helper
permits ::
  A.AggregateReadings Int (Maybe Integer) Integer ->
  A.AggregateCase -> WellFormed Int (Maybe Integer) ->
  WellFormed Int Integer -> Bool
permits readings selected source output =
  A.aggregatePermitted readings selected call source
    (A.AggregateReturned (Accepted output))

-- helper
controlsHold ::
  A.AggregateReadings Int (Maybe Integer) Integer ->
  WellFormed Int (Maybe Integer) -> WellFormed Int Integer -> Bool
controlsHold readings source output =
  punctuationsPermitted (domainOf source) (A.aggregateControls readings)
    [A.aggregateControlTimes (physicalItems source)]
    (A.aggregateControlTimes (physicalItems output))

-- helper: checks every other conjunct of the settled Accepted open branch.
onlyCutFails ::
  A.AggregateReadings Int (Maybe Integer) Integer ->
  WellFormed Int (Maybe Integer) -> WellFormed Int Integer -> Bool
onlyCutFails readings source output =
  not (A.aggregateCutForm (A.aggregateCuts readings) source output)
    && A.aggregateOpenShape source output
    && A.aggregatePhysical readings (filter isData (physicalItems output))
    && controlsHold readings source output

-- helper
edgesOnly :: [Item Int Integer] -> Bool
edgesOnly = all edge
  where
    -- helper
    edge (Start _ _ _) = True
    edge (End _ _ _ _) = True
    edge _ = False

-- Aggregate.md A1; Count.md A1.
-- Only A1's input-change cut fails: support is [1,5), without overlap.
prop_inputCutRefused :: Property
prop_inputCutRefused =
  conjoin
    [ onlyCutFails configured touching joined === AP.yes
    , permits configured A.OpenMergerBehavior touching joined === AP.no
    ]

-- Aggregate.md A1; Count.md A1.
-- Only A1's value-change cut fails: equal neighbours meet at 3.
prop_valueCutRefused :: Property
prop_valueCutRefused =
  let readings = configured {A.aggregateCuts = A.AggregateValueChanges}
  in conjoin
    [ onlyCutFails readings touching split === AP.yes
    , permits readings A.OpenMergerBehavior touching split === AP.no
    ]

-- Aggregate.md A2; Count.md A2; _temporal-model.md M4, M5.
-- The interval is well formed; only the selected edge-only A2 policy fails.
prop_physicalRefused :: Property
prop_physicalRefused =
  let readings = configured {A.aggregatePhysical = edgesOnly}
  in conjoin
    [ A.aggregateOpenShape input single === AP.yes
    , A.aggregateCutForm (A.aggregateCuts readings) input single === AP.yes
    , controlsHold readings input single === AP.yes
    , A.aggregatePhysical readings (physicalItems single) === AP.no
    , permits readings A.OpenMergerBehavior input single === AP.no
    ]

-- Aggregate.md A1, A3, A5, A6.
-- A5 already skips eventForm; the other cases retain the input cut.
prop_inputCutOtherCases :: Property
prop_inputCutOtherCases =
  conjoin
    [ permits configured A.SnapshotAggregate touching joined === AP.no
    , permits configured A.OpenEvaluationOrder touching joined === AP.no
    , permits configured A.OutsideAggregateRules touching joined === AP.yes
    ]

-- Aggregate.md A1, A3, A5, A6.
-- A5 already skips eventForm; the other cases retain the value cut.
prop_valueCutOtherCases :: Property
prop_valueCutOtherCases =
  let readings = configured {A.aggregateCuts = A.AggregateValueChanges}
  in conjoin
    [ permits readings A.SnapshotAggregate touching split === AP.no
    , permits readings A.OpenEvaluationOrder touching split === AP.no
    , permits readings A.OutsideAggregateRules touching split === AP.yes
    ]

-- Aggregate.md A2, A3, A5, A6.
-- Exact value, coverage, cut, domain and controls all hold.
prop_physicalOtherCases :: Property
prop_physicalOtherCases =
  let readings = configured {A.aggregatePhysical = edgesOnly}
  in conjoin
    [ permits readings selected input single === AP.no
    | selected <- [A.SnapshotAggregate, A.OpenEvaluationOrder,
                   A.OutsideAggregateRules]
    ]

-- _temporal-model.md M1, M12.
-- Only domain equality fails; every inspected time is concrete in both.
prop_domainGuard :: Property
prop_domainGuard =
  permits configured A.OpenMergerBehavior input
    (Shared.wfIn (TimeDomain 64) [Interval 0 7 1 3]) === AP.no

-- _temporal-model.md M6, M16, MA4.
-- Punctuation 3 is valid and ordered; only the selected empty policy fails.
prop_controlPolicyGuard :: Property
prop_controlPolicyGuard =
  permits configured A.OpenMergerBehavior input
    (AP.wf [Interval 0 7 1 3, Punctuation 3]) === AP.no

-- Aggregate.md Event form, first sentence.
-- Duplicate intervals have live input support and valid cuts and controls.
prop_countGuard :: Property
prop_countGuard =
  permits configured A.OpenMergerBehavior input
    (AP.wf [Interval 0 7 1 3, Interval 0 7 1 3]) === AP.no

-- Aggregate.md R4, R12, Event form, first sentence.
-- Each candidate has one output per key; only input support fails.
prop_liveGuard :: Property
prop_liveGuard =
  conjoin
    [ permits configured A.OpenMergerBehavior input
        (AP.wf [Interval 1 7 1 3]) === AP.no
    , permits configured A.OpenMergerBehavior input
        (AP.wf [Interval 0 7 5 7]) === AP.no
    ]

-- Aggregate.md A3; RULINGS.md RG47.
-- All remaining shape checks allow omission; no coverage is required.
prop_missingCoverageAllowed :: Property
prop_missingCoverageAllowed =
  permits configured A.OpenMergerBehavior input (AP.wf []) === AP.yes

-- Aggregate.md A3.
-- The original open-reading precondition still rejects a valid output.
prop_openPrecondition :: Property
prop_openPrecondition =
  permits configured {A.aggregateOpen = \_ _ _ -> False}
    A.OpenMergerBehavior input single === AP.no

-- Aggregate.md G1, A1, A3.
-- One maps to SnapshotAggregate, so its input-cut restriction is retained.
prop_oneStillSnapshot :: Property
prop_oneStillSnapshot =
  let one :: A.AggregateCall (Maybe Integer) Integer Integer ()
      one = A.One (A.Position A.Window (const AP.yes) (\_ -> Right 7))
  in A.aggregatePermitted configured A.OpenMergerBehavior one touching
       (A.AggregateReturned (Accepted joined)) === AP.no

-- Aggregate.md A3; RULINGS.md RG47.
-- Interval input and OrdinaryLambdas bypass the earlier refusal/lambda arms.
-- With SelectedOpenCase OpenMergerBehavior, the second open precondition is
-- true. Both settled error arms return True. Hence the verdict is precisely
-- the supplied aggregateOpen result; no copy of the Accepted arm is needed.
prop_errorArms :: Bool -> Property
prop_errorArms allow =
  let readings = configured
        { A.aggregateOpen = \issue _ _ ->
            issue == A.SelectedOpenCase A.OpenMergerBehavior && allow
        , A.aggregatePhysical = const AP.no
        , A.aggregateControls = \_ _ -> False
        }
      observations =
        [ A.AggregateReturned (Failed AP.other)
        , A.AggregateInterrupted [] AP.other
        , A.AggregateInterrupted [End 9 99 1 3] AP.other
        ]
  in conjoin
    [ A.aggregatePermitted readings A.OpenMergerBehavior call input
        observation === allow
    | observation <- observations
    ]

-- helper
properties :: [(String, Property)]
properties =
  [ ("AggregateImpure.inputCutRefused", prop_inputCutRefused)
  , ("AggregateImpure.valueCutRefused", prop_valueCutRefused)
  , ("AggregateImpure.physicalRefused", prop_physicalRefused)
  , ("AggregateImpure.inputCutOtherCases", prop_inputCutOtherCases)
  , ("AggregateImpure.valueCutOtherCases", prop_valueCutOtherCases)
  , ("AggregateImpure.physicalOtherCases", prop_physicalOtherCases)
  , ("AggregateImpure.domainGuard", prop_domainGuard)
  , ("AggregateImpure.controlPolicyGuard", prop_controlPolicyGuard)
  , ("AggregateImpure.countGuard", prop_countGuard)
  , ("AggregateImpure.liveGuard", prop_liveGuard)
  , ("AggregateImpure.missingCoverageAllowed", prop_missingCoverageAllowed)
  , ("AggregateImpure.openPrecondition", prop_openPrecondition)
  , ("AggregateImpure.oneStillSnapshot", prop_oneStillSnapshot)
  , ("AggregateImpure.errorArms", property prop_errorArms)
  ]
