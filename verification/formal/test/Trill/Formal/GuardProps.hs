module Trill.Formal.GuardProps where

import Data.Maybe (isJust, maybeToList)
import Test.QuickCheck
import Trill.Formal.Contracts
import qualified Trill.Formal.CoreProps as Core
import Trill.Formal.Model
import Trill.Formal.Progress
import Trill.Formal.Types

-- helper: empty witnesses with independently chosen valid domains.
emptyIn :: TimeDomain -> WellFormed Int Int
emptyIn domain =
  case logicalStream domain [] of
    Just stream -> stream
    Nothing -> error "GuardProps: invalid domain fixture"

-- _temporal-model.md M1, M6-M9, M16, M21; RULINGS.md RG6.
-- Quantifies over generated witnesses and checks constructor-returned probes
-- without filtering them through validDomain or validItem again.
-- Domain-0 empty probes isolate both constructors' validDomain checks.
-- Singleton out-of-range punctuation probes isolate interpretations'
-- all (validItem domain) guard: ordering and resolution both succeed.
-- Deleting that guard yields a witness whose completion lookup is Nothing.
-- Nonempty probes use several fixed domains and one generated domain.
prop_wellFormedLookupsTotal :: Property
prop_wellFormedLookupsTotal =
  forAll Core.genStream $ \left ->
    forAll Core.genStream $ \right ->
      forAll (choose (1, 48)) $ \infinity ->
        let -- helper: callers supply witnesses in one common domain.
            check :: [WellFormed Int Int] -> [Time] -> Property
            check streams extraTimes =
              conjoin
                [ conjoin
                    [ counterexample ("snapshot lookup at " ++ show at) $
                        isJust (snapshotAt at stream) === True
                    | stream <- streams
                    , at <- concatMap changeTimes streams ++ extraTimes
                    ]
                , conjoin
                    [ counterexample ("completion lookup for " ++ show policy) $
                        isJust (completionRequirement (domainOf stream) policy
                          (prefixFrontier stream)) === True
                    | stream <- streams
                    , policy <- [EndOfStream, FlushOnCompletion, NoneOnCompletion]
                    ]
                ]
            -- helper: both constructors, including rejected domain probes.
            emptyWitnesses :: [WellFormed Int Int]
            emptyWitnesses =
              concat
                [ interpretations domain NoSuppliedComparer []
                    ++ maybeToList (logicalStream domain [])
                | domain <-
                    [ TimeDomain 0, TimeDomain (-1), TimeDomain 1
                    , Core.testDomain, TimeDomain 33
                    , TimeDomain 9223372036854775808
                    ]
                ]
            -- helper: valid and invalid items offered to the public constructor.
            probes :: [(TimeDomain, [WellFormed Int Int])]
            probes =
              [ ( domain
                , concat
                    [ interpretations domain NoSuppliedComparer items
                    | items <-
                        [ [Punctuation (-1)], [Punctuation 0]
                        , [Punctuation bound], [Punctuation (bound + 1)]
                        , [Start 0 7 0, Punctuation bound]
                        ]
                    ]
                )
              | bound <- [1, 2, 32, 33, infinity]
              , let domain = TimeDomain bound
              ]
        in conjoin
          [ check [left, right] [minSyncTime .. maxSyncTime Core.testDomain]
          , conjoin [check [stream] [] | stream <- emptyWitnesses]
          , conjoin
              [ check streams [minSyncTime .. maxSyncTime domain]
              | (domain, streams) <- probes
              ]
          ]

-- _temporal-model.md M20.
-- Each negative case fails exactly one range conjunct; both <= tests pass.
prop_binaryRangeGuards :: Property
prop_binaryRangeGuards =
  conjoin
    [ binaryReleasePermitted Core.testDomain 32 32 0 === True
    , binaryReleasePermitted Core.testDomain 33 32 0 === False
    , binaryReleasePermitted Core.testDomain 32 33 0 === False
    , binaryReleasePermitted Core.testDomain 32 32 (-1) === False
    ]

-- _temporal-model.md M16, MA4.
prop_punctuationRangeGuards :: Property
prop_punctuationRangeGuards =
  conjoin
    [ punctuationsPermitted Core.testDomain (\_ _ -> True) [[0, 32]] [0, 32]
        === True
    , conjoin
        [ punctuationsPermitted Core.testDomain (\_ _ -> True) [[time]] []
            === False
        | time <- [-1, 33]
        ]
    , conjoin
        [ punctuationsPermitted Core.testDomain (\_ _ -> True) [] [time]
            === False
        | time <- [-1, 33]
        ]
    ]

-- _temporal-model.md M17, M32.
-- Each negative case satisfies the strict start < frontier test.
prop_aggregateRangeGuards :: Property
prop_aggregateRangeGuards =
  conjoin
    [ aggregateStartPermitted Core.testDomain 1 0 === True
    , aggregateStartPermitted Core.testDomain 33 0 === False
    , aggregateStartPermitted Core.testDomain 0 (-1) === False
    ]

-- _temporal-model.md M21, M22(a).
prop_completenessGuards :: Property
prop_completenessGuards =
  let permissive = RewrittenCompletenessReading (\_ _ -> True)
  in conjoin
    [ completenessPromised Core.testDomain PreservesLifetimes [] 0 === False
    , conjoin
        [ completenessPromised Core.testDomain permissive [frontier] 0 === False
        | frontier <- [-1, 33]
        ]
    , conjoin
        [ completenessPromised Core.testDomain PreservesLifetimes [32] time
            === False
        | time <- [-1, 32, 33]
        ]
    , completenessPromised Core.testDomain permissive [0] 0 === True
    , completenessPromised Core.testDomain PreservesLifetimes [32] 31 === True
    ]

-- _temporal-model.md MA7; RULINGS.md RG6.
-- Malformed prefix and decreasing new end are isolated separately.
prop_unmatchedEndPremiseGuards :: Property
prop_unmatchedEndPremiseGuards =
  let malformed :: [Item Int Int]
      malformed = [End 0 7 0 2]
      later :: [Item Int Int]
      later = [Start 0 7 4]
      orphan :: Item Int Int
      orphan = End 0 9 0 3
      -- helper
      permit prefix =
        unmatchedEndResponsePermitted Core.testDomain NoSuppliedComparer
          IgnoreUnmatchedEndReading prefix orphan (DroppedUnmatchedEnd prefix)
  in conjoin
    [ permit malformed === Nothing
    , permit later === Nothing
    , permit [] === Just True
    , validItem Core.testDomain orphan === True
    , orderedItems (malformed ++ [orphan]) === True
    , wellFormed Core.testDomain NoSuppliedComparer later === True
    , wellFormed Core.testDomain NoSuppliedComparer (later ++ [orphan])
        === False
    ]

-- _temporal-model.md M1, M9, M12, M23.
-- Empty witnesses have identical snapshots at their sole change time, 0.
prop_equalDomainGuards :: Property
prop_equalDomainGuards =
  let base = emptyIn (TimeDomain 32)
      other = emptyIn (TimeDomain 33)
      -- helper
      unary :: [Bag (Int, Int)] -> Bag (Int, Int)
      unary _ = bag []
      -- helper
      binary :: Bag (Int, Int) -> Bag (Int, Int) -> Bag (Int, Int)
      binary _ _ = bag []
  in conjoin
    [ snapshotEquivalent base other === False
    , snapshotEquivalent other base === False
    , snapshotEquivalent base base === True
    , snapshotLaw unary [other] base === False
    , snapshotLaw unary [base] base === True
    , snapshotLaw2 binary other base base === False
    , snapshotLaw2 binary base other base === False
    , snapshotLaw2 binary base base base === True
    ]

-- _temporal-model.md M1, M9, M12.
-- One equal domain and one unequal domain; all snapshot checks succeed.
prop_everyInputDomainMustAgree :: Property
prop_everyInputDomainMustAgree =
  let base = emptyIn (TimeDomain 32)
      other = emptyIn (TimeDomain 33)
      -- helper
      query :: [Bag (Int, Int)] -> Bag (Int, Int)
      query _ = bag []
  in conjoin
    [ snapshotLaw query [base, other] base === False
    , snapshotLaw query [other, base] base === False
    , snapshotLaw query [base, base] base === True
    ]

-- _temporal-model.md M1, M16, MA4.
-- Singleton inner histories isolate the outer quantifier.
prop_everyPunctuationHistoryMustBeValid :: Property
prop_everyPunctuationHistoryMustBeValid =
  conjoin
    [ punctuationsPermitted Core.testDomain (\_ _ -> True) histories [] === False
    | histories <- [[[0], [-1]], [[33], [0]]]
    ]

-- _temporal-model.md M1, M16, MA4.
-- One outer history isolates the inner quantifier.
prop_everyTimestampInHistoryMustBeValid :: Property
prop_everyTimestampInHistoryMustBeValid =
  conjoin
    [ punctuationsPermitted Core.testDomain (\_ _ -> True) [history] [] === False
    | history <- [[-1, 0], [0, 33]]
    ]

-- _temporal-model.md M1, M21, M22(a).
-- Mixed frontiers; nonempty, concrete time and permissive reading all pass.
prop_everyFrontierMustBeValid :: Property
prop_everyFrontierMustBeValid =
  let permissive = RewrittenCompletenessReading (\_ _ -> True)
  in conjoin
    [ completenessPromised Core.testDomain permissive frontiers 0 === False
    | frontiers <- [[0, -1], [33, 0]]
    ]

-- _temporal-model.md M31.
-- The control is allowed, the null data payload is forbidden.
prop_anyNullPayloadRejectsIngress :: Property
prop_anyNullPayloadRejectsIngress =
  let mixed :: [Item () (Maybe Int)]
      mixed = [Interval () Nothing 1 2, Punctuation 2]
  in conjoin
    [ documentedNullCheck mixed === False
    , documentedNullCheck (reverse mixed) === False
    , documentedNullCheck ([] :: [Item () (Maybe Int)]) === True
    ]

-- _temporal-model.md M1-M3; RULINGS.md RG6.
-- Each negative case isolates one validation.
prop_logicalStreamNeedsBothValidations :: Property
prop_logicalStreamNeedsBothValidations =
  let bad :: [Event Int Int]
      bad = [Event 0 7 2 1]
  in conjoin
    [ logicalStream Core.testDomain bad === Nothing
    , logicalStream (TimeDomain 0) ([] :: [Event Int Int]) === Nothing
    , property
        (case logicalStream Core.testDomain [Event (0 :: Int) (7 :: Int) 1 2] of
           Just _ -> True
           Nothing -> False)
    ]

-- _temporal-model.md M21, MC3; OnCompletedPolicy.md R7, A8.
-- Sorted, valid controls isolate the upper bound under Flush and
-- required equality under EndOfStream, with permissive parameter predicates.
prop_everyCompletionControlHasRequiredTime :: Property
prop_everyCompletionControlHasRequiredTime =
  let pending :: PendingOutput Int
      pending = PendingOutput [10] [10, 20]
      readings =
        CompletionControlReadings (\_ -> True) (\_ _ -> True) NoSuppliedInfinity
  in conjoin
    [ completionControlsAt 2 [2, 3] === False
    , completionRequirementSatisfied readings (FlushAvailable (Just 2))
        [2, 3] pending [10] === False
    , completionRequirementSatisfied readings (CompleteAtInfinity 32)
        [31, 32] pending [10, 20] === False
    , completionControlsAt 2 [2, 2] === True
    ]

-- helper: every property in this module is registered.
properties :: [(String, Property)]
properties =
  [ ("M1/M8/M9/M21/RG6 WellFormed lookup totality",
      prop_wellFormedLookupsTotal)
  , ("M20 binary range guards", prop_binaryRangeGuards)
  , ("MA4 punctuation range guards", prop_punctuationRangeGuards)
  , ("M32 aggregate range guards", prop_aggregateRangeGuards)
  , ("M22 completeness guards", prop_completenessGuards)
  , ("MA7 unmatched-end premise guards", prop_unmatchedEndPremiseGuards)
  , ("M9/M23 equal-domain guards", prop_equalDomainGuards)
  , ("Mutation 1: every input domain", prop_everyInputDomainMustAgree)
  , ("Mutation 4: every punctuation history", prop_everyPunctuationHistoryMustBeValid)
  , ("Mutation 5: every history timestamp", prop_everyTimestampInHistoryMustBeValid)
  , ("Mutation 6: every frontier", prop_everyFrontierMustBeValid)
  , ("Mutation 7: any null payload", prop_anyNullPayloadRejectsIngress)
  , ("Mutation 8: both logical validations", prop_logicalStreamNeedsBothValidations)
  , ("Mutation 9: every completion control",
      prop_everyCompletionControlHasRequiredTime)
  ]
