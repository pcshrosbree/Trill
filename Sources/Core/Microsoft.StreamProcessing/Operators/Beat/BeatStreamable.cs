// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Diagnostics.Contracts;
using Microsoft.StreamProcessing.Internal.Collections;

namespace Microsoft.StreamProcessing
{
    internal sealed class BeatStreamable<TKey, TPayload> : UnaryStreamable<TKey, TPayload, TPayload>
    {
        private static readonly SafeConcurrentDictionary<Tuple<Type, string>> cachedPipes
                          = new SafeConcurrentDictionary<Tuple<Type, string>>();

        public readonly long Offset;
        public readonly long Period;

        public BeatStreamable(IStreamable<TKey, TPayload> source, long offset, long period)
            : base(source, source.Properties)
        {
            Contract.Requires(source != null);
            Contract.Requires(period > 0);

            // Payloads rebuilt from columns are new objects, so fall back to row mode (in CanGenerateColumnar) only for a
            // comparer expected to compare values.
            var comparer = this.Properties.PayloadEqualityComparer;
            if (this.Properties.IsColumnar && !comparer.CanUsePayloadEquality()
                && (Config.CodegenOptions.DontFallBackToRowBasedExecution || Extensions.MayCompareReferences(comparer)))
            {
                throw new InvalidOperationException(EqualityErrorMessage());
            }

            this.Offset = offset;
            this.Period = period;

            Initialize();
        }

        internal override IStreamObserver<TKey, TPayload> CreatePipe(IStreamObserver<TKey, TPayload> observer)
        {
            var p = typeof(TKey).GetPartitionType();
            if (p == null)
            {
                return this.Source.Properties.IsColumnar
                    ? GetPipe(observer)
                    : new BeatPipe<TKey, TPayload>(this, observer);
            }

            var outputType = typeof(PartitionedBeatPipe<,,>).MakeGenericType(typeof(TKey), typeof(TPayload), p);
            return (IStreamObserver<TKey, TPayload>)Activator.CreateInstance(outputType, this, observer);
        }

        protected override bool CanGenerateColumnar()
        {
            if (!this.Properties.PayloadEqualityComparer.CanUsePayloadEquality()) return RefuseUnsupported(EqualityErrorMessage());

            var typeOfTKey = typeof(TKey);

            if (typeOfTKey.GetPartitionType() != null) return RefusePartitioned();

            // This operator can handle a pseudo-columnar payload type, e.g., string.
            var lookupKey = CacheKey.Create(this.Properties.KeyEqualityComparer.GetEqualsExpr().ExpressionToCSharp(), this.Properties.PayloadEqualityComparer.GetEqualsExpr().ExpressionToCSharp());

            var generatedPipeType = cachedPipes.GetOrAdd(lookupKey, key => BeatTemplate.Generate(this));

            return Generated(generatedPipeType);
        }

        private static string EqualityErrorMessage()
            => $"Type of payload, '{typeof(TPayload).FullName}', to Beat does not have a valid equality operator for columnar mode.";

        private UnaryPipe<TKey, TPayload, TPayload> GetPipe(IStreamObserver<TKey, TPayload> observer)
        {
            var lookupKey = CacheKey.Create(this.Properties.KeyEqualityComparer.GetEqualsExpr().ExpressionToCSharp(), this.Properties.PayloadEqualityComparer.GetEqualsExpr().ExpressionToCSharp());

            var generatedPipeType = cachedPipes.GetOrAdd(lookupKey, key => BeatTemplate.Generate(this));
            Func<PlanNode, IQueryObject, PlanNode> planNode = ((PlanNode p, IQueryObject o) => new BeatPlanNode(p, o, typeof(TKey), typeof(TPayload), this.Offset, this.Period, true, generatedPipeType.Item2));

            var instance = Activator.CreateInstance(generatedPipeType.Item1, this, observer, planNode, this.Offset, this.Period);
            var returnValue = (UnaryPipe<TKey, TPayload, TPayload>)instance;
            return returnValue;
        }
    }
}
