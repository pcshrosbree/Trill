using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reflection;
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
        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void FlushWithNullOnFlushIsSkipped()
            => Assert.AreEqual(SchedulerErrorChild.Expect("fence reached; errors: none"), SchedulerErrorChild.Start("Row", "NullOnFlush"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void BatchWithNullOnNextIsSkipped()
            => Assert.AreEqual(SchedulerErrorChild.Expect("fence reached; errors: none"), SchedulerErrorChild.Start("Row", "NullOnNext"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ThrowWithNullOnErrorDoesNotEndTheProcess()
            => Assert.AreEqual(SchedulerErrorChild.Expect("fence reached; errors: none"), SchedulerErrorChild.Start("Row", "NullOnError"));
    }

    // Queries under StreamScheduler.OwnedThreads(2): an exception reaches the observer and no case ends the process.
    public abstract class SchedulerErrorTestsBase
    {
        private readonly string mode;

        internal SchedulerErrorTestsBase(string mode) => this.mode = mode;

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void DisposeAfterInputDoesNotEndTheProcess()
            => Assert.AreEqual(SchedulerErrorChild.Expect("disposed, pushed 3"), SchedulerErrorChild.Start(this.mode, "DisposeAfterInput"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ThrowingSelectReachesTheObserver()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ThrowingSelect"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ThrowingKeyReachesTheObserver()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ThrowingKey"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ShardedThrowingSelectReachesOnError()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("OnError InvalidOperationException (probe throws on B = 2), rows []"),
                SchedulerErrorChild.Start(this.mode, "ShardedThrowingSelect"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ShardedThrowingSelectReachesToEnumerable()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ShardedThrowingSelectEnumerable"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ShardedEmptyInputCompletes()
            => Assert.AreEqual(SchedulerErrorChild.Expect("OnCompleted, rows []"), SchedulerErrorChild.Start(this.mode, "ShardedEmptyInput"));

        // Controls: no throw; and no scheduler, where the exception reaches the caller.
        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void NoThrow()
            => Assert.AreEqual(SchedulerErrorChild.Expect("rows [1:1, 2:2, 3:3]"), SchedulerErrorChild.Start(this.mode, "NoThrow"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ShardedNoThrow()
            => Assert.AreEqual(SchedulerErrorChild.Expect("OnCompleted, rows [1:1, 2:2, 3:3]"), SchedulerErrorChild.Start(this.mode, "ShardedNoThrow"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ThrowingSelectWithoutScheduler()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("throws InvalidOperationException (probe throws on B = 2)"),
                SchedulerErrorChild.Start(this.mode, "ThrowingSelectNoScheduler"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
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

    // Config.SchedulerErrorReporter, under OwnedThreads(2): the observer's own OnError throws on a scheduler thread.
    // With the hook set the process goes on and the hook gets the observer's exception; without it the process ends.
    public abstract class SchedulerErrorReporterTestsBase
    {
        private const string ObserverThrows = "System.ApplicationException: observer throws";

        private readonly string mode;

        internal SchedulerErrorReporterTestsBase(string mode) => this.mode = mode;

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ThrowingOnErrorIsReported()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("observer got InvalidOperationException (probe throws on B = 2); reporter got 1: ApplicationException (observer throws)"),
                SchedulerErrorChild.Start(this.mode, "ThrowingOnErrorReported"));

        // The child's line can race the crash, so these two check the exit code and the exception on stderr.
        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ThrowingOnErrorEndsTheProcessWithoutTheHook()
            => Assert.AreEqual(
                SchedulerErrorChild.ExpectExitCode(SchedulerErrorChild.UnhandledExceptionExitCode, ObserverThrows),
                SchedulerErrorChild.Start(this.mode, "ThrowingOnErrorUnreported", exitCodeOnly: true, stderrHas: ObserverThrows));

        // The Shuffle that ReDistribute adds passes the error to its branches and rethrows the observer's exception.
        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ShardedThrowingOnErrorIsReported()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("observer got InvalidOperationException (probe throws on B = 2); reporter got 1: ApplicationException (observer throws)"),
                SchedulerErrorChild.Start(this.mode, "ShardedThrowingOnErrorReported"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ShardedThrowingOnErrorEndsTheProcessWithoutTheHook()
            => Assert.AreEqual(
                SchedulerErrorChild.ExpectExitCode(SchedulerErrorChild.UnhandledExceptionExitCode, ObserverThrows),
                SchedulerErrorChild.Start(this.mode, "ShardedThrowingOnErrorUnreported", exitCodeOnly: true, stderrHas: ObserverThrows));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void ThrowingHookIsCounted()
            => Assert.AreEqual(SchedulerErrorChild.Expect("reporter called 1; failures 1"), SchedulerErrorChild.Start(this.mode, "ReporterThrows"));

        // One scheduler thread: after the hook takes an observer's exception, another task entry's batch still runs.
        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void WorkAfterAReportRuns()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("fence reached; reporter got 1: ApplicationException (onError throws)"),
                SchedulerErrorChild.Start(this.mode, "WorkAfterReport"));

        [TestMethod, TestCategory("Gated"), TestCategory("SchedulerChildProcess")]
        public void WorkAfterAThrowingReportRuns()
            => Assert.AreEqual(
                SchedulerErrorChild.Expect("fence reached; reporter got 1: ApplicationException (onError throws)"),
                SchedulerErrorChild.Start(this.mode, "WorkAfterThrowingReport"));
    }

    [TestClass]
    public class SchedulerErrorReporterTestsRow : SchedulerErrorReporterTestsBase
    {
        public SchedulerErrorReporterTestsRow() : base("Row") { }
    }

    [TestClass]
    public class SchedulerErrorReporterTestsColumnar : SchedulerErrorReporterTestsBase
    {
        public SchedulerErrorReporterTestsColumnar() : base("Columnar") { }
    }

    [TestClass]
    public class SchedulerErrorReporterTestsColumnarStrict : SchedulerErrorReporterTestsBase
    {
        public SchedulerErrorReporterTestsColumnarStrict() : base("ColumnarStrict") { }
    }

    // A Shuffle's OnCompleted and OnError reach every branch when one branch throws, and then the first exception goes
    // on. No scheduler: the test drives a two-branch same-key Shuffle through the source it subscribes to.
    public abstract class ShuffleTerminalCallTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal ShuffleTerminalCallTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict).MapArity(1).ReduceArity(1)) { }

        [TestMethod, TestCategory("Gated")]
        public void OnCompletedReachesEveryBranch()
            => Assert.AreEqual(
                "throws InvalidOperationException (branch 0 throws); branch 0: OnCompleted; branch 1: OnCompleted",
                ShuffleTerminalCall.Run(pipe => pipe.OnCompleted()));

        [TestMethod, TestCategory("Gated")]
        public void OnErrorReachesEveryBranch()
            => Assert.AreEqual(
                "throws InvalidOperationException (branch 0 throws); branch 0: OnError (source fails); branch 1: OnError (source fails)",
                ShuffleTerminalCall.Run(pipe => pipe.OnError(new InvalidOperationException("source fails"))));

        // The scheduler calls OnError after a throwing OnCompleted; each branch batch must go back to its pool once.
        [TestMethod, TestCategory("Gated")]
        public void CompletedThenErrorReturnsEachBatchOnce()
            => Assert.AreEqual(
                "OnCompleted throws InvalidOperationException; OnError throws InvalidOperationException; batches handed out twice: 0",
                ShuffleTerminalCall.CompletedThenError(false));

        [TestMethod, TestCategory("Gated")]
        public void FlushAfterCompletedThenErrorSkipsTheFreedBatches()
            => Assert.AreEqual("OnFlush: no exception", ShuffleTerminalCall.CompletedThenError(true));

        // OnError skips the branch whose OnCompleted returned normally; the throwing branch gets both calls.
        [TestMethod, TestCategory("Gated")]
        public void CompletedThenErrorSignalsEachBranchOnce()
            => Assert.AreEqual(
                "branch 0: OnCompleted 1, OnError 1; branch 1: OnCompleted 1, OnError 0; batches handed out twice: 0",
                ShuffleTerminalCall.CompletedThenError(false, counts: true));
    }

    [TestClass]
    public class ShuffleTerminalCallTestsRow : ShuffleTerminalCallTestsBase
    {
        public ShuffleTerminalCallTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ShuffleTerminalCallTestsColumnar : ShuffleTerminalCallTestsBase
    {
        public ShuffleTerminalCallTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ShuffleTerminalCallTestsColumnarStrict : ShuffleTerminalCallTestsBase
    {
        public ShuffleTerminalCallTestsColumnarStrict() : base(true, true) { }
    }

    // Under StreamScheduler.OwnedThreads, a fault on a scheduler thread can end the process, so each case runs in a
    // child process (this assembly, started through Program.Main) and the test checks the child's exit code and line.
    // The tests that start it carry the category SchedulerChildProcess, which CI runs in a job of its own.
    internal static class SchedulerErrorChild
    {
        public const string Flag = "--scheduler-error-child";

        // Each test runs its child this many times, because the dispose cases depend on thread timing.
        public const int Runs = 10;

        // Well above the child's own 60 s waits.
        public const int ChildDeadlineMilliseconds = 180000;

        // The exit code of a process ended by an unhandled exception: SIGABRT on Linux and macOS, 0xE0434352 on Windows.
        public static readonly int UnhandledExceptionExitCode = OperatingSystem.IsWindows() ? unchecked((int)0xE0434352) : 134;

        // MODE is Row, Columnar or ColumnarStrict. Prints one line, then waits 1 s, so that a scheduler thread that
        // fails after the line still ends the process before Environment.Exit does.
        public static void RunChild(string[] args)
        {
            var mode = args[1];
            string line;
            using (new ConfigModifier().ForceRowBasedExecution(mode == "Row").DontFallBackToRowBasedExecution(mode == "ColumnarStrict").Modify())
            {
                line = Run(args[2]);
            }

            Console.WriteLine(line);
            Console.Out.Flush();
            Thread.Sleep(1000);
            Environment.Exit(0);
        }

        // Runs CASE in a child process Runs times; returns each distinct "exit CODE: LINE" (or "exit CODE", with whether
        // stderr has STDERRHAS) with its count.
        public static string Start(string mode, string name, bool exitCodeOnly = false, string stderrHas = null)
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
                if (!child.WaitForExit(ChildDeadlineMilliseconds))
                {
                    child.Kill(false);
                    child.WaitForExit();
                    Assert.Fail(
                        string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "{0}, {1}: the child did not exit within {2} s; stdout: {3}; stderr: {4}",
                        mode,
                        name,
                        ChildDeadlineMilliseconds / 1000,
                        output.Result.Trim(),
                        error.Result.Trim()));
                }

                child.WaitForExit();
                var line = output.Result.Trim();
                var text = exitCodeOnly ? "exit " + child.ExitCode + Stderr(error.Result, stderrHas)
                    : "exit " + child.ExitCode + ": " + (line.Length == 0 ? "no line; " + error.Result.Split('\n')[0].Trim() : line);
                seen[text] = seen.TryGetValue(text, out var count) ? count + 1 : 1;
            }

            return string.Join(" | ", seen.Select(p => p.Value + " of " + Runs + " " + p.Key));
        }

        public static string Expect(string line) => Runs + " of " + Runs + " exit 0: " + line;

        public static string ExpectExitCode(int code, string stderrHas = null) => Runs + " of " + Runs + " exit " + code + Stderr(stderrHas, stderrHas);

        private static string Stderr(string stderr, string expected)
            => expected == null ? string.Empty
                : stderr.Contains(expected, StringComparison.Ordinal) ? "; stderr has " + expected
                : "; stderr lacks " + expected + ", first line: " + stderr.Split('\n')[0].Trim();

        private static string Run(string name)
        {
            if (name.StartsWith("Null", StringComparison.Ordinal)) return NullDelegate(name);
            if (name.StartsWith("WorkAfter", StringComparison.Ordinal)) return WorkAfterReport(name);
            if (name.StartsWith(TaskEntryRetirementChild.Prefix, StringComparison.Ordinal)) return TaskEntryRetirementChild.Run(name);
            if (!name.EndsWith("NoScheduler", StringComparison.Ordinal)) Config.StreamScheduler = StreamScheduler.OwnedThreads(2);
            if (name.StartsWith(JoinClassPayloadSchedulerChild.Prefix, StringComparison.Ordinal)) return JoinClassPayloadSchedulerChild.Run(name);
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
                case "ThrowingOnErrorReported":
                case "ThrowingOnErrorUnreported":
                case "ReporterThrows":
                    return ObserveThrowing(Points().GroupApply(p => 0, g => g.Select(p => SchedulerErrorProbe.Throws(p)), (k, v) => v), name);
                case "ShardedThrowingOnErrorReported":
                case "ShardedThrowingOnErrorUnreported":
                    return ObserveThrowing(Sharded(Points(), p => SchedulerErrorProbe.Throws(p)), name);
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

        // The observer's OnError records the operator's exception and then throws. The hook, unless the case is
        // Unreported, records what it gets. It is set by reflection, so that these tests also build against the engine
        // before the hook.
        private static string ObserveThrowing(IStreamable<Empty, int> query, string name)
        {
            var reports = new List<string>();
            var reported = new ManualResetEventSlim();
            var seen = new ManualResetEventSlim();
            string observed = null;
            var unreported = name.EndsWith("Unreported", StringComparison.Ordinal);
            if (!unreported)
            {
                var hook = typeof(Config).GetProperty("SchedulerErrorReporter", BindingFlags.Public | BindingFlags.Static);
                if (hook == null) return "Config has no SchedulerErrorReporter";
                var hookThrows = name == "ReporterThrows";
                hook.SetValue(null, new Action<Exception>(e =>
                {
                    lock (reports) reports.Add(e.GetType().Name + " (" + e.Message + ")");
                    reported.Set();
                    if (hookThrows) throw new InvalidOperationException("reporter throws");
                }));
            }

            query.ToStreamEventObservable().Subscribe(
                e => { },
                e =>
                {
                    observed = e.GetType().Name + " (" + e.Message + ")";
                    seen.Set();
                    throw new ApplicationException("observer throws");
                });
            if (!seen.Wait(TimeSpan.FromSeconds(60))) return "no OnError within 60 s";
            if (unreported)
            {
                Thread.Sleep(2000);
                return "observer got " + observed + "; the process went on";
            }

            if (!reported.Wait(TimeSpan.FromSeconds(60))) return "observer got " + observed + "; no report within 60 s";
            Thread.Sleep(500);
            if (name == "ReporterThrows")
            {
                var failures = typeof(Config).GetProperty("SchedulerErrorReporterFailures", BindingFlags.NonPublic | BindingFlags.Static);
                lock (reports) return "reporter called " + reports.Count + "; failures " + failures?.GetValue(null);
            }

            lock (reports) return "observer got " + observed + "; reporter got " + reports.Count + ": " + string.Join(", ", reports);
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

        // Whether ENTRY has no queued message and no thread processing it within 60 s.
        public static bool WaitIdle(OwnedThreadsScheduler scheduler, TaskEntry entry)
            => SpinWait.SpinUntil(
                () =>
                {
                    lock (scheduler.global) return entry.TaskCount == 0 && entry.Status == TaskEntryStatus.Inactive;
                },
                TimeSpan.FromSeconds(60));

        // A task entry with one null delegate on a one-thread scheduler, then a message that sets the fence. A throw
        // retires the entry, so in NullOnError the fence is on a second entry, once the first is idle.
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
            else if (name == "NullOnError")
            {
                wrapper.OnFlush();
                if (!WaitIdle(scheduler, entry)) return "the entry is not idle within 60 s";
                new WrapperStreamObserver<Empty, int>(null, scheduler, new TaskEntry(Guid.NewGuid(), fenceOnNext, () => { }, null, record)).OnNext(batch);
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

        // A task entry on a one-thread scheduler whose Flush throws and whose OnError (the observer's) throws too, so
        // the hook gets that exception; in WorkAfterThrowingReport the hook then throws. A batch queued on a second
        // entry after the report sets the fence. The hook is set by reflection, as in ObserveThrowing.
        private static string WorkAfterReport(string name)
        {
            var hook = typeof(Config).GetProperty("SchedulerErrorReporter", BindingFlags.Public | BindingFlags.Static);
            if (hook == null) return "Config has no SchedulerErrorReporter";
            var reports = new List<string>();
            var reported = new ManualResetEventSlim();
            var hookThrows = name == "WorkAfterThrowingReport";
            hook.SetValue(null, new Action<Exception>(e =>
            {
                lock (reports) reports.Add(e.GetType().Name + " (" + e.Message + ")");
                reported.Set();
                if (hookThrows) throw new InvalidOperationException("reporter throws");
            }));
            var scheduler = new OwnedThreadsScheduler(1);
            var fence = new ManualResetEventSlim();
            Action<StreamMessage> fenceOnNext = m =>
            {
                m.Free();
                fence.Set();
            };
            var entry = new TaskEntry(
                Guid.NewGuid(),
                fenceOnNext,
                () => { },
                () => throw new InvalidOperationException("flush throws"),
                e => throw new ApplicationException("onError throws"));
            var wrapper = new WrapperStreamObserver<Empty, int>(null, scheduler, entry);
            MemoryManager.GetMemoryPool<Empty, int>(false).Get(out StreamMessage<Empty, int> batch);
            batch.Allocate();
            wrapper.OnFlush();
            if (!reported.Wait(TimeSpan.FromSeconds(15))) return "no report within 15 s";
            new WrapperStreamObserver<Empty, int>(null, scheduler, new TaskEntry(Guid.NewGuid(), fenceOnNext, () => { }, null, null)).OnNext(batch);
            var reached = fence.Wait(TimeSpan.FromSeconds(15)) ? "fence reached" : "no fence within 15 s";
            scheduler.Stop();
            lock (reports) return reached + "; reporter got " + reports.Count + ": " + string.Join(", ", reports);
        }
    }

    internal static class ShuffleTerminalCall
    {
        // Subscribes two branches to a same-key Shuffle over a source that hands back the Shuffle's pipe; branch 0
        // throws on its terminal call. Calls the terminal call on the pipe and says what each branch got.
        public static string Run(Action<IStreamObserver<Empty, int>> terminal)
        {
            var source = new CapturingSource(!Config.ForceRowBasedExecution);
            var shuffle = new ShuffleSameKeyStreamable<Empty, int, Empty>(source, 2, 0);
            var branches = new[] { new BranchObserver(true), new BranchObserver(false) };
            foreach (var branch in branches) shuffle.Subscribe(branch);
            string thrown;
            try
            {
                terminal(source.Pipe);
                thrown = "no exception";
            }
            catch (Exception e)
            {
                thrown = "throws " + e.GetType().Name + " (" + e.Message + ")";
            }

            return thrown + "; branch 0: " + branches[0].Call + "; branch 1: " + branches[1].Call;
        }

        // One empty input batch, so that the Shuffle holds a batch for each branch; then OnCompleted, in which branch 0
        // throws, and OnError, in the scheduler's order; then OnFlush if FLUSH. Says what the calls threw (with FLUSH,
        // only OnFlush; with COUNTS, each branch's terminal calls instead) and how many batches the pool then hands out
        // twice.
        public static string CompletedThenError(bool flush, bool counts = false)
        {
            var columnar = !Config.ForceRowBasedExecution;
            var pool = MemoryManager.GetMemoryPool<Empty, int>(columnar);
            var source = new CapturingSource(columnar);
            var shuffle = new ShuffleSameKeyStreamable<Empty, int, Empty>(source, 2, 0);
            var branches = new[] { new BranchObserver(true), new BranchObserver(false) };
            foreach (var branch in branches) shuffle.Subscribe(branch);
            pool.Get(out StreamMessage<Empty, int> input);
            input.Allocate();
            source.Pipe.OnNext(input);
            var calls = Call("OnCompleted", () => source.Pipe.OnCompleted()) + "; "
                + Call("OnError", () => source.Pipe.OnError(new InvalidOperationException("OnCompleted failed")));
            var flushed = flush ? Call("OnFlush", () => source.Pipe.OnFlush()) : null;
            var twice = TakenTwice(pool);
            if (counts) return "branch 0: " + branches[0].Counts + "; branch 1: " + branches[1].Counts + "; batches handed out twice: " + twice;
            return flush ? flushed : calls + "; batches handed out twice: " + twice;
        }

        private static string Call(string name, Action call)
        {
            try
            {
                call();
                return name + ": no exception";
            }
            catch (Exception e)
            {
                return name + " throws " + e.GetType().Name;
            }
        }

        // Takes 16 batches from the pool, counts the ones it hands out again, and gives each one back once.
        private static int TakenTwice(Microsoft.StreamProcessing.Internal.Collections.MemoryPool<Empty, int> pool)
        {
            var taken = new List<StreamMessage<Empty, int>>();
            int twice = 0;
            for (int i = 0; i < 16; i++)
            {
                pool.Get(out StreamMessage<Empty, int> batch);
                if (taken.Any(b => ReferenceEquals(b, batch))) twice++;
                else taken.Add(batch);
            }

            foreach (var batch in taken) batch.Return();
            return twice;
        }
    }

    internal sealed class CapturingSource : IStreamable<Empty, int>
    {
        public CapturingSource(bool columnar)
            => this.Properties = columnar ? StreamProperties<Empty, int>.Default : StreamProperties<Empty, int>.Default.ToRowBased();

        public IStreamObserver<Empty, int> Pipe { get; private set; }

        public StreamProperties<Empty, int> Properties { get; }

        public string ErrorMessages => string.Empty;

        public IDisposable Subscribe(IStreamObserver<Empty, int> observer)
        {
            this.Pipe = observer;
            return Utility.EmptyDisposable;
        }
    }

    internal sealed class BranchObserver : IStreamObserver<Empty, int>
    {
        private readonly bool throws;
        private int completions;
        private int errors;

        public BranchObserver(bool throws) => this.throws = throws;

        public string Call { get; private set; } = "none";

        public string Counts => "OnCompleted " + this.completions + ", OnError " + this.errors;

        public Guid ClassId { get; } = Guid.NewGuid();

        public int CurrentlyBufferedOutputCount => 0;

        public int CurrentlyBufferedInputCount => 0;

        public void OnNext(StreamMessage<Empty, int> batch) => batch.Free();

        public void OnCompleted()
        {
            this.completions++;
            this.Call = "OnCompleted";
            if (this.throws) throw new InvalidOperationException("branch 0 throws");
        }

        public void OnError(Exception error)
        {
            this.errors++;
            this.Call = "OnError (" + error.Message + ")";
            if (this.throws) throw new InvalidOperationException("branch 0 throws");
        }

        public void OnFlush()
        {
        }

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
    }
}
