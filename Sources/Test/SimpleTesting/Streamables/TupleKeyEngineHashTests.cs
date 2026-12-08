// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // Its parameterless constructor throws, so Trill cannot build its default comparer.
    public sealed class TupleKeyThrowingDefault : IEqualityComparerExpression<TupleKeyThrowingDefault>
    {
        public TupleKeyThrowingDefault() => throw new InvalidOperationException("no default comparer");

        public TupleKeyThrowingDefault(int a) => this.A = a;

        public int A { get; }

        public Expression<Func<TupleKeyThrowingDefault, TupleKeyThrowingDefault, bool>> GetEqualsExpr() => (x, y) => x.A == y.A;

        public Expression<Func<TupleKeyThrowingDefault, int>> GetGetHashCodeExpr() => x => x.A;
    }

    internal static class TupleKeyExpected
    {
        // The groups and the pairs when the keys of two rows are equal exactly when CLASSOF gives both rows one value.
        internal static string Groups(Func<int, int> classOf) => string.Join("|", Enumerable.Range(0, 20).GroupBy(classOf).Select(g => string.Join(" ", g)));

        internal static string Pairs(Func<int, int> classOf)
            => string.Join(", ", Enumerable.Range(0, 20).SelectMany(l => Enumerable.Range(0, 20).Where(r => classOf(r) == classOf(l)).Select(r => l + "-" + r)));
    }

    // A ValueTuple or System.Tuple key, or a Nullable of a ValueTuple, is compared member by member, each member by its
    // own type's default comparer, and hashed by combining the member hashes in order (fork issue #147).
    [TestClass]
    public class TupleKeyComparerTests
    {
        private static readonly StructKeyHolder Holder1 = new StructKeyHolder();
        private static readonly StructKeyHolder Holder2 = new StructKeyHolder();

        private static readonly Tuple<int, int> NullTuple = null;
        private static readonly ValueTuple<int, int>? Empty = null;

        // Equality answers as .NET's does: a key and an equal copy, then the key and one that differs in its last member.
        [TestMethod, TestCategory("Gated")]
        public void OneMemberEqualsAsDotNet() => AssertAnswers("True False", ValueTuple.Create(1), ValueTuple.Create(1), ValueTuple.Create(1), ValueTuple.Create(2));

        [TestMethod, TestCategory("Gated")]
        public void TwoMembersEqualAsDotNet() => AssertAnswers("True False", ValueTuple.Create(1, 2), ValueTuple.Create(1, 2), ValueTuple.Create(1, 2), ValueTuple.Create(1, 3));

        [TestMethod, TestCategory("Gated")]
        public void ThreeMembersEqualAsDotNet()
            => AssertAnswers("True False", ValueTuple.Create(1, 2, 3), ValueTuple.Create(1, 2, 3), ValueTuple.Create(1, 2, 3), ValueTuple.Create(1, 2, 4));

        [TestMethod, TestCategory("Gated")]
        public void FourMembersEqualAsDotNet()
            => AssertAnswers("True False", ValueTuple.Create(1, 2, 3, 4), ValueTuple.Create(1, 2, 3, 4), ValueTuple.Create(1, 2, 3, 4), ValueTuple.Create(1, 2, 3, 5));

        [TestMethod, TestCategory("Gated")]
        public void EightMembersEqualAsDotNet()
            => AssertAnswers("True False", ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, 8), ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, 8), ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, 8), ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, 9));

        [TestMethod, TestCategory("Gated")]
        public void NineMembersEqualAsDotNet() => AssertAnswers("True False", Nine(9), Nine(9), Nine(9), Nine(10));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfNineEqualsAsDotNet() => AssertAnswers("True False", TupleNine(9), TupleNine(9), TupleNine(9), TupleNine(10));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfOneEqualsAsDotNet() => AssertAnswers("True False", Tuple.Create(1), Tuple.Create(1), Tuple.Create(1), Tuple.Create(2));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfTwoEqualsAsDotNet() => AssertAnswers("True False", Tuple.Create(1, 2), Tuple.Create(1, 2), Tuple.Create(1, 2), Tuple.Create(1, 3));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfThreeEqualsAsDotNet() => AssertAnswers("True False", Tuple.Create(1, 2, 3), Tuple.Create(1, 2, 3), Tuple.Create(1, 2, 3), Tuple.Create(1, 2, 4));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfFourEqualsAsDotNet()
            => AssertAnswers("True False", Tuple.Create(1, 2, 3, 4), Tuple.Create(1, 2, 3, 4), Tuple.Create(1, 2, 3, 4), Tuple.Create(1, 2, 3, 5));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfEightEqualsAsDotNet()
            => AssertAnswers("True False", Tuple.Create(1, 2, 3, 4, 5, 6, 7, 8), Tuple.Create(1, 2, 3, 4, 5, 6, 7, 8), Tuple.Create(1, 2, 3, 4, 5, 6, 7, 8), Tuple.Create(1, 2, 3, 4, 5, 6, 7, 9));

        [TestMethod, TestCategory("Gated")]
        public void NestedTupleEqualsAsDotNet()
            => AssertAnswers("True False", ValueTuple.Create(ValueTuple.Create(1, 2), 3), ValueTuple.Create(ValueTuple.Create(1, 2), 3), ValueTuple.Create(ValueTuple.Create(1, 2), 3), ValueTuple.Create(ValueTuple.Create(1, 4), 3));

        // A string compared to an equal string held apart, then to another string and to null.
        [TestMethod, TestCategory("Gated")]
        public void StringMemberEqualsAsDotNet()
            => AssertAnswers(
                "True False False",
                ValueTuple.Create(1, "a"),
                ValueTuple.Create(1, new string('a', 1)),
                ValueTuple.Create(1, "a"),
                ValueTuple.Create(1, "b"),
                ValueTuple.Create(1, "a"),
                ValueTuple.Create(1, (string)null));

        // Two structs that differ only in a private field.
        [TestMethod, TestCategory("Gated")]
        public void PrivateFieldStructMemberEqualsAsDotNet()
            => AssertAnswers("True False", ValueTuple.Create(1, new StructKeyPrivOnly(1)), ValueTuple.Create(1, new StructKeyPrivOnly(1)), ValueTuple.Create(1, new StructKeyPrivOnly(1)), ValueTuple.Create(1, new StructKeyPrivOnly(2)));

        // Two distinct holders whose members are equal: a class with no Equals compares its members, so the tuples are
        // equal, where .NET's tuple equality says they differ.
        [TestMethod, TestCategory("Gated")]
        public void ClassMemberWithoutEqualsComparesMembers()
        {
            var equals = EqualityComparerExpression<ValueTuple<int, StructKeyHolder>>.DefaultEqualsFunction;
            Assert.AreEqual("True True", equals(ValueTuple.Create(1, Holder1), ValueTuple.Create(1, Holder1)) + " " + equals(ValueTuple.Create(1, Holder1), ValueTuple.Create(1, Holder2)));
            Assert.IsFalse(EqualityComparer<ValueTuple<int, StructKeyHolder>>.Default.Equals(ValueTuple.Create(1, Holder1), ValueTuple.Create(1, Holder2)), ".NET's answer");
        }

        [TestMethod, TestCategory("Gated")]
        public void NullSystemTupleEqualsOnlyNull() => AssertAnswers("True False", NullTuple, NullTuple, NullTuple, Tuple.Create(1, 2));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleDoesNotEqualNull() => AssertAnswers("False", Tuple.Create(1, 2), NullTuple);

        [TestMethod, TestCategory("Gated")]
        public void EmptyNullableEqualsOnlyEmpty() => AssertAnswers("True False", Empty, Empty, Empty, Full(2));

        [TestMethod, TestCategory("Gated")]
        public void FullNullableDoesNotEqualEmpty() => AssertAnswers("False", Full(2), Empty);

        [TestMethod, TestCategory("Gated")]
        public void FullNullablesCompareTheirValues() => AssertAnswers("True False", Full(2), Full(2), Full(2), Full(3));

        // A tuple's hash is the same in every process wherever its members' hashes are: these values are fixed by the
        // combiner. A long member hashes by its low 32 bits, as a long key does, where .NET's long hash folds the two
        // halves together.
        [TestMethod, TestCategory("Gated")]
        public void OneMemberHashIsTheMembersOwnHash() => Assert.AreEqual(5, Hash(ValueTuple.Create(0x1_0000_0005L)));

        [TestMethod, TestCategory("Gated")]
        public void TwoMemberHashIsPinned() => Assert.AreEqual(337744490, Hash(ValueTuple.Create(1, 2)));

        [TestMethod, TestCategory("Gated")]
        public void ThreeMemberHashIsPinned() => Assert.AreEqual(-658732795, Hash(ValueTuple.Create(1, 2, 3)));

        [TestMethod, TestCategory("Gated")]
        public void FourMemberHashIsPinned() => Assert.AreEqual(-914620247, Hash(ValueTuple.Create(1, 2, 3, 4)));

        // Rest is the eighth member, hashed as a tuple of its own.
        [TestMethod, TestCategory("Gated")]
        public void EightMemberHashIsPinned() => Assert.AreEqual(1387137744, Hash(ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, 8)));

        [TestMethod, TestCategory("Gated")]
        public void NineMemberHashIsPinned() => Assert.AreEqual(-870907112, Hash(Nine(9)));

        [TestMethod, TestCategory("Gated")]
        public void NestedTupleHashIsPinned() => Assert.AreEqual(74448628, Hash(ValueTuple.Create(ValueTuple.Create(1, 2), 3)));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleHashesAsValueTuple() => Assert.AreEqual(337744490, Hash(Tuple.Create(1, 2)));

        [TestMethod, TestCategory("Gated")]
        public void FullNullableHashesAsItsValue() => Assert.AreEqual(337744490, Hash((ValueTuple<int, int>?)ValueTuple.Create(1, 2)));

        [TestMethod, TestCategory("Gated")]
        public void EmptyNullableHashesToZero() => Assert.AreEqual(0, Hash((ValueTuple<int, int>?)null));

        [TestMethod, TestCategory("Gated")]
        public void NullSystemTupleHashesToZero() => Assert.AreEqual(0, Hash((Tuple<int, int>)null));

        // A null member compared through IEquatable<T> (a record) equals only null: equals(null, null), equals(null, x),
        // equals(x, null).
        [TestMethod, TestCategory("Gated")]
        public void NullRecordMemberOfValueTupleAnswersAsDotNet()
            => Assert.AreEqual("True False False", NullAnswers(r => ValueTuple.Create(r, 1)));

        [TestMethod, TestCategory("Gated")]
        public void NullRecordMemberOfSystemTupleAnswersAsDotNet()
            => Assert.AreEqual("True False False", NullAnswers(r => Tuple.Create(r, 1)));

        // A null record member hashes to 0, so a tuple of it alone hashes to 0, and (null, 1) to the combiner of (0, 1).
        [TestMethod, TestCategory("Gated")]
        public void NullRecordMemberAloneHashesToZero() => Assert.AreEqual(0, Hash(ValueTuple.Create((StructKeyRecord)null)));

        [TestMethod, TestCategory("Gated")]
        public void NullRecordMemberOfValueTupleHashIsPinned() => Assert.AreEqual(885181228, Hash(ValueTuple.Create((StructKeyRecord)null, 1)));

        [TestMethod, TestCategory("Gated")]
        public void NullRecordMemberOfSystemTupleHashIsPinned() => Assert.AreEqual(885181228, Hash(Tuple.Create((StructKeyRecord)null, 1)));

        // A null anonymous-type member, whose default reads its properties, equals only null and hashes to 0, as a null
        // record member does.
        [TestMethod, TestCategory("Gated")]
        public void NullAnonymousMemberOfValueTupleAnswersAsDotNet()
            => Assert.AreEqual("True False False", NullMemberAnswers(new { A = 1 }, m => ValueTuple.Create(m, 1)));

        [TestMethod, TestCategory("Gated")]
        public void NullAnonymousMemberOfSystemTupleAnswersAsDotNet()
            => Assert.AreEqual("True False False", NullMemberAnswers(new { A = 1 }, m => Tuple.Create(m, 1)));

        [TestMethod, TestCategory("Gated")]
        public void NullAnonymousMemberOfValueTupleHashIsPinned() => Assert.AreEqual(885181228, Hash(ValueTuple.Create(NullOf(new { A = 1 }), 1)));

        [TestMethod, TestCategory("Gated")]
        public void NullAnonymousMemberOfSystemTupleHashIsPinned() => Assert.AreEqual(885181228, Hash(Tuple.Create(NullOf(new { A = 1 }), 1)));

        // A member whose default comparer cannot be built leaves the tuple on .NET's comparer.
        [TestMethod, TestCategory("Gated")]
        public void MemberWithoutDefaultKeepsDotNetComparer()
        {
            var x = ValueTuple.Create(new TupleKeyThrowingDefault(1), 1);
            AssertAnswers("True False", x, x, x, ValueTuple.Create(new TupleKeyThrowingDefault(1), 1));
            Assert.AreEqual(EqualityComparer<ValueTuple<TupleKeyThrowingDefault, int>>.Default.GetHashCode(x), Hash(x));
        }

        // The diagonal (i, i) and every ordered pair (a, b) of 0 to 255 keep at least 65,535 hash codes of 65,536.
        [TestMethod, TestCategory("Gated")]
        public void DiagonalValueTuplesKeepTheirCodes() => AssertAtLeast(65535, Enumerable.Range(0, 65536).Select(i => ValueTuple.Create(i, i)));

        [TestMethod, TestCategory("Gated")]
        public void DiagonalSystemTuplesKeepTheirCodes() => AssertAtLeast(65535, Enumerable.Range(0, 65536).Select(i => Tuple.Create(i, i)));

        [TestMethod, TestCategory("Gated")]
        public void SwappedValueTuplesKeepTheirCodes() => AssertAtLeast(65535, Grid(256, 256).Select(p => ValueTuple.Create(p[0], p[1])));

        [TestMethod, TestCategory("Gated")]
        public void SwappedSystemTuplesKeepTheirCodes() => AssertAtLeast(65535, Grid(256, 256).Select(p => Tuple.Create(p[0], p[1])));

        // 1,048,576 keys of three or four members lose at most 1.25 times the codes that random hashes would.
        [TestMethod, TestCategory("Gated")]
        public void ThreeMemberValueTuplesLoseFewCodes() => AssertFewLost(Grid(128, 128, 64).Select(g => ValueTuple.Create(g[0], g[1], g[2])));

        [TestMethod, TestCategory("Gated")]
        public void ThreeMemberSystemTuplesLoseFewCodes() => AssertFewLost(Grid(128, 128, 64).Select(g => Tuple.Create(g[0], g[1], g[2])));

        [TestMethod, TestCategory("Gated")]
        public void FourMemberValueTuplesLoseFewCodes() => AssertFewLost(Grid(32, 32, 32, 32).Select(g => ValueTuple.Create(g[0], g[1], g[2], g[3])));

        [TestMethod, TestCategory("Gated")]
        public void FourMemberSystemTuplesLoseFewCodes() => AssertFewLost(Grid(32, 32, 32, 32).Select(g => Tuple.Create(g[0], g[1], g[2], g[3])));

        private static int Hash<T>(T value) => EqualityComparerExpression<T>.DefaultGetHashCodeFunction(value);

        // VALUES are pairs, each two values one pair: Trill's answers must be .NET's, and .NET's must be EXPECTED.
        private static void AssertAnswers<T>(string expected, params T[] values)
        {
            var equals = EqualityComparerExpression<T>.DefaultEqualsFunction;
            var pairs = Enumerable.Range(0, values.Length / 2);
            Assert.AreEqual(expected, string.Join(" ", pairs.Select(i => EqualityComparer<T>.Default.Equals(values[2 * i], values[(2 * i) + 1]))), ".NET's answers");
            Assert.AreEqual(expected, string.Join(" ", pairs.Select(i => equals(values[2 * i], values[(2 * i) + 1]))));
        }

        private static string NullAnswers<TKey>(Func<StructKeyRecord, TKey> key)
        {
            var equals = EqualityComparerExpression<TKey>.DefaultEqualsFunction;
            var x = new StructKeyRecord { A = 1 };
            return equals(key(null), key(null)) + " " + equals(key(null), key(x)) + " " + equals(key(x), key(null));
        }

        // equals(key(null), key(null)), equals(key(null), key(x)), equals(key(x), key(null)), for a member type known only
        // from the example X.
        private static string NullMemberAnswers<TMember, TKey>(TMember x, Func<TMember, TKey> key)
            where TMember : class
        {
            var equals = EqualityComparerExpression<TKey>.DefaultEqualsFunction;
            return equals(key(null), key(null)) + " " + equals(key(null), key(x)) + " " + equals(key(x), key(null));
        }

        private static T NullOf<T>(T example)
            where T : class
            => null;

        private static void AssertAtLeast<T>(int least, IEnumerable<T> keys)
        {
            var codes = Codes(keys.ToList());
            Assert.IsTrue(codes >= least, codes + " codes");
        }

        private static void AssertFewLost<T>(IEnumerable<T> keys)
        {
            var list = keys.ToList();
            var lost = list.Count - Codes(list);
            var expected = (double)list.Count * (list.Count - 1) / 2 / 4294967296.0;
            Assert.IsTrue(lost <= 1.25 * expected, lost + " codes lost of " + list.Count + "; random hashes would lose " + expected);
        }

        private static int Codes<T>(List<T> keys)
        {
            var hash = EqualityComparerExpression<T>.DefaultGetHashCodeFunction;
            return new HashSet<int>(keys.Select(hash)).Count;
        }

        private static IEnumerable<int[]> Grid(params int[] sizes)
            => sizes.Aggregate(new[] { Array.Empty<int>() }.AsEnumerable(), (acc, size) => acc.SelectMany(g => Enumerable.Range(0, size).Select(v => g.Append(v).ToArray())));

        private static ValueTuple<int, int>? Full(int second) => ValueTuple.Create(1, second);

        private static ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int>> Nine(int ninth)
            => new ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int>>(1, 2, 3, 4, 5, 6, 7, ValueTuple.Create(8, ninth));

        private static Tuple<int, int, int, int, int, int, int, Tuple<int, int>> TupleNine(int ninth)
            => new Tuple<int, int, int, int, int, int, int, Tuple<int, int>>(1, 2, 3, 4, 5, 6, 7, Tuple.Create(8, ninth));
    }

    // Grouping and joining on tuple keys: which rows fall under which key and which rows pair, in each mode, with no
    // fallback to row mode.
    public abstract class TupleKeyOperatorTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal TupleKeyOperatorTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict)) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByValueTuple() => Check(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => ValueTuple.Create(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnValueTuple() => Check(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => ValueTuple.Create(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupBySystemTuple() => Check(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => Tuple.Create(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnSystemTuple() => Check(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => Tuple.Create(e.V % 2, e.V)));

        // Every fourth key is an empty nullable.
        [TestMethod, TestCategory("Gated")]
        public void GroupByNullableValueTuple()
            => Check(TupleKeyExpected.Groups(EmptyEveryFourth), () => StructKeyHelpers.Groups(e => e.V % 4 == 0 ? (ValueTuple<int, int>?)null : ValueTuple.Create(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullableValueTuple()
            => Check(TupleKeyExpected.Pairs(EmptyEveryFourth), () => StructKeyHelpers.Pairs(e => e.V % 4 == 0 ? (ValueTuple<int, int>?)null : ValueTuple.Create(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByNestedTuple() => Check(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => ValueTuple.Create(ValueTuple.Create(e.V % 2, e.V), e.V % 3)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNestedTuple() => Check(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => ValueTuple.Create(ValueTuple.Create(e.V % 2, e.V), e.V % 3)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByTupleWithString() => Check(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => ValueTuple.Create(e.V % 2, "s" + e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnTupleWithString() => Check(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => ValueTuple.Create(e.V % 2, "s" + e.V)));

        // Nine members: the keys differ only in the ninth, the second member of Rest.
        [TestMethod, TestCategory("Gated")]
        public void GroupByNineMembers()
            => Check(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int>>(0, 0, 0, 0, 0, 0, 0, ValueTuple.Create(0, e.V))));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNineMembers()
            => Check(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int>>(0, 0, 0, 0, 0, 0, 0, ValueTuple.Create(0, e.V))));

        // Every even key is a null System.Tuple.
        [TestMethod, TestCategory("Gated")]
        public void GroupByNullSystemTuple() => Check(TupleKeyExpected.Groups(NullWhenEven), () => StructKeyHelpers.Groups(e => e.V % 2 == 0 ? null : Tuple.Create(e.V, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullSystemTuple() => Check(TupleKeyExpected.Pairs(NullWhenEven), () => StructKeyHelpers.Pairs(e => e.V % 2 == 0 ? null : Tuple.Create(e.V, e.V)));

        // Every key's record member is null (read from the event, so columnar code does not take it for a constant).
        [TestMethod, TestCategory("Gated")]
        public void GroupByTupleWithNullRecord() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => ValueTuple.Create(e.V < 0 ? new StructKeyRecord() : null, e.V % 2)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnTupleWithNullRecord() => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => ValueTuple.Create(e.V < 0 ? new StructKeyRecord() : null, e.V % 2)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByTupleWithPrivateFieldStruct() => Check(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => ValueTuple.Create(new StructKeyPrivOnly(e.V), 0)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnTupleWithPrivateFieldStruct() => Check(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => ValueTuple.Create(new StructKeyPrivOnly(e.V), 0)));

        private static int EmptyEveryFourth(int v) => v % 4 == 0 ? -1 : v;

        private static int NullWhenEven(int v) => v % 2 == 0 ? -1 : v;

        private static void Check(string expected, Func<string> query)
        {
            string rows = null;
            var reports = StructKeyHelpers.Fallbacks(() => rows = query());
            Assert.AreEqual(expected, rows);
            Assert.AreEqual(0, reports.Count, string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason)));
        }
    }

    [TestClass]
    public class TupleKeyOperatorTestsRow : TupleKeyOperatorTestsBase
    {
        public TupleKeyOperatorTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class TupleKeyOperatorTestsColumnar : TupleKeyOperatorTestsBase
    {
        public TupleKeyOperatorTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class TupleKeyOperatorTestsColumnarStrict : TupleKeyOperatorTestsBase
    {
        public TupleKeyOperatorTestsColumnarStrict() : base(true, true) { }
    }

    // Loads Trill and this test assembly afresh and refuses every Microsoft.CodeAnalysis assembly, as the docs site's
    // browser host does.
    internal sealed class TupleKeyNoCompilerContext : AssemblyLoadContext
    {
        private readonly string folder;

        public TupleKeyNoCompilerContext(string folder)
            : base("TupleKeyNoCompiler", isCollectible: true) => this.folder = folder;

        // Every call in the context, through reflection, so an exception thrown inside comes back in a
        // TargetInvocationException.
        public static string Run(string method)
        {
            var context = new TupleKeyNoCompilerContext(Path.GetDirectoryName(typeof(TupleKeyNoCompilerContext).Assembly.Location));
            try
            {
                var entry = context.LoadFromAssemblyName(typeof(TupleKeyNoCompilerEntry).Assembly.GetName()).GetType(typeof(TupleKeyNoCompilerEntry).FullName);
                Assert.AreNotSame(typeof(TupleKeyNoCompilerEntry), entry);
                return (string)entry.GetMethod(method).Invoke(null, null);
            }
            finally
            {
                context.Unload();
            }
        }

        protected override Assembly Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
                throw new FileNotFoundException("Refused by the test: " + assemblyName.FullName, assemblyName.Name);
            if (assemblyName.Name == typeof(Config).Assembly.GetName().Name || assemblyName.Name == typeof(TupleKeyNoCompilerEntry).Assembly.GetName().Name)
                return this.LoadFromAssemblyPath(Path.Combine(this.folder, assemblyName.Name + ".dll"));
            return null;
        }
    }

    // Run only inside TupleKeyNoCompilerContext, where Trill and these types are their own copies.
    public static class TupleKeyNoCompilerEntry
    {
        // Equality of a key with an equal key and with another key, then whether the equal keys hash alike.
        public static string CompareValueTuples() => Compare(ValueTuple.Create(1, 2), ValueTuple.Create(1, 2), ValueTuple.Create(1, 3));

        public static string CompareSystemTuplesAndNullables()
            => Compare(Tuple.Create(1, 2), Tuple.Create(1, 2), null) + " " + Compare<ValueTuple<int, int>?>(ValueTuple.Create(1, 2), ValueTuple.Create(1, 2), null);

        public static string GroupByValueTupleInRowMode()
        {
            Config.ForceRowBasedExecution = true;
            return StructKeyHelpers.Groups(e => ValueTuple.Create(e.V % 2, e.V));
        }

        // Shows that code in the context cannot reach the compiler.
        public static string UseCompiler() => Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetText(Microsoft.CodeAnalysis.CSharp.SyntaxKind.EventKeyword);

        private static string Compare<T>(T a, T equal, T other)
        {
            var equals = EqualityComparerExpression<T>.DefaultEqualsFunction;
            var hash = EqualityComparerExpression<T>.DefaultGetHashCodeFunction;
            return equals(a, equal) + " " + equals(a, other) + " " + (hash(a) == hash(equal));
        }
    }

    // Choosing the default comparer of a tuple key, and a row-mode query on it, need no compiler assembly.
    [TestClass]
    public class TupleKeyNoCompilerTests
    {
        // The control: code in the context cannot load the compiler.
        [TestMethod, TestCategory("Gated")]
        public void CodeInContextCannotReachCompiler()
            => StringAssert.Contains(Refusal(() => TupleKeyNoCompilerContext.Run(nameof(TupleKeyNoCompilerEntry.UseCompiler))), "Microsoft.CodeAnalysis.CSharp");

        [TestMethod, TestCategory("Gated")]
        public void ComparerOfValueTupleNeedsNoCompiler() => Assert.AreEqual("True False True", TupleKeyNoCompilerContext.Run(nameof(TupleKeyNoCompilerEntry.CompareValueTuples)));

        [TestMethod, TestCategory("Gated")]
        public void ComparerOfSystemTupleAndNullableNeedsNoCompiler()
            => Assert.AreEqual("True False True True False True", TupleKeyNoCompilerContext.Run(nameof(TupleKeyNoCompilerEntry.CompareSystemTuplesAndNullables)));

        [TestMethod, TestCategory("Gated")]
        public void RowModeGroupByValueTupleNeedsNoCompiler()
            => Assert.AreEqual(StructKeyHelpers.EachAlone(), TupleKeyNoCompilerContext.Run(nameof(TupleKeyNoCompilerEntry.GroupByValueTupleInRowMode)));

        // The whole exception chain the call raises, outer first, which must hold a load failure.
        private static string Refusal(Func<object> call)
        {
            try
            {
                call();
            }
            catch (Exception e)
            {
                var chain = e.ToString();
                for (var inner = e; inner != null; inner = inner.InnerException)
                {
                    if (inner is FileNotFoundException || inner is FileLoadException) return chain;
                }

                Assert.Fail("no load failure: " + chain);
            }

            Assert.Fail("no exception");
            return null;
        }
    }

    // Grouping on a tuple key whose anonymous-type member is null for every row: the keys are equal within each parity.
    // An anonymous key cannot be named by generated code, so in the columnar class the grouping falls back to row mode:
    // one CodeGenerationFailed report, from GroupNestedStreamable. The row class reports nothing. The strict columnar
    // class may not fall back: the query throws at Subscribe, where GroupAggregate builds its operators, and reports
    // nothing.
    public abstract class TupleKeyNullAnonymousTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private readonly bool columnar;
        private readonly bool strict;

        internal TupleKeyNullAnonymousTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        [TestMethod, TestCategory("Gated")]
        public void GroupByValueTupleWithNullAnonymous()
            => this.Check(() => StructKeyHelpers.Groups(e => ValueTuple.Create(e.V < 0 ? new { A = e.V } : null, e.V % 2)));

        [TestMethod, TestCategory("Gated")]
        public void GroupBySystemTupleWithNullAnonymous()
            => this.Check(() => StructKeyHelpers.Groups(e => Tuple.Create(e.V < 0 ? new { A = e.V } : null, e.V % 2)));

        private static string Refused(Func<string> query)
        {
            var error = Assert.ThrowsException<InvalidOperationException>(query);
            StringAssert.StartsWith(error.Message, "Code Generation failed when it wasn't supposed to! Operator: Group.");
            return null;
        }

        private void Check(Func<string> query)
        {
            string rows = null;
            var reports = StructKeyHelpers.Fallbacks(() => rows = this.strict ? Refused(query) : query());
            if (!this.strict) Assert.AreEqual(StructKeyHelpers.ByParity(), rows);
            Assert.AreEqual(this.columnar && !this.strict ? "GroupNestedStreamable`3 CodeGenerationFailed" : string.Empty, string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason)));
        }
    }

    [TestClass]
    public class TupleKeyNullAnonymousTestsRow : TupleKeyNullAnonymousTestsBase
    {
        public TupleKeyNullAnonymousTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class TupleKeyNullAnonymousTestsColumnar : TupleKeyNullAnonymousTestsBase
    {
        public TupleKeyNullAnonymousTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class TupleKeyNullAnonymousTestsColumnarStrict : TupleKeyNullAnonymousTestsBase
    {
        public TupleKeyNullAnonymousTestsColumnarStrict() : base(true, true) { }
    }

    // A struct that holds itself through a System.Tuple: the member of Tuple<TupleKeyNode> leads back to the tuple.
    public struct TupleKeyNode
    {
        public Tuple<TupleKeyNode> Next;
    }

    // The same through a private field, which the test for a member that leads back reads too. No public property, so
    // it is compared by its fields.
    public struct TupleKeyPrivateNode
    {
        private readonly Tuple<TupleKeyPrivateNode> next;

        public TupleKeyPrivateNode(Tuple<TupleKeyPrivateNode> next) => this.next = next;

        public Tuple<TupleKeyPrivateNode> GetNext() => this.next;
    }

    // Two structs that hold each other through System.Tuple: each tuple's member leads back to that tuple.
    public struct TupleKeyCycleA
    {
        public Tuple<TupleKeyCycleB> X;
    }

    public struct TupleKeyCycleB
    {
        public Tuple<TupleKeyCycleA> Y;
    }

    // A class that leads back to Tuple<TupleKeyDerived, int> only through a private field it inherits.
    public class TupleKeyBase
    {
        private readonly Tuple<TupleKeyDerived, int> held;

        protected TupleKeyBase(Tuple<TupleKeyDerived, int> held) => this.held = held;

        public Tuple<TupleKeyDerived, int> Held => this.held;
    }

    public sealed class TupleKeyDerived : TupleKeyBase
    {
        public TupleKeyDerived()
            : base(null) { }
    }

    // A comparer whose build asked for itself again would recurse until the stack overflowed and ended the process, so
    // each case runs in a child process (this assembly, started through Program.Main). The test waits for the child to
    // exit, with no time limit, and checks its exit code and line.
    internal static class TupleKeyCycleChild
    {
        public const string Flag = "--tuple-key-cycle-child";

        // ARGS[1] names the type whose default comparer is built first. Prints one line and exits.
        public static void RunChild(string[] args)
        {
            var line = args[1] switch
            {
                "ValueTuple" => Answers(n => ValueTuple.Create(n)),
                "Tuple" => Answers(n => Tuple.Create(n)),
                "PrivateField" => PrivateField(),
                "PairFromA" => Pair(() => EqualityComparerExpression<TupleKeyCycleA>.Default),
                "PairFromTupleB" => Pair(() => EqualityComparerExpression<Tuple<TupleKeyCycleB>>.Default),
                _ => Answers(n => n),
            };
            Console.WriteLine(line);
            Console.Out.Flush();
            Environment.Exit(0);
        }

        // "exit CODE: LINE", or the first line of stderr when the child printed no line.
        public static string Start(string type)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add(typeof(TupleKeyCycleChild).Assembly.Location);
            start.ArgumentList.Add(Flag);
            start.ArgumentList.Add(type);
            using var child = System.Diagnostics.Process.Start(start);
            var output = child.StandardOutput.ReadToEndAsync();
            var error = child.StandardError.ReadToEndAsync();
            child.WaitForExit();
            var line = output.Result.Trim();
            return "exit " + child.ExitCode + ": " + (line.Length == 0 ? "no line; " + error.Result.Split('\n')[0].Trim() : line);
        }

        // A key whose node has no next, two equal keys whose nodes have one, equality, whether the equal keys hash alike,
        // and whether Tuple<TupleKeyNode>, whose member leads back to it, hashes as .NET's comparer does.
        private static string Answers<T>(Func<TupleKeyNode, T> wrap)
        {
            var equals = EqualityComparerExpression<T>.DefaultEqualsFunction;
            var hash = EqualityComparerExpression<T>.DefaultGetHashCodeFunction;
            var empty = wrap(default);
            var full = wrap(new TupleKeyNode { Next = Tuple.Create(default(TupleKeyNode)) });
            var copy = wrap(new TupleKeyNode { Next = Tuple.Create(default(TupleKeyNode)) });
            var tuple = Tuple.Create(new TupleKeyNode { Next = Tuple.Create(default(TupleKeyNode)) });
            return equals(empty, empty) + " " + equals(full, copy) + " " + equals(empty, full) + " " + (hash(full) == hash(copy)) + "; Tuple hashes as .NET's: " + HashesAsDotNet(tuple);
        }

        private static string PrivateField()
            => "Tuple hashes as .NET's: " + HashesAsDotNet(Tuple.Create(new TupleKeyPrivateNode(Tuple.Create(default(TupleKeyPrivateNode)))));

        // Builds FIRST, then reports whether each tuple of the two-type cycle hashes as .NET's comparer does.
        private static string Pair(Func<object> first)
        {
            first();
            return "Tuple<A> hashes as .NET's: " + HashesAsDotNet(Tuple.Create(new TupleKeyCycleA { X = Tuple.Create(default(TupleKeyCycleB)) }))
                + "; Tuple<B> hashes as .NET's: " + HashesAsDotNet(Tuple.Create(new TupleKeyCycleB { Y = Tuple.Create(default(TupleKeyCycleA)) }));
        }

        private static bool HashesAsDotNet<T>(T value) => EqualityComparerExpression<T>.DefaultGetHashCodeFunction(value) == EqualityComparer<T>.Default.GetHashCode(value);
    }

    // A tuple type with a member whose type leads back to it keeps .NET's comparer, whichever type is asked for first.
    // Each case but the last builds first in its own process; the others are built and answer.
    [TestClass]
    public class TupleKeyCycleTests
    {
        private const string Expected = "exit 0: True True False True; Tuple hashes as .NET's: True";

        [TestMethod, TestCategory("Gated")]
        public void ValueTupleOfSelfHoldingStructBuilds() => Assert.AreEqual(Expected, TupleKeyCycleChild.Start("ValueTuple"));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleOfSelfHoldingStructBuilds() => Assert.AreEqual(Expected, TupleKeyCycleChild.Start("Tuple"));

        [TestMethod, TestCategory("Gated")]
        public void SelfHoldingStructBuilds() => Assert.AreEqual(Expected, TupleKeyCycleChild.Start("Node"));

        [TestMethod, TestCategory("Gated")]
        public void SelfHoldingStructThroughPrivateFieldBuilds() => Assert.AreEqual("exit 0: Tuple hashes as .NET's: True", TupleKeyCycleChild.Start("PrivateField"));

        // Both tuples of a cycle through two types keep .NET's comparer, from either end.
        [TestMethod, TestCategory("Gated")]
        public void BothTuplesOfATwoTypeCycleKeepDotNetFromOneEnd()
            => Assert.AreEqual("exit 0: Tuple<A> hashes as .NET's: True; Tuple<B> hashes as .NET's: True", TupleKeyCycleChild.Start("PairFromA"));

        [TestMethod, TestCategory("Gated")]
        public void BothTuplesOfATwoTypeCycleKeepDotNetFromTheOtherEnd()
            => Assert.AreEqual("exit 0: Tuple<A> hashes as .NET's: True; Tuple<B> hashes as .NET's: True", TupleKeyCycleChild.Start("PairFromTupleB"));

        // A class member that leads back only through a private field of its base class: no build recurses here, as a
        // class keeps .NET's comparer, but the tuple keeps .NET's comparer too, because its member leads back to it.
        [TestMethod, TestCategory("Gated")]
        public void TupleWhoseMemberLeadsBackThroughAnInheritedFieldKeepsDotNetComparer()
        {
            var x = Tuple.Create(new TupleKeyDerived(), 1);
            Assert.AreEqual(EqualityComparer<Tuple<TupleKeyDerived, int>>.Default.GetHashCode(x), EqualityComparerExpression<Tuple<TupleKeyDerived, int>>.DefaultGetHashCodeFunction(x));
        }
    }
}
