// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Diagnostics.Contracts;

namespace Microsoft.StreamProcessing
{
    public static partial class Streamable
    {
        /// <summary>
        /// The diagnostic id that fences the batch ingress below to test code. The test projects suppress it;
        /// the engine treats warnings as errors, so an engine caller does not build.
        /// </summary>
        internal const string TestOnlyBatchIngressDiagnosticId = "TRILL0001";

        private const string TestOnlyBatchIngressMessage =
            "Test only. This ingress forwards caller-built batches unchecked: it never flushes after a punctuation, " +
            "has no completion policy and checks no time order, so a query after it can lose output silently, " +
            "and a batch handed over twice corrupts the shared pool.";

        /// <summary>
        /// Imports an observable of grouped batch data and produces an IStreamable source. Assumes that the data within and between batches
        /// is sync time ordered. Test only: see <see cref="TestOnlyBatchIngressDiagnosticId"/>.
        /// </summary>
        [Obsolete(TestOnlyBatchIngressMessage, DiagnosticId = TestOnlyBatchIngressDiagnosticId)]
        internal static IStreamable<Empty, TPayload> CreateStreamable<TPayload>(this IObservable<StreamMessage<Empty, TPayload>> source)
        {
            Contract.Requires(source != null);

            var p = StreamProperties<Empty, TPayload>.Default;
            if (Config.ForceRowBasedExecution || !typeof(TPayload).CanRepresentAsColumnar())
                p = p.ToRowBased();
            return ReportIfRowMode(new StreamMessageIngressStreamable<TPayload>(source, p, null, null));
        }

        /// <summary>
        /// Imports an observable of grouped batch data and produces an IStreamable source. Assumes that the data within and between batches
        /// is sync time ordered. Test only: see <see cref="TestOnlyBatchIngressDiagnosticId"/>.
        /// </summary>
        [Obsolete(TestOnlyBatchIngressMessage, DiagnosticId = TestOnlyBatchIngressDiagnosticId)]
        internal static IStreamable<Empty, TPayload> RegisterInput<TPayload>(this QueryContainer container, IObservable<StreamMessage<Empty, TPayload>> source, string identifier = null)
        {
            Contract.Requires(source != null);

            var p = StreamProperties<Empty, TPayload>.Default;
            if (Config.ForceRowBasedExecution || !typeof(TPayload).CanRepresentAsColumnar())
                p = p.ToRowBased();
            return ReportIfRowMode(new StreamMessageIngressStreamable<TPayload>(source, p, container, identifier ?? Guid.NewGuid().ToString()));
        }

        private static IStreamable<Empty, TPayload> ReportIfRowMode<TPayload>(StreamMessageIngressStreamable<TPayload> ingress)
        {
            if (!typeof(TPayload).CanRepresentAsColumnar())
                RowMode.Report(ingress, RowModeRefusal.TypeNotColumnar(typeof(TPayload)), atSubscribe: false);
            return ingress;
        }
    }
}
