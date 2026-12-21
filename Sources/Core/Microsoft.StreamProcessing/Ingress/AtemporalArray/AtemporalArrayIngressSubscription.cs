// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Runtime.Serialization;
using Microsoft.StreamProcessing.Internal;

namespace Microsoft.StreamProcessing
{
    [DataContract]
    internal sealed class MonotonicArraySubscriptionWallClock<TPayload> : ObserverSubscriptionBase<ArraySegment<TPayload>, TPayload, TPayload>
    {

        public MonotonicArraySubscriptionWallClock() { }

        public MonotonicArraySubscriptionWallClock(
            IObservable<ArraySegment<TPayload>> observable,
            string identifier,
            Streamable<Empty, TPayload> streamable,
            IStreamObserver<Empty, TPayload> observer,
            OnCompletedPolicy onCompletedPolicy,
            TimelinePolicy timelinePolicy)
            : base(
                observable,
                identifier,
                streamable,
                observer,
                DisorderPolicy.Throw(),
                FlushPolicy.FlushOnPunctuation,
                PeriodicPunctuationPolicy.None(),
                onCompletedPolicy,
                null)
        { }

        public override void OnNext(ArraySegment<TPayload> value)
        {
            Contract.EnsuresOnThrow<IngressException>(true);

            int n = value.Count + value.Offset;

            // Sanity check
            if (n > value.Array.Length)
            {
                throw new IngressException(
                    $"Invalid array segment. Offset: {value.Offset} Count: {value.Count} Length: {value.Array.Length}");
            }

            int offset = value.Offset;

            while (offset < n)
            {
                var full = this.currentBatch.Add(
                    value,
                    ref this.currentTime,
                    ref offset);

                if (full)
                {
                    FlushContents();
                }
            }

            if (Config.ArraySegmentFlush) FlushAtSegmentEnd();
        }

        // Stopwatch time at the end of the first segment that added rows to the current batch; 0 when none.
        private long batchOpenedAt;

        // Set by a restore that brings back rows. Their age before the checkpoint is not known, so when an age is set
        // the batch counts as past it and is sent at the first segment end: earlier than the age at most, never later.
        // It is set only after this input is subscribed again, so during that subscription, while other inputs may
        // still be restoring, it cannot send the restored rows at a segment end. The usual row-count and age checks
        // still apply, and a full batch or a punctuation can still send them, as without the switch. If a send during
        // that subscription has already taken the restored rows, it stays clear.
        private bool restoredWithRows;

        // Set when the checkpoint is read with rows in the batch, before the subscription; cleared by any send.
        private bool restoredRowsWaiting;

        protected override void UpdatePointers()
        {
            base.UpdatePointers();
            this.restoredRowsWaiting = this.currentBatch != null && this.currentBatch.Count > 0;
        }

        public override void Restore(System.IO.Stream stream)
        {
            this.restoredRowsWaiting = false;
            base.Restore(stream);
            this.restoredWithRows = this.restoredRowsWaiting;
            this.restoredRowsWaiting = false;
        }

        private void FlushAtSegmentEnd()
        {
            int count = this.currentBatch.Count;
            if (count == 0) return;
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (this.batchOpenedAt == 0) this.batchOpenedAt = now;
            if (count >= Config.ArraySegmentFlushMinRows
                || System.Diagnostics.Stopwatch.GetElapsedTime(this.batchOpenedAt, now) >= Config.ArraySegmentFlushMaxAge
                || (this.restoredWithRows && Config.ArraySegmentFlushMaxAge != TimeSpan.MaxValue))
            {
                // OnFlush, not FlushContents: operators downstream hold partial output until a flush reaches them.
                OnFlush();
            }
        }

        protected override void OnCompleted(long punctuationTime)
        {
            FlushContents();
            OnPunctuation(StreamEvent.CreatePunctuation<TPayload>(punctuationTime));
        }

        // Every send passes here; Add writes no hash, and a pooled batch can hold old ones.
        protected override void FlushContents()
        {
            this.batchOpenedAt = 0;
            this.restoredWithRows = false;
            this.restoredRowsWaiting = false;
            if (this.currentBatch != null) System.Array.Clear(this.currentBatch.hash.col, 0, this.currentBatch.Count);
            base.FlushContents();
        }
    }

    [DataContract]
    internal sealed class MonotonicArraySubscriptionSequence<TPayload> : ObserverSubscriptionBase<ArraySegment<TPayload>, TPayload, TPayload>
    {
        [SchemaSerialization]
        private readonly int eventsPerSample;
        [DataMember]
        private int currentSync = 0;
        [DataMember]
        private int eventCount = 0;

        public MonotonicArraySubscriptionSequence() { }

        public MonotonicArraySubscriptionSequence(
            IObservable<ArraySegment<TPayload>> observable,
            string identifier,
            Streamable<Empty, TPayload> streamable,
            IStreamObserver<Empty, TPayload> observer,
            OnCompletedPolicy onCompletedPolicy,
            TimelinePolicy timelinePolicy)
            : base(
                observable,
                identifier,
                streamable,
                observer,
                DisorderPolicy.Throw(),
                FlushPolicy.FlushOnPunctuation,
                PeriodicPunctuationPolicy.None(),
                onCompletedPolicy,
                null)
            => this.eventsPerSample = timelinePolicy.sampleSize;

        public override void OnNext(ArraySegment<TPayload> value)
        {
            Contract.EnsuresOnThrow<IngressException>(true);

            int n = value.Count + value.Offset;

            // Sanity check
            if (n > value.Array.Length)
            {
                throw new IngressException(
                    $"Invalid array segment. Offset: {value.Offset} Count: {value.Count} Length: {value.Array.Length}");
            }

            int offset = value.Offset;

            while (offset < n)
            {
                var full = this.currentBatch.Add(
                    value,
                    ref this.currentTime,
                    ref offset,
                    this.eventsPerSample,
                    ref this.currentSync,
                    ref this.eventCount,
                    out bool hitAPunctuation);
                if (hitAPunctuation)
                {
                    var current = StreamEvent.CreatePunctuation<TPayload>(this.currentTime);
                    if (full) FlushContents();
                    OnPunctuation(current);
                }
                else if (full)
                {
                    FlushContents();
                }
            }

            if (Config.ArraySegmentFlush) FlushAtSegmentEnd();
        }

        // Stopwatch time at the end of the first segment that added rows to the current batch; 0 when none.
        private long batchOpenedAt;

        // Set by a restore that brings back rows. Their age before the checkpoint is not known, so when an age is set
        // the batch counts as past it and is sent at the first segment end: earlier than the age at most, never later.
        // It is set only after this input is subscribed again, so during that subscription, while other inputs may
        // still be restoring, it cannot send the restored rows at a segment end. The usual row-count and age checks
        // still apply, and a full batch or a punctuation can still send them, as without the switch. If a send during
        // that subscription has already taken the restored rows, it stays clear.
        private bool restoredWithRows;

        // Set when the checkpoint is read with rows in the batch, before the subscription; cleared by any send.
        private bool restoredRowsWaiting;

        protected override void UpdatePointers()
        {
            base.UpdatePointers();
            this.restoredRowsWaiting = this.currentBatch != null && this.currentBatch.Count > 0;
        }

        public override void Restore(System.IO.Stream stream)
        {
            this.restoredRowsWaiting = false;
            base.Restore(stream);
            this.restoredWithRows = this.restoredRowsWaiting;
            this.restoredRowsWaiting = false;
        }

        private void FlushAtSegmentEnd()
        {
            int count = this.currentBatch.Count;
            if (count == 0) return;
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (this.batchOpenedAt == 0) this.batchOpenedAt = now;
            if (count >= Config.ArraySegmentFlushMinRows
                || System.Diagnostics.Stopwatch.GetElapsedTime(this.batchOpenedAt, now) >= Config.ArraySegmentFlushMaxAge
                || (this.restoredWithRows && Config.ArraySegmentFlushMaxAge != TimeSpan.MaxValue))
            {
                // OnFlush, not FlushContents: operators downstream hold partial output until a flush reaches them.
                OnFlush();
            }
        }

        protected override void OnCompleted(long punctuationTime)
        {
            FlushContents();
            OnPunctuation(StreamEvent.CreatePunctuation<TPayload>(punctuationTime));
        }

        // Every send passes here; Add writes no hash, and a pooled batch can hold old ones.
        protected override void FlushContents()
        {
            this.batchOpenedAt = 0;
            this.restoredWithRows = false;
            this.restoredRowsWaiting = false;
            if (this.currentBatch != null) System.Array.Clear(this.currentBatch.hash.col, 0, this.currentBatch.Count);
            base.FlushContents();
        }
    }

}
