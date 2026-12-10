module Trill.Formal.Progress where

import Data.List (delete)
import Trill.Formal.Contracts
import Trill.Formal.Model
import Trill.Formal.Types

-- _temporal-model.md M6, M12, M17, M18, M32; RULINGS.md RG23.
-- The witness is the finite delivered prefix being observed.
-- An interval's future endpoint does not advance this frontier.
prefixFrontier :: WellFormed key payload -> Maybe Time
prefixFrontier =
  foldl (\_ item -> Just (syncTime item)) Nothing . physicalItems

-- _temporal-model.md M6, M21, MC3; OnCompletedPolicy.md R8, A3, A6.
-- The latest data sync time, not an interval endpoint.
-- Reading (a) of A6 uses prefixFrontier, which may be later than this.
dataFrontier :: WellFormed key payload -> Maybe Time
dataFrontier =
  foldl (\_ item -> Just (syncTime item)) Nothing
    . filter isData . physicalItems

-- _temporal-model.md M21, M22, M30, M32.
-- Independently established observable remaining-output references.
-- Neither includes output delivered before completion.
-- References must be established for the chosen completion reading.
data PendingOutput item = PendingOutput
  { availableNow :: [item]
  , remainingAtInfinity :: [item]
  }
  deriving (Eq, Show)

-- OnCompletedPolicy.md A3, R8.
-- The selected permitted set for completion with NO DATA, even if controls
-- have been delivered. Readings include null and (== [leastTime]).
-- The choice of least time is supplied, not inferred from a punctuation.
type EmptyFlushPunctuationPolicy = [Time] -> Bool

-- OnCompletedPolicy.md A8.
-- The selected permitted set for controls besides one required R8 occurrence.
-- Arguments: latest time, then the remaining completion punctuations.
-- Reading (a) is \_ extras -> null extras; reading (b) may admit another.
-- Timestamp bounds and delivered order are enforced independently.
type AdditionalFlushPunctuationPolicy = Time -> [Time] -> Bool

-- OnCompletedPolicy.md R4, A4.
-- Supply/provenance is independently established context, not inferred from
-- the timestamp alone. In the supplied case the relation retains A4.
-- With one supplied infinity punctuation already delivered, the readings
-- include \_ controls -> null controls and \t controls -> controls == [t].
-- For a still-pending supplied item, its own delivery must be established
-- separately; controls below contains only completion-generated items.
data InfinityPunctuationContext
  = NoSuppliedInfinity
  | SuppliedInfinityPunctuations (Time -> [Time] -> Bool)

-- OnCompletedPolicy.md A3, A4, A8.
-- No default selects among these open points.
data CompletionControlReadings = CompletionControlReadings
  { emptyFlushPunctuations :: EmptyFlushPunctuationPolicy
  , additionalFlushPunctuations :: AdditionalFlushPunctuationPolicy
  , infinityPunctuationContext :: InfinityPunctuationContext
  }

-- OnCompletedPolicy.md A6; RULINGS.md RG23, Ruling of 2026-12-03.
-- One parameter, two readings. Reading (a) is the owner's reading, not a
-- derivation: latest delivered sync time, d or compound-case q.
-- Reading (b) remains p, for the later supplied or generated punctuation.
data UndeliveredFlushReading
  = LatestDeliveredSyncTime
  | LaterPunctuationTime
  deriving (Eq, Ord, Show)

-- OnCompletedPolicy.md A6; RULINGS.md RG23, A6 consequence.
-- NoUndeliveredPunctuation explicitly says the prefix supplies the context.
-- Otherwise p is the latest relevant punctuation, still undelivered when
-- completion acts, later than the latest data sync time when data exists.
-- This context assumes all relevant data has reached the delivered prefix.
-- In A6's compound case the latest delivered punctuation is q < p.
data CompletionTiming
  = NoUndeliveredPunctuation
  | UndeliveredPunctuation Time UndeliveredFlushReading
  deriving (Eq, Ord, Show)

-- _temporal-model.md M1, M16, M21; OnCompletedPolicy.md A3, A6.
-- Check timestamp validity and, if data exists, the strict d < p premise.
-- With no data, the context remains admissible but A3 governs Flush.
completionTimingValid :: WellFormed key payload -> CompletionTiming -> Bool
completionTimingValid _ NoUndeliveredPunctuation = True
completionTimingValid prefix (UndeliveredPunctuation time _) =
  endpointTime (domainOf prefix) time
    && maybe True (< time) (dataFrontier prefix)

-- _temporal-model.md M21, MC3; OnCompletedPolicy.md R7, R8, A3, A6.
-- No data always selects A3, regardless of delivered or supplied controls.
-- Reading (a) is latest delivered sync time by the owner's reading.
-- In the admitted undelivered context p is latest, so reading (b) gives p.
-- The delivered-punctuation case remains closed at its delivered frontier.
flushLatest :: CompletionTiming -> WellFormed key payload -> Maybe Time
flushLatest timing prefix =
  case dataFrontier prefix of
    Nothing -> Nothing
    Just _ ->
      case timing of
        NoUndeliveredPunctuation -> prefixFrontier prefix
        UndeliveredPunctuation time reading ->
          case reading of
            LatestDeliveredSyncTime -> prefixFrontier prefix
            LaterPunctuationTime ->
              Just (maybe time (max time) (prefixFrontier prefix))

-- _temporal-model.md M21, MC3.
-- Timestamp-and-presence obligation; this helper does not fix exact count.
completionControlsAt :: Time -> [Time] -> Bool
completionControlsAt time controls =
  not (null controls) && all (== time) controls

-- OnCompletedPolicy.md R4, A4; _temporal-model.md M21.
-- R4 requires exactly one generated punctuation when none was supplied.
-- A4's supplied case retains its independently selected reading.
infinityControlsPermitted ::
  InfinityPunctuationContext -> Time -> [Time] -> Bool
infinityControlsPermitted context time controls =
  case context of
    NoSuppliedInfinity ->
      completionControlsAt time controls && length controls <= 1
    SuppliedInfinityPunctuations reading ->
      all (== time) controls && reading time controls

-- OnCompletedPolicy.md R7, R8, A8.
-- Remove exactly one required occurrence; the others remain subject to A8.
-- Equal timestamps make the choice of required occurrence immaterial.
flushControlsPermitted ::
  AdditionalFlushPunctuationPolicy -> Time -> [Time] -> Bool
flushControlsPermitted additional time controls =
  time `elem` controls
    && all (<= time) controls
    && additional time (delete time controls)

-- _temporal-model.md M21, M22, MC3; OnCompletedPolicy.md A3, A4, A8.
-- controls is completion's generated ingress-punctuation trace.
-- delivered is additional downstream output delivered on completion.
-- References include downstream controls selected under MA4.
-- Context, readings, and references are independently established inputs.
completionRequirementSatisfied ::
  Eq item =>
  CompletionControlReadings -> CompletionRequirement ->
  [Time] -> PendingOutput item -> [item] -> Bool
completionRequirementSatisfied readings requirement controls pending delivered =
  case requirement of
    CompleteAtInfinity time ->
      infinityControlsPermitted (infinityPunctuationContext readings) time controls
        && delivered == remainingAtInfinity pending
    FlushAvailable (Just time) ->
      flushControlsPermitted (additionalFlushPunctuations readings) time controls
        && delivered == availableNow pending
    FlushAvailable Nothing ->
      emptyFlushPunctuations readings controls
        && delivered == availableNow pending
    ProduceNothingFurther ->
      null controls && null delivered

-- _temporal-model.md M17, M21, M22, MC3; RULINGS.md RG23.
-- OnCompletedPolicy.md A3, A4, A6, A8: unpartitioned completion contract.
-- Relevant data is in the prefix; supplied-control provenance and delivery
-- are established separately, including the InfinityPunctuationContext.
-- A3 covers every no-data prefix. A6 governs only data-bearing prefixes.
-- The lower bound is DERIVED from RG23, independently of A6's chosen reading.
-- A9 is a separate permitted-order relation below; controls alone cannot
-- identify the position of a supplied or generated pending punctuation.
completionPermitted ::
  Eq item =>
  CompletionTiming -> CompletionControlReadings -> CompletionPolicy ->
  WellFormed key payload -> [Time] -> PendingOutput item -> [item] -> Bool
completionPermitted timing readings policy prefix controls pending delivered =
  completionTimingValid prefix timing
    && all (endpointTime (domainOf prefix)) controls
    && nondecreasing controls
    && maybe True (\frontier -> all (frontier <=) controls)
         (prefixFrontier prefix)
    && case completionRequirement (domainOf prefix) policy
              (prefixFrontier prefix) of
         -- _temporal-model.md M1, M6, M16, M21; RULINGS.md RG6.
         -- Unreachable: WellFormed supplies a valid domain; prefixFrontier
         -- is Nothing or a validated item's sync time, hence an endpoint.
         -- completionRequirement therefore returns Just for every policy.
         -- Checked by GuardProps.prop_wellFormedLookupsTotal.
         Nothing -> False
         Just requirement ->
           completionRequirementSatisfied readings (adjust requirement)
             controls pending delivered
  where
    -- OnCompletedPolicy.md R8, A3, A6; RULINGS.md RG23.
    adjust (FlushAvailable _) = FlushAvailable (flushLatest timing prefix)
    adjust requirement = requirement

-- OnCompletedPolicy.md A9, R8.
-- Provenance distinguishes the two occurrences even when their times agree.
-- PreviouslyUndelivered includes supplied and WallClock-generated punctuation.
data FlushPunctuation
  = PreviouslyUndelivered Time
  | CompletionGenerated Time
  deriving (Eq, Ord, Show)

-- OnCompletedPolicy.md A9; _temporal-model.md M16; RULINGS.md RG23.
flushPunctuationTime :: FlushPunctuation -> Time
flushPunctuationTime item =
  case item of
    PreviouslyUndelivered time -> time
    CompletionGenerated time -> time

-- OnCompletedPolicy.md A9; RULINGS.md RG23, Consequences.
-- Permitted-set relation for the projection onto the pending occurrence at p
-- and the required R8 occurrence at completionTime. A6 supplies that time.
-- Both occurrences are delivered as themselves; no equal-time order is chosen.
-- For completionTime < p only completion-first is permitted; at p both are.
-- Full-stream order, A8 extras and the premise that this A9 case arises remain
-- separate obligations. If p precedes R8, A6's closed case is assessed with
-- p in the delivered prefix. This relation selects no A6 reading.
flushPunctuationOrderPermitted ::
  TimeDomain -> Time -> Time -> [FlushPunctuation] -> Bool
flushPunctuationOrderPermitted domain pendingTime completionTime trace =
  endpointTime domain pendingTime
    && endpointTime domain completionTime
    && bag trace ==
         bag [PreviouslyUndelivered pendingTime, CompletionGenerated completionTime]
    && nondecreasing (map flushPunctuationTime trace)
