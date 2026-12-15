// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using Microsoft.StreamProcessing.Internal.Collections;

namespace Microsoft.StreamProcessing
{
    internal sealed class StitchStreamable<TKey, TPayload> : UnaryStreamable<TKey, TPayload, TPayload>
    {
        private static readonly SafeConcurrentDictionary<Tuple<Type, string>> cachedPipes
                          = new SafeConcurrentDictionary<Tuple<Type, string>>();

        public StitchStreamable(IStreamable<TKey, TPayload> source)
            : base(source, source.Properties)
        {
            // Payloads rebuilt from columns are new objects, so fall back to row mode (in CanGenerateColumnar) only for a
            // comparer expected to compare values.
            var comparer = this.Properties.PayloadEqualityComparer;
            if (this.Properties.IsColumnar && !comparer.CanUsePayloadEquality()
                && (Config.CodegenOptions.DontFallBackToRowBasedExecution || Extensions.MayCompareReferences(comparer)))
            {
                throw new InvalidOperationException(EqualityErrorMessage());
            }

            Initialize();
        }

        internal override IStreamObserver<TKey, TPayload> CreatePipe(IStreamObserver<TKey, TPayload> observer)
        {
            var part = typeof(TKey).GetPartitionType();
            if (part == null)
            {
                return this.Source.Properties.IsColumnar
                    ? GetPipe(observer)
                    : new StitchPipe<TKey, TPayload>(this, observer);
            }

            var outputType = typeof(PartitionedStitchPipe<,,>).MakeGenericType(
                typeof(TKey),
                typeof(TPayload),
                part);
            return (IStreamObserver<TKey, TPayload>)Activator.CreateInstance(outputType, this, observer);
        }

        protected override bool CanGenerateColumnar()
        {
            if (!this.Properties.PayloadEqualityComparer.CanUsePayloadEquality()) return RefuseUnsupported(EqualityErrorMessage());

            var typeOfTKey = typeof(TKey);
            var typeOfTPayload = typeof(TPayload);

            if (typeOfTKey.GetPartitionType() != null) return RefusePartitioned();
            if (!typeOfTPayload.CanRepresentAsColumnar()) return RefuseType(typeOfTPayload);

            var lookupKey = CacheKey.Create(this.Properties.KeyEqualityComparer.GetEqualsExpr().ExpressionToCSharp(), this.Properties.PayloadEqualityComparer.GetEqualsExpr().ExpressionToCSharp());

            var generatedPipeType = cachedPipes.GetOrAdd(lookupKey, key => StitchTemplate.Generate(this));

            return Generated(generatedPipeType);
        }

        private static string EqualityErrorMessage()
            => $"Type of payload, '{typeof(TPayload).FullName}', to Stitch does not have a valid equality operator for columnar mode.";

        private UnaryPipe<TKey, TPayload, TPayload> GetPipe(IStreamObserver<TKey, TPayload> observer)
        {
            var lookupKey = CacheKey.Create(this.Properties.KeyEqualityComparer.GetEqualsExpr().ExpressionToCSharp(), this.Properties.PayloadEqualityComparer.GetEqualsExpr().ExpressionToCSharp());

            var generatedPipeType = cachedPipes.GetOrAdd(lookupKey, key => StitchTemplate.Generate(this));
            Func<PlanNode, IQueryObject, PlanNode> planNode = ((PlanNode p, IQueryObject o) => new StitchPlanNode(p, o, typeof(TKey), typeof(TPayload), true, generatedPipeType.Item2));

            var instance = Activator.CreateInstance(generatedPipeType.Item1, this, observer, planNode);
            var returnValue = (UnaryPipe<TKey, TPayload, TPayload>)instance;
            return returnValue;
        }
    }
}