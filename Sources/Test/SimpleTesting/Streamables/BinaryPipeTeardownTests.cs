using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using System.Reflection;
using System.Threading;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // A binary pipe whose processing of a batch throws (#199): later calls give that exception, and each queued batch
    // goes back to its pool once, or not at all if the pipe may have passed it on; a Free that throws during clean-up
    // does not replace the first exception. Each test drives one behaviour, with a payload type of its own, so that its
    // pool holds only the batches it frees.
    [TestClass]
    public class BinaryPipeTeardownTests
    {
        // The other input's completion after the throw gives the same exception, not one for the state the throw left.
        [TestMethod, TestCategory("Gated")]
        public void CompletionAfterAThrowGivesThatException()
        {
            var observer = new TeardownObserver<CompletionPayload>();
            var pipe = Create(observer);
            var first = new TeardownException();
            pipe.ProcessLeft = b => throw first;
            Assert.AreSame(first, Thrown(() => pipe.Left.OnNext(Batch<CompletionPayload>())));

            pipe.Left.OnCompleted();
            var thrown = Thrown(() => pipe.Right.OnCompleted());
            Assert.AreSame(first, thrown, "got " + thrown);
            Assert.AreEqual(string.Empty, observer.Calls);
        }

        // A batch queued behind the one whose processing throws goes back to its pool once, at the throw.
        [TestMethod, TestCategory("Gated")]
        public void BatchQueuedBehindTheThrowGoesBackOnce()
        {
            var pipe = Create(new TeardownObserver<BehindPayload>());
            var queued = Batch<BehindPayload>();
            pipe.ProcessLeft = b =>
            {
                // Another thread's batch, queued while this one holds the pipe.
                var other = new Thread(() => pipe.Left.OnNext(queued));
                other.Start();
                other.Join();
                throw new TeardownException();
            };
            Thrown(() => pipe.Left.OnNext(Batch<BehindPayload>()));

            Assert.AreEqual("1", HandedOut(queued));
        }

        // A batch that arrives after the throw gets the first exception and goes back to its pool once.
        [TestMethod, TestCategory("Gated")]
        public void BatchAfterTheThrowGoesBackOnce()
        {
            var pipe = Create(new TeardownObserver<LatePayload>());
            var first = new TeardownException();
            pipe.ProcessLeft = b => throw first;
            Thrown(() => pipe.Left.OnNext(Batch<LatePayload>()));

            var late = Batch<LatePayload>();
            var thrown = Thrown(() => pipe.Left.OnNext(late));

            Assert.AreSame(first, thrown, "got " + thrown);
            Assert.AreEqual("1", HandedOut(late));
        }

        // OnCompleted processes a batch queued while another thread held the pipe. The pipe passes the batch on, and
        // the operator after it frees it and throws. OnCompleted's clean-up must not free it a second time.
        [TestMethod, TestCategory("Gated")]
        public void LeftBatchPassedOnIsNotFreedAgainOnCompletion() => Assert.AreEqual("1", PassedOnThenCompleted<LeftPayload>(true, false));

        [TestMethod, TestCategory("Gated")]
        public void RightBatchPassedOnIsNotFreedAgainOnCompletion() => Assert.AreEqual("1", PassedOnThenCompleted<RightPayload>(false, true));

        // As above, with a batch on each input, both in progress in ProcessBothBatches.
        [TestMethod, TestCategory("Gated")]
        public void BothBatchesPassedOnAreNotFreedAgainOnCompletion() => Assert.AreEqual("1, 1", PassedOnThenCompleted<BothPayload>(true, true));

        // A batch behind the throw whose Free throws: the first exception still comes out, and the batch after it still
        // goes back to its pool.
        [TestMethod, TestCategory("Gated")]
        public void FailedFreeAtTheThrowKeepsTheFirstException()
        {
            var pipe = Create(new TeardownObserver<CleanupPayload>());
            var failing = Failing<CleanupPayload>();
            var after = Batch<CleanupPayload>();
            var first = new TeardownException();
            pipe.ProcessLeft = b =>
            {
                var other = new Thread(() =>
                {
                    pipe.Left.OnNext(failing);
                    pipe.Left.OnNext(after);
                });
                other.Start();
                other.Join();
                throw first;
            };
            var thrown = Thrown(() => pipe.Left.OnNext(Batch<CleanupPayload>()));

            Assert.AreSame(first, thrown, "got " + thrown);
            Assert.AreEqual("1", HandedOut(after));
        }

        // When the completion check throws, a queued batch whose Free throws does not replace its exception.
        [TestMethod, TestCategory("Gated")]
        public void FailedFreeOnCompletionKeepsTheCompletionException()
        {
            var completion = new TeardownException();
            var thrown = WaitingBatchFailsToFreeOnCompletion<CompletionCleanupPayload>(() => throw completion);
            Assert.AreSame(completion, thrown, "got " + thrown);
        }

        // When the completion succeeds, a queued batch whose Free throws gives its own exception.
        [TestMethod, TestCategory("Gated")]
        public void FailedFreeAfterACleanCompletionIsThrown()
        {
            var thrown = WaitingBatchFailsToFreeOnCompletion<CleanCompletionPayload>(() => { });
            Assert.IsInstanceOfType(thrown, typeof(FreeException), "got " + thrown);
        }

        // A done batch whose Free throws: the next batch on its input was never processed, so it goes back to its pool.
        [TestMethod, TestCategory("Gated")]
        public void FailedFreeOfADoneLeftBatchKeepsTheNextBatch() => Assert.AreEqual("1", DoneBatchFailsToFree<DoneLeftPayload>(false));

        [TestMethod, TestCategory("Gated")]
        public void FailedFreeOfADoneRightBatchKeepsTheNextBatch() => Assert.AreEqual("1", DoneBatchFailsToFree<DoneRightPayload>(true));

        // A finished batch whose Free throws: that exception is recorded, and a later call that takes the lock throws the
        // same exception object again.
        [TestMethod, TestCategory("Gated")]
        public void FailedFreeOfADoneBatchIsThrownAgainLater()
        {
            var pipe = Create(new TeardownObserver<RethrowFreePayload>());
            pipe.ProcessLeft = b => { };
            var failure = Thrown(() => pipe.Left.OnNext(Failing<RethrowFreePayload>()));
            Assert.IsInstanceOfType(failure, typeof(FreeException), "got " + failure);

            var thrown = Thrown(() => pipe.Left.OnFlush());
            Assert.AreSame(failure, thrown, "got " + thrown);
        }

        // ProcessBothBatches finishes a batch on each input, and the left one's Free throws: the right one still goes
        // back to its pool once.
        [TestMethod, TestCategory("Gated")]
        public void FailedFreeOfADoneLeftBatchKeepsTheDoneRightBatch()
        {
            var pipe = Create(new TeardownObserver<BothDonePayload>());
            pipe.ProcessBoth = (l, r) => { };
            var right = Batch<BothDonePayload>();

            // Both batches are queued while another thread holds the pipe, so one call processes them together.
            var sync = typeof(BinaryPipe<Empty, BothDonePayload, BothDonePayload, BothDonePayload>)
                .GetField("sync", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(pipe);
            var held = new ManualResetEventSlim();
            var release = new ManualResetEventSlim();
            var holder = new Thread(() =>
            {
                lock (sync)
                {
                    held.Set();
                    release.Wait();
                }
            });
            holder.Start();
            held.Wait();
            pipe.Left.OnNext(Failing<BothDonePayload>());
            pipe.Right.OnNext(right);
            release.Set();
            holder.Join();

            Assert.IsInstanceOfType(Thrown(() => pipe.Left.OnFlush()), typeof(FreeException));
            Assert.AreEqual("1", HandedOut(right));
        }

        // A left batch waits for the right input, and its Free throws; both inputs complete, and BothInputsCompleted runs
        // CHECK. Returns what the second completion throws.
        private static Exception WaitingBatchFailsToFreeOnCompletion<T>(Action check)
        {
            var pipe = Create(new TeardownObserver<T>());
            pipe.ProcessLeft = b => { };
            pipe.LeftDone = false;
            pipe.Completing = check;
            pipe.Left.OnNext(Failing<T>());
            pipe.Left.OnCompleted();
            return Thrown(() => pipe.Right.OnCompleted());
        }

        // The first batch on one input is processed and done, and its Free throws; a second batch was queued behind it
        // meanwhile. Returns the times the pool hands out the second batch afterwards.
        private static string DoneBatchFailsToFree<T>(bool right)
        {
            var pipe = Create(new TeardownObserver<T>());
            var input = right ? pipe.Right : pipe.Left;
            var next = Batch<T>();
            Action<StreamMessage<Empty, T>> queueNext = b =>
            {
                var other = new Thread(() => input.OnNext(next));
                other.Start();
                other.Join();
            };
            if (right) pipe.ProcessRight = queueNext;
            else pipe.ProcessLeft = queueNext;
            Assert.IsInstanceOfType(Thrown(() => input.OnNext(Failing<T>())), typeof(FreeException));
            return HandedOut(next);
        }

        // Returns the times the pool hands out each queued batch afterwards.
        private static string PassedOnThenCompleted<T>(bool left, bool right)
        {
            var pipe = Create(new TeardownObserver<T>());
            var batches = new List<StreamMessage<Empty, T>>();
            var leftBatch = left ? Batch<T>() : null;
            var rightBatch = right ? Batch<T>() : null;
            pipe.ProcessLeft = pipe.ProcessRight = b =>
            {
                b.Free();
                throw new TeardownException();
            };
            pipe.ProcessBoth = (l, r) =>
            {
                l.Free();
                r.Free();
                throw new TeardownException();
            };

            var sync = typeof(BinaryPipe<Empty, T, T, T>).GetField("sync", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(pipe);
            var completedCount = typeof(BinaryPipe<Empty, T, T, T>).GetField("completedCount", BindingFlags.NonPublic | BindingFlags.Instance);
            var held = new ManualResetEventSlim();
            var release = new ManualResetEventSlim();
            var holder = new Thread(() =>
            {
                lock (sync)
                {
                    held.Set();
                    release.Wait();
                }
            });
            holder.Start();
            held.Wait();
            if (left)
            {
                pipe.Left.OnNext(leftBatch);
                batches.Add(leftBatch);
            }

            if (right)
            {
                pipe.Right.OnNext(rightBatch);
                batches.Add(rightBatch);
            }

            pipe.Left.OnCompleted();

            // The second completion finds the pipe held, so its first call returns, and it waits for the lock.
            var completer = new Thread(() => Thrown(() => pipe.Right.OnCompleted()));
            completer.Start();
            while (completer.IsAlive && ((int)completedCount.GetValue(pipe) < 2 || (completer.ThreadState & ThreadState.WaitSleepJoin) == 0))
            {
                Thread.Sleep(1);
            }

            bool waited = completer.IsAlive;
            release.Set();
            holder.Join();
            completer.Join();

            Assert.IsTrue(waited, "the second completion did not wait for the lock");
            return HandedOut(batches.ToArray());
        }

        private static TeardownPipe<T> Create<T>(TeardownObserver<T> observer)
            => new TeardownPipe<T>(Array.Empty<StreamEvent<T>>().ToObservable().ToStreamable(), observer);

        private static StreamMessage<Empty, T> Batch<T>()
        {
            MemoryManager.GetMemoryPool<Empty, T>(false).Get(out StreamMessage<Empty, T> batch);
            batch.Allocate();
            batch.Add(1, StreamEvent.InfinitySyncTime, Empty.Default, default);
            return batch;
        }

        // A batch of one row whose Free throws.
        private static StreamMessage<Empty, T> Failing<T>()
        {
            var batch = new FailingFreeMessage<T>(MemoryManager.GetMemoryPool<Empty, T>(false));
            batch.Allocate();
            batch.Add(1, StreamEvent.InfinitySyncTime, Empty.Default, default);
            return batch;
        }

        private static Exception Thrown(Action action)
        {
            try
            {
                action();
                return null;
            }
            catch (Exception e)
            {
                return e;
            }
        }

        // Takes 16 batches from the pool of T and gives the times it hands out each of BATCHES, then gives each batch
        // taken back once. T is one test's own type, and each test calls this once, at its end, so the pool holds only
        // what that test freed: at most two batches, each at most twice, well inside the 16 taken.
        private static string HandedOut<T>(params StreamMessage<Empty, T>[] batches)
        {
            var pool = MemoryManager.GetMemoryPool<Empty, T>(false);
            var taken = new List<StreamMessage<Empty, T>>();
            var counts = new int[batches.Length];
            for (int i = 0; i < 16; i++)
            {
                pool.Get(out StreamMessage<Empty, T> next);
                for (int j = 0; j < batches.Length; j++)
                {
                    if (ReferenceEquals(next, batches[j])) counts[j]++;
                }

                if (!taken.Exists(b => ReferenceEquals(b, next))) taken.Add(next);
            }

            foreach (var b in taken) b.Return();
            return string.Join(", ", counts);
        }
    }

    // One payload type for each test that frees batches, so that no other test uses its pool.
    public struct CompletionPayload
    {
        public int Value;
    }

    public struct BehindPayload
    {
        public int Value;
    }

    public struct LatePayload
    {
        public int Value;
    }

    public struct LeftPayload
    {
        public int Value;
    }

    public struct RightPayload
    {
        public int Value;
    }

    public struct BothPayload
    {
        public int Value;
    }

    public struct CleanupPayload
    {
        public int Value;
    }

    public struct CompletionCleanupPayload
    {
        public int Value;
    }

    public struct CleanCompletionPayload
    {
        public int Value;
    }

    public struct DoneLeftPayload
    {
        public int Value;
    }

    public struct DoneRightPayload
    {
        public int Value;
    }

    public struct BothDonePayload
    {
        public int Value;
    }

    public struct RethrowFreePayload
    {
        public int Value;
    }

    internal sealed class TeardownException : Exception
    {
    }

    internal sealed class FreeException : Exception
    {
    }

    internal sealed class FailingFreeMessage<T> : StreamMessage<Empty, T>
    {
        public FailingFreeMessage(Microsoft.StreamProcessing.Internal.Collections.MemoryPool<Empty, T> pool)
            : base(pool)
        {
        }

        public override void Free() => throw new FreeException();
    }

    // Processes batches with ProcessLeft, ProcessRight or ProcessBoth, then counts them freed and done (a left batch
    // not done if LeftDone is false); runs Completing when both inputs have completed.
    internal sealed class TeardownPipe<T> : BinaryPipe<Empty, T, T, T>
    {
        public TeardownPipe(IStreamable<Empty, T> stream, IStreamObserver<Empty, T> observer)
            : base(stream, observer)
        {
        }

        public Action<StreamMessage<Empty, T>> ProcessLeft { get; set; }

        public Action<StreamMessage<Empty, T>> ProcessRight { get; set; }

        public Action<StreamMessage<Empty, T>, StreamMessage<Empty, T>> ProcessBoth { get; set; }

        public bool LeftDone { get; set; } = true;

        public Action Completing { get; set; }

        public override int CurrentlyBufferedOutputCount => 0;

        protected override void BothInputsCompleted() => this.Completing?.Invoke();

        protected override void ProcessBothBatches(StreamMessage<Empty, T> leftBatch, StreamMessage<Empty, T> rightBatch, out bool leftBatchDone, out bool rightBatchDone, out bool leftBatchFree, out bool rightBatchFree)
        {
            this.ProcessBoth(leftBatch, rightBatch);
            leftBatchDone = rightBatchDone = true;
            leftBatchFree = rightBatchFree = true;
        }

        protected override void ProcessLeftBatch(StreamMessage<Empty, T> leftBatch, out bool leftBatchDone, out bool leftBatchFree)
        {
            this.ProcessLeft(leftBatch);
            leftBatchDone = this.LeftDone;
            leftBatchFree = true;
        }

        protected override void ProcessRightBatch(StreamMessage<Empty, T> rightBatch, out bool rightBatchDone, out bool rightBatchFree)
        {
            this.ProcessRight(rightBatch);
            rightBatchDone = true;
            rightBatchFree = true;
        }

        protected override void ProduceBinaryQueryPlan(PlanNode left, PlanNode right)
        {
        }
    }

    internal sealed class TeardownObserver<T> : IStreamObserver<Empty, T>
    {
        private readonly List<string> calls = new List<string>();

        public string Calls
        {
            get
            {
                lock (this.calls) return string.Join(", ", this.calls);
            }
        }

        public Guid ClassId { get; } = Guid.NewGuid();

        public int CurrentlyBufferedOutputCount => 0;

        public int CurrentlyBufferedInputCount => 0;

        public void OnNext(StreamMessage<Empty, T> batch)
        {
            this.Add("OnNext");
            batch.Free();
        }

        public void OnCompleted() => this.Add("OnCompleted");

        public void OnError(Exception error) => this.Add("OnError");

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
