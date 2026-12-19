// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    /// <summary>
    /// Tests of ConfigGate and ConfigModifier. The gate tests drive the gate with their own probe values, not Config;
    /// the modifier tests change Config.DataBatchSize and put it back. The tests close their scopes and join their
    /// worker threads with bounded waits. The initialize and cleanup below run the leak check, so a scope left open
    /// before or by a test is reported there instead of being taken for a test's own. This class has no base-class
    /// setup that opens a Config scope.
    /// </summary>
    [TestClass]
    public class ConfigGateTests
    {
        private const string HookTimeout = "synchronization timeout: the late close's hook was not resumed within 30 s";

        [TestInitialize]
        public void NoScopeIsOpen() => ConfigGate.CloseLeakedScopes("when a ConfigGateTests test started");

        [TestCleanup]
        public void NoScopeIsLeftOpen()
        {
            ConfigGate.BeforeCloseForTest = null;
            ConfigGate.CloseLeakedScopes("after a ConfigGateTests test");
        }

        // The gate keeps one process-wide stack, and the suite's raw Config writes are outside it: both are sound
        // only while the assembly runs one test at a time. This checks the assembly's declaration; that the runner
        // honours it is MSTest's documented behaviour, not something a test can observe.
        [TestMethod, TestCategory("Gated")]
        public void AssemblyDeclaresDoNotParallelize()
        {
            var assembly = typeof(ConfigGateTests).Assembly;
            Assert.IsNotNull(assembly.GetCustomAttribute<DoNotParallelizeAttribute>(), "SimpleTesting must declare [assembly: DoNotParallelize]");
            Assert.IsNull(assembly.GetCustomAttribute<ParallelizeAttribute>(), "SimpleTesting must not declare [assembly: Parallelize]");
        }

        [TestMethod, TestCategory("Gated")]
        public void ScopesOpenedWhileAnotherIsOpenNest()
        {
            var p = new Probe();
            var a = Open(p, 1, "a");
            try
            {
                var b = Open(p, 2, "b");
                try
                {
                    Assert.AreEqual(2, p.Value);
                    var nested = Task.Run(() =>
                    {
                        using (Open(p, 3, "task"))
                        {
                            Assert.AreEqual(3, p.Value);
                        }
                    });
                    try
                    {
                        Assert.IsTrue(nested.Wait(TimeSpan.FromSeconds(10)), "a scope opened in a task did not nest within 10 s");
                    }
                    finally
                    {
                        if (!nested.IsCompleted)
                        {
                            // Release the scopes the task may be waiting behind, then let it finish.
                            b.Dispose();
                            a.Dispose();
                            ((IAsyncResult)nested).AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(10));
                        }
                    }
                    var e = OnIsolatedThread(() =>
                    {
                        using (Open(p, 4, "isolated thread"))
                        {
                            Assert.AreEqual(4, p.Value);
                        }
                    });
                    Assert.IsNull(e, "a scope opened on an unrelated thread did not nest: " + Describe(e));
                    Assert.AreEqual(2, p.Value);
                }
                finally
                {
                    b.Dispose();
                }

                Assert.AreEqual(1, p.Value);
            }
            finally
            {
                a.Dispose();
            }

            Assert.AreEqual(0, p.Value);
        }

        // MSTest 4 may run a test's initialize, the test and its cleanup on three different threads. The base classes
        // open a scope in initialize, the test opens a nested one, and cleanup closes the first. Here each runs on its
        // own new thread, with no async context carried between them.
        [TestMethod, TestCategory("Gated")]
        public void InitializeTestAndCleanupOnThreeThreads()
        {
            var p = new Probe();
            IDisposable outer = null;
            var e = OnIsolatedThread(() => outer = Open(p, 1, "initialize"));
            Assert.IsNull(e, "initialize threw " + Describe(e));
            try
            {
                e = OnIsolatedThread(() =>
                {
                    using (Open(p, 2, "test"))
                    {
                        Assert.AreEqual(2, p.Value);
                    }
                });
                Assert.IsNull(e, "the nested scope in the test failed: " + Describe(e));
                Assert.AreEqual(1, p.Value);
            }
            finally
            {
                e = OnIsolatedThread(() => outer.Dispose());
            }

            Assert.IsNull(e, "cleanup threw " + Describe(e));
            Assert.AreEqual(0, p.Value);
            Open(p, 3, "next test").Dispose();
            Assert.AreEqual(0, p.Value);
        }

        [TestMethod, TestCategory("Gated")]
        public void ScopeCanBeClosedOnAnotherThread()
        {
            var p = new Probe();
            var a = Open(p, 1, "a");
            var e = OnIsolatedThread(a.Dispose);
            Assert.IsNull(e, "closing on another thread threw " + Describe(e));
            Assert.AreEqual(0, p.Value);
            Assert.AreEqual(1, p.Restores);
            Open(p, 4, "c").Dispose();
            Assert.AreEqual(0, p.Value);
        }

        [TestMethod, TestCategory("Gated")]
        public void SecondDisposeDoesNotCloseTheNextScope()
        {
            var p = new Probe();
            var q = new Probe();
            var a = Open(p, 1, "a");
            a.Dispose();
            var c = Open(q, 5, "c");
            try
            {
                a.Dispose();
                Assert.AreEqual(1, p.Restores);
                Assert.AreEqual(5, q.Value);
                Assert.AreEqual(0, q.Restores);
            }
            finally
            {
                c.Dispose();
            }

            Assert.AreEqual(1, q.Restores);
        }

        // The interleaving a reader found: a close of B is paused after it starts, B's parent A is closed (which
        // closes B too), and a new scope C opens; then the paused close of B resumes. It must do nothing to C.
        [TestMethod, TestCategory("Gated")]
        public void LateCloseOfAClosedScopeDoesNotTouchTheNextScope()
        {
            var p = new Probe();
            var q = new Probe();
            var a = Open(p, 1, "a");
            var b = Open(p, 2, "b");
            Thread late = null;
            Exception lateError = null;
            bool lateJoined = false;
            bool hookTimedOut = false;
            using var paused = new ManualResetEventSlim();
            using var resume = new ManualResetEventSlim();
            ConfigGate.BeforeCloseForTest = () =>
            {
                if (Thread.CurrentThread == late)
                {
                    paused.Set();
                    if (!resume.Wait(TimeSpan.FromSeconds(30)))
                    {
                        Volatile.Write(ref hookTimedOut, true);
                    }
                }
            };
            try
            {
                late = new Thread(() =>
                {
                    try
                    {
                        b.Dispose();
                    }
                    catch (Exception x)
                    {
                        lateError = x;
                    }
                })
                {
                    IsBackground = true,
                };
                late.Start();
                Assert.IsTrue(paused.Wait(TimeSpan.FromSeconds(10)), "the late close never reached the hook");
                Exception order = null;
                try
                {
                    a.Dispose();
                }
                catch (Exception x)
                {
                    order = x;
                }

                // If the hook ran under the gate's lock, closing A waited for it until its wait expired.
                Assert.IsFalse(Volatile.Read(ref hookTimedOut), HookTimeout);
                Assert.IsTrue(order is InvalidOperationException, "closing A before B: expected InvalidOperationException, got " + Describe(order));
                var c = Open(q, 5, "c");
                try
                {
                    resume.Set();
                    Assert.IsTrue(late.Join(TimeSpan.FromSeconds(10)), "the late close never finished");
                    Assert.AreEqual(5, q.Value, "the late close changed C");
                    Assert.AreEqual(0, q.Restores, "the late close restored C");
                    Assert.IsNull(lateError, "the late close threw " + Describe(lateError));
                }
                finally
                {
                    c.Dispose();
                }

                Assert.AreEqual(0, q.Value);
                Assert.AreEqual(1, q.Restores);
                Assert.AreEqual(0, p.Value);
                Assert.AreEqual(2, p.Restores);
                Open(p, 9, "after").Dispose();
            }
            finally
            {
                resume.Set();
                lateJoined = late == null || (late.ThreadState & ThreadState.Unstarted) != 0 || late.Join(TimeSpan.FromSeconds(10));
                ConfigGate.BeforeCloseForTest = null;
            }

            Assert.IsTrue(lateJoined, "the late close's thread did not finish within 10 s");
            Assert.IsFalse(Volatile.Read(ref hookTimedOut), HookTimeout);
        }

        // The first close of a scope is paused inside its restore. Another close of the same scope must return without
        // restoring again, and an open on another thread while the restore runs must be refused.
        [TestMethod, TestCategory("Gated")]
        public void ConcurrentCloseOfOneScopeRestoresOnce()
        {
            var p = new Probe();
            bool restoreTimedOut = false;
            using var restoring = new ManualResetEventSlim();
            using var resume = new ManualResetEventSlim();
            var a = ConfigGate.Enter(
                () => p.Value = 1,
                () =>
                {
                    restoring.Set();
                    if (!resume.Wait(TimeSpan.FromSeconds(10)))
                    {
                        Volatile.Write(ref restoreTimedOut, true);
                    }

                    p.Value = 0;
                    p.Restores++;
                },
                "a");
            Exception firstError = null;
            var first = new Thread(() =>
            {
                try
                {
                    a.Dispose();
                }
                catch (Exception x)
                {
                    firstError = x;
                }
            })
            {
                IsBackground = true,
            };
            Exception second = null, competing = null;
            bool firstJoined = false;
            first.Start();
            try
            {
                Assert.IsTrue(restoring.Wait(TimeSpan.FromSeconds(10)), "the first close never reached the restore");
                second = OnIsolatedThread(a.Dispose);
                competing = OnIsolatedThread(() => Open(new Probe(), 2, "competing").Dispose());
            }
            finally
            {
                resume.Set();
                firstJoined = first.Join(TimeSpan.FromSeconds(10));
            }

            Assert.IsTrue(firstJoined, "the first close's thread did not finish within 10 s");

            // The restore stays paused only while its wait lasts; if the wait expired before the second close and the
            // competing open ran, their results say nothing about the gate.
            Assert.IsFalse(Volatile.Read(ref restoreTimedOut), "synchronization timeout: the restore was not resumed within 10 s");
            Assert.IsNull(second, "the second close threw " + Describe(second));
            Assert.IsTrue(competing is InvalidOperationException, "an open during the restore: expected InvalidOperationException, got " + Describe(competing));
            Assert.IsNull(firstError, "the first close threw " + Describe(firstError));
            Assert.AreEqual(1, p.Restores);
            Assert.AreEqual(0, p.Value);
            Open(p, 3, "after").Dispose();
        }

        // A refusal is thrown after the gate's lock is released. In these two tests a caller's exception filter waits
        // for the scope being applied on another thread to finish opening, which needs the lock; thrown under the lock,
        // the filter would wait in vain for 5 s. The first refusal comes from an open, the second from closing the
        // scope outside the one being applied.
        [TestMethod, TestCategory("Gated")]
        public void RefusedOpenIsThrownAfterTheLockIsReleased()
            => RefusalIsThrownAfterTheLockIsReleased(outer => () => ConfigGate.Enter(() => { }, () => { }, "competing").Dispose());

        [TestMethod, TestCategory("Gated")]
        public void RefusedCloseIsThrownAfterTheLockIsReleased()
            => RefusalIsThrownAfterTheLockIsReleased(outer => outer.Dispose);

        [TestMethod, TestCategory("Gated")]
        public void FailedApplyLeavesTheGateFree()
        {
            var p = new Probe();
            Exception e = null;
            try
            {
                ConfigGate.Enter(() => throw new FormatException("apply failed"), () => { }, "bad");
            }
            catch (Exception x)
            {
                e = x;
            }

            Assert.IsTrue(e is FormatException, "expected FormatException, got " + Describe(e));
            var c = Open(p, 1, "c");
            c.Dispose();
            Assert.AreEqual(0, p.Value);
        }

        [TestMethod, TestCategory("Gated")]
        public void ScopeCannotBeOpenedFromInsideApply()
        {
            var p = new Probe();
            Exception inner = null;
            var a = Open(p, 1, "a");
            try
            {
                var b = ConfigGate.Enter(
                    () =>
                    {
                        try
                        {
                            ConfigGate.Enter(() => { }, () => { }, "inside apply").Dispose();
                        }
                        catch (Exception x)
                        {
                            inner = x;
                        }
                    },
                    () => { },
                    "b");
                b.Dispose();
            }
            finally
            {
                a.Dispose();
            }

            Assert.IsTrue(inner is InvalidOperationException, "expected InvalidOperationException, got " + Describe(inner));
            Assert.IsTrue(inner.Message.Contains("inside apply") && inner.Message.Contains("opened at b"), "the refusal must name both sites: " + inner.Message);
            Open(p, 2, "c").Dispose();
            Assert.AreEqual(0, p.Value);
        }

        [TestMethod, TestCategory("Gated")]
        public void OutOfOrderCloseRestoresEverythingThenThrows()
        {
            var p = new Probe();
            var q = new Probe();
            var a = Open(p, 1, "a");
            var b = Open(q, 2, "b");
            Exception e = null;
            try
            {
                a.Dispose();
            }
            catch (Exception x)
            {
                e = x;
            }

            int pValue = p.Value, qValue = q.Value, pRestores = p.Restores, qRestores = q.Restores;
            b.Dispose();
            a.Dispose();
            Assert.IsTrue(e is InvalidOperationException, "expected InvalidOperationException, got " + Describe(e));
            Assert.IsTrue(e.Message.Contains("opened at a") && e.Message.Contains(", at b"), "the error must name both sites: " + e.Message);
            Assert.AreEqual(0, pValue);
            Assert.AreEqual(0, qValue);
            Assert.AreEqual(1, pRestores);
            Assert.AreEqual(1, qRestores);
            Assert.AreEqual(1, q.Restores, "disposing B after its parent closed it must do nothing");
            Open(p, 3, "c").Dispose();
        }

        [TestMethod, TestCategory("Gated")]
        public void RestoreFailureStillRestoresTheRest()
        {
            var p = new Probe();
            var q = new Probe();
            var a = Open(p, 1, "a");
            var b = ConfigGate.Enter(() => q.Value = 2, () => throw new FormatException("restore failed"), "b");
            Exception e = null;
            try
            {
                a.Dispose();
            }
            catch (Exception x)
            {
                e = x;
            }

            int pValue = p.Value, pRestores = p.Restores;
            b.Dispose();
            Assert.IsTrue(e is AggregateException, "expected AggregateException, got " + Describe(e));
            var inner = ((AggregateException)e).InnerExceptions;
            Assert.IsTrue(inner.Any(x => x is FormatException) && inner.Any(x => x is InvalidOperationException), "expected the restore failure and the order error: " + e);
            Assert.AreEqual(0, pValue, "A was not restored after B's restore threw");
            Assert.AreEqual(1, pRestores);
            Open(p, 3, "c").Dispose();
            Assert.AreEqual(0, p.Value);
        }

        [TestMethod, TestCategory("Gated")]
        public void ScopeCannotBeOpenedFromInsideRestore()
        {
            var p = new Probe();
            Exception inner = null;
            var a = Open(p, 1, "a");
            try
            {
                ConfigGate.Enter(
                    () => { },
                    () =>
                    {
                        try
                        {
                            ConfigGate.Enter(() => { }, () => { }, "inside restore").Dispose();
                        }
                        catch (Exception x)
                        {
                            inner = x;
                        }
                    },
                    "b").Dispose();
            }
            finally
            {
                a.Dispose();
            }

            Assert.IsTrue(inner is InvalidOperationException, "expected InvalidOperationException, got " + Describe(inner));
            Assert.IsTrue(inner.Message.Contains("inside restore") && inner.Message.Contains("opened at b"), "the refusal must name both sites: " + inner.Message);
            Open(p, 2, "c").Dispose();
            Assert.AreEqual(0, p.Value);
        }

        [TestMethod, TestCategory("Gated")]
        public void LeakedScopesAreRestoredAndReported()
        {
            var order = new System.Collections.Generic.List<string>();
            var p = new Probe();
            var q = new Probe();
            var a = Open(p, 1, "leaked outer", order);
            var b = Open(q, 2, "leaked inner", order);
            Exception e = null;
            try
            {
                ConfigGate.CloseLeakedScopes("in this test");
            }
            catch (Exception x)
            {
                e = x;
            }

            // Captured before the handles are disposed, so the check itself must have restored them.
            int pValue = p.Value, qValue = q.Value, pRestores = p.Restores, qRestores = q.Restores;
            var restored = string.Join(",", order);
            b.Dispose();
            a.Dispose();
            Assert.IsTrue(e is InvalidOperationException, "expected InvalidOperationException, got " + Describe(e));
            Assert.IsTrue(e.Message.Contains("leaked outer") && e.Message.Contains("leaked inner"), "the report must name both sites: " + e.Message);
            Assert.AreEqual(0, pValue);
            Assert.AreEqual(0, qValue);
            Assert.AreEqual(1, pRestores);
            Assert.AreEqual(1, qRestores);
            Assert.AreEqual("leaked inner,leaked outer", restored, "the leak check must restore innermost first");
            Assert.AreEqual(1, q.Restores, "disposing a handle the leak check closed must do nothing");
            ConfigGate.CloseLeakedScopes("with nothing open");
        }

        [TestMethod, TestCategory("Gated")]
        public void LeakCheckAttemptsEveryRestore()
        {
            var p = new Probe();
            var a = Open(p, 1, "leaked outer");
            var b = ConfigGate.Enter(() => { }, () => throw new FormatException("restore failed"), "leaked inner");
            Exception e = null;
            try
            {
                ConfigGate.CloseLeakedScopes("in this test");
            }
            catch (Exception x)
            {
                e = x;
            }

            int pValue = p.Value, pRestores = p.Restores;
            b.Dispose();
            a.Dispose();
            Assert.IsTrue(e is InvalidOperationException, "expected InvalidOperationException, got " + Describe(e));
            Assert.IsTrue(e.InnerException is AggregateException agg && agg.InnerExceptions.Any(x => x is FormatException), "the restore failure must be reported: " + e);
            Assert.AreEqual(0, pValue, "the outer scope was not restored after the inner restore threw");
            Assert.AreEqual(1, pRestores);
        }

        [TestMethod, TestCategory("Gated")]
        public void BaseClassWithMemoryLeakDetectionChecksForLeakedScopesFirst()
        {
            bool applied = false;
            var fixture = new WithMemoryLeakDetection(new ConfigModifier().ChangeForTest(() => applied = true, () => { }));
            BaseSetupChecksForLeakedScopes(fixture.Setup, fixture.TearDown, nameof(WithMemoryLeakDetection), () => applied);
        }

        [TestMethod, TestCategory("Gated")]
        public void BaseClassWithoutMemoryLeakDetectionChecksForLeakedScopesFirst()
        {
            bool applied = false;
            var fixture = new WithoutMemoryLeakDetection(new ConfigModifier().ChangeForTest(() => applied = true, () => { }));
            BaseSetupChecksForLeakedScopes(fixture.Setup, fixture.TearDown, nameof(WithoutMemoryLeakDetection), () => applied);
        }

        // A test left a nested scope open and leaked a pooled batch. Closing the fixture's scope throws; the memory-leak
        // audit must still run, after the close, and the TearDown must report both failures. The fixture's scope turns
        // memory pooling off, under which the pools report no leak, so only an audit made after the close sees it.
        [TestMethod, TestCategory("Gated")]
        public void BaseClassWithMemoryLeakDetectionAuditsMemoryWhenItsCloseThrows()
        {
            Assert.IsFalse(Config.DisableMemoryPooling, "precondition: memory pooling is on");
            var fixture = new WithMemoryLeakDetection(new ConfigModifier().DisableMemoryPooling(true));
            fixture.Setup();
            var leftOpen = Open(new Probe(), 1, "left open by the test");
            MemoryManager.GetColumnPool<LeakMarker>().Get(out var leaked);
            bool shownBeforeClose = MemoryManager.Leaked().Any();
            Exception e = null;
            try
            {
                fixture.TearDown();
            }
            catch (Exception x)
            {
                e = x;
            }
            finally
            {
                leaked.Return();
                leftOpen.Dispose();
            }

            Assert.IsFalse(shownBeforeClose, "the leak showed while pooling was off, so the test cannot tell when the audit ran");
            Assert.IsTrue(e is AggregateException, "expected AggregateException, got " + Describe(e));
            var inner = ((AggregateException)e).InnerExceptions;
            Assert.IsTrue(inner.Any(x => x is InvalidOperationException && x.Message.Contains("left open by the test")), "the failed close must be reported: " + e);
            Assert.IsTrue(inner.Any(x => x is AssertFailedException && x.Message.Contains("Memory Leak!")), "the leak audit must run and be reported: " + e);
            Assert.IsFalse(MemoryManager.Leaked().Any(), "the test's own batch was not returned");
        }

        // The same failed close and leak, with a caller whose exception filter returns the batch. The audit must have
        // run before any caller's filter does, so the caller still gets both failures.
        [TestMethod, TestCategory("Gated")]
        public void BaseClassWithMemoryLeakDetectionAuditsBeforeACallersFilterRuns()
        {
            var fixture = new WithMemoryLeakDetection(new ConfigModifier());
            fixture.Setup();
            var leftOpen = Open(new Probe(), 1, "left open by the test");
            MemoryManager.GetColumnPool<LeakMarker>().Get(out var leaked);
            bool returned = false;
            bool ReturnTheBatch()
            {
                leaked.Return();
                returned = true;
                return true;
            }

            Exception e = null;
            try
            {
                fixture.TearDown();
            }
            catch (Exception x) when (ReturnTheBatch())
            {
                e = x;
            }
            finally
            {
                if (!returned)
                {
                    leaked.Return();
                }

                leftOpen.Dispose();
            }

            Assert.IsTrue(e is AggregateException, "expected both failures in an AggregateException, got " + Describe(e));
            Assert.IsFalse(MemoryManager.Leaked().Any(), "the test's own batch was not returned");
        }

        // The same failed close with no leak: the TearDown must still report the close.
        [TestMethod, TestCategory("Gated")]
        public void BaseClassWithMemoryLeakDetectionReportsItsFailedCloseWithoutALeak()
        {
            var fixture = new WithMemoryLeakDetection(new ConfigModifier());
            fixture.Setup();
            var leftOpen = Open(new Probe(), 1, "left open by the test");
            Exception e = null;
            try
            {
                fixture.TearDown();
            }
            catch (Exception x)
            {
                e = x;
            }
            finally
            {
                leftOpen.Dispose();
            }

            Assert.IsTrue(e is InvalidOperationException && e.Message.Contains("left open by the test"), "expected the failed close, got " + Describe(e));
        }

        [TestMethod, TestCategory("Gated")]
        public void ModifierRestoresARepeatedSettingToItsOriginal()
        {
            int original = Config.DataBatchSize;
            try
            {
                using (new ConfigModifier().DataBatchSize(original + 1).DataBatchSize(original + 2).Modify())
                {
                    Assert.AreEqual(original + 2, Config.DataBatchSize);
                }

                Assert.AreEqual(original, Config.DataBatchSize);
            }
            finally
            {
                Config.DataBatchSize = original;
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ModifierCanBeUsedAgainAndNestedInItself()
        {
            int original = Config.DataBatchSize;
            try
            {
                var modifier = new ConfigModifier().DataBatchSize(original + 7);
                using (modifier.Modify())
                {
                    using (modifier.Modify())
                    {
                        Assert.AreEqual(original + 7, Config.DataBatchSize);
                    }

                    Assert.AreEqual(original + 7, Config.DataBatchSize);
                }

                Assert.AreEqual(original, Config.DataBatchSize);
                using (modifier.Modify())
                {
                    Assert.AreEqual(original + 7, Config.DataBatchSize);
                }

                Assert.AreEqual(original, Config.DataBatchSize);
            }
            finally
            {
                Config.DataBatchSize = original;
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ModifierUndoesAPartialApply()
        {
            int original = Config.DataBatchSize;
            try
            {
                // Two changes to one setting before the failing one: only an undo in reverse order gets back to the
                // original.
                var modifier = new ConfigModifier().DataBatchSize(original + 3).DataBatchSize(original + 6)
                    .ChangeForTest(() => throw new FormatException("change failed"), () => { });
                Exception e = null;
                try
                {
                    modifier.Modify().Dispose();
                }
                catch (Exception x)
                {
                    e = x;
                }

                Assert.IsTrue(e is FormatException, "expected FormatException, got " + Describe(e));
                Assert.AreEqual(original, Config.DataBatchSize, "the changes made before the failing one were not undone in reverse order");
                Open(new Probe(), 1, "after").Dispose();
            }
            finally
            {
                Config.DataBatchSize = original;
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ModifierAttemptsEveryUndo()
        {
            int original = Config.DataBatchSize;
            try
            {
                var modifier = new ConfigModifier().DataBatchSize(original + 4)
                    .ChangeForTest(() => { }, () => throw new FormatException("first undo failed"))
                    .ChangeForTest(() => { }, () => throw new ArgumentException("second undo failed"));
                var scope = modifier.Modify();
                Assert.AreEqual(original + 4, Config.DataBatchSize);
                Exception e = null;
                try
                {
                    scope.Dispose();
                }
                catch (Exception x)
                {
                    e = x;
                }

                Assert.IsTrue(e is AggregateException, "expected AggregateException, got " + Describe(e));
                var inner = ((AggregateException)e).Flatten().InnerExceptions;
                Assert.IsTrue(inner.Any(x => x is FormatException) && inner.Any(x => x is ArgumentException), "both undo failures must be reported: " + e);
                Assert.AreEqual(original, Config.DataBatchSize, "an undo after the failing ones was skipped");
            }
            finally
            {
                Config.DataBatchSize = original;
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ModifierReportsAnUndoThatFailsDuringRollback()
        {
            int original = Config.DataBatchSize;
            try
            {
                var modifier = new ConfigModifier().DataBatchSize(original + 2)
                    .ChangeForTest(() => { }, () => throw new ArgumentException("undo failed"))
                    .ChangeForTest(() => throw new FormatException("change failed"), () => { });
                Exception e = null;
                try
                {
                    modifier.Modify().Dispose();
                }
                catch (Exception x)
                {
                    e = x;
                }

                Assert.IsTrue(e is AggregateException, "expected AggregateException, got " + Describe(e));
                var inner = ((AggregateException)e).InnerExceptions;
                Assert.IsTrue(inner.Any(x => x is FormatException) && inner.Any(x => x is ArgumentException), "the failed change and the failed undo must both be reported: " + e);
                Assert.AreEqual(original, Config.DataBatchSize, "the undo after the failing one was skipped");
                Open(new Probe(), 1, "after").Dispose();
            }
            finally
            {
                Config.DataBatchSize = original;
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ModifierRecordsWhereItWasCalled()
        {
            int original = Config.DataBatchSize;
            var (scope, line) = (new ConfigModifier().DataBatchSize(original + 5).Modify(), CallerLine());
            Exception e = null;
            try
            {
                ConfigGate.CloseLeakedScopes("in this test");
            }
            catch (Exception x)
            {
                e = x;
            }
            finally
            {
                scope.Dispose();
                Config.DataBatchSize = original;
            }

            Assert.IsTrue(e is InvalidOperationException, "expected InvalidOperationException, got " + Describe(e));
            Assert.IsTrue(e.Message.Contains("ConfigGateTests.cs:" + line), "the site must name this file and line " + line + ": " + e.Message);
        }

        private static void RefusalIsThrownAfterTheLockIsReleased(Func<IDisposable, Action> competingFor)
        {
            var p = new Probe();
            var outer = Open(new Probe(), 1, "outer");
            var competing = competingFor(outer);
            using var applying = new ManualResetEventSlim();
            using var refused = new ManualResetEventSlim();
            using var opened = new ManualResetEventSlim();
            IDisposable a = null;
            Exception workerError = null;
            var worker = new Thread(() =>
            {
                try
                {
                    a = ConfigGate.Enter(
                        () =>
                        {
                            p.Value = 1;
                            applying.Set();
                            refused.Wait(TimeSpan.FromSeconds(10));
                        },
                        () => p.Value = 0,
                        "a");
                    opened.Set();
                }
                catch (Exception x)
                {
                    workerError = x;
                }
            })
            {
                IsBackground = true,
            };
            bool openedDuringFilter = false;
            Func<bool> filter = () =>
            {
                refused.Set();
                openedDuringFilter = opened.Wait(TimeSpan.FromSeconds(5));
                return true;
            };
            Exception e = null;
            bool workerJoined = false;
            worker.Start();
            try
            {
                Assert.IsTrue(applying.Wait(TimeSpan.FromSeconds(10)), "the first scope never started applying: " + Describe(workerError));
                try
                {
                    competing();
                }
                catch (InvalidOperationException x) when (filter())
                {
                    e = x;
                }
            }
            finally
            {
                refused.Set();
                workerJoined = worker.Join(TimeSpan.FromSeconds(10));
                if (workerJoined)
                {
                    // Only once the worker has finished: until then its scope may still be applying, and closing the
                    // outer scope would be refused and hide the timeout. If it has not, the class cleanup reports it.
                    a?.Dispose();
                    outer.Dispose();
                }
            }

            Assert.IsTrue(workerJoined, "the worker did not finish within 10 s");
            Assert.IsNull(workerError, "the worker's open threw " + Describe(workerError));
            Assert.IsTrue(e is InvalidOperationException, "expected the competing call to be refused, got " + Describe(e));
            Assert.IsTrue(openedDuringFilter, "the refusal was thrown while the gate's lock was held");
            Assert.AreEqual(0, p.Value);
        }

        private static IDisposable Open(Probe p, int value, string site, System.Collections.Generic.List<string> order = null)
        {
            int saved = 0;
            return ConfigGate.Enter(
                () =>
                {
                    saved = p.Value;
                    p.Value = value;
                },
                () =>
                {
                    p.Value = saved;
                    p.Restores++;
                    order?.Add(site);
                },
                site);
        }

        // A scope leaked by an earlier test is open when a base class's Setup runs: Setup must restore it and throw,
        // naming its site and the class, before it opens its own scope (its modifier's change must not have run).
        private static void BaseSetupChecksForLeakedScopes(Action setup, Action tearDown, string name, Func<bool> ownScopeApplied)
        {
            var p = new Probe();
            var leaked = Open(p, 1, "leaked by an earlier test");
            Exception e = null;
            try
            {
                setup();
            }
            catch (Exception x)
            {
                e = x;
            }

            int pValue = p.Value, pRestores = p.Restores;
            bool applied = ownScopeApplied();
            try
            {
                if (e == null)
                {
                    tearDown();
                }
            }
            finally
            {
                leaked.Dispose();
            }

            Assert.IsTrue(e is InvalidOperationException, name + ".Setup: expected InvalidOperationException, got " + Describe(e));
            Assert.IsTrue(e.Message.Contains("leaked by an earlier test") && e.Message.Contains(name), "the report must name the site and the class: " + e.Message);
            Assert.IsFalse(applied, name + ".Setup opened its own scope before checking for leaked scopes");
            Assert.AreEqual(0, pValue);
            Assert.AreEqual(1, pRestores);
        }

        private static int CallerLine([CallerLineNumber] int line = 0) => line;

        // Runs the action on a new thread that inherits no async-flow state, and returns what it threw. Fails the test if
        // the thread has not finished within 10 s; the bound guards against hangs and measures nothing.
        private static Exception OnIsolatedThread(Action action)
        {
            Exception caught = null;
            Thread thread;
            using (ExecutionContext.SuppressFlow())
            {
                thread = new Thread(() =>
                {
                    try
                    {
                        action();
                    }
                    catch (Exception e)
                    {
                        caught = e;
                    }
                })
                {
                    IsBackground = true,
                };
                thread.Start();
            }

            if (!thread.Join(TimeSpan.FromSeconds(10)))
            {
                Assert.Fail("an action on another thread did not finish within 10 s");
            }

            return caught;
        }

        private static string Describe(Exception e) => e == null ? "no exception" : e.GetType().Name + ": " + e.Message;

        private sealed class Probe
        {
            public int Value;
            public int Restores;
        }

        // Only the memory-leak test takes batches from this type's column pool.
        private sealed class LeakMarker
        {
        }

        private sealed class WithMemoryLeakDetection : TestWithConfigSettingsAndMemoryLeakDetection
        {
            public WithMemoryLeakDetection(ConfigModifier modifier)
                : base(modifier)
            {
            }
        }

        private sealed class WithoutMemoryLeakDetection : TestWithConfigSettingsWithoutMemoryLeakDetection
        {
            public WithoutMemoryLeakDetection(ConfigModifier modifier)
                : base(modifier)
            {
            }
        }
    }
}
