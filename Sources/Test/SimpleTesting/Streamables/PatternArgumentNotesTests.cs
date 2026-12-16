// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    [TestClass]
    public class PatternArgumentNotesTests : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // The <exception> notes in PatternExtensions.cs: a row for each null check, and a row for each branch of the
        // withinDuration condition, with the values on either side of each bound. Each row gives the call, the
        // exception type it throws, and the parameter name the exception carries; a row with no exception type must
        // not throw. Every call is made while the query is built, before any subscription. The null checks are made
        // by the methods each call is passed on to, so the exceptions carry those methods' parameter names. The
        // withinDuration checks name no parameter. A null stream is given with a withinDuration of 0 or more and
        // with a negative one, because a different method checks it in each case: AlterEventDuration, or else
        // Multicast (one stream) or ClipEventDuration (two streams). ClipEventDuration checks stream2 in both.
        [TestMethod, TestCategory("Gated")]
        public void EachArgumentCheckThrowsWhatItsNoteSays()
        {
            IStreamable<Empty, int> none = null;
            var s = Input();
            var s2 = Input();
            Expression<Func<int, bool>> first = e => e == 1;
            Expression<Func<int, bool>> second = e => e == 2;
            Expression<Func<int, bool>> noMatch = null;
            Expression<Func<int, int, int>> pair = (a, b) => a + b;
            var rows = new (string Call, Action Build, Type Expected, string ParamName)[]
            {
                ("FollowedByImmediate, stream, withinDuration 5", () => none.FollowedByImmediate(first, second, pair, 5), typeof(ArgumentNullException), "source"),
                ("FollowedByImmediate, stream, withinDuration -1", () => none.FollowedByImmediate(first, second, pair, -1), typeof(ArgumentNullException), "source"),
                ("FollowedByImmediate, firstMatch", () => s.FollowedByImmediate(noMatch, second, pair, 5), typeof(ArgumentNullException), "predicate"),
                ("FollowedByImmediate, secondMatch", () => s.FollowedByImmediate(first, noMatch, pair, 5), typeof(ArgumentNullException), "predicate"),
                ("FollowedByImmediate, withinDuration 0", () => s.FollowedByImmediate(first, second, pair, 0), typeof(ArgumentException), null),
                ("FollowedByImmediate, withinDuration 1", () => s.FollowedByImmediate(first, second, pair, 1), typeof(ArgumentException), null),
                ("FollowedByImmediate, withinDuration MaxSyncTime + 1", () => s.FollowedByImmediate(first, second, pair, StreamEvent.MaxSyncTime + 1), typeof(ArgumentException), null),
                ("FollowedByImmediate, withinDuration 2 is accepted", () => s.FollowedByImmediate(first, second, pair, 2), null, null),
                ("FollowedByImmediate, withinDuration MaxSyncTime is accepted", () => s.FollowedByImmediate(first, second, pair, StreamEvent.MaxSyncTime), null, null),
                ("FollowedByImmediate, withinDuration -1 is accepted", () => s.FollowedByImmediate(first, second, pair, -1), null, null),
                ("ConsecutivePairs, stream", () => none.ConsecutivePairs(pair), typeof(ArgumentNullException), "source"),
                ("FollowedByImmediate (two streams), stream, withinDuration 5", () => none.FollowedByImmediate(s2, first, second, pair, 5), typeof(ArgumentNullException), "source"),
                ("FollowedByImmediate (two streams), stream, withinDuration -1", () => none.FollowedByImmediate(s2, first, second, pair, -1), typeof(ArgumentNullException), "source"),
                ("FollowedByImmediate (two streams), stream2, withinDuration 5", () => s.FollowedByImmediate(none, first, second, pair, 5), typeof(ArgumentNullException), "clip"),
                ("FollowedByImmediate (two streams), stream2, withinDuration -1", () => s.FollowedByImmediate(none, first, second, pair, -1), typeof(ArgumentNullException), "clip"),
                ("FollowedByImmediate (two streams), firstMatch", () => s.FollowedByImmediate(s2, noMatch, second, pair, 5), typeof(ArgumentNullException), "predicate"),
                ("FollowedByImmediate (two streams), secondMatch", () => s.FollowedByImmediate(s2, first, noMatch, pair, 5), typeof(ArgumentNullException), "predicate"),
                ("FollowedByImmediate (two streams), withinDuration 0", () => s.FollowedByImmediate(s2, first, second, pair, 0), typeof(ArgumentException), null),
                ("FollowedByImmediate (two streams), withinDuration 1", () => s.FollowedByImmediate(s2, first, second, pair, 1), typeof(ArgumentException), null),
                ("FollowedByImmediate (two streams), withinDuration MaxSyncTime + 1", () => s.FollowedByImmediate(s2, first, second, pair, StreamEvent.MaxSyncTime + 1), typeof(ArgumentException), null),
                ("FollowedByImmediate (two streams), withinDuration 2 is accepted", () => s.FollowedByImmediate(s2, first, second, pair, 2), null, null),
                ("FollowedByImmediate (two streams), withinDuration MaxSyncTime is accepted", () => s.FollowedByImmediate(s2, first, second, pair, StreamEvent.MaxSyncTime), null, null),
                ("FollowedByImmediate (two streams), withinDuration -1 is accepted", () => s.FollowedByImmediate(s2, first, second, pair, -1), null, null),
            };

            var failures = new List<string>();
            foreach (var row in rows)
            {
                try
                {
                    row.Build();
                    if (row.Expected != null) failures.Add($"{row.Call}: no exception");
                }
                catch (Exception e)
                {
                    var actualParam = (e as ArgumentException)?.ParamName;
                    if (row.Expected == null)
                        failures.Add($"{row.Call}: {e.GetType().Name} ({actualParam ?? "no parameter"}), expected no exception");
                    else if (e.GetType() != row.Expected || actualParam != row.ParamName)
                        failures.Add($"{row.Call}: {e.GetType().Name} ({actualParam ?? "no parameter"}), expected {row.Expected.Name} ({row.ParamName ?? "no parameter"})");
                }
            }

            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
        }

        private static IStreamable<Empty, int> Input()
            => new[] { StreamEvent.CreateInterval(1, 2, 7) }.ToObservable().ToStreamable();
    }
}
