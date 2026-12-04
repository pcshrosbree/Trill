// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading.Tasks;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct StructKeyEvent
    {
        public int V;
    }

    public struct StructKeyHeldEvent
    {
        public int V;
        public StructKeyHolder H;
    }

    // A class with no Equals of its own: its default comparer compares references.
    public sealed class StructKeyHolder
    {
        public int Value;
    }

    public struct StructKeyPublic
    {
        public long A;
        public int B;
    }

    public struct StructKeyPrivOnly
    {
        private readonly int id;

        public StructKeyPrivOnly(int id) => this.id = id;

        public override string ToString() => "PrivOnly(" + this.id + ")";
    }

    public struct StructKeyPubPriv
    {
        public int P;
        private readonly int id;

        public StructKeyPubPriv(int p, int id)
        {
            this.P = p;
            this.id = id;
        }

        public override string ToString() => "PubPriv(" + this.P + "," + this.id + ")";
    }

    public struct StructKeyRefPriv
    {
        public string S;
        private readonly int id;

        public StructKeyRefPriv(string s, int id)
        {
            this.S = s;
            this.id = id;
        }

        public override string ToString() => "RefPriv(" + this.S + "," + this.id + ")";
    }

    public struct StructKeyAutoProp
    {
        public StructKeyAutoProp(int p, int id)
        {
            this.P = p;
            this.Id = id;
        }

        public int P { get; }

        public int Id { get; }
    }

    // Holds a struct of System.Private.CoreLib whose only field is private.
    public struct StructKeyCoreLibPriv
    {
        private readonly ConfiguredValueTaskAwaitable<int> a;

        public StructKeyCoreLibPriv(int v) => this.a = new ValueTask<int>(v).ConfigureAwait(false);

        public override string ToString() => "CoreLibPriv(" + this.a.GetHashCode() + ")";
    }

    // Holds a struct of another assembly, System.Formats.Asn1, whose fields are all non-public.
    public struct StructKeyFrameworkPriv
    {
        private readonly AsnWriter.Scope s;

        public StructKeyFrameworkPriv(AsnWriter.Scope s) => this.s = s;

        public override string ToString() => "FrameworkPriv(" + this.s.GetHashCode() + ")";
    }

    public struct StructKeyClassPriv
    {
        private readonly StructKeyHolder h;

        public StructKeyClassPriv(StructKeyHolder h) => this.h = h;

        public override string ToString() => "ClassPriv(" + this.h.Value + ")";
    }

    // Its only field is the property's compiler-generated backing field.
    public struct StructKeyPrivAutoProp
    {
        public StructKeyPrivAutoProp(int id) => this.Id = id;

        private int Id { get; }

        public override string ToString() => "PrivAutoProp(" + this.Id + ")";
    }

    // Its only field is the compiler-generated field that captures the parameter.
    public struct StructKeyPrimaryCtor(int id)
    {
        public override string ToString() => "PrimaryCtor(" + id + ")";
    }

    public struct StructKeyGeneric<T>
    {
        private readonly T v;

        public StructKeyGeneric(T v) => this.v = v;

        public override string ToString() => "Generic(" + this.v + ")";
    }

    public struct StructKeyNestedPublic
    {
        public StructKeyPrivOnly Inner;
    }

    public struct StructKeyNestedPrivate
    {
        private readonly StructKeyPrivOnly inner;

        public StructKeyNestedPrivate(int id) => this.inner = new StructKeyPrivOnly(id);

        public override string ToString() => "NestedPrivate(" + this.inner + ")";
    }

    public struct StructKeyEmpty
    {
    }

    // A public property with no backing field: every field could be read, but the property keeps .NET's comparer.
    public struct StructKeyComputedProp
    {
        public int A;

        public int Twice => this.A * 2;
    }

    // Keys (a, b) and (b, a) have the same XOR hash, so only equality keeps them apart.
    public struct StructKeyTwoPriv
    {
        private readonly int a;
        private readonly int b;

        public StructKeyTwoPriv(int a, int b)
        {
            this.a = a;
            this.b = b;
        }

        public override string ToString() => "TwoPriv(" + this.a + "," + this.b + ")";
    }

    // Its field's name is a keyword, which generated C# cannot write as a member name.
    public struct StructKeyKeywordField
    {
        private readonly int @event;

        public StructKeyKeywordField(int v) => this.@event = v;

        public override string ToString() => "KeywordField(" + this.@event + ")";
    }

    internal static class StructKeyHelpers
    {
        private static readonly AsnWriter.Scope[] Scopes = NestedScopes();

        // Two holders whose members are equal.
        private static readonly StructKeyHolder[] Holders = { new StructKeyHolder(), new StructKeyHolder() };

        // V = 0 to 19, each an interval over [1,11).
        internal static IStreamable<Empty, StructKeyEvent> Input()
            => Enumerable.Range(0, 20).Select(v => StreamEvent.CreateInterval(1, 11, new StructKeyEvent { V = v })).ToObservable().ToStreamable();

        // As Input, each row holding the holder of its V's parity.
        internal static IStreamable<Empty, StructKeyHeldEvent> HeldInput()
            => Enumerable.Range(0, 20).Select(v => StreamEvent.CreateInterval(1, 11, new StructKeyHeldEvent { V = v, H = Holders[v % 2] })).ToObservable().ToStreamable();

        // 20 distinct scopes of one writer: each is one level deeper than the last.
        internal static AsnWriter.Scope Scope(int v) => Scopes[v];

        // Which rows fall under which key: the Vs of each group's rows, groups in order of their first V.
        internal static string Groups<TKey>(Expression<Func<StructKeyEvent, TKey>> key)
            => Members(Input().GroupAggregate(key, w => w.Sum(e => 1L << e.V), (g, m) => m));

        internal static string HeldGroups<TKey>(Expression<Func<StructKeyHeldEvent, TKey>> key)
            => Members(HeldInput().GroupAggregate(key, w => w.Sum(e => 1L << e.V), (g, m) => m));

        // Which left row met which right row in a self-join on the key: "left V-right V".
        internal static string Pairs<TKey>(Expression<Func<StructKeyEvent, TKey>> key)
            => Pairing(Input().Join(Input(), key, key, (l, r) => (l.V * 100) + r.V));

        internal static string HeldPairs<TKey>(Expression<Func<StructKeyHeldEvent, TKey>> key)
            => Pairing(HeldInput().Join(HeldInput(), key, key, (l, r) => (l.V * 100) + r.V));

        // The right answer for 20 distinct keys.
        internal static string EachAlone() => string.Join("|", Enumerable.Range(0, 20));

        internal static string EachWithItself() => string.Join(", ", Enumerable.Range(0, 20).Select(v => v + "-" + v));

        // The right answer when every key is equal.
        internal static string AllTogether() => string.Join(" ", Enumerable.Range(0, 20));

        internal static string EveryPair() => string.Join(", ", Enumerable.Range(0, 20).SelectMany(l => Enumerable.Range(0, 20).Select(r => l + "-" + r)));

        // The right answer for keys equal within each parity.
        internal static string ByParity() => string.Join(" ", Enumerable.Range(0, 10).Select(i => 2 * i)) + "|" + string.Join(" ", Enumerable.Range(0, 10).Select(i => (2 * i) + 1));

        internal static string WithinParity()
            => string.Join(", ", Enumerable.Range(0, 20).SelectMany(l => Enumerable.Range(0, 20).Where(r => r % 2 == l % 2).Select(r => l + "-" + r)));

        // The row-mode reports while the query is built and run.
        internal static List<RowModeReport> Fallbacks(Action query)
        {
            var reports = new ConcurrentQueue<RowModeReport>();
            Config.RowModeReporter = reports.Enqueue;
            try
            {
                query();
            }
            finally
            {
                Config.RowModeReporter = null;
            }

            return reports.ToList();
        }

        private static string Members(IStreamable<Empty, long> groups)
            => string.Join("|", Rows(groups).Select(m => Enumerable.Range(0, 20).Where(v => (m & (1L << v)) != 0).ToList())
                .OrderBy(vs => vs[0]).Select(vs => string.Join(" ", vs)));

        private static string Pairing(IStreamable<Empty, int> pairs)
            => string.Join(", ", Rows(pairs).OrderBy(p => p).Select(p => (p / 100) + "-" + (p % 100)));

        private static List<T> Rows<T>(IStreamable<Empty, T> query)
            => query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData && (e.IsStart || e.IsInterval)).Select(e => e.Payload).ToList();

        private static AsnWriter.Scope[] NestedScopes()
        {
            var writer = new AsnWriter(AsnEncodingRules.DER);
            return Enumerable.Range(0, 20).Select(_ => writer.PushSequence()).ToArray();
        }
    }

    // A struct key with no public property and no equality of its own is compared and hashed by every instance field,
    // public or not (fork issue #153), in each mode. Every key below is distinct for each of the 20 rows, except the
    // class-field case, whose keys are equal within a parity, and the empty struct.
    public abstract class StructKeyPrivateFieldTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal StructKeyPrivateFieldTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict)) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByPublicFields() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyPublic { A = e.V, B = 0 }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPublicFields() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyPublic { A = e.V, B = 0 }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyPrivOnly(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyPrivOnly(e.V)));

        // The keys differ only in the private field within a parity.
        [TestMethod, TestCategory("Gated")]
        public void GroupByPublicAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyPubPriv(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPublicAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyPubPriv(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByStringAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyRefPriv("s", e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnStringAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyRefPriv("s", e.V)));

        // A struct with properties keeps .NET's comparer.
        [TestMethod, TestCategory("Gated")]
        public void GroupByAutoProperties() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyAutoProp(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAutoProperties() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyAutoProp(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByKeyValuePair() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new KeyValuePair<int, int>(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnKeyValuePair() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new KeyValuePair<int, int>(e.V % 2, e.V)));

        // The same structs held in an anonymous type, whose members compare by their own types' comparers.
        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfPublicFields() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new { K = new StructKeyPublic { A = e.V, B = 0 } }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfPublicFields() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new { K = new StructKeyPublic { A = e.V, B = 0 } }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new { K = new StructKeyPrivOnly(e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new { K = new StructKeyPrivOnly(e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfPublicAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new { K = new StructKeyPubPriv(e.V % 2, e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfPublicAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new { K = new StructKeyPubPriv(e.V % 2, e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfStringAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new { K = new StructKeyRefPriv("s", e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfStringAndPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new { K = new StructKeyRefPriv("s", e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfAutoProperties() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new { K = new StructKeyAutoProp(e.V % 2, e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfAutoProperties() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new { K = new StructKeyAutoProp(e.V % 2, e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfKeyValuePair() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new { K = new KeyValuePair<int, int>(e.V % 2, e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfKeyValuePair() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new { K = new KeyValuePair<int, int>(e.V % 2, e.V) }));

        // A CoreLib struct whose field is private keeps .NET's comparer: generated code cannot read the field.
        [TestMethod, TestCategory("Gated")]
        public void GroupByCoreLibStruct() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new ValueTask<int>(e.V).ConfigureAwait(false)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnCoreLibStruct() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new ValueTask<int>(e.V).ConfigureAwait(false)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByCoreLibStructInPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyCoreLibPriv(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnCoreLibStructInPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyCoreLibPriv(e.V)));

        // A struct of another framework assembly is read by its fields: generated code may read them.
        [TestMethod, TestCategory("Gated")]
        public void GroupByFrameworkStruct() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => StructKeyHelpers.Scope(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnFrameworkStruct() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => StructKeyHelpers.Scope(e.V)));

        // A private field of a class with no Equals compares references: the rows of one parity hold one holder.
        [TestMethod, TestCategory("Gated")]
        public void GroupByPrivateFieldOfClass() => Assert.AreEqual(StructKeyHelpers.ByParity(), StructKeyHelpers.HeldGroups(e => new StructKeyClassPriv(e.H)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrivateFieldOfClass() => Assert.AreEqual(StructKeyHelpers.WithinParity(), StructKeyHelpers.HeldPairs(e => new StructKeyClassPriv(e.H)));

        // Structs whose only field is compiler-generated keep .NET's comparer: generated code cannot name the field.
        [TestMethod, TestCategory("Gated")]
        public void GroupByPrivateAutoProperty() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyPrivAutoProp(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrivateAutoProperty() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyPrivAutoProp(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByPrimaryConstructor() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyPrimaryCtor(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrimaryConstructor() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyPrimaryCtor(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByGenericStruct() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyGeneric<int>(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnGenericStruct() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyGeneric<int>(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByNestedStructInPublicField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyNestedPublic { Inner = new StructKeyPrivOnly(e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNestedStructInPublicField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyNestedPublic { Inner = new StructKeyPrivOnly(e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByNestedStructInPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyNestedPrivate(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNestedStructInPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyNestedPrivate(e.V)));

        // Every empty struct equals every other.
        [TestMethod, TestCategory("Gated")]
        public void GroupByEmptyStruct() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.Groups(e => new StructKeyEmpty()));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEmptyStruct() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.Pairs(e => new StructKeyEmpty()));

        // Row V's key is (V, 19 - V): rows V and 19 - V hold the same values swapped, which hash alike.
        [TestMethod, TestCategory("Gated")]
        public void GroupByCollidingPrivateFields() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyTwoPriv(e.V, 19 - e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnCollidingPrivateFields() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyTwoPriv(e.V, 19 - e.V)));

        // A struct whose field is named by a keyword keeps .NET's comparer.
        [TestMethod, TestCategory("Gated")]
        public void GroupByKeywordField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyHelpers.Groups(e => new StructKeyKeywordField(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnKeywordField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), StructKeyHelpers.Pairs(e => new StructKeyKeywordField(e.V)));

        // Held in a private field, that struct's assembly is not among generated code's references, so columnar mode
        // falls back to row mode and strict columnar mode refuses the query.
        protected static string GroupsOfFrameworkStructInPrivateField() => StructKeyHelpers.Groups(e => new StructKeyFrameworkPriv(StructKeyHelpers.Scope(e.V)));

        protected static string PairsOfFrameworkStructInPrivateField() => StructKeyHelpers.Pairs(e => new StructKeyFrameworkPriv(StructKeyHelpers.Scope(e.V)));
    }

    [TestClass]
    public class StructKeyPrivateFieldTestsRow : StructKeyPrivateFieldTestsBase
    {
        public StructKeyPrivateFieldTestsRow() : base(false, false) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByFrameworkStructInPrivateField() => Assert.AreEqual(StructKeyHelpers.EachAlone(), GroupsOfFrameworkStructInPrivateField());

        [TestMethod, TestCategory("Gated")]
        public void JoinOnFrameworkStructInPrivateField() => Assert.AreEqual(StructKeyHelpers.EachWithItself(), PairsOfFrameworkStructInPrivateField());
    }

    [TestClass]
    public class StructKeyPrivateFieldTestsColumnar : StructKeyPrivateFieldTestsBase
    {
        public StructKeyPrivateFieldTestsColumnar() : base(true, false) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByFrameworkStructInPrivateFieldFallsBack() => AssertFallback(StructKeyHelpers.EachAlone(), GroupsOfFrameworkStructInPrivateField);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnFrameworkStructInPrivateFieldFallsBack() => AssertFallback(StructKeyHelpers.EachWithItself(), PairsOfFrameworkStructInPrivateField);

        // Columnar code reads the fields itself: the right rows, and no operator falls back to row mode.
        [TestMethod, TestCategory("Gated")]
        public void GroupByPrivateFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new StructKeyPrivOnly(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrivateFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new StructKeyPrivOnly(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByPublicAndPrivateFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new StructKeyPubPriv(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPublicAndPrivateFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new StructKeyPubPriv(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByStringAndPrivateFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new StructKeyRefPriv("s", e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnStringAndPrivateFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new StructKeyRefPriv("s", e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAutoPropertiesStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new StructKeyAutoProp(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAutoPropertiesStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new StructKeyAutoProp(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByKeyValuePairStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new KeyValuePair<int, int>(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnKeyValuePairStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new KeyValuePair<int, int>(e.V % 2, e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByPrivateAutoPropertyStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new StructKeyPrivAutoProp(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrivateAutoPropertyStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new StructKeyPrivAutoProp(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByPrimaryConstructorStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new StructKeyPrimaryCtor(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrimaryConstructorStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new StructKeyPrimaryCtor(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByKeywordFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new StructKeyKeywordField(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnKeywordFieldStaysColumnar() => AssertNoFallback(StructKeyHelpers.EachWithItself(), () => StructKeyHelpers.Pairs(e => new StructKeyKeywordField(e.V)));

        private static void AssertNoFallback(string expected, Func<string> query)
        {
            string rows = null;
            var reports = StructKeyHelpers.Fallbacks(() => rows = query());
            Assert.AreEqual(expected, rows);
            Assert.AreEqual(0, reports.Count, string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason)));
        }

        private static void AssertFallback(string expected, Func<string> query)
        {
            string rows = null;
            var reports = StructKeyHelpers.Fallbacks(() => rows = query());
            Assert.AreEqual(expected, rows);
            Assert.IsTrue(reports.Any(r => r.Reason == RowModeReason.CodeGenerationFailed), string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason)));
        }
    }

    [TestClass]
    public class StructKeyPrivateFieldTestsColumnarStrict : StructKeyPrivateFieldTestsBase
    {
        public StructKeyPrivateFieldTestsColumnarStrict() : base(true, true) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByFrameworkStructInPrivateFieldIsRefused() => AssertRefused(GroupsOfFrameworkStructInPrivateField);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnFrameworkStructInPrivateFieldIsRefused() => AssertRefused(PairsOfFrameworkStructInPrivateField);

        // Generated code does not compile without the assembly's reference, CS0012.
        private static void AssertRefused(Func<string> query)
        {
            Exception thrown = null;
            try
            {
                query();
            }
            catch (Exception e)
            {
                thrown = e;
            }

            while (thrown is AggregateException && thrown.InnerException != null) thrown = thrown.InnerException;
            Assert.IsInstanceOfType(thrown, typeof(InvalidOperationException));
            StringAssert.Contains(thrown.Message, "CS0012");
        }
    }

    // The default comparer of a struct read by its fields hashes each field by its own type's default comparer and
    // combines the hashes with XOR, where .NET's comparer would use ValueType.GetHashCode.
    [TestClass]
    public class StructKeyComparerTests
    {
        [TestMethod, TestCategory("Gated")]
        public void PrivateFieldIsHashed()
            => Assert.AreEqual(5, EqualityComparerExpression<StructKeyPrivOnly>.DefaultGetHashCodeFunction(new StructKeyPrivOnly(5)));

        [TestMethod, TestCategory("Gated")]
        public void PublicAndPrivateFieldsAreHashed()
            => Assert.AreEqual(1 ^ 6, EqualityComparerExpression<StructKeyPubPriv>.DefaultGetHashCodeFunction(new StructKeyPubPriv(1, 6)));

        // Two keys that differ only in the private field: whatever the string hashes to, XOR leaves 5 ^ 6 between them.
        [TestMethod, TestCategory("Gated")]
        public void StringAndPrivateFieldsAreHashed()
            => Assert.AreEqual(
                5 ^ 6,
                EqualityComparerExpression<StructKeyRefPriv>.DefaultGetHashCodeFunction(new StructKeyRefPriv("s", 5))
                ^ EqualityComparerExpression<StructKeyRefPriv>.DefaultGetHashCodeFunction(new StructKeyRefPriv("s", 6)));

        // Equality read apart from the hash: keys equal in every private field, and keys whose fields are swapped.
        [TestMethod, TestCategory("Gated")]
        public void EqualPrivateFieldsAreEqual()
            => Assert.IsTrue(EqualityComparerExpression<StructKeyTwoPriv>.DefaultEqualsFunction(new StructKeyTwoPriv(1, 2), new StructKeyTwoPriv(1, 2)));

        [TestMethod, TestCategory("Gated")]
        public void SwappedPrivateFieldsAreUnequal()
            => Assert.IsFalse(EqualityComparerExpression<StructKeyTwoPriv>.DefaultEqualsFunction(new StructKeyTwoPriv(1, 2), new StructKeyTwoPriv(2, 1)));

        [TestMethod, TestCategory("Gated")]
        public void StructWithPropertyKeepsDotNetHash()
        {
            var key = new StructKeyComputedProp { A = 5 };
            Assert.AreEqual(EqualityComparer<StructKeyComputedProp>.Default.GetHashCode(key), EqualityComparerExpression<StructKeyComputedProp>.DefaultGetHashCodeFunction(key));
        }

        // A CoreLib struct whose fields are all public is still read by its fields.
        [TestMethod, TestCategory("Gated")]
        public void CoreLibStructOfPublicFieldsIsHashed()
            => Assert.AreEqual(5 ^ 6, EqualityComparerExpression<FILETIME>.DefaultGetHashCodeFunction(new FILETIME { dwLowDateTime = 5, dwHighDateTime = 6 }));

        // A CoreLib inline array keeps .NET's comparer, which refuses it, where reading its one field would compare
        // only the first element.
        [TestMethod, TestCategory("Gated")]
        public void CoreLibInlineArrayKeepsDotNetComparer()
        {
            var a = default(InlineArray2<int>);
            a[1] = 1;
            Assert.ThrowsException<NotSupportedException>(() => EqualityComparerExpression<InlineArray2<int>>.DefaultEqualsFunction(a, default));
        }
    }
}
