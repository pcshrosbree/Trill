// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Subjects;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // Atemporal array egress (ToAtemporalArrayObservable, RegisterAtemporalArrayOutput): every array segment it sends
    // holds only the rows written into it, whether it is sent full, at completion or at a query flush.
    public abstract class AtemporalArrayEgressTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal AtemporalArrayEgressTestsBase(ConfigModifier modifier) : base(modifier) { }

        // Six rows through four-slot arrays: one full array, then two rows sent at completion.
        [TestMethod, TestCategory("Gated")]
        public void APartialArrayAtCompletionHoldsOnlyItsRows()
        {
            var input = new Subject<ArraySegment<int>>();
            var segments = new List<int[]>();
            input.ToAtemporalArrayStreamable(TimelinePolicy.Sequence(100000), OnCompletedPolicy.EndOfStream)
                .ToAtemporalArrayObservable(() => new int[4])
                .Subscribe(s => segments.Add(s.ToArray()));
            input.OnNext(new ArraySegment<int>(new[] { 1, 2, 3, 4, 5, 6 }));
            input.OnCompleted();
            Assert.AreEqual("1,2,3,4 | 5,6", Show(segments));
        }

        // A generator that hands back the same array: the segment sent at completion must not carry the rows of the
        // segment sent before it.
        [TestMethod, TestCategory("Gated")]
        public void AReusedArrayDoesNotResendEarlierRows()
        {
            var input = new Subject<ArraySegment<int>>();
            var segments = new List<int[]>();
            var reused = new int[4];
            input.ToAtemporalArrayStreamable(TimelinePolicy.Sequence(100000), OnCompletedPolicy.EndOfStream)
                .ToAtemporalArrayObservable(() => reused)
                .Subscribe(s => segments.Add(s.ToArray()));
            input.OnNext(new ArraySegment<int>(new[] { 1, 2, 3, 4, 5, 6 }));
            input.OnCompleted();
            Assert.AreEqual("1,2,3,4 | 5,6", Show(segments));
        }

        // A query flush sends the rows held so far, and only those.
        [TestMethod, TestCategory("Gated")]
        public void AQueryFlushSendsOnlyTheRowsHeld()
        {
            var container = new QueryContainer();
            var input = new Subject<ArraySegment<int>>();
            var segments = new List<int[]>();
            var s = container.RegisterAtemporalArrayInput(input, TimelinePolicy.Sequence(100000), OnCompletedPolicy.EndOfStream);
            container.RegisterAtemporalArrayOutput(s, () => new int[4]).Subscribe(a => segments.Add(a.ToArray()));
            var process = container.Restore();
            input.OnNext(new ArraySegment<int>(new[] { 1, 2 }));
            Assert.AreEqual(string.Empty, Show(segments), "before the flush");
            process.Flush();
            Assert.AreEqual("1,2", Show(segments), "after the flush");
            input.OnCompleted();
            Assert.AreEqual("1,2", Show(segments), "after completion");
        }

        private static string Show(List<int[]> segments) => string.Join(" | ", segments.Select(a => string.Join(",", a)));
    }

    [TestClass]
    public class AtemporalArrayEgressTestsRow : AtemporalArrayEgressTestsBase
    {
        public AtemporalArrayEgressTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    [TestClass]
    public class AtemporalArrayEgressTestsColumnarFallback : AtemporalArrayEgressTestsBase
    {
        public AtemporalArrayEgressTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }
    }

    [TestClass]
    public class AtemporalArrayEgressTestsColumnarNoFallback : AtemporalArrayEgressTestsBase
    {
        public AtemporalArrayEgressTestsColumnarNoFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }
}
