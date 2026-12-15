// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Sharding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct EquatableKeyEvent
    {
        public int V;
    }

    public class EquatableKeyBase
    {
        public int Id;

        public override int GetHashCode() => this.Id;

        public override bool Equals(object obj) => obj is EquatableKeyBase b && b.Id == this.Id;
    }

    // Hides the inherited GetHashCode override with a new method that disagrees with it. Not sealed: the comparer must
    // not depend on it.
    public class EquatableKeyHiding : EquatableKeyBase, IEquatable<EquatableKeyHiding>
    {
        public new int GetHashCode() => this.Id ^ 1;

        public bool Equals(EquatableKeyHiding other) => other != null && other.Id == this.Id;
    }

    // Implements IEquatable<T>.Equals explicitly, beside a public Equals(T) that disagrees with it. Equals(object)
    // disagrees too, so only a call of the interface method finds two keys equal.
    public sealed class EquatableKeyExplicit : IEquatable<EquatableKeyExplicit>
    {
        public int Id;

        bool IEquatable<EquatableKeyExplicit>.Equals(EquatableKeyExplicit other) => other != null && other.Id == this.Id;

        public bool Equals(EquatableKeyExplicit other) => false;

        public override int GetHashCode() => this.Id;

        public override bool Equals(object obj) => false;
    }

    // The same as a struct.
    public struct EquatableKeyExplicitStruct : IEquatable<EquatableKeyExplicitStruct>
    {
        public int Id;

        readonly bool IEquatable<EquatableKeyExplicitStruct>.Equals(EquatableKeyExplicitStruct other) => other.Id == this.Id;

        public readonly bool Equals(EquatableKeyExplicitStruct other) => false;

        public override readonly int GetHashCode() => this.Id;

        public override readonly bool Equals(object obj) => false;
    }

    // A struct that hides GetHashCode with a new method and overrides nothing: compiled code calls ValueType's
    // GetHashCode, a C# call on the struct binds the new one.
    public struct EquatableKeyHidingStruct : IEquatable<EquatableKeyHidingStruct>
    {
        public int Id;

        public new readonly int GetHashCode() => this.Id ^ 1;

        public readonly bool Equals(EquatableKeyHidingStruct other) => other.Id == this.Id;
    }

    // A plain implementation: the control.
    public sealed class EquatableKeyPlain : IEquatable<EquatableKeyPlain>
    {
        public int Id;

        public bool Equals(EquatableKeyPlain other) => other != null && other.Id == this.Id;

        public override int GetHashCode() => this.Id;

        public override bool Equals(object obj) => this.Equals(obj as EquatableKeyPlain);
    }

    // Fork issue #206's key types: a record class, and a class that implements IEquatable<T>.
    public sealed record EquatableKeyRecord
    {
        public EquatableKeyRecord(int a) => this.A = a;

        public int A { get; }
    }

    public sealed class EquatableKeyClass : IEquatable<EquatableKeyClass>
    {
        public int A;

        public bool Equals(EquatableKeyClass other) => other != null && other.A == this.A;

        public override bool Equals(object obj) => this.Equals(obj as EquatableKeyClass);

        public override int GetHashCode() => this.A;
    }

    // Its typed Equals throws when given null, so a comparer that calls x.Equals(null) for a non-null x fails.
    public sealed class EquatableKeyNullThrowing : IEquatable<EquatableKeyNullThrowing>
    {
        public int A;

        public bool Equals(EquatableKeyNullThrowing other) => other.A == this.A;

        public override bool Equals(object obj) => obj is EquatableKeyNullThrowing k && this.Equals(k);

        public override int GetHashCode() => this.A;
    }

    internal static class EquatableKeyHelpers
    {
        // V = 0 to 19, each an interval over [1,11); keys built from V % 10, so 10 keys with 2 rows each.
        internal static IStreamable<Empty, EquatableKeyEvent> Input()
            => Enumerable.Range(0, 20).Select(v => StreamEvent.CreateInterval(1, 11, new EquatableKeyEvent { V = v })).ToObservable().ToStreamable();

        // V = 0 to 9, each an interval over [1,11).
        internal static IStreamable<Empty, EquatableKeyEvent> Ten()
            => Enumerable.Range(0, 10).Select(v => StreamEvent.CreateInterval(1, 11, new EquatableKeyEvent { V = v })).ToObservable().ToStreamable();

        // The group sizes, smallest first. startEdgeOnly makes the input start-edge only, which GroupAggregate runs as a
        // grouped window instead of Map and Reduce.
        internal static string Groups<TKey>(Expression<Func<EquatableKeyEvent, TKey>> key, bool startEdgeOnly)
        {
            var input = startEdgeOnly ? Input().AlterEventDuration(StreamEvent.InfinitySyncTime) : Input();
            var counts = Rows(input.GroupAggregate(key, w => w.Count(), (g, c) => c)).OrderBy(c => c).ToList();
            return counts.Count + " groups: " + string.Join(" ", counts);
        }

        // The answer for 10 keys with 2 rows each.
        internal static string TenOfTwo() => "10 groups: " + string.Join(" ", Enumerable.Repeat(2, 10));

        // A join of Ten() with itself on the key after Shard(1).ReKey. The left input is built in row mode whatever the
        // test's mode, so in a columnar test the two inputs' key hashes come from row and columnar code.
        internal static string MixedJoin<TKey>(Expression<Func<EquatableKeyEvent, TKey>> key)
        {
            var mode = Config.ForceRowBasedExecution;
            IShardedStreamable<TKey, EquatableKeyEvent> left;
            try
            {
                Config.ForceRowBasedExecution = true;
                left = Ten().Shard(1).ReKey(key);
            }
            finally
            {
                Config.ForceRowBasedExecution = mode;
            }

            var right = Ten().Shard(1).ReKey(key);
            var pairs = Rows(left.Query(right, (l, r) => l.Join(r, (a, b) => (a.V * 100) + b.V)).Unshuffle().Unshard()).OrderBy(p => p);
            return string.Join(", ", pairs.Select(p => (p / 100) + "-" + (p % 100)));
        }

        internal static string EachWithItself() => string.Join(", ", Enumerable.Range(0, 10).Select(v => v + "-" + v));

        // Fork issue #206: six rows whose keys are null for V = 0 and 3, and otherwise hold V % 2. The groups, named by
        // the key's A or "null", with their counts, in ordinal order. code gives the key's A, or -1 for a null key; each
        // output row is a number, (code + 1) * 1000 + count, so that the output stays columnar.
        internal static string NullGroups<TKey>(Expression<Func<EquatableKeyEvent, TKey>> key, Expression<Func<TKey, int>> code, bool startEdgeOnly = false)
        {
            IStreamable<Empty, EquatableKeyEvent> rows = Enumerable.Range(0, 6).Select(v => StreamEvent.CreateInterval(1, 11, new EquatableKeyEvent { V = v })).ToObservable().ToStreamable();
            if (startEdgeOnly) rows = rows.AlterEventDuration(StreamEvent.InfinitySyncTime);
            var coded = Expression.Lambda<Func<GroupSelectorInput<TKey>, ulong, long>>(
                Expression.Add(
                    Expression.Multiply(
                        Expression.Convert(Expression.Add(ReplaceParameter(code, Expression.Field(GroupParameter<TKey>(), nameof(GroupSelectorInput<TKey>.Key))), Expression.Constant(1)), typeof(long)),
                        Expression.Constant(1000L)),
                    Expression.Convert(CountParameter, typeof(long))),
                GroupParameter<TKey>(),
                CountParameter);
            return string.Join(" ", Rows(rows.GroupAggregate(key, w => w.Count(), coded))
                .Select(v => ((v / 1000) == 0 ? "null" : "A" + ((v / 1000) - 1)) + "=" + (v % 1000))
                .OrderBy(s => s, StringComparer.Ordinal));
        }

        internal const string NullGroupsAnswer = "A0=2 A1=2 null=2";

        // The row-mode reports while the query is built and run; the reporter set before is put back after.
        internal static List<RowModeReport> Fallbacks(Action query)
        {
            var reports = new ConcurrentQueue<RowModeReport>();
            var before = Config.RowModeReporter;
            Config.RowModeReporter = reports.Enqueue;
            try
            {
                query();
            }
            finally
            {
                Config.RowModeReporter = before;
            }

            return reports.ToList();
        }

        internal static List<T> Rows<T>(IStreamable<Empty, T> query)
            => query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData && (e.IsStart || e.IsInterval)).Select(e => e.Payload).ToList();

        private static readonly ParameterExpression CountParameter = Expression.Parameter(typeof(ulong), "c");

        private static readonly ConcurrentDictionary<Type, ParameterExpression> GroupParameters = new ConcurrentDictionary<Type, ParameterExpression>();

        private static ParameterExpression GroupParameter<TKey>()
            => GroupParameters.GetOrAdd(typeof(TKey), _ => Expression.Parameter(typeof(GroupSelectorInput<TKey>), "g"));

        private static Expression ReplaceParameter<TKey>(Expression<Func<TKey, int>> lambda, Expression with)
            => new Replacer(lambda.Parameters[0], with).Visit(lambda.Body);

        private sealed class Replacer : ExpressionVisitor
        {
            private readonly ParameterExpression from;
            private readonly Expression to;

            public Replacer(ParameterExpression from, Expression to)
            {
                this.from = from;
                this.to = to;
            }

            protected override Expression VisitParameter(ParameterExpression node) => node == this.from ? this.to : node;
        }
    }

    // Trill's default comparer for a key type that implements IEquatable<T> (fork issues #157 and #206). Row mode calls
    // IEquatable<T>.Equals and the virtual GetHashCode; columnar code must call the same methods, not whatever the C#
    // compiler binds to x.Equals(y) and x.GetHashCode() on the key's own type. A null key equals only a null key.
    public abstract class EquatableKeyDefaultTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // MapArity 1: GroupAggregate runs a start-edge-only input as a grouped window only then.
        internal EquatableKeyDefaultTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict).MapArity(1).ReduceArity(1)) { }

        // #157 hide-group: the key hides its base class's GetHashCode override with a new method.
        [TestMethod, TestCategory("Gated")]
        public void GroupByKeyHidingGetHashCode() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyHiding { Id = e.V % 10 }, false));

        // #157 hide-gw, which gave the right groups before the fix too: a grouped window hashes every key the same way.
        [TestMethod, TestCategory("Gated")]
        public void GroupByKeyHidingGetHashCodeStartEdges() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyHiding { Id = e.V % 10 }, true));

        // #157 hide-join: one input's key hashes from row code, the other's from columnar code.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnKeyHidingGetHashCode() => this.Check(EquatableKeyHelpers.EachWithItself(), () => EquatableKeyHelpers.MixedJoin(e => new EquatableKeyHiding { Id = e.V }));

        // The same as a struct, which overrides no GetHashCode.
        [TestMethod, TestCategory("Gated")]
        public void GroupByStructHidingGetHashCode() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyHidingStruct { Id = e.V % 10 }, false));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnStructHidingGetHashCode() => this.Check(EquatableKeyHelpers.EachWithItself(), () => EquatableKeyHelpers.MixedJoin(e => new EquatableKeyHidingStruct { Id = e.V }));

        // #157 expl-gw: the key implements IEquatable<T>.Equals explicitly beside a public Equals(T) that returns false.
        [TestMethod, TestCategory("Gated")]
        public void GroupByKeyWithExplicitEqualsStartEdges() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyExplicit { Id = e.V % 10 }, true));

        // #157 expl-group, which gave the right groups before the fix too.
        [TestMethod, TestCategory("Gated")]
        public void GroupByKeyWithExplicitEquals() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyExplicit { Id = e.V % 10 }, false));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnKeyWithExplicitEquals() => this.Check(EquatableKeyHelpers.EachWithItself(), () => EquatableKeyHelpers.MixedJoin(e => new EquatableKeyExplicit { Id = e.V }));

        // The same as a struct, which takes no null test.
        [TestMethod, TestCategory("Gated")]
        public void GroupByStructWithExplicitEqualsStartEdges() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyExplicitStruct { Id = e.V % 10 }, true));

        [TestMethod, TestCategory("Gated")]
        public void GroupByStructWithExplicitEquals() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyExplicitStruct { Id = e.V % 10 }, false));

        // #157 ctl-group, ctl-gw, ctl-join: a plain implementation.
        [TestMethod, TestCategory("Gated")]
        public void GroupByPlainKey() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyPlain { Id = e.V % 10 }, false));

        [TestMethod, TestCategory("Gated")]
        public void GroupByPlainKeyStartEdges() => this.Check(EquatableKeyHelpers.TenOfTwo(), () => EquatableKeyHelpers.Groups(e => new EquatableKeyPlain { Id = e.V % 10 }, true));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPlainKey() => this.Check(EquatableKeyHelpers.EachWithItself(), () => EquatableKeyHelpers.MixedJoin(e => new EquatableKeyPlain { Id = e.V }));

        // #206: a key that is itself null, of a record class and of a class that implements IEquatable<T>.
        [TestMethod, TestCategory("Gated")]
        public void GroupByRecordKeyWithNulls()
            => this.Check(EquatableKeyHelpers.NullGroupsAnswer, () => EquatableKeyHelpers.NullGroups(e => e.V % 3 == 0 ? null : new EquatableKeyRecord(e.V % 2), k => (object)k == null ? -1 : k.A));

        [TestMethod, TestCategory("Gated")]
        public void GroupByEquatableClassKeyWithNulls()
            => this.Check(EquatableKeyHelpers.NullGroupsAnswer, () => EquatableKeyHelpers.NullGroups(e => e.V % 3 == 0 ? null : new EquatableKeyClass { A = e.V % 2 }, k => (object)k == null ? -1 : k.A));

        // A key whose typed Equals throws on null: compiled and generated equality must not call it with null.
        [TestMethod, TestCategory("Gated")]
        public void GroupByNullThrowingKeyWithNulls()
            => this.Check(EquatableKeyHelpers.NullGroupsAnswer, () => EquatableKeyHelpers.NullGroups(e => e.V % 3 == 0 ? null : new EquatableKeyNullThrowing { A = e.V % 2 }, k => (object)k == null ? -1 : k.A));

        // The same on start-edge-only input, which GroupAggregate runs as a grouped window.
        [TestMethod, TestCategory("Gated")]
        public void GroupByNullThrowingKeyWithNullsStartEdges()
            => this.Check(EquatableKeyHelpers.NullGroupsAnswer, () => EquatableKeyHelpers.NullGroups(e => e.V % 3 == 0 ? null : new EquatableKeyNullThrowing { A = e.V % 2 }, k => (object)k == null ? -1 : k.A, true));

        protected abstract void Check(string expected, Func<string> query);
    }

    [TestClass]
    public class EquatableKeyDefaultTestsRow : EquatableKeyDefaultTestsBase
    {
        public EquatableKeyDefaultTestsRow() : base(false, false) { }

        protected override void Check(string expected, Func<string> query) => Assert.AreEqual(expected, query());
    }

    // Columnar code calls the methods row mode calls: the right rows, and no operator falls back to row mode.
    [TestClass]
    public class EquatableKeyDefaultTestsColumnar : EquatableKeyDefaultTestsBase
    {
        public EquatableKeyDefaultTestsColumnar() : base(true, false) { }

        protected override void Check(string expected, Func<string> query)
        {
            string rows = null;
            var reports = EquatableKeyHelpers.Fallbacks(() => rows = query());
            Assert.AreEqual(expected, rows);
            Assert.AreEqual(0, reports.Count, string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason + " " + r.Detail)));
        }
    }

    [TestClass]
    public class EquatableKeyDefaultTestsColumnarStrict : EquatableKeyDefaultTestsBase
    {
        public EquatableKeyDefaultTestsColumnarStrict() : base(true, true) { }

        protected override void Check(string expected, Func<string> query) => Assert.AreEqual(expected, query());
    }

    // The default comparer's functions and generated C#, read apart from any query.
    [TestClass]
    public class EquatableKeyComparerTests
    {
        // Row mode's hash is unchanged: the virtual GetHashCode, which the base class overrides, not the hiding method.
        [TestMethod, TestCategory("Gated")]
        public void HashIsTheVirtualGetHashCode()
            => Assert.AreEqual(5, EqualityComparerExpression<EquatableKeyHiding>.DefaultGetHashCodeFunction(new EquatableKeyHiding { Id = 5 }));

        // The same for a struct: ValueType's GetHashCode, which the struct does not override, not the hiding method.
        [TestMethod, TestCategory("Gated")]
        public void StructHashIsTheVirtualGetHashCode()
        {
            var key = new EquatableKeyHidingStruct { Id = 5 };
            Assert.AreNotEqual(((object)key).GetHashCode(), key.GetHashCode());
            Assert.AreEqual(((object)key).GetHashCode(), EqualityComparerExpression<EquatableKeyHidingStruct>.DefaultGetHashCodeFunction(key));
        }

        // Equality is IEquatable<T>.Equals, not the public Equals(T) that returns false.
        [TestMethod, TestCategory("Gated")]
        public void EqualsIsTheInterfaceMethod()
            => Assert.IsTrue(EqualityComparerExpression<EquatableKeyExplicit>.DefaultEqualsFunction(new EquatableKeyExplicit { Id = 5 }, new EquatableKeyExplicit { Id = 5 }));

        // equals(null, null), equals(null, x), equals(x, null), equals(x, an equal x), equals(x, an unequal y), then the
        // hashes of null and of x.
        [TestMethod, TestCategory("Gated")]
        public void NullRecordKeyComparesAsNull()
            => Assert.AreEqual("True False False True False 0 " + new EquatableKeyRecord(1).GetHashCode(), NullAnswers(c => c == 0 ? null : new EquatableKeyRecord(c)));

        [TestMethod, TestCategory("Gated")]
        public void NullEquatableClassKeyComparesAsNull()
            => Assert.AreEqual("True False False True False 0 1", NullAnswers(c => c == 0 ? null : new EquatableKeyClass { A = c }));

        // equals(x, null) must not call x.Equals(null), which throws for this key.
        [TestMethod, TestCategory("Gated")]
        public void NullThrowingKeyComparesAsNull()
            => Assert.AreEqual("True False False True False 0 1", NullAnswers(c => c == 0 ? null : new EquatableKeyNullThrowing { A = c }));

        // The generated C# names EqualityComparer<T>.Default, so the C# compiler binds the methods row mode calls.
        [TestMethod, TestCategory("Gated")]
        public void GeneratedEqualsCallsDefaultComparer()
            => Assert.AreEqual(
                "System.Collections.Generic.EqualityComparer<SimpleTesting.EquatableKeyExplicit>.Default.Equals(x, y)",
                EqualityComparerExpression<EquatableKeyExplicit>.Default.GetEqualsExpr().Body.ExpressionToCSharp());

        [TestMethod, TestCategory("Gated")]
        public void GeneratedHashCallsDefaultComparer()
            => Assert.AreEqual(
                "System.Collections.Generic.EqualityComparer<SimpleTesting.EquatableKeyHiding>.Default.GetHashCode(obj)",
                EqualityComparerExpression<EquatableKeyHiding>.Default.GetGetHashCodeExpr().Body.ExpressionToCSharp());

        // Trill's registered comparers for decimal, TimeSpan, DateTime and DateTimeOffset keep their own Equals and
        // GetHashCode, which nothing hides.
        [TestMethod, TestCategory("Gated")]
        public void RegisteredTypesKeepTheirOwnMethods()
            => Assert.AreEqual(
                "x.Equals(y) obj.GetHashCode() x.Equals(y) obj.GetHashCode() x.Equals(y) obj.GetHashCode() x.Equals(y) obj.GetHashCode()",
                string.Join(" ", Texts<decimal>().Concat(Texts<TimeSpan>()).Concat(Texts<DateTime>()).Concat(Texts<DateTimeOffset>())));

        private static IEnumerable<string> Texts<T>()
        {
            yield return EqualityComparerExpression<T>.Default.GetEqualsExpr().Body.ExpressionToCSharp();
            yield return EqualityComparerExpression<T>.Default.GetGetHashCodeExpr().Body.ExpressionToCSharp();
        }

        // KEY(0) is null; KEY(N) holds N.
        private static string NullAnswers<TKey>(Func<int, TKey> key)
        {
            var equals = EqualityComparerExpression<TKey>.DefaultEqualsFunction;
            var hash = EqualityComparerExpression<TKey>.DefaultGetHashCodeFunction;
            return equals(key(0), key(0)) + " " + equals(key(0), key(1)) + " " + equals(key(1), key(0)) + " " + equals(key(1), key(1))
                + " " + equals(key(1), key(2)) + " " + hash(key(0)) + " " + hash(key(1));
        }
    }
}
