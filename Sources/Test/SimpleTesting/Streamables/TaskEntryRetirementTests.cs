using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // An OwnedThreads task entry whose callback throws (#195): the observer gets OnError and then no other call, and the
    // scheduler no longer holds the entry. Each case runs in SchedulerErrorChild's child process.
    [TestClass]
    public class TaskEntryRetirementTests
    {
        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void FaultedEntryLeavesTheTable()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("calls: OnCompleted, OnError; in the table: False"),
                SchedulerErrorChild.Start("Row", "RetireTable"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void FaultedEntryDropsItsDelegates()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("calls: OnCompleted, OnError; delegates left: 0; onError holds the observer: False"),
                SchedulerErrorChild.Start("Row", "RetireDelegates"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void LateDataIsFreedNotDelivered()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("calls: OnCompleted, OnError; late batch handed out again: 1"),
                SchedulerErrorChild.Start("Row", "RetireLateData"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void LateFlushIsSkipped()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("calls: OnCompleted, OnError; exceptions on the scheduler thread after OnError: none"),
                SchedulerErrorChild.Start("Row", "RetireLateFlush"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void LaterBatchGetsNoSecondOnError()
            => Assert.AreEqual(SchedulerErrorChild.Expect("calls: OnNext, OnError"), SchedulerErrorChild.Start("Row", "RetireSecondError"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void CompletionAfterOnErrorIsSkipped()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("calls: OnNext, OnError; exceptions on the scheduler thread after OnError: none"),
                SchedulerErrorChild.Start("Row", "RetireCompletedAfterError"));

        // A control for the exception check in LateFlushIsSkipped and CompletionAfterOnErrorIsSkipped: an exception that
        // the observer's OnError throws and catches is not counted.
        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void UnrelatedExceptionIsNotCounted()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("calls: OnCompleted, OnError; exceptions on the scheduler thread after OnError: none"),
                SchedulerErrorChild.Start("Row", "RetireUnrelated"));
    }

    internal static class TaskEntryRetirementChild
    {
        public const string Prefix = "Retire";

        // One observer on a one-thread scheduler. Its OnCompleted throws, or in RetireSecondError and
        // RetireCompletedAfterError its OnNext does; then the case's later message, if any. Says what the observer got and
        // what the case checks once the entry is idle.
        public static string Run(string name)
        {
            var scheduler = new OwnedThreadsScheduler(1);
            var dataThrows = name == "RetireSecondError" || name == "RetireCompletedAfterError";
            var observer = new RecordingObserver(dataThrows, name == "RetireUnrelated");
            var wrapper = (WrapperStreamObserver<Empty, int>)scheduler.RegisterStreamObserver(observer);
            var entry = scheduler.taskTable[observer.ClassId];
            var pool = MemoryManager.GetMemoryPool<Empty, int>(false);
            var exceptions = new List<string>();

            // Counts first-chance exceptions on the marked worker thread, from the marker set inside OnError until the
            // result is read, whose reported frame 0 is in TaskEntry or ScheduledUnit. A filter, not an exact detector:
            // an exception raised in a delegate or in Free is not counted, and inlining can move the reported frame.
            AppDomain.CurrentDomain.FirstChanceException += (sender, e) =>
            {
                if (!ReferenceEquals(Thread.CurrentThread, observer.ErrorThread)) return;
                var thrower = new StackTrace(e.Exception, false).GetFrame(0)?.GetMethod();
                if (thrower?.DeclaringType == typeof(TaskEntry) || thrower?.DeclaringType == typeof(ScheduledUnit))
                {
                    lock (exceptions) exceptions.Add(e.Exception.GetType().Name + " at " + thrower.DeclaringType.Name + "." + thrower.Name);
                }
            };
            StreamMessage<Empty, int> late = null;
            if (dataThrows)
            {
                wrapper.OnNext(Batch(pool));
                if (name == "RetireSecondError") wrapper.OnNext(Batch(pool));
                else wrapper.OnCompleted();
            }
            else
            {
                wrapper.OnCompleted();
                if (name == "RetireLateData") wrapper.OnNext(late = Batch(pool));
                if (name == "RetireLateFlush") wrapper.OnFlush();
            }

            if (!SchedulerErrorChild.WaitIdle(scheduler, entry)) return "not idle within 60 s; calls: " + observer.Calls;
            var calls = "calls: " + observer.Calls;
            var result = name switch
            {
                "RetireTable" => calls + "; in the table: " + scheduler.taskTable.ContainsKey(observer.ClassId),
                "RetireDelegates" => calls + "; delegates left: " + DelegatesLeft(entry) + "; onError holds the observer: "
                    + ReferenceEquals(entry.onError?.Target, observer),
                "RetireLateData" => calls + "; late batch handed out again: " + HandedOut(pool, late),
                "RetireCompletedAfterError" or "RetireLateFlush" or "RetireUnrelated" => calls + "; exceptions on the scheduler thread after OnError: "
                    + (exceptions.Count == 0 ? "none" : string.Join(", ", exceptions)),
                "RetireSecondError" => calls,
                _ => throw new ArgumentException(name),
            };
            scheduler.Stop();
            return result;
        }

        private static StreamMessage<Empty, int> Batch(Microsoft.StreamProcessing.Internal.Collections.MemoryPool<Empty, int> pool)
        {
            pool.Get(out StreamMessage<Empty, int> batch);
            batch.Allocate();
            return batch;
        }

        private static int DelegatesLeft(TaskEntry entry)
        {
            var onCompleted = typeof(TaskEntry).GetField("onCompleted", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(entry);
            int left = 0;
            foreach (var d in new object[] { entry.onNext, onCompleted, entry.onFlush, entry.onError })
            {
                if (d != null) left++;
            }

            return left;
        }

        // Takes 16 batches from the pool and counts the times it hands out BATCH; gives each one back once.
        private static int HandedOut(Microsoft.StreamProcessing.Internal.Collections.MemoryPool<Empty, int> pool, StreamMessage<Empty, int> batch)
        {
            var taken = new List<StreamMessage<Empty, int>>();
            int count = 0;
            for (int i = 0; i < 16; i++)
            {
                pool.Get(out StreamMessage<Empty, int> next);
                if (ReferenceEquals(next, batch)) count++;
                if (!taken.Exists(b => ReferenceEquals(b, next))) taken.Add(next);
            }

            foreach (var b in taken) b.Return();
            return count;
        }
    }

    internal sealed class RecordingObserver : IStreamObserver<Empty, int>
    {
        private readonly bool dataThrows;
        private readonly bool unrelated;
        private readonly List<string> calls = new List<string>();
        private volatile Thread errorThread;

        public RecordingObserver(bool dataThrows, bool unrelated)
        {
            this.dataThrows = dataThrows;
            this.unrelated = unrelated;
        }

        public string Calls
        {
            get
            {
                lock (this.calls) return string.Join(", ", this.calls);
            }
        }

        // The thread that called OnError, set inside OnError after the call is recorded: the marker for the exception check.
        public Thread ErrorThread => this.errorThread;

        public Guid ClassId { get; } = Guid.NewGuid();

        public int CurrentlyBufferedOutputCount => 0;

        public int CurrentlyBufferedInputCount => 0;

        public void OnNext(StreamMessage<Empty, int> batch)
        {
            this.Add("OnNext");
            batch.Free();
            if (this.dataThrows) throw new InvalidOperationException("data throws");
        }

        public void OnCompleted()
        {
            this.Add("OnCompleted");
            if (!this.dataThrows) throw new InvalidOperationException("completed throws");
        }

        public void OnError(Exception error)
        {
            this.Add("OnError");
            this.errorThread = Thread.CurrentThread;
            if (this.unrelated)
            {
                try
                {
                    throw new InvalidOperationException("unrelated");
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        public void OnFlush() => this.Add("OnFlush");

        public void Checkpoint(System.IO.Stream stream)
        {
        }

        public void Restore(System.IO.Stream stream)
        {
        }

        public void Reset()
        {
        }

        public void ProduceQueryPlan(PlanNode previous)
        {
        }

        private void Add(string call)
        {
            lock (this.calls) this.calls.Add(call);
        }
    }
}
