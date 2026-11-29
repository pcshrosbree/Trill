using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Sharding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public static class SchedulerErrorProbe
    {
        public static int Throws(WholePayloadClass p) => p.B == 2 ? throw new InvalidOperationException("probe throws on B = 2") : p.B;
    }

    // ScheduledUnit.Run calls a task entry's delegates, which TaskEntry.OnCompleted sets to null.
    [TestClass]
    public class ScheduledUnitNullDelegateTests
    {
        [TestMethod, TestCategory("Gated")]
        public void FlushWithNullOnFlushIsSkipped()
            => Assert.AreEqual(SchedulerErrorChild.Expect("fence reached; errors: none"), SchedulerErrorChild.Start("Row", "NullOnFlush"));

        [TestMethod, TestCategory("Gated")]
        public void BatchWithNullOnNextIsSkipped()
            => Assert.AreEqual(SchedulerErrorChild.Expect("fence reached; errors: none"), SchedulerErrorChild.Start("Row", "NullOnNext"));

        [TestMethod, TestCategory("Gated")]
        public void ThrowWithNullOnErrorDoesNotEndTheProcess()
            => Assert.AreEqual(SchedulerErrorChild.Expect("fence reached; errors: none"), SchedulerErrorChild.Start("Row", "NullOnError"));
    }

    // Queries under StreamScheduler.OwnedThreads(2): an exception reaches the observer and no case ends the process.
    public abstract class SchedulerErrorTestsBase
    {
        private readonly string mode;

        internal SchedulerErrorTestsBase(string mode) => this.mode = mode;

        [TestMethod, TestCategory("Gated")]
        public void DisposeAfterInputDoesNotEndTheProcess()
            => Assert.AreEqual(SchedulerErrorChild.Expect("disposed, pushed 3"), SchedulerErrorChild.Start(this.mode, "DisposeAfterInput"));

        [TestMethod, TestCategory("Gated")]
        public void ThrowingSelectReachesTheObserver()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ThrowingSelect"));

        [TestMethod, TestCategory("Gated")]
        public void ThrowingKeyReachesTheObserver()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ThrowingKey"));

        [TestMethod, TestCategory("Gated")]
        public void ShardedThrowingSelectReachesOnError()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("OnError InvalidOperationException (probe throws on B = 2), rows []"),
                SchedulerErrorChild.Start(this.mode, "ShardedThrowingSelect"));

        [TestMethod, TestCategory("Gated")]
        public void ShardedThrowingSelectReachesToEnumerable()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ShardedThrowingSelectEnumerable"));

        [TestMethod, TestCategory("Gated")]
        public void ShardedEmptyInputCompletes()
            => Assert.AreEqual(SchedulerErrorChild.Expect("OnCompleted, rows []"), SchedulerErrorChild.Start(this.mode, "ShardedEmptyInput"));

        // Controls: no throw; and no scheduler, where the exception reaches the caller.
        [TestMethod, TestCategory("Gated")]
        public void NoThrow()
            => Assert.AreEqual(SchedulerErrorChild.Expect("rows [1:1, 2:2, 3:3]"), SchedulerErrorChild.Start(this.mode, "NoThrow"));

        [TestMethod, TestCategory("Gated")]
        public void ShardedNoThrow()
            => Assert.AreEqual(SchedulerErrorChild.Expect("OnCompleted, rows [1:1, 2:2, 3:3]"), SchedulerErrorChild.Start(this.mode, "ShardedNoThrow"));

        [TestMethod, TestCategory("Gated")]
        public void ThrowingSelectWithoutScheduler()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ThrowingSelectNoScheduler"));

        [TestMethod, TestCategory("Gated")]
        public void ShardedEmptyInputWithoutScheduler()
            => Assert.AreEqual(SchedulerErrorChild.Expect("OnCompleted, rows []"), SchedulerErrorChild.Start(this.mode, "ShardedEmptyInputNoScheduler"));
    }

    [TestClass]
    public class SchedulerErrorTestsRow : SchedulerErrorTestsBase
    {
        public SchedulerErrorTestsRow() : base("Row") { }
    }

    [TestClass]
    public class SchedulerErrorTestsColumnar : SchedulerErrorTestsBase
    {
        public SchedulerErrorTestsColumnar() : base("Columnar") { }
    }

    [TestClass]
    public class SchedulerErrorTestsColumnarStrict : SchedulerErrorTestsBase
    {
        public SchedulerErrorTestsColumnarStrict() : base("ColumnarStrict") { }
    }

    // Under StreamScheduler.OwnedThreads, a fault on a scheduler thread can end the process, so each case runs in a
    // child process (this assembly, started through Program.Main) and the test checks the child's exit code and line.
    internal static class SchedulerErrorChild
    {
        public const string Flag = "--scheduler-error-child";

        // Each test runs its child this many times, because the dispose cases depend on thread timing.
        public const int Runs = 10;

        // MODE is Row, Columnar or ColumnarStrict. Prints one line, then waits 1 s, so that a scheduler thread that
        // fails after the line still ends the process before Environment.Exit does.
        public static void RunChild(string[] args)
        {
            var mode = args[1];
            Config.ForceRowBasedExecution = mode == "Row";
            Config.CodegenOptions.DontFallBackToRowBasedExecution = mode == "ColumnarStrict";
            Console.WriteLine(Run(args[2]));
            Console.Out.Flush();
            Thread.Sleep(1000);
            Environment.Exit(0);
        }

        // Runs CASE in a child process Runs times; returns each distinct "exit CODE: LINE" with its count.
        public static string Start(string mode, string name)
        {
            var seen = new SortedDictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < Runs; i++)
            {
                var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                };
                start.ArgumentList.Add(typeof(SchedulerErrorChild).Assembly.Location);
                start.ArgumentList.Add(Flag);
                start.ArgumentList.Add(mode);
                start.ArgumentList.Add(name);
                using var child = System.Diagnostics.Process.Start(start);
                var output = child.StandardOutput.ReadToEndAsync();
                var error = child.StandardError.ReadToEndAsync();
                child.WaitForExit();
                var line = output.Result.Trim();
                var text = "exit " + child.ExitCode + ": " + (line.Length == 0 ? "no line; " + error.Result.Split('\n')[0].Trim() : line);
                seen[text] = seen.TryGetValue(text, out var count) ? count + 1 : 1;
            }

            return string.Join(" | ", seen.Select(p => p.Value + " of " + Runs + " " + p.Key));
        }

        public static string Expect(string line) => Runs + " of " + Runs + " exit 0: " + line;

        private static string Run(string name)
        {
            if (name.StartsWith("Null", StringComparison.Ordinal)) return NullDelegate(name);
            if (!name.EndsWith("NoScheduler", StringComparison.Ordinal)) Config.StreamScheduler = StreamScheduler.OwnedThreads(2);
            switch (name)
            {
                case "DisposeAfterInput": return DisposeAfterInput();
                case "ThrowingSelect":
                case "ThrowingSelectNoScheduler":
                    return Enumerate(Points().GroupApply(p => 0, g => g.Select(p => SchedulerErrorProbe.Throws(p)), (k, v) => v));
                case "ThrowingKey": return Enumerate(Points().GroupApply(p => SchedulerErrorProbe.Throws(p), g => g.Count(), (k, c) => (int)c));
                case "NoThrow": return Enumerate(Points().GroupApply(p => 0, g => g.Select(p => p.B), (k, v) => v));
                case "ShardedThrowingSelect": return Observe(Sharded(Points(), p => SchedulerErrorProbe.Throws(p)));
                case "ShardedThrowingSelectEnumerable": return Enumerate(Sharded(Points(), p => SchedulerErrorProbe.Throws(p)));
                case "ShardedNoThrow": return Observe(Sharded(Points(), p => p.B));
                case "ShardedEmptyInput":
                case "ShardedEmptyInputNoScheduler":
                    var empty = Array.Empty<StreamEvent<WholePayloadClass>>().ToObservable()
                        .ToStreamable(null, FlushPolicy.FlushOnPunctuation, null, OnCompletedPolicy.None);
                    return Observe(Sharded(empty, p => p.B));
                default: throw new ArgumentException(name);
            }
        }

        // B = 1 at time 1, B = 2 at 2 and B = 3 at 3, as points.
        private static IStreamable<Empty, WholePayloadClass> Points()
            => new[] { 1, 2, 3 }.Select(b => StreamEvent.CreatePoint(b, new WholePayloadClass { A = 1, B = b, Name = "n" + b }))
                .ToObservable().ToStreamable();

        // The selector runs on the shards; ReDistribute adds a same-key Shuffle after it.
        private static IStreamable<Empty, int> Sharded(IStreamable<Empty, WholePayloadClass> input, System.Linq.Expressions.Expression<Func<WholePayloadClass, int>> selector)
            => input.Shard(2).Query(s => s.Select(selector)).ReKey(v => 0).ReDistribute().Unshuffle().Unshard();

        // As ToEnumerable does: the observer's subscription is disposed when the query ends or fails.
        private static string Enumerate(IStreamable<Empty, int> query)
        {
            try
            {
                var rows = query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData).Select(e => e.StartTime + ":" + e.Payload).ToList();
                return "rows [" + string.Join(", ", rows.OrderBy(r => r, StringComparer.Ordinal)) + "]";
            }
            catch (Exception e)
            {
                return "throws " + e.GetType().Name + " (" + e.Message + ")";
            }
        }

        // Subscribe(onNext, onError, onCompleted), which keeps its subscription; the first terminal call and the rows.
        private static string Observe(IStreamable<Empty, int> query)
        {
            var rows = new List<string>();
            var done = new ManualResetEventSlim();
            string terminal = null;
            try
            {
                query.ToStreamEventObservable().Subscribe(
                    e => { if (e.IsData) lock (rows) rows.Add(e.StartTime + ":" + e.Payload); },
                    e => { lock (rows) terminal ??= "OnError " + e.GetType().Name + " (" + e.Message + ")"; done.Set(); },
                    () => { lock (rows) terminal ??= "OnCompleted"; done.Set(); });
            }
            catch (Exception e)
            {
                return "Subscribe throws " + e.GetType().Name + " (" + e.Message + ")";
            }

            if (!done.Wait(TimeSpan.FromSeconds(60))) return "no OnError or OnCompleted within 60 s";
            lock (rows) return terminal + ", rows [" + string.Join(", ", rows.OrderBy(r => r, StringComparer.Ordinal)) + "]";
        }

        // Input, then Dispose at once while the scheduler threads may still pass a Flush downstream, then more input.
        private static string DisposeAfterInput()
        {
            var subject = new Subject<StreamEvent<WholePayloadClass>>();
            var errors = new List<string>();
            var subscription = subject.ToStreamable().GroupApply(p => 0, g => g.Select(p => p.B), (k, v) => v).ToStreamEventObservable()
                .Subscribe(e => { }, e => { lock (errors) errors.Add(e.GetType().Name); });
            for (int b = 1; b <= 2; b++) subject.OnNext(StreamEvent.CreatePoint(b, new WholePayloadClass { B = b }));
            subject.OnNext(StreamEvent.CreatePunctuation<WholePayloadClass>(2));
            subscription.Dispose();
            subject.OnNext(StreamEvent.CreatePoint(3, new WholePayloadClass { B = 3 }));
            subject.OnNext(StreamEvent.CreatePunctuation<WholePayloadClass>(3));
            Thread.Sleep(500);
            lock (errors) return "disposed, pushed 3" + (errors.Count == 0 ? string.Empty : "; OnError " + string.Join(", ", errors));
        }

        // A task entry with one null delegate on a one-thread scheduler, then a message that sets the fence.
        private static string NullDelegate(string name)
        {
            var scheduler = new OwnedThreadsScheduler(1);
            var fence = new ManualResetEventSlim();
            var errors = new List<string>();
            Action<StreamMessage> fenceOnNext = m =>
            {
                m.Free();
                fence.Set();
            };
            Action<Exception> record = e => { lock (errors) errors.Add(e.GetType().Name); };
            var pool = MemoryManager.GetMemoryPool<Empty, int>(false);
            TaskEntry entry = name switch
            {
                "NullOnFlush" => new TaskEntry(Guid.NewGuid(), fenceOnNext, () => { }, null, record),
                "NullOnNext" => new TaskEntry(Guid.NewGuid(), null, () => { }, () => fence.Set(), record),
                "NullOnError" => new TaskEntry(Guid.NewGuid(), fenceOnNext, () => { }, () => throw new InvalidOperationException("flush throws"), null),
                _ => throw new ArgumentException(name),
            };
            var wrapper = new WrapperStreamObserver<Empty, int>(null, scheduler, entry);
            pool.Get(out StreamMessage<Empty, int> batch);
            batch.Allocate();
            if (name == "NullOnNext")
            {
                wrapper.OnNext(batch);
                wrapper.OnFlush();
            }
            else
            {
                wrapper.OnFlush();
                wrapper.OnNext(batch);
            }

            var reached = fence.Wait(TimeSpan.FromSeconds(60)) ? "fence reached" : "no fence within 60 s";
            scheduler.Stop();
            lock (errors) return reached + "; errors: " + (errors.Count == 0 ? "none" : string.Join(", ", errors));
        }
    }
}
