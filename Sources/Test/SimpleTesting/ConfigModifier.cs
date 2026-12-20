// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Microsoft.StreamProcessing
{
    // ConfigModifier changes several Config values at once and puts them back when the scope it returns is
    // disposed. Scopes go on ConfigGate's process-wide stack: a scope opened while another is open nests inside it.
    //
    // Usage:
    //
    // using(new ConfigModifier().ForceRowBasedExecution(true).DataBatchSize(100).Modify())
    // {
    //     // your Trill code here...
    // }
    //
    // or alternatively split var d = ...Modify() and d.Dispose() into test setup and cleanup
    // correspondingly; any thread may dispose. Always call Dispose(): the next test using a base class
    // checks for leaked scopes and, unless an apply or a restore is under way, attempts their restore and
    // reports them.
    //
    // Config is static, so these scopes are sound only while tests run one at a time; SimpleTesting
    // declares [assembly: DoNotParallelize] for that reason.
    internal sealed class ConfigModifier
    {
        // collection of Config modifications
        private readonly List<IGatedModification> modifications = new List<IGatedModification>();

        public ConfigModifier GeneratedCodePath(string value)
        {
            this.modifications.Add(GatedModification<string>.Create(
                value,
                v =>
                {
                    var old = Config.GeneratedCodePath;
                    Config.GeneratedCodePath = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier MapArity(int value)
        {
            this.modifications.Add(GatedModification<int>.Create(
                value,
                v =>
                {
                    var old = Config.MapArity;
                    Config.MapArity = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier ReduceArity(int value)
        {
            this.modifications.Add(GatedModification<int>.Create(
                value,
                v =>
                {
                    var old = Config.ReduceArity;
                    Config.ReduceArity = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier ForceRowBasedExecution(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.ForceRowBasedExecution;
                    Config.ForceRowBasedExecution = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier AllowFloatingReorderPolicy(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.AllowFloatingReorderPolicy;
                    Config.AllowFloatingReorderPolicy = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier DeterministicWithinTimestamp(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.DeterministicWithinTimestamp;
                    Config.DeterministicWithinTimestamp = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier ClearColumnsOnReturn(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.ClearColumnsOnReturn;
                    Config.ClearColumnsOnReturn = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier DisableMemoryPooling(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.DisableMemoryPooling;
                    Config.DisableMemoryPooling = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier DataBatchSize(int value)
        {
            this.modifications.Add(GatedModification<int>.Create(
                value,
                v =>
                {
                    var old = Config.DataBatchSize;
                    Config.DataBatchSize = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier ArraySegmentFlush(bool value, int minRows = 1, TimeSpan? maxAge = null)
        {
            this.modifications.Add(GatedModification<(bool, int, TimeSpan)>.Create(
                (value, minRows, maxAge ?? TimeSpan.MaxValue),
                v =>
                {
                    var old = (Config.ArraySegmentFlush, Config.ArraySegmentFlushMinRows, Config.ArraySegmentFlushMaxAge);
                    (Config.ArraySegmentFlush, Config.ArraySegmentFlushMinRows, Config.ArraySegmentFlushMaxAge) = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier UseMultiString(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.UseMultiString;
                    Config.UseMultiString = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier IngressSortingTechnique(SortingTechnique value)
        {
            this.modifications.Add(GatedModification<SortingTechnique>.Create(
                value,
                v =>
                {
                    var old = Config.IngressSortingTechnique;
                    Config.IngressSortingTechnique = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier MultiStringTransforms(Config.CodegenOptions.MultiStringFlags value)
        {
            this.modifications.Add(GatedModification<Config.CodegenOptions.MultiStringFlags>.Create(
                value,
                v =>
                {
                    var old = Config.MultiStringTransforms;
                    Config.MultiStringTransforms = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier DefaultScheduler(StreamScheduler value)
        {
            this.modifications.Add(GatedModification<StreamScheduler>.Create(
                value,
                v =>
                {
                    var old = Config.StreamScheduler;
                    old?.Stop();
                    Config.StreamScheduler = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier GenerateDebugInfo(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.CodegenOptions.GenerateDebugInfo;
                    Config.CodegenOptions.GenerateDebugInfo = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier BreakIntoCodeGen(Config.CodegenOptions.DebugFlags value)
        {
            this.modifications.Add(GatedModification<Config.CodegenOptions.DebugFlags>.Create(
                value,
                v =>
                {
                    var old = Config.CodegenOptions.BreakIntoCodeGen;
                    Config.CodegenOptions.BreakIntoCodeGen = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier DontFallBackToRowBasedExecution(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.CodegenOptions.DontFallBackToRowBasedExecution;
                    Config.CodegenOptions.DontFallBackToRowBasedExecution = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier SuperStrictColumnar(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.CodegenOptions.SuperStrictColumnar;
                    Config.CodegenOptions.SuperStrictColumnar = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier CodeGenAfa(bool value)
        {
            this.modifications.Add(GatedModification<bool>.Create(
                value,
                v =>
                {
                    var old = Config.CodegenOptions.CodeGenAfa;
                    Config.CodegenOptions.CodeGenAfa = v;
                    return old;
                }));
            return this;
        }

        public ConfigModifier SerializationCompressionLevel(SerializationCompressionLevel value)
        {
            this.modifications.Add(GatedModification<SerializationCompressionLevel>.Create(
                value,
                v =>
                {
                    var old = Config.SerializationCompressionLevel;
                    Config.SerializationCompressionLevel = v;
                    return old;
                }));
            return this;
        }

        // A change made by the test given, for tests of this class only (for example one whose apply throws).
        internal ConfigModifier ChangeForTest(Action apply, Action undo)
        {
            this.modifications.Add(new CallbackModification(apply, undo));
            return this;
        }

        // Applies the changes, as they stand when Modify is called, through ConfigGate, and returns the scope that
        // undoes them. Each call keeps its own undo actions, so one ConfigModifier can be used again or nested, except
        // where its scheduler options prevent it:
        // - StreamScheduler.OwnedThreads starts its threads before the gate admits the scope. If the gate refuses the
        //   open, ConfigModifier does not stop those threads; a caller that passed the scheduler without keeping a
        //   reference to it has no way to stop it.
        // - Applying or undoing a DefaultScheduler change stops the current scheduler, if any. If an outer scope's
        //   StreamScheduler.OwnedThreads scheduler is current, an inner DefaultScheduler scope stops it on entry and
        //   restores it, still stopped, on exit. This happens even if another modifier opens the inner scope. A modifier
        //   that sets DefaultScheduler to a StreamScheduler.OwnedThreads scheduler is for one use only: do not open it
        //   again or nest it inside itself.
        // - Undoing a MapArity or ReduceArity change puts the number back but not the scheduler object: Config's arity
        //   setters build a new scheduler and do not stop the one they replace.
        // - Before this class moved here, it undid changes in apply order. It now undoes them in reverse order, which
        //   changes the result of closing a scope that combines an arity change with a DefaultScheduler change. Starting
        //   from the null scheduler:
        //   - MapArity(2) then DefaultScheduler(StreamScheduler.Null()) used to leave a stopped two-thread scheduler
        //     installed. Closing the scope now leaves a new, running one-thread scheduler installed.
        //   - MapArity(1) then DefaultScheduler(StreamScheduler.OwnedThreads(2)) used to leave the owned scheduler
        //     running. Closing the scope now stops the owned scheduler. Both versions restore the null scheduler.
        // If a change throws, an undo is attempted for each change already made, in reverse order; the failed scope is
        // removed, and any scope outside it stays open. Closing the scope undoes the changes in reverse order, so two
        // changes to one setting restore its original value. Every undo is attempted even if one throws; the failures
        // are reported together.
        public IDisposable Modify([CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            var changes = this.modifications.ToArray();
            var undos = new List<Action>(changes.Length);
            return ConfigGate.Enter(
                () =>
                {
                    try
                    {
                        foreach (var change in changes)
                            undos.Add(change.Apply());
                    }
                    catch (Exception e)
                    {
                        var failures = UndoAll(undos);
                        if (failures.Count == 0)
                            throw;
                        failures.Insert(0, e);
                        throw new AggregateException("Applying Config changes failed, and undoing the changes already made failed too.", failures);
                    }
                },
                () =>
                {
                    var failures = UndoAll(undos);
                    if (failures.Count > 0)
                        throw new AggregateException("Restoring Config failed for some changes; every change was attempted.", failures);
                },
                System.IO.Path.GetFileName(file) + ":" + line);
        }

        private static List<Exception> UndoAll(List<Action> undos)
        {
            var failures = new List<Exception>();
            for (int i = undos.Count - 1; i >= 0; i--)
            {
                try
                {
                    undos[i]();
                }
                catch (Exception e)
                {
                    failures.Add(e);
                }
            }

            return failures;
        }

        private interface IGatedModification
        {
            // Makes the change and returns the action that undoes it.
            Action Apply();
        }

        private sealed class GatedModification<T> : IGatedModification
        {
            private T newValue;
            private Func<T, T> modifier;

            // modifier sets a value and returns the value it replaced.
            public static GatedModification<T> Create(T newValue, Func<T, T> modifier)
                => new GatedModification<T>
                {
                    newValue = newValue,
                    modifier = modifier
                };

            public Action Apply()
            {
                var old = this.modifier(this.newValue);
                return () => this.modifier(old);
            }
        }

        private sealed class CallbackModification : IGatedModification
        {
            private readonly Action apply;
            private readonly Action undo;

            public CallbackModification(Action apply, Action undo)
            {
                this.apply = apply;
                this.undo = undo;
            }

            public Action Apply()
            {
                this.apply();
                return this.undo;
            }
        }
    }
}
