module Trill.Formal.Punctuation where

import Trill.Formal.Types

-- RULINGS.md RG23, Consequences; _temporal-model.md M6, M17, M22.
-- Exact remaining output for ONE scope: an unpartitioned stream, or one
-- selected partition. There is no operation that gathers partitions.
-- pendingData contains all already-caused, still-undelivered data sync times.
-- futureDataAt t is true IFF some continuation consistent with ALL delivered
-- input progress can cause further output data in this scope at t.
-- References contain valid data sync times and exclude delivered output.
-- Each operator derives this reference from its definition and prefixes;
-- it is not a sampled continuation or an open reading of the bound.
data RemainingOutput = RemainingOutput
  { pendingData :: [Time]
  , futureDataAt :: Time -> Bool
  }

-- RULINGS.md RG23, Consequences: only the named partition contributes.
-- Every projection is derived using all inputs and their delivered progress.
-- The argument is a partition identifier, not a grouping key.
type PartitionedRemainingOutput partition = partition -> RemainingOutput

-- helper: reference for an operator known to have no remaining data
-- under any consistent continuation; not a default assumption.
noRemainingOutput :: RemainingOutput
noRemainingOutput = RemainingOutput [] (\_ -> False)

-- RULINGS.md RG23, Consequences: already-caused data counts in the bound.
pendingBelow :: RemainingOutput -> Time -> Bool
pendingBelow remaining time = any (< time) (pendingData remaining)

-- RULINGS.md RG23, Consequences: the bound on output punctuations.
-- No pending data, and no data possible under ANY consistent continuation,
-- may have sync time below T in this one scope. Data at T is permitted.
-- Enumeration is over the finite integer time domain, not continuations.
-- This is a necessary condition, not an MA4 choice, an ordering check on
-- delivered items, or a low-watermark rule.
punctuationBound :: TimeDomain -> RemainingOutput -> Time -> Bool
punctuationBound domain remaining time =
  endpointTime domain time
    && not (pendingBelow remaining time)
    && all (not . futureDataAt remaining) [minSyncTime .. time - 1]

-- RULINGS.md RG23, Consequences: a partition's punctuation has only its bound.
-- No WholeStream scope is admitted for a partitioned reference.
partitionPunctuationBound ::
  TimeDomain -> PartitionedRemainingOutput partition -> partition -> Time -> Bool
partitionPunctuationBound domain remaining partition =
  punctuationBound domain (remaining partition)
