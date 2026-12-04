// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public sealed class OrdinalKeyEvent
    {
        public string S;
        public int I;
    }

    public struct OrdinalJoinRow
    {
        public string Key;
        public int Value;
    }

    public struct OrdinalTupleJoinRow
    {
        public ValueTuple<string, int> Key;
        public int Value;
    }

    // Orders by Name, ordinally; any value sorts after null.
    public sealed class OrdinalSymbol : IComparable<OrdinalSymbol>
    {
        public string Name;

        public int CompareTo(OrdinalSymbol other) => other == null ? 1 : string.CompareOrdinal(this.Name, other.Name);
    }

    // A comparer type whose parameterless constructor throws, so that Trill cannot build its default comparison.
    public sealed class OrdinalUnbuildableComparer : IComparer<OrdinalUnbuildableComparer>
    {
        public OrdinalUnbuildableComparer() => throw new InvalidOperationException("This comparer cannot be constructed.");

        public int Compare(OrdinalUnbuildableComparer x, OrdinalUnbuildableComparer y) => 0;
    }

    // A comparer type whose type initializer throws: Trill's default comparison constructs it, which runs the initializer.
    public sealed class OrdinalUnbuildableStatic : IComparer<OrdinalUnbuildableStatic>
    {
        private static readonly int Initialized;

        static OrdinalUnbuildableStatic() => Initialized = Fail();

        public int Compare(OrdinalUnbuildableStatic x, OrdinalUnbuildableStatic y) => Initialized;

        private static int Fail() => throw new InvalidOperationException("This type cannot be initialized.");
    }

    internal static class OrdinalCultures
    {
        // "" is the invariant culture. Each of these cultures sorts "a" before "B", which is 0x42, below "a" (0x61).
        private static readonly string[] Names = { "en-US", "sv-SE", string.Empty };

        public static void UnderEach(Action body)
        {
            foreach (var name in Names) Under(name, body);
        }

        public static void Under(string name, Action body)
        {
            var saved = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                body();
            }
            catch (AssertFailedException e)
            {
                throw new AssertFailedException("Under the culture '" + name + "': " + e.Message, e);
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        // The payloads live at the given time, shown as strings and sorted ordinally.
        public static List<string> LiveAt<T>(IEnumerable<StreamEvent<T>> events, long time, Func<T, string> show)
        {
            var live = new List<KeyValuePair<long, string>>();
            foreach (var e in events.Where(e => e.IsData && e.SyncTime <= time))
            {
                if (e.IsInterval)
                {
                    if (e.OtherTime > time) live.Add(new KeyValuePair<long, string>(e.StartTime, show(e.Payload)));
                }
                else if (e.IsStart)
                {
                    live.Add(new KeyValuePair<long, string>(e.StartTime, show(e.Payload)));
                }
                else
                {
                    var shown = show(e.Payload);
                    var index = live.FindIndex(p => p.Key == e.OtherTime && p.Value == shown);
                    if (index >= 0) live.RemoveAt(index);
                }
            }
            return live.Select(p => p.Value).OrderBy(v => v, StringComparer.Ordinal).ToList();
        }

        public static List<string> LiveAt<T>(IStreamable<Empty, T> result, long time, Func<T, string> show)
            => LiveAt(result.ToStreamEventObservable().ToEnumerable().ToList(), time, show);

        public static string Ranks(List<RankedEvent<OrdinalKeyEvent>> list)
            => string.Join(",", list.Select(r => r.Rank + ":" + (r.Payload.S ?? "null")));
    }

    public abstract partial class OrdinalStringDefaultTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal OrdinalStringDefaultTestsBase(ConfigModifier modifier) : base(modifier) { }

        // A tumbling window's result lives from the window's end, here [10, 20).
        [TestMethod, TestCategory("Gated")]
        public void StringMaxIsOrdinalUnderEveryCultureTumbling()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "\u00E4" }, Strings(Interval(1, 10, "z"), Interval(1, 10, "\u00E4")).TumblingWindowLifetime(10).Max(s => s), 15));

        [TestMethod, TestCategory("Gated")]
        public void StringMaxIsOrdinalUnderEveryCultureSliding()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "\u00E4" }, Strings(Interval(1, 10, "z"), Interval(1, 10, "\u00E4")).AlterEventDuration(5).Max(s => s), 3));

        [TestMethod, TestCategory("Gated")]
        public void StringMaxIsOrdinalUnderEveryCultureSnapshot()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "\u00E4" }, Strings(Interval(1, 10, "z"), Interval(1, 10, "\u00E4")).Max(s => s), 5));

        [TestMethod, TestCategory("Gated")]
        public void StringMinPutsCapitalsBeforeLowerCaseTumbling()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "B" }, Strings(Interval(1, 10, "a"), Interval(1, 10, "B")).TumblingWindowLifetime(10).Min(s => s), 15));

        [TestMethod, TestCategory("Gated")]
        public void StringMinPutsCapitalsBeforeLowerCaseSliding()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "B" }, Strings(Interval(1, 10, "a"), Interval(1, 10, "B")).AlterEventDuration(5).Min(s => s), 3));

        [TestMethod, TestCategory("Gated")]
        public void StringMinPutsCapitalsBeforeLowerCaseSnapshot()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "B" }, Strings(Interval(1, 10, "a"), Interval(1, 10, "B")).Min(s => s), 5));

        // U+00E9 and "e" followed by U+0301 spell the same letter, so they are equal in culture order. The first ends at 5:
        // the sorted state must then still hold the second, which ordinal order puts first (0x65 is below 0xE9).
        [TestMethod, TestCategory("Gated")]
        public void CanonicallyEquivalentStringsStayDistinct()
            => OrdinalCultures.UnderEach(() => AssertBeforeAndAfterTheEnd("e\u0301", Strings(Interval(1, 5, "\u00E9"), Interval(2, 10, "e\u0301")).Min(s => s), s => s));

        [TestMethod, TestCategory("Gated")]
        public void TopKRanksANullOrderingValueLastWithoutThrowing()
            => AssertLive(new[] { "1:a,2:null" }, Events(Ev(1, 10, "a", 1), Ev(2, 10, null, 1)).TopK(e => e.S, 2), 3, OrdinalCultures.Ranks);

        // Culture order is opt-in: under en-US, "z" sorts after "ä".
        [TestMethod, TestCategory("Gated")]
        public void MaxWithACultureComparisonGivesZUnderEnUs()
            => OrdinalCultures.Under("en-US", () => AssertLive(
                new[] { "z" },
                Strings(Interval(1, 10, "z"), Interval(1, 10, "\u00E4")).Max(s => s, (x, y) => string.Compare(x, y, StringComparison.CurrentCulture)),
                5));

        // Both inputs are declared sorted by key, ordinally. Every key on the right has its match on the left.
        [TestMethod, TestCategory("Gated")]
        public void IncreasingOrderJoinOnOrdinallySortedStringKeysFindsEveryMatch()
            => OrdinalCultures.UnderEach(() =>
            {
                var letters = Letters();
                var pack = Guid.NewGuid();
                var left = SortedInput(letters.Select((s, i) => new OrdinalJoinRow { Key = s, Value = i }), pack);
                var right = SortedInput(letters.Where((s, i) => i % 2 == 0).Select((s, i) => new OrdinalJoinRow { Key = s, Value = i }), pack);
                var result = left.Join(right, l => l.Key, r => r.Key, (l, r) => l.Key).ToPayloadEnumerable();
                AssertSameKeys(letters.Where((s, i) => i % 2 == 0), result);
            });

        [TestMethod, TestCategory("Gated")]
        public void ValueTupleMinIsOrdinal()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "B" }, Events(Ev(1, 10, "a", 1), Ev(1, 10, "B", 1)).Min(e => ValueTuple.Create(e.S, e.I)), 5, v => v.Item1));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleMinIsOrdinal()
            => OrdinalCultures.UnderEach(() => AssertLive(new[] { "B" }, Events(Ev(1, 10, "a", 1), Ev(1, 10, "B", 1)).Min(e => Tuple.Create(e.S, e.I)), 5, v => v.Item1));

        [TestMethod, TestCategory("Gated")]
        public void NullableValueTupleMinIsOrdinal()
            => OrdinalCultures.UnderEach(() => AssertLive(
                new[] { "B" },
                Events(Ev(1, 10, "a", 1), Ev(1, 10, "B", 1)).Min(e => (ValueTuple<string, int>?)ValueTuple.Create(e.S, e.I)),
                5,
                v => v.Value.Item1));

        [TestMethod, TestCategory("Gated")]
        public void ValueTupleKeysWithCanonicallyEquivalentStringsStayDistinct()
            => OrdinalCultures.UnderEach(() => AssertBeforeAndAfterTheEnd(
                "e\u0301", Events(Ev(1, 5, "\u00E9", 1), Ev(2, 10, "e\u0301", 1)).Min(e => ValueTuple.Create(e.S, e.I)), v => v.Item1));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleKeysWithCanonicallyEquivalentStringsStayDistinct()
            => OrdinalCultures.UnderEach(() => AssertBeforeAndAfterTheEnd(
                "e\u0301", Events(Ev(1, 5, "\u00E9", 1), Ev(2, 10, "e\u0301", 1)).Min(e => Tuple.Create(e.S, e.I)), v => v.Item1));

        [TestMethod, TestCategory("Gated")]
        public void IncreasingOrderJoinOnOrdinallySortedValueTupleKeysFindsEveryMatch()
            => OrdinalCultures.UnderEach(() =>
            {
                var letters = Letters();
                var pack = Guid.NewGuid();
                var left = SortedInput(letters.Select((s, i) => new OrdinalTupleJoinRow { Key = ValueTuple.Create(s, 0), Value = i }), pack);
                var right = SortedInput(letters.Where((s, i) => i % 2 == 0).Select((s, i) => new OrdinalTupleJoinRow { Key = ValueTuple.Create(s, 0), Value = i }), pack);
                var result = left.Join(right, l => l.Key, r => r.Key, (l, r) => l.Key.Item1).ToPayloadEnumerable();
                AssertSameKeys(letters.Where((s, i) => i % 2 == 0), result);
            });

        private static void AssertSameKeys(IEnumerable<string> expected, IEnumerable<string> actual)
            => Assert.AreEqual(
                string.Join(",", expected.OrderBy(s => s, StringComparer.Ordinal)),
                string.Join(",", actual.OrderBy(s => s, StringComparer.Ordinal)));

        // The value live at 3, while both events are, and at 6, after the first one ended at 5.
        private static void AssertBeforeAndAfterTheEnd<T>(string expected, IStreamable<Empty, T> result, Func<T, string> show)
        {
            var events = result.ToStreamEventObservable().ToEnumerable().ToList();
            Assert.AreEqual(expected, string.Join("|", OrdinalCultures.LiveAt(events, 3, show)), "at 3");
            Assert.AreEqual(expected, string.Join("|", OrdinalCultures.LiveAt(events, 6, show)), "after the end at 5");
        }

        private static void AssertLive(string[] expected, IStreamable<Empty, string> result, long time)
            => AssertLive(expected, result, time, s => s);

        private static void AssertLive<T>(string[] expected, IStreamable<Empty, T> result, long time, Func<T, string> show)
            => Assert.AreEqual(string.Join("|", expected), string.Join("|", OrdinalCultures.LiveAt(result, time, show)));

        private static IStreamable<Empty, string> Strings(params StreamEvent<string>[] events) => events.ToObservable().ToStreamable();

        private static StreamEvent<string> Interval(long start, long end, string value) => StreamEvent.CreateInterval(start, end, value);

        private static IStreamable<Empty, OrdinalKeyEvent> Events(params StreamEvent<OrdinalKeyEvent>[] events) => events.ToObservable().ToStreamable();

        private static StreamEvent<OrdinalKeyEvent> Ev(long start, long end, string s, int i)
            => StreamEvent.CreateInterval(start, end, new OrdinalKeyEvent { S = s, I = i });

        // A to Z and a to z, in ordinal order: every capital first.
        private static List<string> Letters()
            => Enumerable.Range(0, 26).SelectMany(i => new[] { ((char)('A' + i)).ToString(), ((char)('a' + i)).ToString() })
                .OrderBy(s => s, StringComparer.Ordinal).ToList();

        private static IStreamable<Empty, OrdinalJoinRow> SortedInput(IEnumerable<OrdinalJoinRow> rows, Guid pack)
            => rows.ToObservable()
                .ToTemporalStreamable(e => 0, e => StreamEvent.InfinitySyncTime)
                .SetProperty().IsConstantDuration(true, StreamEvent.InfinitySyncTime)
                .SetProperty().IsSnapshotSorted(true, e => e.Key, pack);

        private static IStreamable<Empty, OrdinalTupleJoinRow> SortedInput(IEnumerable<OrdinalTupleJoinRow> rows, Guid pack)
            => rows.ToObservable()
                .ToTemporalStreamable(e => 0, e => StreamEvent.InfinitySyncTime)
                .SetProperty().IsConstantDuration(true, StreamEvent.InfinitySyncTime)
                .SetProperty().IsSnapshotSorted(true, e => e.Key, pack);
    }

    [TestClass]
    public class OrdinalStringDefaultTestsRow : OrdinalStringDefaultTestsBase
    {
        public OrdinalStringDefaultTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }
    }

    [TestClass]
    public class OrdinalStringDefaultTestsColumnar : OrdinalStringDefaultTestsBase
    {
        public OrdinalStringDefaultTestsColumnar()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }
    }

    // Columnar with fallback to row mode allowed.
    [TestClass]
    public class OrdinalStringDefaultTestsColumnarFallback : OrdinalStringDefaultTestsBase
    {
        public OrdinalStringDefaultTestsColumnarFallback()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }

        // An anonymous type cannot be named in generated code, so a tuple with an anonymous-type member runs in row mode,
        // with row mode's answer.
        [TestMethod, TestCategory("Gated")]
        public void TupleWithAnAnonymousTypeMemberRunsInRowMode()
        {
            var reports = new List<RowModeReport>();
            var saved = Config.RowModeReporter;
            Config.RowModeReporter = r =>
            {
                lock (reports) reports.Add(r);
            };
            try
            {
                OrdinalCultures.UnderEach(() => Assert.AreEqual("B", string.Join("|", OrdinalCultures.LiveAt(
                    new[]
                    {
                        StreamEvent.CreateInterval(1, 10, new OrdinalKeyEvent { S = "a", I = 1 }),
                        StreamEvent.CreateInterval(1, 10, new OrdinalKeyEvent { S = "B", I = 1 }),
                    }.ToObservable().ToStreamable().Min(e => ValueTuple.Create(new { e.S }, e.I)),
                    5,
                    v => v.Item1.S))));
            }
            finally
            {
                Config.RowModeReporter = saved;
            }

            Assert.IsTrue(
                reports.Any(r => r.Reason == RowModeReason.TypeNotColumnar && r.Detail.Contains("anonymous type")),
                "reports: " + string.Join(" || ", reports));
        }
    }

    // The default comparer itself, outside any query.
    [TestClass]
    public class OrdinalStringComparerTests
    {
        // By UTF-16 code unit: U+1F600 is stored as 0xD83D 0xDE00, below U+FF61's one code unit. By code point the
        // order is the other way round.
        [TestMethod, TestCategory("Gated")]
        public void StringsOrderByUtf16CodeUnitNotByCodePoint()
            => OrdinalCultures.UnderEach(() => AssertBefore("\U0001F600", "\uFF61"));

        [TestMethod, TestCategory("Gated")]
        public void NullStringSortsFirstWithoutThrowing()
        {
            AssertBefore(null, "a");
            Assert.AreEqual(0, Sign<string>(null, null));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnonymousTypeWithANullStringSortsFirst()
            => AssertBefore(new { S = (string)null, I = 1 }, new { S = "a", I = 1 });

        [TestMethod, TestCategory("Gated")]
        public void ValueTuplesOfOneToSevenOrderTheirStringsOrdinally()
            => OrdinalCultures.UnderEach(() =>
            {
                AssertBefore(ValueTuple.Create("B"), ValueTuple.Create("a"));
                AssertBefore(ValueTuple.Create(1, "B"), ValueTuple.Create(1, "a"));
                AssertBefore(ValueTuple.Create(1, 2, "B"), ValueTuple.Create(1, 2, "a"));
                AssertBefore(ValueTuple.Create(1, 2, 3, "B"), ValueTuple.Create(1, 2, 3, "a"));
                AssertBefore(ValueTuple.Create(1, 2, 3, 4, "B"), ValueTuple.Create(1, 2, 3, 4, "a"));
                AssertBefore(ValueTuple.Create(1, 2, 3, 4, 5, "B"), ValueTuple.Create(1, 2, 3, 4, 5, "a"));
                AssertBefore(ValueTuple.Create(1, 2, 3, 4, 5, 6, "B"), ValueTuple.Create(1, 2, 3, 4, 5, 6, "a"));
            });

        [TestMethod, TestCategory("Gated")]
        public void ValueTupleOfEightComparesItsRestOrdinally()
            => OrdinalCultures.UnderEach(() => AssertBefore(ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, "B"), ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, "a")));

        [TestMethod, TestCategory("Gated")]
        public void SystemTuplesOfOneToSevenOrderTheirStringsOrdinally()
            => OrdinalCultures.UnderEach(() =>
            {
                AssertBefore(Tuple.Create("B"), Tuple.Create("a"));
                AssertBefore(Tuple.Create(1, "B"), Tuple.Create(1, "a"));
                AssertBefore(Tuple.Create(1, 2, "B"), Tuple.Create(1, 2, "a"));
                AssertBefore(Tuple.Create(1, 2, 3, "B"), Tuple.Create(1, 2, 3, "a"));
                AssertBefore(Tuple.Create(1, 2, 3, 4, "B"), Tuple.Create(1, 2, 3, 4, "a"));
                AssertBefore(Tuple.Create(1, 2, 3, 4, 5, "B"), Tuple.Create(1, 2, 3, 4, 5, "a"));
                AssertBefore(Tuple.Create(1, 2, 3, 4, 5, 6, "B"), Tuple.Create(1, 2, 3, 4, 5, 6, "a"));
            });

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfEightComparesItsRestOrdinally()
            => OrdinalCultures.UnderEach(() => AssertBefore(Tuple.Create(1, 2, 3, 4, 5, 6, 7, "B"), Tuple.Create(1, 2, 3, 4, 5, 6, 7, "a")));

        [TestMethod, TestCategory("Gated")]
        public void NullSystemTupleSortsFirstWithoutThrowing()
        {
            AssertBefore(null, Tuple.Create("a", 1));
            Assert.AreEqual(0, Sign<Tuple<string, int>>(null, null));
        }

        [TestMethod, TestCategory("Gated")]
        public void NullStringInAValueTupleSortsFirst()
            => AssertBefore(ValueTuple.Create((string)null, 1), ValueTuple.Create("a", 1));

        [TestMethod, TestCategory("Gated")]
        public void NullComparableInAValueTupleSortsFirstWithoutThrowing()
            => AssertBefore(ValueTuple.Create((OrdinalSymbol)null, 1), ValueTuple.Create(new OrdinalSymbol { Name = "a" }, 1));

        [TestMethod, TestCategory("Gated")]
        public void NullableValueTupleOrdersItsStringsOrdinally()
            => OrdinalCultures.UnderEach(() => AssertBefore<ValueTuple<string, int>?>(ValueTuple.Create("B", 1), ValueTuple.Create("a", 1)));

        // A member whose default comparison cannot be built: the tuple keeps the comparison it had before, which reaches
        // that member only when the members before it are equal.
        [TestMethod, TestCategory("Gated")]
        public void TupleWithAMemberWhoseComparisonCannotBeBuiltKeepsItsComparison()
        {
            Assert.IsInstanceOfType(
                ComparerExpression<ValueTuple<int, OrdinalUnbuildableComparer>>.Default,
                typeof(GenericComparableExpression<ValueTuple<int, OrdinalUnbuildableComparer>>));
            AssertBefore(ValueTuple.Create(1, (OrdinalUnbuildableComparer)null), ValueTuple.Create(2, (OrdinalUnbuildableComparer)null));
            Assert.IsInstanceOfType(
                ComparerExpression<Tuple<int, OrdinalUnbuildableComparer>>.Default,
                typeof(GenericComparerExpression<Tuple<int, OrdinalUnbuildableComparer>>));
            AssertBefore(Tuple.Create(1, (OrdinalUnbuildableComparer)null), Tuple.Create(2, (OrdinalUnbuildableComparer)null));
        }

        [TestMethod, TestCategory("Gated")]
        public void TupleWithAMemberWhoseTypeInitializerThrowsKeepsItsComparison()
        {
            Assert.IsInstanceOfType(
                ComparerExpression<ValueTuple<int, OrdinalUnbuildableStatic>>.Default,
                typeof(GenericComparableExpression<ValueTuple<int, OrdinalUnbuildableStatic>>));
            AssertBefore(ValueTuple.Create(1, (OrdinalUnbuildableStatic)null), ValueTuple.Create(2, (OrdinalUnbuildableStatic)null));
        }

        // The fallback is decided when the default is chosen, so the first comparison of such a tuple does not throw.
        [TestMethod, TestCategory("Gated")]
        public void TupleWithAMemberThatCannotBeBuiltComparesWithoutThrowing()
        {
            AssertBefore(ValueTuple.Create(1L, (OrdinalUnbuildableComparer)null), ValueTuple.Create(2L, (OrdinalUnbuildableComparer)null));
            AssertBefore(ValueTuple.Create(1L, (OrdinalUnbuildableStatic)null), ValueTuple.Create(2L, (OrdinalUnbuildableStatic)null));
        }

        // A member declared object or as an interface takes that type's default, the BCL comparer, which orders strings by
        // culture: "a" before "B" in each culture here, where ordinal order puts "B" (0x42) first.
        [TestMethod, TestCategory("Gated")]
        public void ObjectDeclaredTupleMemberHoldingStringsKeepsCultureOrder()
            => OrdinalCultures.UnderEach(() => AssertBefore(ValueTuple.Create((object)"a", 1), ValueTuple.Create((object)"B", 1)));

        [TestMethod, TestCategory("Gated")]
        public void InterfaceDeclaredTupleMemberHoldingStringsKeepsCultureOrder()
            => OrdinalCultures.UnderEach(() => AssertBefore(Tuple.Create((IComparable)"a", 1), Tuple.Create((IComparable)"B", 1)));

        // Members with only the generic IComparable<T>: System.Tuple's own comparison cannot compare two of them (it needs
        // the non-generic IComparable). Compared member by member, the member type's CompareTo decides.
        [TestMethod, TestCategory("Gated")]
        public void SystemTupleComparesMembersThatAreOnlyGenericallyComparable()
            => AssertBefore(Tuple.Create(new OrdinalSymbol { Name = "B" }, 1), Tuple.Create(new OrdinalSymbol { Name = "a" }, 1));

        [TestMethod, TestCategory("Gated")]
        public void NullableValueTupleWithoutAValueSortsFirst()
        {
            AssertBefore<ValueTuple<string, int>?>(null, ValueTuple.Create("a", 1));
            Assert.AreEqual(0, Sign<ValueTuple<string, int>?>(null, null));
        }

        private static int Sign<T>(T x, T y) => Math.Sign(ComparerExpression<T>.Default.GetCompareExpr().Compile()(x, y));

        private static void AssertBefore<T>(T smaller, T larger)
        {
            Assert.AreEqual(-1, Sign(smaller, larger), "compare(smaller, larger)");
            Assert.AreEqual(1, Sign(larger, smaller), "compare(larger, smaller)");
        }
    }

    // Checkpoints, in row mode.
    [TestClass]
    public class OrdinalStringCheckpointTests : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        public OrdinalStringCheckpointTests()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(true)) { }

        // A checkpoint written before the change, version 2.0.0, is refused.
        [TestMethod, TestCategory("Gated")]
        public void RestoreRefusesAVersion200Checkpoint()
        {
            var state = new MemoryStream();
            var first = new QueryContainer();
            var input = new Subject<StreamEvent<string>>();
            var done = first.RegisterOutput(first.RegisterInput(input).Max(s => s)).ForEachAsync(e => { });
            var process = first.Restore(null);
            input.OnNext(StreamEvent.CreateInterval(1, 10, "a"));
            process.Checkpoint(state);

            var bytes = state.ToArray();
            Array.Copy(BitConverter.GetBytes(0), 0, bytes, sizeof(int), sizeof(int));

            var second = new QueryContainer();
            var done2 = second.RegisterOutput(second.RegisterInput(new Subject<StreamEvent<string>>()).Max(s => s)).ForEachAsync(e => { });
            var refused = Assert.ThrowsException<StreamProcessingException>(() => second.Restore(new MemoryStream(bytes)));
            StringAssert.Contains(refused.Message, "Found: 2.0.0");
        }

        // Checkpointed under en-US, restored under sv-SE: the order is the same.
        [TestMethod, TestCategory("Gated")]
        public void StringTopKRestoredUnderAnotherCultureGivesTheSameResults()
        {
            var state = new MemoryStream();
            OrdinalCultures.Under("en-US", () =>
            {
                var first = new QueryContainer();
                var input = new Subject<StreamEvent<string>>();
                var done = first.RegisterOutput(first.RegisterInput(input).TopK(1)).ForEachAsync(e => { });
                var process = first.Restore(null);
                input.OnNext(StreamEvent.CreateInterval(1, 100, "B"));
                input.OnNext(StreamEvent.CreateInterval(2, 100, "a"));
                process.Checkpoint(state);
            });

            state.Seek(0, SeekOrigin.Begin);
            var output = new List<StreamEvent<List<RankedEvent<string>>>>();
            OrdinalCultures.Under("sv-SE", () =>
            {
                var second = new QueryContainer();
                var input = new Subject<StreamEvent<string>>();
                var done = second.RegisterOutput(second.RegisterInput(input).TopK(1)).ForEachAsync(output.Add);
                second.Restore(state);
                input.OnNext(StreamEvent.CreateInterval(5, 100, "C"));
                input.OnCompleted();
                done.Wait();
            });

            // "a" (0x61) is above "C" (0x43) and "B" (0x42).
            Assert.AreEqual("1:a", string.Join("|", OrdinalCultures.LiveAt(output, 6, l => string.Join(",", l.Select(r => r.Rank + ":" + r.Payload)))));
        }
    }
}
