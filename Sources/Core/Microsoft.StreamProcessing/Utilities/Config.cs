// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Reflection;
using System.Threading;

namespace Microsoft.StreamProcessing
{
    /// <summary>
    /// Choices for what technique should be used at data ingress for sorting any out-of-order data.
    /// </summary>
    public enum SortingTechnique
    {
        /// <summary>
        /// Specifies that the query processor should use a priority queue to sort out-of-order data.
        /// </summary>
        PriorityQueue,

        /// <summary>
        /// Specifies that the query processor should use the impatience sort method to sort out-of-order data.
        /// </summary>
        ImpatienceSort
    }

    [Flags]
    internal enum SerializationCompressionLevel
    {
        None = 0,
        CharArrayToUTF8 = 1,
    }

    /// <summary>
    /// Static class that holds all user configuration settings.
    /// </summary>
    public static class Config
    {
        private static bool forceRowBasedExecution = false;
        private static bool allowFloatingReorderPolicy = false;

        private static bool clearColumnsOnReturn = false;
        private static bool disableMemoryPooling = false;
        private static int dataBatchSize = 80000;
        private static bool useMultiString = false;
        private static SortingTechnique ingressSortingTechnique = SortingTechnique.ImpatienceSort;
        private static CodegenOptions.MultiStringFlags useMultiStringTransforms = CodegenOptions.MultiStringFlags.None;
        private static StreamScheduler streamScheduler = StreamScheduler.Null();
        private static bool deterministicWithinTimestamp = true;
        private static SerializationCompressionLevel serializationCompressionLevel = SerializationCompressionLevel.None;
        private static int aggregateHashTableInitSize = 1;
        private static string generatedCodePath = "Generated";

        /// <summary>
        /// The file system location to which any generated code artifacts should be stored.
        /// </summary>
        public static string GeneratedCodePath
        {
            get => generatedCodePath;
            set
            {
                TraceConfigChanges("GeneratedCodePath", generatedCodePath, value);
                generatedCodePath = value;
            }
        }

        /// <summary>
        /// Number of mapper threads created by map-reduce. One implies no thread creation (work on user thread).
        /// </summary>
        internal static int MapArity
        {
            get => streamScheduler.scheduler.MapArity;
            set
            {
                if (value == 1 && (streamScheduler.scheduler.ReduceArity == 1))
                {
                    if ((streamScheduler.scheduler as NullScheduler) == null)
                    {
                        var newScheduler = StreamScheduler.Null();
                        TraceConfigChanges("MapArity", streamScheduler.scheduler.MapArity, newScheduler.scheduler.MapArity);
                        streamScheduler = newScheduler;
                    }
                }
                else
                {
                    var newScheduler = StreamScheduler.OwnedThreads(value);
                    TraceConfigChanges("MapArity", streamScheduler.scheduler.MapArity, newScheduler.scheduler.MapArity);
                    streamScheduler = newScheduler;
                }
            }
        }

        /// <summary>
        /// Number of reducer threads created by map-reduce. One implies no thread creation (work on user thread).
        /// </summary>
        internal static int ReduceArity
        {
            get => streamScheduler.scheduler.ReduceArity;
            set
            {
                if (value == 1 && (streamScheduler.scheduler.MapArity == 1))
                {
                    if ((streamScheduler.scheduler as NullScheduler) == null)
                    {
                        var newScheduler = StreamScheduler.Null();
                        TraceConfigChanges("ReduceArity", streamScheduler.scheduler.ReduceArity, newScheduler.scheduler.ReduceArity);
                        streamScheduler = newScheduler;
                    }
                }
                else
                {
                    var newScheduler = StreamScheduler.OwnedThreads(value);
                    TraceConfigChanges("ReduceArity", streamScheduler.scheduler.ReduceArity, newScheduler.scheduler.ReduceArity);
                    streamScheduler = newScheduler;
                }
            }
        }

        /// <summary>
        /// Use the row-based implementation of every operator. No code generation.
        /// </summary>
        public static bool ForceRowBasedExecution
        {
            get => forceRowBasedExecution;
            set
            {
                TraceConfigChanges("ForceRowBasedExecution", forceRowBasedExecution, value);
                forceRowBasedExecution = value;
            }
        }

        private static Action<RowModeReport> rowModeReporter;
        private static long rowModeReporterFailures;

        /// <summary>
        /// Called each time an operator falls back to row mode because it cannot run columnar.
        /// It is called on the thread that builds or subscribes to the query, at the moment the
        /// operator decides, and never while data flows. It is process-wide: it sees reports from
        /// every query, and may be called on several threads at once.
        /// </summary>
        /// <remarks>
        /// There is one report for each decision, with no deduplication: a query built twice reports
        /// twice. Map-reduce builds its query once in its constructor and again at Subscribe, and
        /// Multicast builds its selector once to derive the stream's properties, so each of those
        /// builds reports. No reports are made when <see cref="ForceRowBasedExecution"/> is set.
        /// A shuffle with more than one reduce branch reports at Subscribe, but still advertises a
        /// columnar stream to the operators after it. An exception thrown by the hook is caught and
        /// counted in <see cref="RowModeReporterFailures"/>, and the query is built as usual.
        /// </remarks>
        public static Action<RowModeReport> RowModeReporter
        {
            get => Volatile.Read(ref rowModeReporter);
            set => Volatile.Write(ref rowModeReporter, value);
        }

        /// <summary>
        /// The number of exceptions thrown by <see cref="RowModeReporter"/>, which are caught so that
        /// the query is still built.
        /// </summary>
        public static long RowModeReporterFailures => Interlocked.Read(ref rowModeReporterFailures);

        internal static void CountRowModeReporterFailure() => Interlocked.Increment(ref rowModeReporterFailures);

        private static Action<Exception> schedulerErrorReporter;
        private static long schedulerErrorReporterFailures;

        /// <summary>
        /// Called with an exception that escapes on a thread owned by <see cref="StreamScheduler.OwnedThreads"/>
        /// while the scheduler passes an error on: an exception thrown by the observer's own OnError, or by an
        /// operator's OnError or OnCompleted on that path. Opt-in: when it is not set, the exception is rethrown and
        /// stays unhandled, and the process ends, as for any unhandled exception on a thread.
        /// </summary>
        /// <remarks>
        /// It is called on the scheduler thread, after the exception has left the operators, and may be called on
        /// several threads at once. The scheduler thread then goes on with its other work. An exception thrown by
        /// the hook is caught and counted in an internal counter; unlike <see cref="RowModeReporterFailures"/>, the
        /// count is not public. Keep the hook short and non-blocking: it runs inline on the scheduler thread, so a
        /// hook that blocks holds up that thread's other work and the scheduler's shutdown. It is process-wide, not
        /// per query.
        /// </remarks>
        public static Action<Exception> SchedulerErrorReporter
        {
            get => Volatile.Read(ref schedulerErrorReporter);
            set => Volatile.Write(ref schedulerErrorReporter, value);
        }

        internal static long SchedulerErrorReporterFailures => Interlocked.Read(ref schedulerErrorReporterFailures);

        // Passes an exception that escaped on a scheduler thread to the hook. Returns false if no hook is set, so that
        // the exception goes on as before. Never throws.
        internal static bool ReportSchedulerError(Exception error)
        {
            var reporter = SchedulerErrorReporter;
            if (reporter == null) return false;
            try
            {
                reporter(error);
            }
            catch (Exception)
            {
                Interlocked.Increment(ref schedulerErrorReporterFailures);
            }

            return true;
        }

        /// <summary>
        /// Allow the reorder policy to be applied later in the query than the ingress site, or possibly not at all if it is not required by the query.
        /// </summary>
        public static bool AllowFloatingReorderPolicy
        {
            get => allowFloatingReorderPolicy;
            set
            {
                TraceConfigChanges("AllowFloatingReorderPolicy", allowFloatingReorderPolicy, value);
                allowFloatingReorderPolicy = value;
            }
        }

        /// <summary>
        /// Multi-input operators are made deterministic within the same timestamp. Currently only done for union.
        /// </summary>
        public static bool DeterministicWithinTimestamp
        {
            get => deterministicWithinTimestamp;
            set
            {
                TraceConfigChanges("DeterministicWithinTimestamp", deterministicWithinTimestamp, value);
                deterministicWithinTimestamp = value;
            }
        }

        /// <summary>
        /// Clear (zero out) columns before returning them to a pool
        /// </summary>
        public static bool ClearColumnsOnReturn
        {
            get => clearColumnsOnReturn;
            set
            {
                TraceConfigChanges("ClearColumnsOnReturn", clearColumnsOnReturn, value);
                clearColumnsOnReturn = value;
            }
        }

        /// <summary>
        /// Disable Trill's memory pooling functionality
        /// </summary>
        public static bool DisableMemoryPooling
        {
            get => disableMemoryPooling;
            set
            {
                TraceConfigChanges("DisableMemoryPooling", disableMemoryPooling, value);
                disableMemoryPooling = value;
            }
        }

        /// <summary>
        /// Maximum number of tuples in each DataBatch message.
        /// </summary>
        public static int DataBatchSize
        {
            get => dataBatchSize;
            set
            {
                // Needs to be non-zero
                Contract.Requires(value > 0);

                TraceConfigChanges("DataBatchSize", dataBatchSize, value);
                dataBatchSize = value;
            }
        }

        /// <summary>
        /// When set, the array ingresses flush at the end of each array segment once the batch holds
        /// <see cref="ArraySegmentFlushMinRows"/> rows or has been open for <see cref="ArraySegmentFlushMaxAge"/>.
        /// Internal and off by default until it has been measured.
        /// </summary>
        internal static bool ArraySegmentFlush { get; set; }

        /// <summary>
        /// The rows a batch must hold for a segment-end flush when <see cref="ArraySegmentFlush"/> is set.
        /// </summary>
        internal static int ArraySegmentFlushMinRows { get; set; } = 1;

        /// <summary>
        /// The age at which a non-empty batch is flushed at a segment end when <see cref="ArraySegmentFlush"/> is set.
        /// </summary>
        internal static TimeSpan ArraySegmentFlushMaxAge { get; set; } = TimeSpan.MaxValue;

        /// <summary>
        /// Optimize strings in generated batches.
        /// </summary>
        internal static bool UseMultiString
        {
            get => useMultiString;
            set
            {
                TraceConfigChanges("UseMultiString", useMultiString, value);
                useMultiString = value;
            }
        }

        /// <summary>
        /// Choose sorting technique to use an ingress
        /// </summary>
        public static SortingTechnique IngressSortingTechnique
        {
            get => ingressSortingTechnique;
            set
            {
                TraceConfigChanges("IngressSortingTechnique", ingressSortingTechnique, value);
                ingressSortingTechnique = value;
            }
        }

        /// <summary>
        /// Whenever possible, transform method calls on strings into operations on MultiStrings.
        /// In effect only if UseMultiString is true.
        /// </summary>
        internal static CodegenOptions.MultiStringFlags MultiStringTransforms
        {
            get => useMultiStringTransforms;
            set
            {
                TraceConfigChanges("MultiStringTransforms", useMultiStringTransforms, value);
                useMultiStringTransforms = value;
            }
        }

        /// <summary>
        /// Change the scheduler used to run Trill using multiple cores.
        /// </summary>
        /// <remarks>
        /// Assigning a new scheduler does not stop the one it replaces. Call <see cref="StreamScheduler.Stop"/> on a
        /// scheduler from <see cref="StreamScheduler.OwnedThreads"/> before replacing it, and before the program exits,
        /// or its threads keep the process alive.
        /// </remarks>
        public static StreamScheduler StreamScheduler
        {
            get => streamScheduler;
            set
            {
                TraceConfigChanges("Scheduler", SchedToStr(streamScheduler.scheduler), SchedToStr(value?.scheduler));
                streamScheduler = value;
            }
        }

        /// <summary>
        /// What size to initialize hash tables to.
        /// </summary>
        internal static int AggregateHashTableInitSize
        {
            get => aggregateHashTableInitSize;
            set
            {
                TraceConfigChanges("AggregateHashTableInitSize", aggregateHashTableInitSize, value);
                aggregateHashTableInitSize = value;
            }
        }

        /// <summary>
        /// Compression level used in serialization.
        /// </summary>
        internal static SerializationCompressionLevel SerializationCompressionLevel
        {
            get => serializationCompressionLevel;
            set
            {
                TraceConfigChanges("SerializationCompressionLevel", serializationCompressionLevel, value);
                serializationCompressionLevel = value;
            }
        }

        /// <summary>
        /// A place to organize all codegen related options
        /// </summary>
        internal static class CodegenOptions
        {
#if DEBUG
            private static bool generateDebugInfo = true;
#else
            private static bool generateDebugInfo = false;
#endif
            private static DebugFlags breakIntoCodeGen = DebugFlags.None;
            private static bool dontFallBackToRowBasedExecution = false;
            private static bool superStrictColumnar = false;
            private static bool codeGenAfa = true;

            /// <summary>
            /// When true then generate debugging information for the generated code.
            /// The default for Debug builds of Trill is to generate debugging information.
            /// The default for Release builds of Trill is not generate debugging information.
            /// </summary>
            public static bool GenerateDebugInfo
            {
                get => generateDebugInfo;
                set
                {
                    TraceConfigChanges("GenerateDebugInfo", generateDebugInfo, value);
                    generateDebugInfo = value;
                }
            }

            [Flags]
            public enum DebugFlags
            {
                None = 0,
                Batches = 1,
                Operators = 2,
            }

            [Flags]
            public enum MultiStringFlags
            {
                None = 0,
                Wrappers = 1,
                VectorOperations = 2,
            }

            /// <summary>
            /// When true and in Debug builds, code gen operators will break into
            /// the debugger the first time the code gen'ed class gets loaded.
            /// This allows developers to put breakpoints into interesting places
            /// in the code.
            /// </summary>
            public static DebugFlags BreakIntoCodeGen
            {
                get => breakIntoCodeGen;
                set
                {
                    TraceConfigChanges("BreakIntoCodeGen", breakIntoCodeGen, value);
                    breakIntoCodeGen = value;
                }
            }

            /// <summary>
            /// FOR TEST USE ONLY!
            /// When ForceRowBasedExecution is true, this flag is ignored.
            /// When it is false, then the code generation will not fall back
            /// to row-based execution, but instead will throw an (uncaught)
            /// exception. Useful to make sure that tests that are intended to
            /// work in columnar actually do.
            /// </summary>
            internal static bool DontFallBackToRowBasedExecution
            {
                get => dontFallBackToRowBasedExecution;
                set
                {
                    TraceConfigChanges("DontFallBackToRowBasedExecution", dontFallBackToRowBasedExecution, value);
                    dontFallBackToRowBasedExecution = value;
                }
            }

            /// <summary>
            /// FOR TEST USE ONLY!
            /// When ForceRowBasedExecution is true, this flag is ignored.
            /// When it is false, then the code generation will not use
            /// any compiled lambdas, but will insist on inlining all of
            /// them, e.g. in aggregates. Otherwise it will throw an
            /// (uncaught) exception.
            /// Useful to make sure that tests that are intended to
            /// work in columnar actually do.
            /// </summary>
            internal static bool SuperStrictColumnar
            {
                get => superStrictColumnar;
                set
                {
                    TraceConfigChanges("SuperStrictColumnar", superStrictColumnar, value);
                    superStrictColumnar = value;
                }
            }

            /// <summary>
            /// When CodeGenAfa is true, then the code generation will be used
            /// for the pattern matching API. Default: true
            /// </summary>
            internal static bool CodeGenAfa
            {
                get => codeGenAfa;
                set
                {
                    TraceConfigChanges("CodeGenAfa", codeGenAfa, value);
                    codeGenAfa = value;
                }
            }

        }

        [Conditional("DEBUG")]
        private static void TraceConfigChanges<T>(string name, T from, T to)
        {
            // Change to false to disable tracing Config values tracing.
            if (true)
            {
                if (typeof(IInternalScheduler).GetTypeInfo().IsAssignableFrom(typeof(T)))
                {
                    var fromSch = (IInternalScheduler)from;
                    var toSch = (IInternalScheduler)to;
                    Debug.WriteLine("### Config: '{0}' {1} -> {2}", name,
                        SchedToStr(fromSch), SchedToStr(toSch));
                }
                else
                {
                    Debug.WriteLine("### Config: '{0}' {1} -> {2}", name, from, to);
                }
            }
        }

        private static string SchedToStr(IInternalScheduler sch)
            => sch == null
                ? "NULL"
                : string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "{0}(Map:{1}, Reduce:{2})", sch.GetType().Name, sch.MapArity, sch.ReduceArity);

        /// <summary>
        /// Provides a string representation of the configuration settings.
        /// </summary>
        /// <returns>A string representation of the configuration settings.</returns>
        public static string Describe()
            => new
            {
                MapArity,
                ReduceArity,
                ForceRowBasedExecution,
                DeterministicWithinTimestamp,
                ClearColumnsOnReturn,
                DisableMemoryPooling,
                DataBatchSize,
                UseMultiString,
                IngressSortingTechnique,
                MultiStringTransforms,
                Scheduler = SchedToStr(StreamScheduler.scheduler),
                GeneratedCodePath,
                CodegenOptions.GenerateDebugInfo,
                CodegenOptions.BreakIntoCodeGen,
                CodegenOptions.DontFallBackToRowBasedExecution,
                CodegenOptions.SuperStrictColumnar,
                CodegenOptions.CodeGenAfa,
            }.ToString();
    }
}
