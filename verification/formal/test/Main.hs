{-# OPTIONS_GHC -O0 #-}
-- compile time only; the law modules keep -O
module Main (main) where

import Control.Monad (unless)
import System.Exit (exitFailure)
import Test.QuickCheck
import qualified Trill.Formal.AggregateProps as Aggregate
import qualified Trill.Formal.AggregateImpureMergerProps as AggregateImpure
import qualified Trill.Formal.BoundaryProps as Boundary
import qualified Trill.Formal.ContractsProps as Contracts
import qualified Trill.Formal.CoreProps as Core
import qualified Trill.Formal.CountProps as Count
import qualified Trill.Formal.GroupApplyProps as GroupApply
import qualified Trill.Formal.GroupApplyRound4Props as GroupApplyRound4
import qualified Trill.Formal.GuardProps as Guards
import qualified Trill.Formal.JoinProps as Join
import qualified Trill.Formal.PinIProps as PinI
import qualified Trill.Formal.ProgressProps as Progress
import qualified Trill.Formal.PunctuationProps as Punctuation
import qualified Trill.Formal.RevisionProps as Revision
import qualified Trill.Formal.Round6Props as Round6
import qualified Trill.Formal.Round7Props as Round7
import qualified Trill.Formal.Round8Props as Round8
import qualified Trill.Formal.Round10Props as Round10
import qualified Trill.Formal.Round12Props as Round12
import qualified Trill.Formal.Round13Props as Round13
import qualified Trill.Formal.Round15Props as Round15
import qualified Trill.Formal.Round16Props as Round16
import qualified Trill.Formal.Round17Props as Round17
import qualified Trill.Formal.Round18Props as Round18
import qualified Trill.Formal.Round19Props as Round19
import qualified Trill.Formal.Round20Props as Round20
import qualified Trill.Formal.Round21Props as Round21
import qualified Trill.Formal.Round22Props as Round22
import qualified Trill.Formal.SelectProps as Select
import qualified Trill.Formal.SumNumericProps as SumNumeric
import qualified Trill.Formal.SumProps as Sum
import qualified Trill.Formal.TumblingWindowLifetimeProps as Tumbling
import qualified Trill.Formal.WhereProps as Where
import qualified Trill.Formal.WhereSelectLambdaProps as WhereSelectLambda

-- helper: run one registered law and retain its success status.
runProperty :: (String, Property) -> IO Bool
runProperty (name, law) = do
  putStrLn name
  result <- quickCheckWithResult stdArgs law
  pure (isSuccess result)

-- helper: run every settled and batch property.
main :: IO ()
main = do
  results <- mapM runProperty
    (Core.properties ++ Contracts.properties ++ Boundary.properties
      ++ Guards.properties ++ Progress.properties ++ Punctuation.properties
      ++ Revision.properties ++ PinI.properties
      ++ Where.properties ++ Select.properties ++ Tumbling.properties
      ++ Count.properties ++ Sum.properties ++ SumNumeric.properties
      ++ Aggregate.properties ++ AggregateImpure.properties
      ++ Round8.properties ++ Round10.properties
      ++ Round12.properties ++ Round13.properties ++ Round15.properties
      ++ Round16.properties ++ Round17.properties ++ Round18.properties
      ++ Round19.properties ++ Round20.properties ++ Round21.properties
      ++ Round22.properties ++ Join.properties ++ GroupApply.properties
      ++ GroupApplyRound4.properties ++ Round6.properties ++ Round7.properties
      ++ WhereSelectLambda.properties)
  unless (and results) exitFailure
