module Trill.Formal.ContractsProps where

import Test.QuickCheck
import Trill.Formal.Contracts
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Model
import Trill.Formal.Punctuation
import Trill.Formal.Types

-- helper: a unary identity snapshot query.
identitySnapshot :: [Bag (Int, Int)] -> Bag (Int, Int)
identitySnapshot [] = bag []
identitySnapshot (snapshot : _) = snapshot

-- helper: an example query for checking group separation.
countGroup :: [Bag Int] -> Bag Integer
countGroup snapshots = bag [sum (map bagSize snapshots)]

-- helper: a non-identity, snapshot-based projection fixture.
projectValues :: WellFormed Int Int -> WellFormed Int Int
projectValues stream =
  Core.canonical
    [ Event key (payload + 1) start end
    | Event key payload start end <- logicalEvents stream
    ]

-- _temporal-model.md M9, M24(b).
prop_snapshotIdentity :: Property
prop_snapshotIdentity =
  forAll Core.genEvents $ \events ->
    let input = Core.canonical events
        resultStream = Core.canonical (concatMap Core.chopEvent events)
    in property (snapshotLaw identitySnapshot [input] resultStream)

-- _temporal-model.md M9.
prop_snapshotLawChecksOutputEndpoints :: Property
prop_snapshotLawChecksOutputEndpoints =
  let input = Core.canonical [Event 0 7 1 8]
      wrong = Core.canonical [Event 0 7 1 4, Event 0 9 4 8]
  in property (not (snapshotLaw identitySnapshot [input] wrong))

-- _temporal-model.md M12-M14.
prop_groupsRemainSeparate :: Property
prop_groupsRemainSeparate =
  let input :: Bag (Int, Int)
      input = bag [(0, 7), (0, 7), (1, 7)]
      expected :: Bag (Int, Integer)
      expected = bag [(0, 2), (1, 1)]
  in conjoin
    [ perKey countGroup [input] === expected
    , perKey countGroup ([] :: [Bag (Int, Int)]) === bag []
    ]

-- _temporal-model.md M25, M26.
-- Compliant query, violating query, and false antecedent with unequal outputs.
prop_viewUpdateContracts :: Property
prop_viewUpdateContracts =
  forAll Core.genEvents $ \events ->
    let event = Event 0 7 1 5
        original = Core.canonical (event : events)
        chopped = Core.canonical (concatMap Core.chopEvent (event : events))
        different = Core.canonical (event : event : events)
        whole = Core.canonical [event]
        pieces = Core.canonical [Event 0 7 1 3, Event 0 7 3 5]
    in conjoin
      [ property (viewUpdateLawAt projectValues original chopped)
      , property (not (viewUpdateLawAt Core.selectStartTimes whole pieces))
      , property (not (snapshotEquivalent original different))
      , property (not (snapshotEquivalent
          (projectValues original) (projectValues different)))
      , property (viewUpdateLawAt projectValues original different)
      ]

-- _temporal-model.md M10, M26.
prop_operatorClassification :: Property
prop_operatorClassification =
  conjoin
    [ property
        (all ((== SnapshotBased) . semanticBasis)
          [Selection, Projection, Join, Union, Difference, Grouping, Aggregate])
    , property
        (all ((== EventBased) . semanticBasis)
          [LifetimeAlteration, Windowing, InsertDeleteSeparation, StartTimeSelection])
    ]

-- _temporal-model.md M27; RULINGS.md RG5, Scope points 1, 2, 4; RG8.
prop_encodingPermitsEquivalentFormsAndNamedRefusal :: Property
prop_encodingPermitsEquivalentFormsAndNamedRefusal =
  forAll Core.genEvents $ \events ->
    let reference = Accepted (Core.canonical events)
        chopped = Core.canonical (concatMap Core.chopEvent events)
        identity = FailureIdentity "fixture failure"
        refusal = ErrorExplanation identity EdgeInputRefusal True True
        unnamed = ErrorExplanation identity OtherFailure False False
        other = ErrorExplanation identity OtherFailure True True
        -- helper
        verdict = parityAssessment . encodingVerdict reference
    in conjoin
      [ property (encodingPairPermitted reference (Accepted chopped))
      , verdict (Failed refusal) === EncodingParitySatisfied
      , verdict (Failed unnamed) === EncodingParityDefect
      , verdict (Failed other) === EncodingParityDefect
      ]

-- RULINGS.md RG5, RG6.
prop_encodingRejectsMalformedOutput :: Property
prop_encodingRejectsMalformedOutput =
  let reference = Accepted (Core.canonical [])
      items :: [Item Int Int]
      items = [End 0 7 1 5]
      outcomes = observeOutput Core.testDomain NoSuppliedComparer items
  in conjoin
    [ map malformedOutputItems outcomes === [Just items]
    , property
        (all ((== EncodingParityDefect) . parityAssessment
          . encodingVerdict reference) outcomes)
    , property (all (not . encodingPairPermitted reference) outcomes)
    ]

-- RULINGS.md RG5.
prop_encodingRejectsChangedMultiplicity :: Property
prop_encodingRejectsChangedMultiplicity =
  forAll Core.genEvent $ \event ->
    let reference = Accepted (Core.canonical [event])
        duplicate = Core.canonical [event, event]
    in parityAssessment (encodingVerdict reference (Accepted duplicate))
         === EncodingParityDefect

-- _temporal-model.md M20.
-- Tests the frontier comparison, not permission for an output punctuation.
prop_binaryProgressConstrainsOnlySyncTime :: Property
prop_binaryProgressConstrainsOnlySyncTime =
  forAll (choose (0, 32)) $ \left ->
    forAll (choose (0, 32)) $ \right ->
      forAll (choose (0, 32)) $ \time ->
        binaryReleasePermitted Core.testDomain left right time
          === (time <= left && time <= right)

-- _temporal-model.md M20, M22(c).
prop_knownIntervalMayExtendBeyondFrontiers :: Property
prop_knownIntervalMayExtendBeyondFrontiers =
  let short :: Item Int Int
      short = Interval 0 7 1 2
      long :: Item Int Int
      long = Interval 0 7 1 20
      -- helper: the remaining-output reference is irrelevant for data.
      release = binaryItemReleasePermitted Core.testDomain noRemainingOutput
  in conjoin
    [ property (release 1 1 short)
    , property (release 1 1 long)
    , property (not (release 0 1 long))
    , property (not (release 1 0 long))
    ]

-- _temporal-model.md M17, M32.
prop_aggregateWaitsPastTimestamp :: Property
prop_aggregateWaitsPastTimestamp =
  forAll (choose (0, 31)) $ \time ->
    conjoin
      [ property (not (aggregateStartPermitted Core.testDomain time time))
      , property (aggregateStartPermitted Core.testDomain (time + 1) time)
      ]

-- _temporal-model.md M20, M22(a).
prop_preservingCompletenessIsStrict :: Property
prop_preservingCompletenessIsStrict =
  forAll (choose (0, 32)) $ \left ->
    forAll (choose (0, 32)) $ \right ->
      forAll (choose (0, 31)) $ \time ->
        completenessPromised Core.testDomain PreservesLifetimes [left, right] time
          === (time < min left right)

-- _temporal-model.md M21, M22(a).
prop_infinityCompletesEveryReading :: Property
prop_infinityCompletesEveryReading =
  forAll (choose (0, 31)) $ \time ->
    let neverBeforeCompletion = RewrittenCompletenessReading (\_ _ -> False)
        infinity = infinitySyncTime Core.testDomain
    in conjoin
      [ property
          (completenessPromised Core.testDomain neverBeforeCompletion
            [infinity, infinity] time)
      , property
          (not (completenessPromised Core.testDomain neverBeforeCompletion
            [infinity, 12] time))
      ]

-- _temporal-model.md M18, M30.
prop_flushTriggers :: Property
prop_flushTriggers =
  conjoin
    [ defaultUnpartitionedFlushPolicy === FlushOnPunctuation
    , property (flushRequired FlushOnPunctuation PunctuationObserved)
    , property (flushRequired FlushOnBatchBoundary BatchBoundaryObserved)
    , property (not (flushRequired FlushOnPunctuation BatchBoundaryObserved))
    , property (not (flushRequired FlushOnBatchBoundary PunctuationObserved))
    , property
        (all (not . flushRequired NoAutomaticFlush)
          [PunctuationObserved, BatchBoundaryObserved, OtherArrival])
    ]

-- _temporal-model.md M18, M19, M30.
prop_deliveryRetainsEveryUnforcedPrefix :: Property
prop_deliveryRetainsEveryUnforcedPrefix =
  forAll (arbitrary :: Gen [Int]) $ \available ->
    forAll (choose (0, length available)) $ \count ->
      let delivered = take count available
          tooLong = available ++ [0]
      in conjoin
        [ property
            (permittedDelivery NoAutomaticFlush PunctuationObserved
              available delivered)
        , permittedDelivery FlushOnPunctuation PunctuationObserved
            available delivered === (delivered == available)
        , property (not (permittedDelivery NoAutomaticFlush OtherArrival
            available tooLong))
        , conjoin
            [ property (not (permittedDelivery NoAutomaticFlush OtherArrival
                ([1, 2] :: [Int]) invalid))
            | invalid <- [[2], [2, 1], [1, 3]]
            ]
        ]

-- RULINGS.md RG13; _temporal-model.md M30.
prop_triggeringControlIsDelivered :: Property
prop_triggeringControlIsDelivered =
  forAll (arbitrary :: Gen [Int]) $ \before ->
    forAll (arbitrary :: Gen [Int]) $ \tailItems ->
      let control = 100
          after = 101 : tailItems
          throughControl = before ++ [control]
          whole = throughControl ++ after
      in conjoin
        [ property (permittedControlFlush before control after throughControl)
        , property (permittedControlFlush before control after
            (throughControl ++ take 1 after))
        , property (permittedControlFlush before control after whole)
        , property (not (permittedControlFlush before control after before))
        , property (not (permittedControlFlush before control after (whole ++ [0])))
        ]

-- _temporal-model.md M21, MC3; OnCompletedPolicy.md R2.
-- Removing F4's exception fails the exhaustive default table.
prop_completionPolicies :: Property
prop_completionPolicies =
  forAll (elements [Nothing, Just 0, Just 12, Just 32]) $ \latest ->
    conjoin
      [ map defaultCompletionPolicy [F1, F2, F3, F4, F5, F6]
          === [EndOfStream, EndOfStream, EndOfStream,
               NoneOnCompletion, EndOfStream, EndOfStream]
      , completionRequirement Core.testDomain EndOfStream latest
          === Just (CompleteAtInfinity (infinitySyncTime Core.testDomain))
      , completionRequirement Core.testDomain FlushOnCompletion latest
          === Just (FlushAvailable latest)
      , completionRequirement Core.testDomain NoneOnCompletion latest
          === Just ProduceNothingFurther
      ]

-- _temporal-model.md M31.
prop_nullRestrictionIsAnIngressContract :: Property
prop_nullRestrictionIsAnIngressContract =
  let nullItems :: [Item () (Maybe Int)]
      nullItems = [Interval () Nothing 1 2]
      nonNullItems :: [Item () (Maybe Int)]
      nonNullItems = [Interval () (Just 3) 1 2, Punctuation 3]
      onlyControl :: [Item () (Maybe Int)]
      onlyControl = [Punctuation 3]
  in conjoin
    [ property (not (documentedNullCheck nullItems))
    , property (documentedNullCheck nonNullItems)
    , property (documentedNullCheck onlyControl)
    , property (wellFormed Core.testDomain NoSuppliedComparer nullItems)
    ]

-- _temporal-model.md MA4; RULINGS.md RG23.
-- Tests the subsequence relation; delivery bounds are tested separately.
prop_outputPunctuationPolicyRemainsExplicit :: Property
prop_outputPunctuationPolicyRemainsExplicit =
  conjoin
    [ property
        (punctuationsPermitted Core.testDomain (\_ _ -> True) [[1, 4]] [])
    , property
        (punctuationsPermitted Core.testDomain (\_ _ -> True) [[1, 4]] [2, 3])
    , property
        (not (punctuationsPermitted Core.testDomain (\_ _ -> False)
          [[1, 4]] [2, 3]))
    , property
        (not (punctuationsPermitted Core.testDomain (\_ _ -> True)
          [[1, 4]] [3, 2]))
    ]

-- _temporal-model.md MA6, M3.
prop_reversedIntervalResponseRemainsExplicit :: Property
prop_reversedIntervalResponseRemainsExplicit =
  let item :: Item Int Int
      item = Interval 0 7 5 1
      empty :: Item Int Int
      empty = Interval 0 7 5 5
      normal :: Item Int Int
      normal = Interval 0 7 1 5
  in conjoin
    [ reversedIntervalResponsePermitted (\_ _ -> True) item True === Just True
    , reversedIntervalResponsePermitted (\_ _ -> False) item True === Just False
    , reversedIntervalResponsePermitted (\_ _ -> True) empty True === Nothing
    , reversedIntervalResponsePermitted (\_ _ -> True) normal True === Nothing
    , property (not (validItem Core.testDomain item))
    , property (not (validItem Core.testDomain empty))
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("M9 snapshot identity", prop_snapshotIdentity)
  , ("M9 output boundary coverage", prop_snapshotLawChecksOutputEndpoints)
  , ("M12-M14 per-key semantics", prop_groupsRemainSeparate)
  , ("M25 view-update contracts", prop_viewUpdateContracts)
  , ("M10/M26 operator classification", prop_operatorClassification)
  , ("RG5/RG8 equivalent forms and refusal",
      prop_encodingPermitsEquivalentFormsAndNamedRefusal)
  , ("RG6 malformed output", prop_encodingRejectsMalformedOutput)
  , ("RG5 changed multiplicity", prop_encodingRejectsChangedMultiplicity)
  , ("M20 binary progress", prop_binaryProgressConstrainsOnlySyncTime)
  , ("M20/M22 lifetime beyond frontier", prop_knownIntervalMayExtendBeyondFrontiers)
  , ("M32 aggregate delay", prop_aggregateWaitsPastTimestamp)
  , ("M22 strict completeness", prop_preservingCompletenessIsStrict)
  , ("M21/M22 completion at infinity", prop_infinityCompletesEveryReading)
  , ("M30 flush triggers", prop_flushTriggers)
  , ("M18/M30 permitted delivery", prop_deliveryRetainsEveryUnforcedPrefix)
  , ("RG13 triggering control", prop_triggeringControlIsDelivered)
  , ("M21/R2 completion policies", prop_completionPolicies)
  , ("M31 ingress null check", prop_nullRestrictionIsAnIngressContract)
  , ("MA4 punctuation parameter", prop_outputPunctuationPolicyRemainsExplicit)
  , ("MA6 reversed-interval parameter", prop_reversedIntervalResponseRemainsExplicit)
  ]
