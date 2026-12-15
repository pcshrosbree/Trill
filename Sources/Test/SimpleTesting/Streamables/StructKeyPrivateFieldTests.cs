// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Loader;
using System.Threading;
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

    // A class with no Equals of its own: its default comparer compares its members.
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

    // Classes compared through their own IEquatable<T>, which throws on a null receiver.
    public sealed record StructKeyRecord
    {
        public int A { get; init; }
    }

    public sealed class StructKeyEquatable : IEquatable<StructKeyEquatable>
    {
        public int A;

        public bool Equals(StructKeyEquatable other) => other != null && other.A == this.A;

        public override bool Equals(object obj) => this.Equals(obj as StructKeyEquatable);

        public override int GetHashCode() => this.A;
    }

    // Its == and != operators throw: a null test that called them would fail.
    public sealed class StructKeyThrowingEquality : IEquatable<StructKeyThrowingEquality>
    {
        public int A;

        public static bool operator ==(StructKeyThrowingEquality a, StructKeyThrowingEquality b) => throw new InvalidOperationException("== called");

        public static bool operator !=(StructKeyThrowingEquality a, StructKeyThrowingEquality b) => throw new InvalidOperationException("!= called");

        public bool Equals(StructKeyThrowingEquality other) => other is not null && other.A == this.A;

        public override bool Equals(object obj) => this.Equals(obj as StructKeyThrowingEquality);

        public override int GetHashCode() => this.A;
    }

    // Held only inside the keys below, never as a key itself.
    public struct StructKeyPublicRecordHolder
    {
        public StructKeyRecord R;
    }

    public struct StructKeyPrivateRecordHolder
    {
        private readonly StructKeyRecord r;

        public StructKeyPrivateRecordHolder(StructKeyRecord r) => this.r = r;
    }

    public struct StructKeyNestedPublicRecord
    {
        private readonly StructKeyPublicRecordHolder h;

        public StructKeyNestedPublicRecord(StructKeyRecord r) => this.h = new StructKeyPublicRecordHolder { R = r };
    }

    public struct StructKeyNestedPrivateRecord
    {
        private readonly StructKeyPrivateRecordHolder h;

        public StructKeyNestedPrivateRecord(StructKeyRecord r) => this.h = new StructKeyPrivateRecordHolder(r);
    }

    public struct StructKeyPrivateEquatable
    {
        private readonly StructKeyEquatable c;

        public StructKeyPrivateEquatable(StructKeyEquatable c) => this.c = c;
    }

    public struct StructKeyPublicEquatable
    {
        public StructKeyEquatable C;
    }

    public struct StructKeyPrivateThrowingEquality
    {
        private readonly StructKeyThrowingEquality c;

        public StructKeyPrivateThrowingEquality(StructKeyThrowingEquality c) => this.c = c;
    }

    // A public struct with two private int fields named a and a followed by U+200D ZERO WIDTH JOINER, a format
    // character, and a constructor that sets them. C# cannot write that name, so the struct is emitted, saved next to
    // this assembly and loaded from there, where generated code can reference it. The C# compiler drops a format
    // character from a name it reads, so code generated from the field names would read a twice.
    internal static class StructKeyFormatName
    {
        private static readonly Lazy<ConstructorInfo> Constructor = new Lazy<ConstructorInfo>(Emit);

        // Which rows fall under which key, as StructKeyHelpers.Groups; row V's key is (V % 2, V), so every key differs.
        internal static string Groups()
        {
            var ctor = Constructor.Value;
            var e = Expression.Parameter(typeof(StructKeyEvent), "e");
            var v = Expression.Field(e, nameof(StructKeyEvent.V));
            var key = Expression.Lambda(
                typeof(Func<,>).MakeGenericType(typeof(StructKeyEvent), ctor.DeclaringType),
                Expression.New(ctor, Expression.Modulo(v, Expression.Constant(2)), v),
                e);
            var groups = typeof(StructKeyHelpers).GetMethod(nameof(StructKeyHelpers.Groups), BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(ctor.DeclaringType);
            try
            {
                return (string)groups.Invoke(null, new object[] { key });
            }
            catch (TargetInvocationException ex)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }

        private static ConstructorInfo Emit()
        {
            var assembly = new PersistedAssemblyBuilder(new AssemblyName("StructKeyFormatName"), typeof(object).Assembly);
            var type = assembly.DefineDynamicModule("StructKeyFormatName").DefineType(
                "StructKeyFormatName", TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.SequentialLayout, typeof(ValueType));
            var first = type.DefineField("a", typeof(int), FieldAttributes.Private);
            var second = type.DefineField("a" + (char)0x200D, typeof(int), FieldAttributes.Private);
            var ctor = type.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, new[] { typeof(int), typeof(int) });
            var il = ctor.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Stfld, first);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Stfld, second);
            il.Emit(OpCodes.Ret);
            type.CreateType();
            var path = Path.Combine(Path.GetDirectoryName(typeof(StructKeyFormatName).Assembly.Location), "StructKeyFormatName.dll");
            assembly.Save(path);
            return Assembly.LoadFrom(path).GetType("StructKeyFormatName").GetConstructor(new[] { typeof(int), typeof(int) });
        }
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
    // class-field case (whose class compares its members), the empty struct and the null-member cases, whose keys are
    // all equal.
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

        // A private field holding a class with no Equals compares the class by its members: the two holders are equal.
        [TestMethod, TestCategory("Gated")]
        public void GroupByPrivateFieldOfClass() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.HeldGroups(e => new StructKeyClassPriv(e.H)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnPrivateFieldOfClass() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.HeldPairs(e => new StructKeyClassPriv(e.H)));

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

        // Every key's only member is a null class compared through its IEquatable<T>, so all keys are equal: a public
        // or private field of a struct held in a private field, a private and a public field, an anonymous type's
        // member, and a class whose == throws, which the null test must not call.
        [TestMethod, TestCategory("Gated")]
        public void GroupByNullPublicFieldOfNestedStruct() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.Groups(e => new StructKeyNestedPublicRecord(null)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullPublicFieldOfNestedStruct() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.Pairs(e => new StructKeyNestedPublicRecord(null)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByNullPrivateFieldOfNestedStruct() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.Groups(e => new StructKeyNestedPrivateRecord(null)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullPrivateFieldOfNestedStruct() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.Pairs(e => new StructKeyNestedPrivateRecord(null)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByNullPrivateEquatableField() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.Groups(e => new StructKeyPrivateEquatable(null)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullPrivateEquatableField() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.Pairs(e => new StructKeyPrivateEquatable(null)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByNullPublicEquatableField() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.Groups(e => new StructKeyPublicEquatable { C = null }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullPublicEquatableField() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.Pairs(e => new StructKeyPublicEquatable { C = null }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfNullRecord() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.Groups(e => new { R = e.V < 0 ? new StructKeyRecord() : null }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfNullRecord() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.Pairs(e => new { R = e.V < 0 ? new StructKeyRecord() : null }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByNullFieldWithThrowingEquality() => Assert.AreEqual(StructKeyHelpers.AllTogether(), StructKeyHelpers.Groups(e => new StructKeyPrivateThrowingEquality(null)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullFieldWithThrowingEquality() => Assert.AreEqual(StructKeyHelpers.EveryPair(), StructKeyHelpers.Pairs(e => new StructKeyPrivateThrowingEquality(null)));

        // Keys whose fields a and a + U+200D differ only in the second. Without the check, generated code reads a twice:
        // columnar and strict mode then throw IndexOutOfRangeException in OnPunctuation, while row mode is right.
        [TestMethod, TestCategory("Gated")]
        public void GroupByFieldsNamedApartByFormatCharacter() => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyFormatName.Groups());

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

        // A null member compared through IEquatable<T> equals only null and hashes to 0, and a non-null one is compared
        // and hashed by its own Equals and GetHashCode: equals(null, null), equals(null, x), equals(x, null),
        // equals(x, an equal x), equals(x, an unequal y), then the hashes of the null key and of x's key.
        [TestMethod, TestCategory("Gated")]
        public void NullPrivateFieldComparesAsNull()
            => Assert.AreEqual("True False False True False 0 1", NullAnswers(c => new StructKeyPrivateEquatable(c == 0 ? null : new StructKeyEquatable { A = c })));

        // The key's hash is its one member's: the record's own hash.
        [TestMethod, TestCategory("Gated")]
        public void NullFieldOfNestedStructComparesAsNull()
            => Assert.AreEqual(
                "True False False True False 0 " + new StructKeyRecord { A = 1 }.GetHashCode(),
                NullAnswers(c => new StructKeyNestedPrivateRecord(c == 0 ? null : new StructKeyRecord { A = c })));

        // The generated C# tests the member for null as a reference, never by the member type's own ==.
        [TestMethod, TestCategory("Gated")]
        public void NullTestIsAReferenceTestInCSharp()
            => StringAssert.Contains(
                EqualityComparerExpression<StructKeyPrivateThrowingEquality>.Default.GetEqualsExpr().ExpressionToCSharp(),
                "((((System.Object)left.c) == null) ? (((System.Object)right.c) == null) : ((((System.Object)right.c) == null) ? false : System.Collections.Generic.EqualityComparer<SimpleTesting.StructKeyThrowingEquality>.Default.Equals(left.c, right.c)))");

        // KEY(0) holds null; KEY(N) holds a member with value N.
        private static string NullAnswers<TKey>(Func<int, TKey> key)
        {
            var equals = EqualityComparerExpression<TKey>.DefaultEqualsFunction;
            var hash = EqualityComparerExpression<TKey>.DefaultGetHashCodeFunction;
            return equals(key(0), key(0)) + " " + equals(key(0), key(1)) + " " + equals(key(1), key(0)) + " " + equals(key(1), key(1))
                + " " + equals(key(1), key(2)) + " " + hash(key(0)) + " " + hash(key(1));
        }
    }

    // Loads Trill and this test assembly afresh and refuses every Microsoft.CodeAnalysis assembly, as the docs site's
    // browser host does: it ships Trill without the compiler, which row mode never needs.
    internal sealed class StructKeyNoCompilerContext : AssemblyLoadContext
    {
        private readonly string folder;

        public StructKeyNoCompilerContext(string folder)
            : base("StructKeyNoCompiler", isCollectible: true) => this.folder = folder;

        // Every call in the context, through reflection; an exception thrown inside comes back unwrapped.
        public static string Run(string method)
        {
            var context = new StructKeyNoCompilerContext(Path.GetDirectoryName(typeof(StructKeyNoCompilerContext).Assembly.Location));
            try
            {
                var entry = context.LoadFromAssemblyName(typeof(StructKeyNoCompilerEntry).Assembly.GetName()).GetType(typeof(StructKeyNoCompilerEntry).FullName);
                Assert.AreNotSame(typeof(StructKeyNoCompilerEntry), entry);
                return (string)entry.GetMethod(method).Invoke(null, null);
            }
            catch (TargetInvocationException e)
            {
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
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
            if (assemblyName.Name == typeof(Config).Assembly.GetName().Name || assemblyName.Name == typeof(StructKeyNoCompilerEntry).Assembly.GetName().Name)
                return this.LoadFromAssemblyPath(Path.Combine(this.folder, assemblyName.Name + ".dll"));
            return null;
        }
    }

    // Run only inside StructKeyNoCompilerContext, where Trill and these types are their own copies.
    public static class StructKeyNoCompilerEntry
    {
        // Equality of a key with itself and with another key, then the two keys' hashes.
        public static string ComparePublicFields() => Compare(new StructKeyPublic { A = 1 }, new StructKeyPublic { A = 2 });

        public static string ComparePrivateField() => Compare(new StructKeyPrivOnly(1), new StructKeyPrivOnly(2));

        public static string GroupByPrivateFieldInRowMode()
        {
            Config.ForceRowBasedExecution = true;
            return StructKeyHelpers.Groups(e => new StructKeyPrivOnly(e.V));
        }

        // Shows that code in the context cannot reach the compiler.
        public static string UseCompiler() => Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetText(Microsoft.CodeAnalysis.CSharp.SyntaxKind.EventKeyword);

        private static string Compare<T>(T a, T b)
        {
            var equals = EqualityComparerExpression<T>.DefaultEqualsFunction;
            var hash = EqualityComparerExpression<T>.DefaultGetHashCodeFunction;
            return equals(a, a) + " " + equals(a, b) + " " + hash(a) + " " + hash(b);
        }
    }

    // Choosing the default comparer of a struct key, and a row-mode query on it, need no compiler assembly.
    [TestClass]
    public class StructKeyNoCompilerTests
    {
        // The controls: the context loads its own Trill, and refuses the compiler when asked for it and when code inside
        // it calls the compiler.
        [TestMethod, TestCategory("Gated")]
        public void ContextRefusesCompiler()
        {
            var context = new StructKeyNoCompilerContext(Path.GetDirectoryName(typeof(StructKeyNoCompilerContext).Assembly.Location));
            try
            {
                Assert.AreNotSame(typeof(Config).Assembly, context.LoadFromAssemblyName(typeof(Config).Assembly.GetName()));
                StringAssert.Contains(Refusal(() => context.LoadFromAssemblyName(new AssemblyName("Microsoft.CodeAnalysis.CSharp"))), "Microsoft.CodeAnalysis.CSharp");
            }
            finally
            {
                context.Unload();
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void CodeInContextCannotReachCompiler()
            => StringAssert.Contains(Refusal(() => StructKeyNoCompilerContext.Run(nameof(StructKeyNoCompilerEntry.UseCompiler))), "Microsoft.CodeAnalysis.CSharp");

        [TestMethod, TestCategory("Gated")]
        public void ComparerOfPublicFieldsNeedsNoCompiler()
            => Assert.AreEqual("True False 1 2", StructKeyNoCompilerContext.Run(nameof(StructKeyNoCompilerEntry.ComparePublicFields)));

        [TestMethod, TestCategory("Gated")]
        public void ComparerOfPrivateFieldNeedsNoCompiler()
            => Assert.AreEqual("True False 1 2", StructKeyNoCompilerContext.Run(nameof(StructKeyNoCompilerEntry.ComparePrivateField)));

        [TestMethod, TestCategory("Gated")]
        public void RowModeGroupByPrivateFieldNeedsNoCompiler()
            => Assert.AreEqual(StructKeyHelpers.EachAlone(), StructKeyNoCompilerContext.Run(nameof(StructKeyNoCompilerEntry.GroupByPrivateFieldInRowMode)));

        // The message of the load failure the call raises.
        private static string Refusal(Func<object> call)
        {
            try
            {
                call();
            }
            catch (IOException e) when (e is FileNotFoundException || e is FileLoadException)
            {
                return e.Message;
            }

            Assert.Fail("no load failure");
            return null;
        }
    }

    // The default comparer reads a struct by its fields only if generated C# can name each field: the name check must
    // answer as the compiler's own SyntaxFacts do, for every keyword the compiler knows, for generated names, and for
    // each UTF-16 character first and later, except that it refuses the 43 format characters, which the compiler drops.
    [TestClass]
    public class StructKeyFieldNameTests
    {
        private static readonly ModuleBuilder Structs = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("StructKeyFieldNames"), AssemblyBuilderAccess.Run).DefineDynamicModule("StructKeyFieldNames");

        private static int structCount;

        [TestMethod, TestCategory("Gated")]
        public void KeywordNamesAsCompiler()
            => AssertReadAsCompiler(Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetReservedKeywordKinds()
                .Concat(Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetContextualKeywordKinds())
                .Select(k => Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetText(k)));

        [TestMethod, TestCategory("Gated")]
        public void GeneratedNamesAsCompiler()
            => AssertReadAsCompiler(new[]
            {
                typeof(StructKeyPrivAutoProp).GetFields(BindingFlags.NonPublic | BindingFlags.Instance).Single().Name,
                typeof(StructKeyPrimaryCtor).GetFields(BindingFlags.NonPublic | BindingFlags.Instance).Single().Name,
                "<P>k__BackingField", "<id>P", "<>1__state", "CS$<>8__locals1", "@event", "event", "Event", "EVENT",
            });

        // Letters of several scripts and categories (Ll, Lm, Lo, Nl), and the other part characters (Mn, Mc, Nd, Pc, Cf),
        // each first and later; fullwidth letters that spell a keyword; a supplementary letter; the compiler's own
        // double-underscore keywords and other names with two underscores; and characters no identifier may hold. The
        // two names with a format character after the first are refused, where the compiler accepts them.
        [TestMethod, TestCategory("Gated")]
        public void OtherNamesAsCompiler()
            => AssertReadAsCompiler(2, new[]
            {
                "a", "_", "__", "_1", "1a", "a1", "\u00E9t\u00E9", "\u0434\u0430", "\u03B1\u03B2", "\u4E2D\u6587", "\u02B0a", "a\u02B0",
                "\u216B", "a\u216B", "a\u0301", "\u0301a", "a\u0903", "\u0903a", "a\u0660", "\u0660a", "a\u203F", "\u203Fa", "a\u00AD",
                "\u00ADa", "a\u200D", "\u200Da", "\uFF49\uFF46", "\U00010400", "a\U00010400", "a__b", "__arglist", "__makeref", "__reftype",
                "__refvalue", "__other", "a-b", "a b", "a.b", "a$", "a`1", "a\u00A0", "a\u2028",
            });

        // Every UTF-16 character, alone and after a letter, through the identifier check itself. It answers as the
        // compiler does except for a format character after the first: the compiler accepts it, then drops it from the
        // name, so the check refuses it. Those 43 characters, and only they, differ.
        [TestMethod, TestCategory("Gated")]
        public void EveryCharacterAsCompiler()
        {
            var check = typeof(EqualityComparerExpression<int>).GetMethod("IsIdentifier", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(check, "no identifier check");
            var formatLater = Enumerable.Range(0, 0x10000).Where(c => CharUnicodeInfo.GetUnicodeCategory((char)c) == UnicodeCategory.Format)
                .Select(c => c.ToString("X4") + " later").ToList();
            Assert.AreEqual(43, formatLater.Count);
            var differ = new List<string>();
            foreach (var name in new[] { string.Empty }.Concat(Enumerable.Range(0, 0x10000).SelectMany(c => new[] { ((char)c).ToString(), "a" + (char)c })))
            {
                if ((bool)check.Invoke(null, new object[] { name }) != Microsoft.CodeAnalysis.CSharp.SyntaxFacts.IsValidIdentifier(name))
                    differ.Add(name.Length == 0 ? "empty" : ((int)name[name.Length - 1]).ToString("X4") + (name.Length == 2 ? " later" : " first"));
            }

            var unexpected = differ.Except(formatLater).ToList();
            var missing = formatLater.Except(differ).ToList();
            Assert.AreEqual(0, unexpected.Count, "differ beyond the format characters: " + string.Join(", ", unexpected.Take(20)));
            Assert.AreEqual(0, missing.Count, "format characters accepted: " + string.Join(", ", missing.Take(20)));
        }

        private static bool CompilerCanName(string name)
            => Microsoft.CodeAnalysis.CSharp.SyntaxFacts.IsValidIdentifier(name) && Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetKeywordKind(name) == Microsoft.CodeAnalysis.CSharp.SyntaxKind.None;

        private static bool HoldsFormatCharacter(string name) => name.Any(c => CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format);

        private static void AssertReadAsCompiler(IEnumerable<string> names) => AssertReadAsCompiler(0, names);

        // For each name, a new struct whose only field, private, has that name: the comparer reads it by its field
        // exactly when the compiler can name the field and the name holds no format character. FORMATREFUSALS is how many
        // names the compiler accepts but the check refuses for a format character.
        private static void AssertReadAsCompiler(int formatRefusals, IEnumerable<string> names)
        {
            var differ = new List<string>();
            var refused = 0;
            var count = 0;
            foreach (var name in names)
            {
                var type = Structs.DefineType("StructKeyNamed" + Interlocked.Increment(ref structCount), TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.SequentialLayout, typeof(ValueType));
                type.DefineField(name, typeof(int), FieldAttributes.Private);
                var comparer = typeof(EqualityComparerExpression<>).MakeGenericType(type.CreateType()).GetProperty("Default").GetValue(null);
                var byFields = comparer.GetType().GetGenericTypeDefinition() == typeof(EqualityComparerExpression<>);
                var read = CompilerCanName(name);
                if (read && HoldsFormatCharacter(name))
                {
                    refused++;
                    read = false;
                }

                if (byFields != read) differ.Add(name + (byFields ? " read" : " not read"));
                count++;
            }

            Assert.IsTrue(count > 0);
            Assert.AreEqual(0, differ.Count, string.Join(", ", differ));
            Assert.AreEqual(formatRefusals, refused);
        }
    }
}
